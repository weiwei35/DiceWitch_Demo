#!/usr/bin/env python3
"""Losslessly split existing star-trail ink into an atlas (Pillow + stdlib only).

No line is drawn, resampled, smoothed, thickened, thresholded by opacity or
colour-corrected. Only exact-white RGB export residue is removed. Disconnected
small ink fragments are assigned to the closest substantial connected arc,
without moving any pixel. All rectangles use a top-left pixel origin and
exclusive right/bottom coordinates, and all crops are stored unrotated.
"""
import argparse
from array import array
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
from PIL import Image


def connected_components(mask, width, height):
    labels = array('i', [-1]) * (width * height)
    components = []
    for i in range(width * height):
        if not mask[i] or labels[i] >= 0:
            continue
        component_id = len(components)
        points = [i]
        labels[i] = component_id
        for pixel in points:
            x, y = pixel % width, pixel // width
            for yy in range(max(0, y - 1), min(height, y + 2)):
                for xx in range(max(0, x - 1), min(width, x + 2)):
                    adjacent = yy * width + xx
                    if mask[adjacent] and labels[adjacent] < 0:
                        labels[adjacent] = component_id
                        points.append(adjacent)
        components.append(points)
    return components


def extent(points, width):
    xs = [p % width for p in points]
    ys = [p // width for p in points]
    return min(xs), min(ys), max(xs) + 1, max(ys) + 1


def pack(strokes, atlas_width, padding):
    """Deterministic nonrotating shelf first-fit, longest/highest crops first."""
    rows = []
    placements = {}
    for stroke in sorted(strokes, key=lambda s: (-s['height'], -s['width'], s['id'])):
        w, h = stroke['width'] + 2 * padding, stroke['height'] + 2 * padding
        assert w <= atlas_width
        candidates = [row for row in rows if row['height'] >= h and row['x'] + w <= atlas_width]
        if candidates:
            row = min(candidates, key=lambda r: (r['height'] - h, atlas_width - r['x'] - w))
        else:
            y = sum(r['height'] for r in rows)
            row = {'x': 0, 'y': y, 'height': h}
            rows.append(row)
        placements[stroke['id']] = (row['x'] + padding, row['y'] + padding)
        row['x'] += w
    used_height = sum(row['height'] for row in rows)
    atlas_height = 1 << (used_height - 1).bit_length()
    return placements, atlas_height, used_height


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('source', type=Path)
    ap.add_argument('--out', type=Path, default=Path('/tmp/star-ink-extraction/output'))
    ap.add_argument('--center-x', type=float, default=1304)
    ap.add_argument('--center-y', type=float, default=947)
    ap.add_argument('--ellipse', type=float, default=1.48)
    ap.add_argument('--min-body-pixels', type=int, default=100)
    ap.add_argument('--padding', type=int, default=4)
    ap.add_argument('--cell-size', type=int, default=16)
    args = ap.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    original = Image.open(args.source).convert('RGBA')
    width, height = original.size
    pixels = list(original.getdata())
    mask = bytearray(width * height)
    clean_pixels = [(0, 0, 0, 0)] * (width * height)
    removed_white_pixels = 0
    for i, rgba in enumerate(pixels):
        if rgba[3] and rgba[:3] != (255, 255, 255):
            mask[i] = 1
            clean_pixels[i] = rgba
        elif rgba[3]:
            removed_white_pixels += 1
    components = connected_components(mask, width, height)
    major = [i for i, c in enumerate(components) if len(c) >= args.min_body_pixels]
    minor = [i for i, c in enumerate(components) if len(c) < args.min_body_pixels]
    # Nearest substantial arc is based on a real component point nearest the
    # fragment's centroid. This changes ownership only, never image contents.
    major_pixels = [(p % width, p // width, i) for i in major for p in components[i]]
    grouped = {i: list(components[i]) for i in major}
    component_ids = {i: [i] for i in major}
    fragment_assignments = []
    for i in minor:
        points = components[i]
        cx = sum(p % width for p in points) / len(points)
        cy = sum(p // width for p in points) / len(points)
        actual = min(points, key=lambda p: (p % width - cx) ** 2 + (p // width - cy) ** 2)
        x, y = actual % width, actual // width
        nearest = min(major_pixels, key=lambda p: (p[0] - x) ** 2 + (p[1] - y) ** 2)
        destination = nearest[2]
        grouped[destination].extend(points)
        component_ids[destination].append(i)
        fragment_assignments.append({
            'component': i, 'body_component': destination, 'pixels': len(points),
            'distance_to_body': math.hypot(nearest[0] - x, nearest[1] - y),
        })
    strokes = []
    point_sets = {}
    for i in major:
        points = grouped[i]
        left, top, right, bottom = extent(points, width)
        weight = sum(pixels[p][3] for p in points)
        centroid_x = sum((p % width + 0.5) * pixels[p][3] for p in points) / weight
        centroid_y = sum((p // width + 0.5) * pixels[p][3] for p in points) / weight
        radii = []
        angles = []
        for p in points:
            px = (p % width + 0.5 - args.center_x) / args.ellipse
            py = args.center_y - (p // width + 0.5)
            radii.append(math.hypot(px, py))
            angles.append(math.atan2(py, px))
        mean_radius = sum(r * pixels[p][3] for r, p in zip(radii, points)) / weight
        variance = sum((r - mean_radius) ** 2 * pixels[p][3] for r, p in zip(radii, points)) / weight
        sid = f'arc_{i:03d}'
        occupied_cells = {((p % width - left) // args.cell_size, (p // width - top) // args.cell_size) for p in points}
        sparse_quads = [[cx * args.cell_size, cy * args.cell_size,
            min(args.cell_size, right - left - cx * args.cell_size),
            min(args.cell_size, bottom - top - cy * args.cell_size)]
            for cx, cy in sorted(occupied_cells, key=lambda c: (c[1], c[0]))]
        stroke = {
            'id': sid,
            'source_bbox': [left, top, right, bottom],
            'width': right - left, 'height': bottom - top,
            'pixel_count': len(points),
            'component_ids': component_ids[i],
            'sparse_quads': sparse_quads,
            'alpha_sum': weight,
            'alpha_weighted_centroid': [centroid_x, centroid_y],
            'ellipse_radius': mean_radius,
            'ellipse_radius_min': min(radii), 'ellipse_radius_max': max(radii),
            'ellipse_radius_stddev': math.sqrt(variance),
            'theta_min_radians': min(angles), 'theta_max_radians': max(angles),
            'touches_source_bottom': bottom == height,
        }
        strokes.append(stroke)
        point_sets[sid] = points
    options = []
    for atlas_width in (2048, 4096, 8192):
        placements, atlas_height, used_height = pack(strokes, atlas_width, args.padding)
        if atlas_height <= 8192:
            options.append((atlas_width * atlas_height, max(atlas_width, atlas_height), atlas_width,
                            atlas_height, used_height, placements))
    _, _, atlas_width, atlas_height, used_height, placements = min(options, key=lambda x: x[:3])
    atlas = Image.new('RGBA', (atlas_width, atlas_height))
    atlas_pixels = atlas.load()
    for stroke in strokes:
        atlas_x, atlas_y = placements[stroke['id']]
        left, top, right, bottom = stroke['source_bbox']
        stroke['atlas_rect'] = [atlas_x, atlas_y, stroke['width'], stroke['height']]
        stroke['atlas_uv_rect_bottom_left'] = [atlas_x / atlas_width,
            1 - (atlas_y + stroke['height']) / atlas_height,
            stroke['width'] / atlas_width, stroke['height'] / atlas_height]
        for p in point_sets[stroke['id']]:
            atlas_pixels[atlas_x + p % width - left, atlas_y + p // width - top] = pixels[p]
    atlas.save(args.out / 'StarTrailInkAtlas.png')
    clean = Image.new('RGBA', original.size)
    clean.putdata(clean_pixels)
    clean.save(args.out / 'StarTrailInkReconstructed.png')
    # Recompose the saved atlas into original coordinates without blending,
    # counting coverage so overlapping bounding boxes cannot lose fragments.
    reloaded = Image.open(args.out / 'StarTrailInkAtlas.png').convert('RGBA')
    atlas_pixels = reloaded.load()
    reconstruction = [(0, 0, 0, 0)] * (width * height)
    writes = bytearray(width * height)
    for stroke in strokes:
        left, top, right, bottom = stroke['source_bbox']
        atlas_x, atlas_y, sw, sh = stroke['atlas_rect']
        for cell_x, cell_y, cell_width, cell_height in stroke['sparse_quads']:
            for y in range(cell_y, cell_y + cell_height):
                for x in range(cell_x, cell_x + cell_width):
                    rgba = atlas_pixels[atlas_x + x, atlas_y + y]
                    if rgba[3]:
                        p = (top + y) * width + left + x
                        writes[p] += 1
                        reconstruction[p] = rgba
    mismatch = sum(a != b for a, b in zip(reconstruction, clean_pixels))
    duplicate = sum(n > 1 for n in writes)
    missing = sum(bool(a) and not n for a, n in zip(mask, writes))
    preserved = sum(mask)
    report = {
        'source_sha256': hashlib.sha256(args.source.read_bytes()).hexdigest(),
        'ink_rgba_sha256': hashlib.sha256(clean.tobytes()).hexdigest(),
        'source_size': [width, height],
        'source_unmodified': True,
        'retained_nonwhite_ink_pixels': preserved,
        'removed_exact_white_rgb_pixels': removed_white_pixels,
        'removed_ink_pixels': 0,
        'changed_ink_rgba_pixels': 0,
        'raw_connected_components': len(components),
        'substantial_arc_bodies': len(major),
        'assigned_disconnected_fragments': len(minor),
        'atlas_size': [atlas_width, atlas_height],
        'atlas_used_height': used_height,
        'sparse_quad_cell_size': args.cell_size,
        'reconstruction_uses_sparse_quads': True,
        'sparse_quad_count': sum(len(s['sparse_quads']) for s in strokes),
        'sparse_quad_vertices': 4 * sum(len(s['sparse_quads']) for s in strokes),
        'atlas_pixels_with_nonzero_alpha': sum(1 for p in reloaded.getdata() if p[3]),
        'reconstruction_rgba_mismatched_pixels': mismatch,
        'reconstruction_duplicate_ink_pixels': duplicate,
        'reconstruction_missing_ink_pixels': missing,
        'max_fragment_assignment_distance': max(a['distance_to_body'] for a in fragment_assignments),
        'fragment_assignments': fragment_assignments,
        'limitations': [
            'Some original inner arcs touch and form one connected body; their pixels remain together. No speculative line drawing/smoothing was used to separate touching ink.',
            'Every arc reaching source y=933 is naturally cropped by the source canvas. Rendering must preserve the original placement and must not stretch such crops into a complete ellipse.',
            'The original colours and alpha are preserved verbatim. RGB exactly white is classified as export residue regardless of alpha; all other nontransparent pixels survive.'
        ],
    }
    metadata = {
        'schema_version': 1,
        'source': str(args.source),
        'source_sha256': report['source_sha256'],
        'coordinate_convention': 'Source bbox [left,top,right-exclusive,bottom-exclusive]; atlas_rect [left,top,width,height]; centers use pixel centers.',
        'source_size': [width, height],
        'atlas_texture': 'StarTrailInkAtlas.png',
        'atlas_size': [atlas_width, atlas_height],
        'padding_pixels': args.padding,
        'sparse_quad_cell_size': args.cell_size,
        'sparse_quads_convention': 'Per-stroke local bbox grid cells [localX,localY,width,height], top-left origin. Only cells containing at least one pixel owned by this stroke are included; edge cells stop at bbox extent.',
        'ellipse_center': [args.center_x, args.center_y],
        'ellipse_x_divisor': args.ellipse,
        'radius_formula': 'sqrt(((pixelCenterX-centerX)/ellipseXDivisor)^2+(centerY-pixelCenterY)^2)',
        'strokes': strokes,
    }
    (args.out / 'StarTrailInkStrokes.json').write_text(json.dumps(metadata, indent=2), encoding='utf-8')
    (args.out / 'StarTrailInkValidation.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    assert mismatch == 0 and duplicate == 0 and missing == 0
    assert report['atlas_pixels_with_nonzero_alpha'] == preserved
    print(json.dumps({k: v for k, v in report.items() if k not in ('fragment_assignments', 'limitations')}, indent=2))


if __name__ == '__main__':
    main()

#!/usr/bin/env python3
"""Prepare original-ink metadata for StarTrailArtworkData's Unity importer.

Reads and writes only this Tools directory. The Unity rebuild menu imports the
result separately; this script never writes Assets or changes the source art.
"""

import json
from pathlib import Path


def rect(x, y, width, height):
    # Unity's serialized Rect requires its version marker during JSON import.
    return {
        "serializedVersion": "2",
        "x": x,
        "y": y,
        "width": width,
        "height": height,
    }


def prepare(metadata):
    strokes = []
    for stroke in metadata["strokes"]:
        left, top, right, bottom = stroke["source_bbox"]
        atlas_x, atlas_y, atlas_width, atlas_height = stroke["atlas_rect"]
        if atlas_width != right - left or atlas_height != bottom - top:
            raise ValueError(f"{stroke['id']}: atlas crop does not match source bbox")
        cells = []
        for x, y, width, height in stroke["sparse_quads"]:
            if not (x >= 0 and y >= 0 and width > 0 and height > 0
                    and x + width <= atlas_width and y + height <= atlas_height):
                raise ValueError(f"{stroke['id']}: sparse cell extends outside its crop")
            cells.append({
                "source": rect(left + x, top + y, width, height),
                "atlas": rect(atlas_x + x, atlas_y + y, width, height),
            })
        strokes.append({
            "name": stroke["id"],
            "radius": stroke["ellipse_radius"],
            "minimumRadius": stroke["ellipse_radius_min"],
            "cells": cells,
        })
    source_width, source_height = metadata["source_size"]
    center_x, center_y = metadata["ellipse_center"]
    return {
        "sourceSize": {"x": source_width, "y": source_height},
        "radialCenter": {"x": center_x, "y": center_y},
        "ellipse": metadata["ellipse_x_divisor"],
        "strokes": strokes,
    }


def main():
    directory = Path(__file__).resolve().parent
    source = directory / "StarTrailInkStrokes.json"
    destination = directory / "StarTrailArtworkBake.json"
    baked = prepare(json.loads(source.read_text(encoding="utf-8")))
    destination.write_text(
        json.dumps(baked, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    cells = sum(len(stroke["cells"]) for stroke in baked["strokes"])
    print(f"Wrote {destination}: {len(baked['strokes'])} strokes, "
          f"{cells} cells, {cells * 4} vertices")


if __name__ == "__main__":
    main()

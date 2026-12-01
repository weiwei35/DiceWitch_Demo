# Original star-trail artwork

Source: `Assets/Art/法术升级界面/星轨.png` (2562 × 933).

The atlas contains the original crayon pixels. Extraction removes only pixels
whose RGB is exactly white, which are export residue across the transparent
background. Every other pixel with nonzero alpha is preserved byte for byte,
including faint grains and broken line ends. No line drawing, smoothing,
dilation, opacity threshold, resampling, rotation or colour modification is used.

## Extract and review

From the project root, extract into a temporary directory first:

```sh
python3 Tools/Art/StarTrails/extract_star_ink.py \
  'Assets/Art/法术升级界面/星轨.png' \
  --out /tmp/star-ink-extraction-review
```

Extraction requires Python 3 and Pillow. Review
`StarTrailInkReconstructed.png` and `StarTrailInkValidation.json` before replacing
the checked-in files. The extractor does not modify its input image.

After review, copy the generated `StarTrailInkStrokes.json` and
`StarTrailInkValidation.json` into this Tools directory, and copy
`StarTrailInkAtlas.png` to
`Assets/Data/UI/StarTrailArtwork/StarTrailInkAtlas.png`. Keep the existing Unity
`.meta` file when replacing that atlas. Preserve the original texture resolution,
use Clamp sampling and disable lossy compression or automatic downscaling.

## Prepare and rebuild the Unity data

```sh
python3 Tools/Art/StarTrails/prepare_unity_data.py
```

This standard-library-only step reads `StarTrailInkStrokes.json` beside the
script and writes `StarTrailArtworkBake.json` to the same directory. It does not
write Assets or operate Unity. The output matches `StarTrailArtworkData`:

- `sourceSize`, `radialCenter` and `ellipse` describe the original coordinate space.
- Each stroke contains its `name`, original mean `radius`, original
  `minimumRadius` and `cells`. The radius values come from the extracted ink.
- Each cell contains `source` and `atlas` Rects, including Unity's
  `serializedVersion: "2"` marker. Both Rects use top-left pixel coordinates.

In Unity, run **Tools → UI → Rebuild Original Star Trail Artwork** to import the
prepared data into
`Assets/Data/UI/StarTrailArtwork/OriginalStarTrailArtwork.asset`. This menu is the
separate Unity import step; rerunning the Python script alone does not update the
Unity asset.

## Gentle expansion, contraction and sway

`UIStarTrailArtwork` applies one uniform scale to the complete original drawing,
about the original center `(1304, 947)`:

```text
scale = 1 + 0.018 × sin(2π × elapsed / 8)
angle = 0.65 degrees × sin(2π × elapsed / 12)
outputPoint = center + rotation(angle) × scale × (sourcePoint - center)
```

The drawing expands and contracts by at most 1.8% over an eight-second cycle,
and gently sways ±0.65 degrees over a separate twelve-second cycle. Both motions
share the original center and start at the authored pose. `rotationAmplitude`
and `rotationDuration` control the new sway in the prefab Inspector.
Every sparse cell receives the same affine transform and keeps its original
atlas UVs. This preserves the relative spacing, crayon contours and curved shape
without radial deformation, recycling inner arcs to the rim or adding noise.
The small change in stroke thickness is the same uniform scale as the artwork.
No extra subdivisions are needed: both animated and static meshes contain
**2,563 quads / 10,252 vertices**.

Every stroke repeats a complete fade-out and fade-in, with no randomly skipped
cycles. The defaults are `strokeFadeCycle = 12` seconds and
`strokeFadeDuration = 1.5` seconds per direction. A local deterministic hash
varies each stroke's interval and fade duration independently by a factor of
0.9–1.1. The stroke fades from opacity 1 to 0, stays fully hidden for 0.15
seconds, fades back to 1, then stays visible until its next cycle. SmoothStep
easing gives both fade directions zero slope at their endpoints.

Each stroke starts at phase `fract(0.23 + index × 0.61803398875)`, spreading the
fades across the drawing. A 1.5-second warmup starts all strokes at their original
opacity. All 57 strokes participate and reach both 0 and 1 after warmup; most
remain visible while individual strokes fade out and return. The local timing
variation does not consume gameplay's `UnityEngine.Random` state.

The shader retains the stationary feathered crescent window. Checking all
127,736 original ink pixels at scales 0.982, 1 and 1.018 found no pixels outside
the source rectangle or inside the current outer feather band. The default
scale range therefore preserves the original side coverage. An additional check
of all nine scale/rotation extrema combinations found no ink inside the outer
feather band (maximum normalized ellipse radius 0.9235, fade begins at 0.945).
The left/right ink bounds retain about 62 source pixels of margin. Rotation may
extend bottom endpoints by about 13 source pixels below the original source
rectangle, naturally below the visible viewport.

In Play Mode, elapsed time uses `Time.deltaTime`, so pausing gameplay also pauses
the animation. Re-enabling the graphic starts a fresh cycle. In Edit Mode or
with animation disabled, positions and opacity return to the original drawing.

Runtime verification found at most 0.000244 canvas-unit deviation from the
expected affine vertex transform. A 60-second opacity formula scan at 240 Hz
confirmed that all 57 strokes reach exactly 0 and 1. After warmup, at most four
strokes were fully hidden together and at most nine were below 0.1 opacity;
the mean opacity across strokes ranged from 0.780 to 0.923. The fade, hold and
cycle boundaries are continuous with zero slope. These checks cover the motion
and fade continuity; visual review remains necessary for presentation.

## Pixel verification and sparse mesh

The current source yields 127,736 retained ink pixels, 149 connected components,
57 substantial arc bodies and 92 small disconnected fragments. Fragment
assignment changes ownership only; it never moves a pixel. Some central arcs
touch in the original and remain together as a small bundle.

Each stroke has `sparse_quads`: local-bbox cells `[x, y, width, height]` on a
16 × 16 source-pixel grid. Empty cells are omitted and edge cells stop at the
original bounding box. The unanimated source mesh has
**2,563 quads / 10,252 vertices**.

The extraction verifier reloads the saved atlas and reconstructs the source using
only these sparse cells. Its current result is **0 RGBA differences, 0 missing ink
pixels and 0 duplicate ink pixels**. These checks establish pixel preservation
and complete, single coverage in the extracted data. They do not measure runtime
animation appearance or guarantee identical texture filtering at every scale.

`source_bbox` is `[left, top, right-exclusive, bottom-exclusive]`; `atlas_rect`
is `[left, top, width, height]`. Atlas crops are unrotated with four transparent
padding pixels. Radius metadata describes the artwork relative to
`(1304, 947)` and horizontal ellipse divisor `1.48`; it must not be used to redraw
the original curves as ideal ellipses. Many arcs end at the source canvas bottom;
those are original crop boundaries, not missing complete circles.

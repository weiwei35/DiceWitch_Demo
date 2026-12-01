# Reward opening and idle motion — 2026-09-24

Extends `project_stage_2026_09_24_reward_art_and_experience.md` without changing XP, candidate generation or assignment semantics.

Background artwork and its ray motion were subsequently split on 2026-09-28; see `project_stage_2026_09_28_reward_background_rays.md` for the current independent crescent/ray layers and preview. Inner star-trail motion below remains unchanged.

## Presentation

- Full opening sequence (3.19 seconds by default): large background crescent rises → bottom-right moon rises → seven slots pop left to right → three cards flip face-up in order → prompt reveals from the center outward.
- Full opening plays once whenever a reward batch opens. Subsequent opportunities in the same batch replay only the three-card deal (0.76 seconds). Back from comparison restores the same candidates immediately.
- `RewardPanelAnimator` on the prefab Content owns the sequence, explicit references, distances, durations and stagger values. Script only controls presentation; SpellDraftState still owns rewards and continuation.
- A permanent navy backdrop covers the underlying room while background art moves. During reveal a full-screen transparent input blocker intercepts pointer input; a CanvasGroup disables interaction, and selection/preview/confirm callbacks also reject input during the animation.
- All owned tweens are killed and authored poses restored on close/disable. Closing during the intro cannot leave invisible controls, an active input blocker or a delayed callback. Reopening begins a fresh full sequence.

## Original crayon artwork and outward motion — current 2026-09-25

- User rejected incomplete side coverage and visibly wavy synthetic strokes. Current implementation directly extracts the original `Assets/Art/法术升级界面/星轨.png`, preserving original arc shape, length, density, colour and crayon grain. Source PNG SHA-256 remains `b75954f9a7ecc454f05d22d77da4775df685f9f469b913553d9d295491e7ee53`.
- Extraction removes only exact-white RGB export wash and fully transparent pixels; all 127,736 nonwhite ink pixels retain original RGBA. 149 connected components become 57 stroke bodies/bundles plus 92 tiny fragments assigned to their nearest body. Touching central arcs remain together instead of inventing a separation.
- Atlas: `Assets/Data/UI/StarTrailArtwork/StarTrailInkAtlas.png`, 2048 × 4096, four-pixel padding, original unrotated crops. Sparse 16-pixel cells yield 2,563 source quads / 10,252 static vertices; runtime also uses 10,252 vertices; affine motion needs no subdivision. Reconstruction from the saved atlas through those cells has zero RGBA differences, missing ink or duplicates. This verifies extracted pixels, not identical runtime filtering at every display scale.
- `StarTrailArtworkData.cs` and `OriginalStarTrailArtwork.asset` store source size (2562,933), top-left radial center (1304,947), ellipse divisor 1.48, original mean/minimum radii and source/atlas cell Rects. Rect JSON must contain `serializedVersion: "2"` for Unity deserialization.
- Prefab child `Content/StarTrails/ContinuousRadialFlow` now uses `UIStarTrailArtwork` (MaskableGraphic), replacing its Image. Parent CanvasGroup/intro references, RectTransform and CanvasRenderer remain. Graphic is white, ignores raycasts, supports normal UI masks and scaled-time pause.
- **Current requested motion (2026-09-25):** user rejected long-distance continuous outward transport because expanded small arcs became irregular segments and the overall effect felt wrong. User explicitly chose to return to subtle expansion/contraction on the original composition with randomly staggered stroke opacity breaths. Do not restore full center-to-rim transport merely to make motion more obvious.
- `UIStarTrailArtwork` uses one uniform affine scale of all original source points about `radialCenter`: `p' = center + scale * (p - center)`, with `scale = 1 + .018 * sin(2π * elapsed / 8)`. This means 98.2%–101.8%, an 8-second smooth expand/contract loop. No radial remapping, stroke recycling, per-vertex warping or mesh subdivision. Curves and the relative arrangement remain exactly affine copies of the source, with unchanged atlas UVs.
- **Added gentle sway:** `rotationAmplitude=.65` degrees and `rotationDuration=12` seconds. Rotation is a shared affine transform about the original artwork center, combined with the existing ±1.8% / 8-second scale. Starts at zero angle, returns smoothly, and keeps all stroke contours/UVs intact. All nine scale/rotation extrema combinations were checked against the fixed crescent mask: no ink reaches its feather band; side margins remain about 62 source pixels.
- **Opacity clarification:** user explicitly asked for the promised per-stroke staggered full fade-out/fade-in continuation. Replaced probabilistically skipped partial breaths (which never disappeared) with a complete repeating 1 → 0 → 1 envelope on every extracted stroke. Defaults: `strokeFadeCycle=12` seconds (per-stroke variation ±10%), `strokeFadeDuration=1.5` seconds for each direction (±10%), hidden hold .15 seconds. Golden-ratio initial phases spread all 57 strokes; local deterministic timing variation does not consume gameplay Random state. No stroke is skipped. A 1.5-second startup warmup preserves the complete original art on opening.
- Fade, hold and loop boundaries use smoothstep with matching zero slopes. Actual Unity opacity scan for 60 seconds at 60 Hz verified all 57 strokes reach exactly 0 and 1; at most 4 are fully invisible simultaneously, maximum one-frame alpha change .023246. The former `strokeBreathDepth` setting is removed.
- Geometry remains unchanged from the verified affine version: shared ±1.8% scale / 8-second cycle, 10,252 vertices, fixed original atlas UVs. Prior actual Unity geometry checks at 0/2/4/6/8/10/14/16 seconds matched uniform scaling within .000245 canvas units. No new radial warp, line redrawing or deformed inner-to-outer transport is introduced by the opacity change.
- Shader `Assets/Shaders/UIStarTrailFlow.shader` / `Assets/Data/UI/RewardStarTrailFlow.mat` now only sample real ink and apply the retained fixed crescent-edge feather. Atlas UV is uv0.xy; display UV is uv0.zw. Old procedural properties were removed. Source art RGB uses sRGB texture import in this Linear project; no tint or added noise.
- Reproducible extraction and validation live in `Tools/Art/StarTrails/README.md`. `extract_star_ink.py` creates atlas/metadata/report; `prepare_unity_data.py` creates the Unity bake JSON. Editor menu **Tools → UI → Rebuild Original Star Trail Artwork** updates only the data asset and atlas importer, preserving GUIDs. Menu idempotence verified; it validates the actual source-cell mesh vertex count. Unity actual imported size is 2048 × 4096, uncompressed, no mipmaps, bilinear/clamp.
- **Superseded:** whole-image scale/fade copies overlapped; log-radius tiling showed miniature seams; procedural lines had wrong texture/coverage or wiggled; bounded outward drift looked like blinking when continuous outward motion was still requested; full center-to-rim transport then distorted enlarged small arcs. Current user preference explicitly combines the original art's subtle affine expand/contract loop with occasional breathing. Historical previews must not be presented as current.
- Current preview: `star-trails-gentle-sway.webp` in the Codex visualization directory. Original unobscured static still: `star-trails-original-crayon-still.png`. Current runtime capture shows one complete 12-second left/right sway cycle at 20 fps. Existing reward intro, floating cards and prompt breath remain separate.
- Preserve user unsaved scene state: Play Mode was off and scene already dirty on entry. SaveAsCopy baseline is `Temp/StarSwayBefore.unity`; after-preview comparison uses `Temp/StarSwayAfter.unity`. Do not clear the dirty flag or save the original scene. Verified before/after scene snapshots are byte-identical; Play Mode stopped, original 4K Game View restored, temporary recording preset removed, time scale 1 and captureFramerate 0. Prefab saved with scale amplitude .018, scale cycle 8, stroke fade cycle 12 and one-way fade duration 1.5, rotation amplitude .65 degrees and rotation period 12 seconds; compilation has no errors or warnings.

## Star trail side-edge correction

- User reported hard cutouts at the left/right corners. A fixed-phase Unity comparison (phase 0.5) reproduced the cuts with the old stencil and restored the missing stroke segments when that stencil was disabled.
- Root cause: `星轨.png` is a line drawing with transparent gaps and faint wash, not a solid panel silhouette. Using it as a binary UGUI Mask cut the moving strokes along its original irregular ink coverage.
- Removed Mask, Image and unused CanvasRenderer from `Content/StarTrails`; its RectTransform, CanvasGroup and animation references remain. The current child custom Graphic supplies the original-ink mesh and material.
- `UIStarTrailFlow.shader` now fades along one continuous stationary ellipse fitted to the crescent's inner edge. `_WindowEllipse` stores UV center/radii `(0.5, -0.2463, 0.5273, 1.3353)`; `_EdgeFeather=0.055` gives a gentle side transition, `_TopFeather=0.08` avoids a straight cut at the top of the drawing quad. Defaults are serialized on RewardStarTrailFlow.mat.
- Checked actual Unity frames at phases 0.1, 0.5 and 0.8: prior cutouts fill with continuous strokes, borders fade naturally, and strokes remain inside the crescent. No source PNG edits or reward-flow changes.
- Edge-fix historical still: `star-trails-fixed-edges.png` in the Codex visualization directory. It still uses the superseded tiled-art flow; the current stroke-based preview is listed above.
- Pre-fix snapshots: `/tmp/star-edge-baseline`.

## Idle and transform ownership

- Reuses UIAmbientMotion for card vertical movement (±7 canvas units, slightly different periods) and prompt breath (±1.4%, 5.6-second full cycle).
- Each choice card now has a CardMotion parent for entrance/idle. Existing JuicyButtonEffect remains on its child card, so hover feedback does not fight the reveal/floating pose.
- The two comparison cards also have floating parents. Dice switching changes their content without restarting the surrounding screen.
- PromptReveal uses RectMask2D and animated width. PromptContent inside has a separate breath transform; characters do not get horizontally squashed during reveal.
- Idle and intro use scaled game time, matching existing shared UI motion.

## Verification

- Unity compilation has no errors/warnings; no missing components or runtime errors.
- Sampled each opening stage and verified ordering, stagger, hidden later stages and input gating.
- After rendering, real EventSystem raycasts hit OpeningInputBlocker first during intro; after completion they reach SlotArt/CardArt. Immediately after enabling the UI, before its first render, Graphic depths may still be -1; such same-frame raycasts do not represent rendered input behavior.
- Verified completion restores interactivity; the 640-wide prompt finishes to normal floating-point tolerance (a strict equality assertion initially measured 639.9999 and was checked with Mathf.Approximately).
- Verified choice/comparison floating, prompt breath and paused-time behavior. Initial scale/fade wave checks apply only to the superseded implementation; current flow verification is recorded above.
- Back preserves candidates; next assignment only deals cards, consumes one opportunity, retains selected target and blocks duplicate confirm. Final assignment resumes map.
- Mid-intro close restores poses and removes the blocker; reopening completes normally. No reward mutation or continuation is attached to animation completion.
- Actual Unity frame capture: `reward-opening-and-idle.webp` in the Codex visualization directory. Temporary 960×540 recording preset was removed and original 4K Game View restored. Temporary two-dice/level data was used for demonstration only.
- Pre-edit snapshots: `/tmp/dice-reward-motion-0924-baseline`. Runtime test/recording helpers stayed outside Assets.
- Original opening-animation task final state: Play Mode stopped, scene clean and byte-identical to that task baseline, level 1, pending 0, panel closed. This is historical; see the current star-art revision above for the user-dirty scene state. A transient dirty flag after changing recording resolution was checked using a temporary scene copy (identical to disk) before saving.

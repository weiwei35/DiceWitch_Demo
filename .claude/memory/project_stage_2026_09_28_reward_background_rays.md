# Reward split background and subtle rays — 2026-09-28

Extends the reward motion stage. User provided separate crescent and background-ray artwork and requested a comfortable, quiet entrance/idle effect echoing the inner star trails.

## Artwork and prefab

- `Assets/Prefab/3Pick1/LevelSpellRewardPanel.prefab` now uses `Assets/Art/法术升级界面/大月牙.png` and `背景放射线.png` instead of the combined `背景.png`. Original PNGs are retained without pixel edits.
- Both new textures use Single Sprite, maximum size 4096, uncompressed, sRGB, alpha transparency, no mipmaps. Actual imported sizes: crescent 2660×1375, rays 2626×984.
- Relative to the former 2660×1440 composition, crescent's top-left is (0,65), rays' top-left is (15,0). Rays have asymmetric horizontal trimming (15 left / 19 right); do not simply center the cropped sprite.
- `Content/Background` retains its original full-screen RectTransform, CanvasGroup, and opening-animation reference. Its old combined Image and unused CanvasRenderer were removed. Child `CrescentArt` has anchors (0,0)–(1,1375/1440), zero offsets, white Image tint, no raycasts.
- New sibling `Content/BackgroundRays` is behind Background but above the permanent navy Backdrop. It stretches to the full screen with bottom-center pivot (.5,0); CanvasGroup alpha 1, noninteractive, no raycast blocking. Child `RayArt` anchors are (15/2660,456/1440)–(2641/2660,1), zero offsets, no raycasts. Image preserveAspect is false, matching the existing full-composition stretch.
- Keep the navy RGB (17,21,38) Backdrop. New art is transparent, and the crescent's transparent white RGB rectangle has alpha 0; it is not a visible white box and needs no pixel cleanup. Ray source alpha peaks at 40/255, so its brightness is already subtle.
- Unobscured ray pixels aligned against the previous composite differed by at most one colour value (42,243 checked pixels). Small crescent slot-bedding differences are intentional in the new source art.

## Animation ownership

- New `Assets/Scripts/UI/Rewards/RewardRayMotion.cs` controls only its own RectTransform and CanvasGroup, explicitly assigned to `RewardPanelAnimator.backgroundRays`. It never moves crescent art or dice slots.
- Entrance begins with the full-panel opening: delay .12 s, smooth fade/stretch over 1.3 s, initial scale .975. Existing crescent rise and subsequent moon → slots → cards → prompt sequence are preserved.
- Idle uniform scale ±.006 / 8-second cycle, opacity .8–1 / 8-second cycle, rotation ±.25 degrees / 12-second cycle about screen bottom center. This echoes the inner star trails' 8-second scale and 12-second sway while remaining quieter.
- Uses scaled Time.deltaTime. PrepareOpen resets/hides; Reveal starts the clock; Restore and OnDisable restore authored scale, rotation and alpha and stop the clock. No per-frame allocation or gameplay Random use.
- RewardPanelAnimator calls PrepareOpen/Reveal/Restore at the corresponding full-panel lifecycle points. Subsequent reward draws and comparison targeting do not restart the ray motion. Reward gameplay, XP, candidate generation and assignment are unchanged.
- Inner star trails retain the accepted original-pixel affine motion: ±1.8% scale, ±.65-degree sway, full staggered stroke fades. Their art, renderer and material were not changed in this task.

## Verification and handoff

- Actual Unity 1280×720 capture, 320 frames at 20 fps (16 seconds), includes full entrance and idle: `/Users/dachuan/.codex/visualizations/2026/09/11/01a08ecb-a62d-7a41-bd7b-d570ec5780c5/reward-split-background-rays.webp`.
- Nine runtime assertions passed: initially hidden/input blocked, partial entrance fade, mid-intro cancellation restores pose/input, cancelled clock stays stopped, fresh reopen, opening completes/input ready, pause freezes pose/alpha, next draw preserves ray clock, disable restores rays.
- Saved prefab has no missing scripts, new sprites and animator reference verified, old combined Background Image absent. No compilation errors/warnings and no runtime errors during checks.
- Play Mode stopped, original Game View index 6 (4K) restored, temporary RewardRaysPreview preset removed, timeScale 1, captureFramerate 0.
- Scene was clean on entry and remains clean. `Temp/RewardRaysBefore.unity`, `Temp/RewardRaysAfter.unity` and `Assets/Scenes/SampleScene.unity` are byte-identical (SHA256 `9ff40a9e56ac7c64044c6c62121fa354f623e767d5a8513eaba7af83f08bdaac`). No original scene save/change.
- Baseline copies of the reward prefab and animator script are in `/tmp/reward-rays-baseline/`. All existing unrelated uncommitted project work is preserved.

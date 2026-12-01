---
name: meditation-redesign-2026-10-27
description: New art, fixed seven dice, scroll materials, click-select/confirm, independent weighted quality per round, seven formal affixes and physical-change settlement
type: project
---
# Meditation redesign — 2026-10-27

## Confirmed rules (supersede the older Forge memories and PPT)

- Seven fixed left slots map to actual MagicCircleManager dice instances, including normal dice and multiple dice of the same school. Three default starting dice remain. On open, select the first owned die and reveal the scroll; an existing pending session takes priority. Fully upgraded dice remain viewable.
- Selecting a die reveals its school icon and drops down the right scroll. The scroll has three material inputs, a possible-results placeholder, Enlighten button, and an embedded scrollable three-column bag (nine initial cells).
- Clicking a bag material fills the first empty input and reserves one inventory item. Clicking the input refunds it. Switching/closing refunds unused reservations exactly once.
- Any three materials currently have the same result pool and probabilities. Repeated materials and repeated generated outcomes are allowed. There are no recipe bonuses yet.
- The question-mark preview is temporary art, explicitly means possible results, and shows actual pool probabilities on hover.
- Enlighten permanently consumes the three reserved materials and generates ONE candidate. Click a candidate to highlight it only; click Meditate to commit it, then grow the white glowing link from the center icon to the candidate and play a small scale pulse on arrival. No hold-to-commit.
- Each die can complete three independent meditation rounds; each round allows up to three Enlighten draws, then choose one. Rejected candidates cost materials and remain dim in history. Committed candidates/lines remain.
- IMPORTANT correction: round is NOT quality. Each round independently configures gold/silver/bronze weights; defaults are gold1, silver3, bronze6 for ALL three rounds. Freeze pool and weights within a round. First draw quality, then uniformly draw an eligible affix within it. Empty quality pools are excluded and probabilities renormalized.
- Once a candidate exists, lock the die and prevent exit until Meditate commits. Exit stays clickable and shows “请先选择一个启迪并完成冥想”. After commit, continuing the same die or switching is allowed.
- Commit refunds any additional staged, unused materials. Commit happens synchronously before feedback animation. External Hide preserves pending session; reopening restores its die.

## Scene and authoring

- Saved scene: `Assets/Scenes/SampleScene.unity`, `Canvas_Main/Forge/Content/DesignRoot`.
- Source artwork: `Assets/Art/法术启迪界面`, `Assets/Art/第一批法术启迪图标第二版`. Original pixels retained; black school silhouettes displayed white using a dedicated existing AllIn1 UI shader material.
- `ForgeDesignLayout`: fixed 1920×1080 authored layout, uniformly fits viewport; backdrop covers remaining viewport.
- `ForgePanelMotion`: short eased scroll drop/fade, cancellable. `ForgeInspirationPanel` uses nine explicit anchors, gentle float, UI-only soft white `ForgeLinkGraphic` behind nodes.
- Embedded bag uses real grid+masked ScrollRect; `ForgeBagScrollbar` maps a fixed diamond directly to normalized scroll position, avoiding stretched/thumb-position bugs.
- Prefabs: `Assets/Prefab/ForgeUI/OptionUI_Meditation.prefab`, `ResUI_Meditation.prefab`. Old carousel/hold/world constellation scripts and old prefabs are no longer wired into the live scene.
- Editor migration utility: `Assets/Editor/MeditationUIBuilder.cs`, Tools/DiceWitch/Build Meditation UI. It rebuilds Content and sets default seven affix data; DO NOT casually rerun after hand-authoring layout or affix values (it resets them). Existing quality weights and inventory are preserved.
- Shared TooltipSystem's referenced text and panel graphics have raycastTarget disabled in scene; they previously intercepted UI clicks.

## Configuration

- `Assets/Data/Progression/ForgeQualityWeights.asset`: round1/round2/round3 weights (Inspector labels 铜权重/银权重/金权重).
- `Assets/Scripts/Progression/Data_Affix/qidi_001.asset` through `qidi_007.asset`; assigned to scene ForgeManager.allAffixes, replacing only the old test affix list. Initial materials remain 6+6, unchanged.
- Affix `tier` means QUALITY (Inspector explicitly labels 1铜/2银/3金); `ForgeSlot.tier` means committed ROUND. Retired unused affix `quality` and material `tag` fields removed to avoid two conflicting quality controls.
- `allowedSpellTypes` empty means every school and normal dice eligible. Future school-only affixes configure this explicitly. Lore schoolBackground is flavor, not a restriction.
- qidi001/002: 无名少年肖像（一/二）, copper, fixed settlement +1/+2.
- qidi003/004: 翠玉录（一/二）, silver, +3/+4.
- qidi005: 矮人的锅炉经, gold, +5.
- qidi006: 王尔德的贤者之石, gold, +6.
- qidi007: 米莱狄的鸽卜, silver, each actual physical-face-value change adds settlement+1 this player turn. Lore retained in separate fields.

## Settlement invariants

- Fixed/growing bonuses affect both attack damage and armor, not physical face values; spell copying uses physical values.
- qidi007 count lives on PhysicsDice; Initialize resets. Each player turn destroys/recreates dice. Both increases/decreases count once. Equal numeric faces, initial roll and intermediate animation frames do not count. BlackCoffin's post-landing adjustment does count.
- Settled result is a copy of raw face data; recompute forge contribution without compounding bonuses on repeated finalization or rethrows. Temporary bonuses are preserved. Existing mini/clone/ghost inheritance semantics unchanged.

## Validation

- Unity compile clean. Actual Unity UI test: 144 assertions through EventSystem raycasts/button clicks, including material reserve/remove/switch/close/commit refunds; three draws cap; no auto candidate selection; close tip and dice lock; reopen pending; double confirm/close; all3 rounds; other die independence; completed nodes/lines; interruption recovery; >9 bag resources and diamond top/bottom; ForgeState→MapState continuation.
- Actual Unity native backend/PhysicsDice: 27 assertions, independently one-hot quality per round, repeated outcomes, cap, commit, actual physical-change settlement and reset.
- Isolated actual-source backend: 41 assertions. Actual-source combat harness: 8 scenarios /596 assertions (native rendering stubbed); full roll/rethrow, duplicate physical faces, raw-face isolation, shared-SO isolation, BlackCoffin/Alchemy, ghosts, all fixed bonuses, school eligibility.
- Test scripts/results temporarily at `/tmp/MeditationLiveValidation.cs`, `/tmp/meditation-backend-20261027`, `/tmp/meditation-combat-tests`; preview `Temp/MeditationPreview20261027.png` (temporary test-play state, not saved gameplay).
- Returned to edit mode; timeScale1, GameView size index6 unchanged, scene clean/panel hidden. Test inventory and upgraded dice were discarded on exit. Runtime warnings during screenshots were capture-tool RenderTexture release warnings, not gameplay exceptions.

## 2026-10-30 — scale-only pointer feedback

User requested no rotation for the circular/square meditation buttons. Configured existing JuicyButtonEffect explicitly on all 22 authored buttons plus both dynamic prefabs (OptionUI_Meditation and ResUI_Meditation). hoverRotation=0, hoverScale1.05 /0.16s, pressScale0.96 /0.08s, clickPunchScale0.03 /0.16s. Global AutoBinder skips existing effects, so meditation settings persist for future spawned candidates and extra bag cells; global defaults unchanged.

MeditationUIBuilder.ConfigureScaleOnlyInteraction now applies these settings in ButtonAt and both prefab creators. Migration changed only button components/prefabs; did not rerun the full layout builder or overwrite hand-authored positions.

Unity runtime sampling verified fixed dice button, bag cell, newly instantiated option and extra material cell: hover1.050, press0.960, exit1.000, disable1.000; rotation0 degrees. Compilation clean and no runtime error logs. Restored edit mode; no gameplay data from preview saved. Source scene backup: Temp/MeditationBeforeScale20261030.unity.

## 2026-10-31 — independent floating nodes and commit-only links

- ShowForge selects the first owned die by default and opens its material scroll. Restoring a pending session still takes priority. Empty slots remain unselected.
- Widened inner left/right node spacing and gave the topmost node more floating clearance. Saved scene and MeditationUIBuilder use the same anchors. Did not rerun the full builder.
- ForgeLinkGraphic starts at the actual white spell icon center and follows the moving inspiration icon center. Removed rectangle-edge trimming, which previously left a visible gap. Lines remain behind icon artwork.
- Selection only highlights. Business commit/refund happens synchronously; input stays busy while a 0.5-second unscaled line reveal runs, followed by a 0.32-second 1→1.13→1 node pulse. Existing committed links remain visible; rejected candidates remain dim.
- New ForgeNodeMotion uses an independent ellipse for each inspiration, including committed/rejected history: major radius12–16 and minor8–12 design pixels, period3.8–6.2 seconds, independent orientation/phase/direction. Local System.Random uses a stable die+slot seed without affecting gameplay randomness. Refresh does not reset motion.
- An outer wrapper owns drift/appearance/commit feedback; the inner button keeps the existing scale-only pointer feedback. Hide/disable cancels visual feedback without undoing applied upgrades; reopening restores completed links.
- Actual Unity runtime validation passed 651 assertions: default selection/scroll, highlight without link, independent unscaled motion, refresh continuity, progressive link growth before pulse, actual rendered link endpoints, material refunds, duplicate confirm prevention, interruption/reopen and pending-die priority. Compilation clean; no runtime errors. Read-only independent code review found no blocking issues. Temporary harness: /tmp/MeditationMotionValidation20261031.cs; scene backup: Temp/MeditationBeforeMotion20261031.unity.

### Follow-up — central icon occlusion and quiet rejected history

- User reported the line showing through the central icon. Actual draw order was already correct (runtime line depth24, icon26); the sprite's transparent holes exposed the line below. ForgeLinkGraphic now suppresses the line inside the actual icon's ellipse and removes its inward start glow. Reveal progress still starts at center, and the visible start follows icon breathing. Do not restore outer-frame rectangular trimming, which creates a gap.
- Only rejected, dimmed history uses subdued motion (amplitude×0.08, speed×0.35, around1 design pixel). Current candidates and committed/highlighted nodes retain original drift. Transition smoothly without resetting phase; reopened history initializes directly at subdued amplitude.
- Unity compile passed; live preview verified unobstructed central glyph, normalized line start radius1.000, rejected radius0.967px on reopen and zero position jump on refresh. No scene/prefab changes needed; temporary play data discarded. Independent read-only review found no issue.

### Follow-up — links form a meditation chain

- Confirmed connection topology: school icon → first committed round → second committed round → third committed round. Later rounds never reconnect directly to the school icon or to rejected candidates.
- ForgeInspirationPanel binds links after the full node set is available. The source is the previous slotIndex's committed icon; round0 uses spellAnchor. If the previous committed node is absent, hide that link. New links begin inactive, so no incorrect center link flashes while rebuilding.
- Existing highlight-only selection, commit reveal then pulse, independent float, quiet rejected nodes and icon occlusion are retained. Links track both moving endpoints. No scene, prefab or gameplay data changes.
- Unity compile and live three-round animation checks passed, including refresh during reveal, switching dice, reopening, reversed history creation and rendered endpoints following moving icons. The first temporary harness mistakenly selected deferred-destroy inactive links during same-frame rebuild; rechecked active links and moving geometry successfully. Independent code review found no issue.

## 2026-11-06 — seven-layer background entrance and mouse parallax

- Source folder: `Assets/Art/法术启迪界面/法术启迪界面背景`. Seven original PNG layers replace the flattened Background image, preserving the authored UI/anchor positions. Draw order: 7背景 → 6云朵 → 5星星 → 4渐隐线 → 3小符号 → 2圆环 → 1大三角.
- Exact crop offsets in the original2660×1440 canvas: triangle(388,96), ring(604,151), symbols(558,184), fading lines(91,64), stars/clouds/base(0,0). Offline recomposition matched the original to mean0.236/255 RGB error before Unity color conversion. Original files are unchanged; import uncompressed/bilinear at4096 maximum.
- Linear rendering brightens transparent white strokes compared with the flattened sRGB artwork. Image alpha for stars/lines/symbols/ring/triangle is .55/.20/.22/.27/.46; base/clouds remain1. Gamma projects use1 when rebuilt. These are scene Image settings, not edited source pixels.
- Each moving background layer has a parallax parent and an independent Artwork child for entrance. The opaque base remains fixed. MouseParallaxUI uses six layers, reverse movement bounded by14×8 design pixels, far multiplier.2, follow2.8, zero delay. Cloud scale1.025 and background RectMask2D prevent edge seams. Foreground controls/nodes have no mouse parallax.
- Content owns LayeredSceneIntroAnimator with10 stages at .075-second spacing, lasting1.225 seconds: backdrop/clouds/stars/linework/ring/triangle, then left dice+center, prompt/actions, and scroll. Small fades/slides and2% shape settle; separate DiceEntrance/CenterEntrance/ActionsEntrance/ScrollEntrance/CloseEntrance wrappers avoid competing with icon breathing, independent node drift or ForgePanelMotion.
- New optional useUnscaledTime flags on the two shared components defaultfalse; only meditation enables them. Optional inputBlocker on LayeredSceneIntroAnimator defaultsnull. Meditation's transparent full-panel blocker prevents premature clicks, releases on completion/cancel/disable; restoreOnDisable=true restores poses for reopen. Existing gameplay commit/refund/pending-session rules unchanged.
- Editor utility `Assets/Editor/MeditationBackgroundBuilder.cs`, menu Tools/DiceWitch/Update Meditation Background Motion updates only these decorations/wrappers. Full MeditationUIBuilder invokes Configure too. Do not run the full UI builder for small art updates. Applying the background utility twice leaves7 images/6 moving layers/10 intro stages with no duplicate wrappers.
- Actual Unity verification passed44 checks: ordered fade stages, playback at timeScale0, real UI raycast blocker, completion and interrupted/repeated entrance, pose restoration, scroll readiness, unused-material refunds and two-round chained meditation. Native pointer sampling also showed bounded independent background offsets. Independent code review passed; compile clean. Temporary early harness timing/camera assumptions were corrected (use tween timeline for stage samples, actual Canvas camera for raycasts, allow auto-killed completed tweens).
- Saved SampleScene; exited Play, panel and blocker inactive, scene clean. Preview upgrades/materials discarded. Backup: Temp/MeditationBeforeLayeredBackground20261106.unity.

### Follow-up — cloud/star idle motion and gentle twinkle

- Cloud and star paths are now `Background/{6云朵,5星星}/Ambient/Artwork`: parallax owns the layer parent, new UIAmbientWander owns Ambient position/alpha, and the existing entrance owns Artwork. Original Artwork references and Image opacity remain unchanged.
- UIAmbientWander uses local System.Random, unscaled time and SmoothStep between bounded random targets. Clouds drift within±8×4 design pixels with10–18-second transitions; stars±4×2 with8–14-second transitions and independent seed. Startup begins at zero offset; disabling restores authored position/alpha.
- Stars' Ambient CanvasGroup softly varies between90% and100% over randomized2.8–4.2-second fades. It multiplies the existing .55 Artwork alpha and the entrance fade, never overriding them. Clouds do not change opacity. Existing cloud overflow margin covers combined idle and mouse movement.
- MeditationBackgroundBuilder.ConfigureAmbientLayer supports both future rebuilds and a targeted two-layer migration; no other background/foreground layout was rebuilt. Actual Unity sampling with parallax disabled and timeScale0 confirmed independent cloud(-2.75,1.46)/star(-.60,-.45) offsets after7s and star alpha.908–1.000. Passed15 runtime checks including bounds, independent animation ownership, entry/input completion and hide/reopen restoration; independent review and compile clean. Saved SampleScene, returned to edit mode. Backup: Temp/MeditationBeforeAmbient20261106.unity.

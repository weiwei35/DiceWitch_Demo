---
name: enemy-spine-animation-stage-2026-09-05
description: Reusable Spine animation path for enemy prefabs with safe death sequencing
type: project
date: 2026-09-05
---

# Enemy Spine Animation

- `EnemySpineAnimationDriver` is the reusable presentation component for world-space enemy Spine assets.
- It exposes the `SkeletonAnimation`, visual root, enemy UI `CanvasGroup`, `idle/attack/hurt` names, playback speed, transition duration, death fade duration, death end scale, and an optional full-body reference slot to hide.
- `idle` loops; `attack` plays once and player damage is applied only after the Spine track completes; `hurt` plays once.
- A new hit interrupts and restarts `hurt`. Only the final uninterrupted hit animation completes naturally.
- Lethal damage updates HP immediately and disables every target collider, but leaves the monster visible. The lethal `hurt` completes, then the Spine body and EnemyUI fade together while the body shrinks slightly. Reward, enemy-list removal, victory continuation, and destruction happen afterward.
- Damage packets queued against an already defeated enemy are skipped. Dead-but-fading enemies do not receive turn-start or attack actions.
- `Monster_001`, `Monster_002`, `Monster_003`, and `Monster_005` use Spine. Their former `Body` hierarchies are preserved inactive as `LegacyBody_Backup`; old Animator controllers, clips, and art assets are not deleted.
- The four current Spine exports share a consistent size basis. Their generated `SpineBody` transforms use approximately `0.399` local scale and individual center offsets fitted to the previous SpriteRenderer bounds.
- `Monster_003` uses `attack`; its exported `attack2` is intentionally unused.
- The Spine exports for `Monster_001`, `Monster_002`, and `Monster_005` left a full composite reference attachment visible in the setup pose while also rendering all layered body attachments, which caused apparent ghosting. Their driver now hides `幼苗巫师`, `洋葱守卫本体`, and `铁木戍卫本体` respectively. `Monster_003` was already authored correctly with its comparable root reference slot empty.
- `Monster_004` and `Monster_006` continue using the legacy Animator fallback until Spine assets exist.
- Current Spine exports need `idle`, `attack`, and `hurt`; no `die` clip is required because death uses the shared fade presentation.
- The project uses Linear color space, while the original Spine 3.8.75 atlas PNGs were exported with premultiplied alpha. Built-in Spine 3.8 flags that combination and it produces incorrect translucent edges.
- `SpineLinearAlphaAtlasTools` preserves each original PMA `skeleton.png`, generates `LinearAlpha/skeleton.png` with unpremultiplied RGB, enables `Alpha Is Transparency`, and switches the Spine material to `_STRAIGHT_ALPHA_INPUT`.
- The generated texture deliberately keeps the name `skeleton` in a child folder. Spine atlas pages resolve materials by texture name; a sibling named `skeleton_straight.png` causes missing runtime materials and magenta rendering.
- Use `DiceWitch/Spine 3.8.75 Compatibility/Normalize Atlases For Linear Color Space` to repair all monitored Spine atlases. Automatic repair is also enabled after future 3.8.75 JSON conversions.

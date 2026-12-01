---
name: battle-hand-roll-stage-2026-09-05
description: Player-round hand animation and result-facing dice launch sequence
type: project
date: 2026-09-05
---

# Battle Hand Roll Sequence

- The first round still waits for the authored battle-panel intro. Every player round then follows: `battle_handRoll` -> staggered dice launch -> all dice land -> settlement hooks -> opening spell reactions -> input unlock.
- `BattleManager.playerHandRollAnimator` references `Canvas_Main/Battle/PlayerUI/PlayerHand_Left`.
- `BattleManager.diceLaunchAnchor` references the `DiceLaunchAnchor` RectTransform under `PlayerHand_Left`. Designers can move this child to change the visual launch point without editing world coordinates.
- `battle_handRoll` is played from normalized time 0 and awaited by actual Animator state completion; its clip duration is not hard-coded. The Animator is disabled afterward to hold the authored final frame.
- Opening dice determine and prepare their result before becoming visible. They keep that result face orientation throughout the launch and do not use the old in-place spin animation.
- Dice launch from small scale, follow a short screen-up arc, grow with a slight overshoot, and start in final layout order with a small stagger.
- Gameplay settlement is deferred until every opening die has landed. `OnRollEnd`, forge hooks, `OnRollFinished`, elemental splitting, black-coffin responses, and other opening chains remain intact.
- Input, weak guides, hover/drag, and the end-turn button remain blocked through hand animation, launch, settlement, and opening responses.
- Mid-battle single dice, ghost rerolls, arcane rerolls, and spell-response flips keep their previous animation paths.
- `DiceThrower.ClearOldDice()` cancels the launch coroutine and disables any active hand Animator so leaving or ending battle mid-presentation cannot continue a hidden animation or leave the input lock state behind.
- Launch tuning is on `DiceThrower`: `launchFlightDuration`, `launchInterval`, `launchStartScale`, `launchArcHeight`, and `launchScaleOvershoot`.

# Level-based spell rewards — 2026-09-19

> Update 2026-09-24: carousel/layout and absent-XP details below are superseded by `project_stage_2026_09_24_reward_art_and_experience.md`. Mandatory batch and continuation rules remain valid.

## Agreed interaction

- Battle victory / event completion checks pending level rewards. Each level gained gives one mandatory spell assignment; all pending assignments finish before continuing. No skipping, banking, or automatic battle XP was added.
- One merged screen replaces the old draft -> separate dice selection flow. Left: current school and three candidates; right: seven-point dice carousel, including sealed/empty points.
- Each opportunity rolls three distinct spell candidates once. Switching dice and returning from comparison never rerolls them. Candidates may repeat across opportunities.
- Clicking a candidate replaces the three-choice area with current/new school comparison, Confirm and Back. The carousel remains usable in preview; only the current/before school changes when choosing another dice, while the pending new school stays fixed.
- Confirm applies to the currently selected valid dice and consumes exactly one opportunity. Same-school assignment is allowed and still consumes an opportunity. Locked and empty slots cannot be assigned.
- Assignment changes boundAbility/name only; PlayerDice identity, forge slots and inspiration history remain intact.
- If choices remain, keep the selected dice and roll the next three candidates. Otherwise invoke the saved continuation exactly once.

## Scene and prefab authoring

- Scene: `Assets/Scenes/SampleScene.unity`.
- New unified instance: `Canvas_Main/SelectUI_PopUp/LevelSpellRewardPanel`.
- Main editable prefab: `Assets/Prefab/3Pick1/LevelSpellRewardPanel.prefab`.
- Wheel item prefab: `Assets/Prefab/3Pick1/RewardDiceWheelSlot.prefab`.
- Uses existing school icons, six-face profile sprites, map level medallion and start-screen background, with a muted purple/paper palette. All functional references are explicitly serialized; no runtime UI construction fallback.
- `SpellDraftPanel` owns candidates/comparison presentation and button confirmation gating.
- `RewardDiceSelectionPanel` is now the carousel (no longer a second modal panel). `RewardDiceSlotButton` renders school, point number, sealed/empty state and forge tooltip.
- Carousel radius, center and duration are Inspector fields. Seven slots rotate cyclically with upright labels; only the selected slot expands its description. Confirm is gated during rotation.
- `DiceSchoolDisplay` shares school icon/name/description/dice-face rendering; `SpellDraftCard` extends it for selectable candidates. Face preview is illustrative (physical face index 5), not a roll/result calculation.
- Old `TargetSelectionState` was removed. Old `DiceAbility_Pick` / `dice_pick` prefabs are not used by the new screen.

## Progression and continuation

- `PlayerManager.AddLevels(int count)` increments currentLevel and PendingSpellSelections, refreshes HUD, and emits OnLevelRewardsChanged. It never opens reward UI immediately. This is the future experience-system entry point; experience amounts/thresholds are intentionally absent.
- `GameFlowController.CompleteRoom(Action continuation = null)` is the shared gate: pending > 0 -> one `SpellDraftState` owns the full batch; otherwise continue immediately (default MapState). Duplicate completion while drafting does not reset choices.
- `SpellDraftState` owns random candidates and validates target/candidate/count before applying. It decrements only after imprint and keeps the same state through the batch.
- Battle victory always invokes its completion event. The former BattleRoomSO.rewardAbilityDraft flag is hidden/retained for serialization and no longer controls progression. Pending levels are honored even in rooms whose old flag was false.
- Event completion now passes an optional next RoomDataSO into EventState. Event choices that trigger combat first settle level rewards, then enter the exact selected battle; they no longer close -> briefly map/draft -> immediately bypass it into battle.
- EventUIManager clears its completion callback before invoking it and hides on EventState exit. Existing HP/resource choice results still apply before continuation.

## Manual testing entry

1. Enter Play Mode and start the game.
2. Open **Tools > DiceWitch > Level Rewards > Test Upgrades**.
3. Set the number of levels, then click **提升等级，积累待选次数**.
4. During battle/event, finish the room to see the batch. On the map, use **在地图立即结算待选次数** to preview immediately.

The test window is Editor-only. Starting scene remains level 1, zero pending rewards; existing testAllSpellDice configuration was not changed. Directly editing the currentLevel field does not grant choices; use AddLevels/the test window.

## Verification

- Unity compilation passed without errors/warnings; runtime console had no errors. New UI hierarchy has no missing components.
- In-memory Play Mode checks covered: +2 levels -> 2 assignments; three distinct candidates; duplicate completion preserves current draft; comparison view; rotation input gate; target switching updates before-view and retains new school/candidates; Back preserves candidates/count.
- Sealed and empty slots cannot spend rewards. Same-school confirmation consumes exactly one. Dice identity and forge/inspiration references survive. Repeated confirmation does not consume the next opportunity. Next choice keeps selected point; final choice resumes map.
- Zero-pending completion skips UI; AddLevels does not interrupt map/event; event-end opens rewards; both no-level victory and victory with the retired flag disabled route correctly; event-to-battle waits for rewards and resumes the intended battle.
- Actual UI raycast checks passed for three choice cards, both navigation controls, selected medallion, Confirm and Back. Both modes visually inspected at 16:9.
- Temporary runtime data and helper objects were removed by exiting Play Mode. Final editor state: not playing, scene clean, level 1, pending 0, reward panel closed. Unrelated automatic scene-layout serialization was restored; previous project changes were preserved.
- Preview screenshots are in the Codex visualization directory as `level-reward-choices.png` and `level-reward-comparison.png`.

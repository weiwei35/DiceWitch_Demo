# Reward artwork and kill experience — 2026-09-24

Supersedes the carousel, temporary layout and missing-XP portions of `project_stage_2026_09_19_level_spell_rewards.md`. The prior mandatory reward-batch state flow remains in use.

## Confirmed interaction

- Use finalized artwork under `Assets/Art/法术升级界面` and its reference image. Seven fixed dice positions appear left to right along the top arc. The carousel, navigation buttons and rotation were removed.
- Three bottom cards show, top to bottom: dedicated 3D dice illustration, school icon, school name, school description. These illustrations do not change battle/map dice profiles or rotation animations.
- On a new reward batch, no dice is selected and no selection glow is shown. Hovering a valid dice shows its school/forge tooltip and temporary glow; hover never changes the target. Clicking selects it and retains the glow after pointer exit. Hovering another dice may show two glows, while only the clicked dice remains selected.
- Locked and empty positions remain visible but cannot be selected. Locked positions use the supplied chain/lock artwork.
- Candidate click opens two comparison cards. Clicking another top dice immediately changes the current-school card; the proposed new-school card remains fixed. Preview is allowed before selecting a dice, but Confirm remains disabled until a valid target is clicked.
- Back and target switching never reroll candidates. Confirmation consumes exactly one opportunity after assignment, including same-school assignment. All pending choices must finish before room continuation.
- After confirmation, the next opportunity in the same batch retains the clicked dice. A newly opened batch resets selection. Dice identity and forge records survive assignment.

## Experience and configuration

- Every currently authored enemy prefab (`Boss` and `Monster_001` through `Monster_009`) has `EnemyTarget.experienceReward = 5`.
- `BattleManager.RemoveEnemy` removes the registered enemy before awarding resources/experience or firing callbacks. Duplicate/reentrant removals cannot grant rewards again. XP is awarded with the existing finalized-death rewards, before testing final battle victory.
- `PlayerManager.AddExperience(int)` retains overflow, grants one level and one pending spell choice per crossed threshold, updates the HUD level fill, and emits the existing reward-change event. It never opens the reward panel immediately.
- The panel still opens through `GameFlowController.CompleteRoom` after battle/event completion. Existing event-to-battle continuation is unchanged. No event XP reward was added in this task; events can later use AddExperience/AddLevels.
- Shared progression asset: `Assets/Data/Progression/LevelProgression.asset`, explicitly referenced by the scene PlayerManager. `experiencePerLevel = 10`. Optional `experienceByLevel` entries represent 1→2, 2→3, etc.; missing levels use the shared default. Values are clamped to at least 1. This provides a data target for future table import without implementing an importer now.
- Manual level grants remain available through AddLevels. HUD levelProgress placeholder was replaced by currentExperience / ExperienceToNextLevel.
- Editor testing: **Tools > DiceWitch > Level Rewards > Test Upgrades** now supports adding XP, adding levels, and settling pending rewards from the map, with current XP/threshold shown.

## Authored assets and code

- Main prefab: `Assets/Prefab/3Pick1/LevelSpellRewardPanel.prefab`, existing scene instance and root/component IDs preserved.
- Slot prefab renamed with GUID preserved: `Assets/Prefab/3Pick1/RewardDiceSlot.prefab` (previously RewardDiceWheelSlot).
- Seven nested slot instances are explicitly referenced by RewardDiceSelectionPanel. Positions are editable directly in the prefab; no runtime instantiation or layout computation.
- RewardDiceSlotButton owns hover/selected glow and tooltip display. Slot prefab has JuicyButtonIgnore, so the global button binder does not rotate/scale its background independently of its icon/text.
- Choice cards use explicitly configured JuicyButtonEffect targeting the whole card, with modest scale feedback and zero hover rotation.
- SpellDraftPanel uses diceSelection (FormerlySerializedAs preserves the old field name), previousSchool/nextSchool comparison displays, and instructionText. The old separate current-school header was removed.
- DiceSpellSO.rewardDiceIcon is assigned on all 7 spell assets using the supplied 3D illustrations. DiceSchoolDisplay.originalDiceIcon is explicitly assigned for normal dice in comparisons.
- Existing ChillHuoSong_F_Regular SDF is used for reward text. Enabled multi-atlas support and added required glyphs to fix missing Chinese characters. New art was imported as single sprites with alpha, no mipmaps, and sufficient texture resolution.
- Source PNG art is unchanged. Stars use the supplied StarTrails art with reduced opacity. UI authored against the project's 1920×1080 canvas.

## Verification and final state

- Unity compilation: no errors or warnings; reward hierarchy has no missing scripts. Runtime checks produced no errors.
- Actual three-enemy battle: kill 1 => 5 XP, level 1, no reward UI; kill 2 => level 2, 0 XP, one pending choice, still in battle; kill 3 => 5 carried XP and reward UI after victory.
- Repeated lethal damage and a reentrant removal callback during XP notification awarded each enemy's XP/resources exactly once.
- Tested nonpositive XP, 25 XP with carried 5 (three levels), optional thresholds [5,15,20], overflow and default threshold fallback.
- Tested no initial selection, hover glow/tip without selection, persistent clicked glow, locked/empty targets, disabled confirmation with no target, comparison switching, fixed candidates on Back/duplicate completion, same-school assignment, duplicate Confirm, retained target within batch, identity/forge preservation, and unchanged slot positions.
- Full reward batch returns to map; a supplied continuation fires exactly once; zero-pending completion skips UI; new batch resets selection.
- Visually inspected candidates and comparison at 16:9. Real EventSystem raycasts reach all 7 slot images, all 3 card images and Confirm/Back buttons (with the canvas camera).
- Preview screenshots: Codex visualization directory `reward-art-choices-0924.png` and `reward-art-comparison-0924.png`. They use temporary Play Mode data with two unlocked dice to demonstrate locks; this data was not saved.
- Final editor state: not playing, clean SampleScene, level 1, XP 0, pending 0, reward Content closed. Existing `testAllSpellDice = true` setting preserved.
- Relative to this task's baseline, scene changes are only the progression asset reference and replacement of the placeholder progress value with currentExperience. All earlier uncommitted work was preserved.
- Task-specific pre-edit snapshots: `/tmp/dice-reward-2026-09-24-baseline`. Temporary verification code was run in memory, not added to Assets.

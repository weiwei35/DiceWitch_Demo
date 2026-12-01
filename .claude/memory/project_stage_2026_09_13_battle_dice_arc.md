# Battle dice arc — 2026-09-13

## Agreed behavior

- Replace the battle three-column grid with an upright-faced arc around the left hand's resting position, fixed independently of hand animation.
- Opening dice are centered with constant angular spacing; few dice use the central arc and more expand toward the ends.
- Consumed dice leave holes for the rest of the round. Existing dice never compact into those holes.
- Elemental mini dice retain the source position as one 2×3 group. Clone squads also inherit their source position.
- New independent dice such as ghosts take a vacant slot first (nearest center), otherwise extend at an end. A new round resets and centers all slots.

## Implementation and authoring

- `Assets/Scripts/Dice/DiceThrower.cs`: reserves round offsets and maps each runtime PhysicsDice to a slot. Split members share a slot, preserving ownership if a group later changes. Consumption releases ownership; slot coordinates remain until ClearOldDice / next launch.
- Opening flight, settled layout, ghost spawning and Elemental split all use this mapping. Standalone map dice bypass arc layout.
- `Assets/Scripts/Dice/SO/Ability/Ability_Clone.cs`: calls InheritBattleLayoutSlot on each spawned minion.
- `Assets/Scenes/SampleScene.unity`, DiceThrower component, **Battle Arc Layout**: center offset `(-20,-300)` relative to existing battleDiceContainer, radii `(285,210)`, angular step `30°`. Container remains at its original fixed position.
- Angles beyond ±90° extend horizontally outwards instead of wrapping below the hand. No screen-fit compression is performed for extreme additional dice counts.
- Old row-layout fields removed. Existing hitbox size, face scale, launch animation, response flow and intra-group spacing retained.

## Verification

- Unity compiled without errors or warnings. Real seven-spell Boss battle preview confirmed arc placement and Elemental grouping around the left hand.
- In-memory Play Mode checks passed for 1/3/6/7 opening dice; using a middle die preserved all survivor positions; a ghost filled that hole; a further ghost extended the full arc without moving existing dice.
- Forced Elemental six and Clone three confirmed counts and inherited slot centers. Partial Elemental consumption left other slots unchanged. Next round reset to a centered three-die arc.
- Standalone map die still rolled in place. Interrupting a launch cleaned all dice, subsequent launch recovered, and an empty round unlocked input.
- Final seven-spell preview: every dice center passed the actual UI hit-test (9/9 including three Elemental minis); drag return restored the original position.
- Temporary runtime checks and battle preview were removed by exiting Play Mode. Scene reloaded with saved settings; editor not playing and scene clean. Only arc-setting serialization retained from scene save (automatic unrelated layout serialization was removed).
- Clone regroup/single-survivor ownership was traced in code; actual lethal squad combat was not exercised by these checks.

# 2D Dice Runtime Refactor — 2026-09-05

## Decision

Battle and map dice no longer use a 3D model rendered through DiceCamera/RenderTexture/RawImage. Runtime presentation is direct Unity UI `Image` animation while the existing dice rules, spell sequencing, inspiration data, dragging, targeting, and elemental mini-die volley remain intact.

## Runtime architecture

- `Dice2DVisualProfileSO` owns six physical-face sprites, one UI roll animation clip, and a per-style visual scale.
- `Dice2DView` owns a fixed-size root hitbox plus a child `Image`. The child calls `SetNativeSize` as animation frames change, so source frames keep their original aspect/size while the root remains stable for layout and interaction.
- `PhysicsDice` remains the compatibility-facing gameplay controller. It now drives `Dice2DView` and keeps physical face index separate from gameplay face value.
- `DiceThrower` creates UI dice in an explicit `RectTransform` container and coordinates opening launch, use flight, compact layout, mini-dice layout, and ordered spell reactions.
- `DiceDragger` keeps the die in the tray during aiming. On a valid drop it locks input, flies a 2D visual to the target while the roll clip plays, arrives already showing the stored result face, then resolves the hit and reactions.

## Battle sequence

1. Play `battle_handRoll`.
2. Prepare every die's physical result without showing it.
3. Launch dice from the hand with staggered overlapping UI flights; play the 2D rolling animation during each flight.
4. At arrival, show the already-decided result face.
5. After all dice arrive, resolve opening spell effects and unlock player input.

For a normal use, the valid target is locked before flight. The die reaches the target already on its result face, resolves damage/armor, then triggers the existing reaction chain. Physical point changes still play their configured feedback even if the final point value is unchanged.

## Map sequence

- The map die uses its own visual profile and container.
- Idle physical face index is `5` (the sixth physical face); its gameplay value is `3` for the map distribution `1,1,2,2,3,3`.
- Click locks input, plays the 2D roll, reveals the result, waits `0.25s`, then starts pawn movement.
- Hover breathing scales the actual UI die.
- Exiting the map interaction cancels pending reveal/movement state and clears the standalone die safely.
- Standalone map dice are excluded from battle tray organization.

## Configuration

- Current fallback profile: `Assets/Data/DiceVisuals/Alchemy2DVisualProfile.asset`.
- Map profile: `Assets/Data/DiceVisuals/MapDice2DVisualProfile.asset`.
- Runtime prefab: `Assets/Prefab/Dice/Dice2D.prefab`.
- UI roll clip: `Assets/Animation/Dice/roll_炼金_UI.anim`.
- Each `DiceSpellSO` may assign a `visualProfile`; otherwise the normal/default profile is used.
- The ordinary fallback is exposed on `PlayerProgressionManager` and forwarded to `MagicCircleManager`.
- New SpriteRenderer-authored roll clips can be duplicated and rebound to UI Image through `Tools/DiceWitch/Dice 2D/Convert Selected Roll Clip To UI Image`; the source clip is preserved.

## Legacy status

Old 3D dice prefabs, models, materials, shaders, and RenderTextures remain in the project as unreferenced backup assets. The active scene no longer contains DiceCamera, map DiceCamera, DiceEnvironment, dice RawImage projection, Rigidbody, or Collider dependencies for runtime dice.

## Verification

- Unity recompile: no errors or warnings.
- Battle smoke test: three UI dice spawned, rolled with the UI animation, preserved native frame sizes, arrived on correct physical indexes/values, and unlocked after settlement.
- Map smoke test: idle index `5` displayed value `3`; roll completed in the map container without being reorganized into the battle tray.
- Unity console was clean after the final Play Mode smoke tests.

## Compact battle layout follow-up

- Main battle slot spacing is `140 px` horizontally and `112 px` vertically. Seven slots now span `280 × 224 px` instead of `300 × 284 px`, keeping the upper row farther from enemies.
- The horizontal value deliberately retains enough room for a visible `2×3` Elemental mini-dice cluster.
- Compact hitboxes may overlap slightly, so `DiceInputManager` resolves all hit dice and selects the one whose UI center is nearest to the pointer instead of depending on raycast/sibling order.

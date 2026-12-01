# Elemental Mini-Dice Volley Stage — 2026-09-05

## Final gameplay contract

- The Elemental spell still splits its physical result into that many one-point mini dice, capped at six and arranged in a compact 2×3 cluster.
- Dragging any member selects one valid target for the whole volley. Resolution always begins with `MiniDiceCluster.members[0]`, so the top-left die that inherits all inspirations acts first; remaining dice follow creation/layout order.
- Mini dice launch strictly one at a time. The next mini cannot launch until the previous hit and its response batch have completed.
- Every launched mini is an independent player dice use: it increments `diceUsedThisTurn`, fires player-use/status hooks, and supplies its own use order and remaining-dice count to damage modifiers.
- After each hit, Nature, Alchemy, Black Coffin, and Arcane spell dice each respond once. For this Elemental-only path, responses within the same shot batch play in parallel; the volley waits for the whole batch before continuing.
- If the locked enemy dies, the lethal mini's already-triggered response batch still completes, then the volley stops. Unfired mini dice remain in the tray, compact again, and may later lock a new target.
- Targeting the player follows the same volley rules; each launched one-point mini grants armor and triggers the same per-use response batch.
- From target lock until completion/early-stop layout has finished, dice input and the end-turn button remain disabled. No other player operation may be inserted.

## Implementation ownership

- `MiniDiceCluster` owns member order, shared target drag interaction, retained-member layout, and cluster volley state.
- `DiceThrower.ProcessElementVolley` owns the serialized launch loop, per-mini dice-use bookkeeping, parallel response batches, lethal stop, final layout, and input restoration.
- `DiceDragger.FlyAndHit(..., startSpellResponse: false)` performs the normal hit pipeline but lets the volley consume the mini without starting the normal sequential spell-response coroutine.

## Inspector tuning

- `DiceThrower.elementVolleyRepackDuration`: retained mini-dice compaction duration (default `0.12`).
- `DiceThrower.elementVolleyInterval`: pause after one response batch and before the next launch (default `0.06`).

## Verification baseline

- Unity 2022.3.62f3c1 compilation: zero errors.
- Six-mini enemy volley from a non-first dragged member: six independent uses, 20 HP → 14 HP, cluster exhausted, input/end turn restored only afterward.
- Lethal first shot with another enemy alive: one use, target death, response applied (Nature 3 → 4), five minis retained, input restored after compaction.
- Retained five-mini volley to an active player target: +5 armor, total use count advanced from one to six, cluster exhausted, input restored afterward.

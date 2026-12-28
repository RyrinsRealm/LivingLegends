# Question plan: Living Legends: the test.6 fixes (core 1.3.0-test.7)

Thread core-1.3-fix5. Written by the lead from its own lookups (2026-12-28). 4 questions. Ask in this order.

## Causes and facts found (game build 1326332, read with `_toolchain\cli\kfc\kfc.py`; Kiln docs in `_toolchain\docs`; SDK 33.34 XML)

1. **One hit breaks the tent (I, J).** `BlockPipeline.ToBlock(PropSpec)` in `core\Items.cs` drops `LooksLike` when a prop has a
   `Model`, so Kiln starts it from its plain floor prop. kiln.log: `proof-tent.prop ... clone of
   Prop_Destructible_Deco_Jar_01_A_Aztec`. That template's `Destructible.maxHealth` is 1. The bedroll starts from
   `Prop_Enemy_Camp_Bed_01_A` (20), the campfire from `Prop_Scavenger_Camp_Bonfire_01_On_Craftable` (40); the banner the tent
   names (`Prop_Ancients_Banner_Standing_01_A`) has 50. The game adds `Health` from `Destructible` when the first hit lands
   (`services\abilities.md` 910 to 914, `Combat.RawHit` XML), which is why god mode was refused before the hit.
   `PropBlock.TweakPlaced` and `BedBlock.TweakPlaced` set a field of the placed template (`modding\world-blocks.md` 64, 255);
   `Destructible.maxHealth` is a uint16, so 65,535 is the most. Untried by us.
2. **The stone ring isn't seen (H).** Not proven. All 96 of its triangles have normals pointing inwards (every other mesh in the
   five proof models agrees with its winding); its material is single-sided; the stones are 0.12 m high at the pack's height,
   while the ground 3 m away may be up to 0.6 m higher and had tall grass in the test shot. The real fire is 5.1 m high and
   3.8 m wide.
3. **The plant rule lets trees be.** `RoomBox.IsScatter` skips every `Scatter_` template. The game has 649, and they include its
   trees and stumps (`Scatter_Loot_Grassland_Above_Tree_01_e`, `..._Tree_Stump_01_c`), so test.6 can put a camp up through a
   tree. Not seen in a test. The twig bush is `LootPickup_Material_Wood_Bush_Twigs_b`, shown as `Pickup Material Wood Bush Twigs B`.
4. **The ground limit.** Two limits of 0.6 m: `CampPacks.Steepest` (a piece's ground against the pack's) and `RoomBox.MostOff`
   (a corner's ground against its piece's). Refusals in the test.4, test.5 and test.6 logs, once per log copy: pieces 0.63, 0.64,
   0.65, 0.65, 0.66, 0.7, 0.77, 0.81, 1, 1, 1.04, 1.5, 1.5; corners 0.65, 0.65, 0.66, 0.7, 0.73, 0.77, 0.91, 1, 1, 1, 1.06, 1.16,
   1.41, 1.5.
5. `legends test unfill` takes every Twigs, the player's own too.

## Q1
question: What should stand up to hits: only what comes out of a camp pack, or every placed thing a Living mod adds?
suggested: Camp pieces can't be broken; everything else gets normal furniture strength
option: Everything a Living mod adds can't be broken
option: Only fix the camp pieces, leave the rest at 1 health
why: The fault hits every placed thing with its own model, not just the tent: each one has 1 health. Furniture a player builds should still be breakable, like the game's own.
kiln-limit: yes (documented, untried by us: TweakPlaced on Destructible.maxHealth; most is 65,535, then god mode takes hold after the first hit)
standing: none

## Q2
question: Should bushes you can pick twigs from let a camp go up?
suggested: Yes, let the pickable twig bushes be, and make trees and stumps count again
option: No, twig bushes keep refusing a camp
option: Yes, and take the bush away when the camp goes up
why: Ferns and grass already let a camp up, and a twig bush looks the same to a player.
kiln-limit: no (names read from the game's templates)
standing: none

## Q3
question: How uneven may the ground be under a camp?
suggested: 1 m between the pieces, 0.75 m under one piece
option: Keep 0.6 m for both
option: 1 m for both
why: Many refusals in the last three tests were just over 0.6 m. Under the tent itself, higher ground pokes through the floor.
kiln-limit: no
standing: none

## Q4
question: What should stand in for the fire in the ghost?
suggested: The ring of stones made taller, with crossed logs about 2 m high
option: Only the ring of stones, fixed
option: A stand-in as big as the real 5 m fire
why: Low stones can vanish in grass or a small rise even when they draw correctly. The ground may now be 1 m higher at the fire (Q3), so 1 m logs could be buried too.
kiln-limit: no
standing: none

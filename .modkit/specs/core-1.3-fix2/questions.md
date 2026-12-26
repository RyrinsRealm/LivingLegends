# Question plan: Living Legends core 1.3.0 test.2 fixes: light, ground model, hip, camp pack, sizes

Thread core-1.3-fix2. Written by the spec interviewer. A fix build: 11 questions. Ask in this order.

Asked for (Marshall, through the lead): "fix spec please" after the in-game test of core 1.3.0-test.2 with
legends-items-proof 0.2.0-test.10 (`C:\Dev\Enshrouded\LivingLegends\.modkit\tests\1.3.0-test.2\RESULTS.md`). The real count
is 10 pass, 8 fail, H and M are fails written down as findings, U and V were not run (blocked by K and M), and W to g are
test.1 leftovers that were never part of test.2. This spec fixes them for core 1.3.0-test.3: still core 1.3.0, contract 1.5.
It is written as changes to `.modkit\specs\core-1.3-fix\SPEC.md` (PR 92, main 9cea040) and to
`C:\Dev\Enshrouded\_worktrees\LivingLegends-1.3\.modkit\specs\core-1.3-parts\SPEC.md`, as core-1.3-fix changed the parts spec.

Read: RESULTS.md and `evidence\kiln-1.log` (server), `kiln-2.log` (your PC, joined), `kiln-3.log` (your PC, solo, second start);
core `Items.cs`, `ItemsInGame.cs`, `Hip.cs`, `Packs.cs`, `PartsInGame.cs`, `LivingLegends.csproj` (Kiln.Sdk 0.2.0-dev.33.4);
`proof\LegendsItemsProof\LegendsItemsProofMod.cs`, `LegendsItemsProof.csproj` (Kiln.Sdk 33.34) and `blocks\`; core-1.3-fix's
SPEC.md, findings.md and questions.md; the parts SPEC.md; `C:\Dev\Enshrouded\LivingLanterns` (`CoreLink.cs`,
`Tracking\LanternTracking.cs`); Lampenfach 0.9.1 (`blocks\lampen.json`, `kiln.mod.json`, `assets\cook.json`,
`assets\gurtellaternen.py`), read only, its method followed, nothing of it copied.

Kiln checked: frostdev-ops/kiln main 9b74a8d (2026-12-26), docs sparse-cloned to the interviewer's scratchpad
`C:\Users\Marshall Sisler\AppData\Local\Temp\claude\s\538899280414\scratchpad\kilnsrc\kiln\docs`. Releases (`gh release
list`): 0.2.0-dev.33.35 (2026-12-25 23:09) is the newest; nothing after it. Its notes and 33.34's were read in full.
EnshroudedModKit origin/main 4e1c728: `docs\kiln-capability-index.md`, `docs\kiln-update-33.28.md`, `docs\kiln-update-33.33.md`.
Kiln.Api XML of SDK 33.4 and 33.34 in the NuGet cache. `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` rows 300 and 320
to 334. `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md`. The kiln CLI on this PC: `kiln catalog status`, `kiln catalog search`,
`kiln vfx info` (read only; `kiln catalog build` was not run, see finding 3).

Standing answers (project memory has no standing-rule ids, so the memory file names are used, as in core-1.3-fix):
kiln-limits-check-capability-index (say "documented, not seen in a client", never "no way"),
lampenfach-reference-mod (follow its method, never copy its code or models), core-1-3-test1-faults (items without a Light
stay copied from LooksLike on Content.Items, so the Belt Lantern keeps its per-item fuel: not re-asked),
release-test-setups (every test is solo and on the dedicated server: not asked), living-legends-project-rules (back up the
world before a test, no workarounds, ask before any outside send), legends-item-pipeline (a mod that is off loses its chest
stacks and placed props on a world; GUIDs are in saves), core-1-3-tent-and-camp-pack (the camp pack and walk-in tent are core
1.3.0's), and from the brief: no Kiln update without your yes, a fault that can't be fixed on this game build is said plainly,
nothing may slow, corrupt or damage the game or saves.

## Settled, no question (with the evidence)

1. **The light shows only from the second start: CONFIRMED.** `kiln-2.log` 1337: `blocks: legends-items-proof: vfx
   LegendsProof_Lantern-light is new to this game: it is kept for the next start, and shows nothing until then`; 1807:
   `vfx: unknown VFX e5785907... ignored`. `kiln-3.log` 846 and 1317 (second start): built and `registered`. Kiln
   `modding\blocks.md` 847: "A block in a data file is there from the first start. One from code is there from the next,
   because the game lists its VFX once, before mod code runs." Kiln.Sdk's bake (`modding\baked.md`) only bakes the mod's own
   `Blocks.Define` calls at build time; core defines the proof's light at run time from core's DLL, which the proof only
   references to compile, so no bake can see it. Fix (whatever Q1 picks): a held light's VFX is either a block in the item
   mod's own `blocks\*.json` or one of the game's VFX, never one core defines from code. 33.35's "own models in effects from
   the first start" is about model particles and changes nothing here.
2. **The light falls only forward: no direction exists to set.** Kiln's light is "One point light for the life of the
   effect" (`modding\schemas\kiln-vfx.md`: color, radius, brightness, lifetime, fadeIn, fadeOut, flicker, offset, fog; no
   cone, angle or direction), and "Kiln lights cast no shadows" (`modding\vfx.md`, Lights and fog), so the lantern's own
   model can't block it either. Ours (inference): a radius 8, brightness 1 point light at the grip lit only the nearest
   patch of wall. The fix is its strength (Q1). A light with a direction is Q2.
3. **The torch's own light values can't be read with Kiln's tools.** `kiln catalog search Tool_Torch01` finds the item;
   its hand template is `Visuals_Club_Fire_Wooden01_Torch` (components VfxComponent, ComfortProvider, Shelter, toggle
   state), whose game VFX `kiln vfx info` gives as 10 particles, 4 emitters, 7 parameters (6 unnamed: 1.0, false, 0.0, 0.5,
   15.0, 45.0; `distance` 0.05). No section of the catalog has a radius or brightness field. `kiln catalog build` was not
   run: the catalog it would rebuild (`%LOCALAPPDATA%\Kiln\catalog\client.json`, 2026-11-25, marked OUTDATED) is outside
   the game folder, but a rebuild reads the whole game and holds no light fields anyway. So the lantern is matched to the
   torch by eye in the game (Q1). For scale: Lampenfach's held lanterns use radius 10, 16 and 24 with brightness 1.4, 1.6 and
   1.8, flicker 0.25 to 0.05, fade 0.5 s, in its `blocks\lampen.json`; Kiln's own examples use brightness 3 to 4.
4. **The game-way drop lies as the torch: cause found in the game's data, fix untried (Q3).** A command drop (`Spawn.Item`,
   Kiln's generic pickup) showed our model, as Kiln.Api says an unset `VisualBlock.Dropped` does. The game's own drop of a
   torch-class tool goes another way: the catalog's item fields include `overridePickupEntity`, and the game has a torch
   pickup of its own, `LootPickup_Equipment_Weapon_Tool_Torch_01` (its own ModelResource, DestroyOnLoot, the lit torch's VFX).
   Ours (inference): our lantern, cloned from `Tool_Torch01` (`kiln-1.log` 1292), keeps that pickup entity. Kiln's docs never
   name `overridePickupEntity`.
5. **The game holds no food in anyone's hand.** Kiln `item-blocks.md` 50: "The game holds no model of a consumable in anyone's
   hand", and your word: "food is not shown in hand with any food". A held food needs `VisualBlock.Carry` (Kiln 33.28, item
   blocks only); core is on Kiln.Sdk 33.4 (Q5).
6. **Core's hip, NotOwner: what it means.** Kiln.Api (Kiln.World, 33.34): `AttachmentReason.NotOwner`, "The caller lacks
   authority over the relation or its owner has unloaded." `kiln-1.log` 3137 to 3143: the first hold was made inside the
   proof's `/proof hip on` command (the proof's mod context, through core's code) and ended 0.9 s later; the one core hung
   again from its own tick stayed until you left (3223), and `kiln-2.log` 1948 shows your game received the prop entity, yet
   nothing showed at the hip. Ours (inference): Kiln counts a relation as the mod whose code is running when it is made, so
   core must make every hip call from its own tick. Kiln `services\attachments.md`: point attachments' "rendering ... not yet
   checked in a game client"; `modding\controlled-creatures.md` 59: "Client joint rendering still needs observation". Q4.
7. **The proof's belt (places of your own): can't be drawn on this game build with Kiln 33.35.** On the server the proof
   refused itself: `Capabilities.Is(BodyPlaces.Capability)` is false there because places are "client drawing only; a server
   accepts the calls" (`kiln-1.log` 3176), so the proof should call `BodyPlaces.Set` on a server anyway. But your PC, which
   must draw it, says `visuals.body_places is unavailable: this game build's instance calls aren't verified (symbol-missing)`
   (`kiln-3.log` 2443), and 33.35 is the newest Kiln. `player-body.md`: experimental, "not yet seen in a real game".
   Hands-Free Lantern (Nexus 235) draws its belt lantern through ShroudForge and a native DLL, not Kiln: not ours to follow.
8. **The pack looks like a giant banner while placing: the proof's choice.** `proof-pack` has `LooksLike =
   Prop_Decoration_Ancients_Banner_Standing_01` and no model (`kiln-1.log` 1297, 1347: template clone of
   `Prop_Ancients_Banner_Standing_01_A`). Q8.
9. **Nothing of a camp picks up: cause not found.** The tent you placed yourself in your base had a Pick up prompt (G); the
   pieces core placed (outside a base on the server, K; solo, M) had none. `Build.PlaceProp` places "the way the game's
   building helper does" and sets UsedItem to the pack (`PartsInGame.cs` `PlacePiece`); Kiln `services\build.md` 86 to 100
   says a player-placed prop names "the placing player as parent until reload" and says nothing of the game's pick-up on
   props Kiln placed. Three differences, none proven: placed by Kiln not a player, outside a base, UsedItem another item. Q6.
10. **No room check: CONFIRMED.** `CampPacks.Unpack` asks only the mod's `Check`; `Build.PlaceProp` placed into rock (M).
    Kiln has `Queries.CheckBodyPlacement` (solid voxels and colliders in a box) and `Build.CheckPlacement` (an item's own
    placement box), both in Kiln.Sdk 33.4. Q7.
11. **The campfire vanished on the server only: cause not found.** `kiln-1.log` has no destroy line for it after the unpack
    (4562 to 4810: only entity 40081, the pack); your game created it (`kiln-2.log` 2520). Its template is a clone of
    `Prop_Scavenger_Camp_Bonfire_01_On_Craftable`; solo it stayed (M). Q10.
12. **The bedroll blocks the door: likely its starter's collision.** A bed with a model of its own "keeps its starter's
    collision" (`world-blocks.md` 288); the proof's own note says the mattress it starts from would lay the player across it
    (`LegendsItemsProofMod.cs` 50), so the mattress's collision runs across the tent while the model runs along it. The bag's
    starter must run the same way as its model. Q9 sets the sizes.
13. **The tent's front and back look alike.** Its back wall is a collider only (`colliders 4`, back at z -1.38); the model is
    open at both ends. The proof tent gets a closed back of its own fabric where that collider is. Part of Q9's model change.
14. **The test plan's own faults.** In the new steps every step is PASS or FAIL with what PASS looks like (H and M become real
    steps), and a step that needs an earlier one says so ("needs K"), so a blocked step is recorded not run. The kit counting
    findings as PASS, blocked as FAIL, and carrying test.1's steps W to g into test.2 are EnshroudedModKit faults, outside
    this mod: the lead reports them. U and V go into test.3 (your word).
15. **Kiln versions.** Test.2 ran Kiln 0.2.0-dev.33.35 on both the PC and the server; nothing newer exists. No Kiln update is
    needed for test.3.
16. **Living Lanterns.** It calls `Legends.Hip.Show` / `Hide` and gives its lantern a `Model`; its belt glow already uses the
    game's VFX `Prop_Buildings_Lantern_01_A_Wall_On`. Core keeps those calls' shape, so Lanterns needs no change whatever is
    picked, unless Q4 drops the hip (then Lanterns 1.0 stays off: it asks core for `hip-models`).

## Q1
question: The proof lantern was far too dim next to the game's torch (radius 8, brightness 1), and its light needed a second game start because core made it from code. Kiln's tools can't read the torch's own light numbers. How should the held light be set?
suggested: The proof lantern's light moves into the proof's own data file, so it shows from the first start, and core's held light names that light instead of making one (with a Flicker value added). Test.3 carries three proof lanterns with three strengths (about radius 10 brightness 2, radius 14 brightness 3, radius 18 brightness 4, warm orange, a little flicker); you hold each beside the game's torch at the same wall and pick, and Living Lanterns takes that number
option: The game's own wall-lantern light (`game:Prop_Buildings_Lantern_01_A_Wall_On`, which Living Lanterns already uses for its belt glow): a light the game made for a lantern, there from the first start, nothing to tune. Untried in a lantern held in the hand; its strength is unknown (none of its 11 settings has a name) and it may bring the wall lantern's glass glow with it
option: The game's torch light itself (`game:Visuals_Club_Fire_Wooden01_Torch`): exactly as bright as the torch, but its 10 flame particles burn out of the lantern. Untried in a held item
option: One stronger light only (radius 12, brightness 3) in the data file, no comparison lanterns
why: It decides what `HeldLightSpec` holds (a light name, flicker), which files the proof ships, how many proof lanterns test.3 has, and what the light step checks.
kiln-limit: no (checked: Kiln modding\blocks.md 847, a data-file VFX is there from the first start; modding\schemas\kiln-vfx.md, light fields incl. flicker; modding\vfx.md 230, "game:<name>" names a game VFX, and item-blocks.md 706, a held model with a game VFX in Kiln's own test; Lampenfach 0.9.1 holds a data-file light in the hand, seen in game per its model script; kiln-2.log 1337; Kiln 0.2.0-dev.33.35, newest)
standing: lampenfach-reference-mod (its method: lights in blocks\*.json named by the item's visual.vfx; nothing copied)

## Q2
question: You'd like two lantern types: a three-walled one that throws its light farther forward, and an open one that lights all round. Kiln has only one kind of light, a point light that shines the same way all round; it has no setting for a direction or a cone. What should the spec do?
suggested: Limit: core's held lights are all-round only, and the spec says why under Known Kiln limits. Both lantern types are Living Lanterns' to make, as two models with the light Kiln has; core and the proof prove one lantern
option: Limit, and the proof also gets a second model (an open lantern beside the three-walled one), both with the all-round light, so Living Lanterns starts from two proven models
option: Hold the three-walled lantern for a proof build once Kiln has a light with a direction: I'd ask for one on Kiln's GitHub (an outside send, only after your yes)
option: Drop the three-walled lantern
why: It decides whether `HeldLightSpec` gets any direction field (it can't, today), how many proof lanterns there are, and what Known Kiln limits says.
kiln-limit: yes (checked: Kiln modding\schemas\kiln-vfx.md "light: One point light", fields color, radius, brightness, lifetime, fadeIn, fadeOut, flicker, offset, fog, no direction; modding\vfx.md "Kiln lights cast no shadows"; release notes 33.34 and 33.35, nothing on lights; Kiln 0.2.0-dev.33.35, newest) Offer: limit the spec, hold for a proof build, or drop it
standing: kiln-limits-check-capability-index (said as documented: a point light only)

## Q3
question: A lantern dropped from your bag the game's way lay as the game's lit torch, while one dropped by the test command lay as our model. The game has a pickup of its own for a dropped torch, and our lantern, made from the torch, likely keeps it. How should the ground look be fixed?
suggested: Core sets Kiln's ground model (`Dropped`) on every held light, naming a model-only ground item core registers beside it (no recipe, never in a bag), Lampenfach's way, and test.3 drops a lantern the game's way again, solo and on the server. If it still lies as the torch, the cause is the torch's own pickup, and that comes back to you before release
option: Also clear the torch's own pickup on our item (Kiln's Tweak of the game field `overridePickupEntity`), so the game uses its plain pickup with our model. Kiln's docs never name that field, so nobody has tried it, and a wrong value could leave a dropped lantern without a pickup
option: Limit: a lantern dropped the game's way lies as the torch, under Known Kiln limits; the command drop and the hand show our model
why: It decides whether core registers a ground item beside each held light, which item fields core sets, and what the ground step checks.
kiln-limit: yes (checked: Kiln.Api SDK 33.4 and 33.34 `VisualBlock.Dropped`, "A game item, or an item of this mod, whose model this item shows lying on the ground", unset "lies on the ground as itself"; catalog item fields `overridePickupEntity`, `overridePickupModels`; template `LootPickup_Equipment_Weapon_Tool_Torch_01`; no Kiln page names overridePickupEntity; Lampenfach sets `dropped` to a model-only item, its in-game result not written in its files; Kiln 0.2.0-dev.33.35. Documented, not seen in a client) Offer: limit the spec, hold for test.3 as the proof, or drop the game-way ground look
standing: lampenfach-reference-mod

## Q4
question: Nothing showed at your hip either way. Kiln ended core's first hold with NotOwner (the hold was made inside the proof's command; one core made from its own tick stayed, yet nothing was drawn), and the proof's belt (Kiln's "places of your own") can't be drawn on this game build: your PC says its calls aren't verified (symbol-missing) on Kiln 33.35, the newest. Which way should the hip go?
suggested: Keep core's attachment route for test.3 with two changes: every Kiln call for the hip is made from core's own once-a-second tick, never inside another mod's command, and a new `legends hip` command lists each hold with Kiln's status and where the prop and your pelvis are. Test.3 then shows whether the lantern is held but not drawn, or not held. If it is held and not drawn, the hip is a Known Kiln limit on this game build and comes back to you before release. The proof's belt stays out of test.3 until a Kiln verifies places on this game build
option: Take the hip out of core 1.3.0 now (`hip-models` says no). Living Lanterns 1.0 then stays off, because it asks core for hip models
option: Hold the hip for Kiln's places of your own: nothing at the hip until a Kiln release verifies them on this game build; the proof's server check gets fixed meanwhile (a server takes the call though it can't draw)
why: It decides how `Legends.Hip` makes its calls, whether `legends hip` exists, what the hip steps check, and whether Lanterns 1.0 can turn on.
kiln-limit: yes (checked: Kiln.Api Kiln.World 33.34 `AttachmentReason.NotOwner`, "The caller lacks authority over the relation or its owner has unloaded"; services\attachments.md, point "rendering ... not yet checked in a game client"; modding\controlled-creatures.md 59, "Client joint rendering still needs observation"; player-body.md, places "not yet seen in a real game"; kiln-3.log 2443 symbol-missing; kiln-1.log 3137 to 3223; releases to 0.2.0-dev.33.35, nothing newer. Documented, not seen in a client; places can't be drawn on this game build) Offer: limit to the attachment route, hold for a Kiln that draws places, or drop the hip
standing: kiln-limits-check-capability-index (both routes named as documented, not seen in a client)

## Q5
question: Food never shows in the hand, and the game itself holds no food in anyone's hand. Kiln 33.28 added a way for a food of a mod's own (an item block with a "carry" setting), but core is built on Kiln's SDK 33.4. What should core 1.3.0 do?
suggested: Nothing in 1.3.0: a food shows nothing in the hand, written under Known Kiln limits, and the bread step only records it
option: Proof only, in test.3: the proof (already on SDK 33.34) gets a food item block with its own model and "carry", to see whether a held food shows at all. Core stays on 33.4; a core route waits for a later release
option: Move core to Kiln's SDK 33.35 and give foods a hand model through item blocks. Costs: core then refuses to load on any Kiln older than 33.35, for every player and server, and every Living mod stays off with it, which loses their placed beds and props and chest stacks on that world. A food item block also eats a status of its own, not the game bread's effect. A Kiln minimum raise: only with your yes
why: It decides core's Kiln SDK, whether the proof gets a food block, and what the bread step checks.
kiln-limit: yes (checked: Kiln item-blocks.md 50, "The game holds no model of a consumable in anyone's hand", `Carry` since 0.2.0-dev.33.28, item blocks only, and 94, `Feeds` names a status; Kiln.Api 33.34 `VisualBlock.Carry`; LivingLegends.csproj Kiln.Sdk 33.4; MODDING-LIMITS row 329; Kiln 0.2.0-dev.33.35. Not possible on core's SDK; documented and not seen in a client on 33.28 and newer) Offer: limit the spec, hold for a proof build, or drop it
standing: legends-item-pipeline (a mod that won't load loses its placed things and chest stacks on a world)

## Q6
question: No piece of a camp could be picked up, on the server or solo, so a camp can't be packed and U and V couldn't run. A tent you place yourself in your base does show Pick up; the pieces core places don't, and no Kiln page says why. How should a camp be packed up?
suggested: Both: a "Pack up" prompt (E) on the pack's first piece (the tent) through Kiln's prompts, with `legends camps pack [player name]` doing the same when Kiln refuses the prompt, so packing never waits on the game's pick-up; and test.3 checks the game's own pick-up on one piece core placed in a base and outside one, so we learn why it was refused
option: Only find the cause first: test.3 places single pieces in and outside a base, by you and by core, and the pack-up fix waits on that (U and V wait again)
option: Only the command, `legends camps pack`, no prompt
why: It decides how a camp packs up (core's own prompt and command, or the game's pick-up only), which tests U and V depend on, and what Living Lethargy's camp relies on.
kiln-limit: yes (checked: Kiln modding\offers.md, `Offers.TryAdd` on any entity, refused on entities with the game's own offer such as chests, benches and beds, words reach Kiln clients with content sync; Kiln.Api SDK 33.4 `Offers.TryAdd`; services\build.md 86 to 100 and 389, `PlaceProp` sets what dismantling gives back, nothing on the game's pick-up of props Kiln placed; MODDING-LIMITS row 320, a prompt on a bonfire unknown, give it a command too; Kiln 0.2.0-dev.33.35. Untried on our pieces) Offer: limit to the command, hold for test.3 as the proof, or drop pack-up from 1.3.0
standing: none

## Q7
question: A pack set against rock unpacked anyway, with the camp in the rock. Kiln can check a box for solid rock, walls and other props before anything goes down. How strict should the room check be?
suggested: Core checks each piece's box (its colliders, or the game item's own placement box for a bed or campfire) before any piece goes down; rock, a wall or another prop in a box refuses with "There's no room to unpack here." and the pack goes back to your bag. When Kiln can't tell (ground not loaded yet, check unavailable), it refuses too, with the same line
option: The same check, but when Kiln can't tell, unpack anyway
option: No core check: each mod's own `Check` decides, as now
why: It decides whether `CampPacks.Unpack` asks Kiln about room, what happens when Kiln can't answer, and what the no-room step checks.
kiln-limit: yes (checked: Kiln services\queries.md 220 to 250, `Queries.CheckBodyPlacement`, "a solid voxel or intersecting collider", `Unresolved` when it can't establish coverage, batch scanner on hosted build 27234833 and dedicated 27054986 and 27235125; services\build.md 850, `Build.CheckPlacement` gives an item's placement box and does not check "what occupies the spot"; both in Kiln.Api SDK 33.4; Kiln 0.2.0-dev.33.35. Documented, made for bodies, untried for a camp's pieces) Offer: limit to the mod's Check, hold for test.3 as the proof, or drop the room check
standing: none

## Q8
question: While you placed the pack it looked like the game's giant standing banner, because the proof pack copies that banner and has no model of its own. What should the pack look like while it's placed?
suggested: A small model of the proof's own, a rolled bundle about knee high, made in the proof's models-src like its lantern and tent
option: The game's Leather Bag (`Prop_Decoration_T3_Bag_Leather`): no model to make, but it brings the bag's own placing box
option: The game's Supply Sacks I (`Prop_Decoration_T1_Sacks_01`)
why: It decides the proof pack's look, model file and placing box, and what the unpack step's PASS shows.
kiln-limit: no (checked: kiln-1.log 1297 and 1347, the pack's template is a banner clone; core `ToBlock(PropSpec)`, a prop with a model of its own goes without Like, as the proof tent placed fine in G; catalog items `Prop_Decoration_T3_Bag_Leather` "Leather Bag", `Prop_Decoration_T1_Sacks_01` "Supply Sacks I"; Kiln 0.2.0-dev.33.35)
standing: lampenfach-reference-mod (our own model, nothing copied)

## Q9
question: The proof bed was too big for the tent, and you want sleeping bags the size of the game's bed: 1 m by 3 m (2 by 6 half-metre blocks). The tent is 3 m wide but only 2.86 m long inside, so a 3 m bag doesn't fit, and the bedroll's collision blocked the door. How should the tent and bag be sized?
suggested: The bag becomes 1 m by 3 m, made from the game's Camp Bed so its collision and lying spot run along the bag. The tent is stretched to 3.6 m long (same 3 m width and 2.06 m height), the bag lies along its left side with a 1 m walkway under the ridge, the back is closed with fabric so the front is plainly the open end, and the colliders and the pack's piece spots move with it. Test.3 then places a bag inside the tent again (H as a real step)
option: The whole tent scaled up evenly by a quarter (3.75 m wide, 3.6 m long, 2.6 m high), room for two bags side by side
option: Keep the tent as it is and make the bag shorter than the game's bed (1 m by 2.5 m)
why: It decides the proof tent's and bag's models and sizes, the tent's colliders, the pack's piece spots, and what steps G, H and the unpack step check.
kiln-limit: no (checked: Kiln world-blocks.md 288, a bed with a model of its own keeps its starter's collision and spot; parts spec rule 12, boxes up to 32 m a side; catalog `Prop_Decoration_Comfort1_T0_Bed_Cot` "Camp Bed"; MODDING-LIMITS row "Placing your own things inside a prop with colliders" untried, `Placement.Size` the next thing to try if the tent's outline blocks a bag; Kiln 0.2.0-dev.33.35)
standing: none

## Q10
question: On the server the campfire showed for half a second and then was gone for good; solo it stayed. The server's log shows no line for it going, so the cause isn't known. What should test.3 do about it?
suggested: Find it: `legends camps` says for each piece whether it still stands, and core logs a line when a piece of a camp is gone within a minute of unpacking. The proof campfire stays as it is. If it vanishes on the server again, it comes back to you before release with what the log shows
option: Also give test.3 a second proof campfire made from another game fire (the plain Fireplace, `Prop_Decoration_Comfort1_T0_Hearth_FirePlace`), to see whether it's the bonfire itself
option: Take the campfire out of the proof pack (tent and bedroll only)
why: It decides what `legends camps` and the log report, whether the proof gets a second campfire, and the unpack step's PASS on the server.
kiln-limit: yes (checked: kiln-1.log 4562 to 4810, no destroy line for the campfire; kiln-2.log 2520, your game created it; services\build.md 86, props outside a base are not kept over a restart, nothing about one vanishing at once; Kiln 0.2.0-dev.33.35. Cause untried and undocumented) Offer: limit to finding it in test.3, hold for a second proof campfire, or drop the campfire from the proof pack
standing: none

## Q11
question: Test.3 is again the build meant to become core 1.3.0. Should its test run every step again, or only what failed plus U and V?
suggested: Every step again, solo and on the server, the passes word for word: this fix changes how items, lights, props and packs go to Kiln, which the passing steps use too
option: Only the failed steps, U and V, and the hip-off step (it goes with the hip)
option: Only the failed steps, U and V
why: It decides which steps the spec lists for test.3 and whether test.2's passes count for the release.
kiln-limit: no
standing: release-test-setups (solo and the dedicated server, not asked)

## Lead's Nexus check (2026-12-26, filling the interviewer's Nexus gap)
Searched Nexus Enshrouded for light, lantern, torch, food, camp, tent (built-in browser).
- Kindle - Your Own Light (Nexus 501, Kiln): a point light on the character with Brightness, Radius, Color, Height, Forward offset, Flicker and Far Fade; no cone or direction. Matches finding 2 and Q2: Kiln mods have point lights only.
- Camp Tent (Nexus 457, EML-R Lua, not Kiln): a placeable game tent recovered by breaking it with a pickaxe or weapon, which gives back one tent item with a rolled-camp pickup model. Its own page says placement and persistence outside a base are untested. A data point for Q6 (pack up by breaking) and Q8 (a rolled-camp look).
- Food: only Food Buff Duration (Nexus 517); no mod shows held food. Matches finding 5.
- Belt Lanterns (Lampenfach, 451) and Hands-Free Lantern (235) were already read.

# Question plan: Living Legends core 1.3.0 test.3 fixes: camp room, hip, dropped lantern, tent size

Thread core-1.3-fix3. Written by the spec interviewer. A fix spec, no build: 9 questions. Ask in this order, camp first.

Asked for (Marshall, through the lead): "fix spec" for the four faults of the core 1.3.0-test.3 game test
(`C:\Dev\Enshrouded\LivingLegends\.modkit\tests\1.3.0-test.3\RESULTS.md`): J (no camp ever unpacked), E (hip lantern held
but not drawn), D (a lantern dropped the game's way lies as the torch) and H (tent too short and too low). Written as
changes to `.modkit\specs\core-1.3-fix2\SPEC.md` (the tested spec, main d8e3bc2), which in turn changes core-1.3-fix and
the parts spec. Expected numbers: core 1.3.0-test.4, contract 1.5, proof 0.2.0-test.12 (Q9).

Where this touches the Cade spec (`C:\Dev\Enshrouded\_worktrees\LivingLegends-cade-kit\.modkit\specs\core-cade-kit\`):
both change `CampPacks`. Settled by the owner through the lead: this spec is core 1.3.0-test.4 and covers unpacking only
(room check, ground, the pack's placing box, piece spots). Packing up, the full-bag order, a lost kit and the kit coming
back at world start are the Cade spec's, in a later build; nothing here changes `PackUp`, `PickedUp` or world-start
loss. The Cade spec's Q3 (its fixes as core 1.3.0-test.4) must be re-pointed to a later test number when it is asked.

Read: RESULTS.md with the D, E, H and J screenshots; core `PartsInGame.cs` (`RoomFor`, `PlacementBox`), `Items.cs`
(`ToBlock`, `GroundOf`), `Hip.cs`; proof `LegendsItemsProofMod.cs`, `blocks\`; LivingLanterns `CoreLink.cs`,
`LanternTracking.cs`, `.csproj`; core-1.3-fix2 SPEC.md and questions.md; Lampenfach 0.9.1 `blocks\lampen.json` (read
only, in an older scratchpad). Kiln: frostdev-ops/kiln main 85a154e (2026-12-26), newest release 0.2.0-dev.33.36
(2026-12-26 08:02, mod API 0.2.79; nothing newer): release notes 33.36; `modding\player-body.md`, `cosmetics.md`,
`item-blocks.md`, `world-blocks.md`, `schemas\kiln-blocks.md` (placement, carry, equipment slots);
`services\queries.md` (rays, body placement), `build.md` (overlaps, placement checks), `prop-geometry-and-attachments.md`,
`attachments.md`; `docs\re\content.md` 8.3 and `docs\re\models.md` (code search for `overridePickupEntity`). Kiln.Api XML
of SDK 33.4 and 33.34 in the NuGet cache (`PlacementBlock.Size`, `PropExtent`, `BodyPlacementCoverage`, `BodyPlaces`,
`ItemBlock.Tweak`, `VisualBlock.Dropped`). EnshroudedModKit origin/main d2275ad: `docs\kiln-capability-index.md`,
`docs\kiln-update-33.28.md`, `docs\kiln-update-33.33.md`. `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` rows 300,
320, 328 to 334, 355, 356.

Standing answers (project memory has no standing-rule ids, so the memory file names are used, as in fix and fix2):
kiln-limits-check-capability-index (say "documented, not seen in a client", never "no way"), lampenfach-reference-mod
(follow its method, never copy), legends-item-pipeline (a mod that won't load loses its chest stacks and placed props on
a world), release-test-setups (solo and the dedicated server, not asked), living-legends-project-rules (back up the
world before a test, no workarounds, ask before any outside send), spec-picks-in-full, and from the brief: no Kiln update
and no SDK move without his yes; nothing that could slow, corrupt or lose data.

## Settled, no question (with the evidence)

1. **The "torch head" on the lantern core drops is the game torch the next command dropped on the same spot.** Both
   test drops land `at Ryrin's feet` (`kiln-1.log` 3112; `kiln-2.log` 3275). Server shot D-1798328533863: the lantern box
   stands with a whole upright torch rising out of it, and the lead's note says "with the dropped torch standing in the
   same spot"; solo shot D-1798329672753 shows two objects for three drops. Our ground model has no flame (it is a
   model-only item, no VFX: `GroundOf`). Ours (inference): nothing to fix in core; step D drops the torch only after he
   has stepped 3 m away, so the two can't share a spot. Step D shows it.
2. **Why the game's drop lies as the torch.** The game's own drop of a torch spawns the torch's own pickup
   (`overridePickupEntity`), which brings its own model and flame; a command drop uses the game's plain pickup, which
   draws our `Dropped` model (step D: it does). Kiln `docs\re\content.md` 8.3: the pickup draws "a random override, else
   `iconModel`"; `docs\re\models.md` 440: "`overridePickupEntity` is null on weapons", and weapons drop as their own
   model. Our lantern starts from the torch (`Tool = Torch`), as Lampenfach's lanterns do (`tool.harvests: torch` plus
   `visual.dropped`); Lampenfach's files don't say how its game-way drop looks. Q7.
3. **Why every unpack was refused (core's `RoomFor`, read against Kiln's docs).**
   - Every piece is checked, and placed, at the pack's own height. The campfire is 4.3 m in front of the pack: on any
     rise its box starts below the ground, so its headroom rays hit soil (`VoxelObstruction`, twice).
   - The tent's box is checked for floor under its centre and four corners within 0.5 m (`VoxelSupportSamples`), with
     the feet lifted 0.25 m: its corners are 1.8 m out, so a slope of about 8 degrees already misses
     (`NoVoxelSupport`).
   - `InvalidHit` is "an answer of the game that cannot be read" (`services\queries.md`, ray reasons); Kiln names no
     cause, and core refuses on the first one.
   - "A prop's parts could not be followed" is the overlap check's reason: on a host, the model-box overlap is left
     unfinished by any prop Kiln can't measure (`prop-geometry-and-attachments.md`, Overlaps: "every unknown in a model
     query" leaves it incomplete). The collider-box overlap (`PropExtent.Collider`) decides such props by distance and
     works on a dedicated server too, but it is in Kiln.Sdk 33.34, not core's 33.4 (Q4).
   - Switching to Kiln's full check (`FullClearance`, held back until 33.36) is no fix: its volume check reads every
     half-metre cell the box touches, so a box resting on grass meets the ground.
4. **The pack's placing box can't be moved off the pack's middle.** `PlacementBlock.Size` is "width, height and depth:
   the box that has to be free to place it, standing on its floor. Its collision stays its starter's" (Kiln.Blocks XML
   33.4 and 33.34, `schemas\kiln-blocks.md` placement): no offset field. A box covering the camp needs the pieces' spots
   centred on the pack (the pack becomes the camp's middle). In Q1 and Q8.
5. **The proof keeps all three lantern strengths.** Removing Lantern 10 or 14 would turn any stack of them in a test
   world (his solo world included, until it is restored) into missing content, and Lantern 10 carries the kept id
   0xb313907d and the recipe. Every step that needs a lantern uses Lantern 18; Living Lanterns takes 18 (his pick, not
   asked again).
6. **O's forced piece 2.** O never reached piece 2 because the real check refused piece 1 first. Once J unpacks, O is run
   on the same spot as J, so piece 1 passes for real and the forced failure of piece 2 is what refuses.
7. **Joining across Kiln versions worked** (PC 33.36, server 33.35, test.3). Whether the server must move is Q4.
8. **How tall the character is.** No Kiln page gives the player's height; `cosmetics.md`'s ear region sits at 1.733 m in
   the rest pose, so the top of the head is about 1.85 to 1.9 m (inference). Test.3 shot H-1798329078323: head and
   shoulders through the roof of a 2.06 m tent. Q8 uses that.
9. **Hip attachments: held but never drawn.** Kiln kept the hold `Active` about 1 m from him (`kiln-1.log` 3409,
   `kiln-2.log` 3380) and nothing showed, solo and on the server. Kiln still says point attachments' rendering is "not
   yet checked in a game client" (`services\attachments.md`). Hands-Free Lantern (Nexus 235) draws its belt lantern with
   its own native DLL filling the equipped-visuals list, single player only: not a route for a Kiln mod. Q5.
10. **Known limit whatever Q5 picks, for a part in a place:** the character in the inventory and `Ui.CreateEntityPreview`
    show the body without the parts (Kiln 33.36 notes; `cosmetics.md`: not in the paper doll, creator or barber).

## Q1
question: No camp ever unpacked: core's own room check refused every place you tried, mostly because it checks every piece at the pack's height and needs flat ground under the tent's corners, and twice because Kiln couldn't answer. How should a camp find out it has room?
suggested: Both, each doing what it is good at. The pack's own placing box grows to cover the whole camp (tent, bag and fire, about 3.4 m wide and 7.4 m long), so the game's own ghost goes red while you place it wherever the camp won't fit; the pieces' spots are moved so the pack sits in the camp's middle. Core keeps a check of its own, fixed: each piece is set on the ground under its own spot, its box is checked for rock from just above that ground, and other things standing there are checked by their solid boxes, which also works on the server (that needs the newer Kiln of Q4)
option: Only the game's ghost: the big placing box, and core drops its own check. If the game's ghost doesn't count rock and ground (nobody has tried that), a camp can go into rock again, as in test.2
option: Only core's own check, fixed as above; the pack keeps its small placing box, so the ghost says nothing about the camp's room
option: No room check: unpack wherever the pack is placed, as in test.2; "Pack up" clears a bad camp
why: It decides whether `PropSpec` gets a placing size (`PlacementBlock.Size`) for the pack, whether the pack's piece offsets are re-centred, how `RoomFor` finds each piece's height (`Queries.GroundBelow`) and which overlap it uses (`PropExtent.Collider`, SDK 33.34), and what steps J, O and P check.
kiln-limit: yes (checked: world-blocks.md 79 and 80, the cursor's room box is the box around the colliders "unless `Placement.Size` says otherwise", and 222, "Not proven with a client: ... the cursor's ghost"; Kiln.Blocks XML 33.4 `PlacementBlock.Size`, no offset; services\build.md "Placement checks", Kiln's own check covers no-build zones and the playable area, "Not part of it: ... what occupies the spot, the slope a client's cursor sees", so whether the game's ghost counts rock is undocumented; services\queries.md `GroundBelow` (SDK 33.4) and body placement; prop-geometry-and-attachments.md Overlaps, collider boxes decide unknown props and work on a dedicated server; Kiln.Api 33.34 `PropExtent.Collider`, absent from 33.4; MODDING-LIMITS rows 332, 334; Kiln 0.2.0-dev.33.36. The big ghost box is untried with a client) Offer: limit to core's own check, hold the ghost box for test.4 as the proof, or drop the ghost box
standing: kiln-limits-check-capability-index

## Q2
question: On a slope the tent's corners or the campfire 4 m away sit higher or lower than the pack. If each piece is set on the ground under its own spot, how uneven may the ground be before the camp is refused?
suggested: Each piece goes on the ground under its own spot when that ground is within 0.6 m up or down of where the pack lies (about a gentle hillside); more than that refuses with "The ground here is too steep to unpack." and the pack goes back to your bag
option: Within 0.3 m only: nearly flat ground, fewer odd-looking camps, more refusals
option: Within 1 m: camps on steeper hills, with a tent end that may float or sink a little
option: Every piece at the pack's own height, as now (this is what refused test.3's campfire)
why: It decides the height limit and chat line in `CampPacks`/`RoomFor`, and the step that places a pack on a slope.
kiln-limit: no (checked: services\queries.md `Queries.GroundBelow`, "the first voxel surface below a point (a roof counts)", SDK 33.4, a tick-thread call like the body check; Kiln 0.2.0-dev.33.36)
standing: none

## Q3
question: Twice Kiln answered "can't tell" about the ground (an answer of the game it couldn't read), and once it couldn't measure something standing nearby. Core refused at once both times. What should happen when Kiln can't tell?
suggested: Ask again once a second for up to 5 seconds. If rock and ground are still unknown, refuse with "Couldn't check for room here; try again." and give the pack back. If only the things standing nearby can't be measured, unpack: the game's ghost already checked those when you placed the pack (Q1)
option: Ask again for up to 5 seconds, then refuse whatever is unknown
option: Refuse at once, as now
option: Ask again for up to 5 seconds, then unpack anyway, whatever is unknown
why: It decides `CampPacks.Room`'s retry and what a `null` answer does, the chat lines, and what J and P count as a FAIL.
kiln-limit: yes (checked: services\queries.md ray reasons, `InvalidHit` "an answer of the game that cannot be read", no cause or remedy given; body placement, `Unresolved` and `PendingBudget` "retry the complete check on a later tick"; prop-geometry-and-attachments.md, an unmeasured prop leaves a model overlap incomplete; Kiln 0.2.0-dev.33.36. Why the game's answer couldn't be read is undocumented) Offer: limit to refusing, hold for test.4 as the proof of the retry, or drop the retry
standing: none

## Q4
question: Two of these fixes need a newer Kiln than core is built on: the hip lantern drawn on your body (Q5) and the room check seeing things on the server (Q1). Core is built on Kiln 33.4; the proof already uses 33.34; your PC has 33.36 and the server 33.35. What should core and the server run?
suggested: Core moves to Kiln 33.34 (the proof's, same mod features as 33.36), and the server is updated to 33.36 with your yes, after the usual world backup. From then on core 1.3.0 needs Kiln 33.34 or newer on every PC and server
option: Core moves to 33.34, the server stays on 33.35: body parts are set on the server, which accepted the calls before 33.36, but whether a 33.35 server is enough for your game to draw them is untried
option: Core stays on 33.4 and the server stays: the hip lantern waits (Q5 can't draw it), and the server's room check still can't see things standing there
why: It decides core's `Kiln.Sdk`, the Kiln minimum in CONTRACT.md, the server set-up for test.4, and whether Q5's drawn hip and Q1's server overlap are possible at all.
kiln-limit: yes (checked: LivingLegends.csproj Kiln.Sdk 0.2.0-dev.33.4, proof 33.34, LivingLanterns 33.4; Kiln.Api 33.34 `BodyPlaces`, `PropExtent.Collider`, both missing in 33.4; player-body.md "What a mod needs", apiVersion 0.2.79, "A Kiln before 0.2.0-dev.33.34 does lose it" (places saved on the character); release notes 33.36, "Update your server first, then your game", mod API 0.2.79 unchanged, also fixes players getting another player's Steam ID on servers; MODDING-LIMITS row 355. A Kiln minimum raise means a player or server on an older Kiln can't load core, so every Living mod stays off there and loses its chest stacks and placed props) Offer: limit (core stays, the hip waits), hold for test.4 with the move, or drop the drawn hip
standing: legends-item-pipeline (a mod that won't load loses placed things and chest stacks); living-legends-project-rules (no Kiln update without his yes)

## Q5
question: The hip lantern was held but never drawn. Kiln 33.36 says "body parts in places of their own should now draw" (not yet seen in a real game). You suggested a body part at the hip that holds the lantern, and earlier the shield spot. Which way should the hip lantern go?
suggested: A place of our own at the hip plus a body part in it. The place is the spot (a "Hip" place), the part is the lantern model that sits there, fixed to the pelvis bone with its offset built into the model, so it moves with you and takes no slot. Core puts it on and takes it off from the server; it is saved with your character, so it is back by itself after a rejoin or a death, and others with Kiln see it. Core's old hang-a-prop way is dropped. Test.4 proves it, solo and on the server
option: The shield spot: the lantern becomes a shield-type item. Costs: it takes your shield slot, so no real shield (and a shield's block and parry, parry power 1.0 against 0.7 for a weapon); a shield is held on the left arm, and where the game shows a stowed shield (back or arm) and what two-handed weapons, bows and staffs do to it isn't in Kiln's docs: it needs an in-game look, and it is never at the hip. A light on a held shield is only in Kiln's lab test
option: A lower-body vanity piece with the lantern on the pelvis: no new slot, but it is drawn in place of your lower-body armour's look (your trousers' look goes), and Kiln says nothing of this has been drawn by a game client yet
option: A lower-body armour piece with the lantern in its look: takes the lower-body armour slot and its stats; same untried drawing
option: Keep trying the held prop (Kiln's attachments): Kiln holds it but no client has drawn one yet
why: It decides what `Legends.Hip.Show`/`Hide` do (`BodyPlaces.Set`/`Clear` with a `bodyPlaces` and `bodyParts` block, `look.attach: Pelvis`, rigid), whether `HipHold`, `KeepHip` and the rejoin re-hang go, what `legends hip` reports (`BodyPlaces.Of`), the proof's hip model, and steps E, F and G.
kiln-limit: yes (checked: release notes 33.36, "`bodyPlaces`, `bodyParts` with a `place`, and `bodyRegions` should now draw. Kiln had left them off on every game build", listed under "Not yet seen in a real game"; cosmetics.md "Parts in places of your own", a part with `place` adds to the character, `attach` a joint, `hiddenBy` equipment slots, and "Rigid", origin on the joint, y up, faces +z; player-body.md, set on the server, seen by players with Kiln and those who join later, saved with the character, kept but not drawn without the mod, lost once the character visits a Kiln before 33.34, players without Kiln see the game's body; the inventory and `Ui.CreateEntityPreview` show no parts (33.36 notes); item-blocks.md 35 `WeaponClass.Shield`, 52 carry styles, 74 and 706 a shield's held template on `ArmL` (lab only), 188 parry power 0.7, shields 1.0, 578 Block and Parry slots; schemas\kiln-blocks.md equipment slots include "shield"; cosmetics.md 9, a vanity piece "is drawn in place of the armour in the same slot", and "Nothing here has been drawn by a game client yet"; services\attachments.md, point rendering "not yet checked in a game client"; Hands-Free Lantern (Nexus 235) needs its own native DLL; MODDING-LIMITS rows 330, 355, 356; Kiln 0.2.0-dev.33.36. Documented, not seen in a client; where a stowed shield shows is not in Kiln's docs) Offer: limit to the place and part (needs Q4's move), hold the hip for test.4 as the proof, or drop the hip from core 1.3.0
standing: kiln-limits-check-capability-index (every route said as documented, not seen in a client); lampenfach-reference-mod (its belt lanterns were retired; its slot is light only)

lead-note (2026-12-27, Holster mods the owner sent): Holster 1.1.16 (Nexus 454) and Weapon Holster 1.3.4 (Nexus 413) both draw at the pelvis through the game's own slot renderer (SlotAttachment, slot 3 = Pelvis), from a native DLL: Holster's README says "Kiln alone cannot create Holster's equipment", and it spawns a display copy from a game visual template. Kiln's closest C# route to that renderer is CreatureVisuals (modding\creature-attachments.md: "the game's own slot renderer", seen on a wolf's Chest), documented for creatures only, players not named. Our test.3 hip used services\attachments.md point attachments of a placed prop ("rendering at a point ... not yet checked in a game client"), a different kind of object, which fits it being held and not drawn. Mention CreatureVisuals on the player as an untried option in Q5; the suggestion stays the place of our own.

owner-said (2026-12-27 00:32 UTC, cmsg_01EAd3pWUrccBpbVD9TKXAxY4WeDUMrRTpVC75LrgEEgWm and cmsg_01EAd3pWUrccBpbVD9TKXAxYStHEg9Sgio4cKmy5sKd1fU): "can test wire up the holstrer idea" / "so we try both". When Q5 comes up, ask it as: both in test.4, in the proof only: (a) a place of our own at the hip with the lantern part in it, (b) the Holster method through Kiln's own API, a CreatureVisualBlock on the player's Pelvis point (game's own slot renderer); pick which one Living Lanterns gets after the test. Owner's rule (cmsg_01EAd3pWUrccBpbVD9TKXAxYXL9kzBTu4QUTmNewZvhUkp): no plugin until Kiln releases tools. Never offer a native DLL; if Kiln refuses (b) on a player, it's a Kiln limit.
lead-note 2: Kiln.Api 33.34 Kiln.Blocks.xml: Blocks.Define(string, CreatureVisualBlock) with Model, Point ("exact stock slot name such as Chest"), Offset, Rotation, Scale; CreatureVisualHandle.Attach(EntityRef) "requests a visual on this live creature. Null for a stale creature, unready template, unsupported point or unavailable service"; CreatureVisualAttachment.Status Pending/Active/Ended, Change, Remove. Attach takes any EntityRef, so a player's entity can be tried with Point Pelvis; untried, players not documented. No native DLL needed for (b). The proof's test step logs Attach's null/Status and Capabilities.Why("attachments.visuals").

## Q6
question: With the place and part (Q5), who owns the spot at the hip? Today each Living mod can hang one thing of its own on a player, so two mods could both hang something at the same hip.
suggested: Core owns one hip spot that every Living mod uses, and holds one thing at a time: a mod that shows something there while another mod's is on is refused with why, and the log says whose it is. Each mod's data file names its own lantern model for core's spot; Living Lanterns keeps calling Show and Hide as now, naming its part instead of a prop
option: Core owns one hip spot, and the newest mod to show something wins; the older mod is told its model came off
option: Each mod makes its own spot; core only passes the calls on, and two mods can draw two things at one hip
why: It decides whether core ships a `bodyPlaces` block of its own (`living-legends:hip`), what `Legends.Hip.Show` answers when the spot is taken, and what Living Lanterns' own spec must change (a part with `place` in its data file).
kiln-limit: no (checked: cosmetics.md, "A place ... holds one part", "another mod can offer parts for yours by naming it `your-mod:place`; the part waits while that mod is missing"; player-body.md "Names", full names `mod-id:name`; core Hip.cs, one entry per mod and player today; LivingLanterns LanternTracking.cs 169, `Legends.Hip.Show(Id, player, CoreLink.HipLantern)`; Kiln 0.2.0-dev.33.36)
standing: none

## Q7
question: A lantern you drop from your bag still lies as the game's lit torch. The game drops a torch with a ground pickup of its own, and our lantern, made from the torch, keeps it; weapons have none and lie as their own model. (The "torch head" on the lantern the test command dropped was the game torch dropped on the same spot: settled, step D now drops it 3 m away.) What should core do?
suggested: Core clears the torch's own ground pickup on every held light, so the game uses its plain pickup, the one every weapon uses and the test command's drop already showed with our model and picked up fine. Nobody has tried clearing this field; test.4 drops and picks up a lantern the game's way, solo and on the server, in the test worlds only. If it still lies as the torch, or won't pick up, it is a Known Kiln limit and comes back to you before release
option: Limit: a lantern dropped from the bag lies as the torch, written under Known Kiln limits; it picks up as itself, and the hand and the command drop show ours
option: Try it in the proof only for test.4, and core takes it in a later build once seen
why: It decides whether `ItemPipeline.ToBlock` adds an item tweak for the pickup field on held lights, and what step D checks.
kiln-limit: yes (checked: Kiln.Blocks XML 33.4 `ItemBlock.Tweak`, "Game fields this block does not cover, set on the item it makes"; `VisualBlock.Dropped`; docs\re\content.md 8.3, the pickup's model is "a random override, else `iconModel`"; docs\re\models.md 440, "`overridePickupEntity` is null on weapons"; no Kiln page for modders names the field (code search); Lampenfach 0.9.1 starts its lanterns from the torch with `dropped` and no tweak, its ground look not written anywhere; Kiln 0.2.0-dev.33.36. Untried) Offer: limit the spec, hold for test.4 as the proof, or drop the game-way ground look
standing: lampenfach-reference-mod; legends-item-pipeline (tried in the test worlds only, backed up first)

## Q8
question: The tent is too short and too low: standing inside, your head and shoulders come through the roof (it is 3 m wide, 3.6 m long and 2.06 m at the ridge; your head is about 1.9 m up). How big should it be?
suggested: 3.2 m wide, 4.2 m long, 2.8 m at the ridge with 1.2 m side walls, so you stand under the ridge and a step either side of it with room to spare. The 3 m bag lies along the left side with a walkway beside it under the ridge; the colliders follow (back, both sides, the roof at 2.75 m); the campfire stays 2.5 m in front of the open end, and the pack's placing box (Q1) covers it all, about 3.4 m by 7.4 m
option: 3 m wide, 4 m long, 2.5 m at the ridge: smaller, you stand only right under the ridge
option: 3.6 m wide, 4.5 m long, 3 m at the ridge: room for a second bag along the right side
why: It decides the proof tent's model (remade in `models-src`), its four colliders, the pack's piece spots and placing size, and what steps H, I and J check.
kiln-limit: no (checked: world-blocks.md 80, up to 16 boxes, boxes only (a sloped roof is stopped by a flat box); parts spec rule 12, at most 32 m a side; Kiln has no player height (inferred from cosmetics.md's ear region at 1.733 m); test.3 H colliders work; Kiln 0.2.0-dev.33.36)
standing: none

## Q9
question: Test.4 is again the build meant to become core 1.3.0 (core 1.3.0-test.4, contract 1.5, proof 0.2.0-test.12). Steps F, I, K to N, P, U and V never ran, and O's second half was never reached. Should test.4 run every step again, or only what failed and never ran?
suggested: Every step again, A to V, solo and on the server, the passes as before: this changes core's Kiln, the hip, items and packs, which the passing steps use too. New: a pack placed on a gentle slope (Q2), the game's ghost refusing a camp against a wall (Q1), and the lantern dropped 3 m from the torch (D)
option: Only the failed and never-run steps, D to P, U and V, plus the new ones
option: Only the failed and never-run steps
why: It decides which steps the spec lists, and whether test.3's passes count for the release.
kiln-limit: no
standing: release-test-setups (solo and the dedicated server, not asked); living-legends-project-rules (back up both worlds first)

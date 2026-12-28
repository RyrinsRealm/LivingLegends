# Question plan: Living Legends core 1.3.0 test.4 fixes: camp room on the server, hip, dropped lantern

Thread core-1.3-fix4. Written by the spec interviewer. A narrow fix spec: 6 questions, one per message. Ask in this order,
the camp first.

Asked for (Marshall, through the lead): fixes after the in-game test core 1.3.0-test.4
(`C:\Dev\Enshrouded\LivingLegends\.modkit\tests\1.3.0-test.4\RESULTS.md`, server only: 10 pass, 5 fail B, D, H, J, W;
K to P, U, V, X to Z not run). Written as changes to `.modkit\specs\core-1.3-fix3\SPEC.md` ("the third fix spec",
locked and approved; its file and tests are not edited, only named as changed or retired). Still core 1.3.0, contract
1.5, core on Kiln.Sdk 0.2.0-dev.33.34. The proof is already 0.2.0-test.13 on main (PR 96, 429440f), so this build's proof
is 0.2.0-test.14. The Cade camp-kit spec (`C:\Dev\Enshrouded\_worktrees\LivingLegends-cade-kit`, PR 94) is on hold and
not touched; Q3 decides the order.

Read: RESULTS.md (all steps, notes, owner's words); `kiln-1.log` and `kiln-2.log` of test.4 (both Kiln
0.2.0-dev.33.40; the held lantern is a clone of `Tool_Torch01`, its `_Ground` item a clone of `Material_T1_Bones`);
core `PartsInGame.cs` `RoomFor` and `PlacementBox` (`RoomBox.MinHalf` 0.05), `Items.cs` 357 (the `overridePickupEntity`
tweak, `"none"`), `LivingLegends.csproj` (`KilnServices` has `Queries`); `Core130Fix3Tests.cs` 211 to 223; proof
`models-src\lanterns.py`, `models\proof-lantern-hip-part.glb` (bounds x -0.30 to -0.14: 16 cm wide, middle -0.22),
`blocks\proof-hip.json`, `blocks\proof-lights.json`; the third fix spec and its questions.md. Kiln: SDK 33.34
`Kiln.Queries.xml` (`VoxelLineOfSightBetween`, `VoxelSightResult`, `ShapeCast`, `GroundHeight`); frostdev-ops/kiln main
cef71dd (2026-12-28) `docs\kiln\services\queries.md` (rays, body placement coverage, ground height and shape casts),
`modding\item-blocks.md` (`VisualBlock.Dropped`, `Carry`, torches), `events.md`, `services\decisions.md`,
`services\items.md` (no event for a player's own drop from the bag; `ItemPickingUpEvent` is a walk-over pickup only);
local `_toolchain\docs` (`services\content.md` 1183, `overridePickupModels`); EnshroudedModKit
`docs\kiln-capability-index.md` and `docs\kiln-update-33.33.md`; `_workspace\MODDING-LIMITS.md` row 370. The lead's read
of Kiln's `BodyPlacement.cs` (f6f45b97) is taken as given.

Standing answers (project memory has no standing-rule ids, so memory file names are used, as in fix to fix3):
lantern-light-20, no-native-plugins, kiln-limits-check-capability-index, release-test-setups, living-legends-project-rules,
legends-item-pipeline, spec-picks-in-full, core-cade-kit-spec (its agreed test plan: test.4 server only, the next
build's solo round covers test.4's steps).

## Settled, no question (with the evidence)

1. **Held light radius 18 goes to 20** (standing: lantern-light-20). `blocks\proof-lights.json` `proof-light-18`
   radius 18 becomes 20; the item keeps its name `LegendsProof_Lantern18` and every step still uses it. This answers
   B's "too dim at a distance" note.
2. **The proof lantern's unlit sides and back get no fix** (standing: lantern-light-20, "Don't fix its looks"). This is
   the rest of B: shots B-1798420380003 and B-1798420380283 (dark glass from behind and the side). With 1 and 2, B needs
   no question; the lantern in the hand, its light on the walls and the floor all round matched.
3. **The proof tent gets no more fixes** (Marshall, RESULTS.md I note: "This tent is a stand-in: no more fixes to it").
   This covers H (helmet through a slope a step off the ridge, a gap between ridge box and side walls); the stepped
   colliders H's note proposed are not made. H's fault goes under Known Kiln limits as it stands (boxes only).
4. **The brightness slider and a moving torch light are parked for Living Lanterns** (standing: lantern-light-20). Out
   of scope.
5. **Why every unpack failed on the server.** `kiln-1.log` 5850: `coverage must include both voxel sample checks and
   use known flags (Parameter 'request')`, an `ArgumentOutOfRangeException` caught as can't tell, so every try waited
   5 s and gave the pack back. The lead read Kiln's validation: headroom-only can never be asked, and support runs
   first, so a support refusal says nothing about headroom. Q1.
6. **A ray that starts inside the ground is a hit.** Kiln `services\queries.md`: "An origin inside an occupied voxel is
   still a successful raw hit: its position can be the origin and its distance zero." So a headroom ray that starts
   below the ground at a corner reads as rock. Q2.
7. **The creature visual can't go on a player in this Kiln.** W: `proof: hip visual not attached to Ryrin: Kiln
   answered null; points none; attachments.visuals: yes` (`kiln-1.log` 6073): the service is up and the player has no
   attachment points. `modding\creature-attachments.md` documents creatures only. Core's place (E, F, G) passed.
   Q5.

## Q1
question: No camp unpacked on the server: Kiln 33.40 refuses the room check core asks for (rock overhead only), because Kiln now insists on checking the ground under the tent's corners too, and checks that first. On a slope that ground check fails before Kiln looks up at all. How should core check for rock above a camp piece?
suggested: Core stops using Kiln's body check and casts the same five rays itself, straight up through the piece's box at its middle and four corners, from just above the ground (0.3 m) to the top of the box (Kiln's voxel line-of-sight ray, one ray each from the shared 64 a step). Any ray that meets rock or ground is no room ("rock or ground in the way"); a ray Kiln can't answer is can't tell, asked again for up to 5 s as now. The ground under the piece, the 0.6 m too-steep rule, the check for things standing there and the 5-second retry stay as test.4 has them. This changes an approved rule and a locked test, which needs your OK
option: Ask Kiln's body check for both checks and keep its ground check: the code stays close to test.4, but the tent's corners need floor within 0.5 m, so it refuses slopes of about 8 degrees, as in test.3 (NoVoxelSupport); this also changes the locked test (it forbids the ground check)
option: Sweep the piece's whole box up from the ground with Kiln's shape cast (Kiln 33.28 and up): it would also catch a boulder between the corners, but it reads the game's half-metre cells, so uneven ground under the box can read as rock; nobody has tried it for this
why: It decides how `RoomFor` checks headroom (`Queries.VoxelLineOfSightBetween` against `Queries.CheckBodyPlacement` or `Queries.ShapeCast`), the third fix spec's rule 4 first bullet, and the locked test `Core130Fix3Tests.RoomCheckUsesTheGroundAndSolidBoxes`, which requires `Queries.CheckBodyPlacement(` and `BodyPlacementCoverage.VoxelHeadroomSamples` and forbids `BodyPlacementCoverage.VoxelSupportSamples`: with the suggested answer it is retired and a new test requires `Queries.VoxelLineOfSightBetween(` in the room check and forbids `Queries.CheckBodyPlacement(` there. Rays per try: 1 ground + 5 per piece (18 for the proof's three pieces). Each ray keeps a length of at least 0.05 m (`RoomBox.MinHalf`, as now), since Kiln throws on a ray whose two ends are the same.
kiln-limit: no (checked: SDK 33.34 `Kiln.Queries.xml` `Queries.VoxelLineOfSightBetween(from, to, options)`, since 0.2.0-dev.32.37, voxels only by default, "One ray of the step's shared budget", `Ok` false is nothing known, `Visible` false with `Obstruction` the first voxel surface, needs `queries.line_of_sight` (core's `KilnServices` has `Queries`), tick thread only, `ArgumentException` for equal ends; queries.md (kiln main cef71dd) body placement, "the centre and four corners each need a voxel floor within 0.5 m"; `Queries.ShapeCast` in SDK 33.34, "reads the game's half-metre cells: terrain and buildings", server world on the tick thread, untried by us; `kiln-1.log` 337, ray budget 64 a step; Kiln 0.2.0-dev.33.40. The voxel rays already answer on this server: `GroundBelow` got through in J)
standing: kiln-limits-check-capability-index; living-legends-project-rules (no workarounds)

## Q2
question: Each ray starts 0.3 m above the ground under the piece's middle. Kiln counts a ray that starts inside the ground as hitting rock, so where the ground under a corner of the tent rises more than 0.3 m above its middle (a slope of about 8 degrees under the tent), the camp reads as "rock in the way". Where should each ray start?
suggested: Each of the five rays starts 0.3 m above the ground under its own spot: core finds the ground under each corner first (four more ground rays a piece, 10 a piece, 30 a try for the proof's camp, within the 64 a step). A corner with no ground under it within reach counts as too steep, as a piece does now. Gentle slopes inside the 0.6 m limit then unpack
option: All five from the ground under the piece's middle, as the lead first wrote: fewest rays, and slopes over about 8 degrees under the tent are refused as rock
option: All five from the middle's ground, lifted 0.5 m instead of 0.3 m: no extra rays, slopes up to about 13 degrees pass, but rock or ground less than 0.5 m high inside the box is not seen
why: It decides where `RoomFor`'s rays start (one `GroundBelow` per sample or one per piece), the ray count per try, the lift, and whether step Z's gentle hillside can pass.
kiln-limit: no (checked: queries.md (kiln main cef71dd), rays, "An origin inside an occupied voxel is still a successful raw hit: its position can be the origin and its distance zero"; `Queries.GroundBelow` "the first voxel surface below a point (a roof counts)", already used by core; `kiln-1.log` 337, 64 rays and 500 microseconds a step; Kiln 0.2.0-dev.33.40)
standing: none

## Q3
question: The camp-kit work for Cade is also waiting to go into test.5, and it needs camps to unpack first. Should these fixes be a build of their own before it, or go in together?
suggested: A build of their own first: core 1.3.0-test.5 with proof 0.2.0-test.14. On the server it reruns what failed or couldn't run (J, K, L, M, N, O, P, U, V and Z), plus B (light 20) and E (the hip lantern's new spot), and D if Q4 changes it; solo it runs the whole list once, since test.4 ran on the server only. The camp kit then follows as test.6 on top of working camps
option: One build, test.5, with both these fixes and the camp kit: one test round, but if camps still don't unpack, the camp kit's steps can't run either
option: A build of its own first, server steps only; the solo round waits for the camp-kit build
why: It decides this spec's version numbers (core 1.3.0-test.5 or later, proof 0.2.0-test.14), which steps the spec lists for solo and the server, and whether the locked Cade spec, which names test.5, must be renumbered afterwards (not done by this spec).
kiln-limit: no
standing: release-test-setups (solo and the dedicated server); core-cade-kit-spec (test.4 was server only; the next build's solo round covers test.4's steps); build-start-pushes-main

## Q4
question: A lantern you drop from your bag still lies on the ground as the game's burning torch. Clearing the torch's own ground pickup (test.4's try) changed nothing, though it picks up as itself. Kiln has no way we know of to give a torch-based item its own look when it's dropped from the bag; the lanterns core drops itself are right. What should happen?
suggested: Write it down as a Known Kiln limit: a lantern dropped from the bag lies as the game's torch and picks up as itself. Core takes test.4's untried field change back out, since it changed nothing. Parked for Living Lanterns, and later a request to Kiln (only with your OK on the post)
option: Hold for a proof build: the proof alone tries one more of the game's fields (the item's own ground models) in test.5, in the test worlds only after their backups; nobody has tried it and no Kiln page for modders names it
option: Limit as suggested, but keep test.4's field change in core as it is
why: It decides whether the third fix spec's rule 9 tweak (`overridePickupEntity` = `"none"` in `ItemPipeline.ToBlock`) stays or goes, whether the proof gets a trial tweak, the Known Kiln limits line and MODDING-LIMITS row 370, and whether step D is run again.
kiln-limit: yes (checked: test.4 D, shot D-1798420599442 and its note; `Items.cs` 357; `kiln-1.log` 1300, Lantern14 a clone of `Tool_Torch01`; kiln main cef71dd `modding\item-blocks.md` `VisualBlock.Dropped` (the model a pickup made by the game's plain pickup shows), `Carry`; `events.md` and `services\decisions.md`, `ItemPickingUpEvent` only, no drop-from-bag event; `services\items.md`; local `services\content.md` 1183 names `overridePickupModels` only as part of copying another item's whole look; MODDING-LIMITS row 370; EnshroudedModKit kiln-capability-index.md, kiln-update-33.33.md: nothing on dropped looks; Kiln 0.2.0-dev.33.40. Untried beyond test.4's field) Offer: limit the spec, hold for a proof build, or drop the bag-drop look
standing: no-native-plugins (no plugin, Kiln's API only); legends-item-pipeline (tries in backed-up test worlds only); living-legends-project-rules (ask before any outside send)

## Q5
question: Your hip lantern worked the first way (core's own hip spot: on, back after a rejoin, off), and the second way (the game's creature visual on your pelvis) failed: Kiln found no attachment points on a player. Which way stays?
suggested: Core's own hip spot only. The proof drops the creature-visual way (its command, its model and its test steps W, X and Y), the creature visual on a player goes under Known Kiln limits, and Living Lanterns takes core's hip spot in its own later spec
option: Keep both in the proof: the creature visual waits in the proof for a later Kiln that gives players attachment points, still failing until then
why: It decides whether the proof keeps `proof hip visual on|off|status`, its `CreatureVisualBlock` and the `proof-hip-visual` model and cook step, whether steps W, X and Y stay, the KILN-COMMANDS.md rows, and which way the third fix spec's rule 8 says Living Lanterns takes.
kiln-limit: yes (checked: test.4 W, `kiln-1.log` 6073 "Kiln answered null; points none; attachments.visuals: yes"; SDK 33.34 `CreatureVisualHandle.Attach`, null for "a stale creature, unready template, unsupported point or unavailable service"; `modding\creature-attachments.md`, creatures only, players not named; E, F, G passed with `BodyPlaces`; Kiln 0.2.0-dev.33.40) Offer: limit to core's hip spot, hold the creature visual in the proof for a later Kiln, or drop it
standing: no-native-plugins (never a plugin for the hip); kiln-limits-check-capability-index

## Q6
question: The hip lantern sits half inside your right leg. The lantern is 16 cm wide and its middle is 22 cm out from your pelvis. How far out should it move?
suggested: 8 cm, to 30 cm out: its inner edge then sits where its middle was, just clear of the leg
option: 4 cm, to 26 cm out: closer to the body, a little still in the leg when you walk
option: 6 cm, to 28 cm out
why: It decides `hip_part`'s x in the proof's `models-src\lanterns.py` (now `x - 0.22`), the rebuilt `models\proof-lantern-hip-part.glb` and its cooked files, and the number the third fix spec's rule 8 gives (x -0.22).
kiln-limit: no (checked: `models\proof-lantern-hip-part.glb` bounds x -0.30 to -0.14; RESULTS.md E note "Its inner half sits in the leg: move the part a few cm outward"; rule 8, no side over 0.45 m)
standing: none

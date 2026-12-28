# Interview: Living Legends core 1.3.0 test.4 fixes: camp room on the server, hip, dropped lantern

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-27 21:05 -05:00 · asked
question: How should core check for rock above a camp piece, now that Kiln 33.40 won't run its headroom check without its ground check first?
suggested: Core casts the five upward rays itself with Queries.VoxelLineOfSightBetween; changes fix3 rule 4 and retires the locked test RoomCheckUsesTheGroundAndSolidBoxes
option: Ask Kiln's body check for both checks and keep its ground check (refuses slopes, as in test.3)
option: Sweep the whole box with Queries.ShapeCast (untried)
why: Kiln checks the ground under the corners first and stops there, so on a slope it never looks for rock overhead.
plan: Q1

### Q1 · 2026-12-27 21:08 -05:00 · answered
answer: Core casts the five upward rays itself with Queries.VoxelLineOfSightBetween; fix3 rule 4's body check and the locked test RoomCheckUsesTheGroundAndSolidBoxes are replaced (Marshall: 'ok a', after asking whether the check is needed)
by: Owner

### Q2 · 2026-12-27 21:08 -05:00 · asked
question: Where should each upward ray start?
suggested: 0.3 m above the ground under its own spot (a GroundBelow per sample, 10 rays a piece); a corner whose ground is more than 0.6 m above or below the piece's own ground counts as no room, so a boulder's top never reads as ground
option: All five from the ground under the piece's middle, lifted 0.3 m (slopes over about 8 degrees under the tent refused)
option: All five from the middle's ground, lifted 0.5 m (slopes to about 13 degrees; rock under 0.5 m high not seen)
why: Kiln counts a ray that starts inside the ground as a hit, so where the rays start decides whether step Z's gentle hillside can pass.
plan: Q2

### Q2 · 2026-12-27 21:09 -05:00 · answered
answer: Each ray starts 0.3 m above the ground under its own spot (a GroundBelow per sample); a sample whose ground is more than 0.6 m above or below the piece's own ground is no room
by: Owner

### Q3 · 2026-12-27 21:09 -05:00 · asked
question: Should these fixes be a build of their own before the camp kit, or go in together?
suggested: Own build first: core 1.3.0-test.5 with proof 0.2.0-test.14; server reruns J,K,L,M,N,O,P,U,V,Z plus B and E (and D if Q4 changes it); solo runs the whole list once; the camp kit follows as test.6
option: One build, test.5, with these fixes and the camp kit
option: Own build first, server steps only; solo waits for the camp-kit build
why: The camp kit needs camps to unpack, and the locked camp-kit spec names test.5 so it would be renumbered.
plan: Q3

### Q3 · 2026-12-27 21:09 -05:00 · answered
answer: Own build first: core 1.3.0-test.5 with proof 0.2.0-test.14; server reruns J,K,L,M,N,O,P,U,V,Z plus B and E (and D if Q4 changes it); solo runs the whole list once; the camp kit follows as test.6 with its own solo steps (Marshall: 'im aware of cost, a', after being told this replaces the one-solo-pass plan)
by: Owner

### Q4 · 2026-12-27 21:09 -05:00 · asked
question: A lantern dropped from the bag still lies as the game's torch. What should happen?
suggested: Known Kiln limit: it lies as the torch and picks up as itself; core takes test.4's overridePickupEntity change back out; parked for Living Lanterns, Kiln ask later only with Marshall's OK
option: Hold for a proof build that tries the item's own ground models field in test.5 (untried)
option: Limit as suggested, but keep test.4's field change in core
why: Kiln has no documented drop-from-bag event or dropped look for a torch-based item; test.4's field change did nothing.
kiln-limit: yes
plan: Q4

### Q4 · 2026-12-27 21:11 -05:00 · answered
answer: Known Kiln limit: it lies as the torch and picks up as itself; core takes test.4's overridePickupEntity change back out; parked for Living Lanterns, Kiln ask later only with Marshall's OK (Marshall: 'use your picks for rest' while Q4 was open)
by: Owner

### picks · 2026-12-27 21:11 -05:00
The owner said to use the lead's picks for the rest.

### Q5 · 2026-12-27 21:11 -05:00 · asked
question: The hip lantern worked core's own way and failed the creature-visual way. Which way stays?
suggested: Core's own hip spot only; the proof drops the creature-visual way (command, model, cook step, steps W, X, Y); creature visual on a player goes under Known Kiln limits; Living Lanterns takes core's hip spot in its own spec
option: Keep both in the proof; the creature visual waits for a later Kiln
why: Kiln found no attachment points on a player; core's own spot passed E, F and G.
kiln-limit: yes
plan: Q5

### Q5 · 2026-12-27 21:11 -05:00 · answered
answer: Core's own hip spot only; the proof drops the creature-visual way (command, model, cook step, steps W, X, Y); creature visual on a player goes under Known Kiln limits; Living Lanterns takes core's hip spot in its own spec
by: picks

### Q6 · 2026-12-27 21:11 -05:00 · asked
question: How far out should the hip lantern move from the leg?
suggested: 8 cm, from x - 0.22 to x - 0.30: its inner edge sits where its middle was, clear of the leg
option: 4 cm, to x - 0.26
option: 6 cm, to x - 0.28
why: The 16 cm lantern sits with its inner half in the leg.
plan: Q6

### Q6 · 2026-12-27 21:11 -05:00 · answered
answer: 8 cm, from x - 0.22 to x - 0.30: its inner edge sits where its middle was, clear of the leg
by: picks

# Interview: Living Legends core 1.3.0 test.2 fixes: light, ground model, hip, camp pack, sizes

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-25 23:35 -05:00 · asked
question: The proof lantern was far too dim next to the game's torch and needed a second game start. How should the held light be set?
suggested: Light moves into the proof's own data file (shows from the first start); test.3 carries three proof lanterns of three strengths and you pick one by eye beside the torch
option: The game's own wall-lantern light
option: The game's torch light itself
option: One stronger light only, no comparison
why: It decides what HeldLightSpec holds, which files the proof ships, how many proof lanterns test.3 has, and what the light step checks.
plan: Q1

### Q1 · 2026-12-26 16:22 -05:00 · answered
answer: Light moves into the proof's own data file (shows from the first start); test.3 carries three proof lanterns of three strengths and Marshall picks one by eye beside the torch
by: Owner

### Q2 · 2026-12-26 16:22 -05:00 · asked
question: Kiln has only all-round point lights. What should the spec do about a three-walled lantern that throws light forward?
suggested: Limit: core's held lights are all-round only, under Known Kiln limits. Both lantern types are Living Lanterns' to make as two models with the light Kiln has; core and the proof prove one lantern
option: Limit, and the proof also gets a second (open) lantern model, both all-round light
option: Hold the three-walled lantern for a proof build once Kiln has a directional light; ask Kiln on GitHub only after Marshall's yes
option: Drop the three-walled lantern
why: It decides whether HeldLightSpec gets a direction field (it can't today), how many proof lanterns there are, and what Known Kiln limits says.
kiln-limit: yes
plan: Q2

### Q2 · 2026-12-26 16:23 -05:00 · answered
answer: Limit: core's held lights are all-round only, under Known Kiln limits. Both lantern types are Living Lanterns' to make as two models with the light Kiln has; core and the proof prove one lantern (Marshall: take your recommendations)
by: Owner

### picks · 2026-12-26 16:23 -05:00
The owner said to use the lead's picks for the rest.

### Q3 · 2026-12-26 16:23 -05:00 · asked
question: A lantern dropped from your bag the game's way lay as the game's lit torch, while one dropped by the test command lay as our model. The game has a pickup of its own for a dropped torch, and our lantern, made from the torch, likely keeps it. How should the ground look be fixed?
suggested: Core sets Kiln's ground model (`Dropped`) on every held light, naming a model-only ground item core registers beside it (no recipe, never in a bag), Lampenfach's way, and test.3 drops a lantern the game's way again, solo and on the server. If it still lies as the torch, the cause is the torch's own pickup, and that comes back to you before release
option: Also clear the torch's own pickup on our item (Kiln's Tweak of the game field `overridePickupEntity`), so the game uses its plain pickup with our model. Kiln's docs never name that field, so nobody has tried it, and a wrong value could leave a dropped lantern without a pickup
option: Limit: a lantern dropped the game's way lies as the torch, under Known Kiln limits; the command drop and the hand show our model
why: It decides whether core registers a ground item beside each held light, which item fields core sets, and what the ground step checks.
kiln-limit: yes
plan: Q3

### Q3 · 2026-12-26 16:23 -05:00 · answered
answer: Core sets Kiln's ground model (`Dropped`) on every held light, naming a model-only ground item core registers beside it (no recipe, never in a bag), Lampenfach's way, and test.3 drops a lantern the game's way again, solo and on the server. If it still lies as the torch, the cause is the torch's own pickup, and that comes back to you before release
by: picks

### Q4 · 2026-12-26 16:23 -05:00 · asked
question: Nothing showed at your hip either way. Kiln ended core's first hold with NotOwner (the hold was made inside the proof's command; one core made from its own tick stayed, yet nothing was drawn), and the proof's belt (Kiln's "places of your own") can't be drawn on this game build: your PC says its calls aren't verified (symbol-missing) on Kiln 33.35, the newest. Which way should the hip go?
suggested: Keep core's attachment route for test.3 with two changes: every Kiln call for the hip is made from core's own once-a-second tick, never inside another mod's command, and a new `legends hip` command lists each hold with Kiln's status and where the prop and your pelvis are. Test.3 then shows whether the lantern is held but not drawn, or not held. If it is held and not drawn, the hip is a Known Kiln limit on this game build and comes back to you before release. The proof's belt stays out of test.3 until a Kiln verifies places on this game build
option: Take the hip out of core 1.3.0 now (`hip-models` says no). Living Lanterns 1.0 then stays off, because it asks core for hip models
option: Hold the hip for Kiln's places of your own: nothing at the hip until a Kiln release verifies them on this game build; the proof's server check gets fixed meanwhile (a server takes the call though it can't draw)
why: It decides how `Legends.Hip` makes its calls, whether `legends hip` exists, what the hip steps check, and whether Lanterns 1.0 can turn on.
kiln-limit: yes
plan: Q4

### Q4 · 2026-12-26 16:23 -05:00 · answered
answer: Keep core's attachment route for test.3 with two changes: every Kiln call for the hip is made from core's own once-a-second tick, never inside another mod's command, and a new `legends hip` command lists each hold with Kiln's status and where the prop and your pelvis are. Test.3 then shows whether the lantern is held but not drawn, or not held. If it is held and not drawn, the hip is a Known Kiln limit on this game build and comes back to you before release. The proof's belt stays out of test.3 until a Kiln verifies places on this game build
by: picks

### Q5 · 2026-12-26 16:23 -05:00 · asked
question: Food never shows in the hand, and the game itself holds no food in anyone's hand. Kiln 33.28 added a way for a food of a mod's own (an item block with a "carry" setting), but core is built on Kiln's SDK 33.4. What should core 1.3.0 do?
suggested: Nothing in 1.3.0: a food shows nothing in the hand, written under Known Kiln limits, and the bread step only records it
option: Proof only, in test.3: the proof (already on SDK 33.34) gets a food item block with its own model and "carry", to see whether a held food shows at all. Core stays on 33.4; a core route waits for a later release
option: Move core to Kiln's SDK 33.35 and give foods a hand model through item blocks. Costs: core then refuses to load on any Kiln older than 33.35, for every player and server, and every Living mod stays off with it, which loses their placed beds and props and chest stacks on that world. A food item block also eats a status of its own, not the game bread's effect. A Kiln minimum raise: only with your yes
why: It decides core's Kiln SDK, whether the proof gets a food block, and what the bread step checks.
kiln-limit: yes
plan: Q5

### Q5 · 2026-12-26 16:23 -05:00 · answered
answer: Nothing in 1.3.0: a food shows nothing in the hand, written under Known Kiln limits, and the bread step only records it
by: picks

### Q6 · 2026-12-26 16:23 -05:00 · asked
question: No piece of a camp could be picked up, on the server or solo, so a camp can't be packed and U and V couldn't run. A tent you place yourself in your base does show Pick up; the pieces core places don't, and no Kiln page says why. How should a camp be packed up?
suggested: Both: a "Pack up" prompt (E) on the pack's first piece (the tent) through Kiln's prompts, with `legends camps pack [player name]` doing the same when Kiln refuses the prompt, so packing never waits on the game's pick-up; and test.3 checks the game's own pick-up on one piece core placed in a base and outside one, so we learn why it was refused
option: Only find the cause first: test.3 places single pieces in and outside a base, by you and by core, and the pack-up fix waits on that (U and V wait again)
option: Only the command, `legends camps pack`, no prompt
why: It decides how a camp packs up (core's own prompt and command, or the game's pick-up only), which tests U and V depend on, and what Living Lethargy's camp relies on.
kiln-limit: yes
plan: Q6

### Q6 · 2026-12-26 16:23 -05:00 · answered
answer: Both: a "Pack up" prompt (E) on the pack's first piece (the tent) through Kiln's prompts, with `legends camps pack [player name]` doing the same when Kiln refuses the prompt, so packing never waits on the game's pick-up; and test.3 checks the game's own pick-up on one piece core placed in a base and outside one, so we learn why it was refused
by: picks

### Q7 · 2026-12-26 16:23 -05:00 · asked
question: A pack set against rock unpacked anyway, with the camp in the rock. Kiln can check a box for solid rock, walls and other props before anything goes down. How strict should the room check be?
suggested: Core checks each piece's box (its colliders, or the game item's own placement box for a bed or campfire) before any piece goes down; rock, a wall or another prop in a box refuses with "There's no room to unpack here." and the pack goes back to your bag. When Kiln can't tell (ground not loaded yet, check unavailable), it refuses too, with the same line
option: The same check, but when Kiln can't tell, unpack anyway
option: No core check: each mod's own `Check` decides, as now
why: It decides whether `CampPacks.Unpack` asks Kiln about room, what happens when Kiln can't answer, and what the no-room step checks.
kiln-limit: yes
plan: Q7

### Q7 · 2026-12-26 16:23 -05:00 · answered
answer: Core checks each piece's box (its colliders, or the game item's own placement box for a bed or campfire) before any piece goes down; rock, a wall or another prop in a box refuses with "There's no room to unpack here." and the pack goes back to your bag. When Kiln can't tell (ground not loaded yet, check unavailable), it refuses too, with the same line
by: picks

### Q8 · 2026-12-26 16:23 -05:00 · asked
question: While you placed the pack it looked like the game's giant standing banner, because the proof pack copies that banner and has no model of its own. What should the pack look like while it's placed?
suggested: A small model of the proof's own, a rolled bundle about knee high, made in the proof's models-src like its lantern and tent
option: The game's Leather Bag (`Prop_Decoration_T3_Bag_Leather`): no model to make, but it brings the bag's own placing box
option: The game's Supply Sacks I (`Prop_Decoration_T1_Sacks_01`)
why: It decides the proof pack's look, model file and placing box, and what the unpack step's PASS shows.
plan: Q8

### Q8 · 2026-12-26 16:23 -05:00 · answered
answer: A small model of the proof's own, a rolled bundle about knee high, made in the proof's models-src like its lantern and tent
by: picks

### Q9 · 2026-12-26 16:23 -05:00 · asked
question: The proof bed was too big for the tent, and you want sleeping bags the size of the game's bed: 1 m by 3 m (2 by 6 half-metre blocks). The tent is 3 m wide but only 2.86 m long inside, so a 3 m bag doesn't fit, and the bedroll's collision blocked the door. How should the tent and bag be sized?
suggested: The bag becomes 1 m by 3 m, made from the game's Camp Bed so its collision and lying spot run along the bag. The tent is stretched to 3.6 m long (same 3 m width and 2.06 m height), the bag lies along its left side with a 1 m walkway under the ridge, the back is closed with fabric so the front is plainly the open end, and the colliders and the pack's piece spots move with it. Test.3 then places a bag inside the tent again (H as a real step)
option: The whole tent scaled up evenly by a quarter (3.75 m wide, 3.6 m long, 2.6 m high), room for two bags side by side
option: Keep the tent as it is and make the bag shorter than the game's bed (1 m by 2.5 m)
why: It decides the proof tent's and bag's models and sizes, the tent's colliders, the pack's piece spots, and what steps G, H and the unpack step check.
plan: Q9

### Q9 · 2026-12-26 16:23 -05:00 · answered
answer: The bag becomes 1 m by 3 m, made from the game's Camp Bed so its collision and lying spot run along the bag. The tent is stretched to 3.6 m long (same 3 m width and 2.06 m height), the bag lies along its left side with a 1 m walkway under the ridge, the back is closed with fabric so the front is plainly the open end, and the colliders and the pack's piece spots move with it. Test.3 then places a bag inside the tent again (H as a real step)
by: picks

### Q10 · 2026-12-26 16:23 -05:00 · asked
question: On the server the campfire showed for half a second and then was gone for good; solo it stayed. The server's log shows no line for it going, so the cause isn't known. What should test.3 do about it?
suggested: Find it: `legends camps` says for each piece whether it still stands, and core logs a line when a piece of a camp is gone within a minute of unpacking. The proof campfire stays as it is. If it vanishes on the server again, it comes back to you before release with what the log shows
option: Also give test.3 a second proof campfire made from another game fire (the plain Fireplace, `Prop_Decoration_Comfort1_T0_Hearth_FirePlace`), to see whether it's the bonfire itself
option: Take the campfire out of the proof pack (tent and bedroll only)
why: It decides what `legends camps` and the log report, whether the proof gets a second campfire, and the unpack step's PASS on the server.
kiln-limit: yes
plan: Q10

### Q10 · 2026-12-26 16:23 -05:00 · answered
answer: Find it: `legends camps` says for each piece whether it still stands, and core logs a line when a piece of a camp is gone within a minute of unpacking. The proof campfire stays as it is. If it vanishes on the server again, it comes back to you before release with what the log shows
by: picks

### Q11 · 2026-12-26 16:23 -05:00 · asked
question: Test.3 is again the build meant to become core 1.3.0. Should its test run every step again, or only what failed plus U and V?
suggested: Every step again, solo and on the server, the passes word for word: this fix changes how items, lights, props and packs go to Kiln, which the passing steps use too
option: Only the failed steps, U and V, and the hip-off step (it goes with the hip)
option: Only the failed steps, U and V
why: It decides which steps the spec lists for test.3 and whether test.2's passes count for the release.
plan: Q11

### Q11 · 2026-12-26 16:23 -05:00 · answered
answer: Every step again, solo and on the server, the passes word for word: this fix changes how items, lights, props and packs go to Kiln, which the passing steps use too
by: picks

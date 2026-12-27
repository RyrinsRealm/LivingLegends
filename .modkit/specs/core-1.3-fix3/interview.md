# Interview: Living Legends core 1.3.0 test.3 fixes: camp room, hip, dropped lantern, tent size

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-26 19:25 -05:00 · asked
question: No camp ever unpacked. How should a camp find out it has room?
suggested: Both: the pack's ghost grows to cover the whole camp so it goes red where the camp won't fit, and core's own check is fixed (each piece set on the ground under its own spot, rock checked from just above it, other things by their solid boxes)
option: Only the game's ghost, core drops its own check
option: Only core's own check, fixed; the pack keeps its small ghost
option: No room check; Pack up clears a bad camp
why: The ghost shows the player where it fits before placing; core's check still catches rock if the ghost doesn't count it, which nobody has tried.
kiln-limit: yes
plan: Q1

### Q1 · 2026-12-26 19:38 -05:00 · answered
answer: A: both. The pack's ghost covers the whole camp and goes red where it won't fit, and core's own check is fixed (each piece on the ground under its own spot, rock checked from just above it, other things by their solid boxes)
by: Owner

### Q2 · 2026-12-26 19:38 -05:00 · asked
question: How uneven may the ground be before a camp is refused?
suggested: Each piece within 0.6 m up or down of the pack; more refuses with 'The ground here is too steep to unpack.'
option: Within 0.3 m only
option: Within 1 m
option: Every piece at the pack's height, as now
why: 0.6 m allows a gentle hillside without a tent end floating or sinking much.
plan: Q2

### Q2 · 2026-12-26 19:39 -05:00 · answered
answer: A: each piece within 0.6 m up or down of the pack; more refuses with 'The ground here is too steep to unpack.'
by: Owner

### Q3 · 2026-12-26 19:39 -05:00 · asked
question: What should happen when Kiln can't tell whether there is room?
suggested: Ask again once a second for up to 5 seconds; if rock or ground is still unknown, refuse with 'Couldn't check for room here; try again.'; if only nearby things can't be measured, unpack, since the ghost checked those
option: Ask again for 5 seconds, then refuse whatever is unknown
option: Refuse at once, as now
option: Ask again for 5 seconds, then unpack anyway
why: Kiln's docs say to ask again on a later tick; the ghost from Q1 already covers things standing nearby.
kiln-limit: yes
plan: Q3

### Q3 · 2026-12-26 19:41 -05:00 · answered
answer: A: ask again once a second for up to 5 seconds; rock or ground still unknown refuses with 'Couldn't check for room here; try again.'; only nearby things unknown unpacks
by: Owner

### Q4 · 2026-12-26 19:41 -05:00 · asked
question: Core and the server need a newer Kiln for the drawn hip and the server's room check. What should they run?
suggested: Core moves to Kiln 33.34 and the server is updated to 33.36 with your yes after a world backup; core 1.3.0 then needs Kiln 33.34 or newer everywhere
option: Core moves to 33.34, the server stays on 33.35 (untried whether that's enough to draw the hip)
option: Core and server stay as they are; the hip lantern waits and the server's room check stays blind to things standing there
why: Belt places and the server-side box check only exist from Kiln 33.34; 33.36 is the first that draws belt places.
kiln-limit: yes
plan: Q4

### Q4 · 2026-12-26 19:41 -05:00 · answered
answer: Lead's pick (owner: 'take your choices for rest'): A, core moves to Kiln.Sdk 33.34, the server goes to 33.36 with the owner's yes at test time after a world backup; core 1.3.0 needs Kiln 33.34 or newer
by: Owner

### picks · 2026-12-26 19:41 -05:00
The owner said to use the lead's picks for the rest.

### Q5 · 2026-12-26 19:41 -05:00 · asked
question: Which way should the hip lantern go?
suggested: Try both in test.4, in the proof only (owner's words 'so we try both', no plugin): (a) a hip place of core's own with the lantern as a body part in it, fixed to the pelvis, set and cleared from the server, saved with the character; (b) the Holster method through Kiln's own API: a creature visual on the player's Pelvis slot. Core's old hang-a-prop way goes. After the test the owner picks which one core keeps for Living Lanterns
option: The shield spot
option: A lower-body vanity piece
option: A lower-body armour piece
option: Keep trying the held prop
why: Both reach the game's own drawing on the body without a slot or a plugin; Kiln documents both and neither has been seen on a player.
kiln-limit: yes
plan: Q5

### Q5 · 2026-12-26 19:41 -05:00 · answered
answer: Try both in test.4, in the proof only (owner's words 'so we try both', no plugin): (a) a hip place of core's own with the lantern as a body part in it, fixed to the pelvis, set and cleared from the server, saved with the character; (b) the Holster method through Kiln's own API: a creature visual on the player's Pelvis slot. Core's old hang-a-prop way goes. After the test the owner picks which one core keeps for Living Lanterns
by: picks

### Q6 · 2026-12-26 19:41 -05:00 · asked
question: Who owns the spot at the hip?
suggested: Core owns one hip spot every Living mod uses, holding one thing at a time; another mod's show while one is on is refused with why and logged; each mod's data file names its own lantern model; Living Lanterns keeps calling Show and Hide
option: Core owns one spot, the newest show wins and the older mod is told
option: Each mod makes its own spot; two things can hang at one hip
why: One hip, one lantern: two mods can't stack models at the same belt spot.
plan: Q6

### Q6 · 2026-12-26 19:41 -05:00 · answered
answer: Core owns one hip spot every Living mod uses, holding one thing at a time; another mod's show while one is on is refused with why and logged; each mod's data file names its own lantern model; Living Lanterns keeps calling Show and Hide
by: picks

### Q7 · 2026-12-26 19:41 -05:00 · asked
question: What should core do about a lantern dropped from the bag lying as the torch?
suggested: Core clears the torch's own ground pickup on every held light so the game uses its plain pickup, tried in the test worlds only; if it still lies as the torch or won't pick up, it's a Known Kiln limit and comes back before release
option: Limit: it lies as the torch, written under Known Kiln limits
option: Try it in the proof only, core takes it later
why: Weapons have no such pickup and lie as their own model; the command drop already showed ours picks up fine.
kiln-limit: yes
plan: Q7

### Q7 · 2026-12-26 19:41 -05:00 · answered
answer: Core clears the torch's own ground pickup on every held light so the game uses its plain pickup, tried in the test worlds only; if it still lies as the torch or won't pick up, it's a Known Kiln limit and comes back before release
by: picks

### Q8 · 2026-12-26 19:41 -05:00 · asked
question: How big should the tent be?
suggested: 3.2 m wide, 4.2 m long, 2.8 m at the ridge with 1.2 m side walls; bag along the left with a walkway; colliders follow, roof at 2.75 m; campfire 2.5 m in front; pack ghost about 3.4 by 7.4 m
option: 3 m wide, 4 m long, 2.5 m ridge
option: 3.6 m wide, 4.5 m long, 3 m ridge, room for a second bag
why: His head is about 1.9 m up; 2.8 m lets him stand under the ridge and a step either side.
plan: Q8

### Q8 · 2026-12-26 19:41 -05:00 · answered
answer: 3.2 m wide, 4.2 m long, 2.8 m at the ridge with 1.2 m side walls; bag along the left with a walkway; colliders follow, roof at 2.75 m; campfire 2.5 m in front; pack ghost about 3.4 by 7.4 m
by: picks

### Q9 · 2026-12-26 19:41 -05:00 · asked
question: Run every step again in test.4, or only what failed?
suggested: Every step again, A to V, solo and on the server, plus new steps: a pack on a gentle slope, the ghost refusing a camp against a wall, the lantern dropped 3 m from the torch, and both hip routes; core 1.3.0-test.4, contract 1.5, proof 0.2.0-test.12
option: Only the failed and never-run steps plus the new ones
option: Only the failed and never-run steps
why: Core's Kiln, the hip, items and packs all change, and the passing steps use them too.
plan: Q9

### Q9 · 2026-12-26 19:41 -05:00 · answered
answer: Every step again, A to V, solo and on the server, plus new steps: a pack on a gentle slope, the ghost refusing a camp against a wall, the lantern dropped 3 m from the torch, and both hip routes; core 1.3.0-test.4, contract 1.5, proof 0.2.0-test.12
by: picks

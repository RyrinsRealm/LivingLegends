# Interview: Living Legends core 1.3.0 test.1 fixes: tent, item models, bread, hip

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-25 19:46 -05:00 · asked
question: The proof lantern showed as the game's torch in your hand and on the ground, because core only gave Kiln the model for the equipment field. How should core give an item its own model in the hand and on the ground?
suggested: Keep items in Kiln's item content with the same GUIDs; the mod's cook copies the starter's hand template with our model, and core points the hand and ground fields at it. Held for test.2 steps B, C and S
option: Move items with a model to Kiln's item blocks (new ids, only safe for items no save has yet)
option: Take item models out of 1.3.0 (Lanterns 1.0 then stays off)
why: It decides which Kiln fields core fills, whether item ids change, and what steps B, C and S check.
kiln-limit: yes
plan: Q1

### Q1 · 2026-12-25 19:49 -05:00 · answered
answer: A: keep items in Kiln's item content with the same GUIDs; the mod's cook copies the starter's hand template with our model, and core points the hand and ground fields at it. Held for test.2 steps B, C and S
by: Owner

### Q1 · 2026-12-25 20:02 -05:00 · answer changed
answer: B: items with a Model of their own become Kiln item blocks, as Lampenfach 0.9.1 makes its lanterns (a torch tool with its own model, light VFX and ground model; seen held in a game). They get new ids; today only the proof lantern, which no save has. Replaces the A given at 19:49, which was before the owner shared Lampenfach.
by: Owner (thread message cmsg_01EAd3pWUrccBpbVD9TKXAxYSaUb5kbYgwESA9K2fZGaeU)

### Q2 · 2026-12-25 19:49 -05:00 · asked
question: The dropped lantern couldn't be picked up, though the E Loot prompt showed. No log line or Kiln page explains it. How should the next test find the cause?
suggested: Two extra drops in step C: the game's own torch through the same legends test drop command (it takes game item names too), and the proof lantern dropped from your bag the game's way
option: Only the game's torch through the same command
option: Leave pick-up out of 1.3.0: step C checks only the look on the ground
why: It decides whether legends test drop must take game item names, and which drops step C and S ask for.
kiln-limit: yes
plan: Q2

### Q2 · 2026-12-25 20:03 -05:00 · answered
answer: A: two extra drops in step C (and S solo): the game's own torch through legends test drop (so it takes game item names too), and the proof lantern dropped from the bag the game's way
by: Owner

### Q3 · 2026-12-25 20:03 -05:00 · asked
question: Nothing showed at your hip: Kiln let go of core's pinned lantern at once, and core had guessed the pelvis slot number. Hands-Free Lantern draws its lantern on the character at the pelvis, as equipment. Which way should the hip go?
suggested: Both in test.2: core keeps Kiln's attachments with the pelvis slot found by name and logs why Kiln ends a hold; the test-only proof mod also tries Kiln's places of your own (a part on the pelvis joint, drawn on the character like Hands-Free Lantern) as a second hip step. Whichever shows comes back to you before release
option: Only Kiln's attachments, slot found by name
option: Move core to places of your own now (core then needs Kiln 33.34 or newer for every player and server)
option: Take the hip out of 1.3.0 (Lanterns 1.0 then stays off)
why: It decides what Legends.Hip uses inside, which Kiln core needs, and the hip steps D to F and T.
kiln-limit: yes
plan: Q3

### Q3 · 2026-12-25 20:04 -05:00 · answered
answer: A: both routes in test.2. Core keeps Kiln's attachments with the pelvis slot found by name and logs why Kiln ends a hold; the test-only proof mod also tries places of your own as a second hip step. Whichever shows comes back to the owner before release
by: Owner

### Q4 · 2026-12-25 20:04 -05:00 · asked
question: Your dedicated server runs Kiln 0.2.0-dev.33.16 and your PC 33.35. The proof mod's places-of-your-own step needs 33.34 or newer on both. Update the server's Kiln for test.2?
suggested: Yes, to the same Kiln as your PC, with the server stopped and its world backed up and the backup checked first; done by the test thread only after your yes on a card at that point
option: Test as is on 33.16 (the places step then runs solo only)
option: Update both the server and the PC to the newest Kiln when test.2 starts
why: It decides which Kiln the steps run on and whether the places route can be tested on the server at all.
plan: Q4

### Q4 · 2026-12-25 20:04 -05:00 · answered
answer: A: update the server's Kiln to the PC's for test.2 (server stopped, world backed up and the backup checked first; the test thread asks on a card right before). The download of a Kiln.Sdk 33.34 or newer from NuGet for the proof mod's build is OK (owner, cmsg_01EAd3pWUrccBpbVD9TKXAxYCJZfu9Z2ygLmVQwqiqEQfv)
by: Owner

### Q5 · 2026-12-25 20:04 -05:00 · asked
question: Test.2 is the build that becomes core 1.3.0. Should its test run every step again, or only the 17 that failed?
suggested: Every step again, the 5 that passed (F, N, O, P, Q) word for word: the fix changes how items and props go to Kiln, which N's recipes use, and F's hip off goes with the new hip
option: Only the failed steps and F
option: Only the failed steps
why: It decides which steps the spec lists for test.2 and whether the passes of test.1 count for the release.
plan: Q5

### Q5 · 2026-12-25 20:04 -05:00 · answered
answer: A: every step again, the 5 that passed (F, N, O, P, Q) word for word
by: Owner

### Q1 · 2026-12-25 20:46 -05:00 · answer changed
answer: Only items with a Light become item blocks; a Model without a Light stays on Content.Items from its LooksLike, so it keeps per-item data (Living Lanterns' fuel). Kiln's limits.md: "Plain stacks have no item entity"; item-blocks.md: "A tool or a water container has an item entity and does not stack". Cost taken: such an item looks like its starter on the ground and in the hand. The hip prop is unaffected.
by: Owner (thread message cmsg_01EAd3pWUrccBpbVD9TKXAxYWUm6HCPocRnJfcVFtf6nkg)

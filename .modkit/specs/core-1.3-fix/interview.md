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

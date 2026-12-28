# Interview: Living Legends: the test.6 fixes (core 1.3.0-test.7)

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-28 12:43 -05:00 · asked
question: What should stand up to hits: only what comes out of a camp pack, or every placed thing a Living mod adds?
suggested: Camp pieces can't be broken; everything else gets normal furniture strength
option: Everything a Living mod adds can't be broken
option: Only fix the camp pieces, leave the rest at 1 health
why: The fault hits every placed thing with its own model, not just the tent: each one has 1 health.
kiln-limit: yes
plan: Q1

### Q1 · 2026-12-28 12:52 -05:00 · answered
answer: Camp pieces can't be broken; everything else gets normal furniture strength
by: Owner

### Q2 · 2026-12-28 12:52 -05:00 · asked
question: Should bushes you can pick twigs from let a camp go up?
suggested: Yes, let the pickable twig bushes be, and make trees and stumps count again
option: No, twig bushes keep refusing a camp
option: Yes, and take the bush away when the camp goes up
why: Ferns and grass already let a camp up, and a twig bush looks the same to a player.
plan: Q2

### Q2 · 2026-12-28 12:52 -05:00 · answered
answer: Yes, let the pickable twig bushes be, and make trees and stumps count again
by: Owner

### Q3 · 2026-12-28 12:52 -05:00 · asked
question: How uneven may the ground be under a camp?
suggested: 1 m between the pieces, 0.75 m under one piece
option: Keep 0.6 m for both
option: 1 m for both
why: Many refusals in the last three tests were just over 0.6 m. Under the tent itself, higher ground pokes through the floor.
plan: Q3

### Q3 · 2026-12-28 12:53 -05:00 · answered
answer: 1 m between the pieces, 0.75 m under one piece. The owner also OKs changing the two locked tests that hold the 0.6 m limit (Core130Fix3Tests, Core130Fix4Tests)
by: Owner

### Q4 · 2026-12-28 12:53 -05:00 · asked
question: What should stand in for the fire in the ghost?
suggested: The ring of stones made taller, with crossed logs about 2 m high
option: Only the ring of stones, fixed
option: A stand-in as big as the real 5 m fire
why: Low stones can vanish in grass or a small rise even when they draw correctly. The ground may now be 1 m higher at the fire (Q3), so 1 m logs could be buried too.
plan: Q4

### Q4 · 2026-12-28 12:54 -05:00 · answered
answer: Fix the stone ring and add crossed logs about 2 m high, our own model
by: Owner

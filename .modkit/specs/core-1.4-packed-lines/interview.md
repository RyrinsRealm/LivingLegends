# Interview: Living Legends 1.4.0 Story lines from packed mods

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2027-01-01 20:44 -05:00 · asked
question: How should core read the story files inside a packed mod?
suggested: Core opens the mod's .kiln file itself, read-only, and reads legends/*.json from it
option: Kiln's own call for it (Context.Dependents), which needs a newer SDK and Kiln 33.45 or newer for every player
option: Each mod hands its story files to core in code
why: It keeps the SDK, needs nothing from players, and works for story packs that have no code.
plan: Q1

### Q1 · 2027-01-01 20:50 -05:00 · answered
answer: Kiln's own call for it (Context.Dependents), which needs a newer SDK and Kiln 33.45 or newer for every player
by: Owner

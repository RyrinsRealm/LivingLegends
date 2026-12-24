# Interview: Living Legends Core 1.3.0 Provides list

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-22 22:57 -05:00 · asked
question: When should mods get the new "what this mod adds" list: as part of core 1.3.0, or on its own now? Players never see it either way.
suggested: As part of core 1.3.0, which is already due to bring contract 1.5. Until then mods keep naming what they add in their release summaries
option: On its own now: only the mod-maker guide and the checking tool change, no new core zip, and the contract stays 1.4 until 1.3.0
option: Not at all: mods keep using release summaries
why: It decides whether this is a small change to the guide and tool, or one piece of 1.3.0 that arrives with the new contract number.
plan: Q1

### Q1 · 2026-12-22 23:11 -05:00 · answered
answer: As part of core 1.3.0, contract 1.5. No dates: go only off the master release order doc in EnshroudedModKit; the order is what matters
by: Owner

### Q2 · 2026-12-22 23:11 -05:00 · asked
question: Should a mod have to require core 1.3.0 just to list what it adds? If so, Larder, which works on core 1.1.0 today, would make its players update core only for a list they never see.
suggested: No: any mod can fill in the list and keep the core version it needs now. The guide says the list arrived with contract 1.5 and core 1.3.0
option: Yes: a mod with the list must ask for contract 1.5 and require core 1.3.0, the way choices and intensity work
why: It decides what the checking tool demands of a mod that has the list, and the tests for it.
plan: Q2

### Q2 · 2026-12-22 23:15 -05:00 · answered
answer: No: any mod can fill in the list and keep the core version it needs now. The guide says the list arrived with contract 1.5 and core 1.3.0
by: Owner

### Q3 · 2026-12-22 23:15 -05:00 · asked
question: What should go in the "items" list, and what is a "resource"? Mods also add things you place, like the Icebox and the tent, and no Living mod adds a resource yet.
suggested: Items is anything you can carry or place, so the Icebox, tent and campfire go there. Effects is buffs and debuffs. Resources is raw materials meant for crafting. Each thing goes in one list only
option: Same, but with a fourth list, "props", for things you place
option: Only items and effects for now; add resources when a mod has one
why: It sets which lists the file has, and other mods look in them to find what they can use.
plan: Q3

### Q3 · 2026-12-22 23:15 -05:00 · answered
answer: Items is anything you can carry or place, so the Icebox, tent and campfire go there. Effects is buffs and debuffs. Resources is raw materials meant for crafting. Each thing goes in one list only
by: Owner

### Q4 · 2026-12-22 23:15 -05:00 · asked
question: Which name should the list use: the fixed name in the mod's code (LivingLarder_SpoiledMeat, slow-exhausted), or the name players see (Spoiled Meat, Heavy legs)?
suggested: The code name only, as the request asks. It's what another mod needs to find the thing, and it never changes after release
option: Both, so your cards and the compatibility table can show the player name
option: The player name only
why: It decides whether each entry is one name or a pair, and what the tool checks.
plan: Q4

### Q4 · 2026-12-22 23:16 -05:00 · answered
answer: The code name only, as the request asks. It's what another mod needs to find the thing, and it never changes after release
by: Owner

### Q5 · 2026-12-22 23:16 -05:00 · asked
question: How hard should the checking tool look at the list?
suggested: Check the form only: known lists, no empty names, nothing listed twice. The guide tells mod makers to update the list whenever they add something
option: Also search the mod's own files for each name and fail if one isn't there. That catches typos and removed things, but not something the mod forgot to list
why: It decides whether the tool starts reading mods' code, which it doesn't do today, and how many tests this needs.
plan: Q5

### Q5 · 2026-12-22 23:18 -05:00 · answered
answer: Check the form only: known lists, no empty names, nothing listed twice. The guide tells mod makers to update the list whenever they add something
by: Owner

### Q3 · 2026-12-23 23:12 -05:00 · answered
answer: Changed to option 2: the same lists, plus a fourth list, "props", for things you place (Marshall: "Question 3 of 5 is changing to 2, include props, things I place"). So the Icebox, tent and campfire go in props, not items
by: Owner

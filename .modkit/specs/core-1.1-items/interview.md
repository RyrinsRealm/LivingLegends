# Interview: Living Legends core 1.1.0 shared item pipeline

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-19 19:57 -05:00 · asked
question: How does a Living mod add an item: does it hand core a description of the item, or does core carry every Living mod's items itself?
suggested: The mod hands core a description through a new Legends.Items call, and core registers it with Kiln the way Larder 1.3 does
option: Core ships every Living mod's items in its own files
why: It decides the new API, who has to release when Lethargy adds a tent, and whose folder the icons sit in.
plan: Q1

### Q1 · 2026-12-19 20:21 -05:00 · answered
answer: The mod hands core a description through a new Legends.Items call, and core registers it with Kiln the way Larder 1.3 does (owner picked 3: use your picks for the rest)
by: Owner

### picks · 2026-12-19 20:21 -05:00
The owner said to use the lead's picks for the rest.

### Q2 · 2026-12-19 20:21 -05:00 · asked
question: Where does each item's id come from?
suggested: The mod writes a fixed GUID for each item and recipe, as Larder does; core refuses a missing GUID, one already registered, or a name another item has, and says so in kiln.log; a released id never changes
option: Core makes the id from the mod's id plus the item's name, so a mod writes no GUID (renaming the item would then make a new item)
why: Saved stacks find their item by this id forever, and Larder's four GUIDs can only move into the pipeline unchanged if the mod writes them.
plan: Q2

### Q2 · 2026-12-19 20:21 -05:00 · answered
answer: The mod writes a fixed GUID for each item and recipe, as Larder does; core refuses a missing GUID, one already registered, or a name another item has, and says so in kiln.log; a released id never changes
by: picks

### Q3 · 2026-12-19 20:21 -05:00 · asked
question: Which kinds of thing should the 1.1 pipeline take?
suggested: Plain items (materials, a kit piece in the bag) and their recipes at the hand menu or a game station; food or remedies that copy a game food's or potion's effect come too; items with an effect of their own (a Lifeblood remedy with its own status), loot and drops wait
option: Plain items and recipes only
option: Everything Kiln has: items, recipes, consumables with their own effects, loot and drops
why: Each kind is another part of the record, its own checks and its own tests, and the first add-ons (Lethargy's kit, Lanterns' fuel) need only the first.
plan: Q3

### Q3 · 2026-12-19 20:21 -05:00 · answered
answer: Plain items (materials, a kit piece in the bag) and their recipes at the hand menu or a game station; food or remedies that copy a game food's or potion's effect come too; items with an effect of their own (a Lifeblood remedy with its own status), loot and drops wait
by: picks

### Q4 · 2026-12-19 20:21 -05:00 · asked
question: The tent, bedroll and campfire are things you place. Should placing go into the pipeline now?
suggested: Hold for a small proof build that runs beside 1.1: core defines one bed for a stand-in mod and the build checks its id, that it places, sleeps and comes back after a restart inside a base. Plain items and recipes don't wait for it
option: Limit 1.1 to items and recipes; placing goes in a later core, and "Kiln: a placed thing defined through core for another mod" goes on the ask-Kiln list
option: Drop placing from the pipeline
why: Lethargy's kit is all placed things, and they use a different Kiln route from plain items, one nobody has tried through a second mod.
kiln-limit: yes
plan: Q4

### Q4 · 2026-12-19 20:21 -05:00 · answered
answer: Hold for a small proof build that runs beside 1.1: core defines one bed for a stand-in mod and the build checks its id, that it places, sleeps and comes back after a restart inside a base. Plain items and recipes don't wait for it
by: picks

### Q5 · 2026-12-19 20:21 -05:00 · asked
question: Can a mod's items have their own picture, from the mod's own folder?
suggested: Hold for the same proof build as Q4: the stand-in mod's item shows a PNG from the stand-in's own folder through core. Until it passes, a pipeline item shows the picture of the game item it looks like
option: Limit 1.1 to game pictures (`item:<name>`); own pictures go on the ask-Kiln list
option: Drop own pictures from the pipeline
why: Larder's spoiled items and Lethargy's kit need their own pictures, and Kiln finds a PNG next to the mod that registers it, which would be core, not the add-on.
kiln-limit: yes
plan: Q5

### Q5 · 2026-12-19 20:21 -05:00 · answered
answer: Hold for the same proof build as Q4: the stand-in mod's item shows a PNG from the stand-in's own folder through core. Until it passes, a pipeline item shows the picture of the game item it looks like
by: picks

### Q6 · 2026-12-19 20:21 -05:00 · asked
question: Should core ship shared base materials now (cloth, rope, lamp oil and so on) that several mods can use in recipes?
suggested: No: core ships only the pipeline, and a shared material is added the first time a second mod needs it
option: Yes, a small shared set now, named in the spec
why: Every item core adds lives in every world from then on, and its id can never be taken back.
plan: Q6

### Q6 · 2026-12-19 20:21 -05:00 · answered
answer: No: core ships only the pipeline, and a shared material is added the first time a second mod needs it
by: picks

### Q7 · 2026-12-19 20:21 -05:00 · asked
question: What console commands should the pipeline have?
suggested: `legends items` lists every item mods registered: mod, name, id and whether Kiln took it (waiting, registered, refused and why); `legends items give <mod>:<name> [count]` (admin) puts it in your bag; `legends contract` answers "items: yes"
option: Only `legends items` to list; giving goes through `larder give`-style commands in each mod
why: The in-game steps need a way to get each item without crafting it, and the lead needs one log line per item to read.
plan: Q7

### Q7 · 2026-12-19 20:21 -05:00 · answered
answer: `legends items` lists every item mods registered: mod, name, id and whether Kiln took it (waiting, registered, refused and why); `legends items give <mod>:<name> [count]` (admin) puts it in your bag; `legends contract` answers "items: yes"
by: picks

### Q8 · 2026-12-19 20:21 -05:00 · asked
question: Should the pipeline have its own switch in Options, as every system in the series does?
suggested: No switch of its own: core registers a mod's items whenever that mod is installed, so saved stacks never go missing; each mod's own switch decides whether its recipes are listed. The page shows "Items: N from M mods" read-only
option: A core switch "items", off on existing worlds; while off, nothing registers and saved stacks show as "[Missing: ...]" until it is back on
why: The series rule says every system gets a switch and starts off on old worlds, but an item switched off turns stacks in chests into placeholders.
plan: Q8

### Q8 · 2026-12-19 20:21 -05:00 · answered
answer: No switch of its own: core registers a mod's items whenever that mod is installed, so saved stacks never go missing; each mod's own switch decides whether its recipes are listed. The page shows "Items: N from M mods" read-only
by: picks

### Q9 · 2026-12-19 20:21 -05:00 · asked
question: A stack of a pipeline item in a chest and in your bag must survive save, quit and reload, and removing the mod must not delete it. Nobody has checked that in a real game. How should the spec handle it?
suggested: Hold release for the proof: the first test build's steps save, quit and reload with the item in a chest and in the bag, then load once without the add-on ("[Missing: ...]" shows) and once with it again (the stack is back)
option: Limit: the spec names it under Known Kiln limits and the steps leave it out
option: Drop the removal half and only check save and reload
why: The series rule is never to damage a save, and Larder 1.3 left this untested.
kiln-limit: yes
plan: Q9

### Q9 · 2026-12-19 20:21 -05:00 · answered
answer: Hold release for the proof: the first test build's steps save, quit and reload with the item in a chest and in the bag, then load once without the add-on ("[Missing: ...]" shows) and once with it again (the stack is back)
by: picks

### Q10 · 2026-12-19 20:21 -05:00 · asked
question: Larder 1.3's four spoiled items are merged but not released. Should they move onto the pipeline?
suggested: Not in this spec: Larder moves in its own thread after core 1.1 ships, with the same four GUIDs, before Larder 1.3 is released; core refuses a GUID another mod already registers, so the two never both define them
option: Yes, in this round: Larder 1.3 waits and releases on the pipeline
option: No, Larder keeps its own items for good
why: The ids are not in anyone's saves yet, so this is the one time they can move for free; it also decides whether this round touches the Larder repo.
plan: Q10

### Q10 · 2026-12-19 20:21 -05:00 · answered
answer: Not in this spec: Larder moves in its own thread after core 1.1 ships, with the same four GUIDs, before Larder 1.3 is released; core refuses a GUID another mod already registers, so the two never both define them
by: picks

### Q11 · 2026-12-19 20:21 -05:00 · asked
question: What proves the pipeline in the game: a test item of core's, or Lethargy's first kit piece?
suggested: A stand-in mod inside core, on only while a test-only command `legends test items on` is on: it registers one item with a recipe at the hand menu (and, if Q4 or Q5 hold, the proof bed and picture). Lethargy's kit follows in its own thread
option: Lethargy 1.1's bedroll as the first real user, built in the same round
why: The steps need something to give, craft and reload, and the 1.0.4 spec used the same kind of stand-in for Intensity.
plan: Q11

### Q11 · 2026-12-19 20:21 -05:00 · answered
answer: A stand-in mod inside core, on only while a test-only command `legends test items on` is on: it registers one item with a recipe at the hand menu (and, if Q4 or Q5 hold, the proof bed and picture). Lethargy's kit follows in its own thread
by: picks

### Q12 · 2026-12-19 20:21 -05:00 · asked
question: What version and contract is this?
suggested: Core 1.1.0, contract 1.3, add-only on top of 1.0.4's contract 1.2 (this branch rebases on 1.0.4 when it merges); `Legends.Has("items")` answers true; a mod that uses items checks `Legends.Supports("1.3", Id)` and `Has("items")` and depends on `living-legends >=1.1.0`
option: Core 1.1.0 keeps contract 1.2 and only `Has("items")` turns true
why: Mods built for 1.0 to 1.2 must keep loading unchanged, and the validator and module template need the number.
plan: Q12

### Q12 · 2026-12-19 20:21 -05:00 · answered
answer: Core 1.1.0, contract 1.3, add-only on top of 1.0.4's contract 1.2 (this branch rebases on 1.0.4 when it merges); `Legends.Has("items")` answers true; a mod that uses items checks `Legends.Supports("1.3", Id)` and `Has("items")` and depends on `living-legends >=1.1.0`
by: picks

### correction · 2026-12-19 20:30 -05:00 · Q10
Owner correction after the picks (Marshall, 2026-12-20): "1.3 has released already, we will do a re-release 1.3.1 to make it sit nicely here", then "we will release in tandem". Q10's premise (the four spoiled GUIDs are in nobody's saves) was wrong: Larder 1.3 is released, so they are in players' saves.
answer now: Larder 1.3.1 (its own thread) moves its four spoiled items onto Legends.Items with the same GUIDs, names, base item and icons, so saved stacks keep finding them. Core 1.1.0 and Larder 1.3.1 release together, after the in-game proof (placeables, add-on icons, saved stacks) passes. Core refuses a GUID already registered, so the two never both define them.
Given by: Owner (in the thread, relayed by the lead)

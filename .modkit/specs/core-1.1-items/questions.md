# Question plan: Living Legends core 1.1.0 shared item pipeline

Thread core-1.1-items. Written by the spec interviewer, 2026-12-19. Ask in this order.
Asked for (Marshall, 2026-12-20): wire core's shared item pipeline as soon as possible, because Living Lethargy 1.1's camping kit (sleeping bag, tent, campfire) waits on it. The same pipeline is meant for Lanterns (fuel), Lifeblood (remedies) and Livelihood (coins).
Kiln docs checked (Kiln 0.2.0-dev.33.4): `_toolchain\docs\repo-docs\services\content.md` ("New items and recipes" lines 707-810, "Lifecycle" 973-997, "Missing content: placeholders" 1726-1760, client sync 1886-1893); `repo-docs\modding\item-blocks.md` ("What is derived" 216-233, "Ids of another loader" 412-420); `repo-docs\modding\blocks.md` ("When a mod's blocks are there" 751-782); `repo-docs\modding\world-blocks.md` (saves and limits 174-190, furniture and beds 194-298); `references\api-index\Content.md` line 722 (`ItemDefinition.Icon`) and `Blocks-core-1.md` lines 129-134 ("as the calling mod's"); `limits.md` (content sync, row 74); `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` rows 110, 111, 115, 136, 142; the Kiln readiness check of 2026-12-15 (shared item pipeline READY, IN-GAME).
Code read: core\Api.cs (`Has` answers false for every name), core\Contract.cs, integration\CONTRACT.md and api-surface.json (contract 1.1 on main), the approved core-1.0.4 spec (it takes contract 1.2), LivingLarder\SpoiledItems.cs and .modkit\tests\1.3.0\RESULTS.md, LivingLethargy\NEXT.md and LivingLethargy-KILN-READINESS.md.
Standing answers: living-lethargy-1-1 (Lethargy does not register its own items with Kiln; the kit waits for core's pipeline), living-intensity-per-mod (does not touch items).
Settled and not asked: add-ons call core, core never calls add-on types (Kiln: a mod sees exports only of mods it depends on); coins are a ModValues currency only core can write, so they are not items and are not in this spec; offline tests first; solo first.

## Q1
question: How does a Living mod add an item: does it hand core a description of the item, or does core carry every Living mod's items itself?
suggested: The mod hands core a description (its fixed id, name, the game item it looks like, display name, text, icon, recipe) through a new `Legends.Items` call in its OnLoad, and core registers it with Kiln the way Larder 1.3 registers its spoiled items
option: Core ships every Living mod's items in its own files, and a mod only asks for them by name (each new kit item means a new core release)
why: It decides what the new API looks like, who has to release when Lethargy adds a tent, and whose folder the icons sit in.
kiln-limit: no (checked: content.md "New items and recipes", ItemDefinition with a fixed GUID, the id is FNV-1a of the GUID, so it does not depend on which mod registers it; Larder 1.3 steps G-I PASS in game 2026-12-14. Not documented: which mod Kiln counts as the owner when core registers during an add-on's OnLoad; it only changes the "[Missing: <mod>:...]" name and the icon folder, see Q5)
standing: none (living-lethargy-1-1 already rules out each mod registering its own items with Kiln, so that is not offered)

## Q2
question: Where does each item's id come from?
suggested: The mod writes a fixed GUID for each item and recipe, as Larder does; core refuses a missing GUID, one already registered, or a name another item has, and says so in kiln.log; a released id never changes
option: Core makes the id from the mod's id plus the item's name, so a mod writes no GUID (renaming the item would then make a new item)
why: Saved stacks find their item by this id forever, and Larder's four GUIDs can only move into the pipeline unchanged if the mod writes them.
kiln-limit: no (checked: content.md "Lifecycle", deterministic ids, two definitions with one id are refused for that world; item-blocks.md "Ids of another loader", never change an id once released)
standing: none

## Q3
question: Which kinds of thing should the 1.1 pipeline take?
suggested: Plain items (materials, a kit piece in the bag) and their recipes at the hand menu or a game station; food or remedies that copy a game food's or potion's effect come too; items with an effect of their own (a Lifeblood remedy with its own status), loot and drops wait
option: Plain items and recipes only
option: Everything Kiln has: items, recipes, consumables with their own effects, loot and drops
why: Each kind is another part of the record, its own checks and its own tests, and the first add-ons (Lethargy's kit, Lanterns' fuel) need only the first.
kiln-limit: no (checked: content.md "New items and recipes", items clone a base item with its behaviour and fields, recipes by Station "hand", "0x<workshop>" or BaseOn; MODDING-LIMITS rows 110 and 115, new items and new recipes Proven, Icebox recipe proven in Larder 1.2. Effects of their own are ItemBlock `Feeds`/`OnUse` in the Blocks route, item-blocks.md "Blocks")
standing: none

## Q4
question: The tent, bedroll and campfire are things you place. Should placing go into the pipeline now?
suggested: Hold for a small proof build that runs beside 1.1: core defines one bed for a stand-in mod and the build checks its id, that it places, sleeps and comes back after a restart inside a base. Plain items and recipes don't wait for it
option: Limit 1.1 to items and recipes; placing goes in a later core, and "Kiln: a placed thing defined through core for another mod" goes on the ask-Kiln list
option: Drop placing from the pipeline
why: Lethargy's kit is all placed things, and they use a different Kiln route from plain items, one nobody has tried through a second mod.
kiln-limit: yes (checked: placed things are Blocks (`BedBlock`, `PropBlock`, `StationBlock`), whose ids "come from the mod id and the block's name, the workshop's too" (world-blocks.md line 175) and which Blocks.Define makes "as the calling mod's" (Blocks-core-1.md 129-134); whose id a block gets when core defines it from inside an add-on's OnLoad is not documented and nobody has tried it; `BlockIdentity.Legacy` covers only items and recipes (item-blocks.md 413). Also: a prop placed outside a base is not kept after a restart, the game's own rule (world-blocks.md 175, LivingLethargy-KILN-READINESS.md "Camp anywhere"), and our own models wait on the camp model probe, not yet run (MODDING-LIMITS row 136). Offer: limit the spec, hold for a proof build, or drop it)
standing: none

## Q5
question: Can a mod's items have their own picture, from the mod's own folder?
suggested: Hold for the same proof build as Q4: the stand-in mod's item shows a PNG from the stand-in's own folder through core. Until it passes, a pipeline item shows the picture of the game item it looks like
option: Limit 1.1 to game pictures (`item:<name>`); own pictures go on the ask-Kiln list
option: Drop own pictures from the pipeline
why: Larder's spoiled items and Lethargy's kit need their own pictures, and Kiln finds a PNG next to the mod that registers it, which would be core, not the add-on.
kiln-limit: yes (checked: Content.md line 722, `ItemDefinition.Icon` is "a PNG file (relative to the mod's" folder; content.md 1892, PNG paths are not sent to players, so every player needs the mod; an own PNG through Larder itself PASSED in game (1.3.0 steps G-I), but a PNG of one mod registered by another has not been tried. Offer: limit the spec, hold for a proof build, or drop it)
standing: none

## Q6
question: Should core ship shared base materials now (cloth, rope, lamp oil and so on) that several mods can use in recipes?
suggested: No: core ships only the pipeline, and a shared material is added the first time a second mod needs it
option: Yes, a small shared set now, named in the spec
why: Every item core adds lives in every world from then on, and its id can never be taken back.
kiln-limit: no
standing: none

## Q7
question: What console commands should the pipeline have?
suggested: `legends items` lists every item mods registered: mod, name, id and whether Kiln took it (waiting, registered, refused and why); `legends items give <mod>:<name> [count]` (admin) puts it in your bag; `legends contract` answers "items: yes"
option: Only `legends items` to list; giving goes through `larder give`-style commands in each mod
why: The in-game steps need a way to get each item without crafting it, and the lead needs one log line per item to read.
kiln-limit: no (checked: content.md, `NewContent.Definitions()` gives each definition's state and problem, and kiln.items gives a new item like any other; `larder give <item>` with a mod item PASSED in Larder's tests)
standing: none

## Q8
question: Should the pipeline have its own switch in Options, as every system in the series does?
suggested: No switch of its own: core registers a mod's items whenever that mod is installed, so saved stacks never go missing; each mod's own switch decides whether its recipes are listed. The page shows "Items: N from M mods" read-only
option: A core switch "items", off on existing worlds; while off, nothing registers and saved stacks show as "[Missing: ...]" until it is back on
why: The series rule says every system gets a switch and starts off on old worlds, but an item switched off turns stacks in chests into placeholders.
kiln-limit: no (checked: content.md "Missing content: placeholders", an item no loaded mod defines keeps its saved stacks as an inert "[Missing: <mod>:<item>]" and takes them back when it returns; "Mod unload", items stay registered until the game closes and recipes leave their station)
standing: none

## Q9
question: A stack of a pipeline item in a chest and in your bag must survive save, quit and reload, and removing the mod must not delete it. Nobody has checked that in a real game. How should the spec handle it?
suggested: Hold release for the proof: the first test build's steps save, quit and reload with the item in a chest and in the bag, then load once without the add-on ("[Missing: ...]" shows) and once with it again (the stack is back)
option: Limit: the spec names it under Known Kiln limits and the steps leave it out
option: Drop the removal half and only check save and reload
why: The series rule is never to damage a save, and Larder 1.3 left this untested.
kiln-limit: yes (checked: content.md "Lifecycle" and "Missing content", saved stacks kept and placeholders, proven only in Kiln's lab (placeholder-test, no player); LivingLarder\.modkit\tests\1.3.0\RESULTS.md, "a stored custom stack surviving save/quit/reload" not tested. Offer: limit the spec, hold for a proof build, or drop it)
standing: none

## Q10
question: Larder 1.3's four spoiled items are merged but not released. Should they move onto the pipeline?
suggested: Not in this spec: Larder moves in its own thread after core 1.1 ships, with the same four GUIDs, before Larder 1.3 is released; core refuses a GUID another mod already registers, so the two never both define them
option: Yes, in this round: Larder 1.3 waits and releases on the pipeline
option: No, Larder keeps its own items for good
why: The ids are not in anyone's saves yet, so this is the one time they can move for free; it also decides whether this round touches the Larder repo.
kiln-limit: no (checked: content.md "Lifecycle", the same GUID defined twice is refused; item-blocks.md, never change an id once released)
standing: none

## Q11
question: What proves the pipeline in the game: a test item of core's, or Lethargy's first kit piece?
suggested: A stand-in mod inside core, on only while a test-only command `legends test items on` is on: it registers one item with a recipe at the hand menu (and, if Q4 or Q5 hold, the proof bed and picture). Lethargy's kit follows in its own thread
option: Lethargy 1.1's bedroll as the first real user, built in the same round
why: The steps need something to give, craft and reload, and the 1.0.4 spec used the same kind of stand-in for Intensity.
kiln-limit: no
standing: living-lethargy-1-1 (the kit's items wait until core ships `Legends.Has("items")`)

## Q12
question: What version and contract is this?
suggested: Core 1.1.0, contract 1.3, add-only on top of 1.0.4's contract 1.2 (this branch rebases on 1.0.4 when it merges); `Legends.Has("items")` answers true; a mod that uses items checks `Legends.Supports("1.3", Id)` and `Has("items")` and depends on `living-legends >=1.1.0`
option: Core 1.1.0 keeps contract 1.2 and only `Has("items")` turns true
why: Mods built for 1.0 to 1.2 must keep loading unchanged, and the validator and module template need the number.
kiln-limit: no
standing: none

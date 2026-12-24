# Question plan: Living Legends core 1.3.0 Provides list

Thread core-1.3-provides. Written by the spec interviewer, 2026-12-22. Ask in this order.
Asked for (a hook-request message from the EnshroudedModKit project, which is news and not Marshall's OK): an optional "provides" field in legends.module.json listing the items, effects and resources a mod adds, by the names it registers; in the schema, the validate tool and CONTRACT.md; lowest contract 1.5. Used for `new-provides` messages and the Provides column of COMPATIBILITY.md.
Code read (LivingLegends main abf0dd1, v1.2.0): integration\CONTRACT.md "Describe the mod" and "Depend on core", module-manifest.schema.json, module-template.md, tool\Validator.cs, tool\Brief.cs, tool\Program.cs.
- The schema and Validator.cs refuse any field they don't know ("no such field"), so a mod can't list anything until both change.
- The contract tension is real if the field follows the existing pattern. The validator makes a mod with choices ask for 1.1 and one with its own intensity ask for 1.2, and checks the core dependency to match (1.3 needs >=1.1.0, 1.4 needs >=1.2.0). Done the same way, `provides` would need contract 1.5 and >=1.3.0. Nothing technical forces that: no code reads the manifest at runtime.
- The tool answers only pass or fail; it has no warnings. It reads the manifest and the .csproj or kiln.mod.json, never the mod's code.
- `Legends.Contract` is "1.4" in core\Api.cs. Core102, 103, 104, 110, 110Fix, 120 and 120Fix tests pin it, and several say 1.5 is refused, so raising it means updating those lines.
What the mods add today (each repo's origin/main):
- Larder 1.3.1 (contract 1.3, >=1.1.0): items LivingLarder_SpoiledMeat, _SpoiledDairy, _SpoiledProduce, _SpoiledMeal; the chest `icebox`, from blocks\icebox.json and not through core.
- Lethargy 1.1.0-test.1 (contract 1.4, >=1.2.0-test.2): a sleeping bag, a tent and a campfire through core; statuses tired, exhausted, sleepless, slow-exhausted, slow-sleepless, dark-edges straight through Kiln.
- Landmarks 1.0.0: no items or effects found; its legends.module.json is on this PC but not on its origin/main.
- No mod adds anything it calls a resource.
Standing answers: none settles a question here. release-order-source and core-1-3-tent-and-camp-pack say what else is in 1.3.0, and shape Q1.
Settled and not asked: the field is optional, and so is each list in it; a mod lists only what it adds, not game things it uses; recipes aren't listed; the file stays out of the zip and nothing reads it in game, so there is no in-game check and no skip command; filling in the lists for Larder and Lethargy is those projects' work (Out of scope), and so are the `new-provides` messages and COMPATIBILITY.md.

## Q1
question: When should mods get the new "what this mod adds" list: as part of core 1.3.0, or on its own now? Players never see it either way.
suggested: As part of core 1.3.0, which is already due to bring contract 1.5. Until then mods keep naming what they add in their release summaries
option: On its own now: only the mod-maker guide and the checking tool change, no new core zip, and the contract stays 1.4 until 1.3.0
option: Not at all: mods keep using release summaries
why: It decides whether this is a small change to the guide and tool, or one piece of 1.3.0 that arrives with the new contract number.
kiln-limit: no (checked: Kiln isn't involved; only integration\tool reads legends.module.json)
standing: none

## Q2
question: Should a mod have to require core 1.3.0 just to list what it adds? If so, Larder, which works on core 1.1.0 today, would make its players update core only for a list they never see.
suggested: No: any mod can fill in the list and keep the core version it needs now. The guide says the list arrived with the version picked in Q1
option: Yes: a mod with the list must ask for contract 1.5 and require core 1.3.0, the way choices and intensity work
why: It decides what the checking tool demands of a mod that has the list, and the tests for it.
kiln-limit: no (checked: Validator.cs contract and dependency checks; the rule is ours, not Kiln's)
standing: none

## Q3
question: What should go in the "items" list, and what is a "resource"? Mods also add things you place, like the Icebox and the tent, and no Living mod adds a resource yet.
suggested: Items is anything you can carry or place, so the Icebox, tent and campfire go there. Effects is buffs and debuffs. Resources is raw materials meant for crafting. Each thing goes in one list only
option: Same, but with a fourth list, "props", for things you place
option: Only items and effects for now; add resources when a mod has one
why: It sets which lists the file has, and other mods look in them to find what they can use.
kiln-limit: no (checked: the lists are our own labels; nothing is registered from them)
standing: none

changed: 2026-12-23, Marshall moved from the suggested answer to the "props" option.

## Q4
question: Which name should the list use: the fixed name in the mod's code (LivingLarder_SpoiledMeat, slow-exhausted), or the name players see (Spoiled Meat, Heavy legs)?
suggested: The code name only, as the request asks. It's what another mod needs to find the thing, and it never changes after release
option: Both, so your cards and the compatibility table can show the player name
option: The player name only
why: It decides whether each entry is one name or a pair, and what the tool checks.
kiln-limit: no (checked: CONTRACT.md "Never change a released GUID or name"; Lethargy GameDebuffs.cs, status ids come from the code names)
standing: none

## Q5
question: How hard should the checking tool look at the list?
suggested: Check the form only: known lists, no empty names, nothing listed twice. The guide tells mod makers to update the list whenever they add something
option: Also search the mod's own files for each name and fail if one isn't there. That catches typos and removed things, but not something the mod forgot to list
why: It decides whether the tool starts reading mods' code, which it doesn't do today, and how many tests this needs.
kiln-limit: no (checked: Validator.cs reads only the manifest and the .csproj or kiln.mod.json)
standing: none

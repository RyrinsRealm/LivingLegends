# Living Legends Core 1.3.0 Provides list

## What it is
A Living mod can list what it adds (items, effects, resources and props) in a new optional `provides` field of its `legends.module.json`, so other Living mods can find something they could work with. The manifest schema, the validate tool, CONTRACT.md and the module template learn the field. It is one part of core 1.3.0, contract 1.5. Players never see it, and nothing changes in game.

## Rules
1. Where it ships (Q1): with core 1.3.0, contract 1.5, in the place the master release order gives core 1.3.0 (EnshroudedModKit, `docs/planning/MASTER-RELEASE-ORDER-*.md`). Only the order counts.
2. The numbers don't move here (lead's pick, not an owner answer): this spec raises neither `Legends.Contract` ("1.4") nor core's version. The rest of core 1.3.0 (item models, prop colliders, mod links) raises both. So the titles of CONTRACT.md and the schema, `api-surface.json`, and every test that pins "1.4" stay as they are, no file under `core\` changes except the tests, and this part has no zip or release of its own.
3. The field (Q3, Q4): `"provides": { "items": [...], "effects": [...], "resources": [...], "props": [...] }` at the top level of `legends.module.json`. Each list holds names as text.
   - `items`: anything a player carries (Larder's `LivingLarder_SpoiledMeat`).
   - `effects`: buffs and debuffs.
   - `resources`: raw materials meant for crafting.
   - `props`: things a player places, so chests, beds, tents and campfires go here (Larder's `icebox`, Lethargy's sleeping bag, tent and campfire). Something carried only to be placed is a prop, not an item.
   - A name is the fixed one in the mod's code (`LivingLarder_SpoiledMeat`, `slow-exhausted`, `icebox`), never the name players see.
   - A mod lists only what it adds, not the game's things it uses. Recipes aren't listed. (settled from the request)
4. All of it is optional (the request): `provides` can be left out, and so can each list in it. `{}` and empty lists pass. A manifest without `provides` passes exactly as before.
5. No newer contract or core (Q2): a mod on any contract from 1.0 may fill it in and keep its `contract` and its `living-legends` dependency. The validator adds no contract or dependency check for it.
6. What the validator refuses (Q5, form only): it never looks for the names in the mod's code. Its lines, in the existing `<file>: <field>: expected <format>, found <value>` style and exit code 1, one for each fault:
   - not an object, null included: `legends.module.json: provides: expected { "items", "effects", "resources", "props" }, found <value>`
   - a list that isn't a list, null included: `legends.module.json: provides.effects: expected a list of names, found <value>`
   - an entry that isn't text, or is empty or only spaces: `legends.module.json: provides.items[1]: expected a name, not empty, found <value>`
   - any other field: `legends.module.json: provides.recipes: expected no such field (the contract has none), found <value>`
   - a repeated name: rule 7.
   There is no other rule on a name's shape.
7. Each thing goes in one list only (Q3, Q5): a name listed twice is refused, in the same list or in two different ones: `legends.module.json: provides.resources[0]: expected a name not used before in provides, found resin`. The lists are read in the order items, effects, resources, props, whatever their order in the file, and the later one gets the line. Names are compared exactly, so `tent` and `Tent` are two names (lead's pick).
8. `integration\module-manifest.schema.json`: `provides` joins `properties` and not `required`. It is an object with `additionalProperties` false, no `required`, a description that names contract 1.5, and the properties `items`, `effects`, `resources` and `props` in that order, each an array with `uniqueItems` true of strings with the pattern `\S`. A schema can't compare two lists, so only the tool finds a name that is in two of them.
9. `integration\CONTRACT.md`, "Describe the mod" (Q1 to Q5): the fields are no longer "all of them required"; all but `provides` are. A `provides` entry says, in these words where quoted: it is "optional" and arrived with "contract 1.5" and "core 1.3.0"; a mod on any contract from 1.0 may fill it in "without changing its `contract` or its core dependency"; `items` is "anything you carry", `effects` is "buffs and debuffs", `resources` is "raw materials" meant for crafting, `props` is "things you place"; each thing goes in "one list only", under its name in the code; and update it "whenever you add something".
10. `integration\module-template.md`: the example manifest gets `provides`, with `items` holding `LivingMod_Bundle` and `props` holding `living-mod-tent`, the item and the prop its `OnLoad` registers. Its `contract` and dependency stay as they are. The brief copies the schema, CONTRACT.md and the template already, so `Brief.cs` doesn't change.
11. `CHANGELOG.md`: a `## [Unreleased]` section with a line that starts "For mod makers:" and names `provides` and `legends.module.json`. (house rule)
12. One older test moves on with this spec: `Core102Tests.ManifestSchemaHasTheAgreedFields` pinned the schema's exact fields, all required. It now expects `provides` among them and not required. Nothing else in it, and no other older test, changes.

## Known Kiln limits
None. Kiln never reads `legends.module.json`; the field is ours, and only `integration\tool` reads it.

## Out of scope
- Raising the contract to 1.5 or core to 1.3.0, and the rest of core 1.3.0: item models, prop colliders, mod links (rule 2).
- Filling in `provides` for Larder, Lethargy or any other mod: each mod's own project does that.
- The `new-provides` messages, COMPATIBILITY.md and `docs/instructions/legends.md`: EnshroudedModKit's.
- Checking the lists against a mod's code, or a warning for a mod that has none (Q5).
- Reading `provides` in game, or one mod finding another while the game runs (mod links).
- Names players see (Q4).

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- ManifestSchemaHasTheAgreedFields: the schema's fields are the seven old ones plus provides, and only the seven are required
- SchemaDescribesProvides: an object of four optional lists of unique names, no other field; today's real names fit and empty ones don't
- ValidatorAcceptsProvidesOnAnyContract: a filled-in provides passes on contract 1.0, 1.3 and 1.4 with the core dependency each already has
- EachProvidesListCanBeLeftOut: {}, one list alone and empty lists all pass
- ValidatorNamesWhatIsWrongInProvides: the exact lines for a provides or a list of the wrong kind, an empty or non-text name and an unknown list
- ValidatorRefusesANameListedTwice: the exact line for a repeat in one list and across two; names that differ in case pass
- ContractTellsModMakersAboutProvides: "Describe the mod" has the wording of rule 9
- TemplateManifestListsWhatItsCodeAdds: the template's manifest lists its item and prop, and passes the validator
- ChangelogTellsModMakersAboutProvides: the CHANGELOG has the mod makers' line

Already covered, so not listed (these pass today and must keep passing): a manifest without `provides` in `Core102Tests.ValidatorPassesAGoodModule` and `ValidatorChecksComesAfter` and `Core120Tests.ValidatorWantsCore120ForContract14`; the brief's copy of the docs in `Core102Tests.BriefIsWrittenToDistAndPrinted`; contract "1.4" in the `Core102Tests` to `Core120FixTests` pins.

### In game
- None in game: nothing a player runs changes. Instead the lead runs `dotnet run --project integration\tool -- validate C:\Dev\Enshrouded\LivingLarder` from the Living Legends repo, and it still prints `pass: living-larder`.

### Your steps
A. No command: nothing changes in game, so there is nothing for you to test. PASS: the lead reports that every offline test passes and that Larder's manifest still validates.

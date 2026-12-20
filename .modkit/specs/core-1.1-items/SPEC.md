# Living Legends core 1.1.0 shared item pipeline

## What it is
A Living mod can add its own items, recipes and (for the proof build) a bed by handing core a description in its OnLoad, through `Legends.Items`. Core checks each one, registers it with Kiln under the GUID the mod wrote, logs one line for it and lists it with `legends items`. It is the road Living Lethargy's camping kit, Lanterns' fuel, Lifeblood's remedies and Larder 1.3.1's spoiled items take. Core 1.1.0 and Larder 1.3.1 release together, once the in-game proof of beds, add-on pictures and saved stacks passes.

## Rules
1. A mod adds a thing by handing core a description: `Legends.Items.Register(modId, ItemSpec)`, `Register(modId, RecipeSpec)` and, for the proof, `Register(modId, BedSpec)`, called in the mod's OnLoad after `Legends.Supports("1.3", Id)` and `Legends.Has("items")`. Core turns it into Kiln's `ItemDefinition` / `RecipeDefinition` (or a `BedBlock`) and registers it at once, the way Larder 1.3 registers its spoiled items. Core never calls an add-on's types. (Q1)
2. Every item and recipe has a fixed GUID the mod writes. Core refuses, with a reason and without calling Kiln (Q2):
   - an empty GUID, a blank mod id, a name that isn't 3 to 64 letters, digits and underscores starting with a letter, a blank `LooksLike` or a blank `DisplayName`;
   - a GUID the pipeline already has for another mod, or for the same mod under another name;
   - a name another item (or, for a recipe, another recipe) already has;
   - a GUID Kiln already has from a mod that registered it itself (core asks `NewContent.Definitions()` first), so two mods never both define one item.
   The same mod handing the same GUID and name again is fine: the answer is "already registered" and Kiln is not asked twice. A released GUID never changes.
3. An item's description is `Guid`, `Name`, `LooksLike` (the game item it is a copy of, which brings its model, picture and behaviour), `DisplayName`, `Description` and `Icon` (a PNG path in the mod's own folder, or null). Core hands them to Kiln unchanged: `BaseOn = LooksLike`, the rest by the same name. A copy of a game food or potion keeps that food's or potion's effect, since Kiln's clone does. (Q3)
4. A recipe's description is `Guid`, `Name`, `Station` (`hand`, or `0x` and 8 hex digits for a game station), `Inputs` and `Outputs` (1 to 32 each, counts 1 to 65535, names not blank) and `Switch` (one of the mod's own switch names, or null). Unlock is always `RecipeUnlock.Always`. Anything else is refused with the field that's wrong. (Q3)
5. Items with an effect of their own, loot, drops and trader lists are not in 1.1. (Q3)
6. Beds (Q4, held for the proof): a `BedSpec` is `Name` (3 to 64 lowercase letters, digits and hyphens), `LooksLike` (a game bed) and `DisplayName`. Core defines it with `Blocks.Define(name, new BedBlock { ... SpawnPoint = true, SkipsNight = true })`. Which mod's id Kiln gives a block core defines during an add-on's OnLoad is what the proof shows; the spec doesn't pin it. If the proof fails, `BedSpec` and its `Register` leave before release and placing goes on the ask-Kiln list. Plain items and recipes don't wait for it.
7. Own pictures (Q5, held for the proof): `Icon` goes to Kiln as given. The proof shows whether a PNG in the add-on's own folder shows when core registers the item. Until it passes, a pipeline item may show its `LooksLike` picture. Larder 1.3.1 needs its own pictures, so the tandem release waits on this proof. (Q5, Q10 owner correction)
8. Core ships no items of its own: no shared cloth, rope or oil. A shared material is added the first time a second mod needs it. (Q6)
9. Each registration logs one line and returns it: `items: <mod>:<name> registered 0x<id>` (8 hex digits), `items: <mod>:<name> already registered 0x<id>`, `items: <mod>:<name> waiting: switch <mod>:<switch> is off`, or `items: <mod>:<name> refused: <why>`. Kiln refusing (an `ArgumentException` or `NotSupportedException`) is recorded as refused with Kiln's message, and the next registration still works. (Q2, Q7)
10. Console (Q7):
    - `legends items` (everyone) lists, first, `Items: N from M mods`, then one line per thing: `<mod>:<name> <item|recipe|bed> 0x<id> registered`, `<mod>:<name> <kind> waiting: <why>` or `<mod>:<name> <kind> refused: <why>`.
    - `legends items give <mod>:<name> [count] [player name]` (Admin) puts a registered item or bed in that player's bag (the caller's with no name). A plain game item name (`Material_T1_Twigs`) works too, so a recipe's materials are on hand. Count 1 to 999, default 1. An unknown, waiting or refused item, a recipe, a bad count or an unknown player is refused with why. It logs `items: gave <n> <item> to <player>`.
    - `legends contract` answers and logs `contract: 1.3; items: yes`.
11. No switch of its own (Q8). An item registers whenever its mod is installed, so saved stacks never go missing. A recipe with a `Switch` waits until that switch of its mod is on: core sends waiting recipes at world ready and each time a switch turns on, once each. A recipe with no switch goes to Kiln at once. Turning a switch off takes the recipe away only at the next game start (see Known Kiln limits). The Living Legends page shows `Items: N from M mods` as one read-only line on core's block; N counts registered items and beds, M the mods they come from.
12. Saved stacks (Q9, held for release): the first test build's steps save, quit and reload with a pipeline item in a chest and in the bag, then start once without the proof mod (`[Missing: ...]` shows, the stacks stay) and once with it again (the stacks are back with their names and pictures). Core 1.1.0 isn't released until those steps pass.
13. Larder (Q10, owner correction 2026-12-20: Larder 1.3 had already released, so its four spoiled GUIDs are in players' saves). Larder 1.3.1, in its own thread, moves its four spoiled items onto `Legends.Items` with the same GUIDs (`f209a9b3-fbc6-4f63-946b-18f372a81e34`, `a99caec8-6227-4b7c-b123-5004145b74c9`, `1bc85fd6-a4db-4730-a308-ea0becbc48c0`, `928d2f09-8e5c-4aea-86d4-85dd5319ad5e`), the same names, `Material_T1_Twigs` and the same icons, so the Kiln item id (FNV-1a of the GUID) stays the same and saved stacks keep finding them. It stops registering them itself. Rule 2 keeps the two from both defining them. Core 1.1.0 and Larder 1.3.1 release together, after the proof in rules 6, 7 and 12 passes. (Q10, Q12)
14. Stand-in (Q11): `legends test items on|off` (Admin). On adds the stand-in mod `items-test`, in memory, through the same `Legends.Items` calls an add-on makes: the item `LegendsTest_Bundle` ("Test Bundle", like `Material_T1_Twigs`), the recipe `LegendsTest_Bundle_Recipe` at `hand` (2 `Material_T1_Twigs` to 1 `LegendsTest_Bundle`, no switch) and `LegendsTest_Copy`, which reuses the bundle's GUID so one refusal shows. It logs `items: stand-in items-test added`. Off logs `items: stand-in items-test removed (its items stay registered until the game closes)`. The GUIDs are fixed in core's source. On again in the same session answers "already registered".
15. Proof mod (Q4, Q5, Q9, Q10): a test-only Kiln mod `legends-items-proof` (version 0.1.0-test.1) in `proof\LegendsItemsProof\`, never released or put in core's zip. It depends on `living-legends >=1.1.0-test.1`, has `<KilnClients>mod</KilnClients>`, and in OnLoad registers through `Legends.Items` a Larder-shaped item `LegendsProof_SpoiledThing` ("Proof Spoiled Thing", like `Material_T1_Twigs`, `Icon = "icons/proof-spoiled.png"`, a PNG in its own folder) and the bed `proof-bed` ("Proof Bed", like `Prop_Decoration_Comfort1_T0_Bed_Cot`). Its GUID is new, never one of Larder's. It is the only way to show a second mod's folder and a second mod's removal.
16. Version 1.1.0 (test builds 1.1.0-test.N), contract 1.3, add-only on top of 1.0.4's 1.2: this branch rebases on core 1.0.4 before it merges. `Legends.Has("items")` is true and every other name false. Mods built for 1.0 to 1.2 load and work unchanged. A mod that uses items checks `Legends.Supports("1.3", Id)` and `Has("items")` and depends on `living-legends >=1.1.0`. (Q12)
17. The build writes the docs (the house pattern; the spec interviewer leaves them): `integration\CONTRACT.md` (title "contract 1.3", an Items section with `Legends.Items.Register`, `Legends.Has("items")` and `>=1.1.0`, and what isn't in 1.3), `integration\module-template.md` (`Legends.Supports("1.3", Id)`, `Legends.Has("items")`, `new ItemSpec`), `integration\api-surface.json` (regenerated), the validator (a manifest with contract 1.3 must depend on `living-legends >=1.1.0`), a What's new note for 1.1.0, and `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` (`legends items`, `legends items give`, `legends test items`, the new `legends contract` answer). `CHANGELOG.md` [Unreleased] is written already. (Q12, house rule)
18. Shape (so the tests and the build agree), all in `LivingLegends.Api`:
    - `sealed class ItemSpec` { `Guid Guid`, `string Name`, `string LooksLike`, `string DisplayName`, `string Description`, `string? Icon` } with init setters.
    - `sealed class RecipeSpec` { `Guid Guid`, `string Name`, `string Station`, `IReadOnlyList<(string Item, int Count)> Inputs`, `Outputs`, `string? Switch` }.
    - `sealed class BedSpec` { `string Name`, `string LooksLike`, `string DisplayName` }.
    - `sealed record ItemRecord(string ModId, string Kind, string Name, Guid Guid, string State, uint Id, string Problem)`: Kind `item`, `recipe` or `bed`; State `waiting`, `registered` or `refused`.
    - `sealed class ItemPipeline` with:
      - `ItemPipeline()` (no Kiln: everything waits) and `ItemPipeline(Func<ItemDefinition, uint> sendItem, Func<RecipeDefinition, uint> sendRecipe, Func<string, BedSpec, uint> sendBed)`; each send returns the Kiln id or throws;
      - `Register(string modId, ItemSpec)`, `Register(string modId, RecipeSpec)`, `Register(string modId, BedSpec)`, each returning `(bool Ok, string Message)`;
      - `static ItemDefinition ToKiln(ItemSpec)` and `static RecipeDefinition ToKiln(RecipeSpec)`;
      - `int SendRecipes(Func<string, string, bool> switchOn)` (mod id, switch name), returning how many it sent;
      - `IReadOnlyList<ItemRecord> All`, `string Summary`, `string List()`;
      - `ParseGive(string text)` returning `(bool Ok, string Message, uint Id, string Name, int Count, string Player)`: Id is the pipeline item's, 0 for a game item name.
    - `static ItemPipeline Legends.Items { get; }`. (tests, 2026-12-19)
19. Tests other threads wrote that pin the old version are updated by the build: `Core102Tests` (`Has("items")` false, contract and version) and, after the rebase, `Core104Tests.ContractIs12AndAcceptsOldMods`, `ApiSurfaceListsIntensityTypes` and `DocsDescribeLinked` (contract 1.2, version 1.0.4, `Supports("1.3")` false) move to 1.3 and 1.1.0. (tests, 2026-12-19)

## Known Kiln limits
- Placed things through core for another mod (Q4): beds, props and stations are Blocks, whose ids come from the mod id and the block's name, and `Blocks.Define` makes them "as the calling mod's" (Kiln 0.2.0-dev.33.4, `modding\world-blocks.md` line 175, `api-index\Blocks-core-1.md`). Whose id a block gets when core defines it during an add-on's OnLoad is not documented and nobody has tried it. Held for the proof build (steps F, G, I to K). A prop placed outside a base is not kept after a restart, the game's own rule, so the steps place the bed inside a base.
- An add-on's own PNG through core (Q5): `ItemDefinition.Icon` is a PNG relative to the registering mod's folder (`api-index\Content.md` line 722), and the registering mod here is core. A PNG of one mod registered by another has not been tried. PNG paths are not sent to players, so every player needs the add-on. Held for the proof build (step E); Larder 1.3.1 waits on it.
- Saved stacks of a mod item across save, quit, reload and removing the mod (Q9): Kiln keeps placeholders (`[Missing: <mod>:<item>]`) and gives the stacks back when the mod returns, proven only in Kiln's lab with no player (`services\content.md` "Lifecycle" and "Missing content"); Larder 1.3 never tested it in a game. Held for release (steps H to K). Which mod the placeholder names when core registered the item is part of what step J shows.
- Taking one recipe off its station while the game runs (Q8): Kiln documents no call for it. Only unloading a mod does, and Kiln keeps a definition for the life of the process. A mod's recipe switch turned off takes the recipe away at the next game start. Hosting a second world in the same session keeps the first world's recipes. Goes on the ask-Kiln list.
- Each limit is also in `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` ("Kiln limits from Living Legends core 1.1 spec").

## Out of scope
- Larder 1.3.1's own code: moving the four spoiled items onto core is its own thread. Core's steps prove the same shape with the proof mod's Larder-shaped item (step E).
- Living Lethargy 1.1's camping kit (its own thread, once core 1.1.0 ships).
- Props, stations, workshops and other placed things besides the proof bed.
- Items with effects of their own, loot, drops, trader lists.
- Shared base materials in core.
- Coins: they are a ModValues currency only core writes, not items.
- Our own models for kit pieces (they wait on the camp model probe).
- Hosting a second world in one session.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- ItemSpecGoesToKilnUnchanged: ToKiln(ItemSpec) gives an ItemDefinition with the same GUID, name, BaseOn = LooksLike, display name, description and icon
- RegisterSendsItemAndLogsId: a good item goes to Kiln once; the answer is `items: <mod>:<name> registered 0x<id>` and the record is registered with that id
- RegisterRefusesBadItems: empty GUID, blank mod, bad names, blank LooksLike or DisplayName are refused with a reason and Kiln is never asked
- GuidAndNameAreOneItemEach: a GUID another mod has, a GUID under a second name and a name taken twice are refused; the same item again is "already registered" and not sent twice
- KilnRefusalIsRecorded: Kiln throwing ArgumentException or NotSupportedException is recorded as refused with its message, and the next item still registers
- ReleasedGuidKeepsItsKilnId: Larder's four released GUIDs through the pipeline keep their names, base and icons, get the FNV-1a id they have in saves, and a second mod can't take them
- RecipeChecksStationsAndCounts: hand and 0x stations are taken; a bad station, empty or overlong lists and counts outside 1..65535 are refused; ToKiln keeps the GUID, name, station and Always
- RecipeWaitsForItsModsSwitch: a recipe with a switch waits while it's off, is sent once when it's on, and a recipe with no switch is sent at once
- BedGoesThroughBlocks: a bed goes to the bed sender with its mod id, is listed as kind bed; bad names and a blank look are refused; the same bed again isn't sent twice
- ItemsListAndSummary: `Items: N from M mods` counts registered items and beds per mod; List has one line per thing with its kind, id, state and why
- GiveParsesModItemsAndGameItems: `<mod>:<name> [count] [player]` and a game item name parse; unknown, recipe, refused, count 0 or 1000 and junk are refused
- ItemCommandsAreThere: `legends items`, `legends items give` (Admin) and `legends test items on|off` (Admin) exist; the stand-in items-test, its bundle and the page's Items line are in core
- ContractIs13WithItems: Contract "1.3", Supports 1.0 to 1.3, not 1.4 or 2.0, version 1.1.0, Has("items") true and nothing else, Legends.Items is an ItemPipeline, What's new is 1.1.0
- ApiSurfaceListsItemTypes: api-surface.json has contract 1.3, ItemPipeline, ItemSpec, RecipeSpec, BedSpec, ItemRecord and Legends.Items
- DocsDescribeItems: CONTRACT.md is contract 1.3 with Legends.Items.Register, Has("items") and >=1.1.0; the template uses Supports("1.3", Id) and ItemSpec; KILN-COMMANDS.md lists the new commands
- ValidatorWantsCore110ForContract13: a manifest with contract 1.3 that depends on living-legends >=1.0.2 fails on its dependency; with >=1.1.0 it passes
- ProofModIsThere: proof/LegendsItemsProof is a Kiln mod legends-items-proof that depends on living-legends, ships a PNG and registers an item with an Icon and a BedSpec through Legends.Items

### In game
- Load (server and client, with legends-items-proof installed): kiln.log shows living-legends 1.1.0-test.1 and Faults 0, `items: legends-items-proof:LegendsProof_SpoiledThing registered 0x` and `items: legends-items-proof:proof-bed registered 0x`.
- `legends contract` answers and logs `contract: 1.3; items: yes`.
- `legends test items on` logs `items: stand-in items-test added`, `items: items-test:LegendsTest_Bundle registered 0x`, `items: items-test:LegendsTest_Bundle_Recipe registered 0x` and `items: items-test:LegendsTest_Copy refused:` naming the bundle's GUID.
- `legends items` answers with `Items: 3 from 2 mods` first, then the bundle, its recipe, the refused copy, the proof item and the proof bed.
- `legends items give items-test:LegendsTest_Bundle 1` logs `items: gave 1 items-test:LegendsTest_Bundle to <name>`.
- `legends items give items-test:Nothing` and `legends items give items-test:LegendsTest_Bundle 0` are refused: the answer says why and kiln.log has no `gave` line for them.
- `legends test items on` a second time answers `already registered` for the bundle and its recipe.
- `legends test items off` logs `items: stand-in items-test removed (its items stay registered until the game closes)`.

### Your steps
Part 1, on the dedicated server (core 1.1.0-test.1 and legends-items-proof 0.1.0-test.1 on the server and on your PC).
A. <lead> fires this on the server: `legends contract`, then `legends items`. PASS: `contract: 1.3; items: yes`, and the list starts `Items: 2 from 1 mods` with the proof item and the proof bed registered, each with a 0x id.
B. <lead> fires this on the server: `legends test items on`, then `legends items`. PASS: `Items: 3 from 2 mods`; Test Bundle and its recipe registered, and `items-test:LegendsTest_Copy item refused:` naming the bundle's GUID.
C. Join the server and press F8. <lead> fires this: `legends items give items-test:LegendsTest_Bundle 5 <your character>`. PASS: the page's core block reads `Items: 3 from 2 mods`, and 5 Test Bundle are in your bag with the Twigs picture and the name and text on hover.
D. Craft it by hand. <lead> fires this: `legends items give Material_T1_Twigs 4 <your character>`; then you open your crafting menu and craft one Test Bundle. PASS: the recipe is listed, takes 2 Twigs and you now have 6 Test Bundle.
E. A Larder-shaped item with its own picture. <lead> fires this: `legends items give legends-items-proof:LegendsProof_SpoiledThing 1 <your character>`. PASS: Proof Spoiled Thing is in your bag with the proof mod's own picture, not Twigs. Take a screenshot of the bag slot and its hover.

Part 2, solo in your own world, both mods installed.
F. A bed through core. <lead> fires this: `legends items give legends-items-proof:proof-bed`; then you place it inside your base. PASS: it places, looks like the cot and is called Proof Bed. Take a screenshot.
G. Sleep in it. <lead> fires this: `legends test time 22:00`; then you use the bed. PASS: you sleep and wake in the morning, as in a game bed.
H. Stacks to keep. <lead> fires this: `legends items give legends-items-proof:LegendsProof_SpoiledThing 4`; then you put 2 in a chest inside your base. PASS: the chest holds 2 and your bag 2.
I. Save, quit and reload. No command: quitting to the desktop and starting again is the thing under test, so you quit the game, start it and open the same world. PASS: the chest still holds 2 and your bag 2, with their name and own picture, the bed still stands, and kiln.log has no "Removed invalid Item".
J. Without the proof mod. No command: agents may not move files out of the game folder, so you quit, move `kiln\mods\legends-items-proof` out of the game folder to your desktop, start the game and open the world. PASS: the chest and bag still hold 2 each, now called `[Missing: ...]`, and kiln.log has `missing content:` naming LegendsProof_SpoiledThing. The lead notes which mod the placeholder names and what the bed did.
K. The proof mod comes back. No command: you quit, move the folder back into `kiln\mods`, start the game and open the world. PASS: 2 Proof Spoiled Thing in the chest and 2 in your bag, with the name and own picture back, and the bed still stands.

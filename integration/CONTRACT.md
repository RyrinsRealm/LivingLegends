# Living Legends integration contract 1.4

What a Living mod may count on from Living Legends core, and what core asks of it in return. Core 1.0.2 is the first
core that keeps contract 1.0, core 1.0.3 the first that keeps 1.1, core 1.0.4 the first that keeps 1.2, core 1.1.0 the
first that keeps 1.3, core 1.2.0 the first that keeps 1.4. Each one only adds to the one before: a mod built for 1.0
to 1.3 runs on a 1.4 core unchanged.

## The only door

A Living mod talks to core through the public types in the `LivingLegends.Api` namespace of core's exported
`LivingLegends.dll`, and nothing else: not core's other types, not its files, not its ModValues by name.
`integration\api-surface.json` lists every public type and member in that namespace; it is generated from the built
core, so it is always what the DLL really has.

## Ask first

The first thing a Living mod does in `OnLoad` is ask:

```csharp
if (!Legends.Supports("1.4", "<your mod id>")) return;
```

Ask for the lowest contract the mod needs: `"1.0"` for a mod with only switches, `"1.1"` for one that uses choices,
numbers or text lists, `"1.2"` for one with its own intensity, `"1.3"` for one that adds items, `"1.4"` for one that
adds props or uses the bed fields 1.4 brought.

When the answer is false, the mod registers nothing (no welcome steps, no settings, no commands, no events) and stays
off. Core tells the host once, in chat and as a warning in kiln.log:
"`<your mod id>` needs Living Legends contract `<n>`; this core has `<core's>`, so it stays off."

A core supports a contract with its own major number and a minor number no higher than its own: core with 1.4 runs a mod
built for 1.0, never one built for 2.0. `Legends.Contract` is the contract this core keeps. `Legends.Has(name)` answers
whether a capability beyond the contract is there: in 1.4 `Legends.Has("items")` and `Legends.Has("props")` are true,
and every other name false. `legends contract` answers `contract: 1.4; items: yes; props: yes`.

## Settings

A mod's block on the Living Legends page holds its settings, in the order it registers them. Each one has a name, a
kind, and read and write callbacks; core calls them on the tick thread, from the page, the welcome and
`legends set <mod>:<name> <value>`.

```csharp
Legends.Settings.Register(Id, "Living Lethargy",
[
    Setting.Switch("enabled", () => config.Value.Enabled, on => { config.Value.Enabled = on; config.Save(); }),
    Setting.Choice("rested", ["light", "deep", "full"], () => config.Value.Rested, s => { config.Value.Rested = s; config.Save(); }),
    Setting.Number("days", 1, 10, 1, () => config.Value.Days, d => { config.Value.Days = d; config.Save(); }),
    Setting.TextList("coffee", () => config.Value.Coffee, list => { config.Value.Coffee = [.. list]; config.Save(); }),
]);
```

| Kind | Factory | On the page | As text (`legends set`, `Settings.Get`) |
|---|---|---|---|
| switch | `Setting.Switch(name, read, write)` | a tick box | `on` or `off` |
| choice | `Setting.Choice(name, states, read, write)` | a dropdown | one of the states (any case on the console) |
| number | `Setting.Number(name, min, max, step, read, write)` | - and + buttons | `2.5`, from min to max on a step from min |
| text list | `Setting.TextList(name, read, write)` | one text box | names separated by commas: `latte, flat white` |

A text-list name is letters, digits, spaces, `-`, `_` and `'`. Core checks every value before it calls write: a state
that isn't in the list, a number outside min to max or off its step, or a list with a bad or empty name is refused. The
old value stays, write is not called, and kiln.log has one line, `options: refused <mod>:<name> '<value>': <why>`.
Nothing is clamped.

`Settings.NamesOf`, `KindOf`, `Get`, `TrySet` and `SetFromCommand` read and set them by name, with the same checks.
The 1.0 call, `Register(modId, title, switchNames, read, write)`, still works and makes switches. A joined player sees
the host's values as text, with no controls.

A welcome step can show some of its mod's settings under its text, with the same controls as the page:

```csharp
Legends.Walkthrough.Add(Id, "rest", "Pick how deep rest goes.", null, ["rested", "days"]);
```

A change in the welcome is the same change as on the page. `Walkthrough.SettingsOf(modId, stepId, isLoaded)` gives a
step's names.

## Intensity

The shared intensity sits at the top of the Living Legends page: Gentle, Normal or Harsh, Normal until the player picks
one, saved per world. Off is no step since core 1.0.4: a mod turns off with its own switch. `Intensity.Off` stays in the
enum, still 0, so mods built for 1.0 and 1.1 load; a world saved Off reads as Normal. `Legends.Intensity` is the shared
step (Off only while no core runs).

From contract 1.2 a mod can have its own intensity: Linked, Gentle, Normal or Harsh (`IntensityChoice`). Linked follows
the shared step. The mod keeps its choice in its own per-world settings (`Config.RegisterWorld`), starting on Normal,
and hands core read and write:

```csharp
Setting.Intensity(() => world.Value.Intensity, choice => { world.Value.Intensity = choice; world.Save(); }),
```

Its name and kind are both `intensity`, and the mod's block starts with it wherever it is in the list. The page shows it
as a dropdown, "Linked (Normal)" while linked, with the shared step in brackets. `legends set <mod>:intensity linked`
and `legends intensity <mod> harsh` set it with the same checks; Off, or anything else, is refused and write is not
called. "Link every mod" (and `legends intensity link-all`) writes Linked into every mod not linked yet.

- `Legends.IntensityOf(Id)` is the step the mod runs on: its own, or the shared one when it is Linked. A mod with no
  intensity of its own (built for 1.0 or 1.1) gets the shared step.
- `Legends.IntensityChanged` is raised on the tick thread with the new shared step each time it changes, so a linked
  mod can reset its numbers at once. Setting the step it already has, or a refused one, raises nothing. A handler
  that throws is named in core's log, and the other mods still hear it.
- Core reads the mod's choice with its read callback whenever it needs it, and never writes it at load: a world that
  saved a step keeps it.

## Items

From contract 1.3 a mod adds its items and recipes through core, never with `Content.Items.Register` of its own. Core
checks each one, registers it with Kiln at once, logs one line for it and lists it with `legends items`. Register in
`OnLoad`, after the contract and the capability:

```csharp
if (!Legends.Supports("1.3", Id) || !Legends.Has("items")) return;

Legends.Items.Register(Id, new ItemSpec
{
    Guid = Guid.Parse("<a new GUID>"),                            // fixed forever: saved stacks find the item by it
    Name = "LivingLethargy_Rope",
    LooksLike = "Material_T1_Twigs",                              // the game item it copies: model, picture, behaviour
    DisplayName = "Rope",
    Description = "A coil of rope.",
    Icon = "icons/rope.png",                                      // a PNG in your mod's folder, or null for the copy's
});
Legends.Items.Register(Id, new RecipeSpec
{
    Guid = Guid.Parse("<another new GUID>"),
    Name = "LivingLethargy_Rope_Recipe",
    Station = "hand",                                             // or a game workshop, "0x6b8247d6"
    Inputs = [("Material_T1_Twigs", 2)],
    Outputs = [("LivingLethargy_Rope", 1)],
    Switch = "camping",                                           // one of your switches, or null for always
});
```

- **An item** (`ItemSpec`) is `Guid`, `Name`, `LooksLike`, `DisplayName`, `Description` and `Icon`. Core hands them to
  Kiln unchanged, `LooksLike` as the clone's base: a copy of a food or potion keeps its effect. Its Kiln id is the
  FNV-1a of the GUID, so it is the same in every save, on every PC. An item registers whenever its mod is installed,
  switch or no switch. Warning: when a mod is taken out, Kiln keeps only bag stacks, which wait as `[Missing: ...]`
  and come back with the mod. On a self-hosted world, its stacks in chests and its placed blocks (a bed) are lost for
  good (a Kiln limit, reported). Tell players to keep your mod installed while its
  things are in chests or placed.
- **A recipe** (`RecipeSpec`) is `Guid`, `Name`, `Station` (`hand`, or `0x` and 8 hex digits for a game workshop),
  `Inputs` and `Outputs` (1 to 32 each, counts 1 to 65535) and `Switch`. It is always unlocked. One with a `Switch`
  waits until that switch of the mod is on, then goes to Kiln once; turning the switch off takes it away at the next
  game start, since Kiln keeps a definition for the life of the process.
- **A name** is 3 to 64 letters, digits and underscores, starting with a letter. Start it with your mod's name.
- Core refuses, with the reason and without asking Kiln: an empty GUID, a bad name, a blank `LooksLike` or
  `DisplayName`, a bad station or list, a GUID another mod (or another of your names) has, a name another item or
  recipe has, and a GUID Kiln already has from a mod that registered it itself. The same item handed over again is
  `already registered`. Kiln's own refusals are recorded the same way, and the next registration still works.
- `Register` answers `(bool Ok, string Message)`, and the message is the log line:
  `items: <mod>:<name> registered 0x<id>`, `already registered 0x<id>`, `waiting: switch <mod>:<switch> is off` or
  `refused: <why>`. `Legends.Items.All` has an `ItemRecord` per thing; `Summary` is the page's `Items: N from M mods`.
- Never change a released GUID or name: the saves keep the id.
- Core ships no items of its own: no shared cloth, rope or oil.
- `BedSpec` (`Name` in lower case with hyphens, `LooksLike` a game bed, `DisplayName`) registers a bed that is a spawn
  point and sleeps the night through, under the add-on's name in Kiln. From contract 1.4 a bed has more fields: see
  Beds and props.

## Beds and props

From contract 1.4 a mod adds props (a tent, a campfire) and gives its beds and props their own comfort, recipe, model
and picture, through the same `Legends.Items.Register`. Ask for both first:

```csharp
if (!Legends.Supports("1.4", Id) || !Legends.Has("props")) return;

Legends.Items.Register(Id, new BedSpec
{
    Name = "camp-bedroll",                                        // fixed forever: Kiln makes the id from it
    LooksLike = "Prop_Decoration_Comfort1_T0_Bed_CrudeMatress",   // the starter: what shows until the model is cooked
    DisplayName = "Bedroll",
    Description = "Sleep anywhere.",
    Model = "models/bedroll.glb",                                 // a glTF in your folder, with a step in assets/cook.json
    Icon = "icons/bedroll.png",                                   // needed with a Model
    Lies = new SpotSpec { X = 0, Y = 0.15, Z = 0, Facing = 180 }, // needed with a Model
    SkipsNight = false,                                           // left out: true, as a 1.1 bed
    Comfort = new ComfortSpec { Category = "bed", Amount = 3 },
    OutsideBase = true,
    Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [("Material_T1_Twigs", 1)] },
});
Legends.Items.Register(Id, new PropSpec
{
    Name = "camp-fire",
    LooksLike = "Prop_Decoration_Comfort2_T1_Hearth_Bonfire",
    DisplayName = "Campfire",
    Description = "Keeps the cold off.",
    Comfort = new ComfortSpec { Category = "hearth", Amount = 4, Range = 8, Warmth = 3 },
    OutsideBase = true,
    Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [("Material_T1_Twigs", 3)] },
});
```

- **A prop** (`new PropSpec`) is `Name`, `LooksLike` (a game item that places something), `DisplayName`,
  `Description`, `Comfort`, `Recipe`, `Model`, `Icon` and `OutsideBase`. It has no GUID: Kiln makes its id from the
  mod and the name, so never change a released name. It counts in `Items: N from M mods`, `legends items` lists it as
  `prop`, and `legends items give` gives it. A block name is one bed or one prop: a prop under a name one of your beds
  has is refused, and the other way round.
- **A bed** (`BedSpec`) gains `Description`, `SpawnPoint` and `SkipsNight` (each true when left out, so a 1.1 bed is
  unchanged), and the fields below.
- **Comfort** (`ComfortSpec`): `Category`, one of the game's 17 by name in any case (hearth, bed, chair, table, bench,
  throne, bathtub, sink, toilet, shower, carpet, illumination, flame, trophy, stool, kitchen, wellness), `Amount` (0
  to 10), `Range` (1 to 30 metres, 5 when left out) and `Warmth` (0 to 10, 1 when left out). Null keeps the look's own
  comfort. Only the best of a category counts near a player, as the game's rule goes. Core sets only these bounds:
  pick your own numbers.
- **A recipe** (`BlockRecipeSpec`): `Station` (`hand`, or `0x` and 8 hex digits) and `Inputs` (1 to 32 stacks,
  counts 1 to 65535, game items or your own). It becomes the block's own recipe, made once at load. That means it is
  listed whenever the mod is installed: your switch can't hold it back, unlike a `RecipeSpec`. Null: no recipe.
- **A model of your own** (`Model`): a `.glb` or `.gltf` path in your mod's folder (`models/bedroll.glb`), relative,
  with no `..`, no drive and no leading slash. Ship the glTF, add `models` and `assets` to `KilnModFolders`, and give
  it a model step in your own `assets/cook.json`, since the cook doesn't read code:
  `{ "op": "model", "gltf": "../models/bedroll.glb", "mode": "new", "materials": "gltf", "name": "models/bedroll", "stem": "bedroll" }`.
  `name` is the path without its extension, since the model's GUID follows from it; `stem` names the cooked files and
  can't hold a `/`, so the cook refuses the step without it. The launcher cooks it on each PC (`kiln cook` on a
  server). `LooksLike` is still needed: it is the starter, and what shows until the model is cooked. A model means the mod is `clients: mod`.
- **A picture** (`Icon`): a `.png` path in your folder, or `item:<name>`. Needed with a `Model`, since the item's
  picture does not come from its model; otherwise null keeps the look's picture.
- **Where the player lies** (`Lies`, beds only, `SpotSpec`): `X`, `Y`, `Z` in metres from the bed's origin in its own
  axes (each -4 to 4) and `Facing` in degrees about the vertical (0 to 360, 0 is the bed's +z). Needed with a
  `Model`: a model of your own keeps the starter's spot. Null keeps the look's.
- **Outside a base** (`OutsideBase`): true lets it be placed outside a base too, false only inside one, null as the
  look places.
- Core refuses a bad value before Kiln is asked, and the refusal names the field: `Comfort.Amount`, `Recipe.Station`,
  `Model`, `Icon`, `Lies.X`, and so on. `legends items show <mod>:<name>` answers every field core handed Kiln for a
  bed or prop.

Two things a player can lose, which core doesn't keep or put back:

- The game keeps nothing placed outside a base over a restart: a prop placed outside a base is gone the next time the
  world starts. Keeping a camp is your mod's job.
- On a world you host, a mod turned off loses its placed things: the game drops them when it loads without the mod.

## Describe the mod

Keep `legends.module.json` beside the mod's project file. It is source only and never goes in the mod's zip. Its
fields are in `module-manifest.schema.json`, all but `provides` required:

- `moduleId`: the mod's Kiln id, `living-<name>`.
- `displayName`: the mod's name as players see it.
- `version`: `<major>.<minor>.<patch>`, with an optional `-<pre>`.
- `contract`: the lowest contract the mod needs, `"1.0"` to `"1.4"`. A mod with choices, numbers or text lists needs
  `"1.1"`, one with its own intensity `"1.2"`, one that adds items `"1.3"`, one that adds props or uses 1.4's bed
  fields `"1.4"`.
- `comesAfter`: the Living mod whose welcome steps come before this mod's, or `null`.
- `welcomeSteps`: each step's `id` and `text`, as the mod passes them to `Legends.Walkthrough.Add`, and from contract
  1.1 the `settings` it shows (names from `settings`). A step's full id is `<moduleId>:<id>`.
- `settings`: the `title` and `switches` the mod passes to `Legends.Settings.Register`, from contract 1.1 its
  `choices` (`name`, `states`), `numbers` (`name`, `min`, `max`, `step`) and `textLists` (names), and from contract
  1.2 `"intensity": true` when it registers `Setting.Intensity`. No other setting may be called `intensity`.
- `provides`: what the mod adds, so other Living mods can find something to work with. It is optional, and so is each
  list in it. It arrived with contract 1.5 and core 1.3.0, and a mod on any contract from 1.0 may fill it in
  without changing its `contract` or its core dependency. Update it whenever you add something.
  - `items`: anything you carry.
  - `effects`: buffs and debuffs.
  - `resources`: raw materials meant for crafting.
  - `props`: things you place, so chests, beds, tents and campfires go here. Something carried only to be placed is a
    prop.

  Each thing goes in one list only, under its name in the code (`LivingLarder_SpoiledMeat`, `icebox`), never the name
  players see. List only what the mod adds, not the game's things it uses, and leave recipes out. The validator checks
  the form of the lists; it doesn't look for the names in your code.

Step ids and setting names are lower-case letters, digits and hyphens, and unique inside the mod. Check the file with
`dotnet run --project integration\tool -- validate <mod folder>` from the Living Legends repo.

## Depend on core

The mod lists `living-legends` as a required dependency: at `>=1.0.2` for contract 1.0, at `>=1.0.3` for a mod that
uses choices, numbers or text lists, at `>=1.0.4` for one with its own intensity, at `>=1.1.0` for one that asks for
contract 1.3 and adds items, at `>=1.2.0` for one that asks for contract 1.4 and adds props
(`<KilnDependency Include="living-legends" Version=">=1.2.0" />`). On an older core Kiln itself refuses to load the
mod, says why in kiln.log and on its Mods page, and nothing crashes. The validator checks the version.

## Not in 1.4

No hooks, and no events but `Legends.IntensityChanged`: core calls no mod's code except the read and write callbacks a
mod hands to `Legends.Settings.Register` and the handlers it adds to `IntensityChanged`. The manifest has no `hooks`,
`events` or `welcomeOrder` fields, and the validator refuses them.

No items with an effect of their own, no loot, drops or trader lists, and no stations or workshops: a campfire is a
prop with comfort, and nothing cooks at it. No light or flame of a prop's own, no seats, no colliders of your own. No
shared materials in core. Taking one recipe off its station while the game runs has no Kiln call: a switch turned off
takes it away at the next start. A bed's or prop's recipe has no switch at all.

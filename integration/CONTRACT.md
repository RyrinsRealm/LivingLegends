# Living Legends integration contract 1.3

What a Living mod may count on from Living Legends core, and what core asks of it in return. Core 1.0.2 is the first
core that keeps contract 1.0, core 1.0.3 the first that keeps 1.1, core 1.0.4 the first that keeps 1.2, core 1.1.0 the
first that keeps 1.3. Each one only adds to the one before: a mod built for 1.0 to 1.2 runs on a 1.3 core unchanged.

## The only door

A Living mod talks to core through the public types in the `LivingLegends.Api` namespace of core's exported
`LivingLegends.dll`, and nothing else: not core's other types, not its files, not its ModValues by name.
`integration\api-surface.json` lists every public type and member in that namespace; it is generated from the built
core, so it is always what the DLL really has.

## Ask first

The first thing a Living mod does in `OnLoad` is ask:

```csharp
if (!Legends.Supports("1.3", "<your mod id>")) return;
```

Ask for the lowest contract the mod needs: `"1.0"` for a mod with only switches, `"1.1"` for one that uses choices,
numbers or text lists, `"1.2"` for one with its own intensity, `"1.3"` for one that adds items.

When the answer is false, the mod registers nothing (no welcome steps, no settings, no commands, no events) and stays
off. Core tells the host once, in chat and as a warning in kiln.log:
"`<your mod id>` needs Living Legends contract `<n>`; this core has `<core's>`, so it stays off."

A core supports a contract with its own major number and a minor number no higher than its own: core with 1.3 runs a mod
built for 1.0, never one built for 2.0. `Legends.Contract` is the contract this core keeps. `Legends.Has(name)` answers
whether a capability beyond the contract is there: in 1.3 `Legends.Has("items")` is true, and every other name false.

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
  point and sleeps the night through. It is for the proof build only until the in-game test shows whose block id Kiln
  gives it; don't ship a mod that needs it yet.
- A PNG `Icon` of your own folder registered through core is held for the same proof; until it passes, an item may
  show its `LooksLike` picture.

## Describe the mod

Keep `legends.module.json` beside the mod's project file. It is source only and never goes in the mod's zip. Its
fields are in `module-manifest.schema.json`, all of them required:

- `moduleId`: the mod's Kiln id, `living-<name>`.
- `displayName`: the mod's name as players see it.
- `version`: `<major>.<minor>.<patch>`, with an optional `-<pre>`.
- `contract`: the lowest contract the mod needs, `"1.0"` to `"1.3"`. A mod with choices, numbers or text lists needs
  `"1.1"`, one with its own intensity `"1.2"`, one that adds items `"1.3"`.
- `comesAfter`: the Living mod whose welcome steps come before this mod's, or `null`.
- `welcomeSteps`: each step's `id` and `text`, as the mod passes them to `Legends.Walkthrough.Add`, and from contract
  1.1 the `settings` it shows (names from `settings`). A step's full id is `<moduleId>:<id>`.
- `settings`: the `title` and `switches` the mod passes to `Legends.Settings.Register`, from contract 1.1 its
  `choices` (`name`, `states`), `numbers` (`name`, `min`, `max`, `step`) and `textLists` (names), and from contract
  1.2 `"intensity": true` when it registers `Setting.Intensity`. No other setting may be called `intensity`.

Step ids and setting names are lower-case letters, digits and hyphens, and unique inside the mod. Check the file with
`dotnet run --project integration\tool -- validate <mod folder>` from the Living Legends repo.

## Depend on core

The mod lists `living-legends` as a required dependency: at `>=1.0.2` for contract 1.0, at `>=1.0.3` for a mod that
uses choices, numbers or text lists, at `>=1.0.4` for one with its own intensity, at `>=1.1.0` for one that asks for
contract 1.3 and adds items (`<KilnDependency Include="living-legends" Version=">=1.1.0" />`). On an older
core Kiln itself refuses to load the mod, says why in kiln.log and on its Mods page, and nothing crashes. The validator
checks the version.

## Not in 1.3

No hooks, and no events but `Legends.IntensityChanged`: core calls no mod's code except the read and write callbacks a
mod hands to `Legends.Settings.Register` and the handlers it adds to `IntensityChanged`. The manifest has no `hooks`,
`events` or `welcomeOrder` fields, and the validator refuses them.

No items with an effect of their own, no loot, drops or trader lists, and no props, stations or workshops but the
proof's bed. No shared materials in core. Taking one recipe off its station while the game runs has no Kiln call: a
switch turned off takes it away at the next start.

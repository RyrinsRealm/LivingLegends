# Living Legends integration contract 1.1

What a Living mod may count on from Living Legends core, and what core asks of it in return. Core 1.0.2 is the first
core that keeps contract 1.0, core 1.0.3 the first that keeps 1.1. Contract 1.1 only adds to 1.0: a mod built for 1.0
runs on a 1.1 core unchanged.

## The only door

A Living mod talks to core through the public types in the `LivingLegends.Api` namespace of core's exported
`LivingLegends.dll`, and nothing else: not core's other types, not its files, not its ModValues by name.
`integration\api-surface.json` lists every public type and member in that namespace; it is generated from the built
core, so it is always what the DLL really has.

## Ask first

The first thing a Living mod does in `OnLoad` is ask:

```csharp
if (!Legends.Supports("1.1", "<your mod id>")) return;
```

Ask for the lowest contract the mod needs: `"1.0"` for a mod with only switches, `"1.1"` for one that uses choices,
numbers or text lists.

When the answer is false, the mod registers nothing (no welcome steps, no settings, no commands, no events) and stays
off. Core tells the host once, in chat and as a warning in kiln.log:
"`<your mod id>` needs Living Legends contract `<n>`; this core has `<core's>`, so it stays off."

A core supports a contract with its own major number and a minor number no higher than its own: core with 1.3 runs a mod
built for 1.0, never one built for 2.0. `Legends.Contract` is the contract this core keeps. `Legends.Has(name)` answers
whether a capability beyond the contract is there; in 1.1 every name answers false (`"items"` waits for the item
pipeline).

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

## Describe the mod

Keep `legends.module.json` beside the mod's project file. It is source only and never goes in the mod's zip. Its
fields are in `module-manifest.schema.json`, all of them required:

- `moduleId`: the mod's Kiln id, `living-<name>`.
- `displayName`: the mod's name as players see it.
- `version`: `<major>.<minor>.<patch>`, with an optional `-<pre>`.
- `contract`: the lowest contract the mod needs, `"1.0"` or `"1.1"`. A mod with choices, numbers or text lists needs
  `"1.1"`.
- `comesAfter`: the Living mod whose welcome steps come before this mod's, or `null`.
- `welcomeSteps`: each step's `id` and `text`, as the mod passes them to `Legends.Walkthrough.Add`, and from contract
  1.1 the `settings` it shows (names from `settings`). A step's full id is `<moduleId>:<id>`.
- `settings`: the `title` and `switches` the mod passes to `Legends.Settings.Register`, and from contract 1.1 its
  `choices` (`name`, `states`), `numbers` (`name`, `min`, `max`, `step`) and `textLists` (names).

Step ids and setting names are lower-case letters, digits and hyphens, and unique inside the mod. Check the file with
`dotnet run --project integration\tool -- validate <mod folder>` from the Living Legends repo.

## Depend on core

The mod lists `living-legends` as a required dependency: at `>=1.0.2` for contract 1.0, at `>=1.0.3` for a mod that
uses choices, numbers or text lists (`<KilnDependency Include="living-legends" Version=">=1.0.3" />`). On an older
core Kiln itself refuses to load the mod, says why in kiln.log and on its Mods page, and nothing crashes. The validator
checks the version.

## Not in 1.1

No hooks and no events: core calls no mod's code except the read and write callbacks a mod hands to
`Legends.Settings.Register`. The manifest has no `hooks`, `events` or `welcomeOrder` fields, and the validator refuses
them.

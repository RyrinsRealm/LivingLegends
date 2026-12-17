# Living Legends integration contract 1.0

What a Living mod may count on from Living Legends core, and what core asks of it in return. Core 1.0.2 is the first
core that keeps contract 1.0.

## The only door

A Living mod talks to core through the public types in the `LivingLegends.Api` namespace of core's exported
`LivingLegends.dll`, and nothing else: not core's other types, not its files, not its ModValues by name.
`integration\api-surface.json` lists every public type and member in that namespace; it is generated from the built
core, so it is always what the DLL really has.

## Ask first

The first thing a Living mod does in `OnLoad` is ask:

```csharp
if (!Legends.Supports("1.0", "<your mod id>")) return;
```

When the answer is false, the mod registers nothing (no welcome steps, no settings, no commands, no events) and stays
off. Core tells the host once, in chat and as a warning in kiln.log:
"`<your mod id>` needs Living Legends contract `<n>`; this core has `<core's>`, so it stays off."

A core supports a contract with its own major number and a minor number no higher than its own: core with 1.3 runs a mod
built for 1.0, never one built for 2.0. `Legends.Contract` is the contract this core keeps. `Legends.Has(name)` answers
whether a capability beyond the contract is there; in 1.0 every name answers false (`"items"` waits for the item
pipeline).

## Describe the mod

Keep `legends.module.json` beside the mod's project file. It is source only and never goes in the mod's zip. Its
fields are in `module-manifest.schema.json`, all of them required:

- `moduleId`: the mod's Kiln id, `living-<name>`.
- `displayName`: the mod's name as players see it.
- `version`: `<major>.<minor>.<patch>`, with an optional `-<pre>`.
- `contract`: the lowest contract the mod needs, `"1.0"` today.
- `comesAfter`: the Living mod whose welcome steps come before this mod's, or `null`.
- `welcomeSteps`: each step's `id` and `text`, as the mod passes them to `Legends.Walkthrough.Add`. A step's full id is
  `<moduleId>:<id>`.
- `settings`: the `title` and `switches` the mod passes to `Legends.Settings.Register`.

Step ids and switch names are lower-case letters, digits and hyphens, and unique inside the mod. Check the file with
`dotnet run --project integration\tool -- validate <mod folder>` from the Living Legends repo.

## Depend on core

The mod lists `living-legends` as a required dependency at `>=1.0.2`
(`<KilnDependency Include="living-legends" Version=">=1.0.2" />`). On an older core Kiln itself refuses to load the mod,
says why in kiln.log and on its Mods page, and nothing crashes.

## Not in 1.0

No hooks and no events: core calls no mod's code except the read and write callbacks a mod hands to
`Legends.Settings.Register`. The manifest has no `hooks`, `events` or `welcomeOrder` fields, and the validator refuses
them.

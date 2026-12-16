# Contributing to Living Legends

Thanks for helping. This page is everything you need to build the mod and add a chapter.

## Setup (once)

1. Install the .NET 10 SDK.
2. Install Kiln (launcher + runtime) and run the game once with it.
3. Download the Kiln MDK from Kiln's GitHub release that matches `Sdk="Kiln.Sdk/..."` in `core/LivingLegends.csproj`:
   the four `.nupkg` files (Kiln.Api, Kiln.Sdk, Kiln.Templates, Kiln.TestKit). Put them in a `kiln-feed/` folder
   at the root of the repo. `nuget.config` already points there, and git ignores the folder.
4. Read Kiln's API reference before writing code: https://frostdev.io/kiln/api/

## Build

```
cd core
dotnet build -t:KilnPack          # bin\Debug\living-legends-<version>.zip
cd ..\chapters\<name>
dotnet build -t:KilnPack          # a chapter with C#; a data-only chapter is zipped as-is
```

Drag the zips into the Kiln launcher. Test on a copy of your world, never your main one.

## Who owns what

- **Core (`core/`)**: shared systems. Change it only through a pull request that says which chapters it affects.
- **Chapters (`chapters/<name>/`)**: one cluster of villagers each. Claim a chapter in the issue tracker before
  starting, so two people never write the same villager.

## Adding a chapter

1. Copy `chapters/_template` to `chapters/<name>` (lowercase, one word: `hawthorn`, `anders`, `farm`).
2. In `kiln.mod.json`, set `id` to `living-legends-<name>`, plus `name`, `version`, `authors`. Keep the
   `living-legends` dependency.
3. Write `legends/<name>.json`: one entry per villager (greetings, idle lines, farewells, lines about other villagers). The file's format is
   `docs/legends-format.md`. Every villager key must match the core's list (`legends villagers` in game prints it).
4. Write quests in `quests/<name>.json` (Kiln's quest format: https://frostdev.io/kiln/api/modding/quests.html).
5. Run `legends reload` in game (or restart) and `legends lines <villager>` to see your lines loaded.

## Writing rules

- Canon first: check the design bible's canon section before inventing a fact about a villager.
- Lines are short (under 90 characters), in the villager's own voice, and never voiced.
- No real-world catchphrases or quotes from films or shows.
- Mark spoilers: anything from 1.0's late game goes in a chapter flagged `"spoilers": true`.

## Commits

Small commits, one idea each, message in plain English ("Hawthorn: Cade's farewell lines"). Never commit `bin/`,
`obj/` or save files.

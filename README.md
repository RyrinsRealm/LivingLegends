# Living Legends

A villager overhaul for Enshrouded, built on [Kiln](https://frostdev.io/kiln/api/). Part of the "Living" series
with Living Larder.

**Status: Core 1.3.0, released on [Nexus Mods](https://www.nexusmods.com/enshrouded/mods/547) (2026-12-28, tag `v1.3.0`).** The core mod and a sample chapter exist.

Every survivor gets a personality, more lines, and a short questline across the biomes. Systems that change how
villagers live (Liegemen, Lookout, Labor) are add-on mods built on the core.

## Layout

| Folder | What it is |
| --- | --- |
| `core/` | The parent mod, id `living-legends`, version 1.3.0. The shared code every add-on uses: the API in `Api/`, a shared intensity per world (Gentle, Normal, Harsh) with each add-on's own beside it (Linked, Gentle, Normal, Harsh), the Living Legends page in Kiln's menu (F8, or Living Legends in the pause menu), which shows each loaded add-on's settings as switches, choices, numbers and text lists, the first-join welcome, What's new after core updates, the items, recipes, beds and props Living mods add through it (with models of their own, solid boxes, a model at the hip and camp packs), mod links between Living mods, per-player story flags, lines and speech, a per-world state, and the buffs and fighting bodies add-ons share. Chapters and add-ons need it. |
| `integration/` | Integration contract 1.5 for Living mods: `CONTRACT.md`, the `legends.module.json` schema, a module template, the generated `api-surface.json`, and `tool/`, which validates a mod (`dotnet run --project integration\tool -- validate <mod folder>`) and writes its brief to `dist/` (`... -- brief <mod folder>`). |
| `chapters/_template/` | A chapter to copy. A chapter is one Kiln mod per cluster of villagers, mostly data. |
| `chapters/<name>/` | One cluster each, e.g. `hawthorn` (Cade and Mei-Yin). |
| `docs/` | Notes, test sheets. |

## How a chapter attaches to the core

A chapter is its own Kiln mod (`living-legends-<name>`) that lists `living-legends` as a required dependency, so
Kiln never loads it without the core. When the world starts, the core finds every loaded mod that depends on it and
reads that mod's `legends/*.json` (lines, and whatever the add-ons read from it). Quests go in the chapter's `quests/*.json`, which Kiln reads
by itself. A chapter needs C# only for something the core can't do yet; then it builds against the core's exported
`LivingLegends.dll`.

See [CONTRIBUTING.md](CONTRIBUTING.md) to build and add a chapter.

## Story flags and Kiln's limit

Story flags are saved per player as Kiln ModValues. Each distinct flag name uses one of Kiln's 128 ModValue
definitions per mod, so add-ons should keep their flag names few and reuse a name with different values rather than
making a new name for every fact (see `core/PlayerCounters.cs`).

## Known issues

- Some small trees only give twigs. Core takes them for bushes, so a camp can go up through one. If that happens, pack
  the camp up and place it somewhere else.

## Authors and license

Made by Marshall and James (author of Kiln). Code is MIT licensed (see [LICENSE](LICENSE)). Enshrouded and its
characters belong to Keen Games; this is a fan mod.

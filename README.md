# Living Legends

A villager overhaul for Enshrouded, built on [Kiln](https://frostdev.io/kiln/api/). Part of the "Living" series
with Living Larder.

**Status: early development, not playable yet.** The core mod and a sample chapter exist; the first test build
(M0) is checking the basics in game.

Every survivor gets a personality, more lines, a short questline across the biomes, and most get a job at a
station. Some become Sidekicks (travel with you) or Vanguards (guard a base).

## Layout

| Folder | What it is |
| --- | --- |
| `core/` | The parent mod, id `living-legends`. All shared systems: lines and speech, saved choices per world, jobs, Sidekicks, Vanguards, buffs. Chapters need it. |
| `chapters/_template/` | A chapter to copy. A chapter is one Kiln mod per cluster of villagers, mostly data. |
| `chapters/<name>/` | One cluster each, e.g. `hawthorn` (Cade and Mei-Yin). |
| `docs/` | Notes, test sheets. |

## How a chapter attaches to the core

A chapter is its own Kiln mod (`living-legends-<name>`) that lists `living-legends` as a required dependency, so
Kiln never loads it without the core. When the world starts, the core finds every loaded mod that depends on it and
reads that mod's `legends/*.json` (lines, jobs, roles). Quests go in the chapter's `quests/*.json`, which Kiln reads
by itself. A chapter needs C# only for something the core can't do yet; then it builds against the core's exported
`LivingLegends.dll`.

See [CONTRIBUTING.md](CONTRIBUTING.md) to build and add a chapter.

## Authors and license

Made by Marshall and James (author of Kiln). Code is MIT licensed (see [LICENSE](LICENSE)). Enshrouded and its
characters belong to Keen Games; this is a fan mod.

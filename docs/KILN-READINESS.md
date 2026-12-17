# Living Legends core: what Kiln can do today

Full check 2026-12-15 against Kiln 0.2.0-dev.33.4 (mod API 0.2.62). Follow the tables top to bottom: build the READY rows, park the WAITING rows. Capability index: docs/kiln-capability-index.md in RyrinsRealm/EnshroudedModKit.

**What was read.** Full pages: manifest.md, lifecycle.md, mod-values.md, villager-combat.md, villager-walk-and-travel.md, routines.md, quests.md (modding and service), npc-dialogue, npc-speech, player-storage, item-blocks (what is derived, legacy ids), onboot.md start, limits.md, unit-tests coverage table, the Kiln-menu section of ui.md, and the capability rows in caps.md for stats, quests, npcs, villagers, routines, pets and survivors. Release notes: every "Mod authors" section from 32.17 through 33.4, and the player headings of 32.17 to 32.24. versions.md only goes to 32.33, so real-game evidence after that comes from each feature page.
**Not read line by line:** the 150 KB items.md and content.md service pages, stations.md (149 KB), abilities.md, pets.md and taming.md pages, and the player-facing release-note lines from 32.25 to 33.4. The rows that rely on them say so.

**Version floor.** Marshall's game runs Kiln 33.4 (his own word, 2026-12-15), the same as these docs. No row is blocked by his Kiln version.

**Real-game status.** Kiln's own pages say nothing of dev.32 was seen in a real game client. So READY means the API exists and passed Kiln's lab and host tests. Every row marked IN-GAME in the last section needs one real test.

Labels: **READY** build it now. **WAITING ON KILN** not offered, stays in scope, not built. **NO KILN NEEDED**.

## Core scope

| Core scope item | Status | Settled from the docs |
|---|---|---|
| One identity and load point, load order | READY | `dependencies` (required, range), `loadAfter`, `loadBefore`. Missing dependency, version mismatch or cycle stops that mod loading and says why in kiln.log and `mods.txt`. Bystanders still load. |
| Every Living mod requires core only; other links optional | READY | Required dependency on core. Others as `{ "version": "*", "optional": true }`; a present optional mod still has its version checked. Optional links are checked with `Mods.IsLoaded(id)`. |
| Shared code and public APIs | READY | `LivingLegends.dll` listed under `exports`; dependents reference it `Private="false"` and use its public `LivingLegends.Api` types. A mod sees exports only of mods it depends on, so core cannot call add-on types: add-ons call into core (registries), never the other way round. Reloading core reloads every dependent in reverse load order. |
| Registries and events for series mods | READY | Exported registry types plus `Mods.Send(target, method, payload)`: delivered at the receiver's next step, at most 256 waiting per receiver, dropped if either side unloads. Payloads are BCL types, Kiln types or types from an exported assembly. Kiln has no cross-mod event bus. |
| Config, switches, intensity | READY | `Config.Register<T>()`: JSONC, validated, clamped, hot-reloaded; `[Synced]`, `[RequiresRestart]`, `[Range]` sliders; `Config.RegisterWorld<T>()` per world. Offline-testable (Kiln.TestKit real). |
| ONE Options window, installed mods only | READY, IN-GAME | Best route found: `Ui.AddMenuSection(modId, new UiMenuSection{...})` adds a page to the rail of Kiln's menu (Insert key); two sections per mod, a refusal says why on the handle. Core draws one page and lists only mods where `Mods.IsLoaded` is true; add-ons register settings with core through the exported API. UiKit gives the game-look widgets (toggle, slider, dropdown, tabs, stepper, item picker, rebindable window keys, 32.24+). Each mod's typed config also shows as its own Settings form with no code. Catches: UiKit is experimental (`KILNX033`, mod API 0.2.35 or 0.2.37, older Kiln refuses it); Kiln says no mod page was seen in a real game; window state is not saved, so keep choices in config; a dedicated server has no UI, keep a plain path. |
| One difficulty / intensity setting | READY | A config value in core read through the API. |
| Persistence | READY | `ModValues` (per character, saved), per-world config, `InstanceData` (256 records per holder per mod, 64 KiB each), `Items.RegisterPlayerStorage`. `Persist.Carried` for data on one item is unavailable by policy. |
| Shared currencies, counters, experience | READY | `ModValues`: Counter, Currency, Experience. Only the DEFINING mod can write a value, whatever the read policy; other mods read it with `ReadPolicy: Public` or `AllowList` and the key `core-id:name`. So coins and flags must be written by core code, and add-ons call core's API to change them. A flag is a counter (64-bit numbers, no booleans). Currency never travels with the character. A mod that unloads parks its values, nothing deletes them. They do not show on the character sheet or inventory header: show them in a window, HUD line or tooltip. A vanilla client sees nothing. Offline-testable (`HarnessModValues`). |
| Story flags that Labor, Lookout, Liegemen read | READY | Two routes. (a) Lore quests: `Quests.StatusOf("lore:quest-id", QuestHolder.Of(player))` reads any mod's quest by full id `<mod>:<id>`; quest scope is player, party or world. (b) core `ModValues` counters. Lore's side-lock fits quest `requires` and option `if` conditions (`quest is done`, `not`, C# predicates). Quest progress is saved per player and world; renaming a quest or step id loses players' place. |
| Shared status effects, buffs, stat definitions | READY (service page not read in full) | `OnBoot` stages statuses, effects, items, spells, talents, resource patches. `ApplyBuff`/`GrantBuffWith` exist server-side. Not possible: new game attributes. |
| Shared item pipeline | READY (items.md not read in full), IN-GAME | Item, weapon, recipe, station, loot blocks. **Item ids come from the mod id plus the block name.** Moving an item from Larder into core would change its id and orphan players' saved stacks; keep the id with `Identity = BlockIdentity.Legacy(guid)` on the block. Never change an id after release. Icons and models of your own need `clients: "mod"`. |
| Crafting rules | READY (stations.md not read in full) | `Stations`, `StationMenus.Define` (15 tabs, 28 sets per tab, 512 recipes per tab). Server fills use Magic chests and refilling plants, not ordinary chests. Build from linked chests works again since 32.24. |
| Networking and packet handlers | READY | `Network.Channel`, register messages in the same order on both sides. |
| Patches so addons play nice together | READY, case by case | Registry edits: a mod built with the Gate (`"gate": 1`, the SDK writes it) stacks relative ops (`mul`, `add`) on whatever mod loaded before it, so core loaded first sets the base. Edit caps: 16 open drafts per mod. Native hooks can be refused by a game update. |
| Declare what core does on join | READY | If core writes into characters or the world on join, add `joinEffects` so the launcher asks the server owner first. |
| In-game "What's new" for core releases | READY | `changelog` in `kiln.mod.json`: Kiln shows new notes once after an update. Plain text, one language. This is separate from the public roadmap. |
| Hype and public roadmap page | NO KILN NEEDED | Nexus page, Discord, Notion. Marshall posts by hand. |
| Hot reload while testing | READY | Proven 2026-12-06 (Kiln 32.16 then): `unload` then `load`. Not for boot content (`OnBoot`, resource patches, base rules, gear rules, villager combat bodies) or a changed `side`: those need a restart. |
| Ship as `.kiln`, read own files via `Context.Files` | READY | Not needed for 1.0. |
| Offline tests for the spec | READY | Kiln.TestKit runs config, inter-mod messages, ModValues, quests, NPC speech, villager combat and walks offline. UI and real game behaviour are not simulated. |

## Code that moves out of core

| Item | Status | Settled from the docs |
|---|---|---|
| Story and quest code to Lore | READY, IN-GAME | Quests with dialogue choices, conditions, actions, per-player progress. Needs `clients: "mod"`, `side: "both"`; quest and dialogue changes need a restart on both sides. Speech bubble `Replace` lines were seen in a real game (31.19, Living Larder). NPC menu topics, farewells and per-player picks were not. 16 topics per NPC across all mods, lines up to 200 characters. A topic is the same for every player; per-player answers use `ctx.Reply` or `SpeechPick.By`. |
| Vanguards (Lookout) | READY, IN-GAME | `VillagerCombat.Fight(villager, new VillagerFightOrder.Hold(post...))` or `Watch(post)`. Kiln added this at Marshall's request for Living Legends (RyrinsRealm/living-legends#1). Villagers get a combat body from a `villagerCombat` block staged in `OnBoot`, so it needs a restart, `side: both`, `clients: mod`. 39 villagers can have one. They go down at 1 health instead of dying. Nothing of a fight is saved: order him again after a load. One mod owns a villager at a time (`OrderedByAnotherMod`), and a mod unloading stands its fighters down. `Hold` walks him back to the post since 33.0. Capability `villagers.combat`, needs kiln.routines and `routines.decisions`. Styles that work today: `Unarmed`, `SwordAndShield` (3 slashes, no heavy blow), `DualDaggers`. `Greatsword` and `Hammer` are refused (their hits need a player weapon tag villagers lack). A held weapon is drawn with `Visuals.Set`. Never seen in a real game. |
| Sidekicks (Liegemen) | READY, IN-GAME | `VillagerFightOrder.Escort(player, Distance 4, CatchUp 40)`: follows, fights who hurts the player, teleports next to the player beyond `CatchUp` m (never while the player glides or falls). Same body, restart, ownership and save rules as Vanguards. Ranged and caster villagers (bow, staff) exist since 33.3, so they are available on 33.4; never seen in a real game. Never seen in a real game. |
| Walk-to-station job (Labor, core M0 PR #43) | WAITING ON KILN | `routines.jobs` (work at a station) and `routines.anchors` ("go to this place" task) are off by policy in 33.4. Kiln's docs cost the job layer at 5 to 8 days of their work. Partial substitutes: `Villager.WalkTo(point, arriveRadius)` (since 33.3, so available on 33.4; walks, never teleports, `Arrived` result, not run in a game) and `Villager.HoldAt` ("go there and wait"). Neither works the station. |

## What cannot be settled without an in-game test

1. The Options window as a menu section with UiKit widgets (core's own page drawn in a real game, controller navigation).
2. The shared item pipeline, starting with Larder 1.3's spoil items (icons, recipes, stored ids).
3. Quest and dialogue menus in a real game: topics, farewells, per-player picks, the side lock.
4. Vanguards and Sidekicks: combat body, escort catch-up, watch alarm, walk to post.
5. `Villager.WalkTo` and ranged villagers (both new in 33.3).
6. Registered player storage and `ModValues` over join, death, save and restart on a hosted world.
7. Hot reload of core itself (cascade reload of every dependent).

## Asks for Kiln

None needed for Core 1.0. The only WAITING ON KILN row, the production job at a station, belongs to Labor. If Marshall wants it asked, it goes as an issue on frostdev-ops/kiln with no mod names, after his OK on a decision card.

## Do now (Core 1.0 order)

1. Spec interview, then offline tests.
2. Manifest, load order, exported `LivingLegends.dll`.
3. Config and `ModValues` helpers, then the settings registry add-ons call.
4. Options window as a Kiln menu section, with an in-game check in the spec.
5. Shared item pipeline after Larder 1.3's spoil proof; plan `BlockIdentity.Legacy` for any item that moves.

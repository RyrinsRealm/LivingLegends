# Living Legends Core 1.0

## What it is
The core mod every Living mod requires. It gives one load point, the shared API, shared config and saved values, ONE Options window, a first-join welcome walkthrough, and the one intensity setting. Everything starts off.

## Rules
1. Ships: manifest and load order, exported LivingLegends.Api.dll, config and ModValues helpers, settings registry, Options window, intensity setting, welcome walkthrough. The shared item pipeline is specced and built after Larder 1.3 proves it. (Q1)
2. Options window is one page in Kiln's menu (Insert key). It lists only mods that are loaded. Add-ons register their settings with core through the API. (Q2)
3. Every system has its own switch and a console command. All switches start off, including on existing worlds. (series rule)
4. One intensity setting: Off, Gentle, Normal, Harsh. Default Off. Each mod maps the step to its own numbers. (Q4)
5. First-join welcome window per player: thanks, how this works, turn on what you want. The seen flag is saved per player. Reopenable from the Options page. (Q3)
6. Walkthrough steps are registered by each addon with an optional "comes after" mod. Core shows steps only for installed mods, in series order. A missing "comes after" mod never blocks a step. (Q3, pick)
7. Story flags are per player, as core ModValues counters (only core writes them; add-ons call the core API). A few world-level flags exist only for events that change the shared land. (decided 2026-12-14)
8. Old Lore, Vanguard, Sidekick and walk-job code is removed from core in 1.0 and handed off (zip in project files). (Q5)
9. Quest and step ids stay unchanged when code moves, so players keep their place. (pick)
10. Fighters, PlayerBuffs and VillagerKeys stay in core. (Q6)
11. Dedicated server: no UI, so settings come from the config file and console commands. Synced settings use [Synced]. (pick)
12. Each build gets a new version. Core reloads cascade to dependents. (series rule)
13. Core never writes into characters or the world on join without declaring it in joinEffects. (pick)

## Known Kiln limits
- UiKit is experimental (KILNX033); no mod menu page seen in a real game yet. In-game check required.
- Only the defining mod writes a ModValue, so add-ons call core to change flags.
- Walk-to-station job (Labor) waits on Kiln (routines.jobs, routines.anchors off in 33.4). Not part of core.

## Out of scope
Item pipeline build (after Larder 1.3), hype and roadmap page (posted by hand on Nexus, Discord and Notion; no code in core), story content (Lore), Vanguards (Lookout), Sidekicks (Liegemen), walk job (Labor).

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- SwitchesStartOffOnExistingWorld: every bool switch in LegendsConfig defaults to off
- IntensityDefaultsOffAndHasFourSteps: Intensity enum is Off, Gentle, Normal, Harsh; LegendsConfig.Intensity defaults to Off
- OptionsListsOnlyLoadedMods: SettingsRegistry.PagesFor returns only mods that are loaded
- WalkthroughSkipsMissingGateMod: Walkthrough.StepsFor drops steps of unloaded mods and never blocks on a missing "comes after" mod
- WelcomeSeenFlagIsPerPlayer: WelcomeBook seen flag is kept per player key
- StoryFlagsArePerPlayer: StoryFlags values are kept per player key
- OnlyCoreWritesFlags: StoryFlags has no public setter; Legends.SetFlag(playerKey, flag, value) is the add-ons' one door

### In game
- Load: kiln.log shows living-legends 1.0.x and Faults 0
- Insert key: the Living page shows and lists only installed mods
- Hot reload of core reloads its dependents
- `legends flags check` shows a flag set for one player is not set for another

### Your steps
A. `legends welcome now` opens the welcome window. PASS: window shows, all switches off.
B. `legends intensity gentle` then reopen Options. PASS: shows Gentle.

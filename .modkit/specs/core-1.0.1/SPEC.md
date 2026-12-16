# Living Legends Core 1.0.1

## What it is
The follow-up to core 1.0.0-rc.1 that every Living mod updates to. It moves core onto Kiln 0.2.0-dev.33.4, adds a Living Legends page to Kiln's own menu as a proof beside the F8 window, and gives players who join a world the same welcome window the host gets, with the seen mark kept on the host's world. It also corrects the format doc and the 1.0 spec's DLL rule.

## Rules
1. Core builds on Kiln.Sdk 0.2.0-dev.33.4 and is version 1.0.1 (each test build 1.0.1-rc.N). Older Kilns than 33.4 refuse to load it. The 33.4 packages are fetched into `LivingLegends\kiln-feed` (core's nuget.config feed) before the build. (Q3)
2. Core adds one section to Kiln's menu with `Ui.AddMenuSection("living-legends", ...)`: title "Living Legends", section id "main", showing what the Options window shows (intensity, villager lines, each loaded add-on's switches, "Show the welcome again"). It lists only add-ons that are loaded. (Q1)
3. The F8 window and its pause-menu entry stay in 1.0.1 beside the page (proof build). If Kiln refuses the section, core logs `menu page refused: <reason>` and loads on; F8 and the console commands still work. When the section is added core logs `menu page ready (Insert, Living Legends)`. (Q1)
4. After the owner has seen the page work (step C PASS), F8 opens Kiln's menu straight on the Living Legends page with `Ui.OpenMenuSection("living-legends")` and the floating Options window is removed. That swap is the next build from this rule (1.0.2), not part of the 1.0.1 build, and needs no new interview. (Q1, Q2)
5. New command `legends page`: opens Kiln's menu on the Living Legends page for the local player (solo or hosted world; nothing on a dedicated server). It uses the same `Ui.OpenMenuSection` call rule 4 will bind to F8, so the proof covers it. (Q1, Q2)
6. A player who joins a world and has not seen its welcome gets the same welcome window on their own screen, once. The host decides on join (`WelcomeBook.OnJoin(playerKey)`, which reads and writes nothing) and the joined game opens the window. Closing it ("Got it" or "Open Options") sends "seen" to the host, which marks it on that player's character on the host's world. The join notice ("Type legends welcome done to stop this notice") is removed. (Q4)
7. The welcome's seen mark is a core ModValue defined with Sync OwnerMod (or Readers), so a joined game reads its own copy (`ModValues.Synced`). The host only marks the player whose game sent "seen", never a key the message names. (Q4)
8. Test commands for joined players, all Admin, all in KILN-COMMANDS.md: `legends welcome show <player name>` opens the welcome on that player's screen, seen or not; `legends welcome check` lists every player in the world with seen or unseen (log line `welcome check: <name> seen|unseen`); `legends welcome reset` takes an optional player name. Host log lines: `welcome: <name> joined unseen, window sent` and `welcome: seen by <name>`. (Q4, Q8)
9. A joined player's Living Legends page (and the F8 window) shows the same settings read-only, with the line "The host sets these." (`OptionsAccess.ReadOnlyNote(false)`; null for the host). Core's own settings stay `[Synced]`. Setting commands stay Admin. (Q5)
10. The welcome has no Options switch: it shows once per player per world whatever the switches say. `legends welcome done` and the seen mark stay. (Q6)
11. Core declares no `joinEffects` and writes nothing into a character or the world when someone joins. The seen mark is written only when the player closes the welcome. (Q7)
12. `docs/legends-format.md` drops the `job`, `role`, `sidekick` and `vanguard` fields and the Sidekick and Vanguard sections, and says in one line that older chapter files with those keys still load, core skips them, and they now belong to Labor, Liegemen and Lookout. (Q9)
13. Add-ons reference the one `LivingLegends.dll` that core exports (`KilnExports`) and use only its public `LivingLegends.Api` types. This replaces the 1.0 spec's Rule 1, which named a separate LivingLegends.Api.dll. (Q10)
14. KILN-COMMANDS.md's Living Legends section lists 1.0.1 and the new and changed commands in the same change. (house rule)

## Known Kiln limits
- A mod's own section in Kiln's menu (`Ui.AddMenuSection`, since 32.3, behind KILNX033) has not been seen in a real game. 1.0.1 is the proof build: the F8 window stays until step C passes, and rule 4 follows only then. If Kiln refuses or never draws the page, the page goes on the ask-Kiln list and F8 stays. (Q1)
- The welcome on a joined game rests on content sync at a real join and on `ModValues.Synced`, both documented and not seen with a real joined player. Tested on a dedicated server on the owner's PC (step D on). (Q4, Q8)
- The two-player story-flags check (`legends flags check` showing one player's flag is not another's) needs a second real player and stays open. (Q8)
- Mouse and keyboard only; Kiln's menu has no controller button for a mod page (MODDING-LIMITS, 2026-12-15).

## Out of scope
- The handoff zip of the code rc.1 removed (Lore, Lookout, Liegemen, Labor): a separate chore that adds main's removed files (f56c27c) to `_staging\legends-handoff-2026-12-15.zip`. (Q11)
- ModKit's install check finding core's .csproj in `core\`: fixed in ModKit as its own change. (Q12)
- Joined admins changing host settings from their own page. (Q5)
- The F8 swap and removing the floating window (rule 4, next build). (Q2)
- The item pipeline, story content, Vanguards, Sidekicks and the walk job, as in 1.0.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- CoreIs101OnKiln33_4: core's .csproj uses Kiln.Sdk/0.2.0-dev.33.4 and the assembly version starts with 1.0.1 (rule 1)
- MenuPageIsOneSectionCalledLivingLegends: MenuPage.Title is "Living Legends", SectionId "main", and the F8 OptionsWindow is still there (rules 2, 3)
- JoinedPlayerSeesSettingsReadOnly: OptionsAccess.ReadOnlyNote is null for the host and a "host" line for a joined player (rule 9)
- JoiningOpensWelcomeAndWritesNothing: WelcomeBook.OnJoin is true for an unseen player, false once seen, per player, writes no value, and core declares no joinEffects (rules 6, 11)
- WelcomeSeenMarkIsSentToItsPlayer: PlayerCounters.OptionsFor("welcome.seen") has Sync OwnerMod or Readers (rule 7)
- JoinedPlayersGetNoNotice: no core source file still sends the "to stop this notice" join notice (rule 6)
- WelcomeTestCommandsExist: `legends welcome show`, `legends welcome check` (both Admin) and `legends page` exist (rules 5, 8)
- FormatDocNamesNoAddOnFields: legends-format.md has no job, role, sidekick or vanguard field, says older files still load, and names Labor, Liegemen and Lookout (rule 12)

### In game
- Load (solo world): kiln.log shows living-legends 1.0.1 and Faults 0
- Menu page: kiln.log shows `menu page ready (Insert, Living Legends)` (or `menu page refused: <reason>`, which fails the proof)
- `legends page` answers and opens Kiln's menu on the Living Legends page (no fault line in kiln.log)
- Dedicated server: the server's kiln.log shows living-legends 1.0.1 and Faults 0
- Joining unseen: the server's kiln.log shows `welcome: <name> joined unseen, window sent`
- Closing the welcome: the server's kiln.log shows `welcome: seen by <name>`; `legends welcome check` then logs `welcome check: <name> seen`
- Rejoining: no `joined unseen` line for that player
- Open: `legends flags check` across two real players (needs a second player, Known Kiln limits)

### Your steps
A. Solo world, first-join welcome: <lead> fires this: `legends welcome reset`. PASS: within a second the welcome window opens; it says everything starts off, and "Got it" closes it.
B. The F8 window still works: No command: press F8 on your keyboard, the proof build keeps it. PASS: the Living Legends window opens with Intensity Off and every switch off.
C. The new page: No command: press Insert and choose Living Legends on the rail under Mods. PASS: the page shows Intensity, Villager lines and your loaded add-ons' switches; changing Intensity there shows in F8 too.
D. Open the page by command: <lead> fires this: `legends page`. PASS: Kiln's menu opens straight on the Living Legends page.
E. Dedicated server: No command: start the Enshrouded Dedicated Server the lead set up on your PC (Kiln and core 1.0.1 on it), then join it from the game's server list. PASS: within a few seconds of arriving the welcome window opens on your screen and no "legends welcome done" notice shows.
F. Close it: No command: click "Got it" in the welcome window. PASS: the window closes; the lead fires `legends welcome check` in the server's console folder and it says you are seen.
G. It shows once: No command: leave the server to the menu and join it again. PASS: no welcome window this time.
H. On demand: <lead> fires this: `legends welcome show <your player name>` in the server's console folder. PASS: the welcome opens on your screen again.
I. Read-only settings: No command: press Insert and choose Living Legends while joined. PASS: the settings show with "The host sets these." and can't be changed.

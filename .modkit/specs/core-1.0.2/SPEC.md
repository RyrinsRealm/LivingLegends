# Living Legends Core 1.0.2

## What it is
The follow-up to core 1.0.1. The floating Options window goes: F8, the pause-menu entry and the gold "Living Legends" button on Kiln's Mods list all open Kiln's menu on the Living Legends page, and F8 closes it again. It adds the integration contract 1.0 that other Living mods build against (a manifest, a validator and a brief generator that run on the PC, and `Legends.Supports` in the game), and a "What's new" window that shows once per player after core updates, behind its own switch that starts off.

## Rules
1. Core is version 1.0.2 (each test build 1.0.2-rc.N) and stays on Kiln.Sdk 0.2.0-dev.33.4. (settled in the plan, not asked)
2. The floating Options window is removed: no `Ui.Screen("Living Legends", ...)` anywhere in core. The settings (intensity, villager lines, the What's new switch, each loaded add-on's switches, "Show the welcome again") are drawn only on the Living Legends page in Kiln's menu. The class that draws the page and the welcome keeps the name `LivingLegends.OptionsWindow` (a 1.0.1 test looks it up by that name). (Q1, 1.0.1 rule 4)
3. Core keeps exactly one game-menu entry, `Ui.Menus.Add(MenuLocation.PauseMenu, "Living Legends", ...)`, and its action calls `MenuPage.Open`, so the pause-menu entry and the gold button Kiln makes from it on the Mods list both open Kiln's menu on the Living Legends page. When the page was refused at load, the entry shows the toast "The Living Legends page is not in Kiln's menu; kiln.log says why." and opens nothing. (Q1)
4. F8 opens Kiln's menu on the Living Legends page, and F8 pressed while the page shows closes the menu. The F8 binding is registered with `WhileCapturing = true` so it fires while Kiln's menu has the keyboard. `MenuPage.F8Does(bool pageShowing)` answers `OpenPage` or `ClosePage` (an enum, `LivingLegends.F8Action`); the close is `page.Close()` on the page's next `Draw`. The same holds for a joined player, whose page is read-only (1.0.1 rule 9). The binding id stays `living-legends.options`, so a player's own key choice is kept. (Q2)
5. The welcome gets its own window, "Welcome to Living Legends", no longer opened through the Options window. Its "Open Options" button opens the Living Legends page (rule 3's call). Core's own welcome step says Options are on F8 or Living Legends in the pause menu. (Q1, plan fact)
6. `legends welcome reset` with no name, or naming the host or solo player, marks that player's welcome unseen and opens it at once (within a second), and logs `welcome: reset for <name>, window opened`. Naming a joined player marks it unseen and answers "<name>'s welcome is unseen again; they get it at their next join." Its command description says both: "Test: makes a player's welcome unseen again; opens it at once for you, and a joined player named in it gets it at their next join". (Q3)
7. The page shows the world's own Intensity; nothing about Intensity changes in 1.0.2. The in-game check reads it first with `legends intensity` and the page step passes when the page shows that same value. (Q4)
8. Joined-player steps run on the Enshrouded Dedicated Server already on this PC, `C:\Games\Steam\steamapps\common\EnshroudedServer` (Kiln 0.2.0-dev.33.10). The lead copies core 1.0.2-rc.N's `.kiln` package into its `kiln\mods`, replacing `living-legends-1.0.1-rc.1.kiln`, and restarts it. Server commands go through its console folder, `C:\Games\Steam\steamapps\common\EnshroudedServer\kiln\control\console`. (Q5)
9. A Living mod describes itself in `legends.module.json` in its project folder. It is source only and never goes in the mod's zip. Fields, all required: `moduleId` (the mod's Kiln id: `^living-[a-z0-9-]+$`), `displayName` (text, not empty), `version` (`<major>.<minor>.<patch>` with an optional `-<pre>`), `contract` (`<major>.<minor>`, the lowest contract the mod needs, "1.0" today), `comesAfter` (one Living mod id, or null), `welcomeSteps` (a list of `{ "id", "text" }`), `settings` (`{ "title", "switches" }`, switches a list of names). Step ids and switch names are `^[a-z0-9-]+$` and unique inside the mod; a step's full id is `<moduleId>:<id>`, as `Walkthrough.Add` builds it. No `hooks`, `events` or `welcomeOrder` fields. (Q6)
10. `integration\module-manifest.schema.json` is a JSON Schema of rule 9: exactly those seven `properties`, all seven `required`, `additionalProperties: false`, and the patterns above (`moduleId`'s starts `^living-`). (Q6)
11. The validator and the brief generator are one C# console tool, `integration\tool\LegendsTool.csproj` (net10.0, assembly `LegendsTool`, namespace `LivingLegends.Integration`, referencing core's project). It runs as `dotnet run --project integration\tool -- validate <mod folder>` and `dotnet run --project integration\tool -- brief <mod folder>`. `Program.Run(string[] args, TextWriter output)` returns the exit code (0 pass, 1 fail, 2 a wrong command line) and `Main` calls it with the console. Each failure is one line: `<file>: <field>: expected <format>, found <value>`, with `found nothing` for a missing field. A passing `validate` prints `pass: <moduleId>`. The offline tests call `Program.Run` in-process through a project reference that switches on once the tool's project exists. (Q7)
12. `validate` checks, each failure on its own line (Q8):
    (1) the manifest against the schema, field by field (`moduleId`, `displayName`, `version`, `contract`, `comesAfter`, `welcomeSteps[<i>].id`, `welcomeSteps[<i>].text`, `settings.title`, `settings.switches[<i>]`); a field the schema doesn't have fails as `<field>: expected no such field (contract 1.0 has none), found <its JSON>`;
    (2) a step id or switch name used before in the mod fails on the later one, as `welcomeSteps[<i>].id` or `settings.switches[<i>]`, found the repeated value;
    (3) `moduleId` equals the mod's Kiln id, read from the `KilnModId` of the folder's `.csproj` or from `kiln.mod.json`'s `id` (`moduleId: expected <Kiln id> (the mod's Kiln id), found <moduleId>`), and the mod lists `living-legends` as a required dependency (a `KilnDependency` without `Optional="true"`, or under `dependencies` in kiln.mod.json); otherwise `<that file's name>: dependencies: expected living-legends as a required dependency, found none`;
    (4) `contract` is not newer than core's contract (`Legends.Contract`, the same value api-surface.json carries);
    (5) `comesAfter` is null or a Living mod id (`^living-[a-z0-9-]+$`) and not the mod's own id.
    No missing-text-key check and no hook-name check.
13. `brief <mod folder>` validates first (on a failure it prints the failures, exits 1 and writes no brief). It writes `dist\module-integration-brief.md` at the LivingLegends repo root (the first folder above the tool's output that holds `core\LivingLegends.csproj`) and prints the same text. Line 1 is exactly `Living Legends integration contract 1.0 (core <major>.<minor>.<patch>)` (core's built version without its pre-release part, "core 1.0.2"). Then the filled placeholders (ModuleId, DisplayName, ComesAfter or "none"), the full text of `integration\CONTRACT.md`, of the schema and of `integration\module-template.md` (its placeholders filled), and a load checklist whose lines each say what PASS looks like. The same run regenerates `integration\api-surface.json`. `dist/` is added to `.gitignore`. ModKit is not changed in 1.0.2. (Q9)
14. `integration\CONTRACT.md` says contract 1.0 in words: the public `LivingLegends.Api` types are the only door; call `Legends.Supports("1.0", "<your mod id>")` first in OnLoad and register nothing when it answers false; keep `legends.module.json` beside the project; depend on `living-legends` `>=1.0.2`; no hooks or events yet. `integration\module-template.md` is an OnLoad built from core's own registration (`Walkthrough.Add`, `Settings.Register`, LivingLegendsMod.cs) with the Supports call, plus a sample `legends.module.json`, with `{ModuleId}`, `{DisplayName}` and `{ComesAfter}` placeholders. (Q6, Q9)
15. `integration\api-surface.json` comes from the code, never by hand: `LivingLegends.Integration.ApiSurface.Generate()` reads core's built LivingLegends.dll and lists `contract` and every public type in `LivingLegends.Api` with its public members' signatures, sorted, as stable text. The committed file must equal what Generate makes. (Q7, Q9)
16. Contract 1.0 in the game: `Legends.Contract` is "1.0". `Legends.Has(string)` answers false for every name in 1.0 ("items" stays false until the item pipeline exists). `Legends.Supports(string contract)` and `Legends.Supports(string contract, string modId)` answer true when the asked contract has core's major and a minor no higher than core's, and false otherwise, including for text that isn't `<major>.<minor>`. The check is `LivingLegends.Api.ContractCheck(string coreContract)` with `Supports(needs, modId)` and `Notices`, one notice per mod however often it asks: "<mod id> needs Living Legends contract <n>; this core has 1.0, so it stays off." (the one-argument Supports names it "A Living mod"). A mod told false registers nothing and stays off. (Q10)
17. When a world starts (or at once, if it is running), core sends each new notice once to the host's chat in a solo or hosted world and logs `contract: <notice>` as a warning in kiln.log; a dedicated server, which has no host player, logs it only. Living mods depend on `living-legends` `>=1.0.2`, so Kiln itself refuses them on an older core (its own kiln.log line and Mods-page reason), with no crash. (Q10)
18. Test command `legends contract needs <n>` (Admin): asks as the mod `contract-test` for contract n and, when the answer is false, sends the notice now even if it was sent before, and answers it. For a contract core supports it answers "contract-test: contract <n> is supported." (Q10)
19. `legends contract` (anyone) answers and logs `contract: 1.0; items: no`. There is no `legends brief` command. (Q11)
20. What's new: a window "What's new in Living Legends" with `WhatsNewNotes.Lines` and a "Got it" button. It shows once per player per core version (the `<major>.<minor>.<patch>` part, so 1.0.2-rc.1 and 1.0.2 are one version) when the switch `LegendsConfig.WhatsNew` is on. The switch is `[Synced]`, false by default (so off on every existing world's settings file), shows on the page as "Show What's new after core updates", and is `whatsnew` in `legends switch`. The seen version is kept per player in the core counter `whatsnew.seen`. `LivingLegends.Api.WhatsNewBook(PlayerCounters)` has `ShouldShow(playerKey, coreVersion, switchOn)` (reads only; false while that player's welcome is unseen, so the welcome comes first), `MarkSeen(playerKey, version)` and `Forget(playerKey)`. Closing the welcome also marks What's new seen at this version. The host's own player is checked when the world's data opens; a joined player is decided by the host on join over the welcome channel and the host marks the sender when they close it. Log lines: `whatsnew: <name> joined, <version> is new to them, window sent`, `whatsnew: seen by <name> (<version>)`, `whatsnew: shown to <name> (<version>)`. (Q12)
21. `LivingLegends.WhatsNewNotes.Version` equals core's `<major>.<minor>.<patch>`, and its `Lines` for 1.0.2 say that F8 opens and closes the Living Legends page in Kiln's menu, that Living Legends in the pause menu does the same, that the floating window is gone, and that this window has its own switch. (Q12)
22. Test commands, both Admin: `legends whatsnew show [player name]` opens What's new on that player's screen (yours with no name) whatever the switch and seen mark say; `legends whatsnew reset [player name]` forgets their seen version, opens it at once for the host or solo player when the switch is on (else answers "The What's new switch is off: legends switch whatsnew on"), and a joined player gets it at their next join. (Q12, as Q3)
23. The 1.0.1 test `CoreIs101OnKiln33_4` checked that the version starts with 1.0.1, which 1.0.2 can't pass; this change loosens it to "at least 1.0.1". The test project also gets the switched-on reference to the tool (rule 11). Both files were fingerprinted by the approved 1.0.1 spec, so its lock shows them as changed; approving this spec approves those two edits. (house rule)
24. Builder: KILN-COMMANDS.md's Living Legends section changes in the same change: a 1.0.2 line; `legends page` and F8 open the page (no F8 window); `legends welcome reset` opens at once for the host (rule 6); `legends welcome now`'s window is its own; new `legends contract`, `legends contract needs <n>` (Admin), `legends whatsnew show [player name]` (Admin), `legends whatsnew reset [player name]` (Admin); `legends switch` lists `whatsnew`. (house rule)

## Known Kiln limits
- F8 firing while Kiln's menu has the keyboard (`WhileCapturing`) and a page closing itself with `page.Close()` are documented (ui-blocks.md line 165, game-look-ui.md line 792) and not yet seen with a mod's page. Step C checks it. If F8 doesn't reach core over the menu, Esc closes it as everywhere in Kiln's menu, and the F8 close goes on the ask-Kiln list. (Q2)
- A game-menu entry whose action reopens Kiln's menu on a mod's page is built from documented calls (ui.md lines 120-123, game-look-ui.md lines 715 and 798) and not yet seen. Steps E and F check both the pause menu and the Mods-list button. (Q1)
- Kiln's own dedicated-server tests run under Wine; this server is Windows. The 1.0.1 joined-player steps passed on it. (Q5)
- The two-player story-flags check (`legends flags check` across two real players) still needs a second real player and stays open.
- Mouse and keyboard only; Kiln's menu has no controller button for a mod's page (MODDING-LIMITS, 2026-12-15).

## Out of scope
- ModKit using the brief or the validator: a later ModKit change runs rule 11's command. (Q9)
- A `legends brief` command in the game. (Q11)
- `hooks`, `events` and `welcomeOrder` in the manifest, and core hooks or events. (Q6)
- Reading a mod's C# to compare its Walkthrough.Add and Settings.Register calls with its manifest. (Q8)
- The item pipeline (`Legends.Has("items")` stays false). (Q10)
- What's new for add-on or chapter updates: it follows core's version only. (Q12)
- Proving Kiln's refusal of a Living mod on a core older than 1.0.2 in game: no Living mod declares `>=1.0.2` yet. (Q10)
- Joined admins changing the host's settings from their own page; the handoff zip; the ModKit install-check fix; story content, Vanguards, Sidekicks and the walk job, as in 1.0.1.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- CoreIs102OnKiln33_4: core's .csproj stays on Kiln.Sdk/0.2.0-dev.33.4 and the version starts with 1.0.2 (rule 1)
- FloatingWindowIsGoneAndMenuEntryOpensThePage: no `Ui.Screen("Living Legends"` in core; exactly one `Ui.Menus.Add(` and it names "Living Legends" and calls MenuPage.Open (rules 2, 3)
- F8OpensAndClosesThePage: MenuPage.F8Does(false) is OpenPage, F8Does(true) is ClosePage, and core sets WhileCapturing = true (rule 4)
- WelcomeResetOpensItForTheHost: `legends welcome reset`'s description says it opens at once and that a joined player gets it at their next join (rule 6)
- ContractIsOnePointZero: Legends.Contract is "1.0", Has("items") is false, both Supports overloads exist and Supports("1.0") is true (rule 16)
- TooNewContractStaysOffWithOneNotice: ContractCheck("1.0") supports 1.0, refuses 1.1, 2.0 and "one", and keeps one notice with the exact text for a mod that asks twice; ContractCheck("1.1") supports 1.0 (rule 16)
- ContractCommandsExist: `legends contract` exists and is not Admin-only, `legends contract needs` is Admin, `legends brief` doesn't exist (rules 18, 19)
- ManifestSchemaHasTheAgreedFields: the schema has exactly the seven fields, all required, additionalProperties false, moduleId's pattern starts ^living- (rules 9, 10)
- ValidatorPassesAGoodModule: a good mod folder (with a .csproj, and again with kiln.mod.json) exits 0 with no failure line (rules 11, 12)
- ValidatorNamesTheFieldAndTheFormat: a bad moduleId, a missing displayName, a bad version and a hooks field each give a `legends.module.json: <field>: expected ..., found ...` line, exit 1 (rules 9, 11, 12)
- ValidatorFindsDuplicateIds: a repeated step id and a repeated switch name fail on welcomeSteps[1].id and settings.switches[1] (rule 12)
- ValidatorChecksKilnIdAndDependency: a moduleId that isn't the Kiln id, and no living-legends dependency, each fail on their own line (rule 12)
- ValidatorRefusesANewerContract: contract 1.1 fails on `contract` (rule 12)
- ValidatorChecksComesAfter: comesAfter set to the mod itself or to a non-Living id fails, living-larder passes (rule 12)
- BriefIsWrittenToDistAndPrinted: `brief` writes dist\module-integration-brief.md with the exact first line, the filled placeholders, CONTRACT.md, the schema, the template and a PASS checklist, prints the same text, and .gitignore has dist/ (rules 13, 14)
- ApiSurfaceMatchesTheBuiltCore: integration\api-surface.json equals ApiSurface.Generate(), says contract 1.0 and lists Supports (rule 15)
- WhatsNewShowsOncePerVersion: WhatsNewBook shows nothing before the welcome is seen or with the switch off, shows once per version and per player, writes nothing by asking, and shows again after Forget (rule 20)
- WhatsNewNotesAreForThisVersion: WhatsNewNotes.Version is core's version and its lines mention F8 (rule 21)
- WhatsNewSwitchStartsOff: LegendsConfig.WhatsNew is a [Synced] bool, false by default (rule 20)
- WhatsNewTestCommandsExist: `legends whatsnew show` and `legends whatsnew reset` exist and are Admin (rule 22)

### In game
- Load (solo world): kiln.log shows living-legends 1.0.2-rc.N, Faults 0, `menu page ready (Insert, Living Legends)`, and no `options window ready` line
- `legends welcome reset` (solo): kiln.log shows `welcome: reset for <name>, window opened`
- `legends intensity`: the answer "Intensity is <value>." is the value step D expects on the page
- `legends contract`: kiln.log shows `contract: 1.0; items: no`
- `legends contract needs 1.1`: kiln.log shows the warning `contract: contract-test needs Living Legends contract 1.1; this core has 1.0, so it stays off.` and no fault line
- `legends whatsnew show`: kiln.log shows `whatsnew: shown to <name> (1.0.2)`
- `legends switch whatsnew on` then `legends whatsnew reset`: kiln.log shows `whatsnew: shown to <name> (1.0.2)`; after the reload in step J no new `shown to` line
- Dedicated server: the server's kiln.log shows living-legends 1.0.2-rc.N and Faults 0
- Server, joining with What's new on: `whatsnew: <name> joined, 1.0.2 is new to them, window sent`, then `whatsnew: seen by <name> (1.0.2)` after Got it; no `window sent` line on rejoin
- Server, `legends welcome reset <name>`: answers "<name>'s welcome is unseen again; they get it at their next join."; on rejoin `welcome: <name> joined unseen, window sent`
- Open: `legends flags check` across two real players (Known Kiln limits)

### Your steps
Before step A the lead puts core 1.0.2-rc.N in your game's kiln\mods and you load your solo world.

A. Welcome at once: <lead> fires this: `legends welcome reset`. PASS: within a second the "Welcome to Living Legends" window opens on its own, and "Got it" closes it.
B. F8 opens the page: No command: press F8 on your keyboard. PASS: Kiln's menu opens straight on the Living Legends page; no floating Living Legends window anywhere.
C. F8 closes it: No command: press F8 again while the page is showing. PASS: Kiln's menu closes and you are back in the game.
D. The settings: <lead> fires this: `legends intensity` and tells you the value it answers, then you press F8. PASS: the page shows Intensity at that same value, Villager lines, and "Show What's new after core updates" off.
E. Pause menu: No command: press Esc and choose Living Legends in the pause menu. PASS: Kiln's menu opens on the Living Legends page.
F. Mods list button: No command: press Insert, open Mods on the rail, pick Living Legends in the list and click its gold "Living Legends" button. PASS: the Living Legends page opens; no floating window.
G. Old core notice: <lead> fires this: `legends contract needs 1.1`. PASS: chat shows "contract-test needs Living Legends contract 1.1; this core has 1.0, so it stays off." and the game keeps running.
H. What's new on demand: <lead> fires this: `legends whatsnew show`. PASS: the "What's new in Living Legends" window opens with the 1.0.2 notes (F8 opens the page), and "Got it" closes it.
I. What's new after an update: <lead> fires this: `legends switch whatsnew on`, then `legends whatsnew reset`. PASS: within a second the What's new window opens on its own; close it with "Got it".
J. It shows once: No command: save and quit to the main menu, then load the same world again. PASS: neither the welcome nor What's new opens. (The lead then fires `legends switch whatsnew off` unless you want it kept on.)
K. Dedicated server: <lead> fires this: `legends switch whatsnew on` in the server's console folder, after copying core 1.0.2-rc.N into C:\Games\Steam\steamapps\common\EnshroudedServer\kiln\mods and restarting the server. Then you join the server from the game's server list. PASS: within a few seconds of arriving the What's new window opens on your screen, and no welcome (you saw it in 1.0.1).
L. Close it: No command: click "Got it" in the What's new window. PASS: it closes, and the lead finds `whatsnew: seen by <your name> (1.0.2)` in the server's kiln.log.
M. Once on the server too: No command: leave the server to the main menu and join it again. PASS: no What's new and no welcome.
N. F8 while joined: No command: press F8, then F8 again. PASS: the first press opens the Living Legends page with "The host sets these." and nothing you can change, and the second closes it.
O. Welcome reset for a joined player: <lead> fires this: `legends welcome reset <your player name>` in the server's console folder. PASS: nothing opens now; the lead reads "<your name>'s welcome is unseen again; they get it at their next join." from the answer.
P. It comes at the next join: No command: leave the server and join it again. PASS: the welcome window opens within a few seconds of arriving.

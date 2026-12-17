# Question plan: Living Legends Core 1.0.2

Thread core-1.0.2. Written once by the Spec interviewer, 2026-12-16. Ask in this order.
Kiln docs checked: C:\Dev\Enshrouded\_toolchain\docs (repo-docs\modding\game-look-ui.md "Your mod in Kiln's menu" and "Your own menu section", repo-docs\ui.md lines 76-125, 1662-1677 and 2018-2054, repo-docs\dedicated-servers.md "Your own Windows PC"), C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md sections 2 and the Living Legends table, and the 1.0.1-rc.1 results (.modkit\tests\1.0.1-rc.1\RESULTS.md).
Standing answers: project memory holds one feedback note (the lead fires test commands, the owner doesn't type them) and no standing-answer ids, so every question says `standing: none`. The note shapes the steps, not a question.
Settled and not asked: the page on Kiln's MODS rail is proven (1.0.1 step C, scoped KILNX033 pragma in core\MenuPage.cs); F8 opens Kiln's menu on the Living Legends page with `Ui.OpenMenuSection` and the floating Options window and its pause-menu entry go (1.0.1 rule 4); the welcome says where Options live; SDK stays 0.2.0-dev.33.4; the two-player flags check stays open; the handoff zip, the ModKit install-check fix and the item pipeline are out of scope.
Facts found while planning:
- The "Living Legends" button on Kiln's Mods list is not a separate thing: Kiln shows a mod's `Ui.Menus.Add` entry as the gold main action of its detail on the Mods page ("with the same words and the same action", game-look-ui.md line 715). Core adds one, `Ui.Menus.Add(MenuLocation.PauseMenu, "Living Legends", options.Open)` (core\LivingLegendsMod.cs line 174). Removing the pause-menu entry as decided removes that button too; Kiln has no way to put a button on the Mods page without a game-menu entry.
- The welcome window is drawn by the OptionsWindow class (`options.OpenWelcome`, LivingLegendsMod.cs lines 274 and 282), so removing the floating Options window means the welcome gets a window of its own. That is build work, not a question.
- KILN-COMMANDS.md already says `legends welcome reset` makes the host's window show "within a second"; rc.1 only marked it unseen and opened nothing (RESULTS.md step A note). The doc and the build disagree.
- On a dedicated server the console folder works the same (`kiln/control/console/`, dedicated-servers.md line 234), so the lead can fire server commands there. No Enshrouded Dedicated Server, Steam library folder or SteamCMD was found on this PC. Kiln's own server-side tests run under Wine on Linux; a player reports Windows works (dedicated-servers.md "Honest note").

## Q1
question: Kiln's Mods list shows a gold "Living Legends" button for core, and today it opens the old floating window. Kiln makes that button out of the pause-menu entry, so removing the entry removes the button. What should happen to it?
suggested: Keep one "Living Legends" entry and make it open Kiln's menu on the Living Legends page, so the Mods-list button and the pause menu both lead to the page (the entry stops opening the floating window, which is gone)
option: Remove it as planned: no button on the Mods list and no pause-menu entry; the page is reached by F8, Insert and the rail, or `legends page`
why: It decides whether core keeps a `Ui.Menus.Add` entry (and an offline test that its action opens the page, not a window) or has none (and a test that core adds no menu entry), and what the Mods-list step checks.
kiln-limit: no (checked: repo-docs\modding\game-look-ui.md line 715 "The detail's gold main action is your mod's entry in the game's menu"; repo-docs\ui.md lines 120-123, an entry chosen on the Mods page closes Kiln's menu and runs its onClick; game-look-ui.md line 798 `Ui.OpenMenuSection`. Each call is documented; an entry that reopens Kiln's menu on a page has not been seen in a game, and the in-game step checks it.)
standing: none

## Q2
question: Today F8 opens and closes the floating window. Once F8 opens Kiln's menu on the Living Legends page, what should pressing F8 again do?
suggested: Close the menu, so F8 works as before (open and close)
option: Nothing; Esc closes the menu, as everywhere in Kiln's menu
why: It decides whether the F8 binding is registered to fire while Kiln's menu has the keyboard (`WhileCapturing`) and closes the page on its next draw, with an offline test and an in-game step, or only opens.
kiln-limit: no (checked: repo-docs\modding\ui-blocks.md line 165 `whileCapturing`: "also fire while the Kiln menu is open"; game-look-ui.md line 792 `page.Close()`. Documented, not yet seen with a mod's page.)
standing: none

## Q3
question: `legends welcome reset` marked your welcome unseen but opened nothing, though the commands list says it shows within a second. Which way should it work?
suggested: Reset opens the welcome at once for you (the host or solo player), as the commands list says; for a joined player named in it, the window comes at their next join
option: Reset only marks it unseen; the commands list is corrected and the test uses `legends welcome now` to open it
why: It decides the reset rule, its offline test, the first in-game step's command, and the KILN-COMMANDS.md line.
kiln-limit: no (core's own welcome code and the console folder; nothing new from Kiln)
standing: none

## Q4
question: Your world was on Gentle, so last test's "Intensity Off" step was wrong for it. How should the settings step check Intensity?
suggested: The lead reads the world's Intensity with `legends intensity` first, and the step passes when the page shows that same value
option: The lead sets it to Off with `legends intensity off` first and the step expects Off (your world stays on Off after the test unless you change it back)
why: It sets the wording of the page step and the kiln.log line the lead checks before it, so a correct page never fails on the world's own setting.
kiln-limit: no (existing core command)
standing: none

## Q5
question: The joined-player checks (welcome on joining, it shows once, on-demand welcome, read-only settings) need an Enshrouded Dedicated Server with Kiln and core on your PC, and none is installed. How should it get set up?
suggested: The lead sets it up after you say OK: installs the free Enshrouded Dedicated Server (SteamCMD or the Kiln Launcher's Servers page), adds Kiln and core 1.0.2, and starts it; you then join it from your game and the lead fires the server's commands through its console folder
option: You install the Enshrouded Dedicated Server from Steam's Library (Tools) yourself, and the lead adds Kiln and core to it
option: Park the joined-player checks again for 1.0.2: they stay under Known Kiln limits and only the solo steps run
why: It decides whether the spec has the joined-player steps and in-game checks (and their setup step), and whether the lead needs your OK to install software on your PC.
kiln-limit: no (checked: repo-docs\dedicated-servers.md "Your own Windows PC" steps 1-5 and the launcher's Servers page; line 234 the console folder works on a server. Kiln's own server tests run under Wine, not Windows; one player reports Windows works.)
standing: none

## Q6
question: Each Living mod gets a manifest the validator checks. Where does it live and which fields does it have?
suggested: `legends.module.json` in the mod's project folder, source only and never in the zip. Fields: `moduleId` (the mod's Kiln id, lowercase letters, digits and hyphens, starting `living-`), `displayName`, `version` (same as the mod's csproj), `contract` (lowest contract it needs, "1.0"), `comesAfter` (one Living mod id or null, the same thing core's Walkthrough.Add takes), `welcomeSteps` (list of `id` and `text`), `settings` (`title` and `switches`, a list of names). Step ids and switch names use lowercase letters, digits and hyphens and are unique inside the mod; the full step id is `<moduleId>:<stepId>`, as core builds it today. No numeric WelcomeOrder and no hooks or events fields: core orders steps by "comes after" and has no hooks or events yet
option: Ship it inside the mod at `legends/module.json` and have core read it when the world starts (core's chapter reader then has to skip that file: today it parses every legends/*.json as a lines file, and this one would fail with "unsupported legends format")
option: The same fields plus empty `hooks` and `events` lists and a `welcomeOrder` number now, so the schema never changes when they arrive
why: It fixes integration/module-manifest.schema.json, the validator's field checks and their offline tests, and the brief's placeholders. The real API is Legends.Walkthrough.Add(modId, stepId, text, comesAfter) and Legends.Settings.Register(modId, title, switchNames, read, write) (core\Welcome.cs, core\Settings.cs). Core has no events, hooks or text keys, so a field for them would describe an API that doesn't exist.
kiln-limit: no (core's own registries; checked core\Api.cs, core\Welcome.cs, core\Settings.cs, core\Chapters.cs lines 59-92)
standing: none

## Q7
question: The validator and the brief generator run on your PC and ModKit calls them. What are they written in, and how are they run?
suggested: One small C# console tool in `integration\tool\` that references core and has two commands: `dotnet run --project integration\tool -- validate <mod folder>` and `dotnet run --project integration\tool -- brief <mod folder>`. It exits 0 on pass and 1 on fail, and prints each failure on one line as `<file>: <field>: expected <format>, found <value>` so it can be pasted into that mod's session. It reads core's public API (LivingLegends.Api) from the built LivingLegends.dll, which is how api-surface.json comes from the code and is never kept by hand. Offline tests call it in-process
option: A PowerShell script `integration\legends.ps1` with the same two commands (no build step, but it can't read the API from the dll, so api-surface.json would come from a text scan of the .cs files, and the tests must start pwsh)
why: It decides the tool's project, the test project's reference to it, how api-surface.json is generated, and the exact command line ModKit (and the cloud) will run.
kiln-limit: no (runs outside the game; net10.0 as core and its tests already use)
standing: none

## Q8
question: What should the validator check in a mod folder?
suggested: (1) the manifest against the schema, naming the field and the format it expects; (2) duplicate step ids and duplicate switch names; (3) `moduleId` matches the mod's Kiln id (KilnModId or kiln.mod.json `id`), and the mod lists `living-legends` as a required dependency; (4) the manifest's `contract` is not newer than the contract in api-surface.json; (5) `comesAfter` is a Living mod id and isn't the mod itself. No "missing text keys" check (core takes the step text itself, so there are no keys) and no hook-name check until core has hooks
option: Also read the mod's C# for its Legends.Walkthrough.Add and Legends.Settings.Register calls and fail when they don't match the manifest (catches a manifest that has fallen behind the code, but it is a text search of the source and can miss calls built at run time)
option: Only the schema and contract checks (1 and 4)
why: Each check is one rule and one or more offline tests with a passing and a failing sample mod folder.
kiln-limit: no (reads files on disk; kiln.mod.json format per repo-docs\modding\manifest.md)
standing: none

## Q9
question: Where does the generated brief go, and does ModKit start using it in this release?
suggested: `brief` writes `dist\module-integration-brief.md` in the LivingLegends repo (dist\ is git-ignored) and prints the same text, so it can be pasted. Its top line is `Living Legends integration contract 1.0 (core 1.0.2)`, followed by the filled placeholders (ModuleId, DisplayName, ComesAfter), CONTRACT.md, the schema, the template and a pass/fail load checklist. The same run regenerates integration\api-surface.json, and an offline test fails when the committed file differs from what the tool makes. ModKit isn't changed in 1.0.2: it has no brief or validator step yet, so its spec step adds one in a later ModKit change that runs the Q7 command
option: Print it only (a paste block, no file)
option: Also write it into the target mod at `<mod folder>\.modkit\integration-brief.md`, so that mod's spec interviewer finds it without being told
why: It sets the generator's outputs and their tests, and whether this thread touches ModKit (C:\Dev\Enshrouded\EnshroudedModKit has nothing for a brief or validator today). Note: no Living mod registers with core yet (Larder only has tests that expect a larger Walkthrough API core doesn't have), so the template comes from core's own registration in core\LivingLegendsMod.cs lines 71-73, not from an add-on.
kiln-limit: no (runs outside the game)
standing: none

## Q10
question: How does a mod say which contract it needs, and what does a core that is too old do?
suggested: Contract 1.0 is `Legends.Contract` in core and in api-surface.json. A mod declares it twice: `contract` in its manifest (for the validator), and in its OnLoad it calls `Legends.Supports("1.0")` before it registers anything. If core's contract is older, that returns false, the mod registers nothing and stays off, and core tells the host once when the world starts in chat ("<mod> needs Living Legends contract 1.1; this core has 1.0, so it stays off.") plus a kiln.log warning. A core older than 1.0.2 has no contract at all: there the mod's Kiln dependency `"living-legends": ">=1.0.2"` makes Kiln refuse to load it, with Kiln's own kiln.log line and reason on the Mods page, and no crash. `Legends.Has("items")` answers false until the item pipeline exists. A test-only command `legends contract needs <n>` acts as a mod asking for contract n, so the lead can fire it and the notice shows without a second mod
option: Put the notice as a line at the top of the Living Legends page instead of chat
option: Rely on Kiln's dependency range only: each mod's range is raised to the core that brought its contract; no core notice, no Legends.Supports
why: It decides the Supports/Has API and its offline tests, the notice text, the test command (and its KILN-COMMANDS.md line), and the in-game step that proves "stays off, never a crash".
kiln-limit: no (checked: repo-docs\modding\manifest.md lines 469-483, Kiln refuses a mod whose required dependency version doesn't match, logs "not loaded: needs ... found ..." and loads the rest; core already sends chat lines)
standing: none

## Q11
question: Should 1.0.2 have a `legends brief` console command?
suggested: No. The brief is made on your PC from the integration files, and those never ship in the game zip, so the game has nothing to build it from. Instead `legends contract` writes the contract number and the capabilities (Has answers) to kiln.log, so the lead can check in game which contract a core has
option: Add `legends brief` in 1.0.2: it writes the brief to kiln.log (the contract text would have to be compiled into LivingLegends.dll, which means it ships after all)
option: Neither command in 1.0.2
why: It adds or leaves out a console command, its offline test, an in-game check and a KILN-COMMANDS.md line.
kiln-limit: no (core's existing console command handler)
standing: none

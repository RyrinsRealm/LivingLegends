# Interview: Living Legends Core 1.0.2

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-16 21:44 -05:00 · asked
question: What happens to the Living Legends button on Kiln's Mods list when the floating Options window is removed?
suggested: Keep one pause-menu entry that opens the Living Legends page
option: Remove it, so there is no button
why: Kiln builds that button from the pause-menu entry, so removing the entry removes the button.
plan: Q1

### Q1 · 2026-12-17 00:53 -05:00 · answered
answer: Keep one Living Legends entry that opens Kiln's menu on the Living Legends page
by: Owner

### Q2 · 2026-12-17 00:53 -05:00 · asked
question: What should pressing F8 again do once F8 opens Kiln's menu on the Living Legends page?
suggested: Close the menu, so F8 works as before
option: Nothing; Esc closes the menu
why: Decides whether F8 fires while Kiln's menu has the keyboard.
plan: Q2

### Q2 · 2026-12-17 00:53 -05:00 · answered
answer: Close the menu, so F8 works as before
by: Owner

### Q3 · 2026-12-17 00:53 -05:00 · asked
question: Which way should legends welcome reset work?
suggested: Reset opens the welcome at once for you (host or solo); for a joined player named in it, the window comes at their next join
option: Reset only marks it unseen; correct the commands list and use legends welcome now
why: Decides the reset rule, its test, and the KILN-COMMANDS.md line.
plan: Q3

### Q3 · 2026-12-17 00:53 -05:00 · answered
answer: Reset opens the welcome at once for you (host or solo); for a joined player named in it, the window comes at their next join
by: Owner

### Q4 · 2026-12-17 00:53 -05:00 · asked
question: How should the settings step check Intensity?
suggested: The lead reads the world's Intensity with legends intensity first, and the step passes when the page shows that value
option: The lead sets legends intensity off first and the step expects Off
why: Sets the page step wording so a correct page never fails on the world's own setting.
plan: Q4

### Q4 · 2026-12-17 00:53 -05:00 · answered
answer: The lead reads the world's Intensity with legends intensity first, and the step passes when the page shows that value
by: Owner

### Q5 · 2026-12-17 00:53 -05:00 · asked
question: How should the dedicated server for joined-player checks be set up?
suggested: Already set up: the Enshrouded Dedicated Server with Kiln 33.10 is installed at C:\Games\Steam\steamapps\common\EnshroudedServer and the 1.0.1 joined-player steps ran on it; 1.0.2 steps use it, with core 1.0.2 copied into its kiln\mods and a restart
option: You install it yourself
option: Park the joined-player checks
why: Decides whether the spec has joined-player steps and a setup step.
plan: Q5

### Q5 · 2026-12-17 00:53 -05:00 · answered
answer: Already set up: the Enshrouded Dedicated Server with Kiln 33.10 is installed at C:\Games\Steam\steamapps\common\EnshroudedServer and the 1.0.1 joined-player steps ran on it; 1.0.2 steps use it, with core 1.0.2 copied into its kiln\mods and a restart
by: Owner

### Q6 · 2026-12-17 00:53 -05:00 · asked
question: Where does a Living mod's manifest live and which fields does it have?
suggested: legends.module.json in the mod's project folder, source only, never in the zip. Fields: moduleId (starts living-), displayName, version, contract (1.0), comesAfter (a Living mod id or null), welcomeSteps (id, text), settings (title, switches). Ids lowercase letters, digits, hyphens, unique per mod; full step id is moduleId:stepId. No hooks or events fields
option: Ship it inside the mod at legends/module.json
option: Same fields plus empty hooks, events and welcomeOrder now
why: Fixes the schema, the validator's field checks and their tests.
plan: Q6

### Q6 · 2026-12-17 00:53 -05:00 · answered
answer: legends.module.json in the mod's project folder, source only, never in the zip. Fields: moduleId (starts living-), displayName, version, contract (1.0), comesAfter (a Living mod id or null), welcomeSteps (id, text), settings (title, switches). Ids lowercase letters, digits, hyphens, unique per mod; full step id is moduleId:stepId. No hooks or events fields
by: Owner

### Q7 · 2026-12-17 00:53 -05:00 · asked
question: What are the validator and brief generator written in, and how are they run?
suggested: One C# console tool in integration\tool with validate <mod folder> and brief <mod folder>; exit 0 on pass, 1 on fail; one failure per line as file: field: expected X, found Y; api-surface.json is generated from core's built dll; offline tests call it in-process
option: PowerShell script integration\legends.ps1
why: Decides the tool project, how api-surface.json is made, and the command ModKit runs.
plan: Q7

### Q7 · 2026-12-17 00:53 -05:00 · answered
answer: One C# console tool in integration\tool with validate <mod folder> and brief <mod folder>; exit 0 on pass, 1 on fail; one failure per line as file: field: expected X, found Y; api-surface.json is generated from core's built dll; offline tests call it in-process
by: Owner

### Q8 · 2026-12-17 00:53 -05:00 · asked
question: What should the validator check in a mod folder?
suggested: (1) manifest against the schema; (2) duplicate step ids and switch names; (3) moduleId matches the mod's Kiln id and the mod requires living-legends; (4) manifest contract not newer than core's; (5) comesAfter is a Living mod id and not itself
option: Also scan the mod's C# for Walkthrough.Add and Settings.Register calls
option: Only schema and contract checks
why: Each check is one rule with a passing and a failing sample.
plan: Q8

### Q8 · 2026-12-17 00:53 -05:00 · answered
answer: (1) manifest against the schema; (2) duplicate step ids and switch names; (3) moduleId matches the mod's Kiln id and the mod requires living-legends; (4) manifest contract not newer than core's; (5) comesAfter is a Living mod id and not itself
by: Owner

### Q9 · 2026-12-17 00:53 -05:00 · asked
question: Where does the generated brief go, and does ModKit use it in this release?
suggested: brief writes dist\module-integration-brief.md and prints it, and regenerates integration\api-surface.json; an offline test fails when the committed file differs; ModKit is not changed in 1.0.2
option: Print only
option: Also write into <mod folder>\.modkit\integration-brief.md
why: Sets the generator outputs and whether this thread touches ModKit.
plan: Q9

### Q9 · 2026-12-17 00:53 -05:00 · answered
answer: brief writes dist\module-integration-brief.md and prints it, and regenerates integration\api-surface.json; an offline test fails when the committed file differs; ModKit is not changed in 1.0.2
by: Owner

### Q10 · 2026-12-17 00:53 -05:00 · asked
question: How does a mod say which contract it needs, and what does a too-old core do?
suggested: Contract 1.0 is Legends.Contract; a mod declares contract in its manifest and calls Legends.Supports("1.0") in OnLoad. If false it registers nothing, stays off, core tells the host once in chat and logs a warning. Mods require living-legends >=1.0.2. Legends.Has("items") is false until the pipeline exists. Test command legends contract needs <n>
option: Notice as a line on the page instead of chat
option: Rely on Kiln's dependency range only
why: Decides the Supports/Has API, the notice, the test command and the in-game step.
plan: Q10

### Q10 · 2026-12-17 00:53 -05:00 · answered
answer: Contract 1.0 is Legends.Contract; a mod declares contract in its manifest and calls Legends.Supports("1.0") in OnLoad. If false it registers nothing, stays off, core tells the host once in chat and logs a warning. Mods require living-legends >=1.0.2. Legends.Has("items") is false until the pipeline exists. Test command legends contract needs <n>
by: Owner

### Q11 · 2026-12-17 00:53 -05:00 · asked
question: Should 1.0.2 have a legends brief console command?
suggested: No. Add legends contract instead, which logs the contract number and capabilities to kiln.log
option: Add legends brief
option: Neither command
why: Adds or leaves out a command, its test and its doc line.
plan: Q11

### Q11 · 2026-12-17 00:53 -05:00 · answered
answer: No. Add legends contract instead, which logs the contract number and capabilities to kiln.log
by: Owner

### Q12 · 2026-12-17 00:53 -05:00 · asked
question: Should core pop a What's new window when it updates?
suggested: Yes: a What's new window shows once per player after core's version changes, with its own switch off by default on existing worlds, and a test command to show it on demand
option: Not in 1.0.2; park it
why: Adds a new system, its switch, its command and a test.

### Q12 · 2026-12-17 00:53 -05:00 · answered
answer: Yes: a What's new window shows once per player after core's version changes, with its own switch off by default on existing worlds, and a test command to show it on demand (owner: Accepted)
by: Owner

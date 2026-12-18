# Interview: Living Legends Core 1.0.3 Settings and welcome types

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-18 00:07 +00:00 · asked
question: Which kinds of setting should core's page and welcome carry besides on/off switches?
suggested: Four kinds: switch, choice, number and text list
option: Only switch, choice and number; coffee list stays in Lethargy's config
option: Only what Lethargy needs today
why: It sets the size of the new API and which Kiln widgets core draws.
plan: Q1

### Q1 · 2026-12-18 00:07 +00:00 · answered
answer: All four kinds
by: Owner

### Q2 · 2026-12-18 00:07 +00:00 · asked
question: How should a player edit the coffee list on the page?
suggested: One text box with names separated by commas; a bad name is refused with a log line and the old list stays
option: Rows with Add and Remove buttons
option: Read-only on the page; edited by legends set or the mod's config file
why: It decides whether core needs a new text widget or list editor in Kiln.
kiln-limit: yes
plan: Q2

### Q2 · 2026-12-18 00:07 +00:00 · answered
answer: One comma-separated text box
by: Owner

### Q3 · 2026-12-18 00:07 +00:00 · asked
question: How should the welcome show per-system settings?
suggested: Under each step's text, the settings that step names, with the same controls as the Options page changing the same values at once
option: Only a button on the step that opens the Options page on that mod's section
why: It decides whether the welcome window draws controls itself and what guided step A checks.
plan: Q3

### Q3 · 2026-12-18 00:07 +00:00 · answered
answer: Controls under each step
by: Owner

### Q4 · 2026-12-18 00:07 +00:00 · asked
question: What should core do when a typed or console value is out of range or not one of the choices?
suggested: Refuse it, keep the old value, write one log line saying why; never write it
option: Clamp a number to its range and log it; refuse everything else
why: It decides the bad-input tests and keeps a bad value out of a save.
plan: Q4

### Q4 · 2026-12-18 00:08 +00:00 · answered
answer: Refuse it
by: Owner

### Q5 · 2026-12-18 00:08 +00:00 · asked
question: How does a mod know core has these setting kinds, and what is the console command?
suggested: Contract goes to 1.1 (add-only), mods check Legends.Supports("1.1", Id) and depend on living-legends >=1.0.3; command is legends set <mod>:<name> <value> beside legends switch
option: Contract stays 1.0 and mods check Legends.Has("settings-kinds"); same command
why: It decides Lethargy's first line and what the validator checks.
plan: Q5

### Q5 · 2026-12-18 00:08 +00:00 · answered
answer: Contract 1.1
by: Owner

# Question plan: Living Legends Core 1.0.3

Thread core-1.0.3. Written by the lead, 2026-12-17. Ask in this order.
Kiln docs checked: /mnt/project-files/context/LEGENDS-CORE-KILN-READINESS.md (UiKit has toggle, slider, dropdown, stepper; no text-list editor named). Core code read: core/Settings.cs, core/Welcome.cs, core/OptionsWindow.cs, core/Api.cs.
Standing answers: none.
Settled and not asked: old switch Register overload stays and keeps working; all new settings start off or at the mod's default and are written only on the tick thread; joined players see values read-only; old worlds start off; offline tests first.

## Q1
question: Which kinds of setting should core's page and welcome carry besides on/off switches?
suggested: Four kinds: switch, choice (a list of named states, such as the three Rested states or Intensity), number (min, max, step) and text list (the coffee list)
option: Only switch, choice and number; Lethargy keeps the coffee list in its own config file
option: Only what Lethargy needs today, no more kinds
why: It decides the size of the new API and which Kiln widgets core has to draw.
kiln-limit: no (UiKit lists toggle, slider, dropdown and stepper; the text list is the open one, see Q2)
standing: none

## Q2
question: How should a player edit the coffee list on the page?
suggested: One text box with names separated by commas, checked on every change; a bad name is refused with a line in the log and the old list stays
option: A list of rows with Add and Remove buttons
option: Shown read-only on the page; edited by the console command `legends set` or the mod's own config file
why: It decides whether core needs a new text widget or list editor in Kiln, and how much a bad value can break.
kiln-limit: yes (no text-list editor is named in the Kiln UiKit notes checked; the in-game step proves a text box works)
standing: none

## Q3
question: How should the welcome show per-system settings?
suggested: Under each step's text, the settings that step names, drawn with the same controls as the Options page and changing the same values at once
option: Only a button on the step that opens the Options page on that mod's section
why: It decides whether the welcome window draws controls itself and what the guided test for step A checks.
kiln-limit: no
standing: none

## Q4
question: What should core do when a typed or console value is out of range or not one of the choices?
suggested: Refuse it, keep the old value and write one log line saying why; never clamp silently and never write it
option: Clamp a number to its range and say so in the log; refuse everything else
why: It decides the tests for bad input and keeps a bad value from reaching a save.
kiln-limit: no
standing: none

## Q5
question: How does a mod know core has these setting kinds, and what is the console command?
suggested: Contract goes to 1.1 (add-only) so `Legends.Supports("1.1", Id)` is the check, mods depend on `living-legends >=1.0.3`, and the command is `legends set <mod>:<name> <value>` beside the existing `legends switch`
option: Contract stays 1.0 and mods check `Legends.Has("settings-kinds")`; same command
why: It decides what Lethargy writes in its first line and what the validator checks.
kiln-limit: no
standing: none

# Living Legends Core 1.0.3 Settings and welcome types

## What it is
Core's settings page and welcome walkthrough learn four kinds of setting: switch, choice, number and text list, so a Living mod such as Lethargy can show Intensity, its three Rested states, its numbers and its coffee list. The old on/off call keeps working. Everything starts off or at the mod's default, on new and old worlds.

## Rules
1. Four setting kinds: switch, choice (named states), number (min, max, step) and text list. Each setting has a name, a kind, and read and write callbacks that core calls on the tick thread. (Q1)
2. A new `SettingsRegistry.Register` overload takes a list of settings. The old switch overload stays and maps to switch settings. Old mods need no change. (Q1, Q5)
3. The Options page draws each kind: tick box, dropdown, number control, one text box. A joined player sees the host's values as text, no controls. (Q1)
4. The coffee list is one text box of names separated by commas. A bad name leaves the old list in place. (Q2)
5. `Walkthrough.Add` has a new overload that names the settings a step shows. The welcome draws those settings under the step text with the same controls, and a change there changes the same value at once. (Q3)
6. A value that is out of range, not one of the choices, or not valid is refused: the old value stays, one log line says why, and nothing is written. Nothing is clamped silently. (Q4)
7. `legends set <mod>:<name> <value>` sets any setting from the console, with the same checks. `legends switch` keeps working. (Q5)
8. The contract goes to 1.1, add-only. `Legends.Supports("1.1", Id)` is the check. Mods that use the new kinds depend on `living-legends >=1.0.3`. A mod on 1.0 still loads and works. (Q5)
9. All settings code runs on the tick thread, with no per-frame work beyond drawing. Core writes nothing into a character or world on join. (series rule, board 2026-12-17)
10. `integration\CONTRACT.md`, `integration\module-template.md`, `integration\api-surface.json`, the module manifest schema, the brief generator and the validator describe and check the new kinds. (priority 1)
11. Shape (so the tests and the build agree): `Setting.Switch/Choice/Number/TextList` factories in LivingLegends.Api; `SettingsRegistry.Register(modId, title, IReadOnlyList<Setting>)` plus `NamesOf`, `KindOf`, `Get`, `TrySet` and `SetFromCommand("mod:name", text)`; a `Walkthrough.Add` overload taking setting names, plus `SettingsOf`. Text-list names may use letters, digits, space, `-`, `_` and an apostrophe; anything else (such as `bad name!`) is refused. (tests, 2026-12-18)
12. The two 1.0.2 tests that pin Contract "1.0" and a 1.0.2 version are updated by the build to 1.1 and 1.0.3. (tests, 2026-12-18)
13. A `CHANGELOG.md` entry under [Unreleased], in player words, "For mod makers:" lines last.

## Known Kiln limits
- UiKit is experimental (KILNX033). Toggle, slider, dropdown and stepper are listed in the Kiln notes; a text box and a list editor are not named. The in-game step proves the text box works. If it doesn't, the coffee list goes read-only on the page and editable by `legends set`, and that goes back to Marshall on a card.

## Out of scope
Item pipeline, row-style list editor, a broad hardening pass of all core systems, anything in the Living mods themselves (Lethargy wires itself in its own repo).

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- OldSwitchRegisterStillWorks: Register(modId, title, switchNames, read, write) shows the same switches as before
- RegistersAllFourKinds: a page holds a switch, a choice, a number and a text list, each readable by name
- ChoiceRefusesUnknownState: writing a state not in the list leaves the old value and is refused
- NumberRefusesOutOfRange: a number outside min and max, or not a number, leaves the old value
- TextListRefusesBadName: a list with an invalid name leaves the old list in place
- TextListParsesCommaNames: "a, b,c" gives a, b, c
- SetCommandUsesSameChecks: `legends set mod:name value` sets a valid value and refuses a bad one with the old value kept
- WalkthroughStepNamesSettings: a step added with settings returns those setting names for a loaded mod only
- SettingsOffOnExistingWorld: new core settings default to off or the mod's default and are not written by loading
- ContractIs11AndAcceptsOldMods: Contract is "1.1" and Supports("1.0", id) and Supports("1.1", id) are both true
- ApiSurfaceListsNewTypes: api-surface.json lists the new setting types

### In game
- Load: kiln.log shows living-legends 1.0.3 and Faults 0
- `legends set` with a good and a bad value gives the expected log lines

### Your steps
A. Welcome: `legends welcome reset`, then the welcome shows a step with a choice and a number. PASS: changing them in the welcome changes the same values on the Options page.
B. Options page: Intensity, a choice, a number and the text box are on the page. The agent fires `legends set` for a choice, a number and a switch, then reloads core. PASS: each change shows at once on the page and is still there after the save and reload.
C. Bad values: the agent types `legends set` with a bad choice, a number out of range and a bad name. PASS: log shows three refusals and the values are unchanged.
D. Text box: No command: typing in the text box is the thing under test, so Marshall types a coffee list into the page. PASS: the list changes; screenshot because this is a new control.

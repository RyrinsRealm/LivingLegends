# Changelog

All notable changes to Living Legends core. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions
follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.0.3] - 2026-12-19

Tested on Kiln 0.2.0-dev.33.18.

### Added
- The Living Legends page (F8) shows more than tick boxes for a Living mod: a dropdown for a setting with named
  states, - and + buttons for a number, and one text box for a list of names separated by commas (Enter saves it).
- A Living mod's welcome step can show some of its settings under the step's text. Changing one there changes it on
  the page at once.
- `legends set` lists every setting with its value, and `legends set <mod>:<name> <value>` sets any of them, core's
  own too (`living-legends:intensity`, `:lines`, `:whatsnew`). `legends switch` still works.

### Removed
- The leftover test quest "Legends test: A Walk for Cade", which earlier versions shipped by mistake.

### Changed
- The download now has a README and the MIT LICENSE inside.
- A value that doesn't fit, such as a state the setting doesn't have, a number outside its range or a list with a bad
  name, is turned away. The old value stays, nothing is saved, and kiln.log has one line saying why.
- A player who joined someone else's world sees the host's values for every kind of setting as text.
- For mod makers: integration contract 1.1 (`Legends.Supports("1.1", Id)`), add-only, so mods built for 1.0 load and
  work unchanged. New: `Setting.Switch`, `Setting.Choice`, `Setting.Number` and `Setting.TextList`;
  `Legends.Settings.Register(modId, title, settings)` beside the old switch overloads, plus `NamesOf`, `KindOf`, `Get`,
  `TrySet` and `SetFromCommand`; `Legends.Walkthrough.Add(..., settingNames)` and `SettingsOf`.
- For mod makers: a mod that uses the new kinds depends on `living-legends >=1.0.3`. `legends.module.json` gains
  `settings.choices`, `settings.numbers`, `settings.textLists` and a step's `settings`, and the validator checks them,
  the contract they need and the dependency version.

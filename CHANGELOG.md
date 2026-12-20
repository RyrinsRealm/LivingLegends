# Changelog

All notable changes to Living Legends core. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions
follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- Each Living mod can have its own Intensity on the Living Legends page (F8): Linked, Gentle, Normal or Harsh. It is
  the first thing in the mod's block, and shows "Linked (Normal)", with the shared step in brackets, while it follows
  the shared one.
- A "Link every mod" button under the shared intensity sets every mod to Linked at once. Picking a step in one mod
  afterwards changes that mod only.
- `legends intensity` lists the shared intensity and each mod's. `legends intensity <mod> linked|gentle|normal|harsh`
  sets one mod, `legends intensity link-all` links them all, and `legends set <mod>:intensity linked` works too.

### Changed
- The intensity at the top of the page is now "Shared intensity", and mods set to Linked follow it. A mod that has
  never picked a step starts on its own Normal; a world that already saved a step keeps it.
- The shared intensity is saved per world. The first time a world opens on 1.0.4 it takes the setting you had before,
  once.
- The shared intensity starts at Normal and has no Off any more: each mod has its own switch to turn it off. A saved
  Off reads as Normal until you pick a step.
- The welcome's intensity step shows the shared dropdown, and says each mod can also be set on its own on the page.
- For mod makers: integration contract 1.2 (`Legends.Supports("1.2", Id)`), add-only, so mods built for 1.0 and 1.1
  load and work unchanged. New: `IntensityChoice`, `Setting.Intensity(read, write)` (name and kind `intensity`, kept
  in the mod's own per-world settings, Normal by default), `Legends.IntensityOf(modId)` and the
  `Legends.IntensityChanged` event, raised with the new shared step. `Legends.Intensity` is still the shared step, and
  `Intensity.Off` stays in the enum.
- For mod makers: a mod with its own intensity depends on `living-legends >=1.0.4`. `legends.module.json` gains
  `settings.intensity`, and the validator checks it, the contract it needs and the dependency version.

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

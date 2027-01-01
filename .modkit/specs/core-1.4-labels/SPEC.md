# Living Legends 1.4.0 Readable setting names

## What it is
Core 1.4.0 rebuilt as 1.4.0-test.1, with readable setting names. A mod gives a setting the name players read with
`.Shown("Villagers eat")`, built like `.In(group)`, and may list the same names under `labels` in legends.module.json for
the validator (Q1). A setting with no given name shows its key in readable form ("villagers-eat" shows as "Villagers eat")
(Q2). The key stays what `legends set`, saves and the page's ids use. Labels join integration contract 1.6, which is not
released yet, as capability `setting-labels`.

## Rules

### The name on a setting (Q1, Q2, Q4)
1. `Setting.Shown(string label)` (public, returns the same `Setting`, so it chains with `.In(group)` either way round)
   gives the setting its readable name. `Setting.Label` (public `string`, never null) is that name, or the automatic form
   of rule 4 when the mod gave none. A name the mod gives always wins over the automatic form (Q2). Calling `Shown` again
   replaces the name. (Q1)
2. The key doesn't change (Q1): `Setting.Name` is still the key. `legends set <mod>:<name>`, `SettingsRegistry.Get`,
   `TrySet`, `SetFromCommand`, `NamesOf`, `NamesIn`, `Find`'s answers, welcome steps' setting lists, saves and the page's
   ImGui ids (`<label>##<mod>:<name>`) all use the key. Two settings may share a readable name; their ids stay apart
   because the id holds the key.
3. What a readable name may hold (Q4): after trimming, 1 to 60 characters of letters (any alphabet), digits, spaces and
   `'` `&` `-` `,` `.` `(` `)` `:` `/` `%`. No `#` (ImGui's id marker). Anything else, null, empty or blank, throws
   `ArgumentException` at registration, as a bad group name does, with the message
   `'<label>' is not a readable name (1 to 60 characters: letters, digits, spaces and ' & - , . ( ) : / %; no #)`. The
   name is kept trimmed.
4. The automatic form (Q2), `Setting.AutoLabel(string name)` (internal static): every `-` and `_` becomes a space and the
   first character is upper-cased (invariant culture); the rest is unchanged. `beef-days` is "Beef days",
   `villagers_eat` "Villagers eat", `pie-crust-days` "Pie crust days", `ABC-x` "ABC x", `9-lives` "9 lives". It is not
   checked against rule 3: it comes from a key the mod already registered, so it is shown whatever it holds and is never
   refused or logged. Keys listed in a manifest are `^[a-z0-9-]+$`, so their automatic form always meets rule 3. A key
   set only in code can hold anything but blanks; if it holds `##`, ImGui shows the text before it only, and the id stays
   unique because it holds the key.
5. A mod's intensity keeps its fixed name: its `Label` is "Intensity", and `.Shown(...)` on it throws `ArgumentException`
   (`a mod's own intensity is always shown as Intensity`), the same way `.In(group)` refuses it. The manifest can't label
   it either (rule 13).

### Where the name shows (Q5, Q6, Q7)
6. The page (Q1, Q2): `SettingView` (in OptionsWindow.cs) gains `string Label`, and `ViewOf` fills it from
   `setting.Label`. `OptionsWindow.DrawSetting`, `DrawNumber` and `DrawTextList` show `Label` wherever they showed the
   key: the tick box, dropdown and text box text as `$"{setting.Label}##{id}"` with `id` still `<mod>:<name>`, the number's
   text after its buttons, the read-only line `<label>: <value>` and `<label>: set in <title>'s own settings.`. The
   intensity keeps "Intensity". Nothing draws `setting.Name` as text any more.
7. The search box (Q5): a setting matches when its readable name or its key holds the trimmed text, any case.
   `SettingsRegistry.Matches(string name, string label, string text)` (internal static) answers it, `SettingsRegistry.Find`
   and the page's `DrawModBlock` both use it, and `Find` still answers keys. Empty text matches everything, as now.
8. The console list (Q6): `legends set` with nothing after it lists each setting as
   `<mod>:<name> (<label>): <value> (<kind>)`, for example `larder:villagers-eat (Villagers eat): on (switch)` and
   `groups-test:beef-days (Beef: days kept): 5 (number 1 to 30, step 1)`. The row comes from
   `SettingsRegistry.ListRow(string modId, Setting setting, string? value)` (internal static), with `(its own settings)` for
   a null value; the kind text is today's `Describe` (moved there, unchanged). Core's own rows follow the same form with the
   page's names: `living-legends:intensity (Shared intensity): <step> (choice: Gentle, Normal, Harsh)`,
   `living-legends:lines (Villager lines): ...`, `living-legends:whatsnew (Show What's new after core updates): ...`,
   `living-legends:playerlines (Greetings and goodbyes picked for each player): ...`. Setting a value answers as now
   (`<mod>:<name> is now <value>`), by key.
9. Welcome steps (Q7) draw their settings through the same `DrawSetting` as the page (`DrawStepSettings`), so they show
   the same names. A step still lists its settings by key.
10. Joined players see the names too. A joined game's page is built from its own registry: each Living mod registers its
    settings in its OnLoad on every Kiln game, and the groups stand-in's copy is made by the same code on the host and in
    a joined game (rule 11). The label is part of the `Setting` and its `SettingView`, so nothing new goes over the wire:
    `GroupsTestMessage` still carries only `On` and the values. The read-only page shows `<label>: <value>`.

### The groups stand-in (Q3)
11. The stand-in's settings move into `GroupsTestFoods.Settings(Func<string, double> read, Action<string, double> write)`
    (new `internal static class LivingLegends.GroupsTestFoods` in GroupsStandIn.cs, which also holds the food table), and
    `AddGroupsTest` uses it for the host and for a joined game's copy alike. The 20 Meat settings get given names,
    `"<Food>: days kept"` with the food's first letter upper-cased: `beef-days` is "Beef: days kept", `jerky-days`
    "Jerky: days kept". The other 80 keep the automatic form: "Carrot days", "Pie crust days", "Goat milk days". Keys,
    groups, values (5 until set) and `legends test groups on|off` don't change. The stand-in has no welcome step, so Q7 is
    checked offline only (rule 9).

### Contract, manifest and validator (Q1, Q4)
12. Labels join contract 1.6 (not released yet): `Legends.Contract` stays `"1.6"`, `Legends.Has("setting-labels")` is
    true, and `legends contract` answers the 1.6 line with `; setting-labels: yes` after `villager-keys: yes`.
13. The manifest (Q1): `settings.labels`, optional, an object from a setting's key to its readable name
    (`"labels": { "beef-days": "Beef: days kept" }`), from contract 1.6 and core 1.4.0. The validator's lines, exactly:
    - `settings.labels: expected names from the mod's own settings, found <key>` (a key that isn't one of the mod's
      listed settings);
    - `settings.labels: expected a setting other than intensity (it always shows as Intensity), found intensity`;
    - `settings.labels.<key>: expected a readable name (1 to 60 characters: letters, digits, spaces and ' & - , . ( ) : / %; no #), found <label>`
      (a label that breaks rule 3, or isn't text);
    - `settings.labels: expected a map of setting names to readable names, found <value>` (labels that aren't an object);
    - `contract: expected 1.6 or newer (the mod names its settings), found <n>`. When a manifest has both groups and
      labels on an older contract, the groups line shows, as the validator reports one contract line.
    The dependency line for contract 1.6 stays exactly as core-1.4 rule 21 has it (its locked test reads it). The page
    never reads the manifest: what shows is what the code registers with `.Shown`, as with groups.
14. The docs: `integration\CONTRACT.md` gets a `## Readable setting names` section (after `## Setting groups`) with a
    `.Shown("` example, `Legends.Has("setting-labels")`, rule 3's characters ("1 to 60 characters"), the automatic form of
    rule 4, that intensity is always "Intensity", that the key stays what `legends set`, saves and ids use, and the
    manifest's `"labels"`; its capability and contract-answer lines add `setting-labels`. The `## Describe the mod` list
    adds `labels` under `settings`. `module-template.md` shows `.Shown("`. `module-manifest.schema.json` gets
    `settings.properties.labels` (an object whose values are strings of 1 to 60 characters with rule 3's pattern).
    `api-surface.json` is regenerated and lists `Setting Shown(string label)` and `string Label { get; }`.

### Version, player docs and commands doc (Q8)
15. Version 1.4.0-test.1 (Q8): `core\LivingLegends.csproj` `<Version>1.4.0-test.1</Version>`, so the zip is
    `LivingLegends-1.4.0-test.1.zip` in `C:\Dev\Enshrouded\_staging`, replacing `LivingLegends-1.4.0.zip`. The release
    build afterwards is 1.4.0. `WhatsNewNotes.Version` stays `"1.4.0"` and the README title stays `# Living Legends 1.4.0`
    (core-1.4's locked tests read both, and players see the release's number). How Kiln compares it: Kiln orders versions
    by semver (`_toolchain\docs\repo-docs\launcher\releasing.md`: `0.2.0-dev.9 < 0.2.0-dev.10 < 0.2.0`), and a pre-release
    sorts below its release, so a `>=` range on the release refuses it (`repo-docs\building-on-linux.md`: `0.2.0-dev`
    was refused by `>=0.2.0-dev.32.36`). So 1.4.0-test.1 meets `>=1.3.0-test.7` (the proof) and every `>=1.3.0` or older
    range in our mods, and would be refused by `>=1.4.0`; no mod asks for that yet (checked: every `living-legends`
    dependency under `C:\Dev\Enshrouded`). No offline test pins the version, because the release build must read 1.4.0;
    the in-game Load check does.
16. Player docs: the CHANGELOG `[Unreleased]` entry gets an Added line that settings on the page show readable names,
    with "readable names", and a For mod makers note naming `.Shown(`. `core\package\README.md`'s "Where the options
    are" list gets a line that the page shows readable names ("readable names") and `legends set` lists the key with the
    name in brackets. What's new gets a line with "readable names" (not its first line, which stays the story line).
17. `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md`: the `legends set` row says the list shows
    `<mod>:<name> (<readable name>): <value>`, the 1.4.0 paragraph names readable setting names and `.Shown`, and the
    1.6 contract answer adds `setting-labels: yes`.

### Safety
18. Kiln's own API only, no plugin or native DLL. Nothing new runs on a tick; labels are fixed at registration. Nothing
    goes in saves: values stay under the same keys, so worlds and other mods are untouched, and going back to 1.4.0 or
    1.3.0 loses nothing of this. No switch: this only changes the text the page draws.

## Known Kiln limits
None. ImGui draws `label##id` with the id apart from the text (Kiln `_toolchain\docs\references\api-ui.md`; the page
already draws `text##mod:name`), and letters beyond ASCII already show in group names. The one edge is ImGui's own:
`##` in a code-only key cuts the automatic form short (rule 4); the id stays unique. The dedicated server has no UI, so
the page is looked at on Marshall's PC in step J.

## Out of scope
- Larder's own `.Shown(...)` calls and its manifest `labels` (Larder's own project, later). With rule 4 Larder's keys
  read as words without a Larder update.
- Core 1.4.1: villagers walking to a spot and Cade's remake (their own spec).
- Readable names for welcome step ids, group names (already free text) or choice states.
- Labels on Kiln's own Settings screen (core's own settings there already have their names).

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- SettingsCanBeShownByName: (rules 1, 2) Shown sets Label, trimmed, last call wins, chains with In, key unchanged for TrySet, Get and Find
- UnnamedSettingsReadFromTheirKey: (rule 4) AutoLabel and the default Label, a key that breaks rule 3 shown anyway
- BadReadableNamesAreRefused: (rule 3) the allowed characters pass, #, blanks, 61 characters and other marks throw ArgumentException
- IntensityIsAlwaysShownAsIntensity: (rule 5) Label "Intensity", Shown refused
- SearchMatchesNameOrKey: (rule 7) Matches and Find by readable name or key, the page uses Matches with the label
- SetListShowsTheNameInBrackets: (rule 8) ListRow for each kind and for a mod's own settings, core's own rows
- PageAndWelcomeDrawReadableNames: (rules 6, 9, 10) SettingView.Label, ViewOf, the page's ids and text, the welcome through DrawSetting
- GroupsStandInNamesItsMeat: (rule 11) GroupsTestFoods.Settings: 20 given Meat names, 80 automatic, search "kept"
- ValidatorChecksSettingLabels: (rule 13) a good manifest passes, the five validator lines
- ContractHasSettingLabels: (rules 12, 14) Has("setting-labels"), contract 1.6, CONTRACT.md, the template, the schema, api-surface.json
- PlayersReadAboutReadableNames: (rules 16, 17) CHANGELOG, README, What's new and KILN-COMMANDS

### In game
Core 1.4.0-test.1 with legends-items-proof 0.2.0-test.18, on the dedicated server with Marshall's PC joined and solo,
inside the held 1.4.0 test (`.modkit\tests\TEST-1.4.0.md`).
- Load: kiln.log (game and server) has living-legends 1.4.0-test.1 and legends-items-proof 0.2.0-test.18 loaded, Faults 0.
- `legends contract` answers the 1.6 line ending `villager-keys: yes; setting-labels: yes`.
- `legends test groups on` answers `groups-test is on the page: 100 settings in 5 groups.`
- `legends set` lists `groups-test:beef-days (Beef: days kept): 5 (number 1 to 30, step 1)` and `groups-test:carrot-days (Carrot days): 5 (number 1 to 30, step 1)`.
- `legends set groups-test:beef-days 7` answers `groups-test:beef-days is now 7` and kiln.log has `options: groups-test:beef-days is now 7`.

### Your steps
These are the readable-name parts of the held 1.4.0 test's steps J (server, the page on Marshall's PC as a joined player)
and R (solo); the test thread folds them into TEST-1.4.0.md. Everything else in J and R stays as it is.
J. Readable names on the server. The lead fires `legends test groups on` and `legends set`; you press F8 on your PC and look at groups-test; open Meat, then Vegetables; type "kept" in its search box, then clear it and type "carrot-days"; then the lead fires `legends set groups-test:beef-days 7` and `legends test groups off`. PASS: the Meat settings read "Beef: days kept", "Pork: days kept" and so on; Vegetables reads "Carrot days", "Onion days"; no line shows a key like beef-days; typing kept shows only the 20 Meat settings with Meat open; typing carrot-days shows "Carrot days"; the set list has `groups-test:beef-days (Beef: days kept): 5 (number 1 to 30, step 1)`; the set answers `groups-test:beef-days is now 7`; the block is gone after off.
R. Readable names solo. The lead fires `legends test groups on`, `legends page` and `legends set`; you look at groups-test, open Meat and Vegetables, type "kept", then clear it and type "carrot-days"; then the lead fires `legends set groups-test:beef-days 7`, `legends test groups off` and `legends contract`. PASS: as J, and the contract line ends `setting-labels: yes`.

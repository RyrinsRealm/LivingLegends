# Questions: Living Legends 1.4.0 Readable setting names

## Q1
question: How should a mod give a setting its readable name?
suggested: A `.Shown("Villagers eat")` call on the setting, built like `.In(group)`, plus an optional `labels` list in legends.module.json that the validator checks
option: Only the `.Shown(...)` call, nothing in legends.module.json
option: An extra label argument on Switch, Choice, Number and TextList
why: It is the shape every mod codes against, and it is frozen once contract 1.6 ships. `.Shown(...)` only adds to the API, so nothing already built breaks. An extra argument changes existing method signatures, and mods built against 1.4.0's current calls would stop loading. Groups got a manifest entry in 1.6 as well, so the `labels` list keeps the manifest and the validator in step with the code. The setting's key stays what `legends set`, saves and the page's ids use.
kiln-limit: no (checked: _toolchain\docs\references\api-ui.md; OptionsWindow already draws `text##mod:name`, so a shown name separate from the id is plain ImGui; Kiln 0.2.0-dev.33.4 docs)
standing: none

## Q2
question: When a mod gives no readable name, should the page make one from the key ("villagers-eat" shows as "Villagers eat")?
suggested: Yes: dashes and underscores become spaces and the first letter is a capital; a name the mod gives always wins
option: No: show the key as it is until the mod gives a name
why: This decides whether Larder reads well in this test with no Larder update. Larder's 22 keys ("meal-hour", "no-rest", "pause-factories") would all read as words today. Without it, every mod has to ship an update before its page stops showing keys.
kiln-limit: no (checked: core\OptionsWindow.cs, text drawn by core only)
standing: none

## Q3
question: Which step of the held 1.4.0 test checks the readable names?
suggested: Steps J (server) and R (solo) grow: the groups-test stand-in gives its Meat settings names of its own ("Beef: days kept") and leaves the other groups to the automatic form ("Pork days"); you check both on the page and type "kept" in the search box
option: A new step with Larder 1.4.0-test.5 installed alongside, looking at Larder's real block
option: Both: the stand-in in J and R, plus a Larder step
why: The stand-in needs no Larder build and can show both a given name and an automatic one in a single look. A Larder step shows the real page he complained about, but it adds a mod to both test setups and its backups.
kiln-limit: no (checked: core\GroupsStandIn.cs; `legends test groups on` and `legends page` already exist)
standing: release-test-setups (every test runs solo and on the dedicated server, so both J and R change)

## Q4
question: What may a readable name hold?
suggested: 1 to 60 characters after trimming: letters, digits, spaces and ' & - , . ( ) : / %; no #. A name that breaks the rule is refused when the mod registers, like a bad group name
option: Any text from 1 to 60 characters except #
option: The same rule, but a bad name falls back to the key with a kiln.log warning rather than being refused
why: # is ImGui's id marker: "Meal ## hour" would cut the name short or clash with another setting's id. Refusing at registration is how `.In(group)` already behaves, so a mod author sees the mistake the first time the mod loads.
kiln-limit: no (checked: _toolchain\docs\references\api-ui.md; ImGui draws the game's font, and letters beyond ASCII already show in group names)
standing: none

## Q5
question: What should the page's search box match?
suggested: The readable name or the key, either one
option: Only the readable name
why: Players type what they read on the page. A host who knows `legends set larder:meal-hour` still finds the setting by its key.
kiln-limit: no (checked: core\Settings.cs `Matches`)
standing: none

## Q6
question: How should the console's list (`legends set` with nothing after it) show a setting?
suggested: Key first, then the readable name in brackets: `larder:villagers-eat (Villagers eat): on`
option: Key only, as now
option: Readable name only
why: The key is what you type into `legends set`, so it has to stay visible; the name in brackets shows which line on the page it is.
kiln-limit: no (checked: core\LivingLegendsMod.cs `legends set`)
standing: none

## Q7
question: Should welcome steps that show settings under their text use the readable names too?
suggested: Yes, the same names as on the page
option: No, keep the keys there
why: Welcome steps draw their settings with the same code as the page, so using the names there costs nothing. Keeping keys there would need separate drawing code.
kiln-limit: no (checked: core\Welcome.cs, core\OptionsWindow.cs DrawSetting)
standing: none

## Q8
question: What version does the rebuilt core carry?
suggested: 1.4.0-test.1, replacing LivingLegends-1.4.0.zip in _staging; the release build afterwards is 1.4.0
option: 1.4.0 again, the same name as the old zip
why: 1.3.0 went through test.1 to test.8 before its release build. A new name means nobody can mistake the old 1.4.0 zip for the new one. The proof mod needs `>=1.3.0-test.7`, which 1.4.0-test.1 meets. A mod that asks for `>=1.4.0` would refuse a test build, but none does yet.
kiln-limit: no
standing: living-legends-project-rules (release versions are x.y.z and the zip is LivingLegends-x.y.z.zip; test builds have carried -test.N)

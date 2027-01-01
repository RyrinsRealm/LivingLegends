# Interview: Living Legends 1.4.0 Readable setting names

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-31 20:58 -05:00 · asked
question: How should a mod give a setting its readable name?
suggested: A .Shown("Villagers eat") call on the setting, built like .In(group), plus an optional labels list in legends.module.json that the validator checks
option: Only the .Shown(...) call, nothing in legends.module.json
option: An extra label argument on Switch, Choice, Number and TextList
why: It only adds to the API, so nothing already built breaks; an extra argument changes existing calls.
plan: Q1

### Q1 · 2026-12-31 21:00 -05:00 · answered
answer: A .Shown("Villagers eat") call on the setting, built like .In(group), plus an optional labels list in legends.module.json that the validator checks
by: Owner

### Q2 · 2026-12-31 21:00 -05:00 · asked
question: When a mod gives no readable name, should the page make one from the key?
suggested: Yes: dashes and underscores become spaces and the first letter is a capital; a name the mod gives always wins
option: No: show the key as it is until the mod gives a name
why: It decides whether Larder reads well in this test with no Larder update.
plan: Q2

### picks · 2026-12-31 21:02 -05:00
The owner said to use the lead's picks for the rest.

### Q2 · 2026-12-31 21:02 -05:00 · answered
answer: Yes: dashes and underscores become spaces and the first letter is a capital; a name the mod gives always wins
by: picks

### Q3 · 2026-12-31 21:02 -05:00 · asked
question: Which step of the held 1.4.0 test checks the readable names?
suggested: Steps J (server) and R (solo) grow: the groups-test stand-in gives its Meat settings names of its own ("Beef: days kept") and leaves the other groups to the automatic form; check both on the page and search "kept"
option: A new step with Larder 1.4.0-test.5 installed alongside
option: Both: the stand-in in J and R, plus a Larder step
why: The stand-in needs no Larder build and shows a given name and an automatic one in one look.
plan: Q3

### Q3 · 2026-12-31 21:02 -05:00 · answered
answer: Steps J (server) and R (solo) grow: the groups-test stand-in gives its Meat settings names of its own ("Beef: days kept") and leaves the other groups to the automatic form; check both on the page and search "kept"
by: picks

### Q4 · 2026-12-31 21:02 -05:00 · asked
question: What may a readable name hold?
suggested: 1 to 60 characters after trimming: letters, digits, spaces and ' & - , . ( ) : / %; no #. A bad name is refused when the mod registers, like a bad group name
option: Any text from 1 to 60 characters except #
option: The same rule, but a bad name falls back to the key with a kiln.log warning
why: # is ImGui's id marker; refusing at registration matches .In(group).
plan: Q4

### Q4 · 2026-12-31 21:02 -05:00 · answered
answer: 1 to 60 characters after trimming: letters, digits, spaces and ' & - , . ( ) : / %; no #. A bad name is refused when the mod registers, like a bad group name
by: picks

### Q5 · 2026-12-31 21:02 -05:00 · asked
question: What should the page's search box match?
suggested: The readable name or the key, either one
option: Only the readable name
why: Players type what they read; a host who knows the key still finds it.
plan: Q5

### Q5 · 2026-12-31 21:02 -05:00 · answered
answer: The readable name or the key, either one
by: picks

### Q6 · 2026-12-31 21:02 -05:00 · asked
question: How should the console's legends set list show a setting?
suggested: Key first, then the readable name in brackets: larder:villagers-eat (Villagers eat): on
option: Key only, as now
option: Readable name only
why: The key is what you type into legends set, so it stays visible.
plan: Q6

### Q6 · 2026-12-31 21:02 -05:00 · answered
answer: Key first, then the readable name in brackets: larder:villagers-eat (Villagers eat): on
by: picks

### Q7 · 2026-12-31 21:02 -05:00 · asked
question: Should welcome steps that show settings use the readable names too?
suggested: Yes, the same names as on the page
option: No, keep the keys there
why: Welcome steps draw settings with the same code as the page.
plan: Q7

### Q7 · 2026-12-31 21:02 -05:00 · answered
answer: Yes, the same names as on the page
by: picks

### Q8 · 2026-12-31 21:02 -05:00 · asked
question: What version does the rebuilt core carry?
suggested: 1.4.0-test.1, replacing LivingLegends-1.4.0.zip in _staging; the release build afterwards is 1.4.0
option: 1.4.0 again, the same name as the old zip
why: A new name means nobody mistakes the old 1.4.0 zip for the new one, as 1.3.0 went test.1 to test.8.
plan: Q8

### Q8 · 2026-12-31 21:02 -05:00 · answered
answer: 1.4.0-test.1, replacing LivingLegends-1.4.0.zip in _staging; the release build afterwards is 1.4.0
by: picks

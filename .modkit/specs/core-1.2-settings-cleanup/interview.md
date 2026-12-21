# Interview: Living Legends Core 1.2.0 Settings screen cleanup

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-20 23:12 -05:00 · asked
question: Kiln can't hide a setting from its Settings screen and still save it. Take the unwanted entries out of Kiln's settings, leaving a harmless Unknown key line in old files?
suggested: Limit the spec to that: unwanted entries come out of Kiln's settings, what core still needs moves somewhere Kiln doesn't list
option: Hold for Kiln: draft an ask for a hide-from-screen attribute
option: Drop the cleanup from 1.2
why: It decides whether the cleanup moves values off Kiln's config or waits on Kiln.
kiln-limit: yes
plan: Q1

### Q1 · 2026-12-20 23:34 -05:00 · answered
answer: Limit the spec to that: unwanted entries come out of Kiln's settings, what core still needs moves somewhere Kiln doesn't list
by: Owner

### Q2 · 2026-12-20 23:34 -05:00 · asked
question: The old PC Intensity and Pc value copied only exist for the one-time copy from 1.0.3 worlds. Retire that copy?
suggested: Retire it: both come off the screen; a world not opened since 1.0.3 starts at Normal, and the CHANGELOG says so
option: Keep the copy for 1.2, leave both on the screen with leave-this-alone descriptions
option: Keep the copy, move only Pc value copied into the world save
why: Hiding the old PC value means core can't read it, and hiding the copied flag alone would re-copy over a world's chosen step.
plan: Q2

### Q2 · 2026-12-20 23:34 -05:00 · answered
answer: Retire it: both come off the screen; a world not opened since 1.0.3 starts at Normal, and the CHANGELOG says so
by: Owner

### Q3 · 2026-12-20 23:34 -05:00 · asked
question: Where should the Test items switch live once it's off the screen?
suggested: In core's own small file in its Kiln data folder, which no screen lists; legends test items on|off saves it there
option: Its own Kiln settings file, which still shows under a Test caption
option: Leave it on the screen, described as test only
why: The switch is read at load, before any world, so it needs a saved home that isn't Kiln's settings.
plan: Q3

### Q3 · 2026-12-20 23:35 -05:00 · answered
answer: In core's own small file in its Kiln data folder, which no screen lists; legends test items on|off saves it there (owner picked: use your picks for the rest)
by: Owner

### picks · 2026-12-20 23:35 -05:00
The owner said to use the lead's picks for the rest.

### Q4 · 2026-12-20 23:35 -05:00 · asked
question: The world's shared Intensity drop-down on Kiln's screen still offers Off. Take Off out of it?
suggested: Yes: the world file saves the step through a Gentle/Normal/Harsh-only choice under the same key, so the screen offers those three. The names match, so every world file reads unchanged; an Off left in one reads Normal (with Kiln's warning in kiln.log). Code still sees LegendsWorldConfig.Intensity as an Intensity
option: Leave Off in the list: picking it already acts as Normal
why: The drop-down lists every name of the type it saves, and the public Intensity type must keep Off for mods built on contract 1.0.
plan: Q4

### Q4 · 2026-12-20 23:35 -05:00 · answered
answer: Yes: the world file saves the step through a Gentle/Normal/Harsh-only choice under the same key, so the screen offers those three. The names match, so every world file reads unchanged; an Off left in one reads Normal (with Kiln's warning in kiln.log). Code still sees LegendsWorldConfig.Intensity as an Intensity
by: picks

### Q5 · 2026-12-20 23:35 -05:00 · asked
question: If a player changes the shared Intensity, Lines or What's new on Kiln's screen, core isn't told: linked mods keep the old step until something else changes it. Should core react?
suggested: Yes: core listens for Kiln's change to its settings and acts as if the pick came from the Living Legends page (linked mods get IntensityChanged, kiln.log says what changed and from where). A world switch keeps its current handling
option: No: Kiln's screen changes take effect at the next start, and the spec says so
why: With Off gone from the screen, the shared Intensity becomes a choice players will actually make there, so it must work the same as the page.
plan: Q5

### Q5 · 2026-12-20 23:35 -05:00 · answered
answer: Yes: core listens for Kiln's change to its settings and acts as if the pick came from the Living Legends page (linked mods get IntensityChanged, kiln.log says what changed and from where). A world switch keeps its current handling
by: picks

### Q6 · 2026-12-20 23:35 -05:00 · asked
question: Lines and What's new are real player switches. Keep them on Kiln's screen too?
suggested: Keep them, with their descriptions rewritten for players, and the shared Intensity's too (How
option: Move them off too, so the Living Legends page is the only place (they lose [Synced], so a joined player's own value counts, not the server's)
why: Kiln's screen shows each [Comment] as the setting's explanation, so what stays needs player wording.
plan: Q6

### Q6 · 2026-12-20 23:35 -05:00 · answered
answer: Keep them, with their descriptions rewritten for players, and the shared Intensity's too (How
by: picks

### Q7 · 2026-12-20 23:35 -05:00 · asked
question: Which screens should the test check?
suggested: Three: the host's Insert > Settings > Living Legends in game, the Kiln launcher's settings editor with the game closed, and the dedicated server's settings in the launcher. The world's file shows only in game (no launcher snapshot)
option: Only the in-game screen of the host
option: In game on the host and on a joined client (the joined screen shows the server's locked values)
why: The launcher draws the main file from Kiln's snapshot, so a stale snapshot could still show the old entries there.
plan: Q7

### Q7 · 2026-12-20 23:35 -05:00 · answered
answer: Three: the host's Insert > Settings > Living Legends in game, the Kiln launcher's settings editor with the game closed, and the dedicated server's settings in the launcher. The world's file shows only in game (no launcher snapshot)
by: picks

### Q8 · 2026-12-20 23:35 -05:00 · asked
question: Should the test also prove an old world and an old settings file still load cleanly?
suggested: Yes: before the test, put a 1.1.0 settings file (testItems on, intensity Harsh) and a world file holding pcValueCopied and an Off step in place; after load, the world keeps its step (Off reads Normal), Unknown
option: Offline tests only
why: Never corrupt saves: this is the one change in 1.2 that touches what old files hold.
plan: Q8

### Q8 · 2026-12-20 23:35 -05:00 · answered
answer: Yes: before the test, put a 1.1.0 settings file (testItems on, intensity Harsh) and a world file holding pcValueCopied and an Off step in place; after load, the world keeps its step (Off reads Normal), Unknown
by: picks

# Interview: Living Legends core 1.1.0-test.2 stand-in on joined players and honest missing-mod text

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### picks · 2026-12-19 22:36 -05:00
The owner said to use the lead's picks for the rest.

### Q1 · 2026-12-19 22:36 -05:00 · asked
question: The Test Bundle only exists on the server, so a joined player sees "Missing mod item". How should the stand-in reach every side?
suggested: A test switch saved on each PC: `legends test items on` saves it in core's own settings on the PC it runs on (server, host or joined game, even while core is idle there) and answers that it takes effect at the next start; at the next start core registers the stand-in in its OnLoad, like a real add-on. `legends test items off` clears it for the next start. The lead turns it on on the server and on the joined game, and both restart.
option: Move the stand-in out of core into the test-only mod `legends-items-proof` (it registers in that mod's OnLoad on both sides) and drop `legends test items`
option: The server sets a flag that is sent to joiners ([Synced] or the world's settings), and the stand-in registers on a joined game at its next join (hold for a proof build: see kiln-limit)
option: Keep the command at run time and push the stand-in to joined games while they play (hold for a proof build: see kiln-limit)
why: It decides whether the fix is a saved setting read at load (the route the proof mod's items already passed on a joined game) or a new route Kiln hasn't shown working, and it changes `legends test items` and Rule 14.
plan: Q1

### Q1 · 2026-12-19 22:36 -05:00 · answered
answer: A test switch saved on each PC: `legends test items on` saves it in core's own settings on the PC it runs on (server, host or joined game, even while core is idle there) and answers that it takes effect at the next start; at the next start core registers the stand-in in its OnLoad, like a real add-on. `legends test items off` clears it for the next start. The lead turns it on on the server and on the joined game, and both restart.
by: picks

### Q2 · 2026-12-19 22:36 -05:00 · asked
question: Kiln loses a turned-off mod's chest stacks and its placed things on a self-hosted world. What should core's CHANGELOG, README and the mod-maker docs say?
suggested: Say it plainly. CHANGELOG line 21 becomes: stacks in your bag wait as "[Missing: ...]" and come back with the mod; on a world you host yourself, stacks in chests and placed things (a bed) of a mod you turn off are lost for good, so keep a Living mod installed while its things are in chests or placed; this is a Kiln limit and has been reported. `integration\CONTRACT.md` (line 134) and `integration\module-template.md` get the same warning for mod makers, naming chests and placed blocks.
option: Only the mod-maker docs warn; the CHANGELOG just drops the "never lost" promise without explaining
option: Also tell mod makers to keep their items out of chests (for example, not storable) until Kiln fixes it
why: The current line 21 promises something the test showed false, and Lethargy's tent and bedroll and Larder's spoiled food in chests are exactly what would be lost.
kiln-limit: yes
plan: Q2

### Q2 · 2026-12-19 22:36 -05:00 · answered
answer: Say it plainly. CHANGELOG line 21 becomes: stacks in your bag wait as "[Missing: ...]" and come back with the mod; on a world you host yourself, stacks in chests and placed things (a bed) of a mod you turn off are lost for good, so keep a Living mod installed while its things are in chests or placed; this is a Kiln limit and has been reported. `integration\CONTRACT.md` (line 134) and `integration\module-template.md` get the same warning for mod makers, naming chests and placed blocks.
by: picks

### Q3 · 2026-12-19 22:36 -05:00 · asked
question: Should core also do something itself when a Living mod with items is missing, such as a warning on the Living Legends page and in kiln.log naming the mod?
suggested: No, docs only for now. By the time core could warn, the world has already loaded the save and the chest stacks are gone, so a warning can't save them; Kiln already logs `missing content:` with every missing item.
option: Yes: at world ready core reads Kiln's placeholder list and shows "Missing: <mod> (N items). Bag stacks are kept; chest stacks and placed things may be lost" on the page and in kiln.log (hold for a proof build: see kiln-limit)
why: A warning adds a code path, offline tests and in-game steps, but it would tell a player why a chest is empty.
kiln-limit: yes
plan: Q3

### Q3 · 2026-12-19 22:36 -05:00 · answered
answer: No, docs only for now. By the time core could warn, the world has already loaded the save and the chest stacks are gone, so a warning can't save them; Kiln already logs `missing content:` with every missing item.
by: picks

### Q4 · 2026-12-19 22:36 -05:00 · asked
question: Core 1.1.0's spec says it isn't released until steps H to K pass, and J and K failed because of Kiln. What happens to the release now?
suggested: Release 1.1.0 with the limit stated (Q2) once 1.1.0-test.2 passes. J and K stay on the next sheet as Kiln-limit checks: PASS is the bag stacks kept and back, and the lead notes what the chest and the bed did, so a Kiln fix shows the day it lands. Rule 12 of the 1.1 spec changes to say so.
option: Hold 1.1.0 (and Larder 1.3.1 with it) until Kiln keeps chest stacks and placed things
option: Release, and drop J and K from the sheet
why: Larder 1.3.1 releases with core, and Lethargy's kit waits on core. Larder 1.3's spoiled items are already registered by Larder itself, so moving them to core doesn't make the chest loss worse than it is today.
kiln-limit: yes
plan: Q4

### Q4 · 2026-12-19 22:36 -05:00 · answered
answer: Release 1.1.0 with the limit stated (Q2) once 1.1.0-test.2 passes. J and K stay on the next sheet as Kiln-limit checks: PASS is the bag stacks kept and back, and the lead notes what the chest and the bed did, so a Kiln fix shows the day it lands. Rule 12 of the 1.1 spec changes to say so.
by: picks

### Q5 · 2026-12-19 22:36 -05:00 · asked
question: Kiln's notes say dedicated servers keep a missing mod's carried stacks; nobody has tried chests or a placed bed there. Should the next sheet also run J and K on the dedicated server?
suggested: Yes, once: with the proof mod taken out of the server's `kiln\mods` only, check the chest, the bag and the placed bed after a server restart, then put it back. The answer decides whether the CHANGELOG says "on a world you host yourself" or "on any world".
option: No, self-hosted only; the CHANGELOG warns for every world to be safe
why: Most players of the Living mods on a server would lose nothing if servers keep chests, and the Kiln ask is sharper if it says where it happens.
kiln-limit: yes
plan: Q5

### Q5 · 2026-12-19 22:36 -05:00 · answered
answer: Yes, once: with the proof mod taken out of the server's `kiln\mods` only, check the chest, the bag and the placed bed after a server restart, then put it back. The answer decides whether the CHANGELOG says "on a world you host yourself" or "on any world".
by: picks

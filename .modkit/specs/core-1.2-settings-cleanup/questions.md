# Question plan: Living Legends core 1.2.0 Settings screen cleanup

Thread core-1.2-settings-cleanup. Written by the spec interviewer, 2026-12-21. Ask in this order.
Asked for (Marshall, via the Publisher, for core 1.2.0): Kiln's own Settings > Living Legends screen shows things players shouldn't see: a "Test items" switch, "Pc value copied", and the old Intensity with Off in its choices ("the intensity from before core 1.0.4"). Clean that screen up.
Code read: core\LegendsConfig.cs (LegendsConfig: Intensity [Synced] default Off, Lines [Synced], WhatsNew [Synced], TestItems not synced; LegendsWorldConfig: Intensity [Synced] default Normal, PcValueCopied, CopyFromPc), core\LivingLegendsMod.cs (OnLoad registers both, reads TestItems at load; CopyPcIntensity at world load; no `Changed` handler on either config), core\IntensityLinks.cs (a saved Off reads as Normal; IntensityChanged only fires from core's own pick), core\Settings.cs (public enum Intensity Off, Gentle, Normal, Harsh is contract API and keeps Off).
Earlier tests that pin names and types (must keep passing, can't be weakened): CoreTests (LegendsConfig.Intensity of type Intensity, default Off; no bool starts on), Core102Tests (WhatsNew bool, [Synced], off), Core104Tests (LegendsWorldConfig.Intensity is an Intensity, default Normal; PcValueCopied; CopyFromPc copies once, Off becomes Normal), Core110FixTests (TestItems bool, not [Synced], has [Comment]; the `legends test items` command body contains `TestItemsSwitch(`, `Save()` and `LastWriteError`; OnLoad reads TestItems after ConnectItems). None of them forbids [ConfigIgnore] or [ConfigKey].
Kiln docs checked (local copy Kiln 0.2.0-dev.33.4, mod API 0.2.62, the SDK core builds on):
- `_toolchain\docs\repo-docs\modding\game-look-ui.md` "Your settings" (lines 720-743): "Every typed config of your mod becomes a form on your mod's page in Settings ... Nothing to write"; a mod with several configs gets a caption per file; a bool is a switch, an enum a drop-down of every name. `repo-docs\ui.md` 2017-2060: the page is "generated from its config schema (ConfigScreens.cs)". The owner's screen shows "Pc value copied", so the per-world file is on it too.
- `repo-docs\config.md` 36-39 and `references\api-index\Api-1.md` 309: the attributes are [Comment], [Range], [RequiresRestart], [Synced], [Personal], [ConfigKey], [ConfigIgnore]. [ConfigIgnore] is "Not part of the config file": not saved, not read, not in the schema. [Personal] (110-145) is a hint for admins only. No attribute hides an entry from the form while still saving it, and an enum's drop-down cannot leave out one of its names.
- `repo-docs\config.md` 150-155 "The file": Kiln keeps unknown keys, marked "Unknown key", so an old file's line stays after the entry goes. `ConfigFile.Get(path)` reads running values only, so no Kiln call reads such a line back.
- `repo-docs\config.md` 157-160 and `modding\lifecycle.md` 190-225: the launcher edits the main file offline from `.schema\living-legends.json`; a per-world file has no snapshot, so the launcher never lists it.
- Stores Kiln does not list: `ModContext.DataDirectory` (`Api-3.md` 229, `kiln/data/<mod id>`, per PC or server) and `WorldData` (Saves.md 565, in the world's save; core already keeps LegendState there).
- `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md`: nothing on hiding settings; row 137 (settings windows that save) and 138 (per-world settings) only.
Standing answers: living-intensity-per-mod (shipped 1.0.4: Off is gone from the intensity drop-downs, Gentle/Normal/Harsh per mod) fits Q4. core-1-2-settings-cleanup (values must stay saved; [ConfigIgnore] would stop saving them) and living-legends-project-rules (when blocked, no workarounds) shape Q1's options, they don't answer it.
Settled and not asked: this goes in 1.2.0 as 1.2.0-test.2, after the beds/props test, with a CHANGELOG entry (memory core-1-2-settings-cleanup); the locked beds/props spec is not touched; the `legends test items on|off` command stays as it is; contract and public API do not change (Intensity keeps Off); nothing here needs game time, so no skip command.

## Q1
question: Kiln has no way to hide a setting from its Settings screen and still save it. Taking an entry off the screen means taking it out of Kiln's settings file, and an old file keeps its line, marked "Unknown key", which Kiln won't let core read back. Go ahead on those terms?
suggested: Limit the spec to that: each unwanted entry comes out of Kiln's settings ([ConfigIgnore]); what core still needs moves somewhere Kiln doesn't list (Q2, Q3); old files keep a harmless "Unknown key" line. Both go under Known Kiln limits
option: Hold for Kiln: keep the screen as it is and draft an ask to Kiln's developer for a hide-from-screen attribute (the draft waits for your OK)
option: Drop the cleanup from 1.2
why: It decides whether every later question is about moving values off Kiln's config, or the cleanup waits on Kiln.
kiln-limit: yes (checked: config.md 36-39 and 150-155, Api-1.md 309 ConfigIgnore "Not part of the config file", game-look-ui.md 720-743 "Every typed config becomes a form", Kiln 0.2.0-dev.33.4; no hide attribute, no read of an unknown key)
standing: none

## Q2
question: The old PC Intensity and "Pc value copied" only exist for the one-time copy from 1.0.3 worlds. Retire that copy?
suggested: Retire it: both come off the screen. Every world opened on 1.0.4 or later keeps the step already in its own file. A world not opened since 1.0.3 starts at Normal, like a new world, and the CHANGELOG says so. LegendsConfig.Intensity, PcValueCopied and CopyFromPc stay in the code so old tests and old files still load
option: Keep the copy for 1.2 and leave both on the screen with descriptions saying "Kiln's bookkeeping, leave this alone"; retire it in a later core
option: Keep the copy and move only "Pc value copied" into the world's save (WorldData): an old world's true is lost with it, so those worlds would copy the PC value a second time and lose the step they chose
why: Hiding the old PC value means core can no longer read it, and hiding the copied flag alone would re-copy over a world's chosen step, so the two go together or stay together.
kiln-limit: no (checked: config.md 150-155, a [ConfigIgnore] entry is not read; IntensityLinks already reads Off as Normal; WorldData Saves.md 565)
standing: none

## Q3
question: Where should the "Test items" switch live once it's off the screen?
suggested: In core's own small file in its Kiln data folder (kiln/data/living-legends, per PC or server), which Kiln's screen and the launcher don't list. `legends test items on|off` saves it there and reports a failed write as now; the stand-in still registers at the next start. An "on" left in an old settings file is not carried over: turn it on again with the command
option: Its own Kiln settings file (living-legends-test.json): easier, but Kiln lists every config file, so it still shows on the screen under a "Test" caption
option: Leave it on the screen, described as test only
why: The switch must survive a restart (it's read at load, before any world), so it needs a saved home that isn't Kiln's settings.
kiln-limit: no (checked: Api-3.md 229 ModContext.DataDirectory "Per-mod persistent directory (kiln/data/<id>), created on first use"; game-look-ui.md 722-727, one caption per config file)
standing: none

## Q4
question: The world's shared Intensity drop-down on Kiln's screen still offers Off. Take Off out of it?
suggested: Yes: the world file saves the step through a Gentle/Normal/Harsh-only choice under the same key, so the screen offers those three. The names match, so every world file reads unchanged; an Off left in one reads Normal (with Kiln's warning in kiln.log). Code still sees LegendsWorldConfig.Intensity as an Intensity
option: Leave Off in the list: picking it already acts as Normal
why: The drop-down lists every name of the type it saves, and the public Intensity type must keep Off for mods built on contract 1.0.
kiln-limit: no (checked: config.md 36-39 [ConfigKey] and [ConfigIgnore], enums written by name, 150-155 an unusable value is replaced by the default with a warning; first use of these two attributes in our mods, so the in-game steps check it)
standing: living-intensity-per-mod (1.0.4 took Off out of the intensity drop-downs)

## Q5
question: If a player changes the shared Intensity, Lines or What's new on Kiln's screen, core isn't told: linked mods keep the old step until something else changes it. Should core react?
suggested: Yes: core listens for Kiln's change to its settings and acts as if the pick came from the Living Legends page (linked mods get IntensityChanged, kiln.log says what changed and from where). A world switch keeps its current handling
option: No: Kiln's screen changes take effect at the next start, and the spec says so
why: With Off gone from the screen, the shared Intensity becomes a choice players will actually make there, so it must work the same as the page.
kiln-limit: no (checked: config.md "Declaring", `Changed` raised for a file edit or `Set`; game-look-ui.md 735 "A change applies as it is made"; lifecycle.md 213, ConfigChangeSource.World on a world switch)
standing: none

## Q6
question: Lines and What's new are real player switches. Keep them on Kiln's screen too?
suggested: Keep them, with their descriptions rewritten for players, and the shared Intensity's too ("How hard the Living mods push in this world when set to Linked: Gentle, Normal or Harsh."). Moving them off would also lose the server's synced value for joined players
option: Move them off too, so the Living Legends page is the only place (they lose [Synced], so a joined player's own value counts, not the server's)
why: Kiln's screen shows each [Comment] as the setting's explanation, so what stays needs player wording.
kiln-limit: no (checked: game-look-ui.md 729-730 "Write it for players"; sync.md 270 server values shown locked)
standing: none

## Q7
question: Which screens should the test check?
suggested: Three: the host's Insert > Settings > Living Legends in game, the Kiln launcher's settings editor with the game closed, and the dedicated server's settings in the launcher. The world's file shows only in game (no launcher snapshot)
option: Only the in-game screen of the host
option: In game on the host and on a joined client (the joined screen shows the server's locked values)
why: The launcher draws the main file from Kiln's snapshot, so a stale snapshot could still show the old entries there.
kiln-limit: no (checked: config.md 157-160 offline schema snapshots; lifecycle.md 222, no snapshot for a per-world file)
standing: none

## Q8
question: Should the test also prove an old world and an old settings file still load cleanly?
suggested: Yes: before the test, put a 1.1.0 settings file (testItems on, intensity Harsh) and a world file holding pcValueCopied and an Off step in place; after load, the world keeps its step (Off reads Normal), "Unknown key" lines appear in the files and nothing else changes, and kiln.log has no error from Living Legends. Offline tests cover the same with sample files
option: Offline tests only
why: Never corrupt saves: this is the one change in 1.2 that touches what old files hold.
kiln-limit: no (checked: config.md 150-155, unknown keys kept and marked, bad values replaced with a warning, file rewritten only when that changes it)
standing: none

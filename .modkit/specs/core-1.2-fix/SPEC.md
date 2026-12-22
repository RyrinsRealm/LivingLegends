# Living Legends core 1.2.0-test.3 bedroll keeps the night

## What it is
A fix build for the two steps core 1.2.0-test.2 failed. Step F: you slept on the proof bedroll, a bed that says it doesn't skip the night, and morning came anyway. Kiln's `SkipsNight = false` only stops Kiln's own jump to 06:00, while the game's sleep still speeds the clock up (server log: `legends test time 22:00` at 22:33:55, and by 22:35:57 the clock read 6.87 h with no Kiln time line between). Now core holds the clock at normal speed while anyone sleeps on such a bed and lets go when nobody does. Step E: your head lay at the foot of the bedroll. The proof mod's spot for lying down turns round (Facing 180 to 0). It ships as core 1.2.0-test.3, the same 1.2.0 release, with `legends-items-proof` 0.2.0-test.7.

## Rules
1. Treated as a proof (Q1): holding the clock against the game's sleep is in Kiln's docs but nobody has tried it in a game. Step B of this test is the proof. If B fails again, `SkipsNight = false` and the hold come out of 1.2.0 before release, on a card to the owner, and every other bed keeps working as it does now.
2. Shape, all internal to core (namespace `LivingLegends`, not `LivingLegends.Api`, so nothing reaches `integration\api-surface.json`):
   - `enum ClockAction { None, Hold, Release, LeaveAlone }`.
   - `internal sealed class NightKeeper` (core\NightKeeper.cs) with a constructor that takes nothing and these members:
     - `(ClockAction Action, string? Line) Step(IReadOnlyList<(string Player, double X, double Y, double Z)> sleepers, IReadOnlyList<(uint ItemId, string Template, double X, double Y, double Z)> props, IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)> beds, double? heldSpeed)`: what to do this second, and the line to log once the action has worked (null: no line).
     - `void SpeedChanged(string by, double? after)`: what Kiln's `TimeSpeedChangedEvent` said.
     - `void HoldFailed()`: the hold Step asked for didn't happen (SetSpeed threw).
     - `string ClockLine(double hours, double speed, double? heldSpeed, sleepers, props, beds)`: the answer of `legends test clock` (rule 9).
   - `ItemPipeline.BedsById()` (internal, not public): every registered bed, by its Kiln id (`ItemRecord.Id`, the id `PlacedProp.ItemId` gives back), as (`"<mod>:<name>"`, `SkipsNight ?? true`). Refused and waiting beds and every prop are left out.
3. Which bed a sleeper is on (Q4): the props in a box 2 m each way around the sleeper's position (4 m across, 4 m high; a prop exactly 2 m off on an axis counts) are looked at, and the nearest bed among them decides, by straight-line distance to the sleeper. A prop is a bed when `beds` holds its ItemId (a Living mod's bed) or its template name holds `_Bed_` (a game bed, as `Prop_Decoration_Comfort1_T0_Bed_Cot`). Anything else (a chest, a table) is never the bed. No bed in the box: "no bed".
4. When core holds the clock (Q2): when at least one sleeper's bed is a Living mod's bed with `SkipsNight` false, the clock is wanted held, for everyone in the world, whoever else sleeps where. The first such sleeper in the list is the one the hold line names. Asleep in the day counts too: the hold is speed 1, the game's normal speed. Core finds sleepers with `Player.IsSleeping`; someone awake is not a sleeper, even standing on the bed.
5. What Step answers:
   - Core doesn't hold, the clock isn't held (`heldSpeed` null), and it is wanted: `Hold`, line `time: holding the clock at normal speed (<player> asleep on <mod>:<bed>)`. Core counts itself the holder from then on.
   - Core holds and it is still wanted: `None`, no line (the hold line is never repeated).
   - Core holds and nobody is on a no-skip bed: `Release`, line `time: released the clock (nobody asleep on a no-skip bed)`.
   - Nothing wanted and core holds nothing: `None`, no line.
   - `HoldFailed()` puts core back to holding nothing, so the next second tries again and nothing is ever released for it.
6. Another mod's hold (Q3): `SpeedChanged` with `by` other than `living-legends` makes that mod the holder (`after` null: nobody holds), and if core held the clock, core's hold is gone. Core's own `living-legends` events change nothing. A `heldSpeed` that isn't 1 while core thinks it holds, or null, also means core's hold is gone. While the clock is held by someone else and it is wanted, Step answers `LeaveAlone` with the line `time: left the clock alone, <holder> holds it at <speed>` once per hold (again only after that hold has ended), then `None`. `<holder>` is the last mod named by an event (`kiln` for Kiln's own `/creative cycle`), or `another mod` when no event named one. Core never takes another mod's hold over, never sets it back and never releases a hold that isn't its own. When the other mod lets go while someone still sleeps on a no-skip bed, the next Step holds.
7. Speeds and times in lines: invariant culture, at most two decimals with no trailing zeros (`1`, `4`, `2.5`, `12.5`); a time is `HH:mm` with the minutes cut, not rounded (6.87 h is `06:52`, 23.999 h is `23:59`).
8. In the game (host or dedicated server, only where the world runs, so never on a joined game): a new `void HoldTheNight()` on LivingLegendsMod, called from the once-a-second block of `OnPre` (`Ready && Crossed(StepsPerSecond)`). It:
   - does nothing, logging once `time: can't hold the clock on this build (time.speed); a bed that doesn't skip the night still speeds up while you sleep` with Log.Warn, when `Time.CanSetSpeed` is false or `Time.Ready` isn't;
   - reads every in-game player with `IsSleeping` and a position (`PosOf`), and for each one `Build.Props(min, max)` of their box (rule 3), and reads `Time.HeldSpeed` and `ItemPipeline.BedsById()`;
   - calls `keeper.Step(...)`, then for `Hold` calls `Time.SetSpeed(1)`, for `Release` `Time.SetSpeed(null)`, and logs the line with Log.Info after the call worked. When `SetSpeed` throws (KilnUnavailableException, InvalidOperationException, ArgumentException), it calls `keeper.HoldFailed()` (for a Hold) and warns once `time: could not hold the clock: <message>`. A `LeaveAlone` line is logged as it comes. Nothing it does throws out of the tick.
   - A `[Subscribe] void ...(TimeSpeedChangedEvent e)` passes `e.By` and `e.After` to `keeper.SpeedChanged(...)`. The keeper is made new when the world starts (Kiln's hold ends with the world).
9. One test command, no switch (Q5): there is no Options switch and no config entry for this. It is a fix of a field a mod already chose, so it works wherever such a bed is placed. New Admin command `legends test clock` (description says it reads the clock): read only, it never sets the time or the speed. It answers and logs (Log.Info) `keeper.ClockLine(...)` of `Time.State` (`Hours`, `TimeScale`), `Time.HeldSpeed` and the sleepers and props found as in rule 8: `clock: <HH:mm> speed <s> held <s|none> by <holder|game>; <player> asleep on <mod>:<bed>` (a game bed reads `asleep on a game bed`, none `asleep on no bed`), one `; `-part per sleeper, `; nobody asleep` when nobody sleeps (Q6). Example: `clock: 22:05 speed 1 held 1 by living-legends; Marshall asleep on legends-items-proof:proof-bedroll`. While core holds, the holder reads `living-legends`. `legends test time 22:00` already sets the hour.
10. Proof mod (settled, E): in `proof\LegendsItemsProof\LegendsItemsProofMod.cs` the proof bedroll's `Lies = new SpotSpec { X = 0, Y = 0.15, Z = 0, Facing = 180 }` becomes `Facing = 0`, and the proof's `<Version>` is `0.2.0-test.7`. Its 0.2.0-test.5 and test.6 work (Lethargy's bag and tent models, icons, `blocks` folder, cook files) sits on PR 81's branch `claude/test-core-1-2`, not on main: the build brings that branch's proof changes onto its own branch first, then makes this change on top. Core itself doesn't change for E.
11. Version and docs (settled): `<Version>1.2.0-test.3</Version>`; contract stays 1.4, `Legends.Has` and What's new 1.2.0 don't change, and nothing is added to `integration\api-surface.json`. `CHANGELOG.md` [Unreleased] gets a line for players: a bed that doesn't skip the night, like a bedroll, now keeps the night going at its normal speed while you sleep on it, where before the game still sped it up, and `legends test clock` shows the clock's time, speed and who holds it. `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` gets the row `| \`legends test clock\` (Admin) | ...` after `legends test time`, with what it answers (`clock: <HH:mm> speed <s> held <s|none> by <mod|game>; <player> asleep on <mod>:<bed>|a game bed|no bed`, or `nobody asleep`), that it is read only, and the three `time:` lines core logs (house rule). `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` gets a row in the core 1.2 table, on one line: Kiln's `SkipsNight` false stops only Kiln's jump to 06:00, not the game's own sleep speed-up (core 1.2.0-test.2 step F, Kiln 0.2.0-dev.33.22), so world-blocks.md's "the game's beds are no spawn point and skip no night" is wrong; holding the clock with `Time.SetSpeed(1)` is untried until 1.2.0-test.3 step B.
12. Older tests keep passing: two locked version pins move on with this build and say so, nothing else in them changes. `Core120SettingsTests.VersionAndDocsSayWhatChanged` now checks the version starts with `1.2.0` (it pinned `1.2.0-test.2`), and `Core120Tests.ProofModHasBedrollTentAndCampfire` checks the proof's version is a `0.2.0-test.N` (it pinned test.1, and PR 81's branch already moved it to test.6). When the build brings that branch in, this spec's line wins.

## Known Kiln limits
Checked against the Kiln 0.2.0-dev.33.4 docs (mod API 0.2.62; the game runs 0.2.0-dev.33.19 to 33.22): `references\api-index\Time.md` (SetSpeed, HeldSpeed, CanSetSpeed, DayTimeState.TimeScale, TimeSpeedChangedEvent), `repo-docs\services\time.md` 41-56 and 130-145, `repo-docs\services\worldstate.md` 51-60, `repo-docs\services\caps.md` 327, `api-index\Build.md` 134-135 and 500-506, `api-index\Players-1.md` 149 and 160, `repo-docs\modding\world-blocks.md` 261.
- Holding the clock against the game's sleep is untried (Q1): time.md says a held speed refuses the sleep system's faster clock, but no mod of ours has done it with a player asleep. The owner chose to hold it for this test: step B is the proof; if it fails, SkipsNight false leaves 1.2.0 on a card.
- Kiln's `SkipsNight` false doesn't stop the game's own sleep speed-up (test.2 step F), and Kiln's doc that the game's beds skip no night is wrong. Goes in MODDING-LIMITS (rule 11).
- Kiln posts no "slept in this bed" event and `PlacedProp` has no "is a bed" field, so core finds the bed by where the sleeper lies (rule 3) and knows a game bed by its template name. Two beds closer together than the sleeper's distance to their own can be mixed up; nearest wins.
- One held speed for the whole world (Q2): a mix of sleepers can't keep the night for some and not others.
- A Gate-built mod's pin of `WorldState.TimeScale` lies above SetSpeed's hold (time.md 130-145, worldstate.md 58): core can't beat it, and doesn't try (Q3).
- `time.speed` can be missing on a build or before the world's clock is there (caps.md 327): core then holds nothing and logs it once (rule 8).

## Out of scope
- Walk-in tent colliders and Living Lethargy's camp pack swap (core 1.3.0).
- Any Options switch for this fix (Q5), and changing how `SpawnPoint`, Kiln's own jump to 06:00 or game beds behave.
- Keeping the night for some sleepers and not others; taking over or restoring another mod's held speed (Q2, Q3).
- Changes to the contract, `api-surface.json` or What's new.
- A two-player in-game test of mixed sleepers: with one player on the server, the mix is covered by the offline test OneNoSkipSleeperKeepsTheNightForAll.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- SleeperOnNoSkipBedHoldsTheClock: a sleeper on the bedroll gets Hold with the hold line, once; a bed core never registered is no reason to hold
- ClockIsReleasedWhenNobodySleepsOnANoSkipBed: Release with its line when the sleeper gets up, then nothing; a hold Kiln refused is tried again and never released
- OneNoSkipSleeperKeepsTheNightForAll: one sleeper on the bedroll and one on a cot hold the clock, naming the bedroll's sleeper; two on skip beds don't
- NearestBedInTheTwoMetreBoxDecides: the nearest bed in the 2 m box decides, a chest never counts, 1.9 m in counts, 2.5 m out on any axis doesn't
- AnotherModsHoldIsLeftAlone: another mod's or Kiln's hold is left alone with one line per hold, `another mod` when nobody was named, and core holds once it lets go
- AnotherModTakingTheClockEndsCoresHold: when another mod takes the clock or it is let go under core, core counts its hold gone and never releases it
- ClockLineSaysTimeSpeedHolderAndSleepers: the `legends test clock` line for nobody asleep, core's hold, the game's sleep speed-up (06:52 speed 12.5) and another mod's hold
- ClockCommandIsAdminAndReadOnly: `legends test clock` is Admin, answers ClockLine, logs it and never sets the time or speed
- CoreHoldsTheClockFromTheWorldTick: HoldTheNight runs from OnPre, checks CanSetSpeed, holds with SetSpeed(1), releases with SetSpeed(null), calls HoldFailed; a TimeSpeedChangedEvent handler feeds SpeedChanged; no config switch
- BedsByIdLinksPlacedBedsToTheirSpecs: BedsById holds the two registered beds by id with their SkipsNight, not the refused bed or the prop, and isn't public
- ProofBedrollLiesHeadOnPillow: the proof is 0.2.0-test.7 and its bedroll's Lies Facing is 0
- Test3VersionAndDocsSayWhatChanged: version 1.2.0-test.3, contract 1.4, api-surface.json unchanged, CHANGELOG [Unreleased], the KILN-COMMANDS row and the MODDING-LIMITS row

### In game
- Load (server and PC): kiln.log shows living-legends 1.2.0-test.3 and legends-items-proof 0.2.0-test.7 loaded, Faults 0, no ERROR from living-legends, and no `time: can't hold the clock` line.
- `legends contract` answers `contract: 1.4; items: yes; props: yes`.
- On the bedroll at 22:00: `legends test clock` answers and logs `clock: 22:MM speed 1 held 1 by living-legends; <your character> asleep on legends-items-proof:proof-bedroll`, kiln.log has `time: holding the clock at normal speed (<your character> asleep on legends-items-proof:proof-bedroll)` once, and no `blocks: all 1 player(s) sleep at ...: morning comes` line.
- After getting up: kiln.log has `time: released the clock (nobody asleep on a no-skip bed)`, and `legends test clock` answers `... held none by game; nobody asleep`.
- On the cot at 22:00: kiln.log has `blocks: all 1 player(s) sleep at <HH:mm>: morning comes (06:00)` and no `time: holding` line.

### Your steps
Before the steps, the lead installs core 1.2.0-test.3 and legends-items-proof 0.2.0-test.7 on the dedicated server and your PC, starts the server and fires `legends contract` (PASS: `contract: 1.4; items: yes; props: yes`). The lead types every command.

Part 1, on the dedicated server.
A. Head on the pillow (re-run of test.2 E). <lead> fires this: `legends items give legends-items-proof:proof-bedroll 1 <your character>`; you place the bedroll in your base and lie on it. PASS: you lie along the bag with your head at the raised pillow end, not at the foot, not floating, not across. Screenshot.
B. The bedroll keeps the night (re-run of test.2 F). <lead> fires this: `legends test time 22:00`; you lie down on the bedroll and stay asleep; about 10 s later the lead fires `legends test clock`, and 30 s after that `legends test clock` again. PASS: both answers read `held 1 by living-legends; <your character> asleep on legends-items-proof:proof-bedroll` with `speed 1`, the second still before 23:00, no fade to morning, and kiln.log has the `time: holding the clock at normal speed` line once.
C. Getting up lets go. You get up off the bedroll; then <lead> fires this: `legends test clock`. PASS: it answers `held none by game; nobody asleep`, and kiln.log has `time: released the clock (nobody asleep on a no-skip bed)`.
D. The cot still skips (re-run of test.2 G). <lead> fires this: `legends items give legends-items-proof:proof-bed 1 <your character>`, then `legends test time 22:00`; you place the cot and sleep in it. PASS: it looks like the cot and morning comes within a few seconds; kiln.log has `blocks: all 1 player(s) sleep at ...: morning comes (06:00)` and no new `time: holding` line.

Part 2, solo in your own world on your PC.
E. Solo host keeps the night too. <lead> fires this: `legends items give legends-items-proof:proof-bedroll 1`, then `legends test time 22:00`; you place the bedroll, lie on it, and 10 s later the lead fires `legends test clock`; you get up and the lead fires `legends test clock` again. PASS: head on the pillow; the first answer reads `speed 1 held 1 by living-legends; <your character> asleep on legends-items-proof:proof-bedroll` and it stays night; the second reads `held none by game; nobody asleep`, with the hold and release lines in kiln.log.

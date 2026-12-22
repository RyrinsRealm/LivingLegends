# Question plan: Living Legends core 1.2.0-test.3 bedroll keeps the night

Thread core-1.2-fix. Written by the spec interviewer, 2026-12-22. A fix build: 6 questions. Ask in this order.
Asked for (Marshall, 2026-12-22): fix the two failures of the core 1.2.0-test.2 in-game test, steps E and F (earlier spec `.modkit\specs\core-1.2-beds-props\SPEC.md`, rule 1 SkipsNight, rule 7 Lies, steps E and F).
Kiln docs checked (local copy Kiln 0.2.0-dev.33.4, mod API 0.2.62; the game runs 0.2.0-dev.33.19 to 33.22): `_toolchain\docs\references\api-index\Time.md` (DayTimeState.TimeScale "the game raises it while players sleep at night"; Time.SetSpeed, HeldSpeed, CanSetSpeed; TimeSpeedChangedEvent Before/After/By), `repo-docs\services\time.md` lines 41-56 ("While Kiln holds a speed, the game's own speed change (its sleep system asks for a faster clock while players sleep, and for 1 again after) is refused"; the hold is session state, ends when the world closes; changes are tick-thread only) and 130-145 (a Gate pin of `WorldState.TimeScale` lies above SetSpeed's hold), `repo-docs\services\worldstate.md` 51-60 (two stacks: a Gate pin above the old hold), `repo-docs\modding\registries\worldState.md` line 13, `repo-docs\services\caps.md` 327 (`time.speed` pending until the world's clock is there; SetSpeed throws then), `api-index\Players-1.md` 149 and 160 (Player.IsSleeping, Player.Position as of the last step), `api-index\Build.md` 134-137 and 500-506 (Build.Props box, nearest to its centre first; PlacedProp.ItemId), `api-index\Blocks-world-1.md` 119-122 and `repo-docs\modding\world-blocks.md` 261 (Kiln's SkipsNight brings the morning only when every player sleeps in a bed that says so; Kiln says the game's own beds skip no night, which test.2 step F disproved). No sleep or "slept in which bed" event exists in the docs, so the bed has to be found by position. `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md`: no row on the clock's speed or sleep; rows 279, 284, 287-300 (core 1.2 limits) read.
Code read: no Living mod calls Time.SetSpeed, SetCycle or HeldSpeed today (grep of every `C:\Dev\Enshrouded\Living*` .cs file), so the only other holders are other people's mods and Kiln's own `/creative cycle`. `legends test time 22:00` exists (KILN-COMMANDS.md line 184).
Not found: `.modkit\tests\1.2.0-test.2\RESULTS.md` and its `evidence\kiln-2.log` are not in `C:\Dev\Enshrouded\LivingLegends` (nor any worktree under `C:\Dev\Enshrouded\_worktrees`); this plan uses the F cause as Marshall settled it below.
Standing answers: build-start-pushes-main (settled here: the build may push the spec commit to main), living-legends-project-rules (tests: agent types every command, server first; release rules), core-1-3-tent-and-camp-pack (tent colliders and camp pack swap go to 1.3.0). None answers a question below.
Settled and not asked (Marshall, 2026-12-22):
- F cause: Kiln's BedBlock.SkipsNight only turns off Kiln's own jump to 06:00; the game's own sleep raises the clock's TimeScale while players sleep at night. Fix: on the host or server, while a player is asleep (Player.IsSleeping, Position) on a core-registered bed whose BedSpec has SkipsNight false (found with Build.Props in a box around the player, PlacedProp.ItemId matched to the bed's registered id), core holds the clock with Time.SetSpeed(1); when nobody is, core releases it with SetSpeed(null), only if core is the one holding it.
- E: the proof mod only, `proof\LegendsItemsProof\LegendsItemsProofMod.cs` Lies Facing 180 to 0, proof 0.2.0-test.7. Not core.
- Walk-in tent colliders and Lethargy's camp pack swap: core 1.3.0, out of scope.
- Version 1.2.0-test.3, contract stays 1.4, nothing added to `integration\api-surface.json`.

## Q1
question: Holding the clock at normal speed against the game's sleep is in Kiln's docs but no mod of ours has done it in a game. How should the spec treat it?
suggested: Hold it for the 1.2.0-test.3 test, as 1.2's other fields were: step F again is the proof. If F fails again, SkipsNight false (and the hold) leave before release on a card to you, and every other bed keeps working
option: Limit the spec: ship SkipsNight false as it is now and say plainly it only stops Kiln's jump to morning, not the game's faster night
option: Drop SkipsNight false from 1.2 and leave it for 1.3
why: The hold is the whole fix; if the game's sleep gets past it, the spec needs to say what ships instead.
kiln-limit: yes (checked: `repo-docs\services\time.md` 41-56 says a held speed refuses the sleep system's faster clock; `api-index\Time.md`; MODDING-LIMITS has no row on it; nobody has tried it in a game with a player asleep; Kiln 0.2.0-dev.33.4 docs, game on 33.19 to 33.22)
standing: none

## Q2
question: Two players asleep at night, one on the bedroll (no skip) and one on a normal bed. Should the night keep?
suggested: Yes: one player on a no-skip bed holds the clock for everyone, so the night keeps for all, as you approved ("while any player is asleep" on one)
option: Only when every sleeping player is on a no-skip bed; a mix lets the game speed the night up
option: Hold only while the no-skip sleeper is the last one still asleep
why: The clock is one for the whole world, so a mix has to go one way, and the rule and its offline test need to say which.
kiln-limit: no (checked: `api-index\Time.md`, one held speed for the server world; `world-blocks.md` 261, Kiln's own skip needs every player in a skip bed, so a mix never gets Kiln's jump either way)
standing: none

## Q3
question: What should core do when another mod already holds the clock speed (a "fast days" mod, or Kiln's own `/creative cycle`)?
suggested: Leave it alone: if the speed is held and core didn't hold it, core doesn't take it over and logs once that it left it. If another mod changes the speed while core holds it, core counts its hold as gone and never sets it back or releases it
option: Take it over while someone sleeps on a no-skip bed, then put the other mod's speed back after
option: Always take it over and release to the game afterwards
why: Kiln keeps one hold for everyone, so taking it would undo another mod's choice and releasing it would wipe theirs.
kiln-limit: no (checked: `api-index\Time.md` HeldSpeed, TimeSpeedChangedEvent.By names the mod that set it; `repo-docs\services\time.md` 130-145 and `worldstate.md` 58: a Gate-built mod's pin of the clock's speed lies above SetSpeed's hold, so core can't beat it either way, and the spec says so under Known Kiln limits)
standing: none

## Q4
question: How close does a sleeping player have to be to a bed for core to count them as on it?
suggested: A box 2 m each way around the player (4 m across, 4 m high), checked once a second; the nearest placed bed in it decides. If that nearest bed is a no-skip bed of a Living mod, the player holds the clock; any other bed (a game bed, a skip bed) doesn't
option: 1 m each way (tight: a bed whose Lies spot is far from its origin can be missed)
option: 3 m each way (loose: a bedroll next to a cot can be picked for the cot's sleeper)
why: Kiln posts no "slept in this bed" event, so core finds the bed by where the player lies; the size and the nearest-wins rule are what the offline tests pin.
kiln-limit: no (checked: `api-index\Build.md` 134-135, Build.Props by box, nearest to its centre first; 500-506, PlacedProp.ItemId; `Players-1.md` 149 and 160, IsSleeping and Position as of the last step; no bed-sleep event in `repo-docs\events.md`)
standing: none

## Q5
question: Does this fix need its own Options switch and its own console command, as the series rules want for a system?
suggested: No switch: it is a fix of a bed field a mod already chose (SkipsNight false), so it works wherever such a bed exists, and a switch starting off would keep the bug on every existing world. One read-only test command, `legends test clock` (Admin), that answers and logs the clock's time, its speed, who holds it, and each sleeping player with the bed core found, so the test has a log line; `legends test time 22:00` already sets the hour
option: Its own switch in core's Options (`living-legends:keepnight`), starting off on existing worlds, plus `legends test clock`
option: No switch and no command: log lines only
why: The series rule is for new systems; this decides whether the build adds a setting, and whether step F has a command whose log line shows the hold.
kiln-limit: no (checked: `api-index\Time.md` State, TimeScale, HeldSpeed are readable on any thread)
standing: none

## Q6
question: What should the log lines say?
suggested: `time: holding the clock at normal speed (<player> asleep on <mod>:<bed>)` when core takes the hold, `time: released the clock (nobody asleep on a no-skip bed)` when it lets go, `time: left the clock alone, <mod> holds it at <speed>` once when another mod holds it, and for `legends test clock`: `clock: <HH:mm> speed <s> held <s|none> by <mod|game>; <player> asleep on <mod>:<bed>|<game bed>|no bed` (one part per sleeping player, `nobody asleep` when none)
option: The same lines without the player and bed names
option: Only the hold and release lines, no test command line
why: The in-game checks match on these lines, so the spec fixes their exact wording before the tests are written.
kiln-limit: no
standing: none

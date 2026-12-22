# Interview: Living Legends core 1.2.0-test.3 bedroll keeps the night

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-21 23:38 -05:00 · asked
question: Holding the clock at normal speed against the game's sleep is in Kiln's docs but untried in a game. How should the spec treat it?
suggested: Hold it for the test.3 test; step F is the proof. If F fails again, SkipsNight false leaves before release on a card
option: Limit the spec: ship SkipsNight false as now and say it only stops Kiln's jump
option: Drop SkipsNight false from 1.2, leave it for 1.3
why: The hold is the whole fix; if the game's sleep gets past it, the spec must say what ships instead.
kiln-limit: yes
plan: Q1

### Q1 · 2026-12-21 23:41 -05:00 · answered
answer: Hold it for the test.3 test; step F is the proof. If F fails again, SkipsNight false leaves before release on a card
by: Owner

### Q2 · 2026-12-21 23:41 -05:00 · asked
question: Two players asleep at night, one on the bedroll (no skip) and one on a normal bed. Should the night keep?
suggested: Yes: one player on a no-skip bed holds the clock for everyone
option: Only when every sleeping player is on a no-skip bed
option: Hold only while the no-skip sleeper is the last one asleep
why: The clock is one for the whole world, so a mix has to go one way.
plan: Q2

### picks · 2026-12-21 23:41 -05:00
The owner said to use the lead's picks for the rest.

### Q2 · 2026-12-21 23:41 -05:00 · answered
answer: Yes: one player on a no-skip bed holds the clock for everyone
by: picks

### Q3 · 2026-12-21 23:41 -05:00 · asked
question: What should core do when another mod already holds the clock speed?
suggested: Leave it alone and log once; if another mod changes the speed while core holds it, core counts its hold as gone
option: Take it over, then put the other mod's speed back
option: Always take it over and release to the game
why: Kiln keeps one hold for everyone.
plan: Q3

### Q3 · 2026-12-21 23:41 -05:00 · answered
answer: Leave it alone and log once; if another mod changes the speed while core holds it, core counts its hold as gone
by: picks

### Q4 · 2026-12-21 23:41 -05:00 · asked
question: How close does a sleeping player have to be to a bed to count as on it?
suggested: A box 2 m each way around the player, checked once a second; the nearest placed bed in it decides
option: 1 m each way
option: 3 m each way
why: Kiln posts no slept-in-this-bed event, so core finds the bed by position.
plan: Q4

### Q4 · 2026-12-21 23:41 -05:00 · answered
answer: A box 2 m each way around the player, checked once a second; the nearest placed bed in it decides
by: picks

### Q5 · 2026-12-21 23:41 -05:00 · asked
question: Does this fix need its own Options switch and console command?
suggested: No switch; one read-only Admin test command, legends test clock
option: Its own switch starting off, plus legends test clock
option: No switch and no command
why: A switch starting off would keep the bug on existing worlds; step F needs a log line.
plan: Q5

### Q5 · 2026-12-21 23:41 -05:00 · answered
answer: No switch; one read-only Admin test command, legends test clock
by: picks

### Q6 · 2026-12-21 23:41 -05:00 · asked
question: What should the log lines say?
suggested: The hold, release, left-alone and legends test clock lines as in the plan, naming player and bed
option: The same lines without player and bed names
option: Only hold and release lines
why: The in-game checks match on these lines.
plan: Q6

### Q6 · 2026-12-21 23:41 -05:00 · answered
answer: The hold, release, left-alone and legends test clock lines as in the plan, naming player and bed
by: picks

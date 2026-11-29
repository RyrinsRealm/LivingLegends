# Living Legends M1 test (core 0.0.1-m1.1)

Five checks for the first M1 build: the Options window, jobs that no longer move a worker's home, the bed keeper for
a follower, the core's own test buff, and the switches doing what they say.

**World:** slot 3, "The Dimming TEST WORLD". Never the main world. Living Larder can stay installed.

**Install:** in the Kiln launcher, drag in `living-legends-0.0.1-m1.1.zip` from Downloads. It replaces m0.4.
Keep `living-legends-sample-0.0.2.zip` (Cade's lines and his Table Saw job) as it is.

**Commands:** the solo world has no console, so tell Claude which command to run and Claude drops it into Kiln's
command folder, then reads the answer from `kiln.log`. The world must be running (not paused on a menu) for a command
to go through.

About 20 minutes in all.

| # | What you do | Pass | Fail |
| --- | --- | --- | --- |
| A | Load the test world. Claude reads `kiln.log` | The log says `ready; ... lines on, jobs on, follower beds on`, `options window ready` and `test buff defined` | Any of those lines missing, or a `living-legends` warning |
| 1 | Press **F8** (or Esc, then **Living Legends** in the pause menu) | A window called Living Legends with three ticked switches: Villager lines, Jobs, Keep a follower's bed | No window, or F8 does something else (tell Claude which mod took it) |
| 2 | Untick **Villager lines**, close the window, stand near Cade for a minute. Then tick it again | While unticked, Cade only says the game's own lines. Ticked again, his Legends greeting comes back within a minute | Legends lines while unticked, or none after ticking again |
| 3 | Craft something on the **Table Saw** | Cade walks over, works beside it about 90 s, walks back. His bed still shows him as the occupant afterwards and no house icon is over his head | He stops coming, he never leaves, or his bed reads unoccupied |
| 4 | **Bed keeper.** Stand near Cade, Claude runs `legends test follow carpenter01`. Fast-travel somewhere far (another region) and wait two minutes. Claude runs `legends beds`, then `legends test stop` | `legends beds` lists Cade's bed. On stop he appears back at home, and a second later `kiln.log` says `Cade has his bed back`. Go home: his bed shows him, no house icon, and he walks to the Table Saw when you craft | He stays where he was, the log says `bed refused` (Claude needs the reason), or he refuses to craft |
| 5 | **Buff.** Claude runs `legends test buff` | A buff icon called "Legends Test" shows for about 60 s, and the log says `ApplyBuff impact` | No icon, or the log says `refused` |
| 6 | Press F8, untick **Jobs**, craft on the Table Saw. Tick it again | Unticked, nobody comes. Ticked, Cade comes as in test 3 | Cade comes while unticked |

Tell Claude PASS or what you saw for each line. If anything fails, a screenshot of the bed or the window helps.

## What is known to be rough

- Cade still stops about 3 m short of a station. The core no longer tells him to "stay" (that moved his home), so
  his own routine may tug at him; the core walks him back every 2 seconds.
- A kept bed lives only while the game runs. Quit while Cade follows you and the bed has to be given back by hand.
- The job hook still watches for you using a station. Kiln's station-started event replaces it once James confirms
  it fires on real crafting cycles.

## Results

| # | Result |
| --- | --- |
| A | |
| 1 | |
| 2 | |
| 3 | |
| 4 | |
| 5 | |
| 6 | |

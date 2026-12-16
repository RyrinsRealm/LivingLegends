> Old sheet: in 1.0 the system this tests (jobs and path points) moved out of core into the add-ons Liegemen, Lookout and Labor.

# Living Legends path points test (core 0.0.1-m1.26, sample chapter 0.0.6)

A worker who can't find his own way to a station (Balthazar and the basement lab) walks a route the player teaches:
path points in order, then his work spot.

**World:** slot 3, "The Dimming TEST WORLD". **Install:** `living-legends-0.0.1-m1.26.zip` from Downloads, restart.
Tell Claude "watch" before starting the station, and Claude reads the log as he walks.

| # | What you do | Pass | Fail |
| --- | --- | --- | --- |
| 1 | Stand at the top of the stairs down to the lab, press F8, **Add a path point here**. Walk to the bottom of the stairs, press it again. At the cauldron, press **Teach a work spot here** | Toasts: "Path point 1 saved", "Path point 2 saved", then "Balthazar will stand here to work the Alchemy Station by way of 2 path points" | A toast missing, or the last one without "by way of" |
| 2 | Go upstairs near Balthazar, wait until he's up there too, then go back down and start the station within 30 m of it | He walks to the top of the stairs, down them, then to the cauldron. kiln.log: "reached path point 1; on to point 2", "reached path point 2; on to his work spot" | He stops at a point for 20 s and the log says "stuck" |
| 3 | Start the station again while he's already at it | He stays put; the log says "the worker already there stays" | He walks back up to point 1 |
| 4 | Stand beside the Alchemy Station, press **Clear path points** | "Cleared the Alchemy Station's route (2 path points)". Start the station: he walks straight to his spot (no "by way of" in the log) | "No path points to clear" (m1.23 only cleared unsaved points), or the route is still used |

Test 12 of TEST-M1 (worker sees a batch through with the player away) also passed on m1.23 at 20:16 and 20:18: the
game didn't move him home mid-hold this time (#44 comes and goes).

## Results

| # | Result |
| --- | --- |
| 1 | OK on m1.21 |
| 2 | OK on m1.23 with Marshall's own stairs: "reached path point 1" 6 s after the send, "reached path point 2" 8 s later, then his work spot. Keen's built-in stairs (m1.21, m1.22) were never walked |
| 3 | OK on m1.23: "the worker already there stays" at the next cycle |
| 4 | OK on m1.24: route cleared, and with Marshall's own stairs in place he walked straight to his spot with no path points. Points are for houses the game can't route by itself |
| 5 | OK on m1.24: villagers take the speed factor. At 2 Balthazar was about 20% slower than Marshall, at 2.6 he matched. He still lags by pausing about 3 s now and then to look around; `legends test watch` (m1.26) logs why |

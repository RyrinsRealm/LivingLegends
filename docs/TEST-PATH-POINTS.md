# Living Legends path points test (core 0.0.1-m1.21, sample chapter 0.0.6)

A worker who can't find his own way to a station (Balthazar and the basement lab) walks a route the player teaches:
path points in order, then his work spot.

**World:** slot 3, "The Dimming TEST WORLD". **Install:** `living-legends-0.0.1-m1.21.zip` from Downloads, restart.
Tell Claude "watch" before starting the station, and Claude reads the log as he walks.

| # | What you do | Pass | Fail |
| --- | --- | --- | --- |
| 1 | Stand at the top of the stairs down to the lab, press F8, **Add a path point here**. Walk to the bottom of the stairs, press it again. At the cauldron, press **Teach a work spot here** | Toasts: "Path point 1 saved", "Path point 2 saved", then "Balthazar will stand here to work the Alchemy Station by way of 2 path points" | A toast missing, or the last one without "by way of" |
| 2 | Go upstairs near Balthazar, wait until he's up there too, then go back down and start the station within 30 m of it | He walks to the top of the stairs, down them, then to the cauldron. kiln.log: "reached path point 1; on to point 2", "reached path point 2; on to his work spot" | He stops at a point for 20 s and the log says "stuck" |
| 3 | Start the station again while he's already at it | He stays put; the log says "the worker already there stays" | He walks back up to point 1 |
| 4 | Press **Clear path points** with none added, then teach the work spot again without adding any | "No path points to clear", then the teach toast has no "by way of": the route is gone and he walks straight | The old route is still used |

## Results

| # | Result |
| --- | --- |
| 1 | |
| 2 | |
| 3 | |
| 4 | |

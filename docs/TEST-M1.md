> Old sheet: in 1.0 the system this tests (jobs, Sidekicks and Vanguards) moved out of core into the add-ons Liegemen, Lookout and Labor.

# Living Legends M1 test (core 0.0.1-m1.20, sample chapter 0.0.6)

The core's own M1 pieces, on top of James's Sidekicks, Vanguards and multiplayer work: the Options window, jobs that
start with the station and hold the worker without moving his home, the buff test M0 skipped, and the switches doing
what they say. Sidekicks and Vanguards have their own sheets (`TEST-SIDEKICKS.md`, `TEST-VANGUARDS.md`); this one only
checks that their switches hide the topics.

**Kiln:** needs **0.2.0-dev.31.33** or newer. Update it in the launcher first; the core won't load on 31.31.

**World:** slot 3, "The Dimming TEST WORLD". Never the main world. Living Larder can stay installed.

**Install:** drag `living-legends-0.0.1-m1.20.zip` and `living-legends-sample-0.0.6.zip` from Downloads into the Kiln
launcher. They replace the core and sample you have. **Restart the game** after installing: Vanguards' fighting bodies
load at boot, so the core no longer reloads in a running game.

**Commands:** the solo world has no console. Tell Claude which command to run; Claude drops it into Kiln's command
folder and reads the answer from `kiln.log`. The world has to be running, not paused on a menu.

The tests use **Balthazar** (alchemist): Cade sleeps from about 7 pm to 9 am, and a sleeper ignores all of this.
Balthazar needs an **Alchemy Station** or **Laboratory** in his base for tests 3 to 7.

About 20 minutes.

| # | What you do | Pass | Fail |
| --- | --- | --- | --- |
| A | Load the test world. Claude reads `kiln.log` | `started; ... lines on, jobs on, sidekicks on, vanguards on, holds on` and `options window ready` | Either line missing, `holds off`, or a `living-legends` warning |
| 1 | Press **F8** (or Esc, then **Living Legends** in the pause menu) | A window called Living Legends with four ticked switches: Villager lines, Jobs, Sidekicks, Vanguards | No window, or F8 does something else (tell Claude which mod took it) |
| 2 | Untick **Villager lines**, close the window, stand by Balthazar for a minute. Tick it again | Unticked: only the game's own greeting. Ticked: a Legends greeting ("Careful, Ryrin. That flask...") is back within a minute | Legends lines while unticked, or none after ticking again |
| 3 | Fill the **Alchemy Station** so it starts brewing, and stay within 30 m | Within a couple of seconds Balthazar walks over and stands by it. He stays while it brews, even for minutes, and walks back when it stops | He doesn't come, wanders off mid-job, or never leaves |
| 4 | After test 3, look at Balthazar's bed | It still shows him, no house icon over his head | Bed "unoccupied" or a house icon |
| 5 | Walk more than 30 m from the station, then let it start again (fill it from a chest) | Balthazar does **not** come: nobody is near | He walks over with nobody near |
| 6 | Claude runs `legends test buff` | A Rested icon for about 60 s and a toast "Test buff 0xcdbe9c80 applied" | No icon, or a "refused" toast |
| 7 | Press F8, untick **Jobs**, start the Alchemy Station. Tick it again, start it again | Unticked: nobody comes. Ticked: Balthazar comes as in test 3 | Balthazar comes while unticked |
| 8 | Claude runs `legends test sidekick alchemist01`. Press F8, untick **Sidekicks**. Talk to Balthazar. Tick it again, talk again | Unticked: no "Come with me." Ticked: "Come with me." is back (close the menu and talk again if it lags) | The topic shows while unticked |
| 9 | Claude runs `legends test vanguard carpenter_assistant_01`. Untick **Vanguards**, talk to Aunt Braelyn. Tick it, talk again | Unticked: no "Guard this base." Ticked: it's back | The topic shows while unticked |
| 10 | Start the Alchemy Station near Balthazar once, before teaching anything | A toast: Balthazar guesses where to stand, and how to teach him. It shows once per world (Claude can run `legends test hint` to see it again) | No toast, or it shows every time |
| 11 | Stand right where Balthazar should work, press F8, **Teach a work spot here** | A toast: "Balthazar will stand here to work the Alchemy Station." Start the station: he walks to that exact spot and stays for the batch | He goes somewhere else, or paces |
| 12 | Start a batch of several crafts with Balthazar at work, then walk more than 30 m away for a few cycles | He stays at the station for the whole batch, then goes back to his day | He leaves after the cycle you walked away in |

Tell Claude PASS or what you saw for each line. A screenshot helps when something looks wrong.

## Known rough edges

- A sleeping worker is not sent (m1.10). On m1.9 at 22:00 the hold never woke Balthazar: he stayed in bed upstairs,
  18 m away, while the core tried all four sides of the station. Follow wakes a sleeper since Kiln 31.33; HoldAt
  doesn't. Checked on m1.10 at 22:00: kiln.log `nobody sent (Balthazar: asleep)`, and he stayed in bed. Marshall's call:
  jobs never wake a sleeper; at night the player makes things himself.

- A worker stops about 3 m short of a station, sometimes on the wrong floor. That is the game's own walk; Kiln documents
  it and doesn't change it.
- A very short cycle can end before he arrives, and then he turns round at once.
- With Sidekicks or Vanguards switched off, one already out keeps going. "Wait here", "Go home" and "Stand down" stay
  in the menu so you can bring them back.

## Results

| # | Result |
| --- | --- |
| A | OK on m1.2 (kiln.log: started, options window ready, holds on) |
| 1 | OK on m1.2. The settings also show in Kiln's Mod Manager under Living Legends |
| 2 | OK on m1.3 |
| 3 | OK on m1.6: the first side he tried could not be walked to (stopped 14 m out), he switched sides and reached the station. m1.7 keeps him in place across back-to-back cycles instead of re-picking a side |
| 4 | OK on m1.3, and replaced by a harder check: `legends test follow alchemist01`, far past 50 m, fast travel, gliding, then `legends test stop`. He came home still owning his bed, no house icon. Kiln's #6 fix holds in a solo world. On a long glide he is teleported beside you in mid-air and falls, no damage |
| 5 | OK on m1.6: he left when the cycle ended and did not come back while the station kept running with nobody near |
| 6 | OK on m1.3: Rested refreshed, Protective Barrier (0xefc72030) showed, both toasts showed (bottom right) |
| 7 | OK on m1.3. Ticked mid-cycle, he came at the next cycle |
| 8 | OK on m1.3 (with no topic the talk opens straight to his craft panel) |
| 9 | OK on m1.3 |
| 10 | |
| 11 | OK on m1.19: walked to the exact taught spot. From upstairs the route down to the lab detours away from it first (m1.18 gave up during the detour); one try on m1.19 still stopped him a floor above, the next cycle got him down |
| 12 | Blocked on Kiln (m1.20): at a cycle boundary he stays ("the worker already there stays"), but mid-hold the game moved him back near his home, 38 m off, with no release from us; draft question for James on HoldAt |

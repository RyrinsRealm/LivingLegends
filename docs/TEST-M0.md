> Old sheet: in 1.0 the system this tests (jobs and Sidekicks) moved out of core into the add-ons Liegemen, Lookout and Labor.

# Living Legends M0 test (core 0.0.1-m0.1)

Four experiments that decide how the rest of the mod is built, plus one check that a chapter attaches to the core.
Play on your **test copy** of the world ("Legends Test"), never your main one. Living Larder can stay installed:
part of the test is that both mods get along.

Install: drag both zips from Downloads into the Kiln launcher: `living-legends-0.0.1-m0.1.zip` (the core) and
`living-legends-sample-0.0.1.zip` (a sample chapter with a few lines for Cade). Start the game, load Legends Test.

Commands go in the Kiln console (Insert opens the Kiln page) or I can run them for you while you play.

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| A | `legends status` | Says side none, and lists 1 chapter: living-legends-sample (1 villagers) | |
| B | Walk up to Cade (stay within about 10 m for a minute) | His greeting bubble shows one of the sample lines ("I'll keep an eye out. Well. The one."). Now and then he says an idle line | |
| C | Talk to Cade (E), close his window, walk 10 m away | He says "Mind the splinters, Ryrin." | |
| 1 | **Quest from a vanilla villager.** Talk to Cade and pick "(Legends test) Need anything?" | The quest "Legends test: A Walk for Cade" shows in your journal with a map marker 30 to 45 m away. Walk there, come back, pick "(Legends test) The ground looks fine." Quest completes, +50 XP | |
| 1b | With Living Larder: `larder hungry <Cade's base>`, talk to Cade | Living Larder's hunger lines still win over ours, and his menu still shows both mods' topics | |
| 2 | **Villager walks to a station.** `legends test station`, then press E on any crafting station in the base | The nearest villager walks to that station, stands by it about 60 s, then walks back | |
| 2b | **Job hook.** Use Cade's sawmill or a carpenter workbench (craft something) | Cade walks over to it, stays about 90 s, walks back | |
| 3 | **Buff.** `legends test buff <buff GUID>` (Claude gives you the GUID; Kiln's catalog has none for Rested) | That buff's icon appears for about 60 s, and chat says `ApplyBuff: impact â€¦` | |
| 4 | **Follow.** Stand near Cade: `legends test follow carpenter01`. Walk 100 m, glide, then use a fast-travel point | He walks after you, catches up (teleports) when far behind, and turns up after fast travel. `legends test stop` ends it | |

Write OK or what you saw in the Result column, or just tell me. If something fails, `kiln\logs\kiln.log` in the
game folder has a "living-legends" line saying why; I can read it.

## Results (2026-11-28, Marshall, solo world copy "The Dimming TEST WORLD", with Living Larder 1.1.0)

| # | Result |
| --- | --- |
| A | OK |
| B | OK from m0.2. m0.1 read `Player.Position` (a snapshot that can be null) and never saw the player |
| C | OK from m0.2 |
| 1 | OK. Quest, marker, report and +50 XP all worked (4979 to 5029 in kiln.log). The game shows no reward notice |
| 1b | OK. Larder's hunger line replaces ours. A hungry base with food eats again within a minute, so look quickly |
| 2 | OK from m0.3. m0.2 froze the villager 2 m into the walk. He stops about 3 m short of the station, and one villager ended up a floor above it |
| 2b | OK from m0.4 with sample 0.0.2. The Table Saw's template is `T2_Table_Saw_Factory`, which the first sample missed by looking for "sawmill". The core now logs each station's template name on first use |
| 3 | Skipped: no usable buff GUID for Rested. A Legends-owned buff comes in M1 |
| 4 | OK with limits. Follows, catches up by teleport past 40 m, follows into the Shroud and through fast travel. Does not wake a sleeping villager, his morning routine pulls him away for a while, and he loses his bed when far from it |

Other findings: chat is invisible in a solo world, so nothing the player needs may go to `Chat.Tell`. The Kiln console
folder does not run commands while the game is paused on a menu.

Bed loss in detail (test 4): once the follower is far from home the game unassigns his bed. The bed reads
"unoccupied", a house icon stays over his head and he refuses to craft. Walking him back to the bed does not restore
it; assigning the bed by hand does. A Sidekick needs his bed saved on leaving and given back on return.

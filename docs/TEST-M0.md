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
| 3 | **Buff.** `legends test buff <buff GUID>` (Claude gives you the GUID; Kiln's catalog has none for Rested) | That buff's icon appears for about 60 s, and chat says `ApplyBuff: impact …` | |
| 4 | **Follow.** Stand near Cade: `legends test follow carpenter01`. Walk 100 m, glide, then use a fast-travel point | He walks after you, catches up (teleports) when far behind, and turns up after fast travel. `legends test stop` ends it | |

Write OK or what you saw in the Result column, or just tell me. If something fails, `kiln\logs\kiln.log` in the
game folder has a "living-legends" line saying why; I can read it.

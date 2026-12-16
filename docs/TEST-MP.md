> Old sheet: in 1.0 the system this tests (Sidekicks) moved out of core into the add-ons Liegemen, Lookout and Labor.

# Living Legends multiplayer test (issue #21)

Two players in one world: a hosted co-op world first, then a dedicated server. Everything before this was tested in
a solo world. Play on a **test copy** of a world, never your main one.

**Install.** Both players need the same zips: the core and `living-legends-sample` (Cade's lines). The mod says
`"clients": "mod"`, so a server or host with Living Legends turns away a player without it. On a dedicated server,
install the same two zips with Kiln on the server.

**Players.** P1 is the host (or the first player on the server); P2 joins.

**Commands.** In a hosted world, P1's commands go in the Kiln console. P2, and both players on a dedicated server,
type them in chat with a leading `/` (`/legends status`); chat must be on (`"enableTextChat": true` on a dedicated
server). Replies to a command go to whoever ran it.

**kiln.log.** In a hosted world it is the host's `kiln\logs\kiln.log`; on a dedicated server it is the server's
`kiln/logs/kiln.log`. The joined player's own kiln.log shows nothing from Living Legends: the core only runs where the
world runs.

## Hosted world (P1 hosts, P2 joins)

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| H1 | P1 loads the test world | Host's kiln.log, in order: `living-legends` "waiting for the game to load the world's data", "started; speech in the game's bubble", then "world data: side …, N flags, N Sidekick(s)" | |
| H2 | P2 joins. Both: `legends status` | Both get the same side, flags and chapters | |
| H3 | P1 alone near Cade (P2 more than 15 m away), wait up to a minute | One of Cade's two greetings shows, either one: "I'll keep an eye out. Well. The one." or "Ah, P1!…" | |
| H4 | P2 walks up and stands next to P1 near Cade | Within a few seconds the greeting is "I'll keep an eye out. Well. The one." for both of you, never "Ah, P1!" | |
| H5 | Both stay near Cade a few minutes | His idle lines show for both players and never name anyone (this sample has no idle lines with names; any it shows are fine) | |
| H6 | P1 talks to Cade (E) and closes the menu. Then P2 does the same. Both walk 10 m away, at different times | Each player gets "Mind the splinters, <their own name>." when they walk off. P2 talking second does not take P1's farewell | |
| H7 | P2 runs `legends near` | The list is of villagers near **P2**, with distances from P2 | |
| H8 | P2 runs `legends test follow carpenter01` (P2 needs admin rights; the host has them) | Cade follows **P2**, not P1. `legends test stop` ends it | |
| H9 | P2 runs `legends test station`. P1 opens a station that is nobody's job (a forge), then P2 opens one | Nothing happens at P1's forge; at P2's station the nearest villager walks over and stays 60 s | |
| H10 | P1 uses Cade's Table Saw (craft something). While Cade works there, P2 uses another saw or workbench in the base | Cade stays at P1's station for the full 90 s; he does not walk over to P2's | |
| H11 | P1 quits to the main menu, then hosts the same world again | Host's kiln.log: H1's lines again, with the same side and flags. Greetings work as before. No `[E` lines from living-legends | |
| H12 | P1 quits to the menu and joins someone else's world (or P2's, if P2 hosts one without Living Legends) | No `living-legends` errors in P1's kiln.log while joined | |

### Sidekicks with two players

Give Cade the role (`legends test sidekick carpenter01`) and a second villager, e.g.
`legends test sidekick hugo_vanderhall`.

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| S1 | P1: Cade "Come with me." | Cade follows P1 and says "Right behind you, P1. …" | |
| S2 | P2 talks to Cade | P2 sees none of the Sidekick topics | |
| S3 | P2: Hugo "Come with me." | Hugo follows P2. `legends sidekicks` lists Cade with P1 and Hugo with P2 | |
| S4 | P1 has a second Cade in another base (if not, skip). While Cade follows P1, use a Table Saw in the base of the other Cade | The other Cade walks to the saw (only the Cade with P1 is out) | |
| S5 | P1: "Go home." to Cade | Cade goes home with his bed. Hugo keeps following P2 | |
| S6 | P1: Cade "Come with me." again. P2 leaves the world for two minutes, then joins again | About a minute after P2 left, Hugo goes home (kiln.log "… left the world; …"). When P2 is back, Hugo comes to P2 and follows | |
| S7 | Hugo follows P2. P2 leaves and joins again within half a minute | Hugo does not go home; once P2 is back he follows P2 again (kiln.log "Hugo Vanderhall follows P2 again") | |
| S8 | P2: Hugo "Wait here.", P2 walks off. P1 with Cade following quits to the menu, then hosts the world again and P2 rejoins within a minute | Cade turns up beside P1 and follows (kiln.log "Cade Hawthorn follows P1 again"); Hugo is back at his spot (kiln.log "Hugo Vanderhall waits for P2 again at …") | |

## Dedicated server (both players join)

Run H2 to H10 and S1 to S7 again on the server, typing every command in chat. Then:

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| D1 | Start the server | Server's kiln.log: "started; speech in the game's bubble" (before this pass it said "to chat"), and "world data: …" | |
| D2 | Stand near Cade | His greetings show in the bubble. Nothing about Cade goes to chat | |
| D3 | Run `legends near` from the server console (not chat) | "Run this as a player in the world …": the console is nobody | |
| D4 | Both players near Cade, P1 talks to him and walks off | Cade's farewell names P1 in the bubble | |
| D5 | Restart the server (both rejoin within a minute) with Cade following P1 and Hugo waiting for P2 before the restart | After the restart Cade comes back to P1 and follows, and Hugo waits at his spot again | |

Write OK or what you saw in the Result column, or just tell me. A failure usually has a `living-legends` or
`sidekick:` line in the kiln.log of the host or server.

> Old sheet: in 1.0 the system this tests (Vanguards) moved out of core into the add-ons Liegemen, Lookout and Labor.

# Living Legends Vanguards test (core 0.0.1-sk.2, sample chapter 0.0.6)

Vanguards, stage 1 (#20): a villager guards a base, players inside it get a protection buff, the base's other villagers
say they feel safer, he tells tales of the raid when you come home (sometimes with a gift), and he fights what comes
near his base. Play on your **test copy** of the world, never your main one. Needs Kiln 0.2.0-dev.31.35 or later
(mod API 0.2.32).

Install: drag `living-legends-0.0.1-sk.2.zip` (the core) and `living-legends-sample-0.0.6.zip` (the sample chapter,
with placeholder Vanguard lines for Aunt Braelyn) into the Kiln launcher. **Restart the game** after installing: the
core now gives the fighting Vanguards a combat body before the game starts, so it can't be swapped in while the game
runs. Load the test world and stand in the base where Aunt Braelyn (the carpenter's assistant) lives.

No chapter makes anyone a Vanguard yet, so the test gives Braelyn the role for this session with a test command.
Commands go in the Kiln console. The talk menu's topics follow the state about a second late: if a topic you expect is
missing, close the menu and talk again.

Before you start, look in kiln.log for `boot: villager combat: game:npc_workshop_carpenter_assistant_01 ... gets a
combat body from mod living-legends`. If it is not there, tell me and skip F1 to F4.

## Solo

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| 1 | Talk to Braelyn (E) | No "Guard this base." topic: she is not a Vanguard yet | |
| 2 | `legends test vanguard carpenter_assistant_01`, then `legends vanguards` | Says Braelyn is unlocked and has the vanguard role, and "No Vanguards posted." | |
| 3 | Talk to Braelyn in the base | "Guard this base." is in her menu, "Stand down." is not | |
| 4 | Pick "Guard this base." | She answers "Nothing gets past me." and the talk ends. The Protective Barrier buff shows in your buff bar at once. kiln.log: "Aunt Braelyn guards …", then, as the talk ends, "Aunt Braelyn watches … (DualDaggers, alert 40 m)" | |
| 5 | Talk to her again | Only "Stand down." | |
| 6 | Walk out of the base (out of the flame altar's zone), wait a few seconds, walk back in | The buff goes within a second or two of leaving and comes back when you are in again | |
| 6a | Stay in the base 5 minutes, then die in it and respawn at its altar | The buff never goes while you stay (Kiln renews it every 10 s, no gap), and is back within ten seconds or so of the respawn | |
| 7 | `legends vanguards` | Braelyn guards the base, posted by you, and her fight line says Civilian with a Watch order. If it says "can't fight: villager combat is off on this Kiln: <reason>" instead, copy the line into #52 and skip F1 to F5 | |
| 8 | Stay within a few steps of Cade (or any other villager of the base) for about five minutes | Now and then one of them says "With Aunt Braelyn on watch, nobody touches my planks." or the line about the walls. Braelyn herself never says it | |
| 9 | `legends biome` | A biome name such as `grassland`. Write it down | |
| 10 | `legends test tale` | Braelyn walks up to you, stands a step or two away, and says a tale over her head, one line every 6 s. kiln.log: "Aunt Braelyn walks up to <you> with a tale", then "told <you> tale 1". In a `grassland` base it can be the scavengers on the east hill; elsewhere it is one of the "any" tales | |
| 11 | `legends test tale` a few more times (wait for each to end) | Two tales in a row are never the same. When she tells the "fine scrap" tale, a "+1 Lesser Ring of Health" popup shows at its end and the ring is in your bag | |
| 12 | Keep going until kiln.log says "tale 3" or more | From then on the "Third raid this month" tale can come too, and it ends with a Ring of Health | |
| 13 | Leave the base for **at least 10 minutes**, then come back in | kiln.log: "<you> came home to …:" and either a tale starts (she walks up to you) or "no tale this time (20%); next time 30%" | |
| 14 | Repeat 13 a few times | The chance in kiln.log goes 20%, 30%, 40% … until a tale comes. Right after a tale, a homecoming says "no tale before <time>" (20 minutes) | |
| 15 | Come back after only a minute away | kiln.log: "away only 1.0 min": no tale | |
| 16 | While Braelyn is posted: `legends test sidekick carpenter_assistant_01`, then `legends sidekick come carpenter_assistant_01` | Refused: "Aunt Braelyn guards a base as a Vanguard; stand them down first." | |

### Fighting

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| F1 | Lead a hostile (a wolf, a scavenger) into the base, within about 40 m of Braelyn's home | She stops what she is doing and fights it with two daggers. kiln.log: "Aunt Braelyn: Civilian -> Fighting (Alarm)" | |
| F2 | Stand next to her while she fights | Her hits never land on you | |
| F3 | Let the hostile die (or lead it away) and wait 10 s | She goes back to her day. kiln.log: "Fighting -> Civilian (Calm)" | |
| F4 | If she goes down in a fight | She lies down about 20 s, gets up, and fights on or goes back to watching. She never dies | |
| F5 | After F1 to F4, search kiln.log for "(Refused" (Kiln took her switch and the game refused it later, e.g. getting up after F4) | Rare. If it is there, she is a civilian of the base again and `legends vanguards` still says Civilian with a Watch order: the next hostile is fought as in F1. No second "watches …" line follows it | |

### Stand down, and a Vanguard who can't fight

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| S1 | Talk to Braelyn, pick "Stand down." | She answers "Fine. Someone else can worry for a while." The buff goes. kiln.log: "Aunt Braelyn stands down" | |
| S2 | `legends vanguards`; lead a hostile into the base | "No Vanguards posted."; she doesn't fight | |
| S3 | `legends test vanguard blacksmith01`, talk to Oswald in his base, "Guard this base." | He guards it and you get the buff, but kiln.log has a warning "Oswald Anders has no combat body in this build …; guards without fighting". That is expected: the crafters on their own skeleton can't fight before Kiln's next phase | |
| S4 | Try to post a second villager in the same base (`legends test vanguard …` and `legends vanguard post <key>`) | Refused: "<base> already has a Vanguard: …". No "Guard this base." topic for the second one | |
| S5 | "Stand down." to Oswald | He stands down; the buff goes | |

### Reload

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| R1 | `legends test vanguard carpenter_assistant_01` (the role is for this session only), post Braelyn again | As in 4 | |
| R2 | Stand inside the base, save and quit to the menu, load the world again | kiln.log: "world data: …, 1 Vanguard(s)", "vanguard: 1 post(s) in this world", then "Aunt Braelyn watches …". You have the buff without leaving and coming back (if not, say so, then walk out and in) | |
| R3 | `legends vanguards`, then `legends test tale` | She still guards the base; kiln.log's tale number goes on from where it was (it is kept with the world) | |
| R4 | Talk to her, "Stand down." (the test role is gone after the reload; a posted Vanguard still listens) | She stands down as in S1 | |
| R5 | Post her again (as R1), fast-travel far away (another region), stay a minute, travel back to the base | She still guards it, and F1 works as before. If her watch ended while she was out of the world, kiln.log has "Aunt Braelyn watches …" again within a few seconds of her coming back into it | |

### Commands (only if the talk menu shows no topics)

`legends vanguard post carpenter_assistant_01` and `legends vanguard standdown` (in the base) do the same as the two
topics. If you needed them, say so: then the menu part didn't work.

## Multiplayer (a second player, P2, joins your world)

You (P1) post Braelyn as above.

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| M1 | P2 is inside the base when P1 posts her | Both get the buff at once | |
| M2 | P2 walks out of the base and back in, P1 stays | Only P2's buff goes and comes back; P1's stays | |
| M3 | P2 runs `legends test tale` | Braelyn walks to **P2** and tells P2 the tale; P1's tale count doesn't change | |
| M4 | While she tells P2 a tale, P1 runs `legends test tale` | "No tale: Aunt Braelyn is telling another player a tale." | |
| M5 | P2 leaves the world from inside the base, joins again | P2 has the buff again once back in the base | |
| M6 | P2 is away from the base 10 minutes and comes back | kiln.log: "P2 came home to …" with P2's own chance (20% the first time), whatever P1's is | |
| M7 | P2 talks to Braelyn | P2 sees "Stand down." too: any player may stand a Vanguard down | |

On a dedicated server run 2 to 16, F1 to F3 and M1 to M6 again, typing every command in chat with a leading `/`.

Write OK or what you saw in the Result column, or just tell me. `kiln\logs\kiln.log` has a "vanguard:" line for each
thing a Vanguard does.

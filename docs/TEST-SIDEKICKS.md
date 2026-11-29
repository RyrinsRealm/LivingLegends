# Living Legends Sidekicks test (core 0.0.1-sk.1, sample chapter 0.0.3)

Sidekicks, stage 1 (#19): a villager follows you, waits where you say, goes home, and keeps their bed (#6). Play on
your **test copy** of the world, never your main one.

Install: drag `living-legends-0.0.1-sk.1.zip` (the core) and `living-legends-sample-0.0.3.zip` (the sample chapter,
now with a few Sidekick lines for Cade) into the Kiln launcher. Start the game, load the test world, stand in Cade's
base.

No chapter makes anyone a Sidekick yet, so the test gives Cade the role for this session with a test command. Commands
go in the Kiln console. The talk menu's topics follow the state about a second late: if a topic you expect is missing,
close the menu and talk again.

Before you start, check that Cade has a bed (it doesn't read "unoccupied") and remember which one it is.

## Solo

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| 1 | Talk to Cade (E) | No "Come with me." topic: he is not a Sidekick yet | |
| 2 | `legends test sidekick carpenter01`, then `legends sidekicks` | Says Cade is unlocked and has the sidekick role, and "No Sidekicks out." | |
| 3 | Talk to Cade | "Come with me." is in his menu. "Wait here." and "Go home." are not | |
| 4 | Pick "Come with me." | He answers "Lead the way.", the talk ends, a Sidekick line shows over his head ("Right behind you, {your name}…"), and he walks after you | |
| 5 | Talk to him again | Only "Wait here." and "Go home." (no "Come with me.") | |
| 6 | While he follows, use his Table Saw (craft something) | He does **not** walk to the saw: a Sidekick has no station job | |
| 7 | Walk 100 m out of the base, glide, then use a fast-travel point | He follows, catches up by teleport when far behind, and turns up after fast travel (as in M0 test 4) | |
| 8 | Stay away from the base for 2 minutes | Nothing to see; kiln.log may say "Cade Hawthorn: bed … -> none by the game; it comes back when they go home" | |
| 9 | Pick "Wait here." | He says a wait line and stays. Walk 30 m: he does not follow | |
| 10 | Talk to him | "Come with me." and "Go home." | |
| 11 | Pick "Come with me." | He follows again | |
| 12 | Far from the base, pick "Go home." | He says a home line, and about 3 s later he is gone | |
| 13 | Go back to the base | Cade is home. His bed has him again (not "unoccupied"), no house icon over his head, and he crafts. kiln.log: "Cade Hawthorn has their bed back" or "still has a bed" | |
| 14 | `legends sidekicks` | "No Sidekicks out." | |

### Reload

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| R1 | `legends test sidekick carpenter01` (the role is for this session only), talk to Cade, "Come with me.", walk 100 m out | He follows | |
| R2 | Save and quit to the menu, load the world again | Cade turns up beside you within about 10 s and follows. kiln.log: "Cade Hawthorn follows <you> again" | |
| R3 | `legends sidekicks` | Says Cade follows you | |
| R4 | Talk to him, "Go home." (the test role is gone after the reload; a Sidekick who is already yours still listens) | He goes home and his bed is his again (as in 12 and 13) | |

### Bed gone

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| B1 | `legends test sidekick carpenter01`, "Come with me.", and walk him far enough that his bed drops (as in 8) | | |
| B2 | Come back to the base with him following, and break his bed | Another villager's bed stays theirs | |
| B3 | "Go home." | He goes home with no bed. kiln.log: "Cade Hawthorn's bed at … is gone (destroyed or moved); they stay homeless in their base". No other villager loses a bed | |
| B4 | Place a new bed and assign Cade as usual | Works as in the vanilla game | |

### Commands (only if the talk menu shows no topics)

`legends sidekick come carpenter01`, `legends sidekick wait`, `legends sidekick home` do the same as the three topics,
for the player who runs them. If you needed them, say so: then the menu part didn't work.

## Multiplayer (a second player, P2, joins your world)

You (P1) need Cade as above; P2 needs a second villager with the role, e.g. `legends test sidekick hugo_vanderhall`
(any of bard01, alchemist_assistant_01, marianne_reed, gabrielle_fairburn, kaori_conway, hugo_vanderhall,
gunther_galeforth has the talk-menu topics; another villager works through `legends sidekick come <key>`).

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| M1 | P1: Cade "Come with me.". P2 talks to Cade | P2 sees none of the Sidekick topics | |
| M2 | P2 takes the second villager along | Each has their own Sidekick; `legends sidekicks` lists both with the right names | |
| M3 | P1: "Go home." to Cade | Cade goes home; P2's Sidekick keeps following P2 | |
| M4 | P1: Cade "Come with me." again. P1 leaves the world, P2 stays | About a minute later Cade goes home (kiln.log: "<P1> left the world; Cade Hawthorn goes home and comes back to them when they return"), and his bed is his | |
| M5 | P1 joins again | Cade comes to P1 and follows | |

Write OK or what you saw in the Result column, or just tell me. `kiln\logs\kiln.log` has a "sidekick:" line for each
thing a Sidekick does.

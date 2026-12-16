> Old sheet: in 1.0 the system this tests (Sidekicks) moved out of core into the add-ons Liegemen, Lookout and Labor.

# Living Legends Sidekicks test (core 0.0.1-sk.3, sample chapter 0.0.6)

Sidekicks, stage 1 (#19): a villager follows you, waits where you say, goes home, and keeps their bed (#6). Play on
your **test copy** of the world, never your main one. Needs Kiln 0.2.0-dev.31.35 or later (mod API 0.2.32). Since
31.33 Follow and Wait keep his home and bed, Follow wakes a sleeper, and the morning routine no longer takes a follower
away.

Install: drag `living-legends-0.0.1-sk.3.zip` (the core) and `living-legends-sample-0.0.6.zip` (the sample chapter,
with a few Sidekick lines for Cade, and Aunt Braelyn's for stage 2 below) into the Kiln launcher. Start the game, load the test world, stand in Cade's
base.

No chapter makes anyone a Sidekick yet, so the test gives Cade the role for this session with a test command. Commands
go in the Kiln console. The talk menu's topics follow the state about a second late: if a topic you expect is missing,
close the menu and talk again.

The talk screen may stay open after you pick a Sidekick topic (#49: Kiln's "close" does not end it yet). The core waits
for it: he sets out, or is teleported home, once you have closed the talk (Esc), and at the latest 30 s after the pick.
Nothing he does moves the talk camera any more.

Before you start, check that Cade has a bed (it doesn't read "unoccupied") and remember which one it is.

## Solo

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| 1 | Talk to Cade (E) | No "Come with me." topic: he is not a Sidekick yet | |
| 2 | `legends test sidekick carpenter01`, then `legends sidekicks` | Says Cade is unlocked and has the sidekick role, and "No Sidekicks out." | |
| 3 | Talk to Cade | "Come with me." is in his menu. "Wait here." and "Go home." are not | |
| 4 | Pick "Come with me." | He answers "Lead the way.". If the talk stays open, he stays put until you close it (Esc); kiln.log: "<you> to Cade Hawthorn: Cade Hawthorn comes with you once the talk ends.". Once it is closed: a Sidekick line shows over his head ("Right behind you, {your name}…"), he walks after you, and kiln.log has "Cade Hawthorn leaves home …" and "<you> to Cade Hawthorn: Cade Hawthorn comes with you." | |
| 5 | Talk to him again | Only "Wait here." and "Go home." (no "Come with me.") | |
| 6 | While he follows, use his Table Saw (craft something) | He does **not** walk to the saw: a Sidekick has no station job | |
| 7 | Walk 100 m out of the base, glide, then use a fast-travel point | He follows, catches up by teleport when far behind, and turns up after fast travel (as in M0 test 4) | |
| 8 | Stay away from the base for 2 minutes | Nothing to see. kiln.log has no "Cade Hawthorn: bed … -> none" line: his bed stays his while he is out | |
| 9 | Pick "Wait here." | He says a wait line and stands where he is. Walk 30 m: he does not follow, wander off, sit down or walk home | |
| 10 | Talk to him | "Come with me." and "Go home." | |
| 11 | Pick "Come with me." | He follows again once the talk is closed. The camera does not jump while the talk is open | |
| 12 | Far from the base (more than about 50 m from his home), pick "Go home." | He stops and says a home line. He is gone about 3 s later, or, if the talk is still open then, as soon as you close it (kiln.log: "Cade Hawthorn goes home once the talk ends"). kiln.log: "Cade Hawthorn is home at …". The camera is fine | |
| 13 | Go back to the base | Cade is home. His bed has him (not "unoccupied"), no house icon over his head, and he crafts. kiln.log: "Cade Hawthorn still has a bed" | |
| 14 | `legends sidekicks` | "No Sidekicks out." | |
| 15 | In the base, "Come with me.", walk 20 m, then "Go home." | He says a home line and walks back home himself (no teleport). kiln.log: "Cade Hawthorn walks home", then "still has a bed" | |

### Night and morning

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| N1 | At night, while Cade sleeps in his bed, `legends sidekick come carpenter01` (you can't talk to a sleeper) | He gets up and follows you | |
| N2 | Keep him following until the morning (wait it out, or sleep in a bed nearby) | When the day starts he keeps following you; his morning routine does not walk him off to his bench | |
| N3 | Pick "Wait here." at night and walk 30 m | He stays standing at the spot; he does not go to bed | |
| N4 | "Go home." | As in 12 or 15. That night he sleeps in his own bed | |

### Reload

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| R1 | `legends test sidekick carpenter01` (the role is for this session only), talk to Cade, "Come with me.", walk 100 m out | He follows | |
| R2 | Save and quit to the menu, load the world again | Cade turns up beside you within about 10 s and follows. kiln.log: "Cade Hawthorn follows <you> again" | |
| R3 | `legends sidekicks` | Says Cade follows you | |
| R4 | Pick "Wait here.", then save and quit, and load the world again | Cade is back at the spot where he waited (he may walk there from home first). kiln.log: "Cade Hawthorn waits for <you> again at …" | |
| R5 | Talk to him, "Go home." (the test role is gone after the reload; a Sidekick who is already yours still listens) | He goes home and his bed is his (as in 12 and 13) | |
| R6 | `legends test sidekick carpenter01`, take him along 100 m out of the base, "Wait here.", then fast-travel far away (another region) and stay there a minute | Nothing to see | |
| R7 | Travel back to where he waits | He is at his spot when you get there, and stays. If his hold went while he was out of the world, kiln.log has "Cade Hawthorn waits for <you> again at …" within a few seconds of his coming back into it. "Go home." to finish | |

### Home and bed check

When a Sidekick comes home the core checks that his home and his bed are the ones he left with. With Kiln 0.2.0-dev.31.32
and later they always are; if one moved, the core puts it back and kiln.log has a **warning** with "a Kiln regression".
Tell me if you ever see one.

When the home was put back, the bed is asked for only once the home reads back on both sides (#51). If it does not
within 5 s, kiln.log says "home put-back has not landed: … his home reads …, the survivor roster's …; asking for the bed
anyway". 3 s after the bed, the home is looked at once more: "home put-back did not hold: …" means the game moved it
again. Copy those lines into #51.

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| H1 | After any of the tests above, search kiln.log for "Kiln regression" | Not there | |
| H2 | Also search it for "was taken meanwhile" (rare: another survivor took the bed in the moment the core gave it back) | If it is there, the villager it names still has that bed, and the Sidekick is homeless in his base: give him a bed as usual. Nobody lost a bed | |
| B1 | `legends test sidekick carpenter01`, "Come with me." | He follows | |
| B2 | In the base, break his bed while he follows | Another villager's bed stays theirs | |
| B3 | "Go home." | He goes home with no bed. kiln.log: "Cade Hawthorn's bed at … is gone (destroyed or moved); they stay homeless in their base". No other villager loses a bed | |
| B4 | Place a new bed and assign Cade as usual | Works as in the vanilla game | |

### Commands (only if the talk menu shows no topics)

`legends sidekick come carpenter01`, `legends sidekick wait`, `legends sidekick home` do the same as the three topics,
for the player who runs them, and log the same "<you> to <villager>: …" line as the topics. If you needed them, say
so: then the menu part didn't work.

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
| M5 | P1 joins again | Cade comes to P1 and follows. kiln.log: "Cade Hawthorn comes back to <P1>" | |
| M6 | P1: Cade "Come with me.". P1 leaves and joins again within half a minute | Cade does not go home; he follows P1 again once P1 is back. kiln.log: "Cade Hawthorn follows <P1> again" | |

Write OK or what you saw in the Result column, or just tell me. `kiln\logs\kiln.log` has a "sidekick:" line for each
thing a Sidekick does.

# Stage 2: fighting, role buffs and biome lines (#32)

A Sidekick who can fight fights beside you while you are in a fight, and follows as before once it is over. While she
follows you and is near, you have her role's buff, and now and then she says something about where you are.

**Restart the game** after installing: the core gives the six fighting Sidekicks a combat body before the game starts.
Before you start, look in kiln.log for `boot: villager combat: game:npc_workshop_carpenter_assistant_01 ... gets a
combat body from mod living-legends` and the same line for `game:townsfolk_male_villager_06_hugovanderhall`. If they are
not there, tell me and skip F1 to F9.

The fighter for these tests is **Aunt Braelyn** (she is on the player's skeleton; Cade can't fight). If she is posted as
a Vanguard from the Vanguards test, stand her down first. Then: `legends test sidekick carpenter_assistant_01`, talk to
her and pick "Come with me.". She answers "Lead on, {your name}. …".

### Fighting

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| F1 | `legends sidekicks` | Braelyn follows you; "fights when they do"; "role buff 0x8e1bfb65 on". If it says "can't fight: villager combat is off on this Kiln: <reason>" instead, copy the line into #52 and skip F2 to F12 (kiln.log has the same reason in a warning) | |
| F2 | Walk up to a hostile (a wolf, a scavenger) and hit it | Within a moment she fights it with two daggers. kiln.log: "Aunt Braelyn fights beside <you> (DualDaggers)" | |
| F3 | Next time, let a hostile hit you first without swinging | She joins in the same way | |
| F4 | Stand next to her while she fights | Her hits never land on you | |
| F5 | Kill it (or run from it) and wait about 15 s | kiln.log: "the fight is over", "stands down from the fight", "follows <you> again after the fight". She walks after you as before | |
| F6 | Fight more than about 60 m from her home (out in the wild), then let it go calm | She follows you again. She does **not** vanish home or walk off home | |
| F7 | Let her go down in a fight (stand back and let the hostiles hit her) | She lies down about 20 s, gets up and fights on (kiln.log "Fighting -> Downed", then "Downed -> Fighting (Recovered)"). After the fight she follows you. She never dies | |
| F8 | In a fight, talk to her (E) | Write down whether her menu opens. If it does: "Wait here." and "Go home." are there | |
| F9 | In a fight, pick "Wait here." (or `legends sidekick wait`) | She stands down as soon as the order is taken and holds her position. kiln.log: "stands down from the fight". Walk 30 m: she stays | |
| F10 | "Come with me.", start another fight, then "Go home." (or `legends sidekick home`) | She stops fighting, says a home line and goes home (as in 12 or 15) | |
| F11 | `legends test sidekick carpenter01`, take Cade along, start a fight | Cade does not fight; he keeps following. kiln.log, once: "Cade Hawthorn has no combat body in this start …; follows without fighting" | |
| F12 | After F1 to F10, search kiln.log for "(Refused" (Kiln took her order and the game refused her switch later, e.g. getting up after F7) | Rare. If it is there, the next "sidekick:" line says she "follows <you> again after the fight", and she does: she never stands still while you fight on. She fights again at a hit 10 s or more later | |

No hostile handy? `legends test escort 60` makes your following Sidekick fight beside you for 60 s as in a fight (no
enemy to hit, so she just escorts you), then F5 follows. Use it for F8 to F10 too.

**Long glides (#34, fixed in Kiln 0.2.0-dev.31.34):** she walks after you while you glide or fall and is brought to you
once you have landed, never in mid-air. Follow and the fight's escort both work so.

### Role buffs

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| B1 | Braelyn follows you | Within 2 s Tower ("Incoming physical damage is reduced.") is in your buff bar. kiln.log: "requested role buff 0x8e1bfb65 for <you>" | |
| B2 | `legends test song` | Within 2 s Tower goes and Healing Over Time comes (her two buffs take turns, 5 minutes each). Run it again: Tower is back | |
| B3 | "Wait here." | The buff goes (kiln.log "role buff … off <you>") | |
| B4 | Walk about 35 m away from her, then `legends sidekick come carpenter_assistant_01` | No buff while she is more than 30 m away; it comes once she is within 30 m. Kiln's Follow may bring her to you at once from a Wait (a teleport, #49): then the buff comes within 2 s of her arriving. Write down whether she walked or was teleported | |
| B5 | "Go home." | The buff goes | |
| B6 | Take her along again, then take Cade instead (`legends test sidekick carpenter01` if F11 was not run, then `legends sidekick come carpenter01`) | Her buff goes when she goes home; Cade has none | |
| B7 | Wait about 10 minutes with her following | The buff stays on the whole time, never gone for a moment (Kiln renews it every 10 s; kiln.log may show nothing, or Tower and Healing Over Time taking turns) | |
| B8 | With her following and her buff on, die (fall, or let a hostile kill you) and respawn | Within ten seconds or so of the respawn the buff is back while she is near you | |
| B9 | Same buff from a Vanguard and a Sidekick: post Braelyn as a Vanguard (TEST-VANGUARDS.md 2 to 4). In the installed mod's `legends/sample.json`, give Cade `"buffs": [ "0xefc72030" ]` in his `sidekick` block, `legends reload`, then `legends test sidekick carpenter01` and take Cade along inside her base | Protective Barrier is on (both hold it) | |
| B10 | Pick "Wait here." to Cade | Protective Barrier stays on (her aura still holds it). kiln.log: "role buff 0xefc72030 off" | |
| B11 | "Come with me.", and walk out of the base with him | It stays on (his buff now). Walk back in, "Go home." to Cade: it stays (her aura). Walk out of the base: it goes. Put the chapter back and `legends reload` | |

### Biome lines

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| L1 | `legends biome` in her base, take her along and stay in that biome two minutes | Write the biome down. She says nothing about it: it is where she set out from | |
| L2 | Walk into another biome she has a line for (`grassland` or `deepforest`) and stay 10 s | She says "Good flat ground. …" or "Look at the timber in these trees. …" (at most one biome line in 90 s, so wait if she just spoke). kiln.log: "Aunt Braelyn comes into <biome>: …" | |
| L3 | Walk back and forth over a biome border a few times quickly | No line for each crossing | |
| L4 | `legends test biomeline` a few times | A line each time; never the same line twice in a row. kiln.log says which kind | |
| L5 | Keep her following 10 minutes, no fights | Now and then (every 5 to 10 minutes) one of "My knees know every hill …", "Mind your footing, {your name}." or her biome's line | |
| L6 | During a fight | No biome lines | |

### Place lines

The sample gives her one line for each kind of the game's named places: `region`, `dungeon`, `pointofinterest`.

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| P1 | `legends place` in her base | The place you stand in and its kind ("<name>: region"), or "in no named place". Write it down | |
| P2 | With her following, `legends test placeline` (stand in a named place first if P1 said none) | She says the line for that kind with the place's name in it, e.g. "I don't like Hollow Halls. …" in a dungeon. kiln.log: "Aunt Braelyn comes into <name> (<kind>): …" | |
| P3 | Walk (or glide) with her into another named place (`legends place` says it changed: a village, a camp, a region next door) and stay 10 s | Her line for its kind comes first, before any biome line, even if the biome changed too (at most one line in 90 s, so wait if she just spoke) | |
| P4 | Walk back and forth over the edge of a place a few times quickly | No line for each crossing | |
| P5 | Walk back into the place she last spoke about | Nothing new for it | |

### Reload

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| RR1 | `legends test sidekick carpenter_assistant_01`, take her along, save and quit, load again | She follows you again (as in R2) and the buff is on within a few seconds | |
| RR2 | Start a fight, then save and quit in it, load again | She follows you (a fight is not saved), and fights again at the next hit | |
| RR3 | Edit the sample chapter's `legends/sample.json` in the installed mod: in her `sidekick` block put `"fight": false`. `legends reload` | `legends sidekicks` says "fighting off (chapter)"; she no longer fights. Put it back and `legends reload`: she fights again | |

## Stage 2 with two players

P1 takes Braelyn as above. P2 takes Hugo: `legends test sidekick hugo_vanderhall`, "Come with me." (Hugo fights with
two daggers; the sample has no buffs or lines for him).

| # | What you do | What should happen | Result |
| --- | --- | --- | --- |
| MM1 | P1 hits a hostile, P2 stands away from it | Braelyn fights; Hugo keeps following P2 | |
| MM2 | P2 gets hit | Hugo fights beside P2 | |
| MM3 | Both look at their buff bars | Only P1 has Tower | |
| MM4 | P2 leaves the world during a fight | Hugo stands down. About a minute later he goes home (as in M4), and comes back to P2 when P2 joins again | |

On a dedicated server run F1 to F5, B1 to B3, L4 and P1 to P2 again, typing every command in chat with a leading `/`.
There the place names are English (with Kiln's catalog on the server) or made from the game's names.

`legends test escort [seconds]`, `legends test song`, `legends test biomeline` and `legends test placeline` are test
commands (admin): they act on the Sidekick of the player who runs them.

# Results (2026-11-29 and 2026-11-30, Marshall, solo world)

Core 0.0.1-m1.26, sample chapter 0.0.6. Solo 1 to 14 on Kiln 0.2.0-dev.31.35, everything after on 0.2.0-dev.32.1. A
fresh copy of the pre-Legends save. Commands went through Kiln's console command folder. Multiplayer, stage 2 with two
players and the dedicated-server pass are not run yet. To be updated after #48 and #52.

**Filed from this run:** #48 (Follow from a bed), #49 (talk stays open, camera), #50 (Follow out of reach), #51 (home
moves when a catch-up lands in a base), #52 (villager combat off), #53 (small things).

### Stage 1

| # | Result |
| --- | --- |
| 1 to 7 | OK |
| 8 | OK. No "bed … -> none" line while he was out |
| 9 to 11 | OK. At 11 the camera jumped: picking "Come with me." from Wait teleports him 0.24 m onto his own spot while the talk is still open (#49) |
| 12 | OK on what he does. The talk stays open after the pick, so the trip-home teleport dragged the camera and left it broken until a reload (#49) |
| 13 to 15 | OK. 15: "walks home", no teleport, "still has a bed" |
| N1 | **Fails.** `legends sidekick come` wakes him; he stands on his bed and never follows (held awake the whole time, no follow line). Woken from the ground with no bed, he follows fine (#48) |
| N2, N3 | Blocked by N1 |
| N4 | OK. Home and straight back to sleep |
| R1 | OK. Follows with a 4 to 9 s start delay each time the player moves off (#45). Stops short of some bridges, ladders, jump-up platforms and spiral stairs and drifts toward home (#50) |
| R2 | OK. "follows Ryrin again" 6 s after the load |
| R3 | OK |
| R4 | OK on the spot. "Come with me." is gone after the reload because the test role is (#53) |
| R5 | **Fails.** Home again, but the R2 catch-up had landed him at a Flame Altar and made it his home. The core caught it ("a Kiln regression: putting it back") but the bed give-back was refused (BedOutOfHomeRange) and the home stayed moved. Fixed by hand with the summoning staff (#51) |
| H1 | **Fails** (see R5). Braelyn showed it too, after a fast-travel catch-up into her own base; that time the core put both back |
| B1 to B4 | OK. B3: "is gone (destroyed or moved); they stay homeless in their base" |

### Stage 2

Combat bodies load for Braelyn and Hugo at boot, but Kiln reports villager combat unavailable on 31.35 and 32.1, so
no Sidekick fights (#52).

| # | Result |
| --- | --- |
| F1 | OK, but "fights when they do" is shown while fighting is off (#52) |
| F2 | **Fails.** She stands still; `legends test escort` says she does not fight (#52) |
| F3 to F11 | Blocked by #52 |
| B1 to B3 | OK |
| B4 | Can't run as written: `legends sidekick come` from Wait teleports her straight to the player, so there is no walk-up without the buff |
| B5 to B7 | OK. B7: Tower stayed on over 10 minutes. kiln.log shows the buff taken off and put back every few seconds in bursts; the buff bar doesn't show it (the stopgap #46 replaces) |
| L1 to L5 | OK. L2: "Look at the timber in these trees. Cade would weep." L5: one idle line in 10 minutes |
| L6 | Blocked by #52 |
| RR1 | OK. Follows 5 s after the load, buff 2 s later, home and bed unchanged (the catch-up landed in open woods) |
| RR2 | Blocked by #52 |
| RR3 | OK on the status ("fighting off (chapter)", then "fights when they do" after putting it back). Not fighting itself is blocked by #52 |

Bed loss seen once more: Braelyn lost her bed (not her home) one second after "Wait here." about 5 km from base; the
game let Marshall reassign it at base. A following Sidekick leaves no footprints in sand (cosmetic, parked).

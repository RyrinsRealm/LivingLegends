# Interview: Living Legends 1.4.0 Story and speech

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-29 10:49 -05:00 · asked
question: Core 1.4.0 has six parts plus Cade's remake. Ship it as one release or two?
suggested: Two: 1.4.0 story and speech (contract 1.6), then 1.4.1 walking plus Cade's remake (contract 1.7), before Labor
option: One release, 1.4.0, with everything, built and tested in two rounds
option: One release, 1.4.0, everything in one spec
why: Walking has the least Kiln proof, and Labor is the first mod that needs it.
plan: Q1

### Q1 · 2026-12-29 11:19 -05:00 · answered
answer: Two: 1.4.0 story and speech (contract 1.6), then 1.4.1 walking plus Cade's remake (contract 1.7), before Labor
by: Owner

### Q2 · 2026-12-29 11:19 -05:00 · asked
question: Lines that change by side or story step: should core keep the lines system and grow it, or hand it to Lore?
suggested: Core keeps it and grows it; Lore writes its lines as chapter files, as now
option: Hand it to Lore: core keeps today's lines unchanged, and Lore builds its own conditions
why: Several Living mods speak through the same villagers, so one place should pick who speaks and when.
plan: Q2

### Q2 · 2026-12-29 12:20 -05:00 · answered
answer: Core keeps it and grows it; Lore writes its lines as chapter files, as now
by: Owner

### Q3 · 2026-12-29 12:20 -05:00 · asked
question: Story flags are per player, and each flag name takes one of core's 128 places with Kiln, shared by every Living mod. Where should core keep them from 1.4.0?
suggested: In the world's save, under each player: no cap, settable while the player is offline; old flags copied over once at each player's next join; same calls as now
option: Keep them in Kiln's per-player values, capped at about 120 names for all mods together
option: Kiln's values for the first 100 names, then the world's save
why: It touches every save with a story flag in it, and decides how many story steps Lore and later mods can have.
plan: Q3

### Q3 · 2026-12-29 12:21 -05:00 · answered
answer: In the world's save, under each player: no cap, settable while the player is offline; old flags copied over once at each player's next join; same calls as now
by: Owner

### Q4 · 2026-12-29 12:21 -05:00 · asked
question: Your side in the feud is one per world today. With story choices per player, what happens to it?
suggested: Each player gets a side of their own, kept with their flags; the old world side stays for old saves and chapters, and an existing world gives its side to each player there once; side: lines follow the player's own side
option: Each player gets a side of their own; the old world side stays only for old chapters, copied to nobody
option: The side stays one per world; only flags are per player
why: It touches saves, and decides whether one player's choice can lock a friend out of the other side's lines and quests.
plan: Q4

### Q4 · 2026-12-29 12:22 -05:00 · answered
answer: Each player gets a side of their own, kept with their flags; the old world side stays for old saves and chapters, and an existing world gives its side to each player there once; side: lines follow the player's own side
by: Owner

### Q5 · 2026-12-29 12:23 -05:00 · asked
question: A villager's bubble is one bubble that every player near him sees. How should a line that depends on a player's own side or flags work in co-op?
suggested: Hold for a proof step: greetings and goodbyes picked per player; chatter and Legends.Say lines that depend on a player play only when every player near matches; a 1.4.0 test step must show two players getting different greetings
option: Limit to what Kiln documents: use the nearest player's story for every line
option: Per-player conditions on greetings and goodbyes only; chatter can't use them
option: Drop per-player lines
why: It sets how core picks lines, what the when format allows, and the co-op test steps.
kiln-limit: yes
plan: Q5

### Q5 · 2026-12-29 12:23 -05:00 · answered
answer: Hold for a proof step: greetings and goodbyes picked per player; chatter and Legends.Say lines that depend on a player play only when every player near matches; a 1.4.0 test step must show two players getting different greetings (owner: use your picks for the rest)
by: Owner

### picks · 2026-12-29 12:23 -05:00
The owner said to use the lead's picks for the rest.

### Q6 · 2026-12-29 12:23 -05:00 · asked
question: (1.4.1) Two mods want the same villager at once. Who gets him?
suggested: The newer ask waits and hears 'taken by <mod>'; a short scene borrows him from a job and core sends him back; a job never takes him from a scene
option: First come, first served; the second ask is refused
option: A number per ask; the higher one takes him and the lower one is told
why: Core owns every walk, so this decides what Labor and Lore can count on.
plan: Q6

### Q6 · 2026-12-29 12:23 -05:00 · answered
answer: The newer ask waits and hears 'taken by <mod>'; a short scene borrows him from a job and core sends him back; a job never takes him from a scene
by: picks

### Q7 · 2026-12-29 12:23 -05:00 · asked
question: (1.4.1) Walking a villager to a spot: not seen in your game, and paths exist only near players. How should core handle it?
suggested: Hold for a proof step: one test build walks a villager to a taught spot, holds him and sends him home, solo and on the server; core walks only with a player within 30 m, never teleports, never wakes a sleeper, and reports can't reach or nobody near
option: Limit it: build it now and list it under Known Kiln limits as not seen
option: Drop walking and leave it for when Kiln has shown it
why: Walking is Labor's headline feature, and a fail here changes Labor's own spec.
kiln-limit: yes
plan: Q7

### Q7 · 2026-12-29 12:23 -05:00 · answered
answer: Hold for a proof step: one test build walks a villager to a taught spot, holds him and sends him home, solo and on the server; core walks only with a player within 30 m, never teleports, never wakes a sleeper, and reports can't reach or nobody near
by: picks

### Q8 · 2026-12-29 12:23 -05:00 · asked
question: (1.4.1) Who teaches a villager's work spot and the way there, and how?
suggested: The host or a server admin from the Living Legends page (Teach a work spot here, Add a path point), plus a command for each; saved per station with the world; joined players read-only
option: Any player can teach, from their own page
option: Only by command, no buttons on the page
why: It sets the page's buttons, the commands, and the server and joined-player test steps.
plan: Q8

### Q8 · 2026-12-29 12:23 -05:00 · answered
answer: The host or a server admin from the Living Legends page (Teach a work spot here, Add a path point), plus a command for each; saved per station with the world; joined players read-only
by: picks

### Q9 · 2026-12-29 12:23 -05:00 · asked
question: (1.4.1) The camp pack is now tent and bedroll, and the campfire is its own item. Does Cade's remake ship as approved?
suggested: Yes, as approved: Cade remakes the pack (tent and bedroll) for 5 Gold Coins; a lost campfire is yours to craft again; rides with walking in 1.4.1
option: Cade also makes a campfire, at a price of its own
option: Hold the remake for a later core
why: The approved 13 rules and 8 parked tests come back unchanged apart from version and contract pins.
plan: Q9

### Q9 · 2026-12-29 12:23 -05:00 · answered
answer: Yes, as approved: Cade remakes the pack (tent and bedroll) for 5 Gold Coins; a lost campfire is yours to craft again; rides with walking in 1.4.1
by: picks

### Q10 · 2026-12-29 12:23 -05:00 · asked
question: Speech priority: how should one mod's lines outrank another's on the same villager?
suggested: Each line through core carries a number 1 to 10 (default 5); core's lines 5, Larder 10 when it speaks through core; a higher line is never cut off by a lower one; a mod calling Kiln itself is outside this
option: Fixed ranks by kind: needs and warnings, story, work, chatter
why: It sets the new Say and chapter fields, and what Larder 1.4 and Labor can count on.
plan: Q10

### Q10 · 2026-12-29 12:23 -05:00 · answered
answer: Each line through core carries a number 1 to 10 (default 5); core's lines 5, Larder 10 when it speaks through core; a higher line is never cut off by a lower one; a mod calling Kiln itself is outside this
by: picks

### Q11 · 2026-12-29 12:23 -05:00 · asked
question: How should about 100 settings for one mod show on the Living Legends page?
suggested: Named groups that open and close, closed at first, plus a search box above the mod's block; legends set unchanged
option: Groups only, no search box
option: A search box only, no groups
why: It adds a group field to settings and the manifest, tested on the page and in the validator.
plan: Q11

### Q11 · 2026-12-29 12:23 -05:00 · answered
answer: Named groups that open and close, closed at first, plus a search box above the mod's block; legends set unchanged
by: picks

### Q12 · 2026-12-29 12:23 -05:00 · asked
question: (1.4.1) Should villagers walking for Living mods have its own switch on the Living Legends page?
suggested: Yes: Villagers walk for Living mods, off on new and existing worlds; while off, the mod hears walking is off; each mod's own switch still needed
option: No core switch: a villager walks only when a mod's own switch asks
why: It decides whether a player turns walking on in one place or two.
plan: Q12

### Q12 · 2026-12-29 12:23 -05:00 · answered
answer: Yes: Villagers walk for Living mods, off on new and existing worlds; while off, the mod hears walking is off; each mod's own switch still needed
by: picks

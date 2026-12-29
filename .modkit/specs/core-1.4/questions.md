# Question plan: Living Legends core 1.4.0 Story and speech

Thread core-1.4. Written by the spec interviewer, 2026-12-29. 12 questions. Ask in this order.

Asked for (Marshall, through the lead): "start the scope for 1.4" = core 1.4.0, "Story and speech", planned contract 1.6. Scope
from EnshroudedModKit origin/main: MASTER-RELEASE-ORDER step 9 and LEGENDS-CORE-RELEASE-SCHEDULE rows 5 to 13 (story flags per
player in co-op; flags kept when the mod that set them is off; lines by side or flag; one shared survivor-key table; speech
priority, Larder 10 and Legends 5; a long settings list shown grouped; villagers walk to a spot, core owns pathing; rows 11
and 13 answer only), plus Cade's remake (spec core-cade-remake, approved 2026-12-26, tests parked).

Code read (branch claude/core-1.4-spec on main 830b563, core 1.3.0, contract 1.5, Kiln.Sdk 33.34):
- `core\StoryFlags.cs`, `PlayerCounters.cs`, `Api.cs`: per-player story flags already exist (contract 1.0). Each flag name is
  one of core's ModValues counters, saved with the character on that world. Core holds them, so a flag stays while the mod
  that set it is off. Writing needs the player in the game.
- `core\LegendState.cs`: `Side` ("none", "light", "shadow") and `Flags` are per world. `WorkSpots` and `WorkRoutes` are still
  in the save (from the M1 days), but no code on main uses them any more.
- `core\Chapters.cs` and `LivingLegendsMod.cs` 574-790: the lines system (`legends/*.json` from every mod that depends on
  core: greetings, idle, farewells, lines about neighbours, `when` blocks). `when` reads only the world: `side:`, `flag:` and
  `!flag:` look at `State.Side` and the world flags, never a player's own flags. Greetings are a Kiln speech override at
  priority 5 (hard-coded `SpeechPriority`). Idle lines, farewells and `Legends.Say` are `Npcs.Say` bubbles. `Legends.Say(key,
  line)` makes the copy of that villager nearest any player (within 40 m) say one line for 6 s. No priority, no talk topic.
- `core\VillagerKeys.cs`: the 28 survivor keys and their NpcIds (the `_8k_versionN` copies share a key). The class is public,
  but it sits outside `LivingLegends.Api`, so by the contract's "only door" no mod may use it. Larder keeps its own copy
  (`NpcKeys.cs`).
- `core\OptionsWindow.cs`: a mod's settings are one flat list under its heading, with no groups and no search.
- Living Larder `GameSpeech.cs` 79: Larder calls Kiln directly with `speech.Priority = 10`.

Other sources:
- PR 43 (RyrinsRealm/LivingLegends, open since 2026-11-29, built on core 0.0.1-m1.18 and Kiln 31.33): it holds jobs, Sidekicks
  and Vanguards inside core, all of which have since left core. Main kept only its save fields. What carries into 1.4.0 is
  its design and test results, not its code. Carried over: `HoldAt` in place of `Stay`, so his home and bed stay put. A spot
  taught by standing there and pressing "Teach a work spot here", saved per station under "template@x,y,z". The fallback
  order corners, then sides 2.4 m out, then beside it. A notice once per world. No villager sent with no player within
  30 m, and never a sleeper. The route points of m1.21 and m1.24. The test result M1 #12: mid-hold, the game took him back
  near his home, 38 m off. Kiln's `HoldAtWith` KeepHome (32.3, our ask #51) was the answer, and it has never been tried.
  The job logic is Labor's now (its rule 2). PR 43 should be closed once 1.4.0's spec is approved. That's a separate
  decision for the lead to raise, not a spec question.
- Labor 1.0.0 spec (locked) rule 2 and Out of scope: core walks a villager to a spot, holds him there, sends him home and
  remembers taught spots and routes. Labor never moves a villager. Its rule 8 (no shift 21:00 to 06:00), rule 9 ("can't get
  there" → back to his day) and the "can't reach" log lines are what Labor expects core to report.
- LivingLore\LIVING-LORE-KILN-READINESS.md (Kiln 33.4) and Downloads\needs\NEEDS-LivingLore.md rows 1, 2, 8, 9, 11 and
  section 10. Per-player story choices were decided on 2026-12-14 (row 1). Row 2 asks whether `when` stays in core and
  whether it can read per-player flags. Section 10: flags must stay in core when Lore is off. Row 11: camp moments ("1.0.0
  or later").
- NEEDS-LivingLarder rows 4 and 5: about 100 foods, one dropdown each; "Legends.Say has no priority". Row 15: it can ship as
  category sliders only. NEEDS-LivingLabor row 5, NEEDS-LivingLivelihood row 4: what Say does and whether it fits topics.
  NEEDS-LivingLeisure row 15, NEEDS-LivingLiegemen row 11: commands.
- Cade's remake: `.modkit\specs\core-cade-remake\SPEC.md`, 13 rules, written when the camp pack held the fire. Since
  core-1.3-release rules 4 and 6, the pack is the tent and bedroll, and the campfire is an ordinary prop item placed on its
  own. The remake makes "a new <pack's name>", so today it gives back the tent and bedroll only.

Kiln checked: the game runs Kiln 0.2.0-dev.33.42 (`C:\Games\Steam\steamapps\common\Enshrouded\kiln\logs\kiln.log`). Read
in its XML docs (`kiln\host\Kiln.Creatures.xml`, `Kiln.Ui.xml`). Read in Kiln's docs on GitHub main, fetched 2026-12-29:
`modding\villager-walk-and-travel.md`, `services\npc-speech.md`, `modding\npc-dialogue.md`, `services\mod-values.md`,
`services\chat.md`, `modding\limits.md`, `modding\ui-blocks.md`. Also EnshroudedModKit `docs\kiln-capability-index.md`
(33.41), `kiln-update-33.28.md`, `kiln-update-33.33.md`, `_toolchain\docs` (33.4), and `_workspace\MODDING-LIMITS.md` rows
28, 105, 118, 121 and 134. Nexus was not searched in this run (no web search here). Before any kiln-limit question goes to
the owner, the lead should check Nexus for a mod that already walks villagers or picks lines per player
(kiln-limits-check-capability-index).

Kiln facts the questions rest on:
- Per-player greetings and farewells: `SpeechPick.By` lets the host pick a line per player (npc-speech.md, since
  0.2.0-dev.32). It is "static only" and lab-tested, and nothing of it has been seen in a real game. A `Say` bubble (idle
  lines, farewells as core sends them now, `Legends.Say`) shows to everyone near. There is one Say per NPC, and a newer Say
  ends the old one whatever its rank. Priority exists only for overrides (greetings, farewells, the menu's line). A
  vanilla client sees the game's own lines.
- ModValues: 128 definitions per mod (mod-values.md, Limits). Every flag name is one definition, so all Living mods
  together get fewer than 128 flag names per world.
- Walking: `Villager.WalkTo(point, radius)` (since 33.3) walks only, never teleports, goes at most 200 m, and reports Arrived,
  NoGrid, Unreachable, Stalled, Busy, Superseded, Interrupted or Gone. Another mod's walk on the same villager gets Busy.
  `HoldAt`, `HoldAtWith` (KeepHome) and `Release` are in 33.42. The path grid exists only near players, and Kiln's paths are
  walking routes only (no jumps, doors or swimming, limits.md). A hold keeps him awake, at night too. WalkTo has never been
  seen in Marshall's game. HoldAt was seen at Kiln 31.33, with the drift home. Neither has been tried on the dedicated server.
- Settings page: `UiDraw.CollapsingHeader`, `TreeNode`, `BeginTabBar` and `SearchField` are in Kiln.Ui 33.42. Our page has
  used none of them.
- Commands: each mod registers its own with Kiln (`Commands.Register`). They belong to that mod and go when it unloads.

Standing answers (project memory has no standing-rule ids, so the memory file names are used, as in earlier plans):
release-test-setups (solo and the dedicated server, not asked), no-native-plugins (Kiln's API only, never offered),
living-legends-project-rules (every system starts off, on existing worlds too; ask before any outside send),
kiln-limits-check-capability-index, core-cade-kit-spec (the remake's approved answers stand: Cade only, 5 Gold Coins, a talk
topic and no workshop recipe, any time, its own switch `remake`), release-order-source (order, not dates),
legends-item-pipeline (a mod that is off loses its placed things; never promise otherwise).

Settled and not asked:
- Contract 1.6 and core 1.4.0. `Legends.Has` gains one name per part. Mods built for 1.0 to 1.5 run unchanged: `Legends.Side`,
  `HasFlag`, `SetFlag(flag, on)`, `Flags.Get`, `SetFlag(playerKey, ...)`, `Say(key, line)`, the `when` forms and the
  chapter format all keep working as they do now (add-only).
- Survivor keys (row 8): core puts the table behind the door, read-only. That means a key for an NpcId, the name for a key,
  and every key (for example `Legends.Villagers.KeyOf`, `NameOf`, `All`), with the 28 keys exactly as `VillagerKeys.cs` has
  them. Mods adding keys of their own waits for the first mod with an NPC of its own (Lore's Thomas is "later").
- Row 11, answered in CONTRACT.md: `Legends.Say` is one bubble over the nearest copy of that villager within 40 m of a player,
  for 6 s, seen by everyone near. It is not a talk topic. Talk topics are Kiln's `Npcs.Topics` or `dialogues` data, which a
  mod adds itself (Labor's "Work here", Livelihood's merchant). Kiln shares the 16 places per villager between mods.
- Row 13, answered in CONTRACT.md: each mod registers its own console commands with Kiln. Core adds no registration. Core's
  `legends set <mod>:<name>` already sets any registered setting.
- Story flags stay with core when the mod that set them is off (row 6), as now. The spec gets an offline test and an in-game
  step for it (the setting mod turned off and on again in a backed-up test world).
- Every in-game step has a command the lead fires, and nothing waits on game time. A villager's walk happens in real time, so
  no skip command is needed for it. Night and sleep rules get a test command that sets the hour, as `legends test time` did
  in M1.

## Q1
question: Core 1.4.0 has six parts plus Cade's remake. That's more than 1.3.0, which took eight test builds. Should it ship as one release, or as two?
suggested: Two. Core 1.4.0 is story and speech (flags, lines, survivor keys, speech priority, grouped settings), which is what Lore and Larder Thirst need. Core 1.4.1 is villagers walking to a spot plus Cade's remake (contract 1.7), before Labor. Each gets its own spec and test, and no later core changes its number
option: One release, 1.4.0, with everything, built and tested in two rounds
option: One release, 1.4.0, everything in one spec
why: It decides what this spec holds and what its test covers. Walking is the part with the least Kiln proof, and Labor is the first mod that needs it.
kiln-limit: no (checked: walking's own limits are Q7; contracts 1.0 to 1.2 already came in patch releases 1.0.2 to 1.0.4)
standing: release-order-source (Lore 1.0 and Larder 1.4 come before Labor 1.0; order, not dates)

## Q2
question: Lines that change by side or story step: should core keep the lines system and grow it, or hand it to Lore?
suggested: Core keeps it and grows it. Larder, Labor, Lanterns and Landscape all speak through the same villagers, so one place picks who speaks and when. Lore writes its lines as chapter files, as now
option: Hand it to Lore: core keeps today's lines unchanged, and Lore builds its own conditions
why: It decides whether per-player conditions, priority and the chapter format are core work in this spec, or left to Lore's spec.
kiln-limit: no (checked: core's Chapters.cs and LivingLegendsMod.cs lines; npc-speech.md, one override per mod and NPC)
standing: none

## Q3
question: Story flags are kept per player, and each flag name takes one of core's 128 places with Kiln, shared by every Living mod. Where should core keep them from 1.4.0?
suggested: In the world's save, under each player: no cap, and a flag can be set while that player is offline. At each player's next join, core copies their old flags over once, and every mod reads and writes them through the same calls as now
option: Keep them in Kiln's per-player values, capped at about 120 names for all mods together
option: Kiln's values for the first 100 names, then the world's save
why: It touches every save that has a story flag in it, and it decides how many story steps Lore and later mods can have.
kiln-limit: no (checked: Kiln mod-values.md Limits, 128 definitions per mod, ids at most 64 characters; a write needs the character in the game. Core's world save, WorldData "legends", already keeps the camps and the owed packs)
standing: none (Lore's needs row 1: per-player story choices were decided 2026-12-14, so per world is not offered)

## Q4
question: Your side in the feud is one per world today: the first feud quest anyone accepts sets it for everyone. With story choices per player, what happens to it?
suggested: Each player gets a side of their own (none, light or shadow), kept with their story flags. The old world side stays for old saves and chapters, and an existing world gives its side to each player there once. `side:` lines follow the player's own side from 1.4.0
option: Each player gets a side of their own, and the old world side stays only for old chapters, copied to nobody
option: The side stays one per world; only flags are per player
why: It touches saves, and it decides whether one player's choice can lock a friend out of the other side's lines and quests.
kiln-limit: no (checked: LegendState.Side and Holds() in LivingLegendsMod.cs; Lore readiness DESIGN CALL, line 53)
standing: none (Lore's needs row 1: per player, decided 2026-12-14)

## Q5
question: A villager's bubble is one bubble, and every player near him sees it. How should a line that depends on a player's own side or flags work in co-op?
suggested: Greetings and goodbyes are picked per player, so each player sees the line for their own story. Chatter and Legends.Say lines that depend on a player play only when every player near him matches. Held until a 1.4.0 test step shows two players getting different greetings
option: Use the nearest player's story for every line
option: Per-player conditions only on greetings and goodbyes; chatter can't use them
why: It sets how core picks lines, what the when format allows, and the co-op test steps.
kiln-limit: yes (checked: Kiln npc-speech.md on GitHub main, SpeechPick.By since 0.2.0-dev.32, "static only" and lab-tested, never seen in a real game; one Say per NPC, seen by everyone near; vanilla clients see the game's own lines; game on Kiln 0.2.0-dev.33.42) Offer: limit to what Kiln documents, hold the per-player pick for a 1.4.0 proof step, or drop per-player lines
standing: none

## Q6
question: Two mods may want the same villager at once: Labor sends him to a station, and Lore walks him to a camp scene. Who gets him?
suggested: The newer ask waits, and the mod hears "taken by <mod>". A mod may say its ask is a short scene. A scene borrows him from a job and core sends him back to the job when it ends. A job never takes him from a scene
option: First come, first served, always; the second ask is refused
option: A number per ask, as with speech priority; the higher one takes him and the lower one is told
why: Core owns every walk, so this rule decides what Labor and Lore can count on, and it's hard to change once mods build on it.
kiln-limit: no (checked: villager-walk-and-travel.md, "a second walk from your mod replaces the first; a walk from another mod gets Busy". Every walk goes through core, so core decides)
standing: none

## Q7
question: Walking a villager to a spot: Kiln can do it on paper, but nobody has seen its walk in your game. And the game's paths exist only near players. How should core 1.4 handle it?
suggested: Held for a proof step first, as Labor's spec does: one test build walks a villager to a taught spot, holds him and sends him home, solo and on the server. In the build, core walks him only while a player is within 30 m, never teleports him, never wakes a sleeper, and tells the mod "can't reach" or "nobody near" when it can't
option: Limit it: build it now as above, and list it under Known Kiln limits as not seen
option: Drop walking from 1.4 and leave it for when Kiln has shown it
why: Walking is Labor's headline feature, and a fail here changes Labor's own spec.
kiln-limit: yes (checked: Kiln.Creatures.xml 33.42, Villager.WalkTo since 33.3, HoldAt, HoldAtWith KeepHome since 32.3, Release; villager-walk-and-travel.md, walking only, at most 200 m, "never teleports"; GoTo "finds its way with the path grid, which exists near players"; limits.md, no jump, door or swimming moves; PR 43's M1 test #12, a held villager drifted 38 m home on Kiln 31.33; WalkTo not seen in a client and nothing tried on the dedicated server) Offer: limit the spec, hold for a proof build, or drop it
standing: no-native-plugins (Kiln's walk only, no route of our own)

## Q8
question: Who teaches a villager where to stand at a station, and the way there, and how?
suggested: The host, or an admin on a server, from the Living Legends page: stand on the spot, press "Teach a work spot here", and add path points on the way with "Add a path point". There's also a command for each, so the lead can fire them in a test. Saved with the world per station; move the station and it's taught again. Joined players see the page read-only, as now
option: Any player can teach, from their own page
option: Only by command, no buttons on the page
why: It sets the page's buttons, the commands, and what the server and joined-player steps check (PR 43 taught for the host only).
kiln-limit: no (checked: villager-walk-and-travel.md, "a menu or client tick has no authority to start a walk", so a joined player's teach needs a message to the server; OptionsWindow.cs, "The host sets these")
standing: none

## Q9
question: Cade's remake was approved when the camp pack held the fire. Now the pack is the tent and bedroll, and the campfire is its own item. Does the remake ship as approved?
suggested: Yes, as approved: for 5 Gold Coins Cade remakes the pack (tent and bedroll). A lost campfire is yours to place or craft again like any other fire. It rides with walking (Q1), on the contract that release keeps
option: Cade also makes a campfire, at a price of its own
option: Hold the remake for a later core
why: It decides whether the approved 13 rules and 8 parked tests come back unchanged, apart from the version and contract pins.
kiln-limit: no (checked: core-cade-remake Known Kiln limits, talk topics proven in game, MODDING-LIMITS 118; the topic's call and predicate are untried and stay listed there)
standing: core-cade-kit-spec (Cade only, 5 Gold Coins, talk topic not a workshop recipe, any time, switch `remake` off; not asked again)

## Q10
question: Speech priority: how should one mod's lines outrank another's on the same villager?
suggested: Each mod's lines through core carry a number from 1 to 10 (5 if it gives none). Core's own chapter lines are 5, and Larder uses 10 when it speaks through core. A higher line is never cut off by a lower one while it shows. A mod that calls Kiln itself is outside this, and the contract says so
option: Fixed ranks core sets by kind: needs and warnings, then story, then work, then chatter
why: It sets the new Say and chapter fields, and what Larder 1.4 and Labor can count on.
kiln-limit: no (checked: npc-speech.md, Priority exists for overrides only; a newer Say ends the old one whatever its rank, so core can only rank the lines that go through core)
standing: none

## Q11
question: Larder 1.4 wants a spoil timer for each of about 100 foods. How should a long list of settings show on the Living Legends page?
suggested: A mod can put its settings into named groups (Meat, Vegetables, ...), each one a heading you open and close, closed at first. Above the mod's block is a search box that shows only the settings whose names match. `legends set` reaches each one by name as now
option: Groups only, no search box
option: A search box only, no groups
why: It adds a group field to settings and the manifest, and the page and validator test it.
kiln-limit: no (checked: Kiln.Ui.xml 33.42, UiDraw.CollapsingHeader, TreeNode, BeginTabBar, SearchField; not yet used on our page, so each is a test step)
standing: none

## Q12
question: Every system gets its own switch. Should villagers walking for Living mods have a switch of its own on the Living Legends page?
suggested: Yes: "Villagers walk for Living mods", off on new and existing worlds. While it's off, core tells the asking mod "walking is off", and nobody moves. Each mod's own switch, like Labor's station-jobs, still has to be on as well
option: No core switch: a villager walks only when a mod's own switch asks for it
why: It decides whether a player turns walking on in one place or two, and what a mod hears while it's off.
kiln-limit: no (checked: core's `lines` and `whatsnew` switches, LegendsConfig [Synced])
standing: living-legends-project-rules (every system starts off, on existing worlds too)

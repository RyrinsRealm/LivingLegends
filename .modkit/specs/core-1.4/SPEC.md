# Living Legends 1.4.0 Story and speech

## What it is
Core 1.4.0, integration contract 1.6. Each player gets their own story in a world: story flags and a feud side are kept in
the world's save under each player, with no cap. What 1.3.0 kept is copied over once, at each player's next join (Q3, Q4).
Core keeps the lines system and grows it (Q2): `when` blocks can read the player's own side and flags. Greetings and
goodbyes are picked for each player. Chatter and `Legends.Say` lines that depend on a player play only when everyone near
matches, and the per-player pick is held for a two-player proof step (Q5). Every line through core carries a priority from
1 to 10 (Q10). A long settings list shows in groups that open and close, with a search box (Q11). The survivor keys are
behind the door, read-only. Walking and Cade's remake are core 1.4.1 (Q1).

## Rules

### Story flags and sides (Q3, Q4)
1. Story flags move into the world's save. `LegendState` gains `Story`, a `Dictionary<string, PlayerStory>` by player key
   (`Legends.PlayerKey`). `PlayerStory` (namespace `LivingLegends`) holds `Flags` (`Dictionary<string, long>`), `Side`
   (`"none"`, `"light"` or `"shadow"`, `"none"` when new) and `Copied` (bool). `StoryFlags` reads and writes there through
   an internal constructor `StoryFlags(Func<LegendState?> world)`. While no world's data is open it uses its own memory,
   as now. Setting a flag to 0 takes it out of the save. There is no cap on names, and nothing is written to Kiln's
   ModValues for a story flag from 1.4.0. (Q3)
2. Same calls as now (Q3): `Legends.Flags.Get(playerKey, flag)`, `Legends.Flags.Names`, `StoryFlags.IsValidName` and
   `Legends.SetFlag(playerKey, flag, value)` keep their signatures and their name rule. `SetFlag` now works for a player
   who isn't in the game, since nothing goes through Kiln. `StoryFlags.Set` stays internal, so core is still the only
   writer. The world flags (`HasFlag`, `SetFlag(flag, on)`) don't change.
3. The one-time copy (Q3, Q4): `StoryFlags.CopyOnce(playerKey, oldFlags)` (internal) runs once per player per world, when
   the player joins and, for players already in the game, when the world's data opens or core is hot-reloaded. It copies
   every old non-zero `flag.<name>` value that 1.3.0 kept as a ModValue (read with `PlayerCounters.Get` for each
   `flag.` id in `LegendState.Counters`), except names the player's story already has: what 1.4.0 holds wins. It gives
   the player the world's `Side` when their own side is still `"none"`. Then it sets `Copied`, and from then on it
   returns false and changes nothing, so a flag cleared later never comes back. kiln.log gets one line per copy:
   `story: <player name> copied <n> flags and side <side>`. A player's flags read 0 and their side `"none"` until their
   copy has run.
4. A side per player (Q4): `Legends.SideOf(playerKey)` (string) and `Legends.SetSide(playerKey, side)` (bool: false while
   no world runs or for a side that isn't none, light or shadow, with the reason in kiln.log; it never throws). The store's
   `StoryFlags.SideOf` is public, `StoryFlags.SetSide` internal and answers `(false, "<side> is not none, light or
   shadow")`. `Legends.Side` and `LegendState.Side` stay as the old world side, for old saves, old chapters and mods
   built before 1.6, and core never changes it except with `legends side world`.
5. Old saves load unchanged, and the copy never deletes (save safety): a 1.3.0 `legends` save reads with an empty
   `Story` and every other field as it was, and is written back with all of them. The old ModValues stay where they are,
   never written again. Migration risk, said plainly in the README's Known issues and the CHANGELOG: **going back to
   1.3.0 after playing on 1.4.0** brings back the flags as they were before 1.4.0, and core 1.3.0 drops what 1.4.0 kept
   per player (sides and flags set since) the next time it saves. Nothing else in the save is touched. Every test of this
   spec starts from a backup of the world (step A), and the lead puts the backup back at the end (step M).

### Lines for each player (Q2, Q5)
6. Conditions (Q2, Q4): `LineCondition.Holds(condition, world, player)` reads `side:<x>` from the player's own side, and
   the new `story:<name>` (not 0), `!story:<name>` (0), `story:<name>=<n>` and `story:<name>>=<n>` from the player's own
   flags. `flag:<name>` and `!flag:<name>` still read the world flags. Anything else is false, as now.
   `LineCondition.IsPerPlayer(condition)` is true for the `side:` and `story:` forms.
7. Everyone near must match (Q5): `LineCondition.HoldsForAll(condition, world, near)` is true for a world condition when
   it holds, and for a per-player one only when it holds for every player within 40 m of that villager (and false with
   nobody near). `LinePicker.PoolFor(lines, kind, world, near)` ("greetings", "farewells" or "idle") gives the base lines
   and every `when` block that holds for all of them. Idle lines, lines about neighbours, and the farewell bubble use it.
8. Greetings and goodbyes picked for each player (Q5), while the new `playerlines` switch is on (rule 9): for a villager
   whose chapter lines have a per-player `when` block, core sets its greeting override to every line in
   `LinePicker.Choices(lines, kind)` with `Pick = SpeechPick.By(...)`. The callback answers
   `LinePicker.IndexFor(choices, world, story, last)` for that player: one of the top-priority lines that hold for them,
   not the one they saw last when there are two or more, or -1 (the game's own line). Goodbyes for those villagers go
   through `Npcs.Farewells(npc)` the same way, so they show in the talk menu's box as the player leaves it, and core says
   no farewell bubble for them. Villagers with no per-player lines keep today's greetings and farewell bubbles.
   kiln.log: `story-lines: <villager key> picked for <player name>: <line>` once per pick.
9. One switch for it, off on new and existing worlds: `LegendsConfig.PlayerLines` ([Synced], default false), shown on
   the page and on Kiln's Settings screen as "Greetings and goodbyes picked for each player", set with
   `legends switch playerlines on|off` and `legends set living-legends:playerlines on|off`. While it is off, a villager's
   greetings and goodbyes go by rule 7, like chatter. The whole lines system still needs `lines` on, as now.
10. A line that names a player (`{player}`) is left out of `Choices`: Kiln shows one text in every player's game, and a
    name would be wrong for the others.
11. When a player's side or flags change (`SetFlag`, `SetSide`, their copy), core calls `Refresh()` on the overrides of
    the villagers with per-player lines, so the next greeting already follows it. Core looks at no one's story on a tick;
    the lines pass stays at once every 2 s.
12. The per-player pick is held for a proof step (Q5): it ships only if step G shows two players getting different
    greetings from the same villager. If G fails, 1.4.0 ships with `playerlines` off and the switch hidden, and rule 7
    stands for every line.

### Speech priority (Q10)
13. Chapter lines carry a priority: `VillagerLines.Priority` (int, 5 when left out) and `WhenLines.Priority` (int?, the
    villager's when left out). `Chapters.Validate` refuses a file with a priority outside 1 to 10 (a JsonException, so
    the file is listed under problems and not loaded, as other bad files are). A pool holds only its top-priority lines:
    a priority 8 line that holds beats every priority 5 line.
14. A higher line is never cut off by a lower one (Q10): `BubbleRanks.Take(npc, priority, now, until)` is true and keeps
    the line when the villager shows no bubble from core or the one showing has the same or a lower priority; false while
    a higher one shows, and false for a priority outside 1 to 10. Every `Npcs.Say` core makes goes through it.
15. `Legends.Say(villagerKey, line, priority)` and `Legends.Say(villagerKey, line, priority, when)` (bool). `when` is one
    condition of rule 6, checked with rule 7 over the players near that villager. `Legends.DefaultSpeechPriority` is 5,
    and the 1.0 call `Say(villagerKey, line)` is priority 5. A bad priority or condition answers false with a kiln.log line
    and never throws. kiln.log: `say: <key> p<n> said` or `say: <key> p<n> not said: <why>`.
16. Core's own greeting override keeps Kiln priority 5. A mod that calls Kiln itself (Larder's hunger greetings at 10) is
    outside core's ranking, and the contract says so. Larder 1.4 speaking at 10 through core is Larder's spec.

### Survivor keys
17. `Legends.Villagers` (type `LivingLegends.Api.SurvivorKeys`): `KeyOf(uint npcId)` (null for none),
    `NameOf(string key)` (null for an unknown key), `NpcIdsOf(string key)` and `All` (the 28 keys), exactly as
    `VillagerKeys.cs` has them. Read-only: no setters, nothing a mod gets back changes the table. Keys of a mod's own NPCs
    wait for the first mod that has one.

### Setting groups and search (Q11)
18. `Setting.In(group)` gives the setting a `Group` (null when it has none). A group name is letters, digits, spaces,
    `'`, `&` and `-`, 1 to 40 characters after trimming; anything else, and grouping the mod's intensity, throws
    ArgumentException at registration.
19. `SettingsRegistry.GroupsOf(modId)` (group names in the order first used), `NamesIn(modId, group)` and
    `Find(modId, text)`: the names that contain the trimmed text, any case, in page order; all of them for empty text;
    none for an unknown mod. `legends set` and every other call reach a grouped setting by its name, unchanged.
20. The page: a mod's intensity first, then its settings with no group, then one `UiDraw.CollapsingHeader` per group,
    closed at first. A mod block with a group, or with 10 or more settings, has a `UiDraw.SearchField` above it; while it
    holds text, only matching settings show, with their groups open. A joined player sees the same, read-only.
21. The manifest and the validator: `settings.groups`, a list of `{ "name", "settings" }`, from contract 1.6 and core
    1.4.0. The validator's lines, exactly:
    `contract: expected 1.6 or newer (the mod groups its settings), found <n>`;
    `dependencies: expected living-legends at >=1.4.0 (contract 1.6: story flags in the world's save, a side per player,
    lines per player, speech priority, setting groups and survivor keys came with it), found <v>` (for any mod asking for
    1.6); `settings.groups[<i>].settings: expected names from the mod's own settings, found <name>`;
    `settings.groups[<i>].settings: expected a setting in one group only, found <name>`;
    `settings.groups[<i>].name: expected a group name (letters, digits, spaces, ', & and -, 1 to 40 characters), found <name>`;
    `settings.groups[<i>].name: expected a group name not used before in this mod, found <name>`.

### Contract, commands, the proof mod and the docs
22. `Legends.Contract` is `"1.6"`; mods built for 1.0 to 1.5 run unchanged. `Legends.Has` adds `story`, `player-lines`,
    `speech-priority`, `setting-groups` and `villager-keys`. `legends contract` answers `contract: 1.6; items: yes;
    props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes; story: yes; player-lines: yes;
    speech-priority: yes; setting-groups: yes; villager-keys: yes`.
23. `integration\CONTRACT.md` becomes contract 1.6, with "core 1.4.0 the first that keeps 1.6", `>=1.4.0`, and sections
    `## Story flags and sides` (with `Legends.SideOf(`, `Legends.SetSide(` and that old flags and sides are copied "the
    next time they join"), `## Lines for each player` (`story:<flag>` and the rest of rule 6), `## Speech priority`
    (1 to 10, rule 16), `## Survivor keys` (`Legends.Villagers.KeyOf(`), `## Setting groups` (`.In("Meat")`), and
    `## Not in 1.6`. Two answer-only rows go in as their own sections:
    - `## Legends.Say and talk topics` (row 11): `Legends.Say` is one bubble over the copy of that villager nearest a
      player within 40 m, for 6 s, seen by everyone near. It is not a talk topic. Talk topics are Kiln's `Npcs.Topics` or
      `dialogues` data, which a mod adds itself; Kiln shares a villager's 16 places between mods.
    - `## Your own commands` (row 13): each mod registers its own console commands with Kiln (`[Command]` or
      `Commands.Register`); they go when the mod unloads. Core adds no registration; `legends set <mod>:<name>` already
      sets any registered setting.
24. `docs\legends-format.md` lists `story:<name>`, `!story:<name>`, `story:<name>=<n>`, `story:<name>>=<n>`, says `side:`
    is the player's own side, and shows `"priority"`. `module-manifest.schema.json` gets contract 1.6 in its title and
    `settings.groups`. `module-template.md` shows `Legends.Supports("1.6", Id)` for a mod using 1.6. `api-surface.json` is
    regenerated (contract 1.6).
25. Commands (all Admin, and each one that is about a player takes them by name, so the lead can fire it from a
    server console):
    - `legends story [player name]`: `<name> (<key>): side <side>; flags <name>=<n>, ...; copied yes|no`.
    - `legends side light|shadow|none [player name]` sets that player's own side; `legends side world light|shadow|none`
      sets the old world side.
    - `legends flags set <flag> <value> [player name or key]`; `legends flags check` adds each player's side.
    - `legends test say <villager key> <priority> <line>` and `legends test say-if <villager key> <condition> <line>` call
      `Legends.Say` through the door and answer `said` or `not said: <why>`.
    - `legends test groups on|off`: a stand-in block `groups-test` with 100 number settings in 5 groups (Meat,
      Vegetables, Grain, Dairy, Fish, 20 each, `beef-days` among them), gone at `off` and at the world's end, like
      `legends test intensity`.
26. `legends-items-proof` 0.2.0-test.18 (its core dependency unchanged): `proof flag <name> <value> [player name]` calls
    `Legends.SetFlag`, `proof say <villager key> <priority> <line>` calls `Legends.Say` (both Admin), and it ships
    `legends\proof-story.json` with Cade (`carpenter01`) greetings `Proof: light greeting.` (`side:light`),
    `Proof: shadow greeting.` (`side:shadow`) and one for `story:test.proof`.
27. kiln.log lines as in rules 3, 8 and 15, each once per event, never per tick.
28. Version 1.4.0. What's new for 1.4.0: its first line says each player now has their own story ("own story"); a line
    `For mod makers: integration contract 1.6 ...`; 1.3.0's lines stay below. `core\package\README.md` starts
    `# Living Legends 1.4.0`, and it and the CHANGELOG `[Unreleased]` entry say a player has their "own side", name
    priority, contract 1.6, and the Known issue "Going back to 1.3.0 ..." of rule 5. `KILN-COMMANDS.md` lists every
    command of rules 25 and 26 and the rule 22 answer.

### Older tests and the shape
29. Older tests pinned to exactly 1.3.0 or contract 1.5 now read "1.3.0 or later" and "contract 1.5 or later" (the Spec
    interviewer changed them before approval, with helpers in `CoreShape140.cs`; they pass now and after the build, so
    they aren't listed below): core and What's new versions, `Legends.Contract`, "a newer contract is refused" (now the
    next one after the current), CONTRACT.md's title, `api-surface.json`'s contract, the schema's and README's titles,
    the brief's first line and the KILN-COMMANDS contract answer (newest one). Files: `Core102Tests`, `Core103Tests`,
    `Core104Tests`, `Core110FixTests`, `Core110Tests`, `Core120FixTests`, `Core120SettingsTests`, `Core120Tests`,
    `Core130CampFixTests`, `Core130DocsTests`, `Core130Fix2Tests` to `Core130Fix6Tests`, `Core130FixTests`,
    `Core130ModelsTests`, `Core130PackFitTests`, `Core130ReleaseTests`, and `Core130ProvidesTests` (reads `[1.3.0]` before
    `[Unreleased]`). The full project passed 232 of 232 after the change. The build changes no test.
30. The shape the tests reach (`CoreShape140.cs`): `LivingLegends.PlayerStory`, `LegendState.Story`,
    `StoryFlags(Func<LegendState?>)`, `StoryFlags.Set/SetSide/CopyOnce/SideOf`, `LivingLegends.LineCondition` (`Holds`,
    `HoldsForAll`, `IsPerPlayer`), `LivingLegends.LinePicker` (`PoolFor`, `Choices`, `IndexFor` over
    `IReadOnlyList<LineChoice>`), `LivingLegends.LineChoice(Text, If, Priority)`, `LivingLegends.BubbleRanks.Take`,
    `LivingLegends.Api.SurvivorKeys`, `Setting.In` and `Setting.Group`, `SettingsRegistry.GroupsOf/NamesIn/Find`,
    `LegendsConfig.PlayerLines`, `Legends.SideOf/SetSide/Say(…, priority[, when])/DefaultSpeechPriority/Villagers`.

### Safety
31. Kiln's own API only, no plugin or native DLL. Every new player-facing system has its own switch, off on new and
    existing worlds: `playerlines` (rule 9); the lines themselves stay behind `lines`. The story store has no switch: it
    is the contract's storage, and turning it off would break the mods that use it. Nothing new runs on a tick: the copy
    runs once per join, the pick runs when Kiln asks for a greeting, and a refused Kiln call is a kiln.log line, never an
    exception into the game.

## Known Kiln limits
- Per-player greetings and goodbyes (Q5): `SpeechPick.By` lets the host pick the line for each player (Kiln
  `npc-speech.md` on GitHub main and `Kiln.Blocks.xml` in SDK 33.34 and the game's 33.42: since 0.2.0-dev.32, "static
  only", lab-tested, never seen in a real game). Owner's pick: hold it for a proof step, step G, with two players on the
  dedicated server. If it fails, rule 12: `playerlines` stays off and hidden, and every line goes by rule 7. Kiln clients
  only: a vanilla client sees the game's own lines. Added to `_workspace\MODDING-LIMITS.md`.
- A bubble (`Npcs.Say`) is one per villager and every player near sees it, and a newer Say from any mod ends the old one
  whatever its rank. So chatter and `Legends.Say` can't differ per player (rule 7), and priority ranks only the lines that
  go through core (rule 16).
- The dedicated server has no UI: steps that look at the page (J) are looked at on Marshall's PC.

## Out of scope
- Core 1.4.1, answered in this interview (Q6 to Q9, Q12), its own spec: villagers walking to a spot (who gets a villager
  when two mods ask, the walking proof step, teaching spots and path points, the walking switch) and Cade's remake (spec
  `.modkit\specs\core-cade-remake`, parked for 1.4.1; its pins say 1.4.0 and contract 1.6 and move to 1.4.1 and 1.7 with
  that spec). Walking's Kiln limit is in MODDING-LIMITS, marked for 1.4.1.
- Several conditions in one `when` (and, or).
- Keys of a mod's own NPCs in the survivor table.
- Larder 1.4's own settings and its move to speaking through core; Lore's chapters; Labor's spec (left alone).
- Closing PR 43, a separate decision for the lead.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- StoryFlagsLiveInTheWorldSave: (rule 1) a flag is under the player's key in LegendState.Story, saved and read back, 0 clears it
- StoryFlagsHaveNoCap: (rules 1, 2) 300 names for a player who is away, no ModValue defined
- OldFlagsCopyOnceAtJoin: (rule 3) old flags copied, 1.4.0's value wins, never copied twice, wired into core
- WorldSideGoesToEachPlayerOnce: (rules 3, 4) each player gets the world side once, an own side is kept, the world side stays
- OldSavesLoadUnchanged: (rule 5) a 1.3.0 save reads and writes back with every field, Story empty
- EachPlayerHasASide: (rule 4) Legends.SideOf and SetSide, bad side refused, no throw without a world
- WhenReadsThePlayersOwnStory: (rule 6) side:, story:, !story:, = and >= on the player's own story; flag: on the world
- PerPlayerLinesNeedEveryoneNearToMatch: (rule 7) HoldsForAll and PoolFor
- GreetingIsPickedForEachPlayer: (rules 8, 10) Choices and IndexFor per player, {player} left out, SpeechPick.By and Npcs.Farewells used
- ChapterLinesCarryAPriority: (rule 13) default 5, null on when, 1 to 10 only
- HigherPriorityLinesArePickedFirst: (rule 13) the pool holds only its top priority
- ALowerLineNeverCutsOffAHigherOne: (rule 14) BubbleRanks
- SayTakesAPriorityAndACondition: (rule 15) the two Say calls, default 5, no throw
- PlayerLinesSwitchStartsOff: (rule 9) PlayerLines false and Synced, the playerlines switch
- SurvivorKeysAreReadOnlyInTheApi: (rule 17) KeyOf, NameOf, NpcIdsOf, All, read-only
- SettingsCanBeGrouped: (rules 18, 19) In, GroupsOf, NamesIn, legends set unchanged, bad groups refused
- SearchShowsOnlyMatchingSettings: (rule 19) Find
- ValidatorChecksSettingGroups: (rule 21) the six validator lines
- ContractIs16WithStoryAndSpeech: (rules 22, 28) contract 1.6, the five parts, core and What's new 1.4.0
- StoryCommandsAreThere: (rules 22, 25, 27) the commands, their permissions and the log lines
- ProofSetsAFlagThroughCore: (rule 26) proof test.18 with proof flag, proof say and proof-story.json
- ContractDocCoversStoryAndSpeech: (rules 23, 24) CONTRACT.md 1.6 with rows 11 and 13, legends-format.md, the schema
- ApiSurfaceListsStoryAndSpeech: (rule 24) api-surface.json 1.6 with the new members
- PlayersReadWhatIsNew: (rules 5, 28) What's new, README, CHANGELOG and KILN-COMMANDS

### In game
Core 1.4.0 with legends-items-proof 0.2.0-test.18, solo on Marshall's PC and on the dedicated server with the PC joined.
Lines on with `legends switch lines on` for every step that has a villager speak.
- Load: kiln.log (game and server) has living-legends 1.4.0 and legends-items-proof 0.2.0-test.18 loaded, Faults 0, and `world data: side <side>, <n> flags`.
- `legends contract` answers and logs the rule 22 line.
- `legends switch` lists `playerlines off` on the first start of an existing world.
- `legends story <your character>` after joining: kiln.log has `story: <your character> copied <n> flags and side <side>` once.
- `legends test say carpenter01 10 High line.` logs `say: carpenter01 p10 said`.

### Your steps
Every step runs solo and on the dedicated server unless it says otherwise. On the server the lead fires each command at the server's console with your character's name in it.
A. Back up first. No command: the lead copies the world's save and Kiln's world data folder (solo: the game's; server: the server's) before anything is installed, and checks the copy is complete. PASS: the lead names the backup folder.
B. Seed an old story on 1.3.0. Still on core 1.3.0, the lead fires `legends side light` and, solo only, `legends flags set test.old 7`, then `legends flags check test.old`. On the server 1.3.0 can't set a flag from its console, so only the side is seeded there. PASS: `test.old=7` for you (solo), and `legends status` says `side light`.
C. 1.4.0 copies it once. The lead installs core 1.4.0 and the proof's test.18, starts the world and you join; the lead fires `legends story <your character>` and `legends switch`. PASS: `side light`, `test.old=7` (solo), `copied yes`, and `playerlines off` in the switch list.
D. Only once. The lead fires `legends flags set test.old 0 <your character>`; you leave and join again; the lead fires `legends story <your character>`. PASS: no `test.old` in your flags; it didn't come back.
E. A flag outlives the mod that set it. The lead fires `proof flag test.proof 3 <your character>` and `legends story <your character>`, takes the proof mod out, restarts and you join, fires `legends story <your character>`, then puts the proof mod back. PASS: `test.proof=3` before, without the proof mod and after. (The proof's placed things on this backed-up world are lost while it's out, as with any mod.)
F. Your greeting follows your side. The lead fires `legends switch lines on`, `legends switch playerlines on` and `legends side light <your character>`; you walk up to Cade; then the lead fires `legends side shadow <your character>` and you walk away and back. PASS: Cade's greeting is "Proof: light greeting.", then "Proof: shadow greeting.". kiln.log has `story-lines: carpenter01 picked for <your character>`.
G. Two players, two greetings (the Q5 proof step). Needs a second player: on the dedicated server, Marshall's PC plus a second Kiln client (a friend's PC, or a second PC with its own Steam account); it can't run solo. The lead fires `legends switch playerlines on`, `legends side light <your character>` and `legends side shadow <friend's character>`; both of you stand by Cade until he greets. PASS: you read "Proof: light greeting." and your friend reads "Proof: shadow greeting." at the same time; one screenshot from each. If either sees the other's line, it fails and rule 12 applies.
H. Chatter needs everyone near to match. The lead fires `legends test say-if carpenter01 side:light Only for light.` while you stand by Cade with side light; then `legends side shadow <your character>` and the same `legends test say-if carpenter01 side:light Only for light.` again. With a friend on the server, also with your side light and theirs shadow. PASS: the first is said; the second answers `not said` with the reason; with a friend of the other side near it's `not said` too.
I. A higher line isn't cut off. The lead fires `legends test say carpenter01 10 High line.` and at once `legends test say carpenter01 5 Low line.`; then, after the first line's 6 s, `legends test say carpenter01 5 Low line.` again. PASS: "High line." shows its full 6 s, the first low one answers `not said: a higher line is showing`, the second shows.
J. Grouped settings with search. The lead fires `legends test groups on` and, solo, `legends page` (on the server you press F8 on your PC); you look at the groups-test block and type `beef` in its search box; then the lead fires `legends set groups-test:beef-days 7` and `legends test groups off`. PASS: five closed group headings with a search box above them; typing shows only the beef settings; the set answers `groups-test:beef-days is now 7`; the block is gone after `off`.
K. Switch off falls back. The lead fires `legends switch playerlines off` and you walk up to Cade with side shadow. PASS: Cade still greets with "Proof: shadow greeting." (you're the only one near), and kiln.log has no new `story-lines:` line.
L. Contract answer. The lead fires `legends contract`. PASS: the answer is the rule 22 line exactly.
M. Put the world back. No command: the lead restores the backup from step A and starts the world once on the version Marshall plays. PASS: `legends status` shows the side and flags it had before step B.

# Living Legends 1.4.0: Cade remakes a lost camp kit

## What it is
**Part 2, core 1.4.0 (contract 1.6).** Cade Hawthorn remakes a lost kit for 5 Gold Coins. A Living mod says on its pack
that Cade remakes it. Once you have set that camp up, Cade has a talk topic where you hand him the plans; after that, any
time you carry 5 Gold Coins, he makes you a new kit (Q2, Q4 to Q10). It has its own switch, off on every world (Q11). Its
build waits until core 1.4.0 is the release now.

Every rule stands on the parts spec, the fix spec, the second fix spec and the test.4 spec (the fix spec for the
test.3 faults, `C:\Dev\Enshrouded\LivingLegends\.modkit\specs\core-1.3-fix3\SPEC.md`), and on spec `core-cade-kit`
(Part 1, core 1.3.0-test.5: `Fits`, `Owed`, the owed lines of `legends camps`, `legends test fill|unfill`), unless a
rule here names it.

## Rules

Note: split out of spec `core-cade-kit`, where these were rules 11 to 23 (its Part 2). Renumbered, text unchanged:
11->1, 12->2, 13->3, 14->4, 15->5, 16->6, 17->7, 18->8, 19->9, 20->10, 21->11, 22->12, 23->13. Steps H to P there are A to I here.

### Part 2: core 1.4.0, Cade remakes a lost kit

1. (1.4.0, Q2, Q4) `PackSpec.RemadeBy` (`string?`, init, null by default) is the villager who remakes the pack. Null: no
    remake for it. Core 1.4.0 takes only `carpenter01` (Cade Hawthorn); anything else, an empty text included, refuses
    the pack naming the field: `RemadeBy '<text>' is not a villager who remakes packs (only carpenter01, Cade Hawthorn)`.
    The price is not a field: it is 5 Gold Coins for every pack (Q9), because Cade's reply in the talk data says "five
    gold" and that text can't change per pack.
2. (1.4.0, Q2) `Legends.Has("remakes")` is true. The contract is 1.6, the one core 1.4.0 keeps (a mod that sets `RemadeBy`
    asks `Legends.Supports("1.6", Id) && Legends.Has("remakes")`); if core 1.4.0's own version change already set 1.6,
    this adds only the part. `legends contract` ends `; packs: yes; remakes: yes`.
3. (1.4.0, Q5, Q6) `RemakeMarks` (namespace `LivingLegends.Api`; settable `SetUp`, `List<string>` of `<mod>:<pack>`, and
    `Plans`, `Dictionary<string, List<string>>` of `<mod>:<pack>` by villager key) is one player's marks.
    `CampPacks.Marks` (`Dictionary<string, RemakeMarks>` by player key, get and set, empty by default) is the list the
    world's save keeps: `LegendState.Remakes` (`Dictionary<string, RemakeMarks>`), set with `Legends.Packs.Marks =
    State.Remakes` beside `Owed`. Marks are per character in that world; they don't follow the character to another
    world, and they stay in the save while the pack's mod is off (Q6).
4. (1.4.0, Q5) A camp made from a pack with a `RemadeBy` (each time `Unpack`, or the test.4 spec's `Retry`, adds a camp)
    marks its player: `<mod>:<pack>` is added to their `SetUp`, or moved to its end when it is there already, so the end
    is the pack they set up last. A refused or waiting unpack marks nothing. Marks are kept whatever the switch says.
5. (1.4.0, Q11) `CampPacks.RemakesOn` (bool, settable, false by default) is core's switch `remake`: `LegendsConfig.Remake`
    (bool, `[Synced]`, off by default, so off on new and existing worlds), with a comment for Kiln's Settings screen
    ("Cade Hawthorn remakes a lost camp kit for 5 Gold Coins, once you've given him its plans."). `legends switch remake
    on|off` and `legends set living-legends:remake on|off` set it like `lines` and `whatsnew`, it is on the Living Legends
    page beside them, and core sets `Legends.Packs.RemakesOn` from it at load and at each change.
6. (1.4.0, Q7) `CanGivePlans(string playerKey, string villagerKey)` (bool) is true while the switch is on and the player
    has set up a pack registered here now whose `RemadeBy` is that villager and whose plans that villager doesn't hold
    from them. `GivePlans(playerKey, villagerKey)` (`(bool Ok, string Message)`) gives him every such pack's plans (added
    to `Plans[villagerKey]`) and answers `(true, "remakes: <villager key> has the plans of <mod>:<pack>[, <mod>:<pack>] from
    <player key>")`, logged; with nothing to give, or the switch off, `(false, <why>)` and nothing changes.
7. (1.4.0, Q8, Q9, Q10) `CanRemake(playerKey, villagerKey)` (bool) is true while the switch is on, that villager holds the
    plans of a pack from the player whose mod has it registered here now, and `Coins` says the player carries at least 5
    Gold Coins (`Build_TerrainMaterial_T6_Wetlands_Gold_Coins`). The pack made is the one of those the player set up last
    (the latest in `SetUp`). `CampPacks.Coins` (`Func<string, int?>?`, settable: Gold Coins in the bag, null can't tell),
    `TakeCoins` and `GiveCoins` (`Func<string, int, Task<bool>>?`, settable) are Kiln's side; any of them null is no
    remake.
8. (1.4.0, Q8, Q10) `Remake(playerKey, villagerKey)` (`Task<(bool Ok, string Message)>`; the message is the player's chat
    line) checks in this order, and each refusal changes nothing:
    - switch off, no plans or nothing registered: `(false, "Cade can't make you a camp kit right now.")`;
    - fewer than 5 Gold Coins: `(false, "You need 5 Gold Coins for a new camp kit.")`;
    - `Fits` false: `(false, "Make room in your bag first.")`; null or a throw: `(false, "Couldn't check your bag; try
      again.")`;
    - `TakeCoins(player, 5)` false: `(false, "You need 5 Gold Coins for a new camp kit.")`;
    - then the pack is given as a pack-up gives it. Given: `(true, "Cade made you a new <the pack prop's DisplayName> for
      5 Gold Coins.")`, logged `remakes: <villager key> remade <mod>:<pack> for <player key> for 5 Gold Coins`. Not
      given: `GiveCoins(player, 5)`, `(false, "The kit couldn't be put in your bag; your Gold Coins are back.")`, logged
      `remakes: <mod>:<pack> not remade for <player key>: the pack couldn't be put in their bag`.
    Any time, as many as the player pays for (Q10): core doesn't look for a kit in a chest or in the bag. A second camp is
    still the pack's own mod's `Check` to refuse.
9. (1.4.0, Q7, Q8) Cade's two talk topics are core's data file `core\quests\cade-kit.json` (it shows from the first
    start, since core isn't baked): `npcs.cade_kit` `{ "template": "NPC_Workshop_Carpenter01", "dialogue": "cade_kit" }`
    and `dialogues.cade_kit`, one start node with two options, in this order, never renamed or moved (saves keep their
    ids), and no quest (no journal entry):
    - `text` `{ "en": "I've drawn up plans for my camp kit." }`, `if` `{ "predicate": "living-legends.remake.plans" }`,
      `do` `[ { "call": "living-legends.remake.plans" } ]`, `reply` `{ "en": "Leave them with me. Bring me five gold and
      I'll make you another." }`;
    - `text` `{ "en": "Make me a new camp kit." }`, `if` `{ "predicate": "living-legends.remake.make" }`, `do` `[ { "call":
      "living-legends.remake.make" } ]`, `reply` `{ "en": "Let's see what I can do." }`, `close` true.
    Core registers both predicates (`Quests.RegisterPredicate("living-legends.remake.plans"`, `...remake.make"`) as
    `CanGivePlans` and `CanRemake` and both actions (`Quests.RegisterAction(...)`) as `GivePlans` and
    `Legends.Packs.Remake(`, for the player who picked it and the villager key of the NPC talked to
    (`VillagerKeys.KeyOf(c.NpcId)`); the remake's line goes to that player's chat. In the game `Coins` reads the bag's
    count of `"Build_TerrainMaterial_T6_Wetlands_Gold_Coins"`, `TakeCoins` is `Items.Take(` of it and `GiveCoins` an
    `Items.Give` of it. Cade's topics are there only where Cade is: a player who hasn't rescued him has no one to talk to.
10. (1.4.0, Q11) `legends camps` adds, after the owed lines, for each player whose `SetUp` isn't empty: `set up by <player key>:
    <mod>:<pack>, ...` and, when Cade holds any from them, `plans with carpenter01 from <player key>: <mod>:<pack>, ...`. A
    player with no marks, or only emptied ones, adds nothing.
11. (1.4.0, Q11) `legends test remake unlock|reset [player name]` (Admin; its description has that usage text):
    `TestUnlock(playerKey)` marks the player as having set up every pack registered here with a `RemadeBy`, as an unpack
    would, and answers `remakes: <player key> has set up <mod>:<pack>[, ...]`, or `remakes: no pack here is remade by a
    villager`; `TestReset(playerKey)` empties their `SetUp` and every villager's `Plans` from them and answers `remakes:
    <player key>'s camps set up and plans with Cade cleared`. Both answers are logged; an unknown player is refused with
    why.
12. (1.4.0, Q4) The proof's pack gets `RemadeBy = "carpenter01"` and the proof asks `Legends.Has("remakes")` (and
    contract 1.6) before registering it, at its next test version, depending on `living-legends` `>=1.4.0` test builds.
    Living Lethargy turns the remake on for its own kit in its own spec.
13. (1.4.0, Q3) Core's version starts `1.4.0`. `integration\CONTRACT.md` describes `RemadeBy`, `Has("remakes")`, the price
    in Gold Coins and Cade's two topics, quoting "Make me a new camp kit."; `api-surface.json` is generated again (it has
    `string RemadeBy { get; init; }` and `RemakeMarks`); KILN-COMMANDS.md's part 2 lines lose their "spec'd, not built
    yet" marks; CHANGELOG.md's [Unreleased] gets the part 2 lines of the plan below.

### CHANGELOG [Unreleased] plan (the build writes these; this spec doesn't touch CHANGELOG.md)
- Part 2 (1.4.0), under Added: "Lost your camp kit? Once you've set its camp up, tell Cade Hawthorn you've drawn up
  plans for it. After that he makes you a new kit for 5 Gold Coins, any time. Turn it on with the "remake" switch on the
  Living Legends page; it starts off." For mod makers: "integration contract 1.6: `PackSpec.RemadeBy` lets Cade remake a
  pack; `Legends.Has("remakes")`. `legends test remake unlock|reset` sets or clears a player's marks."

## Known Kiln limits
Read in Kiln's docs (frostdev-ops/kiln main 85a154e; newest release 0.2.0-dev.33.36, mod API 0.2.79), the Kiln.Api XML
of SDK 33.4 and 33.34, and MODDING-LIMITS rows 117, 118, 300, 333 and 341. "Documented" means Kiln's pages say it works;
"seen" means someone saw it in a game.
- Cade's remake as a recipe on his workshop screen (Part 2, Q8, picked: limit to the talk topic): a recipe on a
  villager's workshop screen hasn't been checked in a player's game (Kiln `item-blocks.md` 404 to 456, "the workbench
  screen in a player's game is not checked yet"; the release order puts villager-workshop recipes in core 1.6.0 as "not
  sure"). Locking it per player needs `RecipeBlock.Unlock`, Kiln 0.2.0-dev.33.28 or newer: in SDK 33.34, not 33.4, so
  that need is met if core moves to 33.34 with test.4 (that spec is still waiting on the owner's approval). The recipe waits for a proof build; this spec uses the talk
  topic. Added to MODDING-LIMITS.
- Talk topics (Part 2, Q7): topics through `dialogues` data on a game villager are proven in Marshall's game (row 118,
  Kiln 31.33). A topic's `call` action and `predicate` condition running core's code are documented, untried by us. The
  game's menu can't show a refusal (`modding\quests.md`), so the remake's outcome is a chat line, and a topic's `if` is
  checked "about a second behind", so a topic can take a second to show after the coins arrive.
- Gold Coins (Part 2, Q9): the catalog files them as a Wetlands item; a newer player near Cade may have none yet.

## Out of scope
- Part 2's mark (rule 4) hooks wherever a camp is added, which is code the test.4 spec rewrites, so the build reads
  `Packs.cs` as test.4 left it.
- A journal quest for the plans (Q7), Cade taking materials as the plans (Q7), a price setting or a materials price
  (Q9), a once-per-loss limit (Q10), a remake by any other villager (Q4).
- Lethargy's own kit: it fills in `RemadeBy` in its own spec, after core 1.4.0 (Q2, Q3).
- Living Lore's longer story around Cade (Q2).
- The older tests pinned to core 1.3.0 or contract 1.5 (`VersionOfCore` starting `1.3.0`, `Contract` equal to `1.5`, the
  1.5 `legends contract` answer): core 1.4.0's own version change narrows them; part 2's build waits on it.
- Turning the proof off for a run to see marks kept (rule 3): offline only, since a mod that is off loses its placed
  things in that world.
- CHANGELOG.md itself: the build writes it from the plan above.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- PackSaysWhoRemakesIt: (1.4.0) PackSpec.RemadeBy, null by default, takes only carpenter01 and refuses anything else naming RemadeBy; Has("remakes") and contract 1.6
- FirstCampMarksThePlayer: (1.4.0) a camp from a remade pack marks its player once; a pack not remade, or a refused unpack, marks nobody
- CadeTakesThePlans: (1.4.0) the plans topic needs the switch on and a camp set up, is Cade's only, per player; giving the plans logs and moves them to Cade, and the topic goes
- CadeRemakesForGold: (1.4.0) needs plans and 5 Gold Coins; a full bag or can't tell takes nothing; room takes 5 coins and gives the pack, again and again; a failed give hands the coins back; the switch off stops it
- MarksStayWhileThePackModIsOff: (1.4.0) marks and plans stay while the pack's mod is off, with no remake then, and work again when it's back; LegendState.Remakes is the saved list
- CadeHasTwoTalkTopics: (1.4.0) core/quests/cade-kit.json gives Cade's template the two topics with their texts, reply, predicates, calls and close, and no quest; core registers both predicates and actions and takes the coins with Items.Take
- RemakeSwitchAndTestCommands: (1.4.0) LegendsConfig.Remake starts off and is the switch "remake"; legends test remake unlock|reset is Admin, marks and clears; legends camps lists set-up and plans lines only when there are any
- DocsDescribeTheRemake: (1.4.0) core is 1.4.0; CONTRACT.md, KILN-COMMANDS.md, api-surface.json, the proof's RemadeBy and CHANGELOG [Unreleased] describe the remake

These eight are parked in `.modkit\specs\core-cade-remake\parked\Core140RemakeTests.cs.txt` (see the README there)
until core 1.4.0 is the release now. Part 2's build also needs the older version and contract pins narrowed (Out of
scope).

### In game
Run on the dedicated server and on the PC (solo), each step on both (standing rule). The lead backs up the world on each
before the test. Part 2 runs with core 1.4.0's test build and the proof's next test build.
- Part 2 load check, server and PC: kiln.log has living-legends 1.4.0 (its test build) loaded, Faults 0, no `KL312` and no Kiln quest or dialogue error naming `cade_kit` or `living-legends.remake`.
- `legends contract` answer ends `packs: yes; remakes: yes` and starts `contract: 1.6`.
- `legends switch` lists `remake off` on a world that never set it.

### Your steps
A. (Part 2) The switch. The lead fires: `legends contract`, `legends switch`, then `legends switch remake on`. PASS: the contract line ends `remakes: yes`; the list has `remake off`; the answer is `remake on`.
B. (Part 2) Nothing to give before a camp. The lead fires: `legends test remake reset <your character>`; you talk to Cade Hawthorn (E). PASS: his talk page has no "I've drawn up plans for my camp kit." and no "Make me a new camp kit.".
C. (Part 2) Set the camp up, then give Cade the plans. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on flat ground; the lead fires `legends camps`, then `legends camps pack <your character>`; you talk to Cade and pick "I've drawn up plans for my camp kit."; the lead fires `legends camps`. PASS: the first answer has `set up by ` with `legends-items-proof:proof-pack`; Cade shows the topic and answers "Leave them with me. Bring me five gold and I'll make you another."; the second answer has `plans with carpenter01 from `; talking to him again, the plans topic is gone. Screenshot of the topic.
D. (Part 2) Not enough gold (needs C). You put any Gold Coins you carry in a chest; the lead fires `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 4 <your character>`; you talk to Cade; the lead fires `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 1 <your character>`; you talk to Cade again. PASS: with 4 coins there is no "Make me a new camp kit."; with 5 it shows.
E. (Part 2) A full bag (needs D). With no Proof Camp Pack in your bag, the lead fires: `legends test fill <your character>`; you pick "Make me a new camp kit.". PASS: chat says `Make room in your bag first.`; you still have 5 Gold Coins and no new pack.
F. (Part 2) The remake (needs D). The lead fires: `legends test unfill <your character>`; you pick "Make me a new camp kit."; the lead fires `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 5 <your character>`; you pick it again. PASS: each time chat says `Cade made you a new Proof Camp Pack for 5 Gold Coins.`, 5 coins go and one Proof Camp Pack comes; after the second you have no coins left and the topic is gone; kiln.log has `remakes: carpenter01 remade legends-items-proof:proof-pack for ` twice.
G. (Part 2) Kept over a restart (needs C). The lead fires: `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 5 <your character>`; then the restart as in core-cade-kit's step E (server: the lead restarts the dedicated server and you join again; solo: you quit to the desktop, start the game and load the world); then the lead fires `legends camps`; you talk to Cade. PASS: the answer still has your `set up by ` and `plans with carpenter01 from ` lines, and Cade has "Make me a new camp kit.".
H. (Part 2) The switch off. The lead fires: `legends switch remake off`; you talk to Cade; the lead fires `legends switch remake on`. PASS: with it off Cade has neither topic, and you keep your coins.
I. (Part 2) The test unlock. The lead fires: `legends test remake reset <your character>`, then `legends test remake unlock <your character>`; you talk to Cade. PASS: the reset answer is `remakes: <your key>'s camps set up and plans with Cade cleared`, the unlock answer `remakes: <your key> has set up legends-items-proof:proof-pack`, and Cade has "I've drawn up plans for my camp kit." with no pack placed.

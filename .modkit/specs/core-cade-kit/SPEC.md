# Living Legends: get the camp kit back from Cade

## What it is
Two fixes and one new way back for a lost camp kit, in two parts that build and ship apart (Q3).

**Part 1, core 1.3.0-test.5 (contract 1.5).** A camp pack is no longer lost. Before any piece of a camp comes up,
core asks whether the pack fits your bag; with a full bag nothing comes up and chat says "Make room in your bag to pack
up this camp." A camp outside a base, which the game removes at a restart, now gives its pack back to its owner at their
next join; with a full bag it waits and tries again at each join (Q1). Part 1 builds after test.4 (the fix spec for the
test.3 faults, `C:\Dev\Enshrouded\LivingLegends\.modkit\specs\core-1.3-fix3\SPEC.md`, "the test.4 spec"), on
`core\Packs.cs` as that spec leaves it, and can be built alone.

**Part 2, core 1.4.0 (contract 1.6).** Cade Hawthorn remakes a lost kit for 5 Gold Coins. A Living mod says on its pack
that Cade remakes it. Once you have set that camp up, Cade has a talk topic where you hand him the plans; after that, any
time you carry 5 Gold Coins, he makes you a new kit (Q2, Q4 to Q10). It has its own switch, off on every world (Q11). Its
build waits until core 1.4.0 is the release now.

Every rule stands on the parts spec, the fix spec, the second fix spec and the test.4 spec unless a rule here names it.

## Rules

### Part 1: core 1.3.0-test.5, nothing lost to a full bag or a restart

1. (1.3.0-test.5, Q1) `CampPacks.Fits` (`Func<string, string, string, Task<(bool? Fits, string Why)>>?`, settable, null by
   default) asks, with the player's key, the mod's id and the pack's name, whether one pack would go into that player's
   bag: true it fits, false it doesn't, null Kiln can't tell, with a why for the log. Null (offline): it fits.
2. (1.3.0-test.5, Q1) Packing up (`PackUp`, from the "Pack up" prompt and `legends camps pack`) asks `Fits` once, after
   the checks it has now (no camp, not yours, already on its way) and before the first piece comes up. While it waits for
   the answer the camp counts as on its way, so a second try answers `The pack is on its way to your bag.`
   - false: no piece comes up, nothing is given, the camp stays listed whole, the answer is `(false, "Make room in your
     bag to pack up this camp.")` and the log has `packs: <mod>:<pack> not packed up for <player key>: their bag is full`.
   - null, or `Fits` throwing: the same, with the answer `(false, "Couldn't check your bag; try again.")` and the log
     `packs: <mod>:<pack> not packed up for <player key>: Kiln can't tell whether the pack fits their bag: <why or the
     throw's message>`.
   - true: it packs up as now. A give that still fails after that (the bag changed meanwhile) keeps today's answer:
     the camp stays listed with no pieces and the next try gives the pack.
   The game's own pick-up of a piece (`PickedUp`) is not changed.
3. (1.3.0-test.5, Q1) `OwedPack` (namespace `LivingLegends.Api`; settable `PlayerKey`, `ModId`, `Pack`, strings) is a pack
   owed back to a player. `CampPacks.Owed` (`List<OwedPack>`, get and set, empty by default) is the list the world's save
   keeps: `LegendState.PacksOwed` (`List<OwedPack>`, empty by default), and core sets `Legends.Packs.Owed =
   State.PacksOwed` where it calls `Use(State.Camps)`, and an empty list where the world ends.
4. (1.3.0-test.5, Q1) `WorldStarted()` still forgets every camp outside a base and answers how many, and each one it
   forgets is first added to `Owed`, in the order the camps were listed, logged `packs: <mod>:<pack> owed to <player
   key>: its camp outside a base is gone after the restart`. That holds for a pack whose mod isn't here at this start too:
   it stays owed until its mod is back. Camps in a base stay as now. A second call owes nothing more.
5. (1.3.0-test.5, Q1) `CampPacks.Joined(string playerKey)` (`Task<IReadOnlyList<string>>`, the chat lines for that player)
   goes through that player's owed packs in order:
   - a pack its mod hasn't registered here stays owed, logged `packs: <mod>:<pack> owed to <player key> waits: <mod> has
     no pack <pack> here`, with nothing in chat;
   - otherwise `Fits` is asked. false: it stays owed, logged `... waits: their bag is full`; null or a throw: it stays,
     logged `... waits: Kiln can't tell whether it fits their bag: <why>`; true: the pack is given as a pack-up gives it
     (`GiveConfirmed`, or `giveBack` offline). Given: it leaves `Owed`, logged `packs: <mod>:<pack> given back to <player
     key>: owed since a restart`, and chat gets `Your <the pack prop's DisplayName> is back in your bag.`; not given: it
     stays, logged `... waits: the pack couldn't be put in their bag`.
   - When any of them waited on a full bag, chat gets `Make room in your bag to pack up this camp.` once, after the
     other lines. A player with nothing owed gets no line and nothing is asked.
6. (1.3.0-test.5, Q1) In the game core calls `Legends.Packs.Joined(` for each player the first second its once-a-second
   tick finds them in the game after not being in it (a join, a rejoin, the host or solo player loading the world), and
   tells that player each line in chat as it tells the other pack lines. Who was in is kept in memory and cleared where
   the world ends. Core sets `Legends.Packs.Fits` where it sets `Room`: `Items.Give(player, pack, 1, options:
   GiveOptions.AllOrNothing | GiveOptions.DryRun)`; `Done` fits, `NoRoom` or `Partial` doesn't, any other status is can't
   tell with its status and message, and a player not in the game, a Kiln exception or a call Kiln doesn't allow there is
   can't tell.
7. (1.3.0-test.5, Q1) A pack test.4 still holds in memory when the world ends goes on the saved list instead of being
   lost. `CampPacks.WorldEnded()` (internal, answers how many it owed) takes every pack still in test.4's `waiting` list
   (one waiting for Kiln, or one owed whose give failed or hasn't been answered yet), in that list's order, out of it and
   adds it to `Owed` as an `OwedPack` with its player key, mod id and pack, logged `packs: <mod>:<pack> owed to <player
   key>: the world ended before it reached their bag`. It starts no give, so neither `Use` nor `Retry` gives those packs
   afterwards, and a second call owes nothing more. `Joined` gives them back like the restart-owed packs (rule 5). A give
   that was still unanswered keeps the `OwedPack` it became: when its late answer says the pack reached the bag, that
   `OwedPack` is taken out of the list it was added to, logged `packs: <mod>:<pack> given back to <player key> as the world
   ended, so it is no longer owed`; a no leaves it owed. That way no pack is both given by test.4's give and owed.
   Core calls `Legends.Packs.WorldEnded()` in `EndParts`, before `Legends.Packs.Use([])` and before it sets `Owed` to an
   empty list (rule 3), so the packs land in the `LegendState.PacksOwed` that `Owed` still holds: the world's live
   `WorldData` object, also after `OnServerStopping` has replaced `State`. On a dedicated server Kiln's shutdown save
   comes right after `ServerStoppingEvent` and writes `WorldData` as it is then (`modding\lifecycle.md` 34 to 35,
   `services\saves.md` events table), so the list is in that save. For a world the game hosts (solo) that order isn't
   written down and hasn't been seen (Known Kiln limits). After a hot reload (`OnUnload`, the world still running) the new
   core reads the list at its load and gives the packs at its first tick (rule 6).
8. (1.3.0-test.5, Q11) `legends camps` (`CampPacks.List()`) adds one line per owed pack after the camps, `owed: <mod>:<pack>
   to <player key>`. With nothing owed there is no extra line, so its answer is as now.
9. (1.3.0-test.5, Q11) `legends test fill [player name]` (Admin): fills every empty slot of that player's bag (yours with
   no name) with one Twigs each (`"Material_T1_Twigs"`, `GiveOptions.NoMerge`, one give per slot of `FreeSlots()`), and
   answers and logs `test: filled <n> empty slots of <player>'s bag with Twigs` or `test: <player>'s bag has no empty
   slot`. `legends test unfill [player name]` (Admin): takes every Twigs out of that player's bag (`Items.Take`), so it
   works after a restart too, and answers and logs `test: took back <n> Twigs from <player>` or `test: <player> has no
   Twigs to take back`. An unknown player is refused with why. Both descriptions carry their usage text.
10. (1.3.0-test.5, Q3) Core's version is `1.3.0-test.5`; the contract stays 1.5 and the proof is not changed.
   `integration\CONTRACT.md` (Camp packs) says a full bag refuses a pack-up with `Make room in your bag to pack up this
   camp.` and that a camp outside a base is owed back and comes back at the owner's next join; `integration\api-
   surface.json` is generated again (it has `OwedPack`, `Fits` and `Joined(string playerKey)`);
   `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` already has the part 1 lines (written with this spec, marked "spec'd,
   not built yet"), and the build takes those marks off; CHANGELOG.md's [Unreleased] gets the part 1 lines of the plan
   below.

### Part 2: core 1.4.0, Cade remakes a lost kit

11. (1.4.0, Q2, Q4) `PackSpec.RemadeBy` (`string?`, init, null by default) is the villager who remakes the pack. Null: no
    remake for it. Core 1.4.0 takes only `carpenter01` (Cade Hawthorn); anything else, an empty text included, refuses
    the pack naming the field: `RemadeBy '<text>' is not a villager who remakes packs (only carpenter01, Cade Hawthorn)`.
    The price is not a field: it is 5 Gold Coins for every pack (Q9), because Cade's reply in the talk data says "five
    gold" and that text can't change per pack.
12. (1.4.0, Q2) `Legends.Has("remakes")` is true. The contract is 1.6, the one core 1.4.0 keeps (a mod that sets `RemadeBy`
    asks `Legends.Supports("1.6", Id) && Legends.Has("remakes")`); if core 1.4.0's own version change already set 1.6,
    this adds only the part. `legends contract` ends `; packs: yes; remakes: yes`.
13. (1.4.0, Q5, Q6) `RemakeMarks` (namespace `LivingLegends.Api`; settable `SetUp`, `List<string>` of `<mod>:<pack>`, and
    `Plans`, `Dictionary<string, List<string>>` of `<mod>:<pack>` by villager key) is one player's marks.
    `CampPacks.Marks` (`Dictionary<string, RemakeMarks>` by player key, get and set, empty by default) is the list the
    world's save keeps: `LegendState.Remakes` (`Dictionary<string, RemakeMarks>`), set with `Legends.Packs.Marks =
    State.Remakes` beside `Owed`. Marks are per character in that world; they don't follow the character to another
    world, and they stay in the save while the pack's mod is off (Q6).
14. (1.4.0, Q5) A camp made from a pack with a `RemadeBy` (each time `Unpack`, or the test.4 spec's `Retry`, adds a camp)
    marks its player: `<mod>:<pack>` is added to their `SetUp`, or moved to its end when it is there already, so the end
    is the pack they set up last. A refused or waiting unpack marks nothing. Marks are kept whatever the switch says.
15. (1.4.0, Q11) `CampPacks.RemakesOn` (bool, settable, false by default) is core's switch `remake`: `LegendsConfig.Remake`
    (bool, `[Synced]`, off by default, so off on new and existing worlds), with a comment for Kiln's Settings screen
    ("Cade Hawthorn remakes a lost camp kit for 5 Gold Coins, once you've given him its plans."). `legends switch remake
    on|off` and `legends set living-legends:remake on|off` set it like `lines` and `whatsnew`, it is on the Living Legends
    page beside them, and core sets `Legends.Packs.RemakesOn` from it at load and at each change.
16. (1.4.0, Q7) `CanGivePlans(string playerKey, string villagerKey)` (bool) is true while the switch is on and the player
    has set up a pack registered here now whose `RemadeBy` is that villager and whose plans that villager doesn't hold
    from them. `GivePlans(playerKey, villagerKey)` (`(bool Ok, string Message)`) gives him every such pack's plans (added
    to `Plans[villagerKey]`) and answers `(true, "remakes: <villager key> has the plans of <mod>:<pack>[, <mod>:<pack>] from
    <player key>")`, logged; with nothing to give, or the switch off, `(false, <why>)` and nothing changes.
17. (1.4.0, Q8, Q9, Q10) `CanRemake(playerKey, villagerKey)` (bool) is true while the switch is on, that villager holds the
    plans of a pack from the player whose mod has it registered here now, and `Coins` says the player carries at least 5
    Gold Coins (`Build_TerrainMaterial_T6_Wetlands_Gold_Coins`). The pack made is the one of those the player set up last
    (the latest in `SetUp`). `CampPacks.Coins` (`Func<string, int?>?`, settable: Gold Coins in the bag, null can't tell),
    `TakeCoins` and `GiveCoins` (`Func<string, int, Task<bool>>?`, settable) are Kiln's side; any of them null is no
    remake.
18. (1.4.0, Q8, Q10) `Remake(playerKey, villagerKey)` (`Task<(bool Ok, string Message)>`; the message is the player's chat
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
19. (1.4.0, Q7, Q8) Cade's two talk topics are core's data file `core\quests\cade-kit.json` (it shows from the first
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
20. (1.4.0, Q11) `legends camps` adds, after the owed lines, for each player whose `SetUp` isn't empty: `set up by <player key>:
    <mod>:<pack>, ...` and, when Cade holds any from them, `plans with carpenter01 from <player key>: <mod>:<pack>, ...`. A
    player with no marks, or only emptied ones, adds nothing.
21. (1.4.0, Q11) `legends test remake unlock|reset [player name]` (Admin; its description has that usage text):
    `TestUnlock(playerKey)` marks the player as having set up every pack registered here with a `RemadeBy`, as an unpack
    would, and answers `remakes: <player key> has set up <mod>:<pack>[, ...]`, or `remakes: no pack here is remade by a
    villager`; `TestReset(playerKey)` empties their `SetUp` and every villager's `Plans` from them and answers `remakes:
    <player key>'s camps set up and plans with Cade cleared`. Both answers are logged; an unknown player is refused with
    why.
22. (1.4.0, Q4) The proof's pack gets `RemadeBy = "carpenter01"` and the proof asks `Legends.Has("remakes")` (and
    contract 1.6) before registering it, at its next test version, depending on `living-legends` `>=1.4.0` test builds.
    Living Lethargy turns the remake on for its own kit in its own spec.
23. (1.4.0, Q3) Core's version starts `1.4.0`. `integration\CONTRACT.md` describes `RemadeBy`, `Has("remakes")`, the price
    in Gold Coins and Cade's two topics, quoting "Make me a new camp kit."; `api-surface.json` is generated again (it has
    `string RemadeBy { get; init; }` and `RemakeMarks`); KILN-COMMANDS.md's part 2 lines lose their "spec'd, not built
    yet" marks; CHANGELOG.md's [Unreleased] gets the part 2 lines of the plan below.

### CHANGELOG [Unreleased] plan (the build writes these; this spec doesn't touch CHANGELOG.md)
- Part 1 (1.3.0-test.5), under Fixed: "Packing up a camp with a full bag no longer takes the camp down and loses the
  pack. Nothing comes up and chat says "Make room in your bag to pack up this camp."" and "A camp outside a base is no
  longer lost at a restart. The game still removes its tent, bag and fire, but the pack is back in your bag the next
  time you join that world. If your bag is full then, it waits and tries again each time you join." and "A pack still on its way to your bag when
  the world closes is no longer lost: it comes back the next time you join." Under Added, for
  mod makers: "`legends test fill` and `legends test unfill` fill a bag and empty it again, to try a full bag; `legends
  camps` lists packs owed to players."
- Part 2 (1.4.0), under Added: "Lost your camp kit? Once you've set its camp up, tell Cade Hawthorn you've drawn up
  plans for it. After that he makes you a new kit for 5 Gold Coins, any time. Turn it on with the "remake" switch on the
  Living Legends page; it starts off." For mod makers: "integration contract 1.6: `PackSpec.RemadeBy` lets Cade remake a
  pack; `Legends.Has("remakes")`. `legends test remake unlock|reset` sets or clears a player's marks."

## Known Kiln limits
Read in Kiln's docs (frostdev-ops/kiln main 85a154e; newest release 0.2.0-dev.33.36, mod API 0.2.79), the Kiln.Api XML
of SDK 33.4 and 33.34, and MODDING-LIMITS rows 117, 118, 300, 333 and 341. "Documented" means Kiln's pages say it works;
"seen" means someone saw it in a game.
- The trial give (Part 1, Q1): `GiveOptions.DryRun` "runs and rolls back the whole transaction" (`services\items.md`),
  in SDK 33.4; untried by us. Its answer comes a step later, so the bag can change before the real give, which stays all
  or nothing (rule 2). Added to MODDING-LIMITS.
- A camp outside a base (Part 1, Q1): the game keeps no prop placed outside a base over a restart (`services\build.md`,
  seen on servers 27054986 and 27094742; MODDING-LIMITS row 300). Core can only give the pack back; the camp itself is
  gone.
- A pack still held in memory when the world ends (Part 1, Q1, rule 7): on a dedicated server the shutdown save comes
  right after `ServerStoppingEvent` and takes `WorldData` as it is then (`modding\lifecycle.md` 34 to 35, `services\saves.md`
  events table); untried by us. For a world the game hosts (solo), the quit runs its leave save and shutdown save in one
  step (`services\saves.md` 479 to 484), and Kiln's pages don't say whether `ServerStoppingEvent` comes before that save:
  if it comes after, a pack owed only at the world's end is lost there as it is in test.4. Not seen either way. And a give
  the game carried out in the world's last step but never answered (core unloads before the answer) leaves the pack in
  the bag and owed too, so that join gives a second one; Kiln gives no way to ask whether that give went through.
- A pack of a mod that is off (Part 1, Q1): it stays owed but can't be given until the mod is back; a camp in a base of a
  mod that is off is lost with the mod's placed things (`legends-item-pipeline`).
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
- Unpacking, the room check, the ground, waiting on Kiln and `Use` giving back a waiting pack: the test.4 spec's
  (`C:\Dev\Enshrouded\LivingLegends\.modkit\specs\core-1.3-fix3\SPEC.md`). This spec changes `PackUp`, `WorldStarted`,
  `List` and adds to `CampPacks`; part 2's mark (rule 14) hooks wherever a camp is added, which is code the test.4 spec
  rewrites, so the part 2 build reads `Packs.cs` as test.4 left it.
- A journal quest for the plans (Q7), Cade taking materials as the plans (Q7), a price setting or a materials price
  (Q9), a once-per-loss limit (Q10), a remake by any other villager (Q4).
- Lethargy's own kit: it fills in `RemadeBy` in its own spec, after core 1.4.0 (Q2, Q3).
- Living Lore's longer story around Cade (Q2).
- The older tests pinned to core 1.3.0 or contract 1.5 (`VersionOfCore` starting `1.3.0`, `Contract` equal to `1.5`, the
  1.5 `legends contract` answer): core 1.4.0's own version change narrows them; part 2's build waits on it.
- Turning the proof off for a run to see marks kept (rule 13): offline only, since a mod that is off loses its placed
  things in that world.
- A pack owed at the world's end in a game (rule 7): Kiln's room answer can't be made to wait on purpose, so it is
  checked offline only.
- CHANGELOG.md itself: the build writes it from the plan above.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- PackUpAsksTheBagBeforeAnyPiece: (1.3.0-test.5) Fits is asked once before any piece comes up; full refuses with "Make room in your bag to pack up this camp.", can't tell or a throw with "Couldn't check your bag; try again.", nothing taken up or given; room packs up as before; no camp or not yours isn't asked; core sets Fits with DryRun
- WorldStartOwesThePackBack: (1.3.0-test.5) each camp outside a base becomes owed in order with its log line, also for a mod that isn't here; camps in a base stay; a second start owes nothing; LegendState.PacksOwed is the saved list
- JoinGivesOwedPacksBack: (1.3.0-test.5) a full bag keeps every pack owed with one "Make room" line; room gives each back with "Your Proof Camp Pack is back in your bag."; can't tell and a failed give stay owed with no chat; a missing mod's pack waits; nobody owed says nothing; core calls Joined
- WorldEndOwesThePacksStillWaiting: (1.3.0-test.5) at the world's end a pack waiting for Kiln and one whose give is unanswered go on the saved Owed list in order with their log line, no give is started and a second call owes nothing; a late yes takes that pack off the list; Joined gives the rest once; core calls WorldEnded before Use([])
- CampsListPacksOwed: (1.3.0-test.5) legends camps adds an "owed:" line per pack owed and nothing when none is
- FillCommandFillsTheBag: (1.3.0-test.5) legends test fill and unfill are Admin with their usage, fill one Twigs per empty slot unstacked and take Twigs back
- DocsDescribeThePackFix: (1.3.0-test.5) core is past test.4 on 1.3.0; CONTRACT.md (still 1.5), KILN-COMMANDS.md, api-surface.json and CHANGELOG [Unreleased] describe the fixes
- PackSaysWhoRemakesIt: (1.4.0) PackSpec.RemadeBy, null by default, takes only carpenter01 and refuses anything else naming RemadeBy; Has("remakes") and contract 1.6
- FirstCampMarksThePlayer: (1.4.0) a camp from a remade pack marks its player once; a pack not remade, or a refused unpack, marks nobody
- CadeTakesThePlans: (1.4.0) the plans topic needs the switch on and a camp set up, is Cade's only, per player; giving the plans logs and moves them to Cade, and the topic goes
- CadeRemakesForGold: (1.4.0) needs plans and 5 Gold Coins; a full bag or can't tell takes nothing; room takes 5 coins and gives the pack, again and again; a failed give hands the coins back; the switch off stops it
- MarksStayWhileThePackModIsOff: (1.4.0) marks and plans stay while the pack's mod is off, with no remake then, and work again when it's back; LegendState.Remakes is the saved list
- CadeHasTwoTalkTopics: (1.4.0) core/quests/cade-kit.json gives Cade's template the two topics with their texts, reply, predicates, calls and close, and no quest; core registers both predicates and actions and takes the coins with Items.Take
- RemakeSwitchAndTestCommands: (1.4.0) LegendsConfig.Remake starts off and is the switch "remake"; legends test remake unlock|reset is Admin, marks and clears; legends camps lists set-up and plans lines only when there are any
- DocsDescribeTheRemake: (1.4.0) core is 1.4.0; CONTRACT.md, KILN-COMMANDS.md, api-surface.json, the proof's RemadeBy and CHANGELOG [Unreleased] describe the remake

Part 1 is the first seven, part 2 the last eight; a part 1 build makes only the first seven pass, and every other existing
test must pass unchanged. Part 2's build also needs the older version and contract pins narrowed (Out of scope).

### In game
Run on the dedicated server and on the PC (solo), each step on both (standing rule). The lead backs up the world on each
before the test. Part 1 runs with core 1.3.0-test.5 and the proof test.4 left (legends-items-proof 0.2.0-test.12), with
`legends test items on` set; part 2 runs later with core 1.4.0's test build and the proof's next test build.
- Part 1 load check, server and PC, before the owner is called: kiln.log has living-legends 1.3.0-test.5 and legends-items-proof loaded, Faults 0, and no `refused`, `not registered 0x` or `needs a newer Kiln` line for either.
- `legends contract` answers and logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends camps` answers `camps: <n>` with no `owed:` line on a world where nobody is owed.
- `legends test fill <your character>` logs `test: filled <n> empty slots of <your character>'s bag with Twigs`, and `legends test unfill <your character>` logs `test: took back <n> Twigs from <your character>`.
- Part 2 load check, server and PC: kiln.log has living-legends 1.4.0 (its test build) loaded, Faults 0, no `KL312` and no Kiln quest or dialogue error naming `cade_kit` or `living-legends.remake`.
- `legends contract` answer ends `packs: yes; remakes: yes` and starts `contract: 1.6`.
- `legends switch` lists `remake off` on a world that never set it.

### Your steps
A. (Part 1) What core has. The lead fires: `legends contract`, then `legends camps`. PASS: the contract line above, and the camps answer has no `owed:` line.
B. (Part 1) Pack up with a full bag. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag (put any in a chest, so a give can't stack onto one), you place it outside your base on flat open ground; the lead fires `legends test fill <your character>`; you press E on "Pack up" on the tent; the lead fires `legends camps`. PASS: chat says `Make room in your bag to pack up this camp.`; the tent, the bag and the campfire still stand; your bag gained no Proof Camp Pack; `camps: 1` with each piece `(stands)`; kiln.log has `not packed up for ` with `their bag is full`. Screenshot.
C. (Part 1) The same by command (needs B). The lead fires: `legends camps pack <your character>`, then `legends camps`. PASS: the reply is `Make room in your bag to pack up this camp.`, every piece still stands and `camps: 1`.
D. (Part 1) With room again (needs B). The lead fires: `legends test unfill <your character>`; you press E on "Pack up"; the lead fires `legends camps`. PASS: all three pieces go, your bag gains one Proof Camp Pack, `camps: 0`, and kiln.log has `packed up by ` with `3 pieces taken up`.
E. (Part 1) A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you put every other Proof Camp Pack in a chest and place this one outside your base; then the restart: on the server the lead restarts the dedicated server and you join again; solo you quit to the desktop, start the game and load the world. Then the lead fires `legends camps`. PASS: the camp is gone; once you're in the world your bag has one Proof Camp Pack and chat says `Your Proof Camp Pack is back in your bag.`; `camps: 0` with no `owed:` line; kiln.log has `owed to ` with `its camp outside a base is gone after the restart`, then `given back to ` with `owed since a restart`.
F. (Part 1) A restart with a full bag. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag, you place it outside your base; the lead fires `legends test fill <your character>`; then the restart as in E; then the lead fires `legends camps`. PASS: no pack in your bag; chat says `Make room in your bag to pack up this camp.`; the answer has `owed: legends-items-proof:proof-pack to ` and your key; kiln.log has `waits: their bag is full`.
G. (Part 1) The next join gives it (needs F). The lead fires: `legends test unfill <your character>`; you leave and join again (server: disconnect and rejoin; solo: quit to the main menu and load the world); the lead fires `legends camps`. PASS: your bag has one Proof Camp Pack, chat says `Your Proof Camp Pack is back in your bag.`, and the answer has no `owed:` line.
H. (Part 2) The switch. The lead fires: `legends contract`, `legends switch`, then `legends switch remake on`. PASS: the contract line ends `remakes: yes`; the list has `remake off`; the answer is `remake on`.
I. (Part 2) Nothing to give before a camp. The lead fires: `legends test remake reset <your character>`; you talk to Cade Hawthorn (E). PASS: his talk page has no "I've drawn up plans for my camp kit." and no "Make me a new camp kit.".
J. (Part 2) Set the camp up, then give Cade the plans. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on flat ground; the lead fires `legends camps`, then `legends camps pack <your character>`; you talk to Cade and pick "I've drawn up plans for my camp kit."; the lead fires `legends camps`. PASS: the first answer has `set up by ` with `legends-items-proof:proof-pack`; Cade shows the topic and answers "Leave them with me. Bring me five gold and I'll make you another."; the second answer has `plans with carpenter01 from `; talking to him again, the plans topic is gone. Screenshot of the topic.
K. (Part 2) Not enough gold (needs J). You put any Gold Coins you carry in a chest; the lead fires `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 4 <your character>`; you talk to Cade; the lead fires `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 1 <your character>`; you talk to Cade again. PASS: with 4 coins there is no "Make me a new camp kit."; with 5 it shows.
L. (Part 2) A full bag (needs K). With no Proof Camp Pack in your bag, the lead fires: `legends test fill <your character>`; you pick "Make me a new camp kit.". PASS: chat says `Make room in your bag first.`; you still have 5 Gold Coins and no new pack.
M. (Part 2) The remake (needs K). The lead fires: `legends test unfill <your character>`; you pick "Make me a new camp kit."; the lead fires `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 5 <your character>`; you pick it again. PASS: each time chat says `Cade made you a new Proof Camp Pack for 5 Gold Coins.`, 5 coins go and one Proof Camp Pack comes; after the second you have no coins left and the topic is gone; kiln.log has `remakes: carpenter01 remade legends-items-proof:proof-pack for ` twice.
N. (Part 2) Kept over a restart (needs J). The lead fires: `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 5 <your character>`; then the restart as in E; then the lead fires `legends camps`; you talk to Cade. PASS: the answer still has your `set up by ` and `plans with carpenter01 from ` lines, and Cade has "Make me a new camp kit.".
O. (Part 2) The switch off. The lead fires: `legends switch remake off`; you talk to Cade; the lead fires `legends switch remake on`. PASS: with it off Cade has neither topic, and you keep your coins.
P. (Part 2) The test unlock. The lead fires: `legends test remake reset <your character>`, then `legends test remake unlock <your character>`; you talk to Cade. PASS: the reset answer is `remakes: <your key>'s camps set up and plans with Cade cleared`, the unlock answer `remakes: <your key> has set up legends-items-proof:proof-pack`, and Cade has "I've drawn up plans for my camp kit." with no pack placed.

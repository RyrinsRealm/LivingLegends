# Living Legends: get the camp kit back from Cade

## What it is
Two fixes and one new way back for a lost camp kit, in two parts that build and ship apart (Q3).

**Part 1, core 1.3.0-test.6 (contract 1.5).** A camp pack is no longer lost. Before any piece of a camp comes up,
core asks whether the pack fits your bag; with a full bag nothing comes up and chat says "Make room in your bag to pack
up this camp." A camp outside a base, which the game removes at a restart, now gives its pack back to its owner at their
next join; with a full bag it waits and tries again at each join (Q1). Part 1 builds after test.4 and test.5 (test.4 is the fix spec for the
test.3 faults, `C:\Dev\Enshrouded\LivingLegends\.modkit\specs\core-1.3-fix3\SPEC.md`, "the test.4 spec"), on
`core\Packs.cs` as that spec and the test.5 camp fix (PR 97) leave it, and can be built alone.
Part 2 (core 1.4.0, Cade's remake) moved to spec `core-cade-remake` (`.modkit\specs\core-cade-remake\SPEC.md`).

Every rule stands on the parts spec, the fix spec, the second fix spec and the test.4 spec unless a rule here names it.

## Rules

### Part 1: core 1.3.0-test.6, nothing lost to a full bag or a restart

1. (1.3.0-test.6, Q1) `CampPacks.Fits` (`Func<string, string, string, Task<(bool? Fits, string Why)>>?`, settable, null by
   default) asks, with the player's key, the mod's id and the pack's name, whether one pack would go into that player's
   bag: true it fits, false it doesn't, null Kiln can't tell, with a why for the log. Null (offline): it fits.
2. (1.3.0-test.6, Q1) Packing up (`PackUp`, from the "Pack up" prompt and `legends camps pack`) asks `Fits` once, after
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
3. (1.3.0-test.6, Q1) `OwedPack` (namespace `LivingLegends.Api`; settable `PlayerKey`, `ModId`, `Pack`, strings) is a pack
   owed back to a player. `CampPacks.Owed` (`List<OwedPack>`, get and set, empty by default) is the list the world's save
   keeps: `LegendState.PacksOwed` (`List<OwedPack>`, empty by default), and core sets `Legends.Packs.Owed =
   State.PacksOwed` where it calls `Use(State.Camps)`, and an empty list where the world ends.
4. (1.3.0-test.6, Q1) `WorldStarted()` still forgets every camp outside a base and answers how many, and each one it
   forgets is first added to `Owed`, in the order the camps were listed, logged `packs: <mod>:<pack> owed to <player
   key>: its camp outside a base is gone after the restart`. That holds for a pack whose mod isn't here at this start too:
   it stays owed until its mod is back. Camps in a base stay as now. A second call owes nothing more.
5. (1.3.0-test.6, Q1) `CampPacks.Joined(string playerKey)` (`Task<IReadOnlyList<string>>`, the chat lines for that player)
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
6. (1.3.0-test.6, Q1) In the game core calls `Legends.Packs.Joined(` for each player the first second its once-a-second
   tick finds them in the game after not being in it (a join, a rejoin, the host or solo player loading the world), and
   tells that player each line in chat as it tells the other pack lines. Who was in is kept in memory and cleared where
   the world ends. Core sets `Legends.Packs.Fits` where it sets `Room`: `Items.Give(player, pack, 1, options:
   GiveOptions.AllOrNothing | GiveOptions.DryRun)`; `Done` fits, `NoRoom` or `Partial` doesn't, any other status is can't
   tell with its status and message, and a player not in the game, a Kiln exception or a call Kiln doesn't allow there is
   can't tell.
7. (1.3.0-test.6, Q1) A pack test.4 still holds in memory when the world ends goes on the saved list instead of being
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
8. (1.3.0-test.6, Q11) `legends camps` (`CampPacks.List()`) adds one line per owed pack after the camps, `owed: <mod>:<pack>
   to <player key>`. With nothing owed there is no extra line, so its answer is as now.
9. (1.3.0-test.6, Q11) `legends test fill [player name]` (Admin): fills every empty slot of that player's bag (yours with
   no name) with one Twigs each (`"Material_T1_Twigs"`, `GiveOptions.NoMerge`, one give per slot of `FreeSlots()`), and
   answers and logs `test: filled <n> empty slots of <player>'s bag with Twigs` or `test: <player>'s bag has no empty
   slot`. `legends test unfill [player name]` (Admin): takes every Twigs out of that player's bag (`Items.Take`), so it
   works after a restart too, and answers and logs `test: took back <n> Twigs from <player>` or `test: <player> has no
   Twigs to take back`. An unknown player is refused with why. Both descriptions carry their usage text.
10. (1.3.0-test.6, Q3) Core's version is `1.3.0-test.6`; the contract stays 1.5 and the proof is not changed.
   `integration\CONTRACT.md` (Camp packs) says a full bag refuses a pack-up with `Make room in your bag to pack up this
   camp.` and that a camp outside a base is owed back and comes back at the owner's next join; `integration\api-
   surface.json` is generated again (it has `OwedPack`, `Fits` and `Joined(string playerKey)`);
   `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` already has the part 1 lines (written with this spec, marked "spec'd,
   not built yet"), and the build takes those marks off; CHANGELOG.md's [Unreleased] gets the part 1 lines of the plan
   below.

### CHANGELOG [Unreleased] plan (the build writes these; this spec doesn't touch CHANGELOG.md)
- Part 1 (1.3.0-test.6), under Fixed: "Packing up a camp with a full bag no longer takes the camp down and loses the
  pack. Nothing comes up and chat says "Make room in your bag to pack up this camp."" and "A camp outside a base is no
  longer lost at a restart. The game still removes its tent, bag and fire, but the pack is back in your bag the next
  time you join that world. If your bag is full then, it waits and tries again each time you join." and "A pack still on its way to your bag when
  the world closes is no longer lost: it comes back the next time you join." Under Added, for
  mod makers: "`legends test fill` and `legends test unfill` fill a bag and empty it again, to try a full bag; `legends
  camps` lists packs owed to players."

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

## Out of scope
- Unpacking, the room check, the ground, waiting on Kiln and `Use` giving back a waiting pack: the test.4 spec's
  (`C:\Dev\Enshrouded\LivingLegends\.modkit\specs\core-1.3-fix3\SPEC.md`). This spec changes `PackUp`, `WorldStarted`,
  `List` and adds to `CampPacks`.
- A pack owed at the world's end in a game (rule 7): Kiln's room answer can't be made to wait on purpose, so it is
  checked offline only.
- CHANGELOG.md itself: the build writes it from the plan above.
- Cade's remake: spec core-cade-remake, core 1.4.0.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- PackUpAsksTheBagBeforeAnyPiece: (1.3.0-test.6) Fits is asked once before any piece comes up; full refuses with "Make room in your bag to pack up this camp.", can't tell or a throw with "Couldn't check your bag; try again.", nothing taken up or given; room packs up as before; no camp or not yours isn't asked; core sets Fits with DryRun
- WorldStartOwesThePackBack: (1.3.0-test.6) each camp outside a base becomes owed in order with its log line, also for a mod that isn't here; camps in a base stay; a second start owes nothing; LegendState.PacksOwed is the saved list
- JoinGivesOwedPacksBack: (1.3.0-test.6) a full bag keeps every pack owed with one "Make room" line; room gives each back with "Your Proof Camp Pack is back in your bag."; can't tell and a failed give stay owed with no chat; a missing mod's pack waits; nobody owed says nothing; core calls Joined
- WorldEndOwesThePacksStillWaiting: (1.3.0-test.6) at the world's end a pack waiting for Kiln and one whose give is unanswered go on the saved Owed list in order with their log line, no give is started and a second call owes nothing; a late yes takes that pack off the list; Joined gives the rest once; core calls WorldEnded before Use([])
- CampsListPacksOwed: (1.3.0-test.6) legends camps adds an "owed:" line per pack owed and nothing when none is
- FillCommandFillsTheBag: (1.3.0-test.6) legends test fill and unfill are Admin with their usage, fill one Twigs per empty slot unstacked and take Twigs back
- DocsDescribeThePackFix: (1.3.0-test.6) core is past test.5 on 1.3.0; CONTRACT.md (still 1.5), KILN-COMMANDS.md, api-surface.json and CHANGELOG [Unreleased] describe the fixes

These seven are Part 1; a Part 1 build makes them pass, and every other existing test must pass unchanged. Part 2's
eight tests moved with it to spec `core-cade-remake`.

### In game
Run on the dedicated server and on the PC (solo), each step on both (standing rule). The lead backs up the world on each
before the test. Part 1 runs with core 1.3.0-test.6 and the proof on main (legends-items-proof 0.2.0-test.14), with
`legends test items on` set.
- Part 1 load check, server and PC, before the owner is called: kiln.log has living-legends 1.3.0-test.6 and legends-items-proof loaded, Faults 0, and no `refused`, `not registered 0x` or `needs a newer Kiln` line for either.
- `legends contract` answers and logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends camps` answers `camps: <n>` with no `owed:` line on a world where nobody is owed.
- `legends test fill <your character>` logs `test: filled <n> empty slots of <your character>'s bag with Twigs`, and `legends test unfill <your character>` logs `test: took back <n> Twigs from <your character>`.

### Your steps
A. (Part 1) What core has. The lead fires: `legends contract`, then `legends camps`. PASS: the contract line above, and the camps answer has no `owed:` line.
B. (Part 1) Pack up with a full bag. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag (put any in a chest, so a give can't stack onto one), you place it outside your base on flat open ground; the lead fires `legends test fill <your character>`; you press E on "Pack up" on the tent; the lead fires `legends camps`. PASS: chat says `Make room in your bag to pack up this camp.`; the tent, the bag and the campfire still stand; your bag gained no Proof Camp Pack; `camps: 1` with each piece `(stands)`; kiln.log has `not packed up for ` with `their bag is full`. Screenshot.
C. (Part 1) The same by command (needs B). The lead fires: `legends camps pack <your character>`, then `legends camps`. PASS: the reply is `Make room in your bag to pack up this camp.`, every piece still stands and `camps: 1`.
D. (Part 1) With room again (needs B). The lead fires: `legends test unfill <your character>`; you press E on "Pack up"; the lead fires `legends camps`. PASS: all three pieces go, your bag gains one Proof Camp Pack, `camps: 0`, and kiln.log has `packed up by ` with `3 pieces taken up`.
E. (Part 1) A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you put every other Proof Camp Pack in a chest and place this one outside your base on flat open ground; then the restart: on the server the lead restarts the dedicated server and you join again; solo you quit to the desktop, start the game and load the world. Then the lead fires `legends camps`. PASS: the camp is gone; once you're in the world your bag has one Proof Camp Pack and chat says `Your Proof Camp Pack is back in your bag.`; `camps: 0` with no `owed:` line; kiln.log has `owed to ` with `its camp outside a base is gone after the restart`, then `given back to ` with `owed since a restart`.
F. (Part 1) A restart with a full bag. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag, you place it outside your base on flat open ground; the lead fires `legends test fill <your character>`; then the restart as in E; then the lead fires `legends camps`. PASS: no pack in your bag; chat says `Make room in your bag to pack up this camp.`; the answer has `owed: legends-items-proof:proof-pack to ` and your key; kiln.log has `waits: their bag is full`.
G. (Part 1) The next join gives it (needs F). The lead fires: `legends test unfill <your character>`; you leave and join again (server: disconnect and rejoin; solo: quit to the main menu and load the world); the lead fires `legends camps`. PASS: your bag has one Proof Camp Pack, chat says `Your Proof Camp Pack is back in your bag.`, and the answer has no `owed:` line.

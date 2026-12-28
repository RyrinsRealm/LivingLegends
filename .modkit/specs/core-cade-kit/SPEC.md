# Living Legends: get the camp kit back from Cade

## What it is
Two fixes and one new way back for a lost camp kit, in two parts that build and ship apart (Q3).

**Part 1, core 1.3.0-test.6 (contract 1.5).** A camp pack is no longer lost. Before any piece of a camp comes up,
core asks whether the pack fits your bag; with a full bag nothing comes up and the line under your XP says "Make room in
your bag to pack up this camp." A camp outside a base, which the game removes at a restart, now gives its pack back to its
owner at their next join; with a full bag it waits and tries again at each join (Q1). Test.6 also fixes what test.5 found
on the server: a camp's pieces can't be broken (Q12), a camp that loses a piece anyway is packed up for its owner (Q13),
every camp line shows on the game's own line under the +XP line, so text chat off no longer hides it (Q14), the room check
counts a thing Kiln can't measure as in the way (Q15) and lets plants be (Q18), and the proof's pack shows the whole camp
while it is placed (Q16). Part 1 builds after test.4 and test.5 (test.4 is the fix spec for the test.3 faults,
`C:\Dev\Enshrouded\LivingLegends\.modkit\specs\core-1.3-fix3\SPEC.md`, "the test.4 spec"; test.5 is
`C:\Dev\Enshrouded\LivingLegends\.modkit\specs\core-1.3-fix4\SPEC.md`, "the test.5 spec"), on `core\Packs.cs` and
`core\PartsInGame.cs` as those specs and PR 97 leave them, and can be built alone.
Part 2 (core 1.4.0, Cade's remake) moved to spec `core-cade-remake` (`.modkit\specs\core-cade-remake\SPEC.md`).

Every rule stands on the parts spec, the fix spec, the second fix spec, the test.4 spec and the test.5 spec unless a rule
here names it.

## Rules

### Part 1: core 1.3.0-test.6, nothing lost to a full bag or a restart

1. (1.3.0-test.6, Q1) `CampPacks.Fits` (`Func<string, string, string, Task<(bool? Fits, string Why)>>?`, settable, null by
   default) asks, with the player's key, the mod's id and the pack's name, whether one pack would go into that player's
   bag: true it fits, false it doesn't, null Kiln can't tell, with a why for the log. Null (offline): it fits.
2. (1.3.0-test.6, Q1; delivery changed by Q14, rule 14) Packing up (`PackUp`, from the "Pack up" prompt and `legends
   camps pack`) asks `Fits` once, after the checks it has now (no camp, not yours, already on its way) and before the
   first piece comes up. While it waits for the answer the camp counts as on its way, so a second try answers `The pack
   is on its way to your bag.`
   - false: no piece comes up, nothing is given, the camp stays listed whole, the answer is `(false, "Make room in your
     bag to pack up this camp.")` and the log has `packs: <mod>:<pack> not packed up for <player key>: their bag is full`.
   - null, or `Fits` throwing: the same, with the answer `(false, "Couldn't check your bag; try again.")` and the log
     `packs: <mod>:<pack> not packed up for <player key>: Kiln can't tell whether the pack fits their bag: <why or the
     throw's message>`.
   - true: it packs up as now. A give that still fails after that (the bag changed meanwhile) keeps today's answer:
     the camp stays listed with no pieces and the next try gives the pack.
   From the prompt, a refusal's answer is shown to the player as rule 14 says (the line under their XP); `legends camps
   pack` still replies to whoever fired it. The game's own pick-up of a piece (`PickedUp`) is not changed.
3. (1.3.0-test.6, Q1) `OwedPack` (namespace `LivingLegends.Api`; settable `PlayerKey`, `ModId`, `Pack`, strings) is a pack
   owed back to a player. `CampPacks.Owed` (`List<OwedPack>`, get and set, empty by default) is the list the world's save
   keeps: `LegendState.PacksOwed` (`List<OwedPack>`, empty by default), and core sets `Legends.Packs.Owed =
   State.PacksOwed` where it calls `Use(State.Camps)`, and an empty list where the world ends.
4. (1.3.0-test.6, Q1) `WorldStarted()` still forgets every camp outside a base and answers how many, and each one it
   forgets is first added to `Owed`, in the order the camps were listed, logged `packs: <mod>:<pack> owed to <player
   key>: its camp outside a base is gone after the restart`. That holds for a pack whose mod isn't here at this start too:
   it stays owed until its mod is back. Camps in a base stay as now. A second call owes nothing more. A camp rule 12
   packed up is no longer listed, so it is never owed here as well.
5. (1.3.0-test.6, Q1; delivery changed by Q14, rule 14) `CampPacks.Joined(string playerKey)` (`Task<IReadOnlyList<string>>`,
   the lines for that player) goes through that player's owed packs in order:
   - a pack its mod hasn't registered here stays owed, logged `packs: <mod>:<pack> owed to <player key> waits: <mod> has
     no pack <pack> here`, with no line for the player;
   - otherwise `Fits` is asked. false: it stays owed, logged `... waits: their bag is full`; null or a throw: it stays,
     logged `... waits: Kiln can't tell whether it fits their bag: <why>`; true: the pack is given as a pack-up gives it
     (`GiveConfirmed`, or `giveBack` offline). Given: it leaves `Owed`, logged `packs: <mod>:<pack> given back to <player
     key>: owed since a restart`, and the player gets `Your <the pack prop's DisplayName> is back in your bag.`; not
     given: it stays, logged `... waits: the pack couldn't be put in their bag`.
   - When any of them waited on a full bag, the player gets `Make room in your bag to pack up this camp.` once, after
     the other lines. A player with nothing owed gets no line and nothing is asked.
6. (1.3.0-test.6, Q1; delivery changed by Q14, rule 14) In the game core calls `Legends.Packs.Joined(` for each player the
   first second its once-a-second tick finds them in the game after not being in it (a join, a rejoin, the host or solo
   player loading the world), and shows that player each line as rule 14 says. Who was in is kept in memory and cleared
   where the world ends. Core sets `Legends.Packs.Fits` where it sets `Room`: `Items.Give(player, pack, 1, options:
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
   ended, so it is no longer owed`; a no leaves it owed. That way no pack is both given by test.4's give and owed. This
   holds for a pack rule 12 is giving back too.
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
10. (1.3.0-test.6, Q3; the proof's version changed by Q16) Core's version is `1.3.0-test.6`; the contract stays 1.5. The
   proof changes only as rule 17 says: `legends-items-proof` goes from `0.2.0-test.14` to `0.2.0-test.15`, still
   depending on `living-legends >=1.3.0-test.5`. `integration\CONTRACT.md` (Camp packs) says a full bag refuses a pack-up
   with `Make room in your bag to pack up this camp.` and that a camp outside a base is owed back and comes back at the
   owner's next join; `integration\api-surface.json` is generated again (it has `OwedPack`, `Fits`, `Joined(string
   playerKey)` and `Lost()`); `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` already has the part 1 lines (written with
   this spec, marked "spec'd, not built yet"), and the build takes those marks off; CHANGELOG.md's [Unreleased] gets the
   part 1 lines of the plan below.

### Part 1, continued: what test.5 found (core 1.3.0-test.6)

11. (1.3.0-test.6, Q12) Every piece of every listed camp, tent, bag and fire, in and outside a base, is held in Kiln's god
   mode, `Combat.SetInvulnerable(entity)`, so a hit can't break it:
   - right after `PlacePiece` puts a piece down, on the entity `Build.PlaceProp` answered;
   - and in core's once-a-second camp keeping (`KeepCamps`), for each piece of each listed camp with a player within 32 m
     (`PlayerNear`, as `KeepPrompt` asks): the piece's prop is found as `PropNear` finds it, and when
     `Combat.IsInvulnerable(entity)` is false (a piece that loaded in again is a new hold, since Kiln lets go of an entity
     that went away, and core's holds end when core unloads), it is set again. That covers a camp read from a save, a
     rejoin and a hot reload.
   Each time it is set, once per entity, the log has `packs: <mod>:<pack>'s <piece> for <player key> can't be broken now`;
   a Kiln exception (`KilnUnavailableException`, `InvalidOperationException`, `ArgumentException`) or a false answer is
   logged once per entity, `packs: <mod>:<pack>'s <piece> for <player key> could not be made unbreakable: <why>`, and core
   tries again the next second without logging again. Core doesn't listen to hits (`EntityHurtEvent` stays out of its
   sources: a listener makes Kiln hold every hit in the world a step). Packing up, the game's Pick up and `Build.RemoveProp`
   are not changed; whether they still work on a piece in god mode is what steps I and J show.
12. (1.3.0-test.6, Q13) `CampPacks.Lost()` (public, `Task<IReadOnlyList<(string PlayerKey, string Line)>>`) finds camps
   that lost a piece some way core didn't see, and packs them up. Core calls `Legends.Packs.Lost()` each second in
   `KeepCamps`, after `Watch()`, and shows each line to its player as rule 14 says (a player not in the game: logged
   `packs: '<line>' was not shown: <player key> isn't in the game`, as `RetryUnpacks` does).
   - For each listed camp that has pieces and isn't being given (`giving`), `Stands` is asked for each piece. A piece
     answered false on 3 calls in a row is lost (one answer that isn't false starts its count again; null, which is
     offline or no player near, is never a loss). The first lost piece in the camp's order settles it.
   - Every other piece whose `Stands` isn't false is taken up (`removeAt`). If one won't come up, the camp stays listed
     with only the pieces that wouldn't come up, nothing is given, the player gets no line, and the log has `packs:
     <mod>:<pack> for <player key> lost its <piece>; <prop> would not come up, so the camp stays listed with what is
     left`.
   - Otherwise the camp leaves the list (and `Watch`'s) before anything is asked, logged `packs: <mod>:<pack> for <player
     key> lost its <piece>, so it was packed up: <n> pieces taken up`, and the mod's `PackedUp` is told. Then `Fits` is
     asked (player key, mod id, pack):
     - true: the pack is given through test.4's give (it goes on the `waiting` list through `GiveOwed`, with the reason
       `: its camp lost its <piece>`), so a failed give is tried again each second by `Retry`, and one still open when
       the world ends is owed by rule 7. Given, the log has `packs: <mod>:<pack> for <player key> given back: its camp
       lost its <piece>`. The lines: `Your camp lost its <piece's DisplayName>, so it was packed up for you.`
     - false: an `OwedPack` goes on `Owed`, logged `packs: <mod>:<pack> owed to <player key>: its camp lost its <piece>
       and their bag is full`. The lines: the lost line, `Make room in your bag to pack up this camp.`, then `Your <the
       pack prop's DisplayName> comes back the next time you join.`
     - null or a throw: an `OwedPack` goes on `Owed`, logged `packs: <mod>:<pack> owed to <player key>: its camp lost its
       <piece> and Kiln can't tell whether it fits their bag: <why or the throw's message>`. The lines: the lost line,
       then `Your <pack's DisplayName> comes back the next time you join.`
   - `<piece>` in the log is the piece's prop name; in a line it is the registered prop's or bed's `DisplayName`
     ("Proof Tent", "Proof Campfire"). Since the camp is off the list before its pack is given or owed, a restart can't
     owe it again (rule 4) and no pack is both given and owed (rule 7). An owed pack comes back at the next join (rule 5).
   A camp of a mod that isn't here reads null for every piece (`PieceStands` has no block id), so it is never packed up
   this way; its owed pack, if any, waits as rule 5 says.
13. (1.3.0-test.6, Q13) `legends test camps lose <piece number> [player name]` (Admin, its description carries that usage
   text): takes up piece n (1 to 8, the pack's order) of that player's newest camp (yours with no name) without packing
   up, so rule 12 can be tried: `CampPacks.Lose(string playerKey, int piece)` (internal, `(bool Ok, string Message)`)
   calls `removeAt` for that piece and leaves the camp listed as it was. It answers and logs `test: took up piece <n>
   (<prop>) of <player key>'s camp without packing up`, or refuses with `test: <player key> has no camp`, `test: <player
   key>'s camp has no piece <n>` or `test: piece <n> (<prop>) of <player key>'s camp didn't come up`. A number that isn't
   1 to 8 and an unknown player are refused with the usage text and with why.
14. (1.3.0-test.6, Q14) Every line core shows a player about a camp goes on the game's own line under the +XP line:
   `TellPlayer` calls `Notices.ShowAt(player, text, NoticePlace.GameLine, ToastKind.Info, 8, true)` (8 seconds, Kiln's chat
   fallback on) and no longer `Chat.Tell(`. That is every refusal of an unpack (no room, too steep, can't check, the pack
   mod's own refusal such as the proof's `You already have a camp set up.`), the prompt's pack-up answers (rule 2), the
   join lines (rules 5 and 6), the lost lines (rule 12) and the retry lines. Shown, the log has `packs: told <player
   name> (<Delivery>): <text>` (`Shown`, `Sent` or `Chat`, Kiln's `NoticeResult.Delivery`); not shown, `packs: '<text>' was
   not shown: <Reason or the exception's message>`. The log lines each rule already writes stay. Rules 2, 5 and 6 change
   only in where their lines show. The contract's own notice (`contract: the notice was not shown in chat`) is not a camp
   line and stays as it is.
15. (1.3.0-test.6, Q15) Core's `Room` (`RoomFor`) keeps the test.5 spec's rays and `Build.PropsOverlapping(...,
   PropExtent.Collider, PropFilter.All)`; a match (not in `justRemoved`, not a plant, rule 16) is in the way as now. When
   the overlap answer isn't `Complete`, core no longer trusts the pack's ghost: it lists the things standing in the piece's
   box with `Build.Props(min, max, PropFilter.All)` (the box `RoomFor` already built), and for each one not in
   `justRemoved`, not already a match and not a plant, asks `Build.PropColliderBounds(entity)`: null (gone) is skipped;
   `ColliderKnown` with no `Collider`, or a `Collider` that doesn't meet the piece's box, is clear; a `Collider` that meets
   it, or `ColliderKnown` false, is in the way, `(false, "<its DisplayName> is in the way")`. The first in the way
   answers. The log line keeps its start and loses its end: `packs: things near <mod>:<piece> couldn't all be measured:
   <Reason>; each thing in its space was asked on its own` (the words `the pack's ghost checked them` leave core, comments
   included). A Kiln exception is can't tell with its message, as now.
16. (1.3.0-test.6, Q18) The world's scattered plants don't count as in the way: `RoomBox.IsScatter(string templateName,
   string displayName)` (static, pure, any visibility) is true when the template name starts with `Scatter_` or the name
   players read starts with `Scatter ` (both ignoring case), and `RoomFor` skips those things in the overlap matches and in
   rule 15's one-by-one check (`PlacedProp.TemplateName` and `DisplayName`). Rocks (`Destructible Resource Stone`) and
   everything else still count. A plant stays where it is, so it may poke through the tent's floor.
17. (1.3.0-test.6, Q16) The proof's pack shows the whole camp while it is placed. `models-src\camp.py` writes
   `models\proof-pack.glb` as one model of the camp as it stands from the pack's spot: the proof tent's model at x 0, z
   -1.6, the proof bedroll's model at x -0.8, z -2.1 turned 270 degrees, and a ring of eight stones about 1 m across
   standing in for the fire at z 3 (the campfire piece is the game's bonfire look, with no model of the proof's own), all
   standing on y 0 (about 3.2 m wide, z -3.7 to about 3.6, 2.8 m high). The pack keeps `Model = "models/proof-pack.glb"`,
   its icon, its `PlacingSize` 3.4 x 3 x 7.4 and its `assets\cook.json` step; its cooked files are made again (`kiln cook`
   on an unpacked copy, as the test.5 spec's rule 5). Core changes nothing for it. The proof's comment on the pack says it
   is the whole camp, not a rolled bundle. Living Lethargy 1.1's real kit makes its pack model the same way (its own spec).
18. (1.3.0-test.6, Q17) Core's "Pack up" stays a tap (Kiln's prompts have no hold) and stays on the tent in and outside a
   base: no code change. In a base the game's own held Pick up works on the tent as well; outside a base only core's
   shows (step N). A Kiln ask for a held prompt is drafted in `.modkit\specs\core-cade-kit\kiln-ask-hold-prompt.md` for
   Marshall to send or not; nothing is sent.
19. (1.3.0-test.6, Q12 to Q18) Docs: `integration\CONTRACT.md` (Camp packs) says a camp's pieces `can't be broken` (Kiln's
   god mode, set again when a piece loads), a camp that loses a piece is `packed up for you` with its pack given or owed,
   camp lines show on the game's line under the `+XP line` (Kiln's chat fallback for a game that can't draw it), a thing
   Kiln can't measure in a piece's space is in the way, and things named `Scatter_` are not. `KILN-COMMANDS.md` has the
   `legends test camps lose <piece number> [player name]` row and the test.6 line's new log lines (written with this
   spec, marked "spec'd, not built yet"; the build takes the marks off). CHANGELOG.md's [Unreleased] gets the plan's
   lines below.
20. (1.3.0-test.6, Marshall approved 2026-12-28; both tests are narrowed as listed) Older tests this build can't pass
   unchanged. They are locked by the test.5 spec and the second fix spec; Marshall OK'd narrowing them on 2026-12-28, and
   each narrowed spot says so in a comment:
   - `Core130Fix4Tests.DocsDescribeTheFourthFix` pins `Assert.Equal("1.3.0-test.5", VersionOfCore())`, the proof's
     `<Version>0.2.0-test.14</Version>` and its dependency `>=1.3.0-test.5"`. Rule 10 (core 1.3.0-test.6, there since
     before Q12) and rule 17 (proof 0.2.0-test.15) both fail it. Narrowed to: core `1.3.0-test.5` or later on
     1.3.0, the proof `0.2.0-test.14` or later, the dependency `>=1.3.0-test.5` or later.
   - `Core130Fix2Tests.ProofPackIsARolledBundle` wants `proof-pack.glb` knee high (0.3 to 0.6 m) and at most 1.2 m long.
     Rule 17 (Q16) makes it the whole camp. Narrowed: the bounds part is gone (this spec's
     `ProofPackShowsTheWholeCamp` checks the new bounds); the model, icon and cook lines stay.

### CHANGELOG [Unreleased] plan (the build writes these; this spec doesn't touch CHANGELOG.md)
- Part 1 (1.3.0-test.6), under Fixed: "Packing up a camp with a full bag no longer takes the camp down and loses the
  pack. Nothing comes up and you're told "Make room in your bag to pack up this camp."" and "A camp outside a base is no
  longer lost at a restart. The game still removes its tent, bag and fire, but the pack is back in your bag the next
  time you join that world. If your bag is full then, it waits and tries again each time you join." and "A pack still on
  its way to your bag when the world closes is no longer lost: it comes back the next time you join." and "A camp's tent,
  bag and fire can't be broken any more, in or outside a base. In test.5 one torch swing knocked a tent down." and "A camp
  that lost a piece anyway is packed up for you, and its pack goes back in your bag (or comes back at your next join if
  your bag is full)." and "Camp messages now show on the line under your XP, so you see them even with the server's text
  chat off." and "Ferns, bushes and grass no longer stop a camp from unpacking. Rocks still do." and "A camp is refused
  next to anything core can't measure, instead of going up into it." Under Added, for mod makers: "`legends test fill` and
  `legends test unfill` fill a bag and empty it again, to try a full bag; `legends test camps lose` takes one piece of a
  camp away, to try a lost piece; `legends camps` lists packs owed to players."

## Known Kiln limits
Read in Kiln's docs (frostdev-ops/kiln main 85a154e and cef71dd; newest release 0.2.0-dev.33.40 on the server and the PC
at test.5, mod API 0.2.79), the Kiln.Api XML of SDK 33.4 and 33.34, test.5's results and kiln.logs, and MODDING-LIMITS
rows 117, 118, 300, 333, 336, 341 and 369. "Documented" means Kiln's pages say it works; "seen" means someone saw it in a
game.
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
- God mode on a placed thing (Q12, rule 11): `Combat.SetInvulnerable` is documented for any entity ("damage hits on it are
  dropped before they apply", SDK 33.34 XML; `services\combat.md`), lab-tested on a creature only. The game hits a placed
  thing through its `Destructible` part, and Kiln's pages don't say whether that hit reaches god mode; nobody has tried it
  on a prop. Nor is it written whether the game's Pick up and `Build.RemoveProp` still work on a prop in god mode. Steps I,
  J and K are the proof: a piece that still breaks, or won't pack up, fails and goes back to Marshall before release. The
  hold ends when core unloads and when the piece unloads; core sets it again within a second of a player coming near.
  Added to MODDING-LIMITS.
- A lost piece (Q13, rule 12): `Build.Props` lists only loaded props, so a piece reads gone only with a player within 32 m
  (`PieceStands`, seen working in test.5 step N). A camp nobody is near is never packed up, and core can't tell a broken
  piece from one taken away some other way (`EntityLeaveLevelEvent` also fires when things unload, so it isn't used).
- A server's line under the XP line (Q14, rule 14): `Notices.ShowAt(..., NoticePlace.GameLine, ...)` is documented since
  0.2.0-dev.31.35 with a chat fallback; `services\notices.md` "Not seen in a real game" covers every path to a player, and
  a server's notice to the host or to a joined player, and the game's HUD line itself, are untried. A joined game that
  can't draw the line gets Kiln's toast at the top middle; only a player without Kiln gets chat, and with the server's
  text chat off that player sees nothing. Step Q is the proof, on the server only. Added to MODDING-LIMITS.
- Things Kiln can't measure (Q15, rule 15): `Build.PropColliderBounds` answers for one thing with `ColliderKnown` (SDK
  33.34); untried by us. Core asks only the things whose spot is inside a piece's box, so an unmeasured thing standing
  outside it and reaching in isn't caught, and one inside that wouldn't really touch the tent refuses anyway (test.5 had 23
  unmeasured lines; some of those camps may now be refused). The pack's placing box doesn't hold the ghost back by a wall
  (test.5 step P, MODDING-LIMITS row 369), so core's refusal is what stops a camp there. Added to MODDING-LIMITS.
- Plants (Q18, rule 16): Kiln gives no plant group for props (`services\build.md` filters), so core goes by the name
  (`Scatter_`, read from test.5's `Scatter Grassland Ripfern C` and `Scatter Grassland Above Bush`). A scattered thing
  that isn't a plant won't block either, and a plant can poke through the tent's floor.
- The whole-camp ghost (Q16, rule 17): the game draws a prop's own model as its ghost (`modding\world-blocks.md`: `Model`
  "sets all three places a model shows: what stands, the ghost under the cursor, and the item's picture"; seen with the
  roll in test.5 step J). A ghost this big is untried; a dedicated server draws none (your game draws it). For the moment
  the pack stands before core swaps in the pieces it collides as the box around its model (`world-blocks.md`), which is
  untried with a player standing in that space.
- A held prompt (Q17, rule 18): Kiln's `OfferOptions` have `Sequence`, `RangeMeters`, `LowPriority`, `BuildMode`, `Reach`
  and `From`, and no hold (`modding\offers.md`, Kiln 0.2.0-dev.33.40), so core's Pack up is a tap. Why the game's Pick up
  doesn't show outside a base isn't in Kiln's docs (seen in test.5 steps L and N). The ask is drafted, not sent.

## Out of scope
- Unpacking, the ground, the rays, waiting on Kiln and `Use` giving back a waiting pack: the test.4 and test.5 specs'.
  This spec changes `PackUp`, `WorldStarted`, `List`, `RoomFor`'s overlap part and `TellPlayer`, and adds to `CampPacks`.
- Cancelling hits on camp pieces (`EntityHurtEvent`): not picked (Q12); god mode only.
- A held "Pack up" or showing only the game's Pick up in a base (Q17): not in test.6; the Kiln ask is a draft for Marshall.
- Sending anything to Kiln's developer: a draft only, sent with Marshall's OK.
- The real camp kit's models and whole-camp ghost: Living Lethargy 1.1, its own spec.
- The proof tent's poles (test.5 step M note): a stand-in model, no fix.
- Any native plugin or DLL.
- A pack owed at the world's end in a game (rule 7): Kiln's room answer can't be made to wait on purpose, so it is
  checked offline only.
- The older tests rule 20 lists: narrowed by this spec with Marshall's OK (2026-12-28), as rule 20 lists.
- CHANGELOG.md itself: the build writes it from the plan above.
- Cade's remake: spec core-cade-remake, core 1.4.0.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- PackUpAsksTheBagBeforeAnyPiece: (1.3.0-test.6) Fits is asked once before any piece comes up; full refuses with "Make room in your bag to pack up this camp.", can't tell or a throw with "Couldn't check your bag; try again.", nothing taken up or given; room packs up as before; no camp or not yours isn't asked; core sets Fits with DryRun
- WorldStartOwesThePackBack: (1.3.0-test.6) each camp outside a base becomes owed in order with its log line, also for a mod that isn't here; camps in a base stay; a second start owes nothing; LegendState.PacksOwed is the saved list
- JoinGivesOwedPacksBack: (1.3.0-test.6) a full bag keeps every pack owed with one "Make room" line; room gives each back with "Your Proof Camp Pack is back in your bag."; can't tell and a failed give stay owed with no line; a missing mod's pack waits; nobody owed says nothing; core calls Joined
- WorldEndOwesThePacksStillWaiting: (1.3.0-test.6) at the world's end a pack waiting for Kiln and one whose give is unanswered go on the saved Owed list in order with their log line, no give is started and a second call owes nothing; a late yes takes that pack off the list; Joined gives the rest once; core calls WorldEnded before Use([])
- CampsListPacksOwed: (1.3.0-test.6) legends camps adds an "owed:" line per pack owed and nothing when none is
- FillCommandFillsTheBag: (1.3.0-test.6) legends test fill and unfill are Admin with their usage, fill one Twigs per empty slot unstacked and take Twigs back
- DocsDescribeThePackFix: (1.3.0-test.6) core is past test.5 on 1.3.0; CONTRACT.md (still 1.5), KILN-COMMANDS.md, api-surface.json and CHANGELOG [Unreleased] describe the fixes
- CampPiecesCantBeBroken: (rule 11, Q12) core sets and checks Kiln's god mode on camp pieces with its log lines, and doesn't listen to hits
- LostPiecePacksTheCampUp: (rule 12, Q13) a piece gone on 3 reads in a row packs the camp up (nobody near or one good read never does), takes up the rest, gives the pack with "Your camp lost its Proof Tent, so it was packed up for you.", and the next restart owes nothing for it; core calls Lost
- LostPieceWithAFullBagIsOwedOnce: (rule 12, Q13) with a full bag the pack is owed once with the lost line, "Make room" and "comes back the next time you join", the restart adds nothing and the next join gives it once; can't tell is owed with no "Make room"
- TestCommandTakesAPieceAway: (rule 13, Q13) Lose takes up one piece and leaves the camp listed, refuses a missing camp or piece; legends test camps is Admin with its usage
- CampLinesGoUnderTheXpLine: (rule 14, Q14) TellPlayer shows camp lines with Notices.ShowAt on NoticePlace.GameLine, logs "packs: told ", and no longer calls Chat.Tell
- RoomAsksEachThingItCantMeasure: (rule 15, Q15) the room check asks Build.PropColliderBounds and ColliderKnown per thing, keeps "couldn't all be measured", says "is in the way", and the "ghost checked them" wording is gone
- PlantsDontBlockACamp: (rule 16, Q18) RoomBox.IsScatter is true for Scatter_ templates and "Scatter " names, false for the rock and everything else
- ProofPackShowsTheWholeCamp: (rule 17, Q16) the proof's pack model is the whole camp (3.2 m wide, z -3.7 to about 3.6, 2.8 m high) with its model, cook step and placing size kept
- DocsDescribeTheCampFix: (rules 10 and 19) core past test.5, the proof at 0.2.0-test.15, and CONTRACT.md, KILN-COMMANDS.md, api-surface.json and CHANGELOG [Unreleased] describe test.6's camp fixes

These fifteen are Part 1; a Part 1 build makes them pass. Every other existing test must pass unchanged, except the two
rule 20 names, which this spec narrowed with Marshall's OK (rule 20). Part 2's eight tests moved with it to spec `core-cade-remake`.

### In game
Test.6 has two rounds: one on the dedicated server, joined from the PC, and one solo on the PC, each step on both unless
it says why not (standing rule). The lead backs up the world on each before the test. Both run core 1.3.0-test.6 and
legends-items-proof 0.2.0-test.15, with `legends test items on` set.
- Load check, server and PC, before the owner is called: kiln.log has living-legends 1.3.0-test.6 and legends-items-proof 0.2.0-test.15 loaded, Faults 0, and no `refused`, `not registered 0x`, `not cooked` or `needs a newer Kiln` line for either.
- `legends contract` answers and logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends camps` answers `camps: <n>` with no `owed:` line on a world where nobody is owed.
- `legends test fill <your character>` logs `test: filled <n> empty slots of <your character>'s bag with Twigs`, and `legends test unfill <your character>` logs `test: took back <n> Twigs from <your character>`.
- `legends test camps lose 1 <your character>` with no camp up answers and logs `test: <your key> has no camp`.

### Your steps
Each step runs in the server round and in the solo round, except Q (server only: solo has no server text chat to turn off). A step that needs an earlier one says so. "The line under your XP" is the game's line under the +XP line, where it shows skill points and pickups.
A. (Part 1) What core has. The lead fires: `legends contract`, then `legends camps`. PASS: the contract line above, and the camps answer has no `owed:` line.
B. (Part 1) Pack up with a full bag. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag (put any in a chest, so a give can't stack onto one), you place it outside your base on flat open ground; the lead fires `legends test fill <your character>`; you press E on "Pack up" on the tent; the lead fires `legends camps`. PASS: the line under your XP says `Make room in your bag to pack up this camp.`; the tent, the bag and the campfire still stand; your bag gained no Proof Camp Pack; `camps: 1` with each piece `(stands)`; kiln.log has `not packed up for ` with `their bag is full`. Screenshot.
C. (Part 1) The same by command (needs B). The lead fires: `legends camps pack <your character>`, then `legends camps`. PASS: the reply is `Make room in your bag to pack up this camp.`, every piece still stands and `camps: 1`.
D. (Part 1) With room again (needs B). The lead fires: `legends test unfill <your character>`; you press E on "Pack up"; the lead fires `legends camps`. PASS: all three pieces go, your bag gains one Proof Camp Pack, `camps: 0`, and kiln.log has `packed up by ` with `3 pieces taken up`.
E. (Part 1) A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you put every other Proof Camp Pack in a chest and place this one outside your base on flat open ground; then the restart: on the server the lead restarts the dedicated server and you join again; solo you quit to the desktop, start the game and load the world. Then the lead fires `legends camps`. PASS: the camp is gone; once you're in the world your bag has one Proof Camp Pack and the line under your XP says `Your Proof Camp Pack is back in your bag.`; `camps: 0` with no `owed:` line; kiln.log has `owed to ` with `its camp outside a base is gone after the restart`, then `given back to ` with `owed since a restart`.
F. (Part 1) A restart with a full bag. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag, you place it outside your base on flat open ground; the lead fires `legends test fill <your character>`; then the restart as in E; then the lead fires `legends camps`. PASS: no pack in your bag; the line under your XP says `Make room in your bag to pack up this camp.`; the answer has `owed: legends-items-proof:proof-pack to ` and your key; kiln.log has `waits: their bag is full`.
G. (Part 1) The next join gives it (needs F). The lead fires: `legends test unfill <your character>`; you leave and join again (server: disconnect and rejoin; solo: quit to the main menu and load the world); the lead fires `legends camps`. PASS: your bag has one Proof Camp Pack, the line under your XP says `Your Proof Camp Pack is back in your bag.`, and the answer has no `owed:` line.
H. (Q16) The whole camp as a ghost. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you take the pack to place it outside your base on flat open ground, turn it a full circle slowly before placing, then place it; the lead fires `legends camps`. PASS: while you place it the ghost is the whole camp, the tent with the bag inside along its left side and a ring of stones where the fire goes, turning with you; once placed the tent, bag and campfire stand where the ghost showed them, and `camps: 1`. FAIL: say what the ghost showed. Screenshot while placing and after.
I. (Q12) Hits outside a base (needs H). The lead fires: `legends items give Tool_Torch01 1 <your character>`; you hit the tent, the bag and the campfire five times each with the torch, then five times each with a weapon of your own; then the lead fires `legends camps`; then you press E on "Pack up". PASS: nothing breaks, falls or disappears; `camps: 1` with each piece `(stands)`; kiln.log has `can't be broken now` for proof-tent, proof-bedroll and proof-campfire and no `could not be made unbreakable` line; Pack up still packs it up and your bag gains one Proof Camp Pack. A piece that breaks is a FAIL: say which and with what. Screenshot after the hits.
J. (Q12) Hits in your base. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base and hit the tent, bag and campfire five times each with the torch and then with your weapon; the lead fires `legends camps`; then you hold E on the game's own Pick up on the tent; the lead fires `legends camps` again. PASS: nothing breaks; the first answer is `camps: 1` with each piece `(stands)`; the game's Pick up gives one Proof Camp Pack and takes up the bag and campfire, and the second answer is `camps: 0`. Screenshot after the hits.
K. (Q12) Still unbreakable after it loads again. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base; you leave and join again (server: disconnect and rejoin; solo: quit to the main menu and load the world) and walk back to the camp; the lead fires `legends camps`; you hit the tent five times with your weapon; then the lead fires `legends camps pack <your character>`. PASS: the camp still stands after the rejoin (a rejoin isn't a restart) and after the hits; kiln.log has `can't be broken now` again for its pieces after the rejoin; the pack goes back in your bag.
L. (Q13) A camp that lost a piece. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base and stand by it; the lead fires `legends test camps lose 1 <your character>`, then after about 5 s `legends camps`. PASS: the tent goes at once and the bag and campfire within about 3 s; the line under your XP says `Your camp lost its Proof Tent, so it was packed up for you.`; your bag gains one Proof Camp Pack; `camps: 0` with no `owed:` line; kiln.log has `lost its proof-tent, so it was packed up: 2 pieces taken up` and `given back: its camp lost its proof-tent`.
M. (Q13) A lost piece with a full bag, owed once. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag, you place it outside your base and stand by it; the lead fires `legends test fill <your character>`, then `legends test camps lose 3 <your character>`, then after about 5 s `legends camps`, then `legends test unfill <your character>`; then the restart as in E; then the lead fires `legends camps`. PASS: the bag and tent go; the line under your XP says `Your camp lost its Proof Campfire, so it was packed up for you.`, then `Make room in your bag to pack up this camp.`, then `Your Proof Camp Pack comes back the next time you join.`; the first answer has one `owed: legends-items-proof:proof-pack to ` line; after the restart your bag has exactly one Proof Camp Pack, `Your Proof Camp Pack is back in your bag.` shows once, and the last answer has no `owed:` line; kiln.log has `its camp lost its proof-campfire and their bag is full` and no `its camp outside a base is gone after the restart` line for it.
N. (Q17) The game's Pick up and core's Pack up. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base and hold E on the game's Pick up on the tent; the lead fires `legends camps`; then `legends items give legends-items-proof:proof-pack 1 <your character>` and you place it outside your base and tap E on core's "Pack up"; the lead fires `legends camps`. PASS: in the base the game's Pick up shows and gives one Proof Camp Pack, with the bag and campfire taken up, and `camps: 0`; outside the base core's Pack up (a tap) does the same and `camps: 0`. Outside a base only core's prompt showing is expected, not a FAIL.
O. (Q15) No room by a wall or rock. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it with its front against a wall you built; then, given another by the lead with `legends items give legends-items-proof:proof-pack 1 <your character>`, with the tent's part over a boulder or under a rock overhang; then the lead fires `legends camps`. PASS: by the wall the outline may stay blue and the game may place it; then the line under your XP says `There's no room to unpack here.`, nothing stands in the wall, and the pack is back in your bag; over the rock, the same line or a red outline; kiln.log has `no room for piece` with ` is in the way`, `rock or ground in the way at ` or `the ground at `, and no `ghost checked them` line; `camps: 0`. A camp standing in a wall or rock is a FAIL.
P. (Q18) A ferny spot. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base where ferns, bushes or tall grass grow under where the tent goes, with no rock there; the lead fires `legends camps`, then `legends camps pack <your character>`. PASS: the camp unpacks within a few seconds, plants may poke through the tent's floor, `camps: 1`, and kiln.log has no `Scatter` line with `is in the way`; packing up gives the pack back. Screenshot.
Q. (Q14, server round only: the solo round has no server text chat to turn off) With the server's text chat off. The lead first backs up the server's current `enshrouded_server.json` (as `enshrouded_server.json.before-core-1.3.0-test.6-chat-off`), copies the kept `enshrouded_server.json.core-1.3.0-test.5-chat-off` over it, and restarts the server; you join. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base; the lead fires `legends items give legends-items-proof:proof-pack 1 <your character>` and you place that one near the camp; the lead fires `legends test fill <your character>` and you tap E on "Pack up"; the lead fires `legends test unfill <your character>` and you tap E on "Pack up" again. PASS: with text chat off, the line under your XP says `You already have a camp set up.`, then `Make room in your bag to pack up this camp.`, and the camp packs up the second time; kiln.log has `packs: told ` with `Sent` for each line. Afterwards the lead copies the backup back over `enshrouded_server.json` and restarts the server. Screenshot of each line.

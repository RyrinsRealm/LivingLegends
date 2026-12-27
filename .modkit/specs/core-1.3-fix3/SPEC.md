# Living Legends core 1.3.0 test.3 fixes: camp room, hip, dropped lantern, tent size

## What it is
Core 1.3.0-test.3 with legends-items-proof 0.2.0-test.11 passed 9 of its steps in a game, failed 4 (D, E, H, J) and
couldn't run 9 that needed a failed one. This spec fixes them for core 1.3.0-test.4, still core 1.3.0 and integration
contract 1.5, with the proof at 0.2.0-test.12. It is written as changes to `.modkit\specs\core-1.3-fix2\SPEC.md` ("the
second fix spec") and, through it, to `.modkit\specs\core-1.3-fix\SPEC.md` ("the fix spec") and
`C:\Dev\Enshrouded\_worktrees\LivingLegends-1.3\.modkit\specs\core-1.3-parts\SPEC.md` ("the parts spec"): every rule of
those stands unless a rule here names it. A camp pack's placing box now covers the whole camp, so the game's ghost shows
where it fits; core sets each piece on the ground under its own spot, refuses ground that is too steep, checks rock and
solid boxes, and asks Kiln again for up to 5 seconds when it can't tell. Core moves to Kiln.Sdk 0.2.0-dev.33.34. The hip
becomes a place of core's own that holds one mod's body part at a time, and the proof tries a second way, a creature
visual on the player's pelvis, so the owner can pick one after the test. A held light drops the game's way with the
game's plain pickup, and the proof's tent is big enough to stand in.

## Rules

### The camp's room (Q1, Q2, Q3)
1. Added (Q1): `SizeSpec` (namespace `LivingLegends.Api`, init setters `Width`, `Height`, `Depth`, doubles, metres) and
   `PropSpec.PlacingSize` (`SizeSpec?`, init setter, default null; `WithRecipe` keeps it). `ItemPipeline.ToBlock(PropSpec)`
   gives a prop with a `PlacingSize` the placement `new PlacementBlock { Size = new Vector3(Width, Height, Depth) }`, with
   `InBase = !OutsideBase` as now when `OutsideBase` is set; a prop with neither keeps no placement, as now. Each of the
   three must be more than 0 and at most 32 (Kiln's 32 m a side); otherwise the prop is refused naming the field
   (`PlacingSize.Width`, `PlacingSize.Height`, `PlacingSize.Depth`) and Kiln is never asked. Kiln centres this box on the
   prop's origin and has no field to move it (settled finding 4), so a pack whose box should cover its camp has its
   pieces' offsets centred on the pack (rule 9).
2. Parts spec rule 26 and the second fix spec's rule 11, added to (Q2): `CampPacks.Ground`
   (`Func<string, CampPiece, double?>?`, settable, null by default) is the height of the ground under a piece's spot (its
   X and Z), asked with the mod's id; null is Kiln not able to tell. After the mod's `Check` let the pack through and the
   pack is taken up, each piece in order is asked `Ground` first. With an answer, the piece's `Y` becomes that ground
   plus its `PieceSpec.Y`, and `Room` is asked with the piece at that height. Ground more than 0.6 m above or below the
   pack's own y (0.6 exactly is fine) refuses the whole unpack at once: no piece goes down, the pack goes back with
   `giveBack`, chat gets `The ground here is too steep to unpack.`, and the log has `packs: <mod>:<pack> not unpacked for
   <player key>: piece <n> (<prop>) would stand on ground <d> m above the pack` (or `below`), `<d>` rounded to 2 places,
   invariant. With `Ground` null (offline) each piece stays at the pack's y plus its offset, as now.
3. The second fix spec's rule 11, changed (Q3): a piece without room, or on ground too steep, refuses the unpack at once
   (the first such piece in order), even when Kiln couldn't tell about another piece. Otherwise, a piece Kiln can't tell
   about (`Ground` null, `Room` answering `null`, or either throwing) makes the unpack wait instead of refusing: nothing
   is placed, the pack is not given back yet, the answer is `(false, "")` (core tells the player nothing), and the log
   has `packs: <mod>:<pack> for <player key> waits for Kiln: <why>`, the why being `Kiln can't tell whether piece <n>
   (<prop>) has room: <Room's why or the throw's message>` or `Kiln can't tell where the ground is under piece <n>
   (<prop>)` (the first such piece).
   `CampPacks.Retry()` (public, `IReadOnlyList<(string PlayerKey, bool Ok, string Message)>`), which core calls once a
   second while a world runs, runs each waiting unpack's whole check again (Ground and Room for every piece):
   - all clear: the pieces go down as `Unpack` puts them down (all or nothing, `FailPiece`, the camp kept and watched,
     `Unpacked` told) and the entry is `(player key, true, <the unpacked log line>)`;
   - a piece without room or too steep: the pack goes back, the refusal's log line is written, and the entry is
     `(player key, false, <its chat line>)`;
   - still unknown on its fifth `Retry`: the pack goes back, the entry is `(player key, false, "Couldn't check for room
     here; try again.")` and the log has `packs: <mod>:<pack> not unpacked for <player key>: still can't tell after 5 s:
     <why>`;
   - otherwise it waits on, and the answer has no entry for it.
   In the game core tells the player each `false` entry's message in chat and puts a "Pack up" prompt on each `true`
   entry's camp, as an unpack that goes through at once does. When a world's camps are read again or the world ends
   (`Use`), every waiting pack is first given back, logging `packs: <mod>:<pack> for <player key> given back: the
   world's camps were read again`.
4. The second fix spec's rule 11, in the game, changed (Q1, Q3, Q4): when it connects core sets `Legends.Packs.Ground =`
   and `Room`, and its once-a-second tick calls `Legends.Packs.Retry()` (Kiln's body check runs there). `Ground` asks
   `Queries.GroundBelow` from 1.5 m above the pack's y at the piece's X and Z, at most 3 m down: a hit is its y; an `Ok`
   answer with no hit is the pack's y less 1.5 (so it reads as too steep); an answer that isn't `Ok`, a Kiln exception or
   a call where Kiln doesn't allow it is null. `Room` checks the piece's box (`RoomBox.Around` of its colliders, or its
   item's placement box from `Build.CheckPlacement`, as now) standing on that ground:
   - `Queries.CheckBodyPlacement` with the feet 0.3 m above the ground and `RequiredCoverage =
     BodyPlacementCoverage.VoxelHeadroomSamples` only: the ground came from `GroundBelow`, and corner support is what
     refused every slope in test.3 (`NoVoxelSupport`). Blocked is no room (`rock or ground in the way: <reason>`);
     `Unresolved` and `PendingBudget` are can't tell.
   - `Build.PropsOverlapping` over the box with `PropExtent.Collider` and `PropFilter.All` (Kiln.Sdk 33.34; it works on a
     dedicated server): a match that isn't the pack just taken up is no room (`<name> is in the way`); an incomplete
     answer is room, logged `packs: things near <mod>:<prop> couldn't all be measured: <reason>; the pack's ghost
     checked them`.
   `PropExtent.Model`, `BodyPlacementCoverage.VoxelSupportSamples` and the line `props aren't checked for room on this
   server` leave core.

### Kiln (Q4)
5. Changed (Q4): core's `LivingLegends.csproj` moves to `Sdk="Kiln.Sdk/0.2.0-dev.33.34"` (the proof's, the same mod API
   as 33.36), with whatever `KilnServices` the body places need; core 1.3.0 needs Kiln 0.2.0-dev.33.34 or newer on every
   PC and server, and `integration\CONTRACT.md` says so (`0.2.0-dev.33.34`). The test project's `Kiln.TestKit` may move to
   match; that is the only change the build makes in the test project. The in-game test runs with the PC and the
   dedicated server on Kiln 0.2.0-dev.33.36: the lead updates the server only with the owner's yes, after the world
   backup, at test time. It is never a build step.

### The hip (Q5, Q6)
6. The fix spec's rule 7 and the second fix spec's rules 5 and 6, replaced (Q5, Q6): core ships `core/blocks/hip.json`,
   `{ "format": 1, "bodyPlaces": { "hip": { "name": "Hip" } } }`, the place `living-legends:hip` every Living mod uses,
   and no part of its own. Each mod's own `blocks/*.json` has its part for it: a `bodyParts` entry with `"place":
   "living-legends:hip"`, a rigid look (`"attach": "Pelvis"`) and its offset built into its model.
   `HipModels` gets the constructor `HipModels(Func<EntityId, string, (bool Ok, string Why)> set, Func<EntityId, (bool Ok,
   string Why)> clear, Func<EntityId, string?> wearing)` and `Log` (`Action<string>?`, settable). `set(player, "<mod>:<part>")`
   puts the part in core's place, `clear(player)` empties it, `wearing(player)` is the full name of the part in it now
   (one core set or one the character's save holds), null when it is empty. `Show(string modId, EntityId player, string
   part)` and `Hide(string modId, EntityId player)` keep their shape, so Living Lanterns needs no change to compile; `part`
   is now the short name of a body part of the mod's own data files:
   - a blank mod id, or a part that isn't a block name (letters, digits, `_`, `.` and `-`, starting with a letter, no
     `other-mod:`), is refused `hip: <mod>:<part> refused: '<part>' is not a body part name of <mod>`, Kiln never asked;
   - the place already holds that part: `(true, "hip: <mod>:<part> already on <player>")`, nothing asked;
   - it holds another mod's part: `(false, "hip: <mod>:<part> refused: <player>'s hip holds <that part's full name>")`,
     nothing asked (one hip, one thing; Q6);
   - otherwise `set` (the mod's own other part is replaced): `(true, "hip: <mod>:<part> on <player>")`, or `(false,
     "hip: <mod>:<part> refused: <set's why>")`.
   `Hide` answers `(false, "hip: <mod> has nothing at the hip of <player>")` unless the place holds a part of that mod;
   then `clear`: `(true, "hip: <mod> off <player>")`, or `(false, "hip: <mod> not off <player>: <why>")`. Every refusal
   is written to `Log`. `All` lists what core set in this process and hasn't cleared (`Prop` is the part's short name).
   `Current`, `EndedWhy` and `Keep` leave `HipModels`.
   In the game, on the tick thread: `set` is `BodyPlaces.Set(player, "living-legends:hip", "<mod>:<part>")`, `clear` is
   `BodyPlaces.Clear(player, "living-legends:hip")`, and `wearing` reads `BodyPlaces.Of(player)`; a Kiln exception is
   `(false, <its message>)`. The part is saved with the character, so it is back after a rejoin or a death with nothing
   core does, and it stays in the save (not drawn) while its mod is away. `HipHold`, `HipSlot`, `AttachAtHip`,
   `DetachFromHip`, `KeepHip`, core's hip fields and their `hung on` lines leave core, and with them every use of
   `Attachments.Attach` and `keen::AttachmentSlot`.
   Living Lanterns keeps calling Show with its `belt-lantern` prop, which is no body part, so core refuses it with
   Kiln's why until its own spec adds a part (after the owner's pick, rule 8).
7. The second fix spec's rule 6, replaced (Q5): `legends hip` (Everyone) answers and logs `hip: <n> worn; parts in places
   here: yes` (or `no: <Capabilities.Why(BodyPlaces.Capability)>`), then one line per player in the world with a part in
   core's place, made by `HipModels.Report(string part, EntityId player, string setBy, string state)` (static, any
   visibility): `hip: <part> on <player> (<setBy>): <state>`. `setBy` is `set by <mod>` for a part core set in this
   process, `from the character's save` otherwise; `state` is the name of `BodyPlaces.StateOf(player,
   "living-legends:hip")` (`Drawn`, `Hidden`, `NotLoaded`, `NoPose`, `SceneFull`, `Unavailable`; a dedicated server has no
   client and reads `Unavailable`). `<n>` is the number of such lines.
8. The second fix spec's rule 7, replaced (Q5): the proof tries both routes, in the proof only; after test.4 the owner
   picks which one core keeps and Living Lanterns takes. No native DLL in either.
   - (a) Core's place. `blocks/proof-hip.json`: `{ "format": 1, "bodyParts": { "proof-hip-lantern": { "name": "Proof
     Lantern (hip)", "place": "living-legends:hip", "look": { "model": "models/proof-lantern-hip-part.glb", "attach":
     "Pelvis" } } } }`. `models-src/lanterns.py` also writes `models/proof-lantern-hip-part.glb`: the proof lantern,
     rigid, its origin the pelvis joint, y up, the wearer facing +z and their right -x, the lantern's middle about
     x -0.22, y -0.15, z 0.05, its handle's top no higher than 0.1, no side over 0.45 m. `kiln cook` finds the look in the
     data file, so `assets/cook.json` gets no step for it. `proof hip on|off [player name]` stays, now
     `Legends.Hip.Show(Id, <player>, "proof-hip-lantern")` and `Legends.Hip.Hide`. The prop `proof-lantern-hip` stays
     registered, so a test world holding one keeps it.
   - (b) A creature visual. In `OnLoad` the proof defines `Blocks.Define("proof-hip-visual", new CreatureVisualBlock {
     Model = "models/proof-lantern-hip", Point = "Pelvis", Offset = new Vector3(-0.05f, -0.26f, 0.04f), Rotation =
     Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2) })` (core's old hip offset and turn, in the joint's
     axes). `proof hip visual on|off|status [player name]` (Admin): `on` calls `.Attach(<player's entity>)` from the tick
     thread and logs `proof: hip visual asked on <player>: <Status>`, or for a null answer `proof: hip visual not
     attached to <player>: Kiln answered null; points <CreatureVisuals.Points(<player>) or none>; attachments.visuals:
     <Capabilities.Why("attachments.visuals") or yes>`; `status` logs `proof: hip visual on <player>: <Status>` or `proof:
     no hip visual asked for <player>`; `off` calls `.Remove()` and logs `proof: hip visual off <player>`. A creature
     visual ends with the body and isn't saved, so while it is on, the proof's own tick asks again each second for a
     player whose visual `Ended` (a rejoin or a death), logging `proof: hip visual asked again on <player>: <Status>`
     (a null answer logged once until it attaches). The proof's `KilnServices` gain `Blocks` and `World`.

### The dropped lantern (Q7)
9. The second fix spec's rule 3, added to (Q7): `ItemPipeline.ToBlock(string modId, ItemSpec spec)` sets the block's
   `Tweak` with the game field `overridePickupEntity` (the torch's own pickup) set to its empty value, on every held
   light, so a lantern dropped the game's way uses the game's plain pickup, which draws the `Dropped` model (weapons have
   no such pickup and lie as their own model). The ground item (`GroundOf`) gets no tweak. Tried in the test worlds
   only, after their backups (step D). If it still lies as the torch, or won't pick up, it is a Known Kiln limit and
   comes back to the owner before release. The "torch head" of test.3 was the game torch dropped on the same spot
   (settled finding 1): step D now drops the torch 3 m away.

### The proof's tent and pack (Q1, Q8)
10. The second fix spec's rule 14, changed (Q8): the tent `proof-tent` is remade in `models-src` (`python -I`), from the
    same sources: 3.2 m wide (its model's x, 3.1 to 3.3), 4.2 m long (z, 4.1 to 4.3), 2.8 m at the ridge (y, 2.7 to 2.9)
    with 1.2 m side walls, its origin at the middle of its floor, its back (-z) closed, its front (+z) open. Its four
    colliders, in this order: back `X 0, Y 1.4, Z -2.05, Width 3.2, Height 2.8, Depth 0.1`; sides `X -1.45` and `X 1.45`,
    each `Y 0.6, Z 0, Width 0.3, Height 1.2, Depth 4.1`; roof `X 0, Y 2.75, Z 0, Width 1.2, Height 0.1, Depth 4.1`. The
    bag `proof-bedroll` stays as it is. The pack's pieces, centred so the pack is the camp's middle (rule 1): the tent at
    `X 0, Y 0, Z -1.6` facing 0 (its back at -3.7, its open end at 0.5); the bag at `X -0.8, Y 0, Z -2.1`, facing 270
    as now (along the tent's left side, x -1.3 to -0.3, with a 1 m walkway from -0.3 to 0.7 beside the ridge); the
    campfire at `X 0, Y 0, Z 3` facing 0, 2.5 m in front of the open end. `proof-pack` gets `PlacingSize = new SizeSpec
    { Width = 3.4, Height = 3, Depth = 7.4 }` (written that way), the box from the tent's back to the far side of the
    fire.

### Numbers and docs (Q4, Q9)
11. The second fix spec's rules 15 and 16, numbers and docs (Q9): core is `1.3.0-test.4` on Kiln.Sdk 0.2.0-dev.33.34,
    contract `"1.5"` (unchanged); `legends-items-proof` is `0.2.0-test.12`, depends on `living-legends >=1.3.0-test.4`.
    Cooked files ship as before (run `kiln cook` on an unpacked copy and copy back what it writes). Held lights: the
    proof keeps all three strengths (settled finding 5) and every step uses Lantern 18, the one the owner keeps.
    `integration\CONTRACT.md`: Kiln 0.2.0-dev.33.34 or newer for core 1.3.0; the hip section rewritten (a body part in
    your own data file with `"place": "living-legends:hip"` and `"attach": "Pelvis"`, `bodyParts`, one mod's part at a
    time, saved with the character, `legends hip`); `PlacingSize`; each piece on its own ground; the chat lines `The
    ground here is too steep to unpack.` and `Couldn't check for room here; try again.`, and the wait of up to 5 s.
    `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` changes in the same change: a `1.3.0-test.4` line, `legends hip`'s new
    lines and `living-legends:hip`, rows for `proof hip visual on|off|status [player name]` and its lines, the new
    `packs:` lines (`waits for Kiln`, `too steep`, `still can't tell after 5 s`, `couldn't all be measured`, `given back`),
    and the `hung on ... from core's tick` lines gone (their history line stays). `integration\api-surface.json` is
    regenerated. `CHANGELOG.md` `## [Unreleased]`: "For mod makers:" lines for `PlacingSize`, the hip's body parts and
    Kiln 0.2.0-dev.33.34, and player lines: a camp unpacks on a gentle slope, and the pack's outline shows where a camp
    fits.
12. Older tests (the build changes none of them, and every one must pass after it):
    - Retired, deleted with this spec because what they tested leaves core (rules 6 and 7): `Core130ModelsTests.
      HipShowsOnlyTheModsOwnModelledProp` and `HipIsOneModelPerModPerPlayer`, `Core130FixTests.HipFindsThePelvisSlotByName`
      and `HipSaysWhyKilnEndedAHold`, `Core130Fix2Tests.HipCallsKilnOnlyFromCoresTick` and `HipCommandSaysWhatKilnHolds`.
    - Narrowed, passing before and after: `Core101Tests.CoreIs101OnKiln33_4` and `Core102Tests.CoreIs102OnKiln33_4` take
      Kiln.Sdk 33.4 or 33.34 (rule 5); `Core130FixTests.ProofModHasTheFixParts` no longer wants core on 33.4;
      `Core130Fix2Tests.UnpackChecksRoomBeforeAnyPiece` no longer wants a `null` answer refused at once (rule 3);
      `Core130Fix2Tests.ProofTentFitsAGameSizedBag` keeps the bag only (rule 10); `Core130Fix2Tests.DocsDescribeTheSecondFix`
      takes a dependency of `>=1.3.0-test.3` or later and no `from core's tick` line (rule 11).
13. The shape the new tests reach (by name; one that's missing reads `missing: <what>`): `SizeSpec` and
    `PropSpec.PlacingSize`; `CampPacks.Ground`, `Retry()` and `Use(List<Camp>)`; `HipModels(set, clear, wearing)`,
    `HipModels.Log` and `HipModels.Report(string, EntityId, string, string)`; `ItemBlock.Tweak` on a held light;
    `core/blocks/hip.json`; the proof's `blocks/*.json` part and `models/proof-lantern-hip-part.glb`.

## Known Kiln limits
Read in Kiln's docs (frostdev-ops/kiln main 85a154e, 2026-12-26; newest release 0.2.0-dev.33.36, mod API 0.2.79), the
Kiln.Api XML of SDK 33.4 and 33.34, and test.3's kiln.logs. "Documented" means Kiln's pages say it works; "seen" means
someone saw it in a game. The second fix spec's limits on a light's shape (point lights only), a food in the hand and the
torch's light stand.
- The pack's whole-camp ghost (Q1): `PlacementBlock.Size` is documented ("the box that has to be free to place it,
  standing on its floor"), and the ghost with a client is not proven (`world-blocks.md`: "Not proven with a client: ...
  the cursor's ghost"). Whether the game's ghost counts rock and ground is undocumented, which is why core's own check
  stays. The box has no offset field, so it is centred on the pack (rule 10).
- Kiln can't tell (Q3): why the game's answer couldn't be read (`InvalidHit`, "an answer of the game that cannot be
  read") is undocumented; asking again on a later tick is Kiln's own advice for `Unresolved` and `PendingBudget`
  (`services\queries.md`). After 5 s core gives the pack back.
- Things standing nearby (Q1): the collider-box overlap (`PropExtent.Collider`, SDK 33.34) is documented on hosts and
  dedicated servers and needs `queries.collider_residency`; it "cannot prove physics registration, contact or
  clearance", encloses trigger shapes too (a prop's box can be bigger than what stops you), and a prop Kiln can't place
  is undecided, never a match. An answer left incomplete unpacks, since the ghost checked those things (Q3).
- The ground under a piece (Q2): `Queries.GroundBelow` finds "the first voxel surface below a point (a roof counts)",
  so a piece under a roof or an overhang within 1.5 m above the pack finds that roof, which reads as too steep.
- The hip as a body part in core's place, route (a) (Q5): documented, not seen in a game (release notes 33.36: places of
  your own "should now draw", under "Not yet seen in a real game"). The inventory's character and
  `Ui.CreateEntityPreview` show no parts (33.36 notes; `cosmetics.md`: not in the paper doll, creator or barber).
  Players without Kiln, and a Kiln before 0.2.0-dev.33.34, see the game's body. A character that has been in a world of
  a Kiln before 33.34 loses what it wears in places (`player-body.md`). A dedicated server has no client, so `legends
  hip` there reads `Unavailable`; what counts is what the player sees.
- The hip as a creature visual, route (b) (Q5): documented for creatures only, players not named
  (`modding\creature-attachments.md`: "the game's own slot renderer", a model seen following a wolf's Chest on a host;
  remote and late-join views "still need in-game verification"). `Attach` answers null for "a stale creature, unready
  template, unsupported point or unavailable service"; a visual isn't saved and ends with the body, so the proof asks
  again after a rejoin or a death. A creature visual gives no light. If Kiln refuses it on a player, that is the limit,
  and no plugin is tried (the owner's rule: no plugin until Kiln releases tools).
- The dropped lantern (Q7): clearing `overridePickupEntity` with an item tweak is untried; no Kiln page for modders
  names the field (`docs\re\content.md` 8.3: the pickup draws "a random override, else `iconModel`"; `docs\re\models.md`
  440: "`overridePickupEntity` is null on weapons"). If it still lies as the torch, or won't pick up, it is a limit and
  goes back to the owner before release.
- Kiln 0.2.0-dev.33.34 as core's minimum (Q4): a PC or server on an older Kiln can't load core 1.3.0, so every Living mod
  stays off there and loses its chest stacks and placed props in that world (`legends-item-pipeline`).
- The tent's colliders (Q8): boxes only, at most 16 (`world-blocks.md`), so the sloped roof is stopped by one flat box at
  the ridge; between the side walls' 1.2 m and the ridge nothing stops a player leaning through the fabric.

## Out of scope
- Packing up, the order of a full bag, a lost kit and the kit coming back at world start: the Cade spec
  (`C:\Dev\Enshrouded\_worktrees\LivingLegends-cade-kit\.modkit\specs\core-cade-kit\`), a later build after this one.
  Nothing here changes `PackUp`, `PickedUp` or the world-start loss.
- Living Lanterns: no change until the owner picks a hip route after test.4 (its Show is refused meanwhile, rule 6).
- Any native plugin or DLL, for the hip or anything else.
- Which hip route core keeps: the owner picks after test.4; the other route then leaves the proof.
- Removing Proof Lantern 10 or 14 (settled finding 5).
- Updating Kiln on the server as part of the build: the lead does it at test time, only with the owner's yes, after the
  backup (rule 5).
- `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md`: changed by the build, in the same change (rule 11).
- The new Kiln limits and the correction to the prop-size row in `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md`: added by
  the spec interviewer with this spec.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- PackPlacingBoxCoversTheCamp: PropSpec.PlacingSize goes to Kiln as the placement's Size, with InBase kept; no size and no OutsideBase keeps no placement; each side more than 0 and at most 32 or refused naming the field, Kiln never asked
- UnpackSetsEachPieceOnItsOwnGround: with Ground set each piece is asked at its spot, set on its ground and checked for room there; 0.6 m up or down goes; more refuses with the steep chat line, the log line, nothing placed and the pack back
- UnpackAsksAgainWhenKilnCantTell: can't tell waits with no chat and no pack back; Retry asks again each call, unpacks when clear, refuses on no room, gives up on the fifth with "Couldn't check for room here; try again."; unknown ground and a throw wait; a definite refusal wins; Use gives a waiting pack back
- RoomCheckUsesTheGroundAndSolidBoxes: core sets Ground and calls Retry, uses GroundBelow, the headroom samples and the collider overlap, logs things it couldn't measure, and has no corner support, model overlap or server skip
- CoreIsOnKiln33_34WithAHipPlace: core is on Kiln.Sdk 0.2.0-dev.33.34, ships blocks/hip.json with the place hip and no part, and CONTRACT.md names the minimum
- HipHoldsOnePartAtATime: Show puts the mod's part in core's place, says already on, replaces the mod's own, refuses another mod's while one is on (logged) and bad names with Kiln never asked; Hide takes off only the mod's own
- HipPutsThePartInCoresPlace: HipModels.Report writes the part, the player, who set it and the state; legends hip is for everyone; core uses BodyPlaces Set, Clear, Of and StateOf on living-legends:hip, and HipHold, HipSlot, KeepHip and attachments are gone
- ProofTriesBothHipRoutes: the proof's data file has the part in living-legends:hip on the pelvis with its rigid model at the right hip, made in models-src with no cook step; the proof has the creature visual on Pelvis, its null answer's why, proof hip visual and the services
- HeldLightUsesTheGamesPlainPickup: a held light's item block tweaks overridePickupEntity; its ground item has no tweak
- ProofTentIsTallEnoughToStandIn: the tent is 3.2 by 4.2 m and 2.8 m high with the new colliders; the pieces are centred on the pack, the fire 2.5 m in front, and the pack's placing size is 3.4 by 3 by 7.4
- DocsDescribeTheThirdFix: core is past 1.3.0-test.3 and the proof past test.11 depending on >=1.3.0-test.4; CONTRACT.md, KILN-COMMANDS.md, api-surface.json and CHANGELOG.md say what changed

The older tests rule 12 retires are deleted with this spec; those it narrows pass before and after, so none is listed.
Every other existing test must pass unchanged.

### In game
Run on the dedicated server and on the PC, each with core 1.3.0-test.4 and legends-items-proof 0.2.0-test.12 and `legends
test items on` set on both before they start, the PC and the server on Kiln 0.2.0-dev.33.36. The lead backs up the world
on each before the test, and updates the server's Kiln (from 33.35) only with the owner's yes, after that backup.
- Load check first, on the server and on the PC, before the owner is called (the lead reads kiln.log): living-legends 1.3.0-test.4 and legends-items-proof 0.2.0-test.12 loaded, Faults 0, and no line with `refused`, `not registered 0x`, `not found`, `is new to this game`, `unknown VFX` or `needs a newer Kiln` for `legends-items-proof`, `items-test` or `living-legends`, and no Kiln error for `bodyPlaces` or `bodyParts`.
- kiln.log has `items: legends-items-proof:<name> registered 0x... in server` (the PC's solo world: `in server, client`) for LegendsProof_Lantern (0xb313907d), LegendsProof_Lantern14, LegendsProof_Lantern18, LegendsProof_Bread, LegendsProof_Lantern_Recipe, proof-tent, proof-bedroll, proof-lantern-hip, proof-pack, LegendsProof_UsesBedroll_Recipe and LegendsProof_UsesBundle_Recipe.
- `legends contract` logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends items` logs `legends-items-proof:LegendsProof_Lantern item 0xb313907d registered in server` and no `not registered:` line.
- `legends items show legends-items-proof:proof-tent` logs `colliders 4: 3.2x2.8x0.1 at 0,1.4,-2.05 | 0.3x1.2x4.1 at -1.45,0.6,0 | 0.3x1.2x4.1 at 1.45,0.6,0 | 1.2x0.1x4.1 at 0,2.75,0`.
- `legends items show legends-items-proof:proof-pack` logs `model models/proof-pack.glb`.
- `legends hip` logs `hip: 0 worn; parts in places here: ` (on the PC followed by `yes`).
- `legends camps` logs `camps: 0`.
- kiln.log has no line that proof-lantern's, proof-lantern-ground's, proof-lantern-hip's, proof-lantern-hip-part's, proof-pack's, proof-bedroll's or proof-tent's model isn't cooked, on the server (after `kiln cook`) and on the PC.

### Your steps
Before Part 1, the lead alone: backs up both worlds, updates the server's Kiln to 0.2.0-dev.33.36 if the owner said yes, fires `legends items` on the server and in your game at the main menu's world, and reads both kiln.logs for the load check above. Any `not registered`, `refused` or `is new to this game` line is fixed before you are called.
Part 1 runs A to Z on the dedicated server, joined from your PC. Part 2 runs every step again, A to Z, solo in your own world, with the same commands (a player name works solo too), except where a step says what differs solo. A step passes only when it passes both times; the lead writes each result in its note. A step that needs an earlier one says so, and is recorded as not run when that one failed.
A. What core has. The lead fires: `legends contract`, then `legends items`. PASS: the contract line above; the list has LegendsProof_Lantern 0xb313907d, LegendsProof_Lantern14, LegendsProof_Lantern18, the bread, proof-tent, proof-bedroll, proof-campfire, proof-lantern-hip, proof-pack as a prop and as a pack, and the three proof recipes, each `registered in server` (solo `in server, client`).
B. The kept lantern beside the torch. The lead fires: `legends test time midnight`, then `legends items give legends-items-proof:LegendsProof_Lantern18 1 <your character>` and `legends items give Tool_Torch01 1 <your character>`; you stand about 3 m from a stone wall and hold the torch, then Proof Lantern 18, from the same spot. PASS: in this first start of the game with test.4 (no restart), the lantern hangs from your hand as the proof's model and lights the wall and the ground all round you, a little dimmer than the torch or as bright. Screenshot both.
C. Bread in the hand. The lead fires: `legends items give legends-items-proof:LegendsProof_Bread 1 <your character>`; you put it on your hotbar, hold it, then eat it. PASS: it arrives with the proof's own picture, nothing shows in your hand (the game holds no food), and eating it gives Flat Bread's effect. Solo, if the server bread's effect is still on you, the lead fires `lethargy test clearfood` first.
D. On the ground, apart. The lead fires: `legends items give legends-items-proof:LegendsProof_Lantern14 1 <your character>`, then `legends test drop legends-items-proof:LegendsProof_Lantern18 <your character>`; you walk 3 m away and the lead fires `legends test drop Tool_Torch01 <your character>`; then you walk 3 m on from both and drop Proof Lantern 14 from your bag the game's way, and pick up all three. PASS: three things on three spots: Lantern 18 stands as the proof's upright lantern with no torch on it, the torch lies as the game's torch, Lantern 14 dropped from the bag lies as the proof's upright lantern (not the game's torch), and each picks up into your bag with its own picture. If the one dropped from the bag still lies as the game's torch, or won't pick up: FAIL, and it goes back to Marshall before release. Screenshot.
E. At your hip, core's place. The lead fires: `proof hip on <your character>`; you walk, run, jump and turn; then the lead fires `legends hip`. PASS: the proof lantern hangs at the right of your belt and moves with you, you don't bump into it; kiln.log has `hip: legends-items-proof:proof-hip-lantern on `; `legends hip` lists `legends-items-proof:proof-hip-lantern on ` you with `(set by legends-items-proof)`, solo with `: Drawn` (the server reads `Unavailable`: it draws nothing). If it is listed and nothing shows: FAIL, written down as worn but not drawn. Screenshot from each side, and open your inventory (the inventory's character shows no parts: a Known Kiln limit).
F. Back after a rejoin (needs E). You leave the server and join again (solo: you quit to the main menu and load the world again); then the lead fires `legends hip`. PASS: as soon as you are in, the lantern is at your belt with no new `proof hip` command, and `legends hip` lists it on you (`set by` or `from the character's save`).
G. It comes off. The lead fires: `proof hip off <your character>`, then `legends hip`. PASS: the lantern is gone, kiln.log has `hip: legends-items-proof off `, and `legends hip` answers `hip: 0 worn`.
H. Stand in the tent. The lead fires: `legends items give legends-items-proof:proof-tent 1 <your character>`, then `legends items show legends-items-proof:proof-tent`; you place the tent in your base, walk around it, into it, and stand under the ridge and a step to each side of it. PASS: the show line has the four colliders above; standing under the ridge and a step either side your head stays inside the tent; its back is closed and the front open; from inside and outside the back, both sides and the roof stop you (jump at the ridge from inside). Screenshot from outside and inside.
I. A bag inside the tent (needs H). The lead fires: `legends items give legends-items-proof:proof-bedroll 1 <your character>`; you place it inside the tent from H, along its left side, and lie on it. PASS: it places inside the tent, there is room beside it to walk to the back, and you lie along it. FAIL: say what the ghost showed. Screenshot from above.
J. Unpack a camp. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base on flat open ground, facing a way you note, and note the spot; you walk into the tent and lie on the bag; then the lead fires `legends camps`. PASS: while you place it the pack is a rolled bundle, and its outline is green on open ground; it turns into the tent with the bag along its left side and a walkway beside it, the campfire about 2.5 m in front of the open end, all turned the way the pack faced, with the pack's spot about the camp's middle; you walk in past the bag and lie on it; `camps: 1`, the camp `outside a base`, each piece `(stands)`, and kiln.log has a `packs: pack-up prompt on ` line and no `still can't tell`, `too steep` or `is gone` line. Screenshot.
K. A second camp is refused (needs J). The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it near the first camp. PASS: chat says `You already have a camp set up.`, the pack is back in your bag and nothing else changed.
L. Pack up with its prompt (needs J). You look at the tent and press E on "Pack up"; then the lead fires `legends camps`. PASS: the tent, the bag and the campfire go, your bag gains one Proof Camp Pack and no piece, `camps: 0`, and kiln.log has `packs: legends-items-proof:proof-pack packed up by `. If no prompt shows, kiln.log's `packs: no pack-up prompt on ` line says why: FAIL, and the lead fires `legends camps pack <your character>` to clear the camp.
M. Pack up by command. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on flat ground; then the lead fires `legends camps pack <your character>`, then `legends camps`. PASS: all three pieces go, your bag gains one Proof Camp Pack, the answer is `packs: legends-items-proof:proof-pack packed up by <your key>: 3 pieces taken up`, and `camps: 0`.
N. The game's own pick-up on what core placed. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base and look at the tent for the game's Pick up; you pick it up if it shows; the lead fires `legends camps`; then the same outside your base, with `legends items give legends-items-proof:proof-pack 1 <your character>` and `legends camps` again. PASS: the game's Pick up shows on the tent in the base and outside it, and each time picking it up gives one Proof Camp Pack, takes up the bag and the campfire, and `camps: 0`. If it doesn't show, say where: FAIL (packing up still works through L and M), and the lead fires `legends camps pack <your character>` to clear the camp.
O. No room, forced, on J's spot (needs J). The lead fires: `legends test packs fail 2`, then `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on J's spot, facing the same way; then the lead fires `legends test packs fail off`, then `legends camps`. PASS: chat says `There's no room to unpack here.`; no tent, bag or campfire stands; the pack is back in your bag; `camps: 0`; kiln.log has `packs: legends-items-proof:proof-pack not unpacked for ` with `piece 2 (proof-bedroll) would not go down` (piece 1 passed the real check, so the forced piece 2 is what refused).
P. No room for real. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you try to place it with its front against a wall you built; then you try it with the tent's part of the outline over a boulder or a rock face; then the lead fires `legends camps`. PASS: against the wall the outline stays red and the game won't place it; over the rock either the outline stays red and it won't place (the game counts rock), or it places and chat says `There's no room to unpack here.`, nothing stands in the rock, the pack is back in your bag and kiln.log has `no room for piece`; say which one happened; `camps: 0`. A camp standing in the rock or a wall, or a `still can't tell` line, is a FAIL.
Q. Recipes that use things up. The lead fires: `legends items give legends-items-proof:proof-bedroll 1 <your character>`, then `legends items give items-test:LegendsTest_Bundle 1 <your character>`; you open hand crafting. PASS: both proof recipes are listed; each crafts one Proof Spoiled Thing and uses up the bag or the bundle.
R. Is a mod here. The lead fires: `legends links here legends-items-proof`, then `legends links here living-lanterns`. PASS: `links: legends-items-proof is here` and `links: living-lanterns is not here: Kiln hasn't loaded it`.
S. Shared values. The lead fires: `proof lit on <your character>`, then `proof weather stormy`, then `legends links <your character>`, then `proof read legends-items-proof:proof-lit <your character>`. PASS: `proof-lit yes-no player = yes`, `proof-weather word (dry, wet, stormy) world = stormy`, and `proof: legends-items-proof:proof-lit = yes`.
T. What a joined game reads (needs S). The lead fires in your game (not on the server): `proof read legends-items-proof:proof-weather`. PASS: on the server, `proof: legends-items-proof:proof-weather = not there` (a joined game reads nothing); solo, where your game is its own world, `proof: legends-items-proof:proof-weather = stormy`.
U. A camp in your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base; then the restart, which is what's tested: on the server the lead restarts the dedicated server and you join again; solo you quit to the desktop, start the game and load the world. Then the lead fires `legends camps`; you press E on "Pack up" on the tent; the lead fires `legends camps` again. PASS: after the restart the camp still stands, listed `in a base` with each piece `(stands)`; kiln.log has `packs: pack-up prompt on ` again; packing up gives one Proof Camp Pack and takes up every piece; the second answer is `camps: 0`.
V. A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base; then the restart as in U; then the lead fires `legends camps`. PASS: the camp is gone (the game keeps no prop outside a base, as CONTRACT.md says) and `camps: 0`.
W. At your hip, the creature visual. The lead fires: `proof hip off <your character>`, then `proof hip visual on <your character>`; you walk, run, jump and turn; then the lead fires `proof hip visual status <your character>`. PASS: the proof lantern hangs at the right of your belt and moves with you; kiln.log has `proof: hip visual asked on `, and the status answers `Active`. If kiln.log has `proof: hip visual not attached to `, or the status is `Active` and nothing shows: FAIL, with that line's points and why written down (a Known Kiln limit on a player). Screenshot from each side.
X. The creature visual after a rejoin (needs W). You leave the server and join again (solo: you quit to the main menu and load the world again); then the lead fires `proof hip visual status <your character>`. PASS: within a few seconds the lantern is back at your belt, kiln.log has `proof: hip visual asked again on `, and the status answers `Active`.
Y. The creature visual comes off (needs W). The lead fires: `proof hip visual off <your character>`, then `proof hip visual status <your character>`. PASS: the lantern is gone, kiln.log has `proof: hip visual off `, and the status answers `Ended` or `no hip visual asked`.
Z. A camp on a slope. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on a gentle hillside outside your base, with the tent's end and the fire about knee height apart; the lead fires `legends camps`, then `legends camps pack <your character>`, then `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it across a steep slope, with the ends more than waist height apart. PASS: on the gentle slope the camp unpacks with each piece sitting on the ground under it (no end floating or sunk in), `camps: 1`, and packing up gives the pack back; on the steep slope chat says `The ground here is too steep to unpack.`, nothing stands, the pack is back in your bag, and kiln.log has `would stand on ground `. Screenshot the gentle-slope camp from the side.

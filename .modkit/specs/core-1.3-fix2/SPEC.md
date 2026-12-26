# Living Legends core 1.3.0 test.2 fixes: light, ground model, hip, camp pack, sizes

## What it is
Core 1.3.0-test.2 with legends-items-proof 0.2.0-test.10 passed 10 of its steps in a game, failed 8, wrote H and M down as
findings and never ran U and V. This spec fixes them for core 1.3.0-test.3, still core 1.3.0 and integration contract 1.5,
with the proof at 0.2.0-test.11. It is written as changes to `.modkit\specs\core-1.3-fix\SPEC.md` ("the fix spec") and,
through it, to `C:\Dev\Enshrouded\_worktrees\LivingLegends-1.3\.modkit\specs\core-1.3-parts\SPEC.md` ("the parts spec"):
every rule of both stands unless a rule here names it. A held light now names a light in the item mod's own data file, so
it shows from the first start, and lies on the ground as a model of its own; every Kiln call for the hip is made from
core's own tick, and `legends hip` says what Kiln holds; a camp packs up from a "Pack up" prompt or `legends camps pack`,
checks for room before any piece goes down, and `legends camps` says which pieces still stand; the proof gets three
lantern strengths to match against the game's torch, a rolled-bundle pack, a 1 m by 3 m sleeping bag and a tent long
enough for it.

## Rules

### The held light (Q1, Q2)
1. Fix spec rule 3, changed (Q1; settled finding 1): core never defines a held light's VFX from code, because the game
   lists its VFX once, before mod code runs, so a light core defines shows only from the next game start (test.2 step B,
   `kiln-2.log` 1337). `HeldLightSpec` becomes, all with init setters:
   - `BurnSeconds` (int, default 600) and `BurnsOutInto` (string?, default null), unchanged;
   - `Vfx` (string, default `""`), new and required: the name of a VFX block in the item mod's own `blocks/*.json`
     (letters, digits, `_`, `.` and `-`, starting with a letter: `proof-light-10`), or one of the game's as
     `game:<name>` (`game:Prop_Buildings_Lantern_01_A_Wall_On`). Its strength, colour and flicker live in that block;
   - `GroundModel` (string?, default null), new: a glTF in the mod's own folder for the item lying on the ground (rule 3);
     null: the item's own `Model`.
   `Radius`, `Brightness` and `Color` leave `HeldLightSpec`, and `ItemPipeline.LightOf` and `LightName` leave core (no
   released mod uses them: contract 1.5 ships first with core 1.3.0). `HeldLightSpec` gets no direction or cone field
   (Q2): Kiln's light is a point light only (Known Kiln limits). Refused, naming the field, with Kiln never asked: a blank
   or badly formed `Vfx`, another mod's (`other-mod:name`) and a bare `game:` (`Light.Vfx '<text>' is not a light of the
   mod's own blocks/*.json or game:<name>`), and a `GroundModel` that isn't a .glb or .gltf path in the mod's own folder
   (`Light.GroundModel`). The checks on `BurnSeconds`, `BurnsOutInto` and a light without a model stay.
2. Fix spec rule 2, changed (Q1): `ItemPipeline.ToBlock(string modId, ItemSpec spec)` sets the look's
   `Vfx = new VfxRef(spec.Light.Vfx)`. `SendItemBlock` defines no VFX block; Kiln reads a plain name as a VFX of the mod
   the block is defined for, which is the add-on, because the call runs inside its `Register` in its `OnLoad`.

### On the ground (Q3)
3. Fix spec rule 2, changed (Q3): every held light lies on the ground as a model-only item core defines beside it, the way
   Lampenfach 0.9.1 does (its method only, nothing copied).
   - `ItemPipeline.GroundName(ItemSpec spec)` (static, any visibility) is `<Name>_Ground`.
   - `ItemPipeline.GroundOf(string modId, ItemSpec spec)` (static, public) is an `ItemBlock` with `Name` = `DisplayName`,
     `Stack = 1`, and `Visual = new VisualBlock { Model = <the cook's id of GroundModel, or of Model when it is null>,
     Icon = Icon }`; no `Identity` (Kiln derives its id), no `Tool`, no `Recipe`, no `Vfx`, no `Like`, no `Dropped`. It
     is never given, crafted or listed by `legends items`: it is only a look.
   - `ToBlock(string modId, ItemSpec spec)` sets the look's `Dropped` to `GroundName(spec)` for an item with a `Light`.
   - In the game `SendItemBlock` first calls `Blocks.Define(GroundName(item), GroundOf(modId, item))`, then defines the
     item as before.
   Test.3 drops a lantern the game's way again, solo and on the server (step D). If it still lies as the game's torch, the
   cause is the torch's own pickup (`overridePickupEntity`, finding 4), and that comes back to the owner before release.
   Clearing that field is not part of this build (Out of scope).

### The proof's lanterns (Q1, Q2)
4. Fix spec rule 10, changed (Q1, Q2): the proof ships `blocks/proof-lights.json` with three VFX blocks, each one point
   light (`"vfx": { "<name>": { "light": { ... } } }`): `proof-light-10` radius 10 brightness 2, `proof-light-14` radius 14
   brightness 3 and `proof-light-18` radius 18 brightness 4, each `"color": "#ffa040"` (warm orange), `"flicker": 0.1`,
   `"fadeIn": 0.5` and `"fadeOut": 0.5`. Three held lanterns, each `LooksLike = "Tool_Torch01"`, `Model =
   "models/proof-lantern.glb"`, `Icon = "icons/proof-lantern.png"`, `GroundModel = "models/proof-lantern-ground.glb"` and
   `BurnSeconds = 1800`:
   - `LegendsProof_Lantern` "Proof Lantern 10", GUID 52423ab7-e2ff-440e-96d9-4cdb4fc10b8f (kept, id 0xb313907d), `Vfx =
     "proof-light-10"`, with its recipe `LegendsProof_Lantern_Recipe` as before;
   - `LegendsProof_Lantern14` "Proof Lantern 14", GUID 46dddbf0-3a0c-4a5c-ab65-3c3bd1848073, `Vfx = "proof-light-14"`;
   - `LegendsProof_Lantern18` "Proof Lantern 18", GUID 11f9fd31-37f4-41a8-abc9-aea1fe2f592f, `Vfx = "proof-light-18"`.
   `models-src/lanterns.py` also writes `models/proof-lantern-ground.glb`: the upright lantern with its origin at its
   base, so it stands on the ground (test.2 step C saw the hand model lie half in the ground). `assets/cook.json` gets its
   step `models/proof-lantern-ground`. One lantern model only: the three-walled and the open lantern are Living Lanterns'
   to make with this light (Q2). The owner picks one strength by eye beside the game's torch in step B, and Living
   Lanterns takes that number in its own data file; the proof's lights are not changed after the pick.

### The hip (Q4)
5. Fix spec rule 7, changed inside (Q4): every Kiln call for the hip is made from core's own once-a-second tick, never
   inside another mod's call. `Legends.Hip.Show`, `Hide`, `All`, `Keep`, `EndedWhy` and their answers stay as they are,
   so Living Lanterns needs no change. In the game:
   - `AttachAtHip(modId, player, propId)` only records the request (answering false, as now, when core isn't ready or
     Kiln has no `attachments.slot`), and `DetachFromHip(modId, player)` only records that the hold is to end. Neither
     calls `HipHold.Hang`, `End`, `Attachments` or `Spawn`.
   - `KeepHip` (core's tick, once a second) first ends the holds recorded to end, then hangs each recorded request with
     `HipHold.Hang`, logging `hip: <mod>:<prop> hung on <player> from core's tick`, or `hip: <mod>'s model not hung on
     <player>: <why>` once until it hangs; it runs while anything is recorded, even after `Legends.Hip.All` is empty.
   - A recorded request not yet hung counts as held for `Legends.Hip.Keep`, so Keep doesn't log a Kiln end for it.
   Test.3 shows whether the lantern is held but not drawn, or not held. If `legends hip` says Kiln holds it and nothing
   shows, the hip is a Known Kiln limit on this game build and comes back to the owner before release.
6. Added (Q4): `legends hip` (Everyone) answers and logs `hip: <n> held`, then one line per entry of `Legends.Hip.All`,
   made by `HipModels.Report(string modId, string prop, EntityId player, string status, (double X, double Y, double Z)?
   propAt, (double X, double Y, double Z)? playerAt)` (static, any visibility):
   `hip: <mod>:<prop> on <player>: <status>; prop at <x>,<y>,<z>; you at <x>,<y>,<z>; <d> m apart`, numbers rounded to 2
   places, invariant. An unknown position reads `prop at unknown` or `you at unknown`, and then no `m apart` part.
   `<status>` is `asked, not hung yet` for a request the tick hasn't hung, otherwise Kiln's `AttachmentStatus`
   (`Pending`, `Active`, `Ended`) followed by `: <AttachmentReason>` when the reason isn't `None`; `not held: <why>` when
   core holds nothing for it. `propAt` is Kiln's position of the prop's entity, `playerAt` the player's position (Kiln
   0.2.0-dev.33.4 has no call for a joint's position, so it is where the player stands, not the pelvis).
7. Fix spec rule 8, changed (Q4): the proof's belt leaves the proof until a Kiln release verifies places of your own on
   this game build: `blocks/proof-belt.json`, `models/proof-lantern-belt.glb`, its materials file, the `Visuals` service
   and `proof belt` go (the code stays in git history). `proof hip` stays.

### Food (Q5)
8. No change in 1.3.0 (Q5): a food shows nothing in the hand (Known Kiln limits). The proof bread stays as the fix spec's
   rule 5 has it, and step C only records the hand.

### Packing a camp up (Q6)
9. Parts spec rules 27 and 28, added to (Q6): `CampPacks.PackUp(string playerKey)` (public) packs up that player's newest
   camp, and `CampPacks.PackUp(Camp camp, string playerKey)` (any visibility) packs up that camp, in this order:
   - no camp of that player: `(false, "You have no camp to pack up.")`; a camp of another player:
     `(false, "This camp isn't yours to pack up.")`. Nothing changes.
   - Each piece still standing is taken up with `removeAt` and leaves the camp's `Pieces`. One that won't come up stays
     in `Pieces`, nothing is given, the camp stays listed, the answer is `(false, "Part of this camp won't pack up yet.")`
     and the log has `packs: <mod>:<pack> not packed up for <player key>: <prop> would not come up`. The next `PackUp`
     tries again with what is left.
   - With every piece up, the pack goes back with `giveBack(playerKey, modId, pack)`. If that fails the camp stays listed
     with no pieces, the answer is `(false, "The pack couldn't be put in your bag.")`, and the next `PackUp` gives it.
   - Otherwise the camp is forgotten, `PackedUp` is told, and the answer and log line are `packs: <mod>:<pack> packed up by
     <player key>: <n> pieces taken up`.
   The game's own pick-up (`PickedUp`) stays as it is.
10. Added (Q6): in the game, right after a pack unpacks, core puts a "Pack up" prompt on the camp's first piece (the tent)
    with `Offers.TryAdd(<entity>, "Pack up", ...)` and logs `packs: pack-up prompt on <mod>:<pack>'s <prop> for <player
    key>`, or `packs: no pack-up prompt on <mod>:<pack>'s <prop> for <player key>: <Kiln's why>; legends camps pack packs
    it up`. At each world start and when a world's camps are read again, it does the same for every camp still listed,
    finding the piece where core put it down. When a player accepts it, core packs that camp up for them (a camp of
    another player gives that player the chat line `This camp isn't yours to pack up.`), and any `(false, ...)` answer goes
    to their chat. `legends camps pack [player name]` (Admin; the lead fires it as the host or from the server's console;
    its description ends with the usage `legends camps pack [player name]`) calls `PackUp` for that player (the caller
    with no name), answers and logs the answer, and refuses an unknown player with why. Test.3 also checks the game's own pick-up on a piece core placed, in a base and outside one (step N), so the
    cause of test.2's refusal is learnt.

### Room to unpack (Q7)
11. Parts spec rule 26, changed (Q7): `CampPacks.Room` (`Func<string, CampPiece, (bool? Room, string Why)>?`, settable,
    null by default) is asked for every piece, with the mod's id and the piece where it would go, after the pack is taken
    up and the mod's `Check` let it through, and before any piece goes down. `true` goes on to the next piece. `false`, or
    `null` (Kiln can't tell), or the call throwing, refuses the whole unpack: no piece is placed, the pack goes back with
    `giveBack`, chat gets `There's no room to unpack here.`, and the log has `packs: <mod>:<pack> not unpacked for <player
    key>: no room for piece <n> (<prop>): <why>` or `... Kiln can't tell whether piece <n> (<prop>) has room: <why>` (a
    throw's message as the why). With `Room` null the unpack goes on as in the parts spec (offline). `legends test packs
    fail` keeps working as before.
    In the game core sets `Room` when it connects. A piece with `Colliders` is checked with the box
    `RoomBox.Around(IReadOnlyList<BoxSpec> boxes, double facing)` (namespace `LivingLegends`, static, any visibility) gives:
    `(double X, double Z, double HalfWidth, double HalfDepth, double Bottom, double Height)`, the smallest box along the
    world's axes that holds every box turned about +y by `facing` the way `CampPacks` turns a piece's offset (x' = x cos f +
    z sin f, z' = -x sin f + z cos f), `X` and `Z` its centre's offset from the piece's spot, `Bottom` its lowest y and
    `Height` its height, with each half size at least 0.05 and at most 8 and the height at least 0.05 and at most 16
    (Kiln's limits for a body box). A piece without colliders (a bed, a campfire with the game's look) is checked with the
    placement box `Build.CheckPlacement` gives for its item at that spot and facing. Each box is asked of
    `Queries.CheckBodyPlacement` (rock and terrain, with ground under it) and of `Build.PropsOverlapping` with
    `PropFilter.All` (another prop or a wall by its extent, since the body check sees only an entity's origin). A blocked
    body check or any overlapping prop is no room; `Unresolved`, `PendingBudget`, `KilnUnavailableException` or a check
    called where Kiln doesn't allow it is "can't tell". The body check runs where Kiln supports it (the tick's Pre or Post
    handler); if the build event's handler isn't one, the unpack runs on core's next tick.

### What stands (Q10)
12. Parts spec rule 29, added to (Q10): `CampPacks.Stands` (`Func<string, CampPiece, bool?>?`, settable, null by default)
    says whether a piece still stands (`true`), is gone (`false`) or Kiln can't tell (`null`). With it set, `List()` writes
    each piece as `<prop> (stands)`, `<prop> (gone)` or `<prop> (can't tell)`; with it null, as before.
    `CampPacks.Watch()` (public, `IReadOnlyList<string>`), which core calls once a second while a world runs, answers a
    log line the first time a piece of a camp unpacked in this process is found gone within its first 60 calls after the
    unpack: `packs: <mod>:<pack>'s <prop> for <player key> at <x>,<y>,<z> is gone <n> s after unpacking` (`n` the calls
    since the unpack, from 1; positions as `legends camps` rounds them). Each piece is told once; a camp read from a save
    is not watched. In the game `Stands` looks for the piece's prop within 0.5 m of where core put it down. The proof
    campfire stays as it is; if it vanishes on the server again, it comes back to the owner before release with what the
    log shows.

### The proof's camp (Q8, Q9)
13. Parts spec rule 32, changed (Q8): `proof-pack` gets `Model = "models/proof-pack.glb"` and `Icon =
    "icons/proof-pack.png"`, so it goes to Kiln without the banner's look (the fix spec's rule 1): a rolled bundle of its
    own made in `models-src`, 0.3 to 0.6 m high and no more than 1.2 m long or wide. `assets/cook.json` gets the step
    `models/proof-pack`.
14. Parts spec rule 32, changed (Q9): the sleeping bag `proof-bedroll` becomes 1 m wide and 3 m long (its model 1 m by 3 m
    across, within 0.05 m, and at most 0.3 m high), starting from the game's Camp Bed (`LooksLike =
    "Prop_Decoration_Comfort1_T0_Bed_Cot"`) so its collision and the spot you lie on run along the bag; its long axis is the
    Camp Bed's, which the builder reads from the Camp Bed's placement box. Its `Lies` spot is on top of it, along it.
    The tent `proof-tent` is stretched to 3.6 m long (its model's z, 3.5 to 3.8 m), keeping its 3 m width and 2.06 m
    height, with its back (-z) closed by a panel of its own fabric, so the open front (+z) is plain to see. Its four
    colliders become: back `X 0, Y 1.03, Z -1.75, Width 3, Height 2.06, Depth 0.1`; sides `X -1.3` and `X 1.3`, each
    `Y 0.5, Z 0, Width 0.4, Height 1, Depth 3.5`; roof `X 0, Y 2, Z 0, Width 2, Height 0.12, Depth 3.5`. The pack's pieces
    become: the tent at 0, 0, 0 facing 0; the bag at `X -0.6, Y 0, Z -0.15` (along the tent's left side, x -1.1 to -0.1,
    leaving a 1 m walkway from x -0.1 to 0.9 beside the ridge), turned so its long axis runs along the tent's z (facing 0
    or 180 when its model runs along z, 90 or 270 when along x); the campfire at `X 0, Y 0, Z 4.3` facing 0, 2.5 m in front
    of the open side. The models are remade by a script in `models-src` (`python -I`), from the same sources as now.
    Test.3 places a bag inside the tent again as a real step (I).

### Numbers and docs
15. Fix spec rules 10 and 11, numbers (Q11 runs it all again): core is `1.3.0-test.3` on Kiln.Sdk 0.2.0-dev.33.4,
    contract `"1.5"` (unchanged: 1.5 isn't released, and `legends contract` answers as before); `legends-items-proof` is
    `0.2.0-test.11`, depends on `living-legends >=1.3.0-test.3`, and stays on Kiln.Sdk 0.2.0-dev.33.34 or newer. Cooked
    files ship as before (run `kiln cook` on an unpacked copy and copy back what it writes).
16. Fix spec rule 12, added to (Q1, Q3, Q4, Q6, Q7, Q10): `integration\CONTRACT.md`'s held-light section shows `Light = new
    HeldLightSpec { BurnSeconds = ..., Vfx = "..." }` with the light in the mod's own `blocks/*.json` (and `game:<name>`),
    says Kiln's light is a point light that shines all round, names `GroundModel` and the `<Name>_Ground` item, and the
    camp section says a camp packs up from its "Pack up" prompt or `legends camps pack`, that core checks for room before
    any piece goes down, and that a mod may call `Legends.Hip.Show` from anywhere (core makes Kiln's calls from its tick).
    `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md`, in the same change, gets a `1.3.0-test.3` line and rows for the new
    chat commands `legends hip` and `legends camps pack [player name]` with their lines, the `legends camps` piece marks
    and the new `packs:` and `hip:` log lines, and loses the `proof belt` row (its history line stays).
    `integration\api-surface.json` is regenerated. `CHANGELOG.md` `## [Unreleased]` adds a "For mod makers:" line for
    `HeldLightSpec.Vfx` and `GroundModel`, and player lines: a camp packs up with "Pack up", and a camp won't unpack into
    rock, a wall or another thing.
17. Older tests moved by this spec (the build changes no test and must make them pass):
    - `Core130FixTests.ItemWithAModelGoesToKilnAsAnItemBlock`: the look's `Vfx` is the light's name, `Dropped` is the
      ground item, `LightOf` is gone (rules 1 to 3). It fails now.
    - `Core130FixTests.ItemLightIsChecked`: checks `Vfx` and `GroundModel` in place of `Radius`, `Brightness` and `Color`
      (rule 1). It fails now.
    - `Core130FixTests.ModelItemsInRecipesGoByTheirBlockName`: its lantern names a light (rule 1). It fails now.
    - `Core130FixTests.ProofModHasTheFixParts`: no longer wants the belt, and takes a dependency of 1.3.0-test.2 or later
      (rules 7, 15). `Core130FixTests.DocsDescribeTheFix`: no longer wants the `proof belt` row (rule 16). Both pass before
      and after.
18. The shape the new tests reach (by name; one that's missing reads `missing: <what>`): `HeldLightSpec.Vfx` and
    `GroundModel`; `ItemPipeline.GroundOf(string, ItemSpec)` and `GroundName(ItemSpec)`; `HipModels.Report` with the
    parameters of rule 6; `CampPacks.PackUp(string)` and `PackUp(Camp, string)`; `CampPacks.Room`, `Stands` and `Watch()`;
    `RoomBox.Around`; the commands `legends hip` and `legends camps pack`; the methods `AttachAtHip`, `DetachFromHip` and
    `KeepHip` in core's sources.

## Known Kiln limits
Read in Kiln's docs (frostdev-ops/kiln main 9b74a8d, newest release 0.2.0-dev.33.35, 2026-12-25), the Kiln.Api XML of SDK
33.4 and 33.34, and test.2's three kiln.logs. "Documented" means Kiln's pages say it works; "seen" means someone saw it in a
game. Test.2 ran Kiln 0.2.0-dev.33.35 on the PC and the server; nothing newer exists, and no Kiln update is needed.
- A light that throws forward, or a cone (Q2): **not possible.** Kiln's light is "one point light for the life of the
  effect" (`modding\schemas\kiln-vfx.md`: colour, radius, brightness, lifetime, fade in and out, flicker, offset, fog; no
  direction, cone or angle), and Kiln lights cast no shadows (`modding\vfx.md`), so a lantern's own walls can't block it
  either. Core's held lights shine all round only. Kindle (Nexus 501, Kiln) has the same fields. Test.2's "only forward"
  was a dim light lighting only the nearest wall.
- A food in the hand (Q5): **not possible on core's Kiln.Sdk 0.2.0-dev.33.4.** The game holds no model of a food in anyone's
  hand (item-blocks.md); Kiln 0.2.0-dev.33.28 added `VisualBlock.Carry` for a food of a mod's own, on item blocks only.
  A food shows nothing in the hand in 1.3.0 (step C).
- Places of your own, the proof's belt (Q4): **not possible on this game build with Kiln 0.2.0-dev.33.35.** The PC said
  `visuals.body_places is unavailable: this game build's instance calls aren't verified (symbol-missing)` (`kiln-3.log`
  2443); player-body.md calls them experimental and "not yet seen in a real game". The belt is out of the proof (rule 7)
  until a Kiln release verifies them.
- The hip through attachments (Q4): documented, not seen in a client (`services\attachments.md`: rendering at a point "not
  yet checked in a game client"; `modding\controlled-creatures.md`: "Client joint rendering still needs observation").
  In test.2 Kiln ended the hold made inside the proof's command with `NotOwner` ("the caller lacks authority over the
  relation", Kiln.World 33.34) and kept the one core made from its own tick, yet nothing was drawn. Rule 5 makes every call
  from core's tick; whether a held prop is drawn is steps E to G. If it is held and not drawn, it is a limit on this game
  build and goes back to the owner.
- Where the pelvis is: Kiln 0.2.0-dev.33.4 has no call for a joint's position, so `legends hip` gives the player's own
  position beside the prop's.
- A held light defined from code shows only from the next start (blocks.md: "One from code is there from the next, because
  the game lists its VFX once, before mod code runs"; seen in test.2). Rule 1 moves every held light into the item mod's
  own data file. That a block core defines for an add-on finds a VFX of the add-on's data file by its plain name is
  documented (`VfxRef`: "a name ... is a VfxBlock of this mod") and untried until step B.
- The game's torch light can't be read with Kiln's tools (`kiln catalog`, `kiln vfx info`: no radius or brightness), so
  the lantern is matched to the torch by eye (step B).
- A held light dropped the game's way (Q3): `VisualBlock.Dropped` is documented (Kiln.Api 33.4); whether the game's own
  drop uses it or the torch's own pickup entity (`overridePickupEntity`, which no Kiln page names) is untried until
  step D.
- Picking up what core placed (Q6): the game's pick-up was refused on every piece core placed in test.2, and no Kiln page
  says why (`services\build.md` says nothing of the game's pick-up on props Kiln placed). The "Pack up" prompt is
  documented (`modding\offers.md`: `Offers.TryAdd` on any entity, refused on one with the game's own offer; its words reach
  Kiln clients with content sync) and untried on our tent; `legends camps pack` does the same when it is refused.
- The room check (Q7): `Queries.CheckBodyPlacement` is made for bodies (documented on hosted and dedicated builds), sees an
  entity only by its origin, and answers `Unresolved` when it can't establish coverage; `Build.PropsOverlapping` compares
  props by their extent; `Build.CheckPlacement` gives an item's placement box and doesn't check what occupies the spot.
  Using them for a camp's pieces is untried. Kiln not being able to tell refuses the unpack, so a check that never answers
  would stop every camp: steps J and P show it doesn't.
- The campfire that vanished on the server (Q10): cause unknown and undocumented; the server logged no destroy for it.
  Step J shows whether it happens again, with `legends camps` and the `is gone` line.
- A bag placed inside the tent (Q9): untried (`world-blocks.md`: the cursor's room box and the item's placement collider
  "stay one ... unless `Placement.Size` says otherwise"); `Placement.Size` is the next thing to try if step I fails.

## Out of scope
- A light with a direction, a three-walled or open lantern model: Kiln has point lights only (Q2); Living Lanterns makes
  both lantern models with the light Kiln has, in its own spec. Asking Kiln for a directional light (an outside send) only
  with the owner's yes.
- A food with a hand model (`Carry`), and moving core to a newer Kiln.Sdk (Q5): a later release, with the owner's yes.
- Clearing the torch's own pickup (`overridePickupEntity`) with a Tweak (Q3): only if step D still fails, back to the owner.
- Places of your own (Q4), and a second proof campfire made from another game fire (Q10).
- Changes in Living Lanterns: none needed (`Legends.Hip.Show` and `Hide` keep their shape; its Belt Lantern has no
  `Light`). Its held lantern, when it has one, names a light of its own data file.
- Updating Kiln on the PC or the server: none needed.
- The kit's own faults from test.2 (findings counted as PASS, blocked steps counted as FAIL, test.1's steps carried into
  test.2): EnshroudedModKit's, reported by the lead.
- The new Kiln limits in `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md`: added by the spec interviewer with this spec.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- HeldLightNamesALightOfItsOwnMod: HeldLightSpec has Vfx and GroundModel and no Radius, Brightness or Color; ToBlock's look names the light (a mod's own or game:<name>); bad Vfx and GroundModel are refused naming the field with Kiln never asked; LightOf is gone and core defines no VFX
- HeldLightLiesOnTheGroundAsItsModel: GroundOf is a model-only ItemBlock (stack 1, the cook's id of GroundModel or Model, the picture, no identity, tool, recipe, VFX or look), GroundName is <Name>_Ground, ToBlock's Dropped names it, and SendItemBlock defines it first
- ProofHasThreeLanternStrengthsInItsDataFile: the proof's blocks/proof-lights.json has the three point lights with their radius, brightness, colour and flicker; its three lanterns name them with their GUIDs and the ground model; the ground model exists and is cooked; the belt is gone
- HipCallsKilnOnlyFromCoresTick: AttachAtHip and DetachFromHip make no Kiln call, KeepHip (or what it calls) hangs the hold, and the tick's line is there
- HipCommandSaysWhatKilnHolds: HipModels.Report writes the status, both positions and the distance, or unknown; legends hip is there for everyone and uses it
- CampPacksUpByPromptOrCommand: PackUp takes up every piece, gives the pack, forgets the camp and tells the mod; no camp, another's camp, a stuck piece and a pack that can't be given are answered and kept right; legends camps pack (Admin) and the Pack up prompt are there
- UnpackChecksRoomBeforeAnyPiece: Room is asked for every piece after the pack is up and before any piece goes down; no room, can't tell and a throw refuse with the chat line, the log line and the pack given back; in the game it uses the body check, overlapping props and the placement box
- RoomBoxTurnsWithThePiece: RoomBox.Around holds every box turned by the facing, with Kiln's smallest and largest sizes
- CampsSayWhichPiecesStand: with Stands, legends camps marks each piece stands, gone or can't tell; Watch logs a piece gone once within 60 s of unpacking and never after; core calls it
- ProofPackIsARolledBundle: proof-pack has its own model and picture, knee high and small, cooked, made in models-src, and no banner look
- ProofTentFitsAGameSizedBag: the bag starts from the Camp Bed and is 1 m by 3 m; the tent is 3.6 m long with the new colliders; the pack's pieces sit where rule 14 puts them, the bag turned along the tent
- DocsDescribeTheSecondFix: core is past 1.3.0-test.2 and the proof past test.10 depending on >=1.3.0-test.3; CONTRACT.md, KILN-COMMANDS.md, api-surface.json and CHANGELOG.md say what changed

Older tests moved by this spec (rule 17), which fail now and must pass after the build:
- ItemWithAModelGoesToKilnAsAnItemBlock: the lantern's look names its light and its ground item, and LightOf is gone
- ItemLightIsChecked: Vfx and GroundModel are checked in place of Radius, Brightness and Color
- ModelItemsInRecipesGoByTheirBlockName: unchanged but for its lantern naming a light

`ProofModHasTheFixParts` and `DocsDescribeTheFix` moved too but pass before and after, so they aren't listed. Every other
existing test must pass unchanged.

### In game
Run on the dedicated server and on the PC, each with core 1.3.0-test.3 and legends-items-proof 0.2.0-test.11 and `legends
test items on` set on both before they start. The lead backs up the world on each before the test. No Kiln update.
- Load check first, on the server and on the PC, before the owner is called (the lead reads kiln.log): living-legends 1.3.0-test.3 and legends-items-proof 0.2.0-test.11 loaded, Faults 0, and no line with `refused`, `not registered 0x`, `not found`, `is new to this game` or `unknown VFX` for `legends-items-proof`, `items-test` or `living-legends`, on the first start after install (the light must show from the first start).
- kiln.log has `items: legends-items-proof:<name> registered 0x... in server` (the PC's solo world: `in server, client`) for LegendsProof_Lantern (0xb313907d), LegendsProof_Lantern14, LegendsProof_Lantern18, LegendsProof_Bread, LegendsProof_Lantern_Recipe, proof-tent, proof-bedroll, proof-lantern-hip, proof-pack, LegendsProof_UsesBedroll_Recipe and LegendsProof_UsesBundle_Recipe.
- `legends contract` logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends items` logs `legends-items-proof:LegendsProof_Lantern item 0xb313907d registered in server` and no `not registered:` line.
- `legends items show legends-items-proof:proof-tent` logs `colliders 4: 3x2.06x0.1 at 0,1.03,-1.75 | 0.4x1x3.5 at -1.3,0.5,0 | 0.4x1x3.5 at 1.3,0.5,0 | 2x0.12x3.5 at 0,2,0`.
- `legends items show legends-items-proof:proof-pack` logs `model models/proof-pack.glb`.
- `legends hip` logs `hip: 0 held`.
- `legends camps` logs `camps: 0`.
- kiln.log has no line that proof-lantern's, proof-lantern-ground's, proof-pack's, proof-bedroll's or proof-tent's model isn't cooked, on the server (after `kiln cook`) and on the PC.

### Your steps
Before Part 1, the lead alone: backs up both worlds, fires `legends items` on the server and in your game at the main menu's world, and reads both kiln.logs for the load check above. Any `not registered`, `refused` or `is new to this game` line is fixed before you are called.
Part 1 runs A to V on the dedicated server, joined from your PC. Part 2 runs every step again, A to V, solo in your own world, with the same commands (a player name works solo too), except where a step says what differs solo. A step passes only when it passes both times; the lead writes each result in its note. A step that needs an earlier one says so, and is recorded as not run when that one failed.
A. What core has. The lead fires: `legends contract`, then `legends items`. PASS: the contract line above; the list has LegendsProof_Lantern 0xb313907d, LegendsProof_Lantern14, LegendsProof_Lantern18, the bread, proof-tent, proof-bedroll, proof-campfire, proof-lantern-hip, proof-pack as a prop and as a pack, and the three proof recipes, each `registered in server` (solo `in server, client`).
B. Three lanterns beside the torch. The lead fires: `legends test time midnight`, then `legends items give legends-items-proof:LegendsProof_Lantern 1 <your character>`, `legends items give legends-items-proof:LegendsProof_Lantern14 1 <your character>`, `legends items give legends-items-proof:LegendsProof_Lantern18 1 <your character>` and `legends items give Tool_Torch01 1 <your character>`; you stand about 3 m from a stone wall and hold the torch, then each lantern in turn, from the same spot. PASS: in this first start of the game with test.3 (no restart), each lantern hangs from your hand as the proof's model and lights the wall and the ground all round you; 10 is the dimmest and 18 the brightest; at least one lights the wall about as far and as brightly as the torch. Say which one to keep (or that all are too dim or too bright). Screenshot each, and the torch.
C. Bread in the hand. The lead fires: `legends items give legends-items-proof:LegendsProof_Bread 1 <your character>`; you put it on your hotbar, hold it, then eat it. PASS: it arrives with the proof's own picture, nothing shows in your hand (the game holds no food, Known Kiln limits), and eating it gives Flat Bread's effect.
D. On the ground. The lead fires: `legends test drop legends-items-proof:LegendsProof_Lantern <your character>`, then `legends test drop Tool_Torch01 <your character>`; then you drop Proof Lantern 14 from your bag the game's way, and pick up all three. PASS: both lanterns stand on the ground as the proof's upright lantern (not half in the ground, not the game's torch), the torch lies as the game's torch, and each picks up into your bag with its own picture. If the one dropped the game's way still lies as the game's torch: FAIL, and it goes back to Marshall before release. Screenshot.
E. At your hip. The lead fires: `proof hip on <your character>`; you walk, run, jump and turn; then the lead fires `legends hip`. PASS: the proof lantern hangs at the right of your belt and stays there as you move, you don't bump into it; kiln.log has `hip: legends-items-proof:proof-lantern-hip hung on ` and `from core's tick` and no `hip: Kiln ended` line; `legends hip` says `Active` with the prop and you less than 2 m apart. If `legends hip` says `Active` and nothing shows: FAIL, written down as held but not drawn. Screenshot from each side.
F. Back after a rejoin (needs E). You leave the server and join again (solo: you quit to the main menu and load the world again); then the lead fires `legends hip`. PASS: within a few seconds the lantern is back at your belt, kiln.log has `hung on ` again, and `legends hip` says `Active`.
G. It comes off. The lead fires: `proof hip off <your character>`, then `legends hip`. PASS: the lantern is gone, kiln.log has `hip: legends-items-proof off `, and `legends hip` answers `hip: 0 held`.
H. Walk into the tent. The lead fires: `legends items give legends-items-proof:proof-tent 1 <your character>`, then `legends items show legends-items-proof:proof-tent`; you place the tent in your base, walk around it and into it. PASS: the show line has the four colliders above; the tent is longer than test.2's, its back is closed with fabric so you can tell the open front from the back by looking; you walk in through the front, and from inside and outside the back, both sides and the roof stop you (jump at it from inside). Screenshot from outside and inside.
I. A bag inside the tent (needs H). The lead fires: `legends items give legends-items-proof:proof-bedroll 1 <your character>`; you place it inside the tent from H, along its left side, and lie on it. PASS: it places inside the tent, it is the size of the game's Camp Bed, there is room beside it to walk to the back, and you lie along it. FAIL: say what the ghost showed. Screenshot from above.
J. Unpack a camp. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base on flat open ground, facing a way you note; you walk into the tent and lie on the bag; then the lead fires `legends camps`. PASS: while you place it the pack is a rolled bundle about knee high, not a banner; it turns into the tent with the bag along its left side and a walkway beside it, and the campfire about 2.5 m in front of the open side, all turned the way the pack faced; you walk in past the bag and lie on it; `camps: 1`, the camp `outside a base`, each piece `(stands)`, and kiln.log has a `packs: pack-up prompt on ` line and no `is gone` line (on the server the campfire stays: it vanished in test.2). Screenshot.
K. A second camp is refused (needs J). The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it near the first camp. PASS: chat says `You already have a camp set up.`, the pack is back in your bag and nothing else changed.
L. Pack up with its prompt (needs J). You look at the tent and press E on "Pack up"; then the lead fires `legends camps`. PASS: the tent, the bag and the campfire go, your bag gains one Proof Camp Pack and no piece, `camps: 0`, and kiln.log has `packs: legends-items-proof:proof-pack packed up by `. If no prompt shows, kiln.log's `packs: no pack-up prompt on ` line says why: FAIL, and the lead fires `legends camps pack <your character>` to clear the camp.
M. Pack up by command. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on flat ground; then the lead fires `legends camps pack <your character>`, then `legends camps`. PASS: all three pieces go, your bag gains one Proof Camp Pack, the answer is `packs: legends-items-proof:proof-pack packed up by <your key>: 3 pieces taken up`, and `camps: 0`.
N. The game's own pick-up on what core placed. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base and look at the tent for the game's Pick up; you pick it up if it shows; the lead fires `legends camps`; then the same outside your base, with `legends items give legends-items-proof:proof-pack 1 <your character>` and `legends camps` again. PASS: the game's Pick up shows on the tent in the base and outside it, and each time picking it up gives one Proof Camp Pack, takes up the bag and the campfire, and `camps: 0`. If it doesn't show, say where: FAIL (packing up still works through L and M), and the lead fires `legends camps pack <your character>` to clear the camp.
O. No room, forced. The lead fires: `legends test packs fail 2`; you place a pack; then the lead fires `legends test packs fail off`, then `legends camps`. PASS: chat says `There's no room to unpack here.`; no tent, bag or campfire stands; the pack is back in your bag; `camps: 0`.
P. No room for real. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it with its front against a rock face or a wall, so the tent or the campfire has no room; then the lead fires `legends camps`. PASS: chat says `There's no room to unpack here.`, nothing stands in the rock, the pack is back in your bag, `camps: 0`, and kiln.log has `packs: legends-items-proof:proof-pack not unpacked for ` with `no room for piece`. A `Kiln can't tell whether piece` line here, or in J, is a FAIL.
Q. Recipes that use things up. The lead fires: `legends items give legends-items-proof:proof-bedroll 1 <your character>`, then `legends items give items-test:LegendsTest_Bundle 1 <your character>`; you open hand crafting. PASS: both proof recipes are listed; each crafts one Proof Spoiled Thing and uses up the bag or the bundle.
R. Is a mod here. The lead fires: `legends links here legends-items-proof`, then `legends links here living-lanterns`. PASS: `links: legends-items-proof is here` and `links: living-lanterns is not here: Kiln hasn't loaded it`.
S. Shared values. The lead fires: `proof lit on <your character>`, then `proof weather stormy`, then `legends links <your character>`, then `proof read legends-items-proof:proof-lit <your character>`. PASS: `proof-lit yes-no player = yes`, `proof-weather word (dry, wet, stormy) world = stormy`, and `proof: legends-items-proof:proof-lit = yes`.
T. What a joined game reads (needs S). The lead fires in your game (not on the server): `proof read legends-items-proof:proof-weather`. PASS: on the server, `proof: legends-items-proof:proof-weather = not there` (a joined game reads nothing); solo, where your game is its own world, `proof: legends-items-proof:proof-weather = stormy`.
U. A camp in your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base; then the restart, which is what's tested: on the server the lead restarts the dedicated server and you join again; solo you quit to the desktop, start the game and load the world. Then the lead fires `legends camps`; you press E on "Pack up" on the tent; the lead fires `legends camps` again. PASS: after the restart the camp still stands, listed `in a base` with each piece `(stands)`; kiln.log has `packs: pack-up prompt on ` again; packing up gives one Proof Camp Pack and takes up every piece; the second answer is `camps: 0`.
V. A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base; then the restart as in U; then the lead fires `legends camps`. PASS: the camp is gone (the game keeps no prop outside a base, as CONTRACT.md says) and `camps: 0`.

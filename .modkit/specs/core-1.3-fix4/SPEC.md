# Living Legends core 1.3.0 test.4 fixes: camp room on the server, hip, dropped lantern

## What it is
Core 1.3.0-test.4 with legends-items-proof 0.2.0-test.13 ran on the dedicated server only: 10 steps passed, 5 failed
(B, D, H, J, W) and the rest couldn't run, because no camp unpacked there. This spec fixes that for core 1.3.0-test.5,
still core 1.3.0, integration contract 1.5 and Kiln.Sdk 0.2.0-dev.33.34, with the proof at 0.2.0-test.14. It is
written as changes to `.modkit\specs\core-1.3-fix3\SPEC.md` ("the third fix spec") and, through it, to the second fix
spec, the fix spec and the parts spec: every rule of those stands unless a rule here names it. Kiln 33.40 refuses the
headroom-only body check core asked for, so core casts its own five upward rays through each piece's box, each from just
above the ground under its own spot. Test.4's change to a held light's pickup did nothing and comes back out: a lantern
dropped from the bag lies as the game's torch, a Known Kiln limit. The hip keeps core's own place only; the proof drops
the creature-visual way and moves its hip lantern 8 cm out from the leg, and Lantern 18's light reaches 20 m.

## Rules

### The camp's room (Q1, Q2)
1. The third fix spec's rule 4, first bullet, replaced (Q1, Q2): core's `Room` (`RoomFor` in `PartsInGame.cs`) no
   longer asks Kiln's body check. It takes the piece's box as now (`RoomBox.Around` of its colliders, or its item's
   placement box from `Build.CheckPlacement`), with `x = piece.X + box.X`, `z = piece.Z + box.Z`, the piece's ground
   `piece.Ground` (below) and the box's top `piece.Y + box.Bottom + box.Height` (`piece.Y` as `Room` gets it: the
   ground under its spot plus its `PieceSpec.Y`), and checks five samples of it, in this order, on the tick thread as now:
   - `RoomBox.Samples(double x, double z, double halfWidth, double halfDepth)` (static, pure, in `RoomBox`, any
     visibility; returns `IReadOnlyList<(string Name, double X, double Z)>`): `("the middle", x, z)`, `("corner 1", x -
     halfWidth, z - halfDepth)`, `("corner 2", x + halfWidth, z - halfDepth)`, `("corner 3", x + halfWidth, z +
     halfDepth)`, `("corner 4", x - halfWidth, z + halfDepth)`.
   - The ground under each sample: `Queries.GroundBelow(new WorldPosition(sample X, piece.Y + 1.5, sample Z), 3)`, as the
     third fix spec's `Ground` asks it. A hit is its y; an `Ok` answer with no hit is `piece.Y - 1.5`; an answer that
     isn't `Ok` is can't tell, `(null, "Kiln can't find the ground at <sample>: <Reason>")`.
     `piece.Ground` (`CampPiece.Ground`, a `double` property of any visibility, set by the unpack before `Room` is
     asked) is the ground under the piece's spot without its `PieceSpec.Y`: `Ground`'s answer, or the pack's own y when
     `Ground` is null (offline). The GroundBelow above starts from `piece.Ground + 1.5` and an `Ok` answer with no hit is
     `piece.Ground - 1.5`, and `RoomBox.Ray` gets `piece.Ground` as its `pieceGround` (`RockAt(sample, piece.Ground, ...)`
     in `PartsInGame.cs`), so a piece a mod sets up or down with its `Y` keeps the 0.6 m limit against its real ground.
   - `RoomBox.Ray(double pieceGround, double sampleGround, double top)` (static, pure, in `RoomBox`; returns `(double
     From, double To)?`): null when the sample's ground is more than 0.6 m above or below the piece's (the difference
     rounded to 3 places, so 0.6 exactly is fine), else `From = sampleGround + 0.3` and `To = Math.Max(top, From +
     RoomBox.MinHalf)`, so no ray is shorter than 0.05 m (Kiln throws on a ray whose ends are the same). Null is no room,
     `(false, "the ground at <sample> is <d> m above the piece's")` (or `below`), `<d>` the difference rounded to 2
     places, invariant: a boulder's top or a hole doesn't read as ground.
   - `Queries.VoxelLineOfSightBetween(new WorldPosition(sample X, From, sample Z), new WorldPosition(sample X, To,
     sample Z))` with the default options (voxels only, no doors). `Ok` and not `Visible` is no room, `(false, "rock or
     ground in the way at <sample> (<h> m up)")`, `<h>` the `Obstruction`'s y less the sample's ground, rounded to 2
     places, invariant (with no `Obstruction`, the line without the bracket). Not `Ok` is can't tell, `(null, "Kiln
     can't tell about rock at <sample>: <Reason>")`; `Visible` is clear. `Ok` is read before `Visible`, since `Visible`
     is false whenever `Ok` is.
   The first sample in order with no room answers at once; otherwise the first can't-tell answer is kept, the other
   samples are still asked, and it is the answer when none of them has no room. A Kiln exception
   (`KilnUnavailableException`, `InvalidOperationException`, `ArgumentException`) is can't tell with its message, as now.
   Only when all five rays are clear does the third fix spec's second bullet run (`Build.PropsOverlapping` with
   `PropExtent.Collider`), unchanged. That is 10 rays a piece and 30 a try for the proof's camp, within Kiln's 64 a
   step; the existing 5 s `Retry` covers a step's budget running out. The unpack's log then reads, for example,
   `packs: legends-items-proof:proof-pack not unpacked for <player key>: no room for piece 1 (proof-tent): rock or
   ground in the way at corner 2 (1.42 m up)`, and chat `There's no room to unpack here.` as now.
2. Gone from core's sources, comments included (Q1): `Queries.CheckBodyPlacement(`, `BodyPlacementRequest`,
   `BodyPlacementCoverage`, `BodyPlacementStatus`, and any door option (`SeeDoors`, `LineOfSight.Doors`). `RoomBox`'s
   comments say its limits are core's own clamps and that its box is for core's rays. `RoomBox.MinHalf` stays 0.05,
   `Ground` (`GroundUnder`), the pack-wide 0.6 m too-steep rule, `Retry`, the overlap check and the third fix spec's
   rule 3 stay as they are. `PropExtent.Model` and `props aren't checked for room on this server` stay out.

### The dropped lantern (Q4)
3. The third fix spec's rule 9, taken back out (Q4): `ItemPipeline.ToBlock(string modId, ItemSpec spec)` sets no
   `Tweak` on a held light (the block is returned as the second fix spec built it), and `overridePickupEntity` leaves
   core's sources, comments included. A lantern dropped from the bag the game's way lies as the game's torch and picks up
   as itself (Known Kiln limits); one core drops (`legends test drop`, `Spawn.Item`) stands as its `GroundModel`, as in
   test.4. `integration\CONTRACT.md`'s held-light section says so, with the words `lies as the game's torch`, and the
   `CHANGELOG.md` `## [Unreleased]` held-light line no longer says it stands as its own model whenever it is dropped:
   core's drop does, and one dropped from your bag lies as the game's torch.

### The hip (Q5, Q6)
4. The third fix spec's rule 8, route (b) removed (Q5): core's own place, route (a), is the one core keeps, and Living
   Lanterns takes it in its own later spec. The proof drops `proof hip visual on|off|status [player name]`, its
   `CreatureVisualBlock` (`Blocks.Define("proof-hip-visual", ...)`), the handle and the per-player list, the once-a-second
   `OnPre` tick that asked again, `CreatureVisuals.Points` and `Capabilities.Why("attachments.visuals")`: the words
   `CreatureVisual`, `attachments.visuals`, `proof-hip-visual` and `hip visual` leave its code, comments included. The
   `proof-hip-visual` step leaves `assets/cook.json`, its entries leave `assets/assets.json` (written again by `kiln cook`,
   rule 5), and `blocks/proof-hip-visual.materials.json` is deleted. The proof's `KilnServices` go back to
   `Chat;Players`. `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` loses the `proof hip visual` row in the same change;
   the proof's history line may say 0.2.0-test.14 dropped it, but not as a backticked command. `proof hip on|off`, the
   body part `proof-hip-lantern` in `blocks/proof-hip.json` (`living-legends:hip`, `Pelvis`, no cook step), the prop
   `proof-lantern-hip` and its model `models/proof-lantern-hip.glb` stay.
5. The third fix spec's rule 8 (a), the number changed (Q6): `hip_part` in `proof/LegendsItemsProof/models-src/lanterns.py`
   returns `x - 0.30` (was `x - 0.22`); y and z stay. `models/proof-lantern-hip-part.glb` is written again from it
   (`python -I`), so its bounds run about x -0.38 to -0.22: its inner edge sits where its middle was. Its cooked files are
   made again as before (run `kiln cook` on an unpacked copy and copy back what it writes, including `assets/assets.json`).

### The kept lantern's light (settled)
6. Settled with no question (standing: lantern-light-20): in `proof/LegendsItemsProof/blocks/proof-lights.json`,
   `proof-light-18`'s `radius` goes from 18 to 20; its name, brightness 4 and every other field stay, as do the item
   `LegendsProof_Lantern18` ("Proof Lantern 18", `Vfx = "proof-light-18"`) and Lanterns 10 and 14.

### Numbers and docs (Q3)
7. Numbers and docs (Q3): core is `1.3.0-test.5`, still on Kiln.Sdk 0.2.0-dev.33.34, contract `"1.5"`;
   `legends-items-proof` is `0.2.0-test.14` and depends on `living-legends >=1.3.0-test.5`. `integration\CONTRACT.md`:
   the room check casts a ray up through a piece's box at its middle and four corners (the words `its middle and four
   corners`), each from 0.3 m above the ground under it, a corner whose ground is more than 0.6 m off the piece's is no
   room; and rule 3's line. `KILN-COMMANDS.md`, in the same change: a line starting `1.3.0-test.5 fixes test.4`; the
   room refusals' whys (`rock or ground in the way at <sample> (<h> m up)`, `the ground at <sample> is <d> m above|below
   the piece's`, `Kiln can't tell about rock at`, `Kiln can't find the ground at`); rule 4's row gone; and the camp kit's
   lines moved on a build (`1.3.0-test.5 (spec core-cade-kit part 1, not built yet; after test.4)` becomes `1.3.0-test.6
   (... after test.5)`, and `Core 1.3.0-test.5 (spec'd, not built yet)` becomes `Core 1.3.0-test.6 (spec'd, not built
   yet)`); the Cade spec itself is not touched. `integration\api-surface.json` is regenerated (no public change is
   expected). `CHANGELOG.md` `## [Unreleased]`: rule 3's line; nothing else new for players or mod makers.
8. Older tests (the build changes none of them, and every one must pass after it):
   - Retired, deleted with this spec because what they tested leaves core or the proof:
     `Core130Fix3Tests.RoomCheckUsesTheGroundAndSolidBoxes` (rule 1, Q1; Marshall OK'd retiring it), `Core130Fix3Tests.
     ProofTriesBothHipRoutes` (rule 4, Q5) and `Core130Fix3Tests.HeldLightUsesTheGamesPlainPickup` (rule 3, Q4).
   - Narrowed, passing before and after: `Core130Fix3Tests.DocsDescribeTheThirdFix` takes a dependency of
     `>=1.3.0-test.4` or later and no longer wants a `proof hip visual` row (rules 4 and 7);
     `Core130Fix2Tests.UnpackChecksRoomBeforeAnyPiece` no longer wants `Queries.CheckBodyPlacement(` (rule 2);
     `Core130Fix2Tests.ProofHasThreeLanternStrengthsInItsDataFile` takes 18 or 20 for `proof-light-18`'s radius (rule 6).
9. The shape the new tests reach (by name; one that's missing reads `missing: <what>`): `LivingLegends.RoomBox.Samples(
   double, double, double, double)`, `RoomBox.Ray(double, double, double)` and `RoomBox.MinHalf`.

## Known Kiln limits
Read in Kiln's docs (frostdev-ops/kiln main cef71dd, 2026-12-28), the Kiln.Queries XML of SDK 0.2.0-dev.33.34 and
test.4's kiln.logs (both on Kiln 0.2.0-dev.33.40). "Documented" means Kiln's pages say it works; "seen" means someone saw
it in a game. The third fix spec's limits stand (the whole-camp ghost, Kiln can't tell, things standing nearby, a roof
read as ground, the hip as a body part, Kiln 0.2.0-dev.33.34 as core's minimum, and the tent's colliders: boxes only,
so a step off the ridge your helmet goes through the slope, as H found; the tent gets no more fixes), except the two it
names here.
- Kiln's body check can't check headroom alone (Q1): seen on Kiln 0.2.0-dev.33.40 (`kiln-1.log` 5850, `coverage must
  include both voxel sample checks`), and corner support, which runs first, refuses gentle slopes (test.3,
  `NoVoxelSupport`). Core casts its own rays instead.
- Core's rays (Q1, Q2): `Queries.VoxelLineOfSightBetween` is documented since 0.2.0-dev.32.37 ("one ray of the step's
  shared budget", 64 a step on this server), and nobody has used it for room before. It sees voxels only: props and
  walls are the overlap check's, and doors aren't counted. A ray that starts inside rock or ground is a hit at once
  (`services\queries.md`), which is why each starts 0.3 m above its own sample's ground; rock less than 0.3 m high
  under a sample, or rock narrower than the box standing between the five samples, isn't seen. Whether the pack's ghost
  catches it is undocumented.
- The dropped lantern (Q4): replaces the third fix spec's line. A lantern dropped from the bag the game's way lies as
  the game's torch and picks up as itself: seen in test.3 and test.4 D; clearing `overridePickupEntity` changed nothing,
  and Kiln has no drop-from-bag event (`ItemPickingUpEvent` is a walk-over pickup only) and no field for modders that
  gives a torch-based item its own look there (`modding\item-blocks.md`: `VisualBlock.Dropped` is what the game's plain
  pickup draws). Parked for Living Lanterns; a request to Kiln only with Marshall's OK on the post.
- The hip as a creature visual (Q5): replaces the third fix spec's route (b) line. Kiln found no attachment points on a
  player (test.4 W, `kiln-1.log` 6073: `Kiln answered null; points none; attachments.visuals: yes`);
  `modding\creature-attachments.md` documents creatures only. The proof drops it, and no plugin is tried (Marshall's
  rule: no plugin until Kiln releases tools).

## Out of scope
- The Cade camp-kit spec (`C:\Dev\Enshrouded\_worktrees\LivingLegends-cade-kit\.modkit\specs\core-cade-kit\`, PR 94):
  not touched. It moves to test.6 later, on top of working camps, with its own solo steps; its thread renumbers it. This
  build only moves its lines in `KILN-COMMANDS.md` (rule 7).
- Living Lanterns: it takes core's hip place in its own later spec. Its brightness slider, a moving torch light and a
  dropped lantern's own look are parked for it.
- The proof lantern's dark sides and back (B's shots): no fix; it is a stand-in model.
- The proof's tent: no more fixes (H's fault is under Known Kiln limits).
- Removing Proof Lantern 10 or 14.
- Any native plugin or DLL.
- Updating Kiln on the server or the PC as part of the build: the lead does any update at test time, only with the
  owner's yes, after the backup.
- Any post to Kiln's developer: a draft only, sent with Marshall's OK.
- The new Kiln limits in `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md`: written by the spec interviewer with this spec.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- RoomCheckCastsItsOwnRays: core's room check uses GroundBelow, VoxelLineOfSightBetween, RoomBox.Samples and RoomBox.Ray and says "rock or ground in the way at", keeps Ground, Retry and the collider overlap, and has no body check, door option or model overlap
- RoomMeasuresFromTheGroundNotARaisedPiece: a piece with a `PieceSpec.Y` reaches `Room` with `CampPiece.Ground` the ground under its spot (the pack's y offline, `Ground`'s answer in the game) and `Y` that ground plus its offset, and `RockAt` is given `piece.Ground`
- RoomRaysStartOnEachSamplesOwnGround: RoomBox.Samples gives the middle and four corners in order; RoomBox.Ray runs from 0.3 m above the sample's ground to the box's top, 0.6 m up or down is fine (in doubles too), more is null, and no ray is shorter than MinHalf
- HeldLightKeepsTheTorchsPickup: a held light's item block has no Tweak and overridePickupEntity is gone from core
- ProofKeepsOnlyCoresHipPlace: the proof has no creature visual, hip visual command, cook step, assets entry or materials file for it, its services are Chat and Players, KILN-COMMANDS.md has no proof hip visual row, and core's place, proof hip and the hip prop stay
- HipLanternSitsClearOfTheLeg: hip_part is x - 0.30 in lanterns.py and the hip part's model has its middle at x -0.30
- LanternEighteenLightsTwentyMetres: proof-light-18's radius is 20 with brightness 4, Lanterns 10 and 14 unchanged, and the name stays
- DocsDescribeTheFourthFix: core is 1.3.0-test.5 on Kiln.Sdk 33.34, the proof 0.2.0-test.14 depending on >=1.3.0-test.5; CONTRACT.md, KILN-COMMANDS.md and CHANGELOG.md say what changed and the camp kit moves on to test.6

The older tests rule 8 retires are deleted with this spec; those it narrows pass before and after, so none is listed.
Every other existing test must pass unchanged.

### In game
Run on the dedicated server and on the PC, each with core 1.3.0-test.5 and legends-items-proof 0.2.0-test.14 and `legends
test items on` set on both before they start, the PC and the server on Kiln 0.2.0-dev.33.40 (as test.4 found them). The
lead backs up the world on each before the test.
- Load check first, on the server and on the PC, before the owner is called (the lead reads kiln.log): living-legends 1.3.0-test.5 and legends-items-proof 0.2.0-test.14 loaded, Faults 0, and no line with `refused`, `not registered 0x`, `not found`, `is new to this game`, `unknown VFX`, `needs a newer Kiln` or `hip visual` for `legends-items-proof`, `items-test` or `living-legends`, and no Kiln error for `bodyPlaces` or `bodyParts`.
- kiln.log has `items: legends-items-proof:<name> registered 0x... in server` (the PC's solo world: `in server, client`) for LegendsProof_Lantern (0xb313907d), LegendsProof_Lantern14, LegendsProof_Lantern18, LegendsProof_Bread, LegendsProof_Lantern_Recipe, proof-tent, proof-bedroll, proof-lantern-hip, proof-pack, LegendsProof_UsesBedroll_Recipe and LegendsProof_UsesBundle_Recipe.
- `legends contract` logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends items` logs `legends-items-proof:LegendsProof_Lantern item 0xb313907d registered in server` and no `not registered:` line.
- `legends items show legends-items-proof:proof-tent` logs `colliders 4: 3.2x2.8x0.1 at 0,1.4,-2.05 | 0.3x1.2x4.1 at -1.45,0.6,0 | 0.3x1.2x4.1 at 1.45,0.6,0 | 1.2x0.1x4.1 at 0,2.75,0`.
- `legends hip` logs `hip: 0 worn; parts in places here: ` (on the PC followed by `yes`).
- `legends camps` logs `camps: 0`.
- kiln.log has no line that proof-lantern's, proof-lantern-ground's, proof-lantern-hip's, proof-lantern-hip-part's, proof-pack's, proof-bedroll's or proof-tent's model isn't cooked, on the server (after `kiln cook`) and on the PC, and no line naming `proof-hip-visual`.

### Your steps
Before Part 1, the lead alone: backs up both worlds, fires `legends items` on the server and in your game at the main menu's world, and reads both kiln.logs for the load check above. Any `not registered`, `refused` or `is new to this game` line is fixed before you are called.
Part 1 runs on the dedicated server, joined from your PC, only what test.4 failed or couldn't run and what changed: B, E, J, K, L, M, N, O, P, U, V and Z, in that order (after E the lead fires `proof hip off <your character>` so your hip is free). Part 2 runs every step, A to V and then Z, solo in your own world, with the same commands (a player name works solo too), since test.4 ran on the server only. W, X and Y are gone with the creature visual. The lead writes each result in its note. A step that needs an earlier one says so, and is recorded as not run when that one failed.
A. What core has. The lead fires: `legends contract`, then `legends items`. PASS: the contract line above; the list has LegendsProof_Lantern 0xb313907d, LegendsProof_Lantern14, LegendsProof_Lantern18, the bread, proof-tent, proof-bedroll, proof-campfire, proof-lantern-hip, proof-pack as a prop and as a pack, and the three proof recipes, each `registered in server` (solo `in server, client`).
B. The kept lantern beside the torch. The lead fires: `legends test time midnight`, then `legends items give legends-items-proof:LegendsProof_Lantern18 1 <your character>` and `legends items give Tool_Torch01 1 <your character>`; you stand about 3 m from a stone wall and hold the torch, then Proof Lantern 18, from the same spot, and then both again from about 15 m off. PASS: in this first start of the game with test.5 (no restart), the lantern hangs from your hand as the proof's model and lights the wall and the ground all round you; from 15 m it lights the far wall about as well as the torch does (test.4 was about a third under). The lantern's dark sides and back aren't judged. Screenshot both from each spot.
C. Bread in the hand. The lead fires: `legends items give legends-items-proof:LegendsProof_Bread 1 <your character>`; you put it on your hotbar, hold it, then eat it. PASS: it arrives with the proof's own picture, nothing shows in your hand (the game holds no food), and eating it gives Flat Bread's effect. If a bread's effect from an earlier test is still on you, the lead fires `lethargy test clearfood` first.
D. On the ground, apart: a check that the limit is as written. The lead fires: `legends items give legends-items-proof:LegendsProof_Lantern14 1 <your character>`, then `legends test drop legends-items-proof:LegendsProof_Lantern18 <your character>`; you walk 3 m away and the lead fires `legends test drop Tool_Torch01 <your character>`; then you walk 3 m on from both and drop Proof Lantern 14 from your bag the game's way, and pick up all three. PASS: three things on three spots: Lantern 18 stands as the proof's upright lantern with no torch on it, the torch lies as the game's torch, Lantern 14 dropped from the bag lies as the game's burning torch (the Known Kiln limit), and each picks up into your bag as itself with its own picture: Proof Lantern 18, the torch and Proof Lantern 14. If any won't pick up, or picks up as something else: FAIL. Screenshot.
E. At your hip, core's place, moved out. The lead fires: `proof hip on <your character>`; you walk, run, jump and turn; then the lead fires `legends hip`. PASS: the proof lantern hangs at the right of your belt, clear of your leg (not half inside it as in test.4) and moves with you; kiln.log has `hip: legends-items-proof:proof-hip-lantern on `; `legends hip` lists `legends-items-proof:proof-hip-lantern on ` you with `(set by legends-items-proof)`, solo with `: Drawn` (the server reads `Unavailable`: it draws nothing). If it is listed and nothing shows: FAIL, written down as worn but not drawn. Screenshot from the front and the right side.
F. Back after a rejoin (needs E). You quit to the main menu and load the world again; then the lead fires `legends hip`. PASS: as soon as you are in, the lantern is at your belt with no new `proof hip` command, and `legends hip` lists it on you (`set by` or `from the character's save`).
G. It comes off. The lead fires: `proof hip off <your character>`, then `legends hip`. PASS: the lantern is gone, kiln.log has `hip: legends-items-proof off `, and `legends hip` answers `hip: 0 worn`.
H. Stand in the tent. The lead fires: `legends items give legends-items-proof:proof-tent 1 <your character>`, then `legends items show legends-items-proof:proof-tent`; you place the tent in your base, walk around it, into it, and stand under the ridge. PASS: the show line has the four colliders above; under the ridge your head stays inside the tent; its back is closed and the front open; from inside and outside the back, both sides and the roof stop you (jump at the ridge from inside). A step off the ridge your helmet can go through the slope: that is the Known Kiln limit, not a FAIL. Screenshot from outside and inside.
I. A bag inside the tent (needs H). The lead fires: `legends items give legends-items-proof:proof-bedroll 1 <your character>`; you place it inside the tent from H, along its left side, and lie on it. PASS: it places inside the tent, there is room beside it to walk to the back, and you lie along it. FAIL: say what the ghost showed. Screenshot from above.
J. Unpack a camp. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base on flat open ground, facing a way you note, and note the spot; you walk into the tent and lie on the bag; then the lead fires `legends camps`. PASS: while you place it the pack is a rolled bundle, and its outline is green on open ground; within a few seconds it turns into the tent with the bag along its left side and a walkway beside it, the campfire about 2.5 m in front of the open end, all turned the way the pack faced, with the pack's spot about the camp's middle; you walk in past the bag and lie on it; `camps: 1`, the camp `outside a base`, each piece `(stands)`, and kiln.log has a `packs: pack-up prompt on ` line and no `still can't tell`, `too steep`, `no room for piece` or `is gone` line. Screenshot.
K. A second camp is refused (needs J). The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it near the first camp. PASS: chat says `You already have a camp set up.`, the pack is back in your bag and nothing else changed.
L. Pack up with its prompt (needs J). You look at the tent and press E on "Pack up"; then the lead fires `legends camps`. PASS: the tent, the bag and the campfire go, your bag gains one Proof Camp Pack and no piece, `camps: 0`, and kiln.log has `packs: legends-items-proof:proof-pack packed up by `. If no prompt shows, kiln.log's `packs: no pack-up prompt on ` line says why: FAIL, and the lead fires `legends camps pack <your character>` to clear the camp.
M. Pack up by command. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on flat ground; then the lead fires `legends camps pack <your character>`, then `legends camps`. PASS: all three pieces go, your bag gains one Proof Camp Pack, the answer is `packs: legends-items-proof:proof-pack packed up by <your key>: 3 pieces taken up`, and `camps: 0`.
N. The game's own pick-up on what core placed. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base and look at the tent for the game's Pick up; you pick it up if it shows; the lead fires `legends camps`; then the same outside your base, with `legends items give legends-items-proof:proof-pack 1 <your character>` and `legends camps` again. PASS: the game's Pick up shows on the tent in the base and outside it, and each time picking it up gives one Proof Camp Pack, takes up the bag and the campfire, and `camps: 0`. If it doesn't show, say where: FAIL (packing up still works through L and M), and the lead fires `legends camps pack <your character>` to clear the camp.
O. No room, forced, on J's spot (needs J). The lead fires: `legends test packs fail 2`, then `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on J's spot, facing the same way; then the lead fires `legends test packs fail off`, then `legends camps`. PASS: chat says `There's no room to unpack here.`; no tent, bag or campfire stands; the pack is back in your bag; `camps: 0`; kiln.log has `packs: legends-items-proof:proof-pack not unpacked for ` with `piece 2 (proof-bedroll) would not go down` (every piece passed the real check, so the forced piece 2 is what refused).
P. No room for real. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you try to place it with its front against a wall you built; then you try it with the tent's part of the outline over a boulder or under a rock overhang; then the lead fires `legends camps`. PASS: against the wall the outline stays red and the game won't place it; over the rock either the outline stays red and it won't place (the game counts rock), or it places and chat says `There's no room to unpack here.`, nothing stands in the rock, the pack is back in your bag and kiln.log has `no room for piece` with `rock or ground in the way at ` or `the ground at `; say which one happened; `camps: 0`. A camp standing in the rock or a wall, or a `still can't tell` line, is a FAIL.
Q. Recipes that use things up. The lead fires: `legends items give legends-items-proof:proof-bedroll 1 <your character>`, then `legends items give items-test:LegendsTest_Bundle 1 <your character>`; you open hand crafting. PASS: both proof recipes are listed; each crafts one Proof Spoiled Thing and uses up the bag or the bundle.
R. Is a mod here. The lead fires: `legends links here legends-items-proof`, then `legends links here living-lanterns`. PASS: `links: legends-items-proof is here` and `links: living-lanterns is not here: Kiln hasn't loaded it`.
S. Shared values. The lead fires: `proof lit on <your character>`, then `proof weather stormy`, then `legends links <your character>`, then `proof read legends-items-proof:proof-lit <your character>`. PASS: `proof-lit yes-no player = yes`, `proof-weather word (dry, wet, stormy) world = stormy`, and `proof: legends-items-proof:proof-lit = yes`.
T. What your game reads (needs S). The lead fires in your game: `proof read legends-items-proof:proof-weather`. PASS: solo, where your game is its own world, `proof: legends-items-proof:proof-weather = stormy` (on a server a joined game reads `not there`, as test.4 found).
U. A camp in your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base; then the restart, which is what's tested: on the server the lead restarts the dedicated server and you join again; solo you quit to the desktop, start the game and load the world. Then the lead fires `legends camps`; you press E on "Pack up" on the tent; the lead fires `legends camps` again. PASS: after the restart the camp still stands, listed `in a base` with each piece `(stands)`; kiln.log has `packs: pack-up prompt on ` again; packing up gives one Proof Camp Pack and takes up every piece; the second answer is `camps: 0`.
V. A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base; then the restart as in U; then the lead fires `legends camps`. PASS: the camp is gone (the game keeps no prop outside a base, as CONTRACT.md says) and `camps: 0`.
Z. A camp on a slope. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on a gentle hillside outside your base, with the tent's end and the fire about knee height apart; the lead fires `legends camps`, then `legends camps pack <your character>`, then `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it across a steep slope, with the ends more than waist height apart. PASS: on the gentle slope the camp unpacks within a few seconds with each piece sitting on the ground under it (no end floating or sunk in), `camps: 1`, kiln.log has no `rock or ground in the way at ` line for it, and packing up gives the pack back; on the steep slope nothing stands, the pack is back in your bag, and either chat says `The ground here is too steep to unpack.` with `would stand on ground ` in kiln.log, or chat says `There's no room to unpack here.` with `the ground at corner` in kiln.log (a corner of a piece more than 0.6 m off its middle); say which. Screenshot the gentle-slope camp from the side.

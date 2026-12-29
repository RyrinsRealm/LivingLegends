# Living Legends core 1.3.0: the release build

## What it is
Core 1.3.0 itself: test.8's code, unchanged, with the release version and player texts that match what it does. The proof mod's
camp is split: the pack is the tent and bedroll, and the campfire is an item of its own. The final test runs on the zip that
gets released.

## Rules

### Core
1. The version is 1.3.0. No code in `core\` changes apart from the text in `WhatsNewNotes.cs`.
2. What's new, `core\package\README.md` and CHANGELOG.md [Unreleased] say what 1.3.0 does, in the same words where they can:
   - A camp pack unpacks into a tent with a bedroll inside. None of them promises a campfire with it. (Q1)
   - A camp outside a base is taken by the game at a restart, and its pack is back in your bag the next time you join. With a
     full bag it waits for a later join.
   - Pack up with a full bag: nothing comes up and the line under the XP says "Make room in your bag to pack up this camp."
   - Messages show on the line under your XP, not in chat. Every kind of thing in the way counts, on a server too.
   - A camp's pieces can't be broken.
   - The README keeps its Known issues.
3. CHANGELOG [Unreleased] is written for someone coming from 1.2.1: a fault only test builds had is told as how it works now,
   under Added, and no line names a test build. Every phrase the older tests ask for stays. The heading stays [Unreleased]
   until the test has passed.

### The proof mod, 0.2.0-test.17
4. `proof-pack` has two pieces: `proof-tent` at 0, 0, 0 facing 0, and `proof-bedroll` at -0.8, 0, -0.5 facing 270. Its
   `PlacingSize` is 3.4 x 3 x 4.4. So the ghost turns and leans about the tent's middle. (Q1)
5. `models\proof-pack.glb` is the tent and bag at those spots, written by `models-src\camp.py`, whose stones and logs go. Its
   cooked files are made again with `kiln cook` on an unpacked copy.
6. `proof-campfire` loses `PackPiece`: an ordinary bonfire, placed and picked up on its own. (Q2)
7. `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md`: a line for 1.3.0 and the proof's test.17. `integration\CONTRACT.md` gets
   one tip: keep a pack small and centred on its biggest piece, because the game leans the ghost with the ground under the
   crosshair; a fire is better as an item of its own.

### Older tests
8. These change with this spec; every other test stays as it is.
   - The five places that read [Unreleased] also take `[1.3.0]`, so the release step needs no test change.
   - `ProofPackShowsTheWholeCamp` and the layout test in `Core130Fix3Tests`: rule 4's numbers, no fire.
   - `ProofMarksItsPiecesAndHasALamp`: the campfire is no longer marked.
   - `GhostShowsTheFire` goes, since there is no fire in the ghost.

## Known Kiln limits
- The game leans a ghost with the surface under the crosshair. Kiln's placement block has no setting to keep it upright. The
  real pieces are set upright by core. (Q1)

## Out of scope
- Any change to how core unpacks, checks or packs up a camp.
- Living Lethargy's camp kit. Its plan changes in its own project.
- Lantern models. Core already takes a model for the hand, one for the ground and one for the hip; Living Lanterns brings them.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- ProofCampIsTheTentAndBagOnly: (rules 4 and 5) two pieces, and no fire in the model or its cooked materials
- ProofCampfireIsAnOrdinaryFire: (rule 6) no PackPiece, placed outside a base, proof test.17 or later
- PlayersReadWhatTheReleaseDoes: (rules 1 to 3) the version and the three texts

### In game
Dedicated server on a copy of the world, core 1.3.0 with legends-items-proof 0.2.0-test.17 on the server and the PC.
- Load: both logs have both loaded, Faults 0, and no `not cooked` line.

### Your steps
A. The camp on a slope. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on a grass hill outside your base; the lead fires `legends camps`. PASS: the ghost is easy to aim, the tent and bedroll stand where it showed, `camps: 1` with both `(stands)`. One screenshot.
B. The fire on its own. The lead fires: `legends items give legends-items-proof:proof-campfire 1 <your character>`; you place it in front of the tent. PASS: it goes down where you want it and burns, and `legends camps` still says `camps: 1`.
C. Hit the tent, then pack up. You swing at the tent 10 times, then press E on it and choose Pack up; the lead fires `legends camps`. PASS: the tent stands through the hits, then tent and bedroll come up, the pack is in your bag, the fire stays, `camps: 0`.
D. Too steep. No command: you try to place the pack over a drop of well over 1 m. PASS: the line under your XP says `The ground here is too steep to unpack.` or `There's no room to unpack here.`, and the pack is in your bag.
E. Over a restart. You place the camp again and log out; the lead restarts the server and you join. The lead fires: `legends camps`. PASS: the pack is back in your bag, the line under your XP says so, and `camps: 0`.

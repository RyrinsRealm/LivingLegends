# Living Legends: the test.7 fixes (core 1.3.0-test.8)

## What it is
A small fix after the test.7 round (16 pass, V not shown). A camp goes up on steeper ground: a corner of a piece may be 1 m
off that piece's ground, up from 0.75 m. Small trees that only give twigs are written down as a known issue. Core only; the
proof mod stays at 0.2.0-test.16, and the contract stays 1.5.

## Rules
1. `RoomBox.MostOff`, how far the ground at the middle or a corner of a piece's box may be above or below that piece's
   ground, goes from 0.75 m to 1 m. Exactly 1 m passes and 1.01 m refuses, rounded to 3 places as now. The refusal lines and
   what the player reads don't change. `CampPacks.Steepest` stays 1 m. (Q1)
2. Loose stones players pick up (`Pickup Material Stone ...`) keep refusing a camp. No code changes for this. (Q2)
3. Known issue, written and not fixed: some small trees only give twigs. Core takes them for bushes, so a camp can go up
   through one. It goes in README.md under a new `## Known issues` and in CHANGELOG.md [Unreleased] under `### Known issues`,
   which the Nexus text is written from. Both have the words `only give twigs`. (Q3)
4. Core goes from 1.3.0-test.7 to 1.3.0-test.8.
5. Docs: `integration\CONTRACT.md` says `more than 1 m above or below` the piece's in place of 0.75 m; the CHANGELOG
   [Unreleased] line becomes "A camp goes up on more uneven ground: up to 1 m between its pieces, and 1 m under one piece."
6. Older tests this spec changes. All of them pass before and after the build. Every other test stays as it is.
   - `Core130Fix4Tests.RoomRaysStartOnEachSamplesOwnGround`: the refused grounds 10.76 and 9.24 become 11.01 and 8.99.
   - `Core130Fix5Tests.CornersMayBeThreeQuartersOfAMetreOff` becomes `CornersMayBeAtLeastThreeQuartersOfAMetreOff`: 0.75 m
     still passes, and the refused ground is 1.01 m off.
   - `Core130Fix5Tests.DocsDescribeTheFifthFix` no longer asks CONTRACT.md for 0.75 m.
   - `DocsDescribeTheFourthFix` and `DocsDescribeTheFifthFix` also take the version 1.3.0 itself, so the release build
     needs no further change to them.

## Known Kiln limits
- Kiln has no group for plants or trees, so core goes by names. That is why the twig trees can't be told from bushes. (Q3)

## Out of scope
- Letting loose stones by, or telling twig trees from bushes.
- Any change to the proof mod, the models or the contract's number.
- A server round, and running the steps that passed on test.7 again.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- CornersMayBeAMetreOff: (rule 1) 1 m up or down counts as the piece's ground and 1.01 m doesn't
- DocsDescribeTheSixthFix: (rules 3 to 5) version, CONTRACT.md, README.md and CHANGELOG [Unreleased]

### In game
Solo on the PC, core 1.3.0-test.8 with legends-items-proof 0.2.0-test.16.
- Load: kiln.log has both loaded, Faults 0, and no `needs a newer Kiln` or `not cooked` line.

### Your steps
A. A camp on a slope. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it on a grass hill outside your base with the fire pointing downhill, its end between knee and hip lower than the pack, and send RDY at once; within a minute the lead fires `legends camps`, then `legends test camps lose 3 <your character>`. PASS: `camps: 1` with each piece `(stands)`; kiln.log's `proof-campfire ... is gone` line has a height 0.6 to 1 m off the pack's, and the pack comes back to your bag. Screenshot from the side.
B. Ground that is too steep (same pack). The lead fires: `legends camps`; you try to place it with the fire's end over a drop well over 1 m. PASS: the line under your XP says `The ground here is too steep to unpack.` or `There's no room to unpack here.`, nothing stands, the pack is in your bag, `camps: 0`, and no refusal in kiln.log names a drop of 1 m or less.

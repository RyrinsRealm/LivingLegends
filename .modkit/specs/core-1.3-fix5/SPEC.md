# Living Legends: the test.6 fixes (core 1.3.0-test.7)

## What it is
Fixes for what test.6 found with camps. A camp's tent, bag and fire survive their first hit, so core's god mode can take
hold, and every other placed thing with a model of its own is as strong as the game's furniture (Q1). Pickable twig bushes
let a camp go up, and trees and stumps stop it again (Q2). A camp goes up on ground a little more uneven (Q3). The ghost
shows a taller ring of stones with crossed logs where the fire goes (Q4). `legends test unfill` stops taking the player's
own Twigs (lead's pick).

It builds on core 1.3.0-test.6 as the test.6 spec left it (`.modkit\specs\core-cade-kit\SPEC.md`, "the test.6 spec").
Every rule there, and in the specs it stands on, holds unless a rule here names it. The test is solo only (the owner's
words: "I want the fix to be run on solo only and we will add the fix steps to A to G, M and N.").

## Rules

### Hits (Q1)

1. `PropSpec.PackPiece` and `BedSpec.PackPiece` (bool, settable at init, false by default) say the thing is a piece of a
   camp pack. A pack is registered after its pieces, and Kiln gets each piece when it is registered, so core can't read
   this from the `PackSpec` in time. `WithRecipe` copies the field on both specs. The contract stays 1.5: it isn't
   released. (Q1)
2. `ItemPipeline.ToBlock(PropSpec)` and `ToBlock(BedSpec)` set `TweakPlaced` on the block they make, with the one field
   `Destructible.maxHealth` (section `templates`, a uint16): (Q1)
   - 65,535 when `PackPiece` is true, with or without a `Model`. That is the most the field holds.
   - 50 when `PackPiece` is false and the spec has a `Model`. That is the health of the game's standing banner.
   - nothing when `PackPiece` is false and there is no `Model`: a copy of a game item keeps that item's own health.
   Core sets no health any other way. The value goes on the template Kiln makes for our block, never on a game template.
3. Core's god mode (the test.6 spec's rule 11) stays as it is, once a second and with the same log lines. Kiln refuses it on
   a piece that has no health yet, and a piece gets health at its first hit. So `could not be made unbreakable` is expected
   once for each piece before its first hit, and `can't be broken now` within about a second after it. Core still
   doesn't listen to hits. (Q1)
4. Registering a pack that names a piece without `PackPiece` still works. For each such piece core logs once
   `items: <mod>:<piece> is a piece of <pack> but isn't marked PackPiece, so hits can break it`. (Q1; the log line is the
   lead's pick to approve, so a forgotten field shows up)
5. The proof sets `PackPiece = true` on proof-tent, proof-bedroll and proof-campfire, and not on proof-pack. It gets one new
   prop for step W, `proof-lamp` ("Proof Lamp"): the model `models/proof-lantern-ground.glb` it already ships and cooks, the
   icon `icons/proof-lantern.png`, the banner as `LooksLike`, `OutsideBase = true`, no `PackPiece` and no recipe. (Q1; the
   lamp is the lead's pick to approve, because no proof item fitted)

### Plants and trees (Q2)

6. `RoomBox.IsScatter(string templateName, string displayName)` keeps its name and becomes the plant rule. It is true, and
   the thing is not in the way, when at least one of the two names is a plant and neither is a tree. Each name is split into
   words at `_`, at spaces and inside CamelCase, ignoring case. (Q2)
   - The words "Tall Trees" together are a region's name and are dropped first.
   - A tree is a name with a word that ends in tree, trees, palm, pine, mangrove, stump, trunk or cactus, or that starts
     with bamboo, banana or yucca. "Treefern" ends in fern, so it is no tree. This wins over every plant word.
   - A plant is a name whose first word is Scatter and that has a word ending in fern, grass, bush, flower, plant, berry,
     berries, mushroom or mushrooms, or that has one of these words: artichoke, bean, cabbage, pomegranate, thyme, wolfsbane,
     gentian, hazelnut, beets, chamomille, flax, indigo, nettle, saffron, aloe, corn, tomato, pepper, rooibos, sage,
     sugarcane, pumpkin, lycopodium, reed, cattails, papyrus, gunnera, algae, taro, ginger, rice, shiitake, stjohnswort,
     lily, daylily, claw, coffee. "Grassland" is not grass, because it doesn't end in it.
   - A twig bush is a plant too: a name starting `LootPickup_Material_Wood_Bush` (which covers `BushLeafless`), or as
     players read it `Pickup Material Wood Bush`, that also has the word Twigs. Other pickups are not.
   - A name that is neither is in the way. A refusal is safe; going up through a tree is not.
   Of the game's 649 `Scatter_` templates, 339 are plants, 297 are trees or tree-sized plants, and 13 are neither (the
   effects such as `Scatter_VFX_Butterflies`, the feather duster worm and one unused base).
7. The bush stays where it is, and can still be picked. Nothing about picking it changes. (Q2)

### Uneven ground (Q3)

8. `CampPacks.Steepest`, how far a piece's ground may be above or below the pack's, goes from 0.6 m to 1 m.
   `RoomBox.MostOff`, how far the ground at the middle or a corner of a piece's box may be from that piece's ground, goes
   from 0.6 m to 0.75 m. Exactly at the limit passes and 0.01 m over refuses, both rounded to 3 places as now. The refusal
   lines keep their words. (Q3)

### The fire in the ghost (Q4)

9. `models-src\camp.py` makes the stand-in for the fire in `models\proof-pack.glb` again, as our own model and never the
   game's: (Q4)
   - the mesh `proof-pack-fire-ring`: eight stones as now, 0.3 to 0.5 m high, with normals pointing outwards;
   - a new mesh `proof-pack-fire-logs`: crossed logs that lean together, 1.8 to 2.2 m high and 0.4 to 1.2 m wide;
   - both round x 0, z 3 (the campfire piece's spot), standing on y 0, in double-sided materials.
   The whole model stays inside the bounds the test.6 test holds (2.7 to 2.9 m high, front edge at z 3.4 to 3.8, 3.1 to
   3.3 m wide). It is cooked again, so `blocks\proof-pack.materials.json` marks those materials double-sided. The
   tent and the bag in the ghost don't change.

### Unfill (lead's pick)

10. `legends test unfill` takes back only what `legends test fill` put in. This changes only the two test commands. The
    owner wasn't asked about it: it is the lead's pick.
    - `LegendState.FilledTwigs` (class `FilledTwigs`, saved with the world as `PacksOwed` is, so it lasts over a restart)
      keeps two numbers per player key: the Twigs they had when fill first ran, and how many fill has put in since.
      `Add(string playerKey, int had, int put)` keeps the first `had` and adds up `put`. `ToTakeBack(string playerKey, int
      now)` answers null with no count for that player, otherwise `now` minus `had`, at least 0 and at most `put`.
      `Forget(string playerKey)` drops both numbers.
    - Fill reads the bag's Twigs before its first give and calls `Add` once, with the number of gives that worked.
    - Unfill takes `ToTakeBack` Twigs, and calls `Forget` once they are taken. It answers and logs as now,
      `test: took back <n> Twigs from <player>`, or `test: <player> has no Twigs to take back` when the number is 0.
    - If the count is lost (the world's save was put back to before the fill, say) or fill never ran, unfill takes nothing
      and answers and logs `test: core has no count of Twigs put in <player>'s bag, so it took none`. The Twigs are then
      taken out by hand.
    - Unfill's description says it takes back what fill put in and leaves the player's own, and keeps the usage text.

### Numbers, docs and older tests

11. Core goes from 1.3.0-test.6 to 1.3.0-test.7, and legends-items-proof from 0.2.0-test.15 to 0.2.0-test.16. The proof now
    needs `living-legends >=1.3.0-test.7`, because it sets `PackPiece`. (Q1, Q4)
12. Docs the build changes: (Q1 to Q4)
    - `integration\CONTRACT.md` (still 1.5): `PackPiece` with what 65,535 and 50 mean and that the first hit lands before god
      mode does; `more than 1 m above or below the pack's spot` and `more than 0.75 m above or below` in place of the two
      0.6 m limits; and the plant rule, with `Trees and stumps` in the way.
    - `integration\api-surface.json`, made again (it gains `PackPiece` on both specs).
    - `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md`: a line starting `1.3.0-test.7 fixes test.6`, the new log line of rule
      4, and the fill and unfill rows as rule 10 has them.
    - CHANGELOG.md [Unreleased], from the plan below.
    - `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md`: the findings under Known Kiln limits, in the rows on breaking a placed
      thing, god mode on a placed prop, and telling a plant from a rock.
13. Older tests this spec changes. All three pass before and after the build. Every other test passes unchanged.
    - `Core130Fix3Tests.UnpackSetsEachPieceOnItsOwnGround` (Q3, the owner's OK): the refused grounds go from 0.61 m above and
      0.75 m below to 1.01 m above and 1.25 m below, each with its log text. Its 0.6 m camp still has to go up.
    - `Core130Fix4Tests.RoomRaysStartOnEachSamplesOwnGround` (Q3, the owner's OK): `Assert.Null(Ray(10, 10.61, 12.8))` and
      `Assert.Null(Ray(10, 9.39, 12.8))` become 10.76 and 9.24.
    - `Core130CampFixTests.DocsDescribeTheCampFix` (not covered by the owner's OK so far): it holds the proof at exactly
      0.2.0-test.15. Q4 changes the proof's model and Q1 its specs, so the proof needs a new version. The line becomes
      "0.2.0-test.15 or later". Nothing else in it changes.

### CHANGELOG [Unreleased] plan (the build writes these)
- Fixed: "A camp's tent, bag and fire now survive their first hit. In test.6 one swing still knocked the tent down." In the
  build's text the words "first hit" stay.
- Fixed: "Furniture a Living mod adds with a model of its own is as strong as the game's. It used to break at one hit."
- Fixed: "A twig bush no longer stops a camp from unpacking."
- Fixed: "Trees and stumps stop a camp again, so a tent can't go up through one."
- Changed: "A camp goes up on more uneven ground: up to 1 m between its pieces, and 0.75 m under one piece."
- For mod makers: "Mark each piece of a camp pack with `PackPiece`, so hits can't break it. `legends test unfill` takes back
  only the Twigs `legends test fill` put in."

## Known Kiln limits
Kiln 0.2.0-dev.33.40, SDK 0.2.0-dev.33.34, game build 1326332. "Checked offline" means Kiln's own code answered outside a
game.
- **A prop with its own model starts with 1 health.** Kiln starts it from the clay vase, whose template is
  `Prop_Destructible_Deco_Jar_01_A_Aztec` with `Destructible.maxHealth` 1. Seen in test.6's kiln.log: one torch swing broke the
  tent.
- **A placed thing has no health until its first hit.** The game adds `Health` from `Destructible` when that hit lands, so
  `Combat.SetInvulnerable` refuses it before then. Seen in test.6: it was refused for all three pieces for 34 seconds, and
  took hold on the bag 10 ms after the swing that broke the tent.
  Core can't stop the first hit, only leave the piece standing after it.
- **`TweakPlaced` on `Destructible.maxHealth` is untried in a game.** It is documented for props, beds have it too, and the
  field is in Kiln's catalog as a uint16. Checked offline: for a prop with its own model, a bed with its own model and a copy
  of the bonfire, Kiln's block compiler puts the value on the block's own new template and leaves the game's as the base it
  copies. Whether the game then uses it is what steps I, J, K and W show.
- **God mode on a prop is seen only just after a hit** (test.6, on the bag). Whether it lasts, and whether Pack up and the
  game's Pick up still work on a piece held in it, is still open: steps I and J. Until it takes hold, about a second after the first hit,
  hits count against the 65,535.
- **Why the ring of stones wasn't seen is not proven.** The normals point inwards, the material is one-sided and the stones are
  only 0.12 m high. Any of them, or tall grass, could be the cause. Rule 9 fixes all of them, and step H is the proof.
- **Kiln has no group for plants or trees.** Core goes by names. A new game update can bring a name the rule doesn't know, and
  that thing then blocks a camp.
- **Twigs all look the same to Kiln.** Ones the player picks up between fill and unfill can't be told from fill's. Unfill still
  leaves at least as many as they had before fill, if they have that many.
- **A camp outside a base doesn't last when a solo world is left**, also not through the main menu, because the world ends with
  it. That is why step K is in a base.

## Out of scope
- A server round. This test is solo only.
- Steps L, O, P and Q of the test.6 spec: they passed and aren't run again.
- Taking a bush away when a camp goes up, and clearing trees for one.
- Making furniture other than camp pieces unbreakable, or choosing a strength per thing.
- Listening to hits (`EntityHurtEvent`), and any native plugin.
- The game's real fire in the ghost, or a stand-in as big as it.
- Living Lethargy's real camp kit. It marks its pieces with `PackPiece` in its own spec.
- Any other change to the tent and bag models.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- PackPiecesGetTheMostHealth: (rules 1 and 2) a prop or bed marked PackPiece gets 65,535, with or without its own model, also when its recipe is rewritten for a held light
- OtherPlacedThingsGetFurnitureStrength: (rule 2) a prop or bed with its own model gets 50, and a copy of a game thing gets no value
- PackSaysWhichPieceIsntMarked: (rule 4) a pack with an unmarked piece registers and logs that piece only
- ProofMarksItsPiecesAndHasALamp: (rule 5) the proof marks its three pieces and not the pack, and has proof-lamp with a model and no mark
- TwigBushesAndPlantsLetACampUp: (rule 6) real twig bush, fern, flower and crop names pass by template name, by the name players read, and by both
- TreesAndUnknownThingsBlockACamp: (rule 6) real tree, stump, palm, mangrove, pine, bamboo and cactus names, a rock, other pickups and an unknown Scatter name block, each of the same ways
- PiecesMayStandAMetreOffThePack: (rule 8) 1 m up or down unpacks and 1.01 m refuses with its log line
- CornersMayBeThreeQuartersOfAMetreOff: (rule 8) 0.75 m up or down counts as the piece's ground and 0.76 m doesn't
- GhostShowsTheFire: (rule 9) in the model's own geometry the ring and logs stand round z 3 at their heights, face outwards and are double-sided, also as cooked
- UnfillTakesOnlyWhatFillPutIn: (rule 10) the count never goes below what the player had, adds up over two fills, survives being saved, and is null when there is none; both commands use it
- DocsDescribeTheFifthFix: (rules 11 and 12) versions, dependency, CONTRACT.md, api-surface.json, KILN-COMMANDS.md and CHANGELOG [Unreleased]

### In game
One round, solo on the PC, with core 1.3.0-test.7 and legends-items-proof 0.2.0-test.16 and `legends test items on` set. The lead backs up the world first.
- Load check, before the owner is called: kiln.log has living-legends 1.3.0-test.7 and legends-items-proof 0.2.0-test.16 loaded, Faults 0, no `refused`, `not registered 0x`, `not cooked` or `needs a newer Kiln` line for either, and no `isn't marked PackPiece` line.
- `legends contract` answers and logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends camps` answers `camps: <n>` with no `owed:` line on a world where nobody is owed.
- `legends test unfill <your character>` before any fill logs `test: core has no count of Twigs put in <your character>'s bag, so it took none`.
- `legends items show legends-items-proof:proof-lamp` answers `prop 0x<id> registered` with `model models/proof-lantern-ground.glb`.

### Your steps
A to G, H to K, M and N keep their letters from test.6. T to W are new. "The line under your XP" is the game's line under the +XP line, where it shows skill points and pickups. "The restart" means you quit to the desktop, start the game and load the world.
A. What core has. The lead fires: `legends contract`, then `legends camps`. PASS: the contract line above, and the camps answer has no `owed:` line.
B. Pack up with a full bag. The lead fires: `legends items give Material_T1_Twigs 5 <your character>`, so you have Twigs of your own, and `legends items give legends-items-proof:proof-pack 1 <your character>`; you count all the Twigs in your bag; with no other Proof Camp Pack in your bag (put any in a chest, so a give can't stack onto one), you place it outside your base on flat open ground; the lead fires `legends test fill <your character>`; you press E on "Pack up" on the tent; the lead fires `legends camps`. PASS: the line under your XP says `Make room in your bag to pack up this camp.`; the tent, the bag and the campfire still stand; your bag gained no Proof Camp Pack; `camps: 1` with each piece `(stands)`; kiln.log has `not packed up for ` with `their bag is full`. Screenshot.
C. The same by command (needs B). The lead fires: `legends camps pack <your character>`, then `legends camps`. PASS: the reply is `Make room in your bag to pack up this camp.`, every piece still stands and `camps: 1`.
D. With room again (needs B). The lead fires: `legends test unfill <your character>`; you count your Twigs; you press E on "Pack up"; the lead fires `legends camps`. PASS: you have exactly the Twigs you counted in B; all three pieces go, your bag gains one Proof Camp Pack, `camps: 0`, and kiln.log has `test: took back ` and `packed up by ` with `3 pieces taken up`.
E. A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you put every other Proof Camp Pack in a chest and place this one outside your base on flat open ground; then the restart; then the lead fires `legends camps`. PASS: the camp is gone; once you're in the world your bag has one Proof Camp Pack and the line under your XP says `Your Proof Camp Pack is back in your bag.`; `camps: 0` with no `owed:` line; kiln.log has `owed to ` with `its camp outside a base is gone after the restart`, then `given back to ` with `owed since a restart`.
F. A restart with a full bag. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag, you count your Twigs and place the pack outside your base on flat open ground; the lead fires `legends test fill <your character>`; then the restart; then the lead fires `legends camps`. PASS: no pack in your bag; the line under your XP says `Make room in your bag to pack up this camp.`; the answer has `owed: legends-items-proof:proof-pack to ` and your key; kiln.log has `waits: their bag is full`.
G. The next join gives it (needs F). The lead fires: `legends test unfill <your character>`; you count your Twigs, quit to the main menu and load the world; the lead fires `legends camps`. PASS: after the restart unfill still took back only its own, so you have exactly the Twigs you counted in F; your bag has one Proof Camp Pack, the line under your XP says `Your Proof Camp Pack is back in your bag.`, and the answer has no `owed:` line.
H. The fire in the ghost. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you take the pack to place it outside your base on flat open ground, turn it a full circle slowly before placing, then place it; the lead fires `legends camps`. PASS: the ghost shows the tent with the bag inside, and in front of it a ring of stones with crossed logs about as tall as you, seen from every side while it turns; once placed the campfire stands where the logs were, and `camps: 1`. FAIL: say what was missing and from which side. Screenshot while placing and after.
I. Hits outside a base (needs H). The lead fires: `legends items give Tool_Torch01 1 <your character>`; you hit the tent once with the torch and wait two seconds, then do the same to the bag and the campfire; then you hit each five times with the torch and five times with a weapon of your own; the lead fires `legends camps`; then you press E on "Pack up". PASS: nothing breaks, falls or disappears; `camps: 1` with each piece `(stands)`; kiln.log has `can't be broken now` for proof-tent, proof-bedroll and proof-campfire after their first hits (`could not be made unbreakable` before a piece's first hit is expected); Pack up still packs it up and your bag gains one Proof Camp Pack. A piece that breaks is a FAIL: say which, with what and at which hit. Screenshot after the hits.
J. Hits in your base. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base and hit the tent, bag and campfire five times each with the torch and then with your weapon; the lead fires `legends camps`; then you hold E on the game's own Pick up on the tent; the lead fires `legends camps` again. PASS: nothing breaks; the first answer is `camps: 1` with each piece `(stands)`; the game's Pick up gives one Proof Camp Pack and takes up the bag and campfire, and the second answer is `camps: 0`. Screenshot after the hits.
K. Still unbreakable after it loads again. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base (outside one, a solo world doesn't keep it) and hit the tent once; you quit to the main menu and load the world, and walk back to the camp; the lead fires `legends camps`; you hit the tent five times with your weapon; the lead fires `legends camps`, then `legends camps pack <your character>`. PASS: the camp still stands after loading and after the hits, each piece `(stands)`; kiln.log has `can't be broken now` for proof-tent again after loading; the pack goes back in your bag.
M. A lost piece with a full bag, owed once. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; with no other Proof Camp Pack in your bag, you place it outside your base and stand by it; the lead fires `legends test fill <your character>`, then `legends test camps lose 3 <your character>`, then after about 5 s `legends camps`, then `legends test unfill <your character>`; then the restart; then the lead fires `legends camps`. PASS: the bag and tent go; the line under your XP says `Your camp lost its Proof Campfire, so it was packed up for you.`, then `Make room in your bag to pack up this camp.`, then `Your Proof Camp Pack comes back the next time you join.`; the first answer has one `owed: legends-items-proof:proof-pack to ` line; after the restart your bag has exactly one Proof Camp Pack, `Your Proof Camp Pack is back in your bag.` shows once, and the last answer has no `owed:` line; kiln.log has `its camp lost its proof-campfire and their bag is full` and no `its camp outside a base is gone after the restart` line for it.
N. The game's Pick up and core's Pack up. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it inside your base and hold E on the game's Pick up on the tent; the lead fires `legends camps`; then `legends items give legends-items-proof:proof-pack 1 <your character>` and you place it outside your base and tap E on core's "Pack up"; the lead fires `legends camps`. PASS: in the base the game's Pick up shows and gives one Proof Camp Pack, with the bag and campfire taken up, and `camps: 0`; outside the base core's Pack up (a tap) does the same and `camps: 0`. Outside a base only core's prompt showing is expected, not a FAIL.
T. A twig bush. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base with a bush you can pick twigs from inside the tent's outline, on flat ground with no tree or rock; the lead fires `legends camps`, then `legends camps pack <your character>`. PASS: the camp goes up, the bush stays and may poke through the tent, `camps: 1`, and kiln.log has no `Twigs` line with `is in the way`; packing up gives the pack back. Screenshot.
U. A tree and a stump. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base with a tree's trunk inside the tent's outline, then once more with a tree stump inside it; the lead fires `legends camps`. PASS: both times the line under your XP says `There's no room to unpack here.`, nothing stands in the tree or stump and the pack is back in your bag; `camps: 0`; kiln.log has `no room for piece` with ` is in the way` naming the tree or stump. If the outline is red and the game won't place it, say so and try another tree. A camp standing through a tree is a FAIL.
V. Uneven ground. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base with the tent on nearly flat ground and the fire's end between knee and hip height (0.6 to 1 m) higher or lower; the lead fires `legends camps`, then `legends camps pack <your character>`; then you place it again where the fire's end is well over 1 m higher or lower. PASS: the first camp goes up with each piece on its own ground, and `camps: 1`; the second is refused with `The ground here is too steep to unpack.` and the pack is back in your bag; no refusal in kiln.log names a piece's ground 1 m or less off the pack's, or a corner's 0.75 m or less off its piece's. Screenshot of the first camp from the side.
W. Something placed that is no camp piece. The lead fires: `legends items give legends-items-proof:proof-lamp 1 <your character>`, then `legends items give Prop_Decoration_Ancients_Banner_Standing_01 1 <your character>`, then `legends items give Tool_Torch01 1 <your character>`; you place both in your base and hit each with the torch until it breaks, counting the hits. PASS: the lamp doesn't break at the first hit, does break in the end, and takes about as many hits as the banner.

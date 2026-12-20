# Interview: Living Legends Core 1.2.0 Beds, props and models

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-20 01:05 -05:00 · asked
question: Should every bed still be a spawn point that skips the night, or should a mod choose per bed?
suggested: Per bed; left out, both stay on as in 1.1. Lethargy turns SkipsNight off on its bedroll
option: Per bed, both off when left out
option: Only SkipsNight gets a switch; every bed stays a spawn point
why: Add-only means a 1.1 bed must behave the same, and Lethargy wants its bedroll to save your spawn without fast-forwarding the night.
plan: Q1

### Q1 · 2026-12-20 01:22 -05:00 · answered
answer: Per bed; left out, both stay on as in 1.1. Lethargy turns SkipsNight off on its bedroll
by: Owner

### Q2 · 2026-12-20 01:22 -05:00 · asked
question: How should a mod give a bed or a prop its own comfort and warmth?
suggested: One ComfortSpec for beds and props: Category, Amount 0-10, Range 1-30 m (default 5), Warmth 0-10 (default 1); null keeps the look comfort; core refuses out-of-range values
option: Same shape, only Kiln floors, no upper caps
option: Amount only
why: Bedroll, tent and campfire each need their own category to count toward Rested; caps stop a typo flooding a base.
kiln-limit: yes
plan: Q2

### Q2 · 2026-12-20 18:42 -05:00 · answered
answer: One ComfortSpec for beds and props: Category, Amount 0-10, Range 1-30 m (default 5), Warmth 0-10 (default 1); null keeps the look comfort; core refuses out-of-range values. Held until it passes a 1.2.0 in-game test step. Each mod picks its own numbers in its own spec.
by: Owner

### Q3 · 2026-12-20 18:42 -05:00 · asked
question: What is a prop (the tent, the campfire) in core API?
suggested: A new PropSpec beside BedSpec: Name (lower-case-hyphen, no GUID), LooksLike, DisplayName, Description, Comfort, plus look and recipe fields; listed as kind prop; BedSpec gains Description
option: Props get a GUID the mod writes, like items
option: No prop type: tent and campfire are beds or plain items
why: Lethargy can only use what core API lists, and the tent and campfire are placed things that are not beds.
kiln-limit: yes
plan: Q3

### Q3 · 2026-12-20 18:44 -05:00 · answered
answer: A new PropSpec beside BedSpec: Name (lower-case-hyphen, no GUID), LooksLike, DisplayName, Description, Comfort, plus look and recipe fields; listed as kind prop; BedSpec gains Description. Held until it passes a 1.2.0 in-game test step.
by: Owner

### Q4 · 2026-12-20 18:44 -05:00 · asked
question: How does a player craft a bed or a prop?
suggested: BedSpec and PropSpec get Recipe (Station hand or 0x workshop, Inputs); core hands it to Kiln as the block recipe; listed whenever the mod is installed, since a switch cannot hold a block recipe back
option: Hold for a proof build: a RecipeSpec whose output is the bed or prop item, so it waits for the mod switch
option: No recipes in 1.2: only legends items give
why: The kit must be craftable, and the series rule says every system starts off, which a block recipe cannot do on its own.
plan: Q4

### Q4 · 2026-12-20 18:44 -05:00 · answered
answer: BedSpec and PropSpec get Recipe (Station hand or 0x workshop, Inputs); core hands it to Kiln as the block recipe; listed whenever the mod is installed, since a switch cannot hold a block recipe back (noted as a known Kiln limit and an exception to starts-off for the recipe only)
by: Owner

### Q5 · 2026-12-20 18:44 -05:00 · asked
question: How does a bed or prop get our own model?
suggested: BedSpec and PropSpec get Model: a glTF path in the add-on folder, cooked by the launcher from the add-on assets/cook.json; LooksLike stays required as starter and fallback; core refuses a path that is not .glb/.gltf under the mod folder
option: Model takes only a GUID the add-on assets/assets.json serves
option: Limit 1.2 to game looks; own models in a later core
why: The probe proved our own models only from its own blocks file; core defines blocks in code for another mod, which Kiln cooks differently.
kiln-limit: yes
plan: Q5

### Q5 · 2026-12-20 18:44 -05:00 · answered
answer: BedSpec and PropSpec get Model: a glTF path in the add-on folder, cooked by the launcher from the add-on assets/cook.json; LooksLike stays required as starter and fallback; core refuses a path that is not .glb/.gltf under the mod folder. Held until it passes a 1.2.0 in-game test step.
by: Owner

### Q6 · 2026-12-20 18:44 -05:00 · asked
question: Should a bed or prop with its own model need its own picture?
suggested: Yes: BedSpec and PropSpec get Icon (PNG in the add-on folder or item:<name>); required when Model is set, optional otherwise (null: the look picture)
option: Optional always; a missing picture shows the look
why: Probe step D showed a game vase in the bag for our own cube.
kiln-limit: yes
plan: Q6

### Q6 · 2026-12-20 18:45 -05:00 · answered
answer: Yes: BedSpec and PropSpec get Icon (PNG in the add-on folder or item:<name>); required when Model is set, optional otherwise (null: the look picture). Held until it passes a 1.2.0 in-game test step.
by: Owner

### picks · 2026-12-20 18:45 -05:00
The owner said to use the lead's picks for the rest.

### Q7 · 2026-12-20 18:45 -05:00 · asked
question: How does a mod say where the player lies on a bed?
suggested: BedSpec gets Lies: X, Y, Z (-4 to 4 m from the bed origin) and Facing (0 to 360 degrees); null keeps the look spot; required when Model is set. Held for a 1.2.0 test step.
option: Optional always; warn when Model and no Lies
why: Probe step F: the player floated a metre above the bedroll.
kiln-limit: yes
plan: Q7

### Q7 · 2026-12-20 18:45 -05:00 · answered
answer: BedSpec gets Lies: X, Y, Z (-4 to 4 m from the bed origin) and Facing (0 to 360 degrees); null keeps the look spot; required when Model is set. Held for a 1.2.0 test step.
by: picks

### Q8 · 2026-12-20 18:45 -05:00 · asked
question: Should the campfire be a cooking station, or a prop with warmth and comfort?
suggested: A plain prop in 1.2 with comfort and warmth; cooking (Fireplace station) and our own light effect wait for a later core
option: Hold for a proof build: StationSpec Fireplace
option: Hold for a proof build: Light field on props
why: A station is a much bigger API and Kiln station and light paths are the least proven in a game.
kiln-limit: yes
plan: Q8

### Q8 · 2026-12-20 18:45 -05:00 · answered
answer: A plain prop in 1.2 with comfort and warmth; cooking (Fireplace station) and our own light effect wait for a later core
by: picks

### Q9 · 2026-12-20 18:45 -05:00 · asked
question: Props outside a base vanish at restart and a turned-off mod loses placed things. What does 1.2 do?
suggested: BedSpec and PropSpec get OutsideBase (bool?, null: the look rule), held for a 1.2.0 test step; CONTRACT.md, template and CHANGELOG state both losses plainly; keeping a camp over restart is the add-on job
option: No placement field in 1.2
option: Core re-places outside-base props for every mod
why: The kit is for camping away from home, and players must never lose things without being told.
kiln-limit: yes
plan: Q9

### Q9 · 2026-12-20 18:45 -05:00 · answered
answer: BedSpec and PropSpec get OutsideBase (bool?, null: the look rule), held for a 1.2.0 test step; CONTRACT.md, template and CHANGELOG state both losses plainly; keeping a camp over restart is the add-on job
by: picks

### Q10 · 2026-12-20 18:45 -05:00 · asked
question: What proves the new fields in the game?
suggested: legends-items-proof goes to 0.2.0-test.1 with proof-bedroll (probe glb, own PNG, Lies, SkipsNight off, bed comfort, hand recipe), proof-tent and proof-campfire (props with comfort, campfire warmth, hand recipes); 1.1 proof-bed unchanged; core stand-in stays items only
option: Lethargy 1.1 real kit as first user
option: Move new beds and props into core stand-in
why: Steps need placeables from a second mod folder, and the proof mod already passed the 1.1 checks.
plan: Q10

### Q10 · 2026-12-20 18:45 -05:00 · answered
answer: legends-items-proof goes to 0.2.0-test.1 with proof-bedroll (probe glb, own PNG, Lies, SkipsNight off, bed comfort, hand recipe), proof-tent and proof-campfire (props with comfort, campfire warmth, hand recipes); 1.1 proof-bed unchanged; core stand-in stays items only
by: picks

### Q11 · 2026-12-20 18:45 -05:00 · asked
question: Your own tent and backpack models: in 1.2 or wait for Lethargy 1.1?
suggested: Wait: core 1.2 ships only the model slot, proven with the probe bedroll; the tent model goes into Lethargy 1.1 spec; the backpack is worn, not placed, so not core 1.2
option: Tent model in this round as the proof tent
option: Both models in this round
why: An uncooked new model can fail on its own and should not hold core release.
plan: Q11

### Q11 · 2026-12-20 18:45 -05:00 · answered
answer: Wait: core 1.2 ships only the model slot, proven with the probe bedroll; the tent model goes into Lethargy 1.1 spec; the backpack is worn, not placed, so not core 1.2
by: picks

### Q12 · 2026-12-20 18:45 -05:00 · asked
question: What should the console show for beds and props?
suggested: legends items lists props as kind prop; legends items give gives beds and props; new legends items show <mod>:<name> answers and logs every field handed to Kiln; legends contract answers contract 1.4, items yes, props yes; Legends.Has(props) true
option: No new command: registration log line names the fields
why: Each test step is checked by a kiln.log line and most fields cannot be seen on screen.
plan: Q12

### Q12 · 2026-12-20 18:45 -05:00 · answered
answer: legends items lists props as kind prop; legends items give gives beds and props; new legends items show <mod>:<name> answers and logs every field handed to Kiln; legends contract answers contract 1.4, items yes, props yes; Legends.Has(props) true
by: picks

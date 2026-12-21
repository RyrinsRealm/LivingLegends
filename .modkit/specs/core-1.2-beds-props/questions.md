# Question plan: Living Legends core 1.2.0 beds, props and models

Thread core-1.2-beds-props. Written by the spec interviewer, 2026-12-20. Ask in this order.
Asked for (Marshall, 2026-12-20): core 1.2.0, contract 1.4, add-only, settling all of Living Lethargy 1.1's bed and prop asks for its camping kit (bedroll, tent, campfire): a per-bed spawn point and night skip, comfort and warmth on beds and props, a prop type for the tent and campfire, and our own models (the camp model probe proved them in game).
Kiln docs checked (local copy Kiln 0.2.0-dev.33.4, mod API 0.2.62; the game runs 0.2.0-dev.33.19): `_toolchain\docs\repo-docs\modding\world-blocks.md` ("Props and stations" lines 12-160: PropBlock fields, Visual.Like/Model/Icon, a glTF in code needs an `assets/cook.json` model step, Comfort, Light, Recipe, Placement, "Not proven with a client"; "Furniture and interactions" 194-298: BedBlock `Lies`/`SpawnPoint`/`SkipsNight`, SpotBlock, "with Visual.Model the kind's starter keeps its collision and spot, so say Sits or Lies"; "Saves" 290: a placed prop outside a base is not kept); `references\api-index\Blocks-world-1.md` 119-122 (BedBlock), 218-225 (ComfortBlock, ComfortCategory), `Blocks-world-2.md` 24-62 (PlacementBlock, PropBlock), 135-137 (SpotBlock), 221 (StationKind.Fireplace), `Blocks-items-2.md` 92-112 (RecipeBlock, StationRef), 186-193 (VisualBlock: `Icon` is `item:<name>` or a PNG in the mod's folder, `Model` is `item:<name>` or a GUID the mod's `assets/assets.json` serves); `repo-docs\modding\schemas\kiln-blocks.md` 615-623 (comfort: amount min 0, range default 5 m, warmth default 1, min 0); `repo-docs\modding\cooking.md` (cooked on each PC by the launcher, into the mod's own `assets/cooked`); `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` rows 110 (Icebox `visual.vfx` showed about 2 s), 136, 140, 142, 279-283.
Code and results read: core\Items.cs and core\ItemsInGame.cs (`SendBed` hard-sets `SpawnPoint = true, SkipsNight = true`; BedSpec is Name, LooksLike, DisplayName only; beds have no recipe, only `legends items give`), integration\CONTRACT.md and api-surface.json (contract 1.3), CHANGELOG.md, the core-1.1-items SPEC.md, interview.md and questions.md, the core-1.1-fix questions.md and interview.md (stand-in registers at the next start from a saved test switch), LivingLegends\.modkit\tests\1.1.0-test.1\RESULTS.md (bed through core places, sleeps, survives reload and is named `legends-items-proof.proof-bed`; add-on PNG through core shows; J/K: a turned-off mod's placed bed and chest stacks are lost), CampModelProbe (CampModelProbeMod.cs, blocks\probe.json, models\, assets\cooked, RESULTS.md of 0.1.0-test.2: own glb draws on a prop and a bed, the bed sleeps and is a spawn point, survives reload; D: the icon stays the base item's; F: the player lies about 1 m above and across the roll), LivingLethargy\LivingLethargy-KILN-READINESS.md section 2 and NEXT.md item 7. LEGENDS-CORE-KILN-READINESS.md under /mnt/project-files was not reachable; skipped.
Standing answers: living-lethargy-1-1 (the kit goes through core, Lethargy never registers with Kiln itself; ask Marshall where his tent and backpack model files are), legends-item-pipeline (never promise "never lost" for chests or placed things; a Kiln ask needs Marshall's OK on a card), larder-1-3-1-core-tandem (released GUIDs never change; this spec touches no item GUID), living-intensity-per-mod (not touched).
Settled and not asked: version 1.2.0 (test builds 1.2.0-test.N), contract 1.4, add-only on top of 1.1's contract 1.3, so mods built for 1.0 to 1.3 load unchanged and a mod using the new fields checks `Legends.Supports("1.4", Id)` and depends on `living-legends >=1.2.0` (lead); this branch rebases on core-1.1-fix (1.1.0-test.2) before it merges; core keeps defining every block in the add-on's OnLoad, so Kiln keeps naming it after the add-on (1.1 test J); blocks have no GUIDs, their id comes from the mod id and the name, so a released bed or prop name never changes; Lethargy's own kit code is its own thread; offline tests first.

## Q1
question: Should every bed still be a spawn point that sleeps the night through, or should a mod choose per bed?
suggested: Per bed: BedSpec gets `SpawnPoint` and `SkipsNight` (each `bool?`). Left out, each is true, as in 1.1, so the proof bed and any 1.1 bed keep working unchanged. Lethargy sets `SkipsNight = false` on its bedroll
option: Per bed, and both start off when left out (a 1.1 bed would stop being a spawn point and stop skipping the night)
option: Only SkipsNight gets a switch; every bed stays a spawn point
why: Add-only means a 1.1 bed must behave the same, and Lethargy wants its bedroll to save your spawn without fast-forwarding the night for everyone.
kiln-limit: no (checked: world-blocks.md "Beds", the game's beds are no spawn point and skip no night, and both flags are Kiln's, on the server; SpawnPoint proven in game by the camp probe step H and SkipsNight by core 1.1.0-test.1 step G, Kiln 33.19)
standing: none

## Q2
question: How should a mod give a bed or a prop its own comfort and warmth?
suggested: One `ComfortSpec` shared by beds and props: `Category` (one of Kiln's 17 comfort categories by name: hearth, bed, chair, table, bench, throne, bathtub, sink, toilet, shower, carpet, illumination, flame, trophy, stool, kitchen, wellness), `Amount` (whole, 0 to 10), `Range` (metres, 1 to 30, default 5) and `Warmth` (whole, 0 to 10, default 1). BedSpec and PropSpec take `Comfort` (null: the look's own comfort, as a 1.1 bed has today). Core refuses anything outside those bounds with the field's name, before Kiln is asked
option: The same shape, with only Kiln's own floors (Amount and Warmth at least 0, Range above 0) and no upper caps
option: Amount only (category from the look); no range or warmth
why: Lethargy's bedroll, tent and campfire each need a different category to all count toward Rested, and the caps keep one typo from flooding a base with comfort.
kiln-limit: yes (checked: world-blocks.md "Comfort", `Comfort` gives the placed thing the game's comfort and a Comfort row on the item's tooltip, and only the best of a category counts near a player; kiln-blocks.md comfort schema, amount min 0, range default 5, warmth default 1 min 0; proven only in Kiln's lab on a server with no player (`stations-test`, "comfort through the game's own system"). No mod has set comfort or warmth in a game; whether Warmth keeps the cold off a player in a game is untried. Offer: hold the field for the 1.2.0-test.1 steps, limit 1.2 to the look's own comfort, or drop it)
standing: none

## Q3
question: What is a prop (the tent, the campfire) in core's API?
suggested: A new `PropSpec` beside BedSpec, through `Legends.Items.Register(modId, PropSpec)`: `Name` (3 to 64 lower-case letters, digits and hyphens, like a bed), `LooksLike` (a game item that places something), `DisplayName`, `Description`, `Comfort`, and the look and recipe fields of Q4 to Q6. No GUID: Kiln makes the id from the mod id and the name, so the name never changes once released. It is listed as kind `prop`, counts in "Items: N from M mods" and `legends items give` gives it. BedSpec gains `Description` too
option: Props get a GUID the mod writes, like items (Kiln's blocks take none, so core would only check it)
option: No prop type: the tent and campfire are beds or plain items
why: Lethargy can only use what core's API lists, and the tent and campfire are things you place that aren't beds.
kiln-limit: yes (checked: world-blocks.md "Props and stations", `PropBlock` with Visual, Placement, Comfort, Recipe, ids from mod id and block name; a prop of the camp probe's own placed, collided and survived a reload (probe 0.1.0-test.2 C, I, Kiln 33.19), and a bed defined by core for an add-on is proven (MODDING-LIMITS row 279), but a prop core defines for another mod is untried (same row). Offer: hold for the 1.2.0-test.1 steps, limit 1.2 to beds, or drop props)
standing: none

## Q4
question: How does a player craft a bed or a prop? In 1.1 a bed has no recipe and only `legends items give` puts one in a bag.
suggested: BedSpec and PropSpec get `Recipe` (null: no recipe): `Station` (`hand` or `0x` and 8 hex digits, as RecipeSpec) and `Inputs` (1 to 32 stacks, counts 1 to 65535, game items or the mod's own pipeline items). Core hands it to Kiln as the block's own recipe. It is listed whenever the mod is installed: a block's recipe is part of the block, made once at load, so a mod's switch can't hold it back (say so in CONTRACT.md and under Known Kiln limits)
option: Hold for a proof build: a RecipeSpec whose output is the bed's or prop's item, so it waits for the mod's switch like any 1.1 recipe
option: No recipes in 1.2: beds and props come only from `legends items give` until a later core
why: The kit has to be craftable, and the series rule says every system starts off, which a block's recipe can't do on its own.
kiln-limit: no for the suggested answer (checked: world-blocks.md "Where its item is crafted and listed", `Recipe` makes the block's item at a station or by hand; Blocks-items-2.md `RecipeBlock` Needs/Station, Station is "hand" or a workshop's "0x..." id; crafted by hand in game from a block recipe in the camp probe, steps B and E). yes for the switch option (RecipeBlock has no unlock or switch field, and a content RecipeDefinition whose output is a block's item is undocumented and untried; offer: hold for a proof build, limit to always listed, or drop recipes)
standing: none

## Q5
question: How does a bed or prop get our own model?
suggested: BedSpec and PropSpec get `Model`: a glTF path in the add-on's own folder (`models/bedroll.glb`). The add-on ships the glTF and a model step in its own `assets/cook.json`, the launcher cooks it on each PC (`kiln cook` on a server), and core hands the path to Kiln. `LooksLike` stays required: it is the starter and what shows until the model is cooked (Kiln warns then). Core refuses a path that isn't a `.glb` or `.gltf` under the mod's folder
option: `Model` takes only the GUID of a model the add-on's `assets/assets.json` serves
option: Limit 1.2 to game looks (`LooksLike`); our own models wait for a later core
why: The camp probe proved our own models only from the probe's own blocks file, and core defines blocks in code for another mod, which Kiln cooks differently.
kiln-limit: yes (checked: world-blocks.md "Its look", a glTF in `blocks/*.json` cooks with nothing else to write, but "a glTF in a block written in code needs a model step in assets/cook.json"; Blocks-items-2.md 191, Model is `item:<name>` or a GUID "your assets/assets.json serves"; cooking.md, cooked into the mod's own assets/cooked; probe 0.1.0-test.2 B, C, E proved a model from the probe's own JSON. A model named by core, in code, from an add-on's folder is untried, and whether `Like` and `Model` together draw the model with the look's collision is undocumented ("with only Visual.Model, a plain game prop brings the rest"). Offer: hold for the 1.2.0-test.1 steps, limit to game looks, or drop)
standing: none

## Q6
question: The probe showed an item's picture does not come from its model. Should a bed or prop with its own model need its own picture?
suggested: Yes: BedSpec and PropSpec get `Icon` (a PNG in the add-on's own folder, or `item:<name>`). It is required when `Model` is set, so nobody ships a bedroll that shows a cot in the bag, and optional otherwise (null: the look's picture)
option: Optional always; a missing picture shows the look's
why: Probe step D showed a game vase in the bag for our own cube, and Lethargy's kit would show the wrong things in every bag.
kiln-limit: yes (checked: Blocks-items-2.md 189, `VisualBlock.Icon` is `item:<name>` or a PNG in the mod's folder (then `clients: mod`); world-blocks.md says Like or Model "sets ... the item's picture", which probe step D disproved on Kiln 33.19; an add-on's PNG through core is proven for an ItemDefinition (MODDING-LIMITS row 280) but not for a block's `Visual.Icon`. Offer: hold for the 1.2.0-test.1 steps, limit to the look's picture, or drop)
standing: none

## Q7
question: The probe's bedroll left the player lying about a metre above it and across it. How does a mod say where the player lies?
suggested: BedSpec gets `Lies`: `X`, `Y`, `Z` (metres from the bed's origin in its own axes, each -4 to 4) and `Facing` (degrees about the vertical, 0 to 360, 0 is the bed's +z). Null: the look's own spot. Required when `Model` is set, since a model of our own keeps the starter's spot
option: Optional always; core only logs a warning when a bed has a Model and no Lies
why: It is probe step F's failure, and a bedroll you float above isn't shippable.
kiln-limit: yes (checked: world-blocks.md "Furniture and interactions", "with Visual.Model the kind's starter keeps its collision and spot, so say Sits or Lies (new SpotBlock { At = new(0, 0.45f, 0), Facing = 90 })"; Blocks-world-2.md 135-137 SpotBlock At and Facing; probe 0.1.0-test.2 F failed with no Lies set; nobody has set Lies in a game. Offer: hold for the 1.2.0-test.1 steps, limit 1.2 to beds that use the look's spot (no models on beds), or drop)
standing: none

## Q8
question: Should the campfire be a cooking station, or a prop that gives warmth and comfort?
suggested: A plain prop in 1.2: Lethargy's campfire is a PropSpec that looks like a game fire, with comfort and warmth (Q2). Cooking at it, and a light or flame effect of our own, wait for a later core
option: Hold for a proof build: a `StationSpec` (kind Fireplace) so the campfire cooks as the game's fireplace does
option: Hold for a proof build: a `Light` effect field on props, for a fire or lantern glow
why: A station is a much bigger API (recipes, fuel, its own workshop), and Kiln's station and light paths are the least proven ones in a game.
kiln-limit: yes for both options (checked: world-blocks.md "Props and stations", StationBlock `Kind = StationKind.Fireplace` works on its own with Processing and Recipes, stations are proven only in Kiln's lab ("Not proven with a client"), and the game keeps room for 50 new workshops for all mods; `Light` is a VFX on the prop, and Larder's Icebox `visual.vfx` showed for only about 2 s in game (MODDING-LIMITS row 110). Whether a prop that looks like a game campfire keeps its flames is also untried. Offer: limit 1.2 to the plain prop (suggested), hold either for a proof build, or drop the campfire from core)
standing: none

## Q9
question: Lethargy wants to camp anywhere, but a prop placed outside a base is gone after a restart, and a turned-off mod's placed things are lost. What does 1.2 do about it?
suggested: BedSpec and PropSpec get `OutsideBase` (`bool?`, null: the look's own rule) so a mod may allow placing outside a base. CONTRACT.md, the module template and the CHANGELOG say plainly that the game drops a prop placed outside a base at the next restart, and that a mod turned off on a world you host loses its placed things (1.1 J and K). Keeping a camp over a restart is the add-on's own job (Lethargy's plan re-places it), not core's
option: No placement field in 1.2: everything places only where its look allows; camp anywhere waits
option: Core keeps and re-places outside-base props itself for every mod
why: The kit is for camping away from home, and the series rule is never to lose a player's things without saying so.
kiln-limit: yes (checked: Blocks-world-2.md 24-31 `PlacementBlock.InBase`; world-blocks.md "Saves", "in a base it comes back after a restart ..., outside one the world's save keeps none of it", the game's own rule; MODDING-LIMITS row 283, placed things of a turned-off mod lost on a self-hosted world, Kiln 33.19; placing a mod prop outside a base is untried. Offer: limit (state both, suggested), hold the field for a proof build, or drop it)
standing: legends-item-pipeline (never promise "never lost" for placed things until Kiln changes; a Kiln ask needs Marshall's OK on a card)

## Q10
question: What proves the new fields in the game?
suggested: The test-only proof mod `legends-items-proof` goes to 0.2.0-test.1 (never released) and registers through core in its OnLoad: `proof-bedroll` (the probe's bedroll glTF with its own cook step, its own PNG, `Lies` on the roll, `SkipsNight = false`, bed comfort, a hand recipe of 1 Twigs), `proof-tent` (a prop like a game tent, with its own comfort category) and `proof-campfire` (a prop like a game fire, hearth comfort with warmth), each with a hand recipe. The 1.1 `proof-bed` stays as it is, to show a 1.1 bed is unchanged. Core's own `legends test items` stand-in stays items only, since a model and a PNG have to sit in the add-on's folder
option: Lethargy 1.1's real kit as the first user, built in the same round
option: Move the new beds and props into core's own stand-in
why: The steps need placeables from a second mod's folder, and the proof mod already passed the 1.1 bed and picture checks.
kiln-limit: no (checked: the proof mod registers in its OnLoad on both sides, which reached a joined game in 1.1.0-test.1 steps E and F; the probe's bedroll cooks with winding_like_vanilla true on Kiln 33.19)
standing: none

## Q11
question: Your own tent and backpack models: where are the files, and should they be in 1.2 or wait for Lethargy 1.1?
suggested: Wait: core 1.2 ships only the model slot (Q5) and proves it with the probe's bedroll. Your tent model goes into Lethargy 1.1's spec when you hand over the file path. The backpack is something worn, not placed, so it isn't core 1.2's (a worn look is its own Kiln route)
option: The tent model is in this round as the proof's tent (tell me the file's path now)
option: Both models in this round (the backpack needs a worn-look slot in core too)
why: A model nobody has cooked yet can fail on its own, and a failure of yours shouldn't hold core's release.
kiln-limit: no for the suggested answer; yes for the backpack (checked: MODDING-LIMITS row 140, skinned models and armour or worn looks are "Claimed, unconfirmed": built by Kiln but not seen drawn in a client; cosmetics.md WornLook. Offer: limit to the slot (suggested), hold for a proof build, or drop the backpack)
standing: living-lethargy-1-1 (ask Marshall where the tent and backpack files are when the kit's spec starts)

## Q12
question: What should the console show for beds and props?
suggested: `legends items` lists props as kind `prop` beside beds; `legends items give <mod>:<name>` gives a bed or prop; a new `legends items show <mod>:<name>` (everyone) answers and logs each field core handed Kiln (`items: <mod>:<name> spawn yes, skips night no, comfort bed 3 range 5 warmth 1, model models/x.glb, icon icons/x.png, lies 0,0.1,0 facing 90`), so every in-game step has a log line to read; `legends contract` answers `contract: 1.4; items: yes; props: yes` and `Legends.Has("props")` is true
option: No new command: the registration line in kiln.log names the fields
why: The lead checks each step by a kiln.log line, and most of these fields can't be seen from a player's screen.
kiln-limit: no
standing: none

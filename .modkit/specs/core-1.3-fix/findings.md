# What the lead checked before the question plan

Source of the faults: `C:\Dev\Enshrouded\LivingLegends\.modkit\tests\1.3.0-test.1\RESULTS.md` (5 pass, 17 fail) and its kiln.log
copies in `evidence\` (kiln-1 = dedicated server, Kiln 0.2.0-dev.33.16; kiln-2 and kiln-3 = the PC, Kiln 0.2.0-dev.33.35, not
33.29). Approved spec being fixed: `.modkit\specs\core-1.3-parts\SPEC.md` (code merged in PR 91). Kiln docs read from
frostdev-ops/kiln main ab64877 (newest release note 0.2.0-dev.33.35), copies in the lead's scratchpad.

## 1. The proof tent is refused at load: CONFIRMED

- Log (PC and server): `items: legends-items-proof:proof-tent refused: block prop proof-tent, colliders: a game item's look
  brings its own collision: a box of yours goes with a model of yours (visual.model)`.
- Code: `core\Items.cs` `Visual(looksLike, model, icon)` always writes `new VisualBlock { Like = looksLike, Model = model, Icon = icon }`,
  so a prop with a `Model` and `Colliders` still sends `Visual.Like`.
- Kiln world-blocks.md, "Its collision": "A game item's look, a station and furniture keep the collision they start from, and
  refuse `Collider`." "What it starts from": a prop with `Visual.Like` takes that item's model, collision and placing; "With only
  `Visual.Model`, a plain game prop for the surface in `Placement.On` brings the rest."
- Fix direction: a prop with a `Model` of its own (at least one with `Colliders`) goes to Kiln with no `Like`. The current offline
  test `PropCollidersGoToKilnAsBoxes` checks only `Collider`/`Colliders`, never `Visual.Like`, which is why it passed.
- The camp pack failed only because its first piece is the tent (`Pieces[0].Prop 'proof-tent' is not a registered bed or prop`).
- Kiln versions don't matter here: same refusal on 33.16 and 33.35.

## 2. The proof lantern shows as the game's torch in the hand and on the ground: CONFIRMED (hand and ground), NOT CONFIRMED (pick-up)

- Log: `item LegendsProof_Lantern: 1 reference / visual field(s) ... from kitbash`, `clone of Tool_Torch01`.
- Code: `ItemPipeline.ToKiln(modId, spec)` sets only `ItemDefinition.Model` to the cooked model's GUID.
- Kiln.Content XML (SDK 33.4), `ItemDefinition.Model`: "a model GUID sets the equipment model only". content.md, Kitbash table:
  the hand is `equipment.visualEntity` ("weapons: the template the server spawns in the hand") and the ground is
  `overridePickupModels` ("the item lying on the ground"); only `item:<name>` sets those, a GUID does not.
- item-blocks.md: "A weapon, a wand, a tool ... keep the held model of the game item they start from: there a model shows on the
  ground only until the look has a `Vfx`"; `"tweak": { "equipment.visualEntity": "<GUID>" }` puts your own template there.
  models.md: cook `op: "visual"` "makes a visual template for a new item: a copy of `base` whose ModelResource points at `model`".
- `ItemDefinition.Refs` (SDK 33.4) sets "other reference fields by path": the route to the hand template and the ground model
  without leaving Content.Items (GUIDs stay).
- Pick-up refused: not explained by any log line or doc. The drop was `Spawn.Item` (Base_LootPickup_Generic_Gravity); item-blocks.md
  says Kiln pickups' look and fall "in a player's game is not checked yet". Needs a comparison step (drop a game item the same way).

## 3. The proof bread never arrives: CONFIRMED, cause differs from the test thread's reading

- Log (server, and the PC's client and server worlds): `new content: item LegendsProof_Bread ... not registered in the server
  world: base item Food_WheatProduct_Bread not found`.
- Kiln's own item table (Kiln.Items.dll) lists `Food_WheatProduct_Bread` with no display name; Larder's `MEAL-LIST.md` line 186:
  "`Food_WheatProduct_Bread` (no name, no recipe)", an unused item. A real bread is `Food_T3_dish_grain_baked_FlatBread` ("Flat Bread").
- Core logs `registered 0x...` when Kiln accepts the definition, before any world registers it, so `legends items` said
  registered for an item no world has. SDK 33.4 has `NewContent.Definitions()` with `State` (`pending`, `registered`, `orphaned`,
  `error` + `Problem`) and `Worlds` (`server`, `client`): core can read the real outcome.

## 4. The hip lantern never attaches: PARTLY CONFIRMED

- Log, server and solo: the prop spawns at the player (`spawned ... (transient)`), `hip: ... on 1`, then 0.3 to 0.7 s later core
  destroys it and spawns another at the same spot (`on 1 again`): Kiln ended the first relation at once. The second stays "on"
  and never moves.
- Code: `HipHold.PelvisSlot = 3`, an assumed number (comment: the SDK "has no lookup of keen::AttachmentSlot by name, so this
  assumes the two agree"). controlled-creatures.md shows the lookup: `GameTypes.Find("keen::AttachmentSlot")` and its
  `EnumValues`, which SDK 33.4 has. attachments.md: "An unavailable slot refuses the request, and losing the slot after activation
  ends the relation"; "Live ... rendering at a point are not yet checked in a game client". Which of these it was is not proven.
- Kiln 0.2.0-dev.33.34 added "parts in places of your own" (cosmetics.md, player-body.md): a `bodyPlaces` place and a `bodyParts`
  part with `place` and a rigid model on a joint (`attach`), set from the server with `BodyPlaces.Set` / `Clear`; it follows the
  character's animation, size, shadows and death, and every Kiln player sees it, also who joins later. Experimental (KILNX037),
  "not yet seen in a real game", mod API 0.2.79: a mod built with that SDK refuses to load on an older Kiln. Saved with the
  character; a Kiln before 33.34 that loads the character saves its look without the places.
- Hands-Free Lantern (Nexus 235, read 2026-12-26 in the browser): ShroudForge, single player only; adds a Lantern equipment slot
  and the lantern "hangs on your belt and follows your character's animations". The game can draw a belt lantern on the body; that
  mod does it on the character model, not as a world entity.

## Kiln versions

The server ran 0.2.0-dev.33.16 and the PC 0.2.0-dev.33.35 (not 33.29). All four faults happened on both, so the split didn't cause
any of them. It matters for the fix: places of your own need 33.34 on the server and every player. Updating the server's Kiln needs
Marshall's yes.

## Catching it before the next in-game test (Marshall's standing wish: test once, against what the release needs)

- Tent: an offline test that a prop with `Model` goes to Kiln with `Visual.Like` null.
- Bread and any other load refusal: the lead reads kiln.log after both games load and before calling Marshall: no
  `items: ... refused`, no `not registered in the ... world`, no `new content: ... not found`; and core's own `legends items` must
  say what Kiln's worlds say (from `NewContent.Definitions()`), so a load check can't be fooled by core's own line.

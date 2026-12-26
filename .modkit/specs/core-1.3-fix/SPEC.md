# Living Legends core 1.3.0 test.1 fixes: tent, item models, bread, hip

## What it is
Core 1.3.0-test.1 passed 5 of its 22 steps in a game. This spec fixes the four faults for core 1.3.0-test.2, still core
1.3.0 and integration contract 1.5: the tent Kiln refused, the lantern that showed as the game's torch, the bread no world
had, and the hip lantern that never hung. It is written as changes to the approved spec
`C:\Dev\Enshrouded\_worktrees\LivingLegends-1.3-fix\.modkit\specs\core-1.3-parts\SPEC.md` (called "the parts spec"
below): every rule of the parts spec stands unless a rule here names it. Items with a model and a held light of their
own now go to Kiln as item blocks, the way Lampenfach 0.9.1 makes its lanterns, and keep their GUIDs; an item with a
model and no light stays on Content.Items as in test.1, so it keeps its per-item data; core says `registered` only when a
world has a thing; the hip finds its slot by name, and the test-only proof mod also tries Kiln's places of your own.

## Rules

### The tent and other props with a model
1. Parts spec rule 14, changed (settled before Q1, from the test.1 refusal): `ItemPipeline.ToBlock(PropSpec)` for a prop
   with a `Model` of its own gives Kiln `Visual = new VisualBlock { Model = <Model>, Icon = <Icon> }` with `Like` null.
   A prop without a `Model` keeps `Like = LooksLike` as in 1.2. `PropSpec.LooksLike` stays required and `legends items
   show` still shows `looks like <item>`, but it isn't sent for a prop with a model: world-blocks.md "What it starts
   from" says a prop with only `Visual.Model` gets the rest from a plain game prop, and "Its collision" says a game
   item's look refuses boxes of your own, which is why `proof-tent` was refused. This covers `proof-tent`,
   `proof-lantern-hip` and Living Lanterns' `belt-lantern`. Beds keep `Like` beside their own model: a bed can't have
   `Colliders`, so the refusal can't happen there, and world-blocks.md (beds and furniture) says `Visual.Like` brings
   the collision and the spot to lie on. This departs from the plan's line that the proof bedroll goes the same way
   as the tent: the bedroll has worked with `Like` since 1.2, and changing it would put a passing part at risk.

### Items with a model of their own (Q1)
2. Parts spec rule 6, replaced (Q1 = B, changed 2026-12-25 20:46: only items with a `Light`): an item with a `Model`
   and a `Light` (rule 3) goes to Kiln as an item block, not as `ItemDefinition.Model` (which set the equipment model
   only, so the game's torch showed in the hand and on the ground). An item with a `Model` and no `Light` stays on
   Content.Items exactly as in core 1.3.0-test.1: `ToKiln(string modId, ItemSpec spec)` starts it from its `LooksLike`
   (`BaseOn`), keeps its GUID, and sets `ItemDefinition.Model` (the equipment model only) to the cook's
   `BlockIds.Derive(modId, "model", <Model path without its extension>)` as text. So it keeps an item entity and Kiln's
   `InstanceData` works on it (Living Lanterns keeps each Belt Lantern's fuel that way); it looks like its starter on the
   ground and in the hand, the cost the owner took (Q1, changed). An item block without a light would be a material,
   which stacks and has no item entity (Known Kiln limits).
   - `ItemPipeline` gets a fifth sender: `ItemPipeline(Func<ItemDefinition, uint> sendItem, Func<RecipeDefinition, uint>
     sendRecipe, Func<string, BedSpec, uint> sendBed, Func<string, PropSpec, uint> sendProp, Func<string, ItemSpec, uint>
     sendItemBlock)`, and `Connect` takes it too. On the older constructors an item with a light waits (`core is not
     connected to Kiln yet`), as a prop does on the three-sender one; an item with a model and no light goes to
     `sendItem` on every constructor.
   - In the game the sender runs inside the add-on's `Register` in its `OnLoad`, as beds and props do, so Kiln names the
     block after the add-on: first `Blocks.Define("<Name>-light", ItemPipeline.LightOf(spec))`,
     then `Blocks.Define(spec.Name, ItemPipeline.ToBlock(modId, spec))`, answering the block's id. `BlockError` becomes a
     refusal (`ArgumentException`), `KilnUnavailableException` a `NotSupportedException`, as for a bed. Like `SendItem`,
     it refuses a GUID that another mod's Kiln definition already has.
   - `ItemPipeline.ToBlock(string modId, ItemSpec spec)` (static, public) is the `ItemBlock`: `Name` = `DisplayName`,
     `Description` (null when blank), `Identity = BlockIdentity.Legacy(spec.Guid)`, `VanillaLook = LooksLike`, `Visual`
     inline with `Model` = `BlockIds.Derive(modId, "model", <Model path without its extension>)` as text (the mod's own
     cook step, as in the parts spec), `Icon` = `Icon`, `Like` and `Dropped` null (item-blocks.md: a model of your own
     lies on the ground as itself), `Vfx = new VfxRef("<Name>-light")`, `Tool` as in rule 3. The pipeline calls it only
     for an item with a `Light`.
   - The GUID stays: `BlockIdentity.Legacy(guid)` (item-blocks.md "Ids of another loader", Kiln.Blocks 33.4) gives the
     block that GUID and the game id FNV-1a of its 16 bytes, the same id Content.Items gives. For the proof lantern that
     is 52423ab7-e2ff-440e-96d9-4cdb4fc10b8f and id 0xb313907d, the id test.1's kiln.log shows (worked out offline, and
     an offline test checks it). So the "new ids" cost in Q1's option is gone: a stack of the lantern in a test.1 world
     is the same item, and an item already in saves can gain a model later without losing its stacks.
   - The record stays kind `item` with the spec's GUID, so `legends items give`, `legends test drop` and recipes find it
     as before. `ToKiln(string modId, ItemSpec spec)` (static, public) stays as in core 1.3.0-test.1 and makes every
     item without a `Light`; `ToKiln(ItemSpec)` is unchanged and still makes every item without a model, on
     Content.Items exactly as in 1.2.
3. Parts spec rule 5, added to (Q1): `ItemSpec.Light` (`HeldLightSpec?`, null by default) makes an item a held light:
   Kiln's torch tool, which lights and burns down while held. `HeldLightSpec` has init setters:
   - `BurnSeconds` (int, default 600, the game torch's): 1 to 86400 seconds of burning while held;
   - `BurnsOutInto` (string?, default null: the game torch's own burnt torch): a game item's name or one of the mod's
     own items, letters, digits, `_`, `.` and `-`, starting with a letter;
   - `Radius` (double, default 6): 0.5 to 30 metres; `Brightness` (double, default 1): more than 0, at most 10;
   - `Color` (string, default `#ffffff`): `#` and six hex digits.
   Refused, naming the field, with Kiln never asked: a `Light` on an item without a `Model` (`Light`: a light needs a
   model of the item's own), and each bad value (`Light.BurnSeconds`, `Light.BurnsOutInto`, `Light.Radius`,
   `Light.Brightness`, `Light.Color`; NaN is refused too). What Kiln gets: `Tool = new ToolBlock { Harvests =
   ToolClass.Torch, Durability = BurnSeconds, BreaksInto = BurnsOutInto }` and the look's `Vfx`; `ItemPipeline.LightOf(ItemSpec)`
   (static, public) is `new VfxBlock { Light = new LightBlock { Color, Radius, Brightness } }`, null without a `Light`.
   item-blocks.md: a tool keeps the held model of the game item it starts from "until the look has a `Vfx`", and with one
   the hand holds "a visual template of the item's own" with the item's model, so the light is also what puts our model
   in the hand. An item with a `Model` and no `Light` is not an item block (rule 2): it is what its `LooksLike` is and
   does, with its own picture in the bag, as in the parts spec. With a `Light`, `LooksLike` is only `VanillaLook`, the
   game item players without the mod see in its place, which Kiln wants to be of the same kind (a torch for a light);
   the parts spec's "LooksLike is what the item is and does" holds for every item without a light. A `Model` still
   needs an `Icon`. A light needs `clients: mod` (a VFX of the mod's own).
4. Added (settled, so Living Lanterns' recipes keep their names): a recipe of a mod that names one of that same mod's
   items sent as an item block (an item with a `Light`, rule 2) is sent with Kiln's name for the block's item,
   `<mod>.<Name>` (as the bedroll's item is `legends-items-proof.proof-bedroll`, which step N of test.1 used). Every
   other name goes as written, including the mod's own items with a `Model` and no `Light` (they stay on Content.Items
   under their own name); another mod's recipe naming the same name is not changed.
5. Parts spec rule 32, changed for the bread (settled): `LegendsProof_Bread` starts from
   `Food_T3_dish_grain_baked_FlatBread` (Flat Bread; `Food_WheatProduct_Bread` is an unused game item that no world has,
   which is why test.1's bread was never registered), keeps GUID 494b68ee-107b-41ba-8fcc-58628b67ff86 (no world ever
   had it) and its own picture, and has no `Model`. A food with a model and no light stays on Content.Items (rule 2),
   where the model is only the equipment model and shows nowhere for a food; for its model to show it would have to be
   an item block, and an item block can't start from a game item you choose (item-blocks.md, "The kinds are these premades only"): it would need
   `Feeds` and a status of its own to be a food at all, and `Carry` (Kiln 0.2.0-dev.33.28) to be held, which core's
   SDK 33.4 doesn't have. So the bread stays on Content.Items and keeps Flat Bread's effect, `models/proof-bread.glb`
   and its cook step leave the proof, and step B records nothing in the hand for it (the game holds no food).

### What a world has
6. Added (settled before Q1, from the bread's false `registered`): core reads Kiln's own outcome.
   - `ItemPipeline.Worlds` (`Func<IReadOnlyList<ContentDefinition>>?`, settable; core sets it to
     `NewContent.Definitions` when it connects Kiln). Kiln's definition of a record is the one with the record's id and
     kind: `ContentKind.Recipes` for a recipe, `ContentKind.Items` for an item, bed, prop or pack (a bed's or prop's id is
     its item's; a pack's is its prop's).
   - The registration line becomes `items: <mod>:<name> defined 0x<id>` (Kiln took the definition; no world has it
     yet). Its other lines stay.
   - `legends items` (`List()`): with `Worlds` set, a record Kiln took reads `<mod>:<name> <kind> 0x<id> registered in
     <worlds>` (Kiln's worlds joined by `, `, as `server, client`) only when Kiln's state is `registered` and at least one
     world has it; otherwise `<mod>:<name> <kind> 0x<id> not registered: <state>` plus `: <problem>` when Kiln gives
     one, or `not registered: Kiln has no definition of it`. With `Worlds` null (offline, or before core connects) the
     line stays `... registered` as in 1.2. Waiting and refused records are unchanged, and so is `Items: N from M mods`.
   - `ItemPipeline.WorldLines()` answers the log lines for outcomes that changed since it was last asked:
     `items: <mod>:<name> registered 0x<id> in <worlds>`, `items: <mod>:<name> not registered 0x<id>: <state>[: <problem>]`
     or `... not registered 0x<id>: Kiln has no definition of it`. A definition still waiting with no problem gives no
     line. Core asks it each second while a world runs and logs each line.

### The hip (Q3)
7. Parts spec rules 9 and 10, changed inside (Q3 = A); `Legends.Hip`, `Show`, `Hide`, `All` and every line of rule 9
   stay as they are, so Living Lanterns needs no change for the hip:
   - `HipSlot.Find(IReadOnlyList<(string Name, long Value)>? values, string name)` (namespace `LivingLegends`, any
     visibility, no Kiln types) answers `(byte? Slot, string Why)`: the value of that name when it appears once and is
     0 to 35, with `Why` empty; otherwise null and `the game has no keen::AttachmentSlot here` (no values),
     `keen::AttachmentSlot has no <name>` (names are matched exactly), `keen::AttachmentSlot has <name> twice` or
     `keen::AttachmentSlot's <name> is <value>, not a slot from 0 to 35`.
   - `HipHold` asks it with `GameTypes.Find("keen::AttachmentSlot")?.EnumValues` and `"Pelvis"`
     (controlled-creatures.md, "Attach a cosmetic prop to a joint") in place of the guessed `PelvisSlot = 3`. With no
     slot it attaches nothing, logs `hip: <mod>'s model not hung on <player>: <why>`, and `Show` answers `refused: Kiln
     did not attach it` as before.
   - The offset moves from 0.2 m up the spine (+x in the pelvis joint's frame) to the right edge of the belt, hanging
     down. Hands-Free Lantern's notes give the pelvis joint's axes as x up, y the wearer's left, z forward, and put its
     belt lantern about 0.24 m to the right, a few centimetres forward and below the joint, turned so the model's up is
     the joint's up. That is evidence of where a belt lantern sits only: the builder fits the numbers to our own model,
     and nothing of that mod is copied.
   - Why Kiln ends a hold is logged: `HipModels.EndedWhy` (`Func<string, EntityId, string>?`, settable) gives Kiln's
     reason (`handle.Current.Reason`, an `AttachmentReason`), and `Keep` adds `hip: Kiln ended <mod>:<prop> on <player>:
     <reason>` before it hangs the model again. A hold still `Pending` 5 seconds after `Show` is logged once as
     `hip: <mod>:<prop> on <player> still pending after 5 s`.
8. Parts spec rule 11, added to (Q3 = A, Q4 = A): the proof mod alone also tries Kiln's places of your own, the second
   hip route. Only the proof moves to a Kiln.Sdk of 0.2.0-dev.33.34 or newer (the owner said yes to downloading it from
   NuGet for the build); core stays on 0.2.0-dev.33.4. The proof ships `blocks/proof-belt.json` with a place
   `proof-belt` (`"bodyPlaces"`) and a part `proof-lantern-belt` (`"bodyParts"`) with `"place": "proof-belt"` and a look
   `{ "model": "models/proof-lantern-belt.glb", "attach": "Pelvis" }`: a rigid model whose origin is the pelvis joint, in
   the character's axes (y up, the wearer faces +z, their left is +x; cosmetics.md "Rigid"), sitting at the wearer's
   left side of the belt, so it never stands where rule 7's lantern hangs (the right). `proof belt on|off [player name]`
   (Admin) calls `BodyPlaces.Set(<player>, "legends-items-proof:proof-belt", "legends-items-proof:proof-lantern-belt")` or
   `BodyPlaces.Clear(<player>, "legends-items-proof:proof-belt")` and answers and logs `proof: belt lantern on <player
   name>`, `proof: belt lantern off <player name>`, or `proof: belt refused: <why>` (`Capabilities.Is(BodyPlaces.Capability)`
   false gives `Capabilities.Why(BodyPlaces.Capability)`; Kiln refusing or throwing gives its message; an unknown player
   the proof's usual line). The part is saved with the character, so every hip step ends with `proof belt off`.

### A game item on the ground (Q2)
9. Parts spec rule 8, changed (Q2 = A): `legends test drop <mod>:<name>|<game item> [player name]` (Admin, test only)
   also takes a game item's name (no `:`, letters, digits, `_`, `.` and `-`, starting with a letter), so the game's own
   torch can be dropped the same way as ours. `ParseDrop(string)` answers `(bool Ok, string Message, uint Id, string
   Name, string Player)`: a pipeline item's id and name, or id 0 and the game item's name. In the game a name is
   found with `Items.Lookup(name)` (unknown: refused, `<name> is not an item here`), then `Spawn.Item` as before. The
   lines stay `items: dropped 1 <item> at <player>'s feet` and `items: drop '<text>' refused: <why>`, `<item>` being
   what was typed first.

### The proof mod, numbers and docs
10. Parts spec rule 32, changed (Q1 to Q3): `legends-items-proof` moves to `0.2.0-test.10`, depends on
    `living-legends >=1.3.0-test.2` and builds on Kiln.Sdk 0.2.0-dev.33.34 or newer (rule 8). `LegendsProof_Lantern` keeps
    its GUID, `LooksLike = "Tool_Torch01"`, its picture and `models/proof-lantern.glb`, and gets `Light = new
    HeldLightSpec { BurnSeconds = 1800, Radius = 8, Color = "#ffc890", Brightness = 1 }`. The builder remakes
    `models/proof-lantern.glb` with its origin at the grip, the top of its handle, and the lantern hanging below it, so
    the hand holds it as a lantern is carried (Lampenfach's model notes say a lantern held at its starter's angle stuck
    out sideways in a game); the same model lies on the ground. It adds `LegendsProof_Lantern_Recipe` (GUID
    26764e33-e940-4b74-97e2-c416306b1467, hand, 1 `Material_T1_Twigs` makes 1 `LegendsProof_Lantern`), the first recipe
    through rule 4; the bread of rule 5; the belt of rule 8 and `models/proof-lantern-belt.glb`. Everything else it had
    in test.9 stays. Cooked files ship as before (run `kiln cook` on an unpacked copy and copy back what it writes).
11. Parts spec rule 1, numbers (settled): core is `1.3.0-test.2` on Kiln.Sdk 0.2.0-dev.33.4, contract `"1.5"`; `Legends.Has`
    and the `legends contract` answer are unchanged (a held light is part of `item-models`, and 1.5 only grows).
12. Parts spec rules 33 and 36, added to (settled): `integration\CONTRACT.md`'s item-model section says an item with a
    `Model` and a `Light` becomes an item block that keeps its GUID, shows `Light = new HeldLightSpec { ... }` with
    `BurnSeconds` and `BurnsOutInto`, says a model without a light stays on Content.Items from its `LooksLike` (it keeps
    per-item data, and looks like its starter on the ground and in the hand), that with a light `LooksLike` is what
    players without the mod see, that a recipe of your own names a lit item as before (core sends `<mod>.<Name>`) and another mod's recipe must name it
    `<mod>.<Name>`, and that a food keeps no model of its own in 1.5; and it gives the lines `defined 0x<id>` and
    `registered in server`. `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` gets a `1.3.0-test.2` line, `legends test drop
    <mod>:<name>|<game item> [player name]`, `legends items`' `registered in server, client` and `not registered: ...`
    lines, and the proof's `proof belt on|off [player name]`. `integration\api-surface.json` is regenerated.
    `CHANGELOG.md` `## [Unreleased]` adds a "For mod makers:" line for `ItemSpec.Light` and item blocks, and a player
    line that the Living mods' lanterns light like a torch in your hand.
13. Older tests moved by this spec (changed before approval; the build changes no test and must make them pass):
    - `Core110FixTests.StandInRegistersAtLoad`, `Core110Tests.RegisterSendsItemAndLogsId`, `Core110Tests.BedGoesThroughBlocks`,
      `Core120Tests.PropRegistersAsKindProp`: the registration line now says `defined 0x<id>` (rule 6). They fail now.
    - `Core130ModelsTests.ItemModelGoesToKilnAsTheCooksGuid`: removed, replaced by `ItemWithAModelGoesToKilnAsAnItemBlock`
      (rule 2 replaced the route it checked for lit items); its Content.Items route for an item with a model and no
      light comes back as `ItemWithAModelButNoLightStaysOnItemContent` (rule 2, changed after Q1's new answer).
    - `Core130ModelsTests.ItemModelPathAndIconAreChecked`: counts Kiln's items and item blocks together, and checks Kiln
      was never asked for either; it passes before and after.
    - `Core130DocsTests.ProofModHasThe130Parts`: no longer wants the bread's model, its cook step or
      `Food_WheatProduct_Bread` (rule 5); it passes before and after.
    - `CoreShape130`: `FakeKiln` keeps item blocks and recipes, and `Pipeline` uses the five-sender constructor when core
      has it. Its recipe ids now count up from 0x4ec00001 (no test pinned the old fixed one).
14. The shape the new tests reach (by name; one that's missing reads `missing: <what>`): `HeldLightSpec` (`BurnSeconds`
    int, `BurnsOutInto` string?, `Radius` double, `Color` string, `Brightness` double, init setters, the defaults of rule 3);
    `ItemSpec.Light`; the five-sender `ItemPipeline` constructor; `static ItemBlock ToBlock(string, ItemSpec)`;
    `static ItemDefinition ToKiln(string, ItemSpec)` (kept from core 1.3.0-test.1);
    `static VfxBlock? LightOf(ItemSpec)`; `ItemPipeline.Worlds` and `IReadOnlyList<string> WorldLines()`; `HipSlot.Find`;
    `HipModels.EndedWhy` and `HipModels.Keep(Func<string, EntityId, bool>)` answering its lines; `ParseDrop` with five values.

## Known Kiln limits
Read in Kiln's docs (frostdev-ops/kiln main, newest release note 0.2.0-dev.33.35; copies in the lead's scratchpad) and the
Kiln 0.2.0-dev.33.4 XML docs core builds against. "Documented" means Kiln's pages say it works; "seen" means someone saw it
in a game. Each held part comes back to the owner if its step fails.
- An item with a model and a light of its own as an item block (Q1): documented in item-blocks.md (the `VisualBlock` table, "A
  weapon, a wand, a tool ... keep the held model of the game item they start from: there a model shows on the ground
  only until the look has a `Vfx`", `VisualBlock.Vfx` "in the hand it is a visual template of the item's own", the Tool
  table's `Torch` row) and Kiln.Blocks 33.4 (`ToolBlock.Durability`, `BreaksInto`, `VisualBlock.Dropped`). Seen in a
  game by another mod only: Lampenfach 0.9.1 (Nexus) makes its lanterns this way, and its model notes say how its held
  lantern stood in a game; not yet seen by us. Held for steps B, C and S.
- Keeping the GUID (Q1): documented, item-blocks.md "Ids of another loader" and `BlockIdentity` (Kiln.Blocks 33.4,
  since 0.2.0-dev.30.5). The id 0xb313907d it gives the lantern was worked out offline against test.1's kiln.log; that a
  stack from a test.1 world is the same item after the move is not yet seen.
- A model and no light can't be an item block and keep per-item data (rule 2, Q1 changed): limits.md, "Data on one
  item": "Plain stacks have no item entity", and item-blocks.md, "Stack sizes": "A tool or a water container has an
  item entity and does not stack". An item block without a light is a material, so it would stack and lose Kiln's
  `InstanceData` (Living Lanterns' fuel per Belt Lantern). So such an item stays on Content.Items, where
  `ItemDefinition.Model` sets the equipment model only (seen in test.1: the starter shows on the ground and in the
  hand). No proof item tries it in test.2; Living Lanterns' Belt Lantern is the one that does.
- A recipe naming a block's item `<mod>.<Name>` (rule 4): seen for a bed's item (test.1 step N); for an item block it
  is untried until steps A and the load check.
- Picking up a dropped item (Q2): not documented. item-blocks.md says Kiln's pickups (`Spawn.Item`) are read back on the
  server and "how they look and fall in a player's game is not checked yet"; test.1 saw the prompt and no pick-up. Steps
  C and S compare the game's torch dropped the same way and our lantern dropped the game's way.
- What a world has (rule 6): documented in Kiln.Content 33.4 (`NewContent.Definitions`, `ContentDefinition.State`,
  `Worlds`, `Problem`); reading it in a running world is untried.
- The hip through attachments (Q3): documented, not seen in a client. services/attachments.md: a point needs "a live
  initialized slot", "an unavailable slot refuses the request, and losing the slot after activation ends the relation",
  and "rendering at a point [is] not yet checked in a game client"; controlled-creatures.md shows the slot found by name.
  Test.1 showed Kiln ending the first hold at once and never moving the second; why is what rule 7's lines find out.
  Held for steps D to F and T.
- Places of your own (Q3, Q4): documented, "not yet seen in a real game" (cosmetics.md "Parts in places of your own",
  player-body.md), experimental (KILNX037), since 0.2.0-dev.33.34 (mod API 0.2.79): a mod built with that SDK refuses to
  load on an older Kiln, so the dedicated server needs the PC's Kiln (Q4), and a character saved by a Kiln before 33.34
  loses its places. Hands-Free Lantern (Nexus, single player) shows the game can draw a belt lantern on the player's
  Pelvis slot, as equipment; that is not Kiln's route. Proof only; held for steps D, E and T.
- Unchanged from the parts spec: colliders (steps G and I), placing inside a prop (H), camp packs (I to M, U, V), recipes
  that use things up (N), a mod turned off losing its placed things.

## Out of scope
- Moving core to places of your own, or to a Kiln.Sdk newer than 0.2.0-dev.33.4: it comes back to the owner after
  test.2 if only that route shows (Q3).
- A food or potion with a model of its own (`Feeds` and `Carry` on item blocks, Kiln 33.28): Larder's own spec.
- A light that changes while held, a light at the hip (still the mod's own), lights on things that aren't held, and
  `legends items show` for items.
- Changes in Living Lanterns (another project), listed for its own spec. Its `LivingLanterns_Lantern` (Belt Lantern)
  needs no change: it has a `Model` and no `Light`, so it stays on Content.Items from its `LooksLike`, which stays the
  club (`Weapon_T0_1H_Mace_Club_Craft`), with the same GUID and id, and its fuel kept with `InstanceData` still works
  (rule 2). It looks like the club on the ground and in the hand. If it should ever be held and lit, it needs a
  `Light`, and then it becomes an item block and the game's torch clock burns it down beside Lanterns' own fuel.
  Its `belt-lantern` hip prop now goes without `Like`, so it gets its collision from a plain game prop, and rule 7 hangs
  it at the right of the belt, so its model's origin should be where it hangs from. Its recipe that makes the lantern
  needs no change (rule 4). The names it asks core for (`items`, `item-models`, `hip-models`) stay true, and so do
  `Legends.Hip.Show` and `Hide`.
- Updating Kiln on the server or the PC: the test thread's, never the build's (Q4).
- Adding these limits to MODDING-LIMITS.md and EnshroudedModKit's docs: the lead's and the release's.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- PropWithAModelGoesToKilnWithNoLike: a prop with its own model, the tent with colliders and the hip prop, goes to Kiln with Visual.Like null and its model and picture; a prop without a model keeps its look; a bed with a model keeps its starter
- ItemWithAModelGoesToKilnAsAnItemBlock: ToBlock(mod, spec) is an ItemBlock with the legacy identity of its GUID (0xb313907d for the proof lantern), VanillaLook, the cook's model, its picture, no Like or Dropped, the light's VFX and a torch tool; LightOf gives the light; the pipeline sends an item with a model and a light to the item-block sender
- ItemWithAModelButNoLightStaysOnItemContent: an item with a model and no light, starting from Weapon_T0_1H_Mace_Club_Craft, goes through ToKiln(mod, spec) to Content.Items with BaseOn the club, its GUID and the cook's Model, never to the item-block sender; a recipe naming it uses its own name
- ItemLightIsChecked: a light without a model and each bad BurnSeconds, Radius, Brightness, Color and BurnsOutInto are refused naming the field, with Kiln never asked; the defaults and the bounds pass
- ModelItemsInRecipesGoByTheirBlockName: a recipe naming the mod's own model item is sent with <mod>.<Name>; other names, and another mod's recipe, go as written
- ProofBreadStartsFromFlatBread: the proof bread starts from Food_T3_dish_grain_baked_FlatBread with its GUID and picture and no model, and Food_WheatProduct_Bread and the bread's cook step are gone
- ItemsSaysRegisteredOnlyWhenAWorldHasIt: the registration line says defined; with Kiln's definitions, legends items says registered in its worlds only when a world has it and names Kiln's state and problem otherwise; WorldLines logs each outcome once and again when it changes
- HipFindsThePelvisSlotByName: HipSlot.Find answers Pelvis's value and refuses no type, no Pelvis, Pelvis twice and a value past 0 to 35 with the exact lines; core looks it up through GameTypes.Find and no longer guesses 3
- HipSaysWhyKilnEndedAHold: Keep logs Kiln's reason before hanging the model again, and nothing while Kiln holds it
- TestDropTakesAGameItemName: ParseDrop takes a game item's name (id 0) or a pipeline item, refuses bad names and props; the command's description says <mod>:<name>|<game item>; core looks the name up with Items.Lookup
- ProofModHasTheFixParts: the proof is on Kiln.Sdk 33.34 or newer, past test.9, depends on >=1.3.0-test.2, has the lantern's light, its recipe, the belt place, part, model and command with their lines; core stays on Kiln.Sdk 33.4 and past 1.3.0-test.1
- DocsDescribeTheFix: CONTRACT.md describes the light, item blocks and the defined and registered-in lines; KILN-COMMANDS.md has the new drop form, proof belt, the registered-in line and 1.3.0-test.2

Older tests moved in this spec (rule 13), which fail now on the old line and must pass after the build:
- StandInRegistersAtLoad: the stand-in's lines say defined 0x<id>
- RegisterSendsItemAndLogsId: the registration line says defined 0x<id>
- BedGoesThroughBlocks: the bed's registration line says defined 0x<id>
- PropRegistersAsKindProp: the prop's registration line says defined 0x<id>

`ItemModelGoesToKilnAsTheCooksGuid` is removed (replaced, rule 13). `ItemModelPathAndIconAreChecked` and
`ProofModHasThe130Parts` moved too but pass before and after, so they aren't listed. Every other existing test must pass
unchanged. (`Core110FixTests.KilnCommandsDescribeTestSwitch` already fails in this worktree before any change: it looks
for `_toolchain` one folder above the mod folder, which a worktree in `_worktrees` doesn't have. It isn't this spec's.)

### In game
Run on the dedicated server and on the PC, each with core 1.3.0-test.2 and legends-items-proof 0.2.0-test.10 and
`legends test items on` set on both before they start. For test.2 the server's Kiln is updated to the PC's Kiln (Q4) by
the test thread: right before, it puts a card to the owner, and only after his yes it stops the server, backs up its
world, checks the backup opens, and updates Kiln. Nothing in the build touches Kiln.
- Load check first, on the server and on the PC, before the owner is called (the lead reads kiln.log): living-legends 1.3.0-test.2 and legends-items-proof 0.2.0-test.10 loaded, Faults 0, and no line with `refused`, `not registered in the`, `not found` or `not registered 0x` for `legends-items-proof`, `items-test` or `living-legends`. A load fault never reaches the owner's test.
- kiln.log has `items: legends-items-proof:<name> defined 0x` and then `items: legends-items-proof:<name> registered 0x... in server` (the PC's solo world: `in server, client`) for LegendsProof_Lantern (0xb313907d), LegendsProof_Bread, LegendsProof_Lantern_Recipe, proof-tent, proof-lantern-hip, proof-pack, LegendsProof_UsesBedroll_Recipe and LegendsProof_UsesBundle_Recipe, and `items: stand-in items-test registered at load (test switch on)` and `links: legends-items-proof shares proof-lit, proof-weather`.
- `legends contract` logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends items` logs `legends-items-proof:LegendsProof_Lantern item 0xb313907d registered in server` and no `not registered:` line.
- `legends items show legends-items-proof:proof-tent` logs `; colliders 4: `.
- `legends test drop Tool_Torch01` logs `items: dropped 1 Tool_Torch01 at `.
- `proof belt off` logs `proof: belt lantern off ` (and not `proof: belt refused:`).
- `legends links here legends-items-proof` logs `links: legends-items-proof is here`.
- `legends camps` logs `camps: 0`.
- kiln.log has no line that proof-lantern's, proof-lantern-belt's or proof-tent's model isn't cooked, on the server (after `kiln cook`) and on the PC.

### Your steps
Before Part 1, the server's Kiln update (above, after its card), then the lead alone, before you are called: the lead fires `legends items` on the server, then `legends items` in your game at the main menu's world, and reads both kiln.logs for the load check above. Any `not registered` or `refused` line is fixed before you are called.
Part 1, on the dedicated server, joined from your PC (both have core 1.3.0-test.2 and legends-items-proof 0.2.0-test.10; before they start the lead fires `legends test items on` on the server and in your game).
A. The lead fires on the server: `legends contract`, then `legends items`. PASS: the contract line of rule 2 of the parts spec; the list has the lantern, the bread, proof-tent, proof-lantern-hip, proof-pack as a prop and as a pack, and the three proof recipes (LegendsProof_Lantern_Recipe and the two of test.1), each `registered in server`.
B. In your hand. The lead fires: `legends items give legends-items-proof:LegendsProof_Lantern 2 <your character>`, then `legends items give legends-items-proof:LegendsProof_Bread 1 <your character>`; you put the lantern on your hotbar and hold it. PASS: both arrive in your bag with the proof's own pictures (in test.1 the bread never arrived); the lantern in your hand is the proof lantern's model hanging from your hand, not the game's torch, and it lights the ground around you. For the bread, nothing is in the hand (the game holds no food), so it is recorded only. Screenshot each.
C. On the ground, with two comparison drops. The lead fires: `legends test drop legends-items-proof:LegendsProof_Lantern <your character>`, then `legends test drop legends-items-proof:LegendsProof_Bread <your character>`, then `legends test drop Tool_Torch01 <your character>`; then you drop one proof lantern from your bag the game's way, and pick up each of the four. PASS: both lanterns lie there as the proof lantern's model, the bread as the game's Flat Bread and the torch as the game's torch; each picks up into your bag with its own picture. If one won't pick up, say which: if the game's torch from the command fails too, the fault is the test drop and is recorded; if only ours fail, it goes back to the owner before release. Screenshot.
D. At your hip, both ways. The lead fires: `proof hip on <your character>`; you walk, run, jump and turn; then the lead fires `proof belt on <your character>` and you move about again. PASS, each way on its own: the proof lantern hangs at the right of your belt and stays there as you move, you don't bump into it, and kiln.log has `hip: legends-items-proof:proof-lantern-hip on ` and no `hip: Kiln ended` line; then a second proof lantern shows at the left of your belt, drawn on your character and moving with it, and kiln.log has `proof: belt lantern on `. Screenshot from each side.
E. Both come back after you rejoin. You leave the server and join again (that is what's tested); then the lead fires `proof belt off <your character>`. PASS: within a few seconds of joining the right-hand lantern is back (kiln.log has `on ` and `again`, and any `hip: Kiln ended` line says why it went); the left-hand one is there from the moment you join; after the command it is gone and kiln.log has `proof: belt lantern off `.
F. It comes off. The lead fires: `proof hip off <your character>`. PASS: the lantern is gone and kiln.log has `hip: legends-items-proof off `.
G. Walk into the tent. The lead fires: `legends items give legends-items-proof:proof-tent 1 <your character>`, then `legends items show legends-items-proof:proof-tent`; you place the tent in your base and walk around it and into it. PASS: the show line has `colliders 4:`; you walk in through the front; from inside and outside you are stopped by the back wall, both sides and the roof (jump at it from inside). Screenshot from inside.
H. Something of yours inside the tent (finding, not a pass or fail). The lead fires: `legends items give legends-items-proof:proof-bed 1 <your character>`; you try to place it inside the tent. Say whether it placed, and if not what the ghost showed.
I. Unpack a camp. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it outside your base on flat ground, facing a way you note; then the lead fires `legends camps`. PASS: the pack turns into the tent with the bedroll inside and the campfire about 4 m in front of the tent's open side, all turned the way the pack faced; `camps: 1` with the camp `outside a base`; you walk in and lie on the bedroll. Screenshot.
J. A second camp is refused. The lead fires: `legends items give legends-items-proof:proof-pack 1 <your character>`; you place it near the first camp. PASS: chat says `You already have a camp set up.`, the pack is back in your bag and nothing else changed.
K. Pack it up. The lead fires `legends camps` after you pick up the campfire. PASS: the tent and bedroll go too; your bag gains one Proof Pack and no tent, bedroll or campfire; `camps: 0`.
L. No room, forced. The lead fires: `legends test packs fail 2`; you place a pack; then the lead fires `legends test packs fail off`, then `legends camps`. PASS: chat says `There's no room to unpack here.`; no tent, bedroll or campfire stands; the pack is back in your bag; `camps: 0`.
M. No room for real (finding, not a pass or fail). No command: you place a pack with its front against a rock face or a wall, so the tent or campfire has no room. Say what happened: a camp half in the rock, the no-room line, or something else.
N. Recipes that use things up. The lead fires: `legends items give legends-items-proof:proof-bedroll 1 <your character>`, then `legends items give items-test:LegendsTest_Bundle 1 <your character>`; you open hand crafting. PASS: both proof recipes are listed; each crafts one Proof Spoiled Thing and uses up the bedroll or the bundle.
O. Is a mod here. The lead fires on the server: `legends links here legends-items-proof`, then `legends links here living-lanterns`. PASS: `links: legends-items-proof is here` and `links: living-lanterns is not here: Kiln hasn't loaded it`.
P. Shared values. The lead fires on the server: `proof lit on <your character>`, then `proof weather stormy`, then `legends links <your character>`, then `proof read legends-items-proof:proof-lit <your character>`. PASS: `proof-lit yes-no player = yes`, `proof-weather word (dry, wet, stormy) world = stormy`, and `proof: legends-items-proof:proof-lit = yes`.
Q. A joined game reads nothing. The lead fires in your game (not on the server): `proof read legends-items-proof:proof-weather`. PASS: `proof: legends-items-proof:proof-weather = not there`.
Part 2, solo in your own world (both mods on your PC, `legends test items` still on).
R. The lead fires: `legends contract`, then `legends items`. PASS: as A.
S. Models solo, with the comparison drops. The lead fires: `legends items give legends-items-proof:LegendsProof_Lantern 2`, then `legends test drop legends-items-proof:LegendsProof_Lantern`, then `legends test drop Tool_Torch01`; you hold one lantern, drop the other from your bag the game's way, and pick up all three. PASS: as B and C for the lantern and the torch.
T. The hip solo, both ways. The lead fires: `proof hip on`, then `proof belt on`, then after you have walked about, `proof hip off`, then `proof belt off`. PASS: as D, then as F, and the left-hand lantern is gone after the last command with `proof: belt lantern off ` in kiln.log.
U. A camp in your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1`; you place it inside your base, quit to the desktop, start the game and load the world (the restart is what's tested); then the lead fires `legends camps`; you pick up the bedroll; the lead fires `legends camps` again. PASS: the camp still stands after the restart and is listed `in a base`; picking up the bedroll takes up the tent and campfire, gives one Proof Pack, and the second answer is `camps: 0`.
V. A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1`; you place it outside your base, quit to the desktop and load the world again; the lead fires `legends camps`. PASS: the camp is gone (the game's rule, as CONTRACT.md says) and `camps: 0`.

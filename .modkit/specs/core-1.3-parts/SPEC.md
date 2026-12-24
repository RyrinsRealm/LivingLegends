# Living Legends core 1.3.0 item models, prop colliders, mod links and camp pack swap

## What it is
Core 1.3.0 keeps integration contract 1.5 and gives the Living mods five new things through core: an item with a 3D
model of its own (Lanterns' lantern, later Larder's foods), a model of the mod's own hanging at the player's hip, props
that are solid only where the mod says (walk into a tent through its front), mod links (is another Living mod here,
and what value does it share), and camp packs (place the pack and it turns into the tent, bedroll and campfire; pick
one piece up and you get the pack back). The `provides` list (spec core-1.3-provides) is the sixth part of 1.3.0 and is
already built. Every part that depends on something Kiln has documented but nobody has seen in a client is held until
its step below passes, solo and on the dedicated server. A part that fails its step comes back to the owner before
release.

## Rules

### Numbers, names and the validator
1. Contract and version (settled from the request; the provides spec left it here): `Legends.Contract` is `"1.5"` and
   core's `<Version>` is `1.3.0` (test builds `1.3.0-test.N`). `WhatsNewNotes.Version` is `"1.3.0"`. A mod built for
   contract 1.0 to 1.4 runs unchanged: `Legends.Supports` answers true for 1.0 to 1.5 and false for 1.6 and 2.0.
2. Capabilities (settled): `Legends.Has(name)` is true for `items`, `props`, `item-models`, `hip-models`, `colliders`,
   `links` and `packs`, and false for anything else (blank included). `legends contract` answers and logs exactly
   `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
   A part the owner takes out after its step fails is a change to this spec, never a quiet `no`.
3. The validator (settled): a manifest with `"contract": "1.5"` needs `living-legends` at `>=1.3.0`, or it fails with
   `LivingTest.csproj: dependencies: expected living-legends at >=1.3.0 (contract 1.5: item models, the hip, colliders,
   mod links and camp packs came with it), found <found>` (one line, `<file>` being the mod's project file, exit code
   1). It passes on `>=1.3.0`. Contracts 1.0 to 1.4 keep the checks they have. A mod that uses any 1.5 part asks for
   `"1.5"` (`Legends.Supports("1.5", Id)`) and the capability it uses (`Legends.Has("links")`, and so on).
4. The shares list (Q8): `legends.module.json` gains an optional top-level `shares`, a list of
   `{ "name", "kind", "for" }` with `words` for a word value, one entry per value the mod shares in code. The validator
   checks the form only (never the mod's code), in the existing `<file>: <field>: expected <format>, found <value>`
   style, one line per fault:
   - not a list: `legends.module.json: shares: expected a list of shared values, found <value>`
   - an entry that isn't an object: `legends.module.json: shares[0]: expected { "name", "kind", "for" }, found <value>`
   - `name` missing or not lower-case letters, digits and hyphens: `legends.module.json: shares[0].name: expected
     lower-case letters, digits and hyphens, found <value>` (`nothing` when missing)
   - a name used twice: `legends.module.json: shares[1].name: expected a name not shared before, found <name>`
   - `kind`: `legends.module.json: shares[0].kind: expected yes-no or word, found <value>`
   - `for`: `legends.module.json: shares[0].for: expected player or world, found <value>`
   - a word value's `words`, missing or not 2 to 16 different words of lower-case letters, digits and hyphens:
     `legends.module.json: shares[1].words: expected 2 to 16 different words of lower-case letters, digits and hyphens, found <value>`
   - `words` on a yes-no value: `legends.module.json: shares[0].words: expected no words (a yes-no value has none), found <value>`
   - any other field: `legends.module.json: shares[0].<field>: expected no such field (the contract has none), found <value>`
   - a manifest with `shares` on a contract below 1.5: `legends.module.json: contract: expected 1.5 or newer (the mod
     shares values), found <contract>`.
   `module-manifest.schema.json` gets `shares` in `properties` and not in `required`: an array of objects with
   `additionalProperties` false, `required` `name`, `kind` and `for`, `kind` one of `yes-no` and `word`, `for` one of
   `player` and `world`, and a description that names contract 1.5. The schema's title says contract 1.5.

### Item models (Q1)
5. `ItemSpec.Model` (string, null by default): a `.glb` or `.gltf` path in the mod's own folder, with the same rules and
   refusals as a bed's or prop's `Model` (the refusal names `Model`). An item with a `Model` needs an `Icon` (refused,
   naming `Icon`, as a bed's is): the bag picture never comes from the model (MODDING-LIMITS). `LooksLike` is still
   required and is what the item is and does.
6. What Kiln gets: `ItemPipeline.ToKiln(string modId, ItemSpec spec)` (static, public) is the `ItemDefinition` of
   `ToKiln(spec)` with `Model` set to the GUID, as text, of the model the mod's own cook makes from that path:
   `Kiln.BlockIds.Derive(modId, "model", <path without its extension>)`, the `<mod>:model:<name>` rule of
   world-blocks.md and models.md. Without a `Model` it is null, as now. The pipeline sends items through it, with the
   registering mod's id, so a mod gives its cook step `"name": "models/proof-lantern"` and the GUIDs agree. A model
   means `clients: mod` and a model step in the mod's own `assets/cook.json`, as for a bed.
7. Where it shows (Q1): in the hand when held, and on the ground as a pickup, where Kiln draws it; its bag picture
   stays its `Icon`. Each place is a test step with a proof item (a lantern that starts from a game torch, and a
   bread), solo and on the server. A place that doesn't show goes back to the owner before release.
8. `legends test drop <mod>:<name> [player name]` (Admin, test only): puts one of that pipeline item on the ground at
   the player's feet (yours with no name) with `Spawn.Item`, so the ground look is checked without the game's drop
   rules. It answers and logs `items: dropped 1 <mod>:<name> at <player>'s feet`, or refuses with why (an unknown,
   waiting or refused item, a recipe, a bed or prop, an unknown player) and logs `items: drop '<text>' refused: <why>`.

### At the hip (Q2)
9. `Legends.Hip` (`HipModels`): `Show(string modId, EntityId player, string prop)` hangs one of that mod's own
   registered props with a `Model` of its own at the player's hip, through Kiln's attachments (a point attachment to
   the player's pelvis slot, `kiln.attachments`, services/attachments.md), not a worn look and not a vanity slot. The
   mod calls it while its item sits in its slot and `Hide(string modId, EntityId player)` when it leaves; core never
   reads the mod's slot. Both answer `(bool Ok, string Message)`, and the message is the log line:
   - `hip: <mod>:<prop> on <player>`, `hip: <mod>:<prop> already on <player>` (Kiln isn't asked again),
     `hip: <mod> off <player>`;
   - refused, with Kiln never asked: `hip: <mod>:<prop> refused: <prop> is not a registered prop of <mod>` (a bed, an
     item, a waiting or refused prop, another mod's prop, a blank mod), `hip: <mod>:<prop> refused: <prop> has no Model
     of its own`; `hip: <mod>:<prop> refused: Kiln did not attach it` when Kiln turns it down;
   - `Hide` with nothing shown: `(false, "hip: <mod> has nothing at the hip of <player>")`.
   One model per mod per player: `Show` with another prop of the same mod takes the old one off first. Two mods may
   each hang one. `HipModels.All` lists what is shown as `(ModId, Player, Prop)`.
10. Core keeps it there: while a `Show` stands, core checks each second and attaches it again within 2 seconds when Kiln
    ended the relation (a death, a reconnect, a world change), and drops it when the player leaves the world. The
    light at the hip stays the mod's own either way (Lanterns keeps its light on the hip). Held for steps D to F and T.
11. The proof (Q2): the proof mod registers `proof-lantern-hip`, a prop with the lantern's model and picture and no
    recipe, and the command `proof hip on|off [player name]` (Admin) calls `Legends.Hip.Show` and `Hide` for it, as
    Lanterns will. It answers with the hip line.

### Solid parts of a prop (Q3, Q4)
12. `PropSpec.Colliders` (`IReadOnlyList<BoxSpec>`, null by default): 1 to 16 solid boxes. `BoxSpec` is `Width`,
    `Height` and `Depth` (metres, each more than 0 and at most 32) and `X`, `Y`, `Z` (the box's centre in metres in the
    prop's own axes, as the model is drawn, each -32 to 32). Null keeps Kiln's: the box around the model.
13. Refused, naming the field, with Kiln never asked: `Colliders` on a prop without a `Model` of its own (`Colliders`),
    an empty list or more than 16 boxes (`Colliders`), a size of 0 or less, over 32 or not a number
    (`Colliders[<i>].Width`, `.Height`, `.Depth`), a centre past -32 to 32 or not a number (`Colliders[<i>].X`, `.Y`,
    `.Z`). A bed has no `Colliders` (Kiln refuses them on beds, stations and a game item's look).
14. What Kiln gets: `ToBlock(PropSpec)` puts one box in `PropBlock.Collider` and two or more in `PropBlock.Colliders`, in
    the order given (Kiln takes `Colliders` "not with `Collider`"), each a `BoxCollider` with `Size` (Width, Height,
    Depth) and `Center` (X, Y, Z). With no `Colliders` both are null, as in 1.2.
15. `legends items show` adds `; colliders <n>: <w>x<h>x<d> at <x>,<y>,<z> | ...` at the end of a prop that has them
    (numbers invariant and shortest, as its other fields), and nothing for one that doesn't, so a 1.2 prop shows as
    before.
16. The proof tent (Q3): `proof-tent` gets four boxes, a back wall, two sides and a roof, with the front left open, sized
    to its model (the builder measures the model; front is the tent's +z). Held until steps G and the walk-in in I pass.
17. Placing your own things inside a prop (Q4) is a finding, not a rule: step H notes whether a bed places inside the
    tent, and nothing fails on it. The pack puts the bedroll inside the tent itself (rule 24).

### Mod links (Q5 to Q8)
18. Is it here (Q5): `Legends.Links.IsHere(string modId)` is true when Kiln loaded the mod and core let it in, and false
    when it isn't installed, Kiln didn't load it, or core kept it off for its contract. A mod with all its switches off
    is here. `legends links here <mod id>` (everyone) answers and logs `links: <mod> is here`, `links: <mod> is not
    here: Kiln hasn't loaded it` or `links: <mod> is not here: core kept it off (it needs a newer contract)`.
19. Sharing (Q6): in its `OnLoad`, after `Legends.Supports("1.5", Id)` and `Legends.Has("links")`, a mod calls
    `Legends.Links.Share(Id, [ ... ])` with `SharedValue`s:
    - `SharedValue.YesNo(name, Func<bool> read)`: yes or no for the whole world;
    - `SharedValue.YesNo(name, Func<string, bool> read)`: yes or no for one player, by `Legends.PlayerKey`;
    - `SharedValue.Word(name, words, Func<string> read)`: one word of its own list, for the world;
    - `SharedValue.Word(name, words, Func<string, string> read)`: one word, for one player.
    A `SharedValue` has `Name`, `Kind` (`yes-no` or `word`), `For` (`world` or `player`) and `Words` (empty for yes-no).
    Names follow setting names (lower-case letters, digits and hyphens, unique in the mod); a word list has 2 to 16
    different words of the same shape. `Share` answers `(bool Ok, string Message)`: `links: <mod> shares <name>, <name>`,
    or `links: <mod> refused: <why>` naming the value and what is wrong, and then none of that call's values are shared
    (a name already shared by the mod is refused too). No numbers (Q6).
20. Reading (Q6, Q7): `Legends.Links.Read(string modId, string name, string? playerKey = null)` answers `"yes"`, `"no"`
    or the word, read live from the sharing mod's callback on the tick thread, as a setting's is. It answers null, "not
    there", and never throws, when the mod isn't here, the name isn't shared, a player value is read with no player
    key, the callback throws (logged once per value: `links: <mod>:<name> read failed: <message>`) or answers a word
    not in its list, or the game doesn't run the world (Q7: a joined game gets null; only the solo game, the host or
    the server reads). A world value read with a player key gives the world value. `ReadYesNo` answers true, false or
    null (null for a word value too). Nothing is saved (saved values come in core 1.5.0) and nothing signals a change:
    a mod asks when it needs the value.
21. `legends links [player name]` (everyone) answers and logs `links: <n> values from <m> mods`, then one line per value
    in the order shared: `<mod>:<name> yes-no world = yes` or `<mod>:<name> word (dry, wet, stormy) player = wet`,
    player values for the named player (or whoever ran it). A value that reads as null shows `= not there`.
22. The proof (Q6): the proof mod shares `proof-lit` (yes-no, per player, starts no) and `proof-weather` (word: dry,
    wet, stormy, for the world, starts dry), set by `proof lit on|off [player name]` and `proof weather dry|wet|stormy`
    (Admin), and reads through core with `proof read <mod>:<name> [player name]` (Admin), which answers and logs
    `proof: <mod>:<name> = <value>` or `proof: <mod>:<name> = not there`.

### Camp packs (Q9 to Q12)
23. A pack (Q9): `Legends.Items.Register(Id, new PackSpec { ... })`, after the props it names. `PackSpec` is `Pack` (one
    of the mod's own registered props: the pack as it is placed), `Pieces` (1 to 8 `PieceSpec`s: `Prop`, one of the
    mod's registered beds or props and not the pack, and `X`, `Y`, `Z` in metres from the pack's spot in its own axes,
    each -8 to 8, and `Facing` 0 to 360 degrees), and three callbacks: `Check` (`Func<PackPlace, string?>`, null for
    always OK), `Unpacked` and `PackedUp` (`Action<Camp>`). Refused, naming the field: `Pack`, `Pieces`,
    `Pieces[<i>].Prop`, `Pieces[<i>].X`, `.Y`, `.Z`, `.Facing`. It is recorded as kind `pack` under the pack's name with
    the pack prop's id, listed by `legends items` as `<mod>:<pack> pack 0x<id> registered`, and not counted in
    `Items: N from M mods`.
24. The swap (Q9): when a player places the pack (Kiln's `BuildEvent`, `PlaceProp`, with the pack prop's item id), core
    asks the mod's `Check` with a `PackPlace` (`PlayerKey`, `X`, `Y`, `Z`, `Facing`). A text back is a refusal: core
    takes the pack up, gives it back to that player's bag and says the text in their chat. Null: core takes the pack up
    and places each piece with `Build.PlaceProp` at the pack's spot plus its offset turned by the pack's facing (a
    turn about +y: x + X cos f + Z sin f, y + Y, z - X sin f + Z cos f), facing (f + Facing) mod 360, each one placed so
    that dismantling it gives back the pack. Then it tells the mod `Unpacked` with the `Camp` (`ModId`, `Pack`,
    `PlayerKey`, `X`, `Y`, `Z`, `Facing`, `InBase`, `Pieces` with each one's `Prop`, `X`, `Y`, `Z` and `Facing`). An
    `Unpacked` or `PackedUp` that throws is logged and changes nothing; a `Check` that throws is logged and counts as a
    refusal with `This pack can't be unpacked right now.`
25. All or nothing (Q10): when a piece won't go down, core takes up the pieces it already placed, gives the pack back to
    that player's bag, and chat says `There's no room to unpack here.` When the pack itself can't be taken up, nothing
    is placed and chat says `This pack can't be unpacked right now.`
26. Packing up (Q11): when a player picks up any piece of a camp (Kiln's `BuildEvent`, `PickUpProp`, a piece within 0.5 m
    of where core placed it), the game gives them the pack, core takes up the other pieces, forgets the camp and tells
    the mod `PackedUp`. You are never left with a loose tent or bedroll.
27. Camps are kept with the world: core keeps each camp in the world's Living Legends save (`LegendState.Camps`), so a
    camp inside a base still packs up as one after a restart. At each world start core forgets every camp that was
    placed outside a base, since the game doesn't keep props placed outside a base. Not promised: a camp outside a
    base over a restart, and a camp whose mod is turned off (lost, as every placed thing is).
28. `Legends.Packs` (`CampPacks`): `Of(string modId, string? playerKey = null)` gives that mod's camps (one player's, or
    all), so a mod can refuse a second camp in `Check`. `legends camps` (everyone) answers and logs `camps: <n>`, then
    one line per camp: `<mod>:<pack> for <player key> at <x>,<y>,<z> facing <f>, in a base|outside a base: <piece>,
    <piece>`. Logs: `packs: <mod>:<pack> unpacked for <player key>: <piece>, <piece>`, `packs: <mod>:<pack> not
    unpacked for <player key>: <why>`, `packs: <mod>:<pack> packed up by <player key>: <n> more pieces taken up`.
29. `legends test packs fail <piece number>|off` (Admin, test only): the next unpacks treat that piece as refused, so the
    all-or-nothing path is tested on purpose (`CampPacks.FailPiece`). It answers `packs: piece <n> fails until legends
    test packs fail off` or `packs: pieces place as normal`.
30. The proof pack (Q9 to Q11): `proof-pack`, a prop that places outside a base too (hand recipe, 1 Twigs), and its
    `PackSpec`: `proof-tent` at 0,0,0 facing 0, `proof-bedroll` inside it at 0,0,0.2 facing 0, `proof-campfire` 4 m in
    front at 0,0,4 facing 0. Its `Check` refuses a player who already has a camp with `You already have a camp set up.`
31. Recipes that use things up (Q12): the proof mod adds `LegendsProof_UsesBedroll_Recipe` (hand: 1 of its own bedroll,
    by the name Kiln gives the block's item, `legends-items-proof.proof-bedroll`, makes 1 `LegendsProof_SpoiledThing`)
    and `LegendsProof_UsesBundle_Recipe` (hand: 1 `LegendsTest_Bundle`, the stand-in mod items-test's item, makes 1
    `LegendsProof_SpoiledThing`). CONTRACT.md says a recipe input may be one of the mod's own placeable things or
    another Living mod's item, and that core 1.3.0's test is the first to try it; until step N passes, nothing else
    says it works.

### The proof mod, docs and the older tests
32. `legends-items-proof` (worktree `proof\LegendsItemsProof`) moves to `0.2.0-test.<next>` and depends on
    `living-legends >=1.3.0-test.1`. Under `Legends.Supports("1.5", Id)` it adds rules 7, 11, 16, 22, 30 and 31:
    `LegendsProof_Lantern` (GUID 52423ab7-e2ff-440e-96d9-4cdb4fc10b8f, starts from a game torch, `models/proof-lantern.glb`,
    `icons/proof-lantern.png`), `LegendsProof_Bread` (GUID 494b68ee-107b-41ba-8fcc-58628b67ff86, starts from
    `Food_WheatProduct_Bread`, `models/proof-bread.glb`, `icons/proof-bread.png`), `proof-lantern-hip`, the tent's
    colliders, the shared values and its commands, `proof-pack` and its `PackSpec`, and the two recipes (GUIDs
    1842792b-09df-47d3-818a-7756e8fa5bce and 0be39522-2897-4569-b68b-3ae5192433d4). The two new models are simple
    glTFs the builder makes, each with a model step in `assets/cook.json`, shipped with their cooked files as the
    bedroll's are (kiln-cook-readonly-materials). Everything it had in 1.2 stays as it was.
33. `integration\CONTRACT.md` becomes contract 1.5: its title, "core 1.3.0 the first that keeps 1.5", and sections for
    each part with the examples above: an item `Model` (and that its hand and ground looks are what core 1.3.0's test
    showed), `Colliders` and `new BoxSpec`, `Legends.Hip.Show`, `Legends.Links.Share` with `SharedValue.YesNo` and
    `SharedValue.Word`, `Legends.Links.IsHere` and `Legends.Links.Read`, `new PackSpec` and `new PieceSpec`, `shares`
    in "Describe the mod", and `>=1.3.0` in "Depend on core". "Not in 1.4" becomes "Not in 1.5" and loses "no
    colliders of your own". The three warnings stay (recipes listed whenever, nothing kept outside a base, a mod turned
    off loses its placed things). `integration\api-surface.json` is regenerated from the built core and says contract
    1.5.
34. Player guide (`core\package\README.md`, "## Player guide", the kit's one guide): a new numbered section whose heading
    names 1.3.0, in plain words with no code names: Living mods' own models in your hand and on the ground and at your
    hip, tents you walk into, a camp pack that unpacks where you place it and packs up when you pick up any piece,
    `There's no room to unpack here.`, a camp outside a base gone after a restart, a camp lost when its mod is turned
    off, and `legends camps` and `legends links` in its commands. The README's title says 1.3.0.
35. `CHANGELOG.md` `## [Unreleased]` keeps the provides line and adds, under `### Added`, lines for players (models of a
    mod's own, tents you walk into, camp packs) and lines that start "For mod makers:" naming contract 1.5,
    `ItemSpec.Model`, `PropSpec.Colliders`, `Legends.Hip`, `Legends.Links`, `PackSpec` and the `shares` list.
    `WhatsNewNotes.Lines` is rewritten for 1.3.0 (models, walk-in tents, camp packs, and a "For mod makers:
    integration contract 1.5" line).
36. `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` (house rule) gets a 1.3.0 line and a row for `legends links`,
    `legends links here`, `legends camps`, `legends test drop`, `legends test packs` and the proof's `proof lit`,
    `proof weather`, `proof read` and `proof hip`, and the new `legends contract` answer.
37. Older tests moved on with the numbers in this spec (the Spec interviewer changed them before approval; the build
    changes no test and must make them pass). Only their pins changed: contract `"1.4"` became `"1.5"`, core and
    What's new `"1.2.1"` became `"1.3.0"` (`Core120FixTests.VersionAndDocsSayWhatChanged` now `StartsWith`, so a test
    build passes), `Supports("1.5")` false became true and `"1.6"` false, `api-surface.json` and CONTRACT.md say 1.5,
    the KILN-COMMANDS contract answers start `contract: 1.5; items: yes`, `ManifestSchemaHasTheAgreedFields` has
    `shares` among the fields and not required, `ValidatorRefusesANewerContract` uses `"1.6"`, and
    `ProofModHasBedrollTentAndCampfire` wants the proof's dependency at `>=1.3.0`. The moved tests: `Core102Tests`
    `CoreIs102OnKiln33_4`, `ContractIsOnePointZero`, `ManifestSchemaHasTheAgreedFields`, `ValidatorRefusesANewerContract`,
    `BriefIsWrittenToDistAndPrinted`, `ApiSurfaceMatchesTheBuiltCore`; `Core103Tests` `ContractIs11AndAcceptsOldMods`,
    `ApiSurfaceListsNewTypes`; `Core104Tests` `ContractIs12AndAcceptsOldMods`, `ApiSurfaceListsIntensityTypes`,
    `DocsDescribeLinked`; `Core110FixTests.VersionIs110`; `Core110Tests` `ContractIs13WithItems`,
    `ApiSurfaceListsItemTypes`, `DocsDescribeItems`; `Core120FixTests.VersionAndDocsSayWhatChanged`;
    `Core120SettingsTests.VersionAndDocsSayWhatChanged`; `Core120Tests` `ContractIs14WithProps`,
    `ApiSurfaceListsPropTypes`, `DocsDescribeProps`, `ProofModHasBedrollTentAndCampfire`. The template's and the proof's
    own `Supports("1.4", Id)` stay as they are.

### The shape the offline tests reach
38. The new members, which the tests find by name (types in `LivingLegends.Api` unless said; a missing one reads
    `missing: <what>`, as in every core spec):
    - `ItemSpec.Model`; `static ItemDefinition ItemPipeline.ToKiln(string modId, ItemSpec spec)`.
    - `BoxSpec` (`X`, `Y`, `Z`, `Width`, `Height`, `Depth`, doubles, init setters); `PropSpec.Colliders`
      (`IReadOnlyList<BoxSpec>?`).
    - `HipModels(ItemPipeline items, Func<string, EntityId, uint, bool> attach, Func<string, EntityId, bool> detach)`
      (any visibility): `attach(modId, player, propId)` is Kiln's attach and answers whether Kiln took it, `detach(modId,
      player)` takes that mod's model off. `Show`, `Hide` and `All` as rule 9, `<player>` being the `EntityId` as text.
      `Legends.Hip` is one.
    - `SharedValue` with the four factories of rule 19; `ModLinks(Func<string, bool> isLoaded, Func<string, bool> keptOff,
      Func<bool> runsWorld)` (any visibility): `Share(string, IReadOnlyList<SharedValue>)`, `IsHere(string)`,
      `Here(string)` (the `legends links here` line), `Read(string, string, string?)`, `ReadYesNo(string, string,
      string?)`, `List(string? playerKey)` (the `legends links` answer, lines joined by `\n`) and a settable
      `Log` (`Action<string>?`). `Legends.Links` is one.
    - `PackSpec`, `PieceSpec`, `PackPlace` (`PlayerKey`, `X`, `Y`, `Z`, `Facing`), `Camp` and `CampPiece` (settable
      properties, so the world's save keeps them), `ItemPipeline.Register(string, PackSpec)`.
    - `CampPacks(ItemPipeline items, List<Camp> camps, Func<string, string, string, double, double, double, double, bool>
      place, Func<string, string, double, double, double, bool> removeAt, Func<string, string, string, bool> giveBack)`
      (any visibility): `place(modId, piece, pack, x, y, z, facing)` places a piece that dismantles into the pack,
      `removeAt(modId, prop, x, y, z)` takes up that mod's prop standing within 0.5 m of the spot, `giveBack(playerKey,
      modId, pack)` puts one pack in the player's bag. Members: `Unpack(string modId, string pack, string playerKey,
      double x, double y, double z, double facing, bool inBase)` and `PickedUp(string playerKey, double x, double y,
      double z)`, each answering `(bool Ok, string Message)` (the chat line when a swap fails, the log line otherwise),
      `Of(string, string?)`, `WorldStarted()` (how many camps it forgot), `FailPiece` (`int?`), `List()` (the `legends
      camps` answer) and `Log`. `Legends.Packs` is one, over `LegendState.Camps` (`List<Camp>`).

## Known Kiln limits
Read 2026-12-24 in EnshroudedModKit main `docs/kiln-capability-index.md` and `docs/kiln-update-33.28.md`, Kiln
frostdev-ops/kiln main (`docs/kiln/modding/world-blocks.md`, `item-blocks.md`, `models.md`, `controlled-creatures.md`,
`services/attachments.md`, `services/build.md`, `services/gameplay.md`), and the Kiln 0.2.0-dev.33.4 XML docs core builds
against (33.28 on the game; the dedicated server is on 33.16). Each held part comes back to the owner if its step fails.
- Item models (Q1): documented, not yet seen in a client through core. `ItemDefinition.Model` (Kiln.Content): "a model
  GUID sets the equipment model only". item-blocks.md and `VisualBlock.Model`: an item other than a food keeps the held
  model of the game item it starts from, so a model alone may show on the ground only; a food shows a model of its own
  in the hand only with `VisualBlock.Carry` (Kiln 0.2.0-dev.33.28, blocks only), which core's items (through
  `NewContent`, SDK 33.4) don't have, and the server is on 33.16. So the bread in the hand (step B) is expected not to
  show; it is recorded, not hidden. Held for steps B, C and S.
- At the hip (Q2): documented, not yet seen in a client. services/attachments.md: point attachments take props, need
  the `attachments.slot` capability and "a live initialized slot"; "Live ... rendering at a point are not yet checked in
  a game client"; controlled-creatures.md's research run: "Client joint rendering still needs observation". Whether the
  player's pelvis is such a slot, and whether an attached prop bumps the player, is untried. A relation is transient
  (death, reconnect, world change end it), which rule 10 answers. Hands-Free Lantern (Nexus 235, ShroudForge, single
  player) shows the game can draw a lantern on the belt; core uses Kiln's attachments, not that route. Held for steps D
  to F and T.
- Colliders (Q3): documented since 33.4 and on main (world-blocks.md "Its collision", "Several boxes";
  `PropBlock.Colliders`): boxes only, at most 16, only on a prop with a model of its own, at most 32 m a side. "Not
  proven with a client: a cooked prop model drawn, the cursor's ghost, and bumping into its box or boxes." Held for
  steps G and I.
- Placing inside a prop (Q4): never tried. world-blocks.md: the cursor's room box and the item's placement collider
  "stay one: the box around them all, unless `Placement.Size` says otherwise" (that is the tent's own placing).
  Whether other things place inside the tent's open space is step H's finding.
- Camp packs (Q9 to Q11): documented, none tried by us in a game. `BuildEvent` is reported after the game placed the
  pack and can't be cancelled (Kiln.Gameplay); its `Target` names the prop only for a pick-up, so core finds the pack at
  the event's `Position`. `Build.PlaceProp`'s item is "what dismantling gives back" (services/build.md); it refuses in
  a zone, a base, at a flame altar or by a handler, but whether it refuses a spot something already stands on is not
  documented (step M's finding; step L forces a failure). services/build.md, seen on servers 27054986 and 27094742:
  "props placed outside a base are not kept" over a restart. Held for steps I to M, U and V.
- Recipes that use a mod's own placeable thing or another mod's item (Q12): untried; held for step N.
- A mod turned off loses its placed things on a world you host (MODDING-LIMITS, core 1.1.0-test.1), camps included.

## Out of scope
- `Placement.Size` on a prop (documented by Kiln; the next thing to try if step H finds the tent's outline blocks
  placing inside).
- A food's model in the hand through `VisualBlock.Carry` (core's items would have to move to Kiln blocks on 33.28).
- The vanity-slot worn look (`WornAttach.Pelvis`) for the hip (Q2), and the hip light, which stays Lanterns' own.
- Shared values for joined games (Q7), numbers as values (Q6), saved values (core 1.5.0), and any signal when a value
  changes.
- Keeping a camp outside a base over a restart, or keeping placed things when their mod is turned off.
- Lethargy's tent boxes, pack layout and comfort numbers, Lanterns' slot and Larder's foods: their own specs.
- `module-template.md` (it stays a contract 1.4 example) and the `provides` part (spec core-1.3-provides).
- Adding these limits to MODDING-LIMITS.md and EnshroudedModKit's docs: the lead's and the release's.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- ContractIs15WithTheNewParts: Contract 1.5, Supports 1.0 to 1.5 and not 1.6 or 2.0, version 1.3.0, Has the seven names and nothing else, What's new 1.3.0
- ContractAnswerNamesEveryPart: the `legends contract` answer of rule 2 is in core's sources and in KILN-COMMANDS.md
- ItemModelGoesToKilnAsTheCooksGuid: ToKiln(modId, spec) sets Model to BlockIds.Derive(mod, "model", path without extension); the pipeline sends it with the mod's id; no Model gives null
- ItemModelPathAndIconAreChecked: bad model paths are refused naming Model, a model without an icon naming Icon, and Kiln is never asked
- TestDropCommandIsThere: `legends test drop` is Admin, takes <mod>:<name> and [player name], and its log line is in core
- HipShowsOnlyTheModsOwnModelledProp: Show hangs a registered prop with its own model and answers the line; another mod's prop, a bed, an item, a prop with no model and a refused prop are refused before Kiln; Kiln refusing is said
- HipIsOneModelPerModPerPlayer: Show again is already on, another prop of the mod takes the old off first, two mods each keep one, Hide takes it off and Hide with nothing is refused
- PropCollidersGoToKilnAsBoxes: one box goes to Collider, two or more to Colliders in order, with Size and Center; none leaves both null
- PropCollidersAreChecked: colliders without a model, none, 17, bad sizes and centres are refused naming the field; 16 boxes at the bounds pass; a bed has no Colliders
- ShowListsColliders: `legends items show` adds the colliders field for a prop that has them and nothing for one that doesn't
- IsHereMeansLoadedAndLetIn: loaded and let in is here; not loaded and kept off are not, with the three `legends links here` lines
- ShareChecksNamesAndWords: good values share with the line; bad names, repeats, short or bad word lists and a name shared before are refused and share nothing
- ReadAnswersLiveOrNotThere: yes/no and words read live; a missing mod, name or player key, a throwing callback (logged once), a word off the list and a joined game read as null
- LinksListShowsEveryValue: `legends links` lines of rule 21, with not there
- LinksCommandsAreThere: `legends links` and `legends links here` exist for everyone
- PackRegistersAgainstTheModsOwnProps: a pack is kind pack with its prop's id, listed and not counted; a pack or piece that isn't the mod's registered prop, too many pieces and bad offsets are refused naming the field
- PiecesTurnWithThePack: each piece goes to the pack's spot plus its offset turned by the pack's facing, facing added, and dismantles into the pack
- UnpackIsAllOrNothing: a piece Kiln refuses, or FailPiece, takes up what was placed and gives the pack back with the exact chat line; a pack that can't be taken up places nothing
- CheckCanRefuseAndIsTold: Check's text refuses and gives the pack back; Unpacked and PackedUp hear the camp; a throwing callback changes nothing
- PickingUpAPiecePacksUpTheCamp: a pick-up near a piece takes up the others and forgets the camp; elsewhere does nothing
- CampsOutsideABaseAreForgottenAtStart: WorldStarted forgets camps outside a base and keeps those inside; LegendState has Camps
- CampsListAndPackCommandsAreThere: `legends camps` lines of rule 28; `legends camps` for everyone and `legends test packs` Admin
- ValidatorWantsCore130ForContract15: a contract 1.5 manifest on >=1.2.0 fails with rule 3's line; on >=1.3.0 it passes
- ValidatorChecksShares: a good shares list passes on 1.5; the exact lines of rule 4 for each fault, and shares on contract 1.4
- SchemaDescribesShares: shares is an optional list of { name, kind, for, words } with the agreed values, and the title says 1.5
- ProofModHasThe130Parts: the proof depends on >=1.3.0, ships the new models, pictures and cook steps, and registers the lantern, bread, hip prop, tent colliders, shared values, pack and recipes with their commands
- DocsDescribe130: CONTRACT.md is contract 1.5 with each part, "Not in 1.5" and no "no colliders of your own"; api-surface.json lists the new types; KILN-COMMANDS.md lists the new commands
- PlayerGuideCovers130: the guide's 1.3.0 section in plain words, with no code names
- ChangelogAndWhatsNewSay130: the Unreleased lines for players and mod makers, and What's new for 1.3.0

Older tests moved in this spec (rule 37), which fail now on the old numbers and must pass after the build:
- CoreIs102OnKiln33_4: core is 1.3.0
- ContractIsOnePointZero: Contract is 1.5
- ManifestSchemaHasTheAgreedFields: the schema's fields include shares, not required
- BriefIsWrittenToDistAndPrinted: the brief's first line says contract 1.5
- ApiSurfaceMatchesTheBuiltCore: api-surface.json says contract 1.5
- ContractIs11AndAcceptsOldMods: Contract 1.5, 1.6 refused, core 1.3.0
- ApiSurfaceListsNewTypes: api-surface.json says contract 1.5
- ContractIs12AndAcceptsOldMods: Contract 1.5, Supports 1.0 to 1.5, 1.6 refused, core 1.3.0
- ApiSurfaceListsIntensityTypes: api-surface.json says contract 1.5
- DocsDescribeLinked: CONTRACT.md is contract 1.5
- VersionIs110: core 1.3.0 and Contract 1.5
- ContractIs13WithItems: Contract 1.5, Supports 1.0 to 1.5, 1.6 refused, core and What's new 1.3.0
- ApiSurfaceListsItemTypes: api-surface.json says contract 1.5
- DocsDescribeItems: CONTRACT.md is contract 1.5 and KILN-COMMANDS.md has the 1.5 answer
- VersionAndDocsSayWhatChanged: core 1.3.0 (in Core120FixTests, with Contract 1.5, and in Core120SettingsTests)
- ContractIs14WithProps: Contract 1.5, Supports 1.0 to 1.5, 1.6 refused, core and What's new 1.3.0
- ApiSurfaceListsPropTypes: api-surface.json says contract 1.5
- DocsDescribeProps: CONTRACT.md is contract 1.5 and KILN-COMMANDS.md has the 1.5 answer
- ProofModHasBedrollTentAndCampfire: the proof depends on >=1.3.0

`Core102Tests.ValidatorRefusesANewerContract` moved too (to "1.6") but passes before and after, so it isn't listed.
Every other existing test must pass unchanged.

### In game
Run on the dedicated server (Kiln 0.2.0-dev.33.16) and on the PC (33.28), each with core 1.3.0-test.N and
legends-items-proof 0.2.0-test.N, and `legends test items on` set on both before they start.
- Load: kiln.log shows living-legends 1.3.0-test.N and Faults 0, `items: stand-in items-test registered at load (test switch on)`, and `items: legends-items-proof:<name> registered 0x` for LegendsProof_Lantern, LegendsProof_Bread, proof-lantern-hip, proof-pack (prop and pack), LegendsProof_UsesBedroll_Recipe and LegendsProof_UsesBundle_Recipe, and `links: legends-items-proof shares proof-lit, proof-weather`.
- `legends contract` logs `contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes`.
- `legends items` logs `legends-items-proof:proof-pack pack 0x` and `registered`.
- `legends items show legends-items-proof:proof-tent` logs `; colliders 4: `.
- `legends links here legends-items-proof` logs `links: legends-items-proof is here`; `legends links here living-nothing` logs `links: living-nothing is not here: Kiln hasn't loaded it`.
- `legends links` logs `links: 2 values from 1 mods`, `legends-items-proof:proof-lit yes-no player = not there` and `legends-items-proof:proof-weather word (dry, wet, stormy) world = dry`.
- `legends camps` logs `camps: 0`.
- `legends test packs fail 2` logs `packs: piece 2 fails until legends test packs fail off`; `legends test packs fail off` logs `packs: pieces place as normal`.
- kiln.log has no line that proof-lantern's or proof-bread's model isn't cooked, on the server (after `kiln cook`) and on the PC.

### Your steps
Part 1, on the dedicated server, joined from your PC (both have core 1.3.0-test.N and legends-items-proof 0.2.0-test.N; before they start the lead fires `legends test items on` on the server and in your game).
A. The lead fires on the server: `legends contract`, then `legends items`. PASS: the contract line of rule 2; the list has the lantern, the bread, proof-lantern-hip, proof-pack as a prop and as a pack, and both new recipes, each registered.
B. A model in your hand. The lead fires: `legends items give legends-items-proof:LegendsProof_Lantern 1 <your character>`, then `legends items give legends-items-proof:LegendsProof_Bread 1 <your character>`; you put each on your hotbar and hold it. PASS: both bag pictures are the proof's own; the lantern in your hand is the proof lantern's model, not the torch's. For the bread, say what is in your hand (its own model, the game's bread or nothing): Kiln's docs say nothing shows on this core, so it is recorded. Screenshot each.
C. A model on the ground. The lead fires: `legends test drop legends-items-proof:LegendsProof_Lantern <your character>`, then `legends test drop legends-items-proof:LegendsProof_Bread <your character>`. PASS: each lies at your feet as its own model, and picking it up puts it in your bag with its own picture. Screenshot.
D. At your hip. The lead fires: `proof hip on <your character>`. PASS: the proof lantern hangs at your hip and stays there as you walk, run, jump and turn; you don't bump into it; kiln.log has `hip: legends-items-proof:proof-lantern-hip on `. Screenshot from the side.
E. It comes back after you rejoin. No command: leaving the server and joining again is what's tested. PASS: within a few seconds of joining, the lantern is at your hip again.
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
S. Models solo. The lead fires: `legends items give legends-items-proof:LegendsProof_Lantern 1`, then `legends test drop legends-items-proof:LegendsProof_Lantern`; you hold one and look at the other. PASS: as B and C for the lantern.
T. The hip solo. The lead fires: `proof hip on`, then after you have walked about, `proof hip off`. PASS: as D and F.
U. A camp in your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1`; you place it inside your base, quit to the desktop, start the game and load the world (the restart is what's tested); then the lead fires `legends camps`; you pick up the bedroll; the lead fires `legends camps` again. PASS: the camp still stands after the restart and is listed `in a base`; picking up the bedroll takes up the tent and campfire, gives one Proof Pack, and the second answer is `camps: 0`.
V. A camp outside your base over a restart. The lead fires: `legends items give legends-items-proof:proof-pack 1`; you place it outside your base, quit to the desktop and load the world again; the lead fires `legends camps`. PASS: the camp is gone (the game's rule, as CONTRACT.md says) and `camps: 0`.

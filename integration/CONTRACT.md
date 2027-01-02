# Living Legends integration contract 1.6

What a Living mod may count on from Living Legends core, and what core asks of it in return. Core 1.0.2 is the first
core that keeps contract 1.0, core 1.0.3 the first that keeps 1.1, core 1.0.4 the first that keeps 1.2, core 1.1.0 the
first that keeps 1.3, core 1.2.0 the first that keeps 1.4, core 1.3.0 the first that keeps 1.5, core 1.4.0 the first
that keeps 1.6. Each one only adds to the one before: a mod built for 1.0 to 1.5 runs on a 1.6 core unchanged.

## The only door

A Living mod talks to core through the public types in the `LivingLegends.Api` namespace of core's exported
`LivingLegends.dll`, and nothing else: not core's other types, not its files, not its ModValues by name.
`integration\api-surface.json` lists every public type and member in that namespace; it is generated from the built
core, so it is always what the DLL really has.

## Ask first

The first thing a Living mod does in `OnLoad` is ask:

```csharp
if (!Legends.Supports("1.4", "<your mod id>")) return;
```

Ask for the lowest contract the mod needs: `"1.0"` for a mod with only switches, `"1.1"` for one that uses choices,
numbers or text lists, `"1.2"` for one with its own intensity, `"1.3"` for one that adds items, `"1.4"` for one that
adds props or uses the bed fields 1.4 brought, `"1.5"` for one that uses an item model, the hip, colliders, mod links
or a camp pack, `"1.6"` for one that reads a player's own side, sets a flag for a player who is away, speaks at
a priority or on a condition, groups its settings or reads the survivor keys.

When the answer is false, the mod registers nothing (no welcome steps, no settings, no commands, no events) and stays
off. Core tells the host once, in chat and as a warning in kiln.log:
"`<your mod id>` needs Living Legends contract `<n>`; this core has `<core's>`, so it stays off."

A core supports a contract with its own major number and a minor number no higher than its own: core with 1.5 runs a mod
built for 1.0, never one built for 2.0. `Legends.Contract` is the contract this core keeps. `Legends.Has(name)` answers
whether a capability beyond the contract is there: in 1.6 `items`, `props`, `item-models`, `hip-models`, `colliders`,
`links`, `packs`, `story`, `player-lines`, `speech-priority`, `setting-groups`, `villager-keys` and `setting-labels`
are true, and every other name false. A mod that uses a 1.5 part asks for the contract and for that part:
`Legends.Supports("1.5", Id) && Legends.Has("links")`, and a 1.6 part the same way:
`Legends.Supports("1.6", Id) && Legends.Has("story")`. `legends contract` answers
`contract: 1.6; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes; story: yes; player-lines: yes; speech-priority: yes; setting-groups: yes; villager-keys: yes; setting-labels: yes`.

## Settings

A mod's block on the Living Legends page holds its settings, in the order it registers them. Each one has a name, a
kind, and read and write callbacks; core calls them on the tick thread, from the page, the welcome and
`legends set <mod>:<name> <value>`.

```csharp
Legends.Settings.Register(Id, "Living Lethargy",
[
    Setting.Switch("enabled", () => config.Value.Enabled, on => { config.Value.Enabled = on; config.Save(); }),
    Setting.Choice("rested", ["light", "deep", "full"], () => config.Value.Rested, s => { config.Value.Rested = s; config.Save(); }),
    Setting.Number("days", 1, 10, 1, () => config.Value.Days, d => { config.Value.Days = d; config.Save(); }),
    Setting.TextList("coffee", () => config.Value.Coffee, list => { config.Value.Coffee = [.. list]; config.Save(); }),
]);
```

| Kind | Factory | On the page | As text (`legends set`, `Settings.Get`) |
|---|---|---|---|
| switch | `Setting.Switch(name, read, write)` | a tick box | `on` or `off` |
| choice | `Setting.Choice(name, states, read, write)` | a dropdown | one of the states (any case on the console) |
| number | `Setting.Number(name, min, max, step, read, write)` | - and + buttons | `2.5`, from min to max on a step from min |
| text list | `Setting.TextList(name, read, write)` | one text box | names separated by commas: `latte, flat white` |

A text-list name is letters, digits, spaces, `-`, `_` and `'`. Core checks every value before it calls write: a state
that isn't in the list, a number outside min to max or off its step, or a list with a bad or empty name is refused. The
old value stays, write is not called, and kiln.log has one line, `options: refused <mod>:<name> '<value>': <why>`.
Nothing is clamped.

`Settings.NamesOf`, `KindOf`, `Get`, `TrySet` and `SetFromCommand` read and set them by name, with the same checks.
The 1.0 call, `Register(modId, title, switchNames, read, write)`, still works and makes switches. A joined player sees
the host's values as text, with no controls.

A welcome step can show some of its mod's settings under its text, with the same controls as the page:

```csharp
Legends.Walkthrough.Add(Id, "rest", "Pick how deep rest goes.", null, ["rested", "days"]);
```

A change in the welcome is the same change as on the page. `Walkthrough.SettingsOf(modId, stepId, isLoaded)` gives a
step's names.

## Intensity

The shared intensity sits at the top of the Living Legends page: Gentle, Normal or Harsh, Normal until the player picks
one, saved per world. Off is no step since core 1.0.4: a mod turns off with its own switch. `Intensity.Off` stays in the
enum, still 0, so mods built for 1.0 and 1.1 load; a world saved Off reads as Normal. `Legends.Intensity` is the shared
step (Off only while no core runs).

From contract 1.2 a mod can have its own intensity: Linked, Gentle, Normal or Harsh (`IntensityChoice`). Linked follows
the shared step. The mod keeps its choice in its own per-world settings (`Config.RegisterWorld`), starting on Normal,
and hands core read and write:

```csharp
Setting.Intensity(() => world.Value.Intensity, choice => { world.Value.Intensity = choice; world.Save(); }),
```

Its name and kind are both `intensity`, and the mod's block starts with it wherever it is in the list. The page shows it
as a dropdown, "Linked (Normal)" while linked, with the shared step in brackets. `legends set <mod>:intensity linked`
and `legends intensity <mod> harsh` set it with the same checks; Off, or anything else, is refused and write is not
called. "Link every mod" (and `legends intensity link-all`) writes Linked into every mod not linked yet.

- `Legends.IntensityOf(Id)` is the step the mod runs on: its own, or the shared one when it is Linked. A mod with no
  intensity of its own (built for 1.0 or 1.1) gets the shared step.
- `Legends.IntensityChanged` is raised on the tick thread with the new shared step each time it changes, so a linked
  mod can reset its numbers at once. Setting the step it already has, or a refused one, raises nothing. A handler
  that throws is named in core's log, and the other mods still hear it.
- Core reads the mod's choice with its read callback whenever it needs it, and never writes it at load: a world that
  saved a step keeps it.

## Items

From contract 1.3 a mod adds its items and recipes through core, never with `Content.Items.Register` of its own. Core
checks each one, registers it with Kiln at once, logs one line for it and lists it with `legends items`. Register in
`OnLoad`, after the contract and the capability:

```csharp
if (!Legends.Supports("1.3", Id) || !Legends.Has("items")) return;

Legends.Items.Register(Id, new ItemSpec
{
    Guid = Guid.Parse("<a new GUID>"),                            // fixed forever: saved stacks find the item by it
    Name = "LivingLethargy_Rope",
    LooksLike = "Material_T1_Twigs",                              // the game item it copies: model, picture, behaviour
    DisplayName = "Rope",
    Description = "A coil of rope.",
    Icon = "icons/rope.png",                                      // a PNG in your mod's folder, or null for the copy's
});
Legends.Items.Register(Id, new RecipeSpec
{
    Guid = Guid.Parse("<another new GUID>"),
    Name = "LivingLethargy_Rope_Recipe",
    Station = "hand",                                             // or a game workshop, "0x6b8247d6"
    Inputs = [("Material_T1_Twigs", 2)],
    Outputs = [("LivingLethargy_Rope", 1)],
    Switch = "camping",                                           // one of your switches, or null for always
});
```

- **An item** (`ItemSpec`) is `Guid`, `Name`, `LooksLike`, `DisplayName`, `Description` and `Icon`. Core hands them to
  Kiln unchanged, `LooksLike` as the clone's base: a copy of a food or potion keeps its effect. Its Kiln id is the
  FNV-1a of the GUID, so it is the same in every save, on every PC. An item registers whenever its mod is installed,
  switch or no switch. Warning: when a mod is taken out, Kiln keeps only bag stacks, which wait as `[Missing: ...]`
  and come back with the mod. On a self-hosted world, its stacks in chests and its placed blocks (a bed) are lost for
  good (a Kiln limit, reported). Tell players to keep your mod installed while its
  things are in chests or placed.
- **A recipe** (`RecipeSpec`) is `Guid`, `Name`, `Station` (`hand`, or `0x` and 8 hex digits for a game workshop),
  `Inputs` and `Outputs` (1 to 32 each, counts 1 to 65535) and `Switch`. It is always unlocked. One with a `Switch`
  waits until that switch of the mod is on, then goes to Kiln once; turning the switch off takes it away at the next
  game start, since Kiln keeps a definition for the life of the process.
- **A name** is 3 to 64 letters, digits and underscores, starting with a letter. Start it with your mod's name.
- Core refuses, with the reason and without asking Kiln: an empty GUID, a bad name, a blank `LooksLike` or
  `DisplayName`, a bad station or list, a GUID another mod (or another of your names) has, a name another item or
  recipe has, and a GUID Kiln already has from a mod that registered it itself. The same item handed over again is
  `already registered`. Kiln's own refusals are recorded the same way, and the next registration still works.
- `Register` answers `(bool Ok, string Message)`, and the message is the log line:
  `items: <mod>:<name> defined 0x<id>` (Kiln took the definition; no world has it yet), `already registered 0x<id>`,
  `waiting: switch <mod>:<switch> is off` or `refused: <why>`. `Legends.Items.All` has an `ItemRecord` per thing;
  `Summary` is the page's `Items: N from M mods`.
- What a world has comes from Kiln, from core 1.3.0: once a world runs, the log says
  `items: <mod>:<name> registered 0x<id> in server` (a solo world or a host: `in server, client`), or
  `items: <mod>:<name> not registered 0x<id>: <state>: <why>` when no world has it (a `LooksLike` the game doesn't
  have, say), once per change. `legends items` says the same: `<mod>:<name> item 0x<id> registered in server` or
  `not registered: <state>`. Check these lines, not the `defined` one, before you call a thing there.
- Never change a released GUID or name: the saves keep the id.
- Core ships no items of its own: no shared cloth, rope or oil.
- `BedSpec` (`Name` in lower case with hyphens, `LooksLike` a game bed, `DisplayName`) registers a bed that is a spawn
  point and sleeps the night through, under the add-on's name in Kiln. From contract 1.4 a bed has more fields: see
  Beds and props.

## Beds and props

From contract 1.4 a mod adds props (a tent, a campfire) and gives its beds and props their own comfort, recipe, model
and picture, through the same `Legends.Items.Register`. Ask for both first:

```csharp
if (!Legends.Supports("1.4", Id) || !Legends.Has("props")) return;

Legends.Items.Register(Id, new BedSpec
{
    Name = "camp-bedroll",                                        // fixed forever: Kiln makes the id from it
    LooksLike = "Prop_Decoration_Comfort1_T0_Bed_CrudeMatress",   // the starter: what shows until the model is cooked
    DisplayName = "Bedroll",
    Description = "Sleep anywhere.",
    Model = "models/bedroll.glb",                                 // a glTF in your folder, with a step in assets/cook.json
    Icon = "icons/bedroll.png",                                   // needed with a Model
    Lies = new SpotSpec { X = 0, Y = 0.15, Z = 0, Facing = 180 }, // needed with a Model
    SkipsNight = false,                                           // left out: true, as a 1.1 bed
    Comfort = new ComfortSpec { Category = "bed", Amount = 3 },
    OutsideBase = true,
    Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [("Material_T1_Twigs", 1)] },
});
Legends.Items.Register(Id, new PropSpec
{
    Name = "camp-fire",
    LooksLike = "Prop_Decoration_Comfort2_T1_Hearth_Bonfire",
    DisplayName = "Campfire",
    Description = "Keeps the cold off.",
    Comfort = new ComfortSpec { Category = "hearth", Amount = 4, Range = 8, Warmth = 3 },
    OutsideBase = true,
    Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [("Material_T1_Twigs", 3)] },
});
```

- **A prop** (`new PropSpec`) is `Name`, `LooksLike` (a game item that places something), `DisplayName`,
  `Description`, `Comfort`, `Recipe`, `Model`, `Icon` and `OutsideBase`. It has no GUID: Kiln makes its id from the
  mod and the name, so never change a released name. It counts in `Items: N from M mods`, `legends items` lists it as
  `prop`, and `legends items give` gives it. A block name is one bed or one prop: a prop under a name one of your beds
  has is refused, and the other way round.
- **A bed** (`BedSpec`) gains `Description`, `SpawnPoint` and `SkipsNight` (each true when left out, so a 1.1 bed is
  unchanged), and the fields below.
- **Comfort** (`ComfortSpec`): `Category`, one of the game's 17 by name in any case (hearth, bed, chair, table, bench,
  throne, bathtub, sink, toilet, shower, carpet, illumination, flame, trophy, stool, kitchen, wellness), `Amount` (0
  to 10), `Range` (1 to 30 metres, 5 when left out) and `Warmth` (0 to 10, 1 when left out). Null keeps the look's own
  comfort. Only the best of a category counts near a player, as the game's rule goes. Core sets only these bounds:
  pick your own numbers.
- **A recipe** (`BlockRecipeSpec`): `Station` (`hand`, or `0x` and 8 hex digits) and `Inputs` (1 to 32 stacks,
  counts 1 to 65535, game items or your own). It becomes the block's own recipe, made once at load. That means it is
  listed whenever the mod is installed: your switch can't hold it back, unlike a `RecipeSpec`. Null: no recipe.
- **A model of your own** (`Model`): a `.glb` or `.gltf` path in your mod's folder (`models/bedroll.glb`), relative,
  with no `..`, no drive and no leading slash. Ship the glTF, add `models` and `assets` to `KilnModFolders`, and give
  it a model step in your own `assets/cook.json`, since the cook doesn't read code:
  `{ "op": "model", "gltf": "../models/bedroll.glb", "mode": "new", "materials": "gltf", "name": "models/bedroll", "stem": "bedroll" }`.
  `name` is the path without its extension, since the model's GUID follows from it; `stem` names the cooked files and
  can't hold a `/`, so the cook refuses the step without it. The launcher cooks it on each PC (`kiln cook` on a
  server). `LooksLike` is still needed. On a bed it is the starter, what shows until the model is cooked, and it brings
  the spot to lie on. A prop with a model of its own goes to Kiln without it (from core 1.3.0): a game item's look
  brings its own collision, which refuses `Colliders`, so a plain game prop brings the rest; `legends items show`
  still names it. A model means the mod is `clients: mod`.
- **A picture** (`Icon`): a `.png` path in your folder, or `item:<name>`. Needed with a `Model`, since the item's
  picture does not come from its model; otherwise null keeps the look's picture.
- **Where the player lies** (`Lies`, beds only, `SpotSpec`): `X`, `Y`, `Z` in metres from the bed's origin in its own
  axes (each -4 to 4) and `Facing` in degrees about the vertical (0 to 360, 0 is the bed's +z). Needed with a
  `Model`: a model of your own keeps the starter's spot. Null keeps the look's.
- **Outside a base** (`OutsideBase`): true lets it be placed outside a base too, false only inside one, null as the
  look places.
- **The room it needs to be placed** (`PlacingSize`, props only, `SizeSpec`): `Width`, `Height` and `Depth` in metres
  along x, y and z (each more than 0 and at most 32, Kiln's limit a side), the box that has to be free for the game to
  let it be placed. The game's ghost goes red where it isn't. Kiln centres the box on the prop's origin and has no
  field to move it, so a camp pack whose box should cover its camp sets its pieces around the pack (see Camp packs).
  Null keeps the look's own. Refused naming the field: `PlacingSize.Width`, `PlacingSize.Height`, `PlacingSize.Depth`.
- **How many hits it takes** (`PackPiece`, beds and props, false when left out): set it to true on every piece of a camp
  pack, and on nothing else. A marked piece gets 65,535 health, the most the game's field holds. An unmarked bed or prop
  with a `Model` gets 50, as much as the game's standing banner, and one without a `Model` keeps its look's own. You
  can't set any other number. See Camp packs for why a piece needs it.
- Core refuses a bad value before Kiln is asked, and the refusal names the field: `Comfort.Amount`, `Recipe.Station`,
  `Model`, `Icon`, `Lies.X`, and so on. `legends items show <mod>:<name>` answers every field core handed Kiln for a
  bed or prop.

Two things a player can lose, which core doesn't keep or put back:

- The game keeps nothing placed outside a base over a restart: a prop placed outside a base is gone the next time the
  world starts. A camp pack's camp outside a base goes the same way (see Camp packs).
- On a world you host, a mod turned off loses its placed things: the game drops them when it loads without the mod.

## An item's own model

From contract 1.5 an item can have a model of its own. Ask for `Legends.Has("item-models")`:

```csharp
if (!Legends.Supports("1.5", Id) || !Legends.Has("item-models")) return;

Legends.Items.Register(Id, new ItemSpec
{
    Guid = Guid.Parse("<a new GUID>"),
    Name = "LivingLanterns_Lantern",
    LooksLike = "Tool_Torch01",                                   // what players without your mod see in its place
    DisplayName = "Lantern",
    Model = "models/lantern.glb",                                 // a glTF in your folder, with a step in assets/cook.json
    Icon = "icons/lantern.png",                                   // needed with a Model
    Light = new HeldLightSpec
    {
        BurnSeconds = 1800,
        BurnsOutInto = "LivingLanterns_Lantern_Empty",
        Vfx = "lantern-light",                                    // a VFX block in your own blocks/*.json
        GroundModel = "models/lantern-ground.glb",                // optional: how it lies on the ground
    },
});
```

```jsonc
// blocks/lanterns.json
{ "format": 1,
  "vfx": { "lantern-light": { "light": { "radius": 14, "brightness": 3, "color": "#ffa040", "flicker": 0.1, "fadeIn": 0.5, "fadeOut": 0.5 } } } }
```

- An item with a `Model` and a `Light` goes to Kiln as an item block, not a copy of `LooksLike`, and keeps its GUID
  (Kiln's legacy identity): its game id is the FNV-1a of the GUID as before, so stacks already in saves stay the same
  item, and an item can gain a light later without losing them. `legends items give`, `legends test drop` and your
  recipes find it by its `Name` as before.
- `Model` takes the same paths and refusals as a bed's or prop's, and the refusal names `Model`. An item with a `Model`
  needs an `Icon` (the refusal names `Icon`): the bag picture never comes from the model.
- Core hands Kiln the GUID of the model your own cook makes from that path: give the cook step
  `"name": "models/lantern"` (the path without its extension) and the GUIDs agree. A model means `clients: mod`.
- **A held light** (`Light = new HeldLightSpec { BurnSeconds = ..., Vfx = "..." }`): Kiln's torch, held in the hand,
  lit, burning down. `BurnSeconds` (1 to 86400, 600 when left out, the game torch's), `BurnsOutInto` (what it becomes
  when burnt out: a game item's name or one of your items; null is the torch's burnt torch) and `Vfx`, the light
  itself: the name of a VFX block in your mod's own `blocks/*.json` (letters, digits, `_`, `.` and `-`, starting with
  a letter), or one of the game's as `game:<name>` (`game:Prop_Buildings_Lantern_01_A_Wall_On`). Its radius,
  brightness, colour and flicker are that block's. Write it in a data file, never from code: the game lists its VFX
  once, before mod code runs, so a light defined from code shows only from the next start. Kiln's light is a
  point light that shines all round, with no direction or cone, and casts no shadows, so a lantern's own walls don't
  block it. The light is also what puts your model in the hand. A `Light` needs a `Model`, and a bad value is refused naming
  the field (`Light.Vfx`, `Light.GroundModel`) with Kiln never asked; another mod's VFX (`other-mod:name`) is refused
  too. A light of your own data file means `clients: mod`.
- **On the ground** a held light core drops (`legends test drop`, `Spawn.Item`) stands as its own model-only item,
  `<Name>_Ground` (`LivingLanterns_Lantern_Ground`), which core defines beside it from `GroundModel` (a glTF in your
  folder, with its own cook step, its origin at its base so it stands up), or from `Model` when `GroundModel` is null.
  Nobody is given, crafts or sees it in `legends items`: the item's look names it as what it lies as. One a player
  drops from the bag the game's way lies as the game's torch, and picks up as itself: the torch's own pickup draws it,
  and Kiln gives a mod no way to change that (core 1.3.0-test.4 tried clearing it, which changed nothing).
- **A model without a light** stays a copy of `LooksLike`, as in 1.3.0-test.1: it keeps the starter's item entity, so
  what your mod stores on the item (Kiln's `InstanceData`) stays, and the model is set as its equipment model only: on
  the ground and in the hand it looks like its starter, as core 1.3.0-test.1 showed. An item block without a light
  would be a material, which stacks and keeps no data of its own.
- With a `Light`, `LooksLike` is only what players without your mod see in its place, and Kiln wants a game item of
  the same kind: a torch. Without a `Light` it is still what the item is and does.
- Your own recipes name a held light as before; core sends Kiln's name for the block's item, `<mod>.<Name>`. Another
  mod's recipe must name it `<mod>.<Name>` itself (`living-lanterns.LivingLanterns_Lantern`). Every other item keeps
  its `Name`.
- A food or potion keeps no model of its own in 1.5: it would have to be an item block, which can't start from a game
  food. Give it a picture of its own and leave `Model` out; it keeps its starter's effect.
- `legends test drop <mod>:<name>|<game item> [player name]` (admin, test only) puts one at a player's feet, so you can
  look at it on the ground without the game's drop rules, beside a game item dropped the same way.

## At the hip

From contract 1.5 a mod can put a body part of its own at a player's hip, in core's place `living-legends:hip` (Kiln's
places of your own, not a vanity slot). Ask for `Legends.Has("hip-models")`. The part is in your own data file, a
`bodyParts` entry with `"place": "living-legends:hip"` and a rigid look on the pelvis:

```jsonc
// blocks/hip.json in your mod
{ "format": 1,
  "bodyParts": { "lantern-hip": { "name": "Lantern (hip)", "place": "living-legends:hip",
      "look": { "model": "models/lantern-hip.glb", "attach": "Pelvis" } } } }
```

Call it while your item sits in its slot and take it off when the item leaves; core never reads your slot:

```csharp
var (ok, message) = Legends.Hip.Show(Id, player, "lantern-hip");  // the short name of your body part
Legends.Hip.Hide(Id, player);
```

- Make the part a glTF with its origin at the pelvis joint, +y up, the wearer facing +z and their right at -x, and
  build where it hangs into the model (the right of the belt is about x -0.22, y -0.15, z 0.05). `kiln cook` finds the
  look in your data file by itself: give it no step in `assets/cook.json`. The mod needs `clients: mod`.
- One hip, one thing: the place holds one mod's part at a time. `Show` with another of your parts puts it in place of
  your old one; while another mod's part is there (or one the character's save holds), `Show` is refused and the log
  says whose it is. `Legends.Hip.All` lists what core put on in this process.
- A part whose mod isn't loaded has no name core can read. `legends hip` and the refusal line call it `unknown part (mod
  not loaded): <Kiln's name> <item id>`.
- The answer's message is the log line: `hip: <mod>:<part> on <player>`, `already on`, `hip: <mod> off <player>`, or
  `refused:` and why (not a body part name, another mod's part is there, or Kiln's own reason, such as no loaded mod
  having the part). Every refusal is in core's log.
- The part is saved with the character: it is back after a rejoin or a death with nothing more to do, and it stays in
  the save (not drawn) while your mod is away. Call `Show` and `Hide` on the server's tick thread (your command, your
  tick). `legends hip` lists each player's part in core's place, who set it (`set by <mod>` or `from the character's
  save`) and whether this game draws it (`Drawn`, `Hidden`, `NotLoaded`, `NoPose`, `SceneFull`, `Unavailable`; a
  dedicated server has no client and reads `Unavailable`).
- Kiln 0.2.0-dev.33.34 or newer draws parts in places, and only for players who have Kiln. The inventory's character,
  the character creator and the barber show no parts. A character that has been in a world of an older Kiln loses what
  it wears in places.

## Solid parts of a prop

From contract 1.5 a prop with a `Model` of its own can be solid only where you say, so a player walks into a tent
through its front. Ask for `Legends.Has("colliders")`:

```csharp
Legends.Items.Register(Id, new PropSpec
{
    Name = "camp-tent",
    LooksLike = "Prop_Decoration_Ancients_Banner_Standing_01",
    DisplayName = "Tent",
    Model = "models/tent.glb",
    Icon = "icons/tent.png",
    Colliders =
    [
        new BoxSpec { X = 0, Y = 1, Z = -1.4, Width = 3, Height = 2, Depth = 0.1 },     // the back wall
        new BoxSpec { X = -1.5, Y = 1, Z = 0, Width = 0.1, Height = 2, Depth = 2.85 },  // one side
        new BoxSpec { X = 1.5, Y = 1, Z = 0, Width = 0.1, Height = 2, Depth = 2.85 },   // the other side
        new BoxSpec { X = 0, Y = 2.05, Z = 0, Width = 3, Height = 0.1, Depth = 2.85 },  // the roof; the front stays open
    ],
});
```

- `Colliders` is 1 to 16 boxes. Each `BoxSpec` is `Width`, `Height` and `Depth` (metres, more than 0 and at most 32) and
  `X`, `Y`, `Z`, the box's centre in the prop's own axes as the model is drawn (each -32 to 32). Null keeps Kiln's
  collision, the box around the model.
- Refused, naming the field, before Kiln is asked: `Colliders` on a prop without a `Model` of its own, an empty list or
  more than 16 boxes, and a bad size or centre (`Colliders[0].Width`, `Colliders[2].Z`, and so on). Beds have no
  `Colliders`: Kiln refuses them on beds.
- `legends items show <mod>:<name>` ends with `; colliders <n>: <w>x<h>x<d> at <x>,<y>,<z> | ...`.

## Mod links

From contract 1.5 a mod can ask whether another Living mod is here, and share yes/no and word values for the others to
read. Ask for `Legends.Has("links")`:

```csharp
if (!Legends.Supports("1.5", Id) || !Legends.Has("links")) return;

Legends.Links.Share(Id,
[
    SharedValue.YesNo("torch-lit", playerKey => IsLit(playerKey)),                   // one per player
    SharedValue.Word("weather", ["dry", "wet", "stormy"], () => weatherNow),          // one for the world
]);

if (Legends.Links.IsHere("living-larder")) { /* ... */ }
var lit = Legends.Links.Read("living-lanterns", "torch-lit", Legends.PlayerKey(player));  // "yes", "no", a word or null
```

- `Legends.Links.IsHere(modId)` is true when Kiln loaded the mod and core let it in (a mod with all its switches off is
  here); false when it isn't installed, Kiln didn't load it, or core kept it off for its contract.
- Share in `OnLoad`. `SharedValue.YesNo(name, read)` and `SharedValue.Word(name, words, read)` each take a world
  callback (`Func<bool>`, `Func<string>`) or a player one (`Func<string, bool>`, `Func<string, string>`, by
  `Legends.PlayerKey`). Names are lower-case letters, digits and hyphens, unique in the mod; a word list has 2 to 16
  different words of the same shape. `Share` answers `(bool Ok, string Message)`: `links: <mod> shares <name>, <name>`,
  or `links: <mod> refused: <why>`, and then none of that call's values are shared. No numbers.
- `Legends.Links.Read(modId, name, playerKey)` reads the sharing mod's callback live, on the tick thread. It answers
  null, "not there", and never throws: when the mod isn't here, the name isn't shared, a player value has no player key,
  the callback throws (logged once) or answers a word not in its list, or the game doesn't run the world (a joined game
  reads null; only the solo game, the host or the server reads). `ReadYesNo` answers true, false or null.
- Nothing is saved and nothing signals a change: ask when you need the value. List what you share in `shares` (see
  Describe the mod). `legends links [player name]` and `legends links here <mod id>` show them in a game.

## Camp packs

From contract 1.5 a mod can make a camp pack: one of its props that, placed, turns into the pieces you name, and comes
back as the pack when a player picks up any one of them. Ask for `Legends.Has("packs")`, and register the pack after the
props it names:

```csharp
Legends.Items.Register(Id, new PackSpec
{
    Pack = "camp-pack",                                           // one of your registered props: the pack as placed
    Pieces =
    [
        new PieceSpec { Prop = "camp-tent" },                       // metres from the pack's spot, in its own axes
        new PieceSpec { Prop = "camp-bedroll", Z = 0.2 },
        new PieceSpec { Prop = "camp-fire", Z = 4, Facing = 0 },
    ],
    Check = place => Legends.Packs.Of(Id, place.PlayerKey).Count > 0 ? "You already have a camp set up." : null,
    Unpacked = camp => { },
    PackedUp = camp => { },
});
```

- `Pieces` is 1 to 8, each one of your registered beds or props and never the pack, at `X`, `Y`, `Z` from the pack's
  spot (each -8 to 8) and `Facing` 0 to 360 degrees on top of the pack's. Refused, naming the field: `Pack`, `Pieces`,
  `Pieces[0].Prop`, `Pieces[0].X`, and so on. `legends items` lists it as `<mod>:<pack> pack 0x<id> registered`; it
  isn't counted in `Items: N from M mods`.
- When a player places the pack, core asks your `Check` (null: always fine). A text back refuses: the pack goes back in
  their bag and they read the text under their +XP line. Otherwise core takes the pack up and places each piece at the pack's spot
  plus its offset turned by the pack's facing, each one dismantling into the pack, then tells `Unpacked` the `Camp`.
- Give the pack a `PlacingSize` that covers the whole camp, and set the pieces around the pack (Kiln centres the box on
  it): the game's ghost then shows where the camp fits before the player places it.
- Tip: keep a pack small and centred on its biggest piece, because the game leans the ghost with the ground under the
  crosshair, and a long camp swings a long way. A fire is better as an item of its own.
- Each piece stands on its own ground: core finds the ground under the piece's spot and sets the piece on it, plus its
  `Y`. Ground more than 1 m above or below the pack's spot refuses the whole unpack: nothing is placed, the pack
  goes back in the player's bag and the player reads `The ground here is too steep to unpack.` A roof or an overhang within
  1.5 m above the pack counts as the ground, and so reads as too steep.
- Core checks for room before any piece goes down: each piece's solid boxes (`Colliders`), or its item's own placement
  box for a piece without them, standing on its ground, must be clear of rock and terrain, and of every other prop and
  wall by their solid boxes. For rock and terrain core casts a ray up through the piece's box at its middle and four corners,
  each from 0.3 m above the ground under it to the box's top; a corner whose ground is more than 1 m above or below
  the piece's is no room (a boulder's top or a hole isn't ground). The rays see rock and ground only: rock under 0.3 m
  high, or narrower than the box and standing between the five spots, isn't seen. No room refuses the whole unpack: nothing is placed, the pack goes back in the player's
  bag and the player reads `There's no room to unpack here.` The log says which piece and why. When Kiln couldn't
  measure everything near a piece, core asks each thing standing in the piece's space on its own: one whose solid boxes
  meet the space, or that Kiln can't measure, is in the way (`<name> is in the way`). The world's plants (ferns, grass,
  flowers, crops, bushes, the ones players pick twigs from too) are never in the way and may poke through a tent's floor.
  Trees and stumps are in the way, and so are tree-sized plants (palms, bamboo, cactuses), rocks and every other pickup.
  Kiln has no group for plants and the game names its trees `Scatter_` things too, so core goes by the words in the
  thing's name, and a name it doesn't know is in the way.
- When Kiln can't tell yet (the ground isn't read, the check has to wait a step), the unpack waits: nothing is placed,
  the player is told nothing, and core asks again once a second for up to 5 seconds. Then it unpacks, refuses as
  above, or gives the pack back and the player reads `Couldn't check for room here; try again.` A piece with no room, or on
  ground too steep, refuses at once whatever Kiln can't tell about another. A pack still waiting when the world's
  camps are read again, or the world ends, goes back to its player.
- A refused pack that goes back stays owed until the game confirms it is in the player's bag. A give that fails (a full
  bag, the player not in the game) is tried again once a second while a world runs. The log says `packs: <mod>:<pack> for
  <player key> still owed: the pack couldn't be put in their bag, tried again every second`, with `items: <mod>:<pack>
  not given to <player key>: <why>` once for each new reason, and `packs: <mod>:<pack> for <player key> given back` when
  it lands. A pack still owed this way when the world ends goes on the owed list below, so it comes back at the
  player's next join.
- One at a time: while a player's pack of your mod is waiting or owed, their next one is refused, even when your `Check`
  let it through. It goes back the same way, the player reads `Your last camp pack is still being sorted out; try again in a
  moment.` and the log says `packs: <mod>:<pack> not unpacked for <player key>: an earlier pack of theirs is still
  waiting or owed`.
- All or nothing: when a piece won't go down, core takes up what it placed, the pack goes back in the player's bag, and
  the player reads `There's no room to unpack here.` When the pack itself can't be taken up, nothing is placed and the player reads
  `This pack can't be unpacked right now.` A `Check` that throws counts as that refusal.
- A camp packs up from the "Pack up" prompt core puts on its first piece (press E on the tent), or with
  `legends camps pack [player name]` (admin). Core first asks Kiln whether the pack fits the player's bag (a trial give
  that changes nothing). A full bag refuses: nothing comes up and the player reads `Make room in your bag to pack up
  this camp.` When Kiln can't tell, the same with `Couldn't check your bag; try again.` Otherwise every piece still
  standing comes up, the pack goes back in the player's bag, core forgets the camp and tells `PackedUp`. Only the camp's
  own player packs it up. A piece that won't come up, or a bag that filled up meanwhile, keeps the camp listed with what
  is left, and the next try goes on from there.
- When a player picks up any piece the game's own way, the game gives them the pack, core takes up the other pieces,
  forgets the camp and tells `PackedUp`. `Legends.Packs.Of(modId, playerKey)` gives a mod's camps, one player's or all.
- Core keeps each camp with the world, so one inside a base still packs up as one after a restart. The game keeps
  nothing placed outside a base, so at each world start core forgets every camp outside a base, and its pack is owed
  back to its player: it goes in their bag at their next join, with `Your <pack name> is back in your bag.` A full bag
  keeps it owed (`Make room in your bag to pack up this camp.`) and core tries again at each join after. A pack of a
  mod that isn't here stays owed until the mod is back. On a world you host, a camp in a base is lost with its mod turned
  off, as every placed thing is. `legends camps` lists the camps, each piece marked `(stands)`, `(gone)` or
  `(can't tell)`, then one `owed: <mod>:<pack> to <player key>` line per pack owed.
- A camp's pieces can't be broken: core holds each one in Kiln's god mode, in and outside a base, and sets it again
  when a piece loads in again (a rejoin, a hot reload). Kiln refuses god mode on a piece until its first hit has landed,
  so that hit does count: mark every piece `PackPiece = true`, and it has the health to still be standing when god mode
  takes hold about a second later. The log says `could not be made unbreakable` once before a piece's first hit and
  `can't be broken now` after it. A pack with a piece you didn't mark still registers, and the log says `items:
  <mod>:<piece> is a piece of <pack> but isn't marked PackPiece, so hits can break it`. A camp that loses a piece anyway (the game, something core
  didn't see) is packed up for you once that piece reads gone 3 seconds in a row with a player near: the rest comes up,
  core forgets the camp, tells `PackedUp`, and the pack goes in the player's bag, or is owed to their next join when
  their bag is full. The player reads `Your camp lost its <piece name>, so it was packed up for you.`
- Every line core shows a player about a camp is on the game's own line under the +XP line, where pickups show, so a
  server's text chat off doesn't hide it. A game that can't draw that line gets Kiln's toast, and a player without Kiln
  gets chat (Kiln's chat fallback).

## Recipes that use your placeable things

A recipe's input may be one of your own placeable things, by the name Kiln gives the block's item
(`<mod id>.<name>`, `legends-items-proof.proof-bedroll`), or another Living mod's item by its name. Core 1.3.0's test is
the first to try it; until it passes, nothing else says it works.

## Story flags and sides

Each player has a story in each world: story flags (64-bit numbers by name, 0 when never set) and a side in the feud,
`"none"`, `"light"` or `"shadow"`. Core keeps them in the world's save under the player's key (`Legends.PlayerKey`),
with no cap on names, so a flag can be set for a player who is away. Core is the only writer:

```csharp
var key = Legends.PlayerKey(player);
var step = Legends.Flags.Get(key, "lore.step");      // 0 until set
Legends.SetFlag(key, "lore.step", step + 1);         // false while no world runs; 0 takes it out of the save
var side = Legends.SideOf(key);                       // "none", "light" or "shadow"
Legends.SetSide(key, "light");                        // false for any other side, with the reason in kiln.log
```

A flag name is lower-case letters, digits, `.`, `_` and `-`, starting with a letter (`StoryFlags.IsValidName`); a bad
one throws. `Legends.Flags.Names` lists every name a player has in the world. `Legends.Side` is the old world side,
kept for mods built before 1.6 and for old chapters; core changes it only with `legends side world`.

Core 1.3.0 kept flags as Kiln ModValues and one side per world. Each player's old flags and the world's side are
copied into their own story once, the next time they join on core 1.4.0 (or when the world's data opens with them in
it). What 1.4.0 already holds wins, and a flag cleared after the copy never comes back. Until a player's copy has run,
their flags read 0 and their side `"none"`. Core writes no ModValue for a story flag any more, so don't read
`living-legends:flag.<name>` from Kiln: it holds what 1.3.0 left.

## Lines for each player

A `when` block in a chapter (`docs\legends-format.md`) can read the player's own story: `side:<side>` is the player's
own side, `story:<flag>` holds when the flag isn't 0, `!story:<flag>` when it is 0, `story:<flag>=<n>` and
`story:<flag>>=<n>` compare it. `flag:<name>` and `!flag:<name>` still read the world's flags.

A bubble over a villager is seen by every player near him. So chatter, lines about neighbours and the goodbye bubble
use a per-player block only when it holds for every player within 40 m of that villager, and never with nobody near.
While the host's `playerlines` switch is on, a villager with a per-player block gets his greetings and goodbyes picked
by Kiln for each player (`SpeechPick.By`), Kiln clients only; a line with `{player}` is left out of those, since Kiln
shows one text in every player's game. With the switch off, greetings and goodbyes go by everyone near too.

## Speech priority

Every line through core has a priority from 1 to 10. A chapter sets it with `"priority"` on a villager (5 when left
out) and on a `when` block (the villager's when left out); a file with a priority outside 1 to 10 isn't loaded. A pool
holds only its top-priority lines that hold, and a bubble from core is never cut off by a lower one from core.

```csharp
Legends.Say("carpenter01", "The roof will hold.", 8);                 // false while a higher line of core's shows
Legends.Say("carpenter01", "Back from the Shroud?", 5, "story:lore.step>=2");
```

`Legends.DefaultSpeechPriority` is 5, and the 1.0 call `Say(villagerKey, line)` speaks at 5. A bad priority or
condition answers false, with a `say: <key> p<n> not said: <why>` line in kiln.log; neither throws. Core's own
greetings stay at Kiln's priority 5. A mod that calls Kiln's `Npcs` itself (Living Larder's hunger greetings at 10) is
outside core's ranking, and a newer `Npcs.Say` from any mod ends core's bubble whatever its priority.

## Legends.Say and talk topics

`Legends.Say` is one bubble over the copy of that villager nearest a player within 40 m, for 6 s, seen by everyone
near. It is not a talk topic. Talk topics are Kiln's `Npcs.Topics` or `dialogues` data, which a mod adds itself;
Kiln shares a villager's 16 places between mods.

## Survivor keys

`Legends.Villagers` is the table chapters use, read-only: `Legends.Villagers.KeyOf(npcId)` gives the villager key of a
game NpcId (null for none), `NameOf(key)` the survivor's name (null for an unknown key), `NpcIdsOf(key)` every NpcId
of that key (a crafter has a copy per base) and `All` the 28 keys. Nothing a mod gets back changes the table. A mod's
own NPCs have no keys yet.

## Setting groups

A long block on the Living Legends page can put its settings under headings that open and close:

```csharp
Legends.Settings.Register(Id, "Living Larder",
[
    Setting.Switch("spoilage", () => config.Value.Spoilage, on => { config.Value.Spoilage = on; config.Save(); }),
    Setting.Number("beef-days", 1, 30, 1, () => config.Value.BeefDays, d => { config.Value.BeefDays = d; config.Save(); }).In("Meat"),
    Setting.Number("carrot-days", 1, 30, 1, () => config.Value.CarrotDays, d => { config.Value.CarrotDays = d; config.Save(); }).In("Vegetables"),
]);
```

A group name is letters, digits, spaces, `'`, `&` and `-`, 1 to 40 characters; anything else, and grouping the mod's
own intensity, throws `ArgumentException`. The page shows the intensity first, then the settings with no group, then
one heading per group, closed at first. A block with a group, or with 10 or more settings, has a search box above it.
`Settings.GroupsOf(modId)`, `NamesIn(modId, group)` and `Find(modId, text)` read them, and `legends set <mod>:<name>`
and every other call still reach a setting by its name. The manifest lists the groups under `settings.groups`.

## Readable setting names

A setting can carry the name players read on the page, given with `.Shown(...)` and chained like `.In(group)`, either
way round:

```csharp
Legends.Settings.Register(Id, "Living Larder",
[
    Setting.Switch("villagers-eat", () => config.Value.VillagersEat, on => { config.Value.VillagersEat = on; config.Save(); }),
    Setting.Number("beef-days", 1, 30, 1, () => config.Value.BeefDays, d => { config.Value.BeefDays = d; config.Save(); })
        .In("Meat").Shown("Beef: days kept"),
]);
```

Ask for it with `Legends.Supports("1.6", Id) && Legends.Has("setting-labels")`. A readable name is, after trimming, 1
to 60 characters of letters (any alphabet), digits, spaces and `'` `&` `-` `,` `.` `(` `)` `:` `/` `%`, with no `#`;
anything else throws `ArgumentException`. `Setting.Label` is the name the page shows. A setting with no given name
shows its key in readable form: every `-` and `_` becomes a space and the first letter is upper-cased, so
`villagers-eat` shows as "Villagers eat". A given name always wins, and calling `Shown` again replaces it. A mod's own
intensity is always shown as "Intensity", and `.Shown(...)` on it throws.

The key doesn't change: `legends set <mod>:<name>`, saves, `Get`, `TrySet`, `Find`'s answers, welcome steps and the
page's ids all use the key, so two settings may share a readable name. The page's search box finds a setting by its
readable name or its key, and `legends set` lists `<mod>:<name> (<readable name>): <value> (<kind>)`. The manifest may
list the same names under `settings.labels`, `"labels": { "beef-days": "Beef: days kept" }`, for the validator; the
page only shows what the code gives with `.Shown`.

## Your own commands

Each mod registers its own console commands with Kiln (`[Command]` or `Commands.Register`); they go when the mod
unloads. Core adds no registration; `legends set <mod>:<name>` already sets any registered setting.

## Describe the mod

Keep `legends.module.json` beside the mod's project file. It is source only and never goes in the mod's zip. Its
fields are in `module-manifest.schema.json`, all but `provides` and `shares` required:

- `moduleId`: the mod's Kiln id, `living-<name>`.
- `displayName`: the mod's name as players see it.
- `version`: `<major>.<minor>.<patch>`, with an optional `-<pre>`.
- `contract`: the lowest contract the mod needs, `"1.0"` to `"1.6"`. A mod with choices, numbers or text lists needs
  `"1.1"`, one with its own intensity `"1.2"`, one that adds items `"1.3"`, one that adds props or uses 1.4's bed
  fields `"1.4"`, one that uses an item model, the hip, colliders, mod links or a camp pack `"1.5"`.
- `comesAfter`: the Living mod whose welcome steps come before this mod's, or `null`.
- `welcomeSteps`: each step's `id` and `text`, as the mod passes them to `Legends.Walkthrough.Add`, and from contract
  1.1 the `settings` it shows (names from `settings`). A step's full id is `<moduleId>:<id>`.
- `settings`: the `title` and `switches` the mod passes to `Legends.Settings.Register`, from contract 1.1 its
  `choices` (`name`, `states`), `numbers` (`name`, `min`, `max`, `step`) and `textLists` (names), and from contract
  1.2 `"intensity": true` when it registers `Setting.Intensity`. No other setting may be called `intensity`.
  From contract 1.6, `groups`: `{ "name": "Meat", "settings": ["beef-days", "pork-days"] }` per group, each name one
  of the mod's own settings (not its intensity) and in one group only. A manifest with `groups` asks for `"1.6"`.
  From contract 1.6 and core 1.4.0, `labels`: `{ "beef-days": "Beef: days kept" }`, optional, from one of the mod's
  own settings (not its intensity) to its readable name. A manifest with `labels` asks for `"1.6"`.
- `provides`: what the mod adds, so other Living mods can find something to work with. It is optional, and so is each
  list in it. It arrived with contract 1.5 and core 1.3.0, and a mod on any contract from 1.0 may fill it in
  without changing its `contract` or its core dependency. Update it whenever you add something.
  - `items`: anything you carry.
  - `effects`: buffs and debuffs.
  - `resources`: raw materials meant for crafting.
  - `props`: things you place, so chests, beds, tents and campfires go here. Something carried only to be placed is a
    prop.

  Each thing goes in one list only, under its name in the code (`LivingLarder_SpoiledMeat`, `icebox`), never the name
  players see. List only what the mod adds, not the game's things it uses, and leave recipes out. The validator checks
  the form of the lists; it doesn't look for the names in your code.
- `shares`: from contract 1.5, optional, one entry per value the mod shares in code with `Legends.Links.Share`:
  `{ "name": "torch-lit", "kind": "yes-no", "for": "player" }`, and `words` for a word value
  (`{ "name": "weather", "kind": "word", "words": ["dry", "wet", "stormy"], "for": "world" }`). The validator checks the
  form only, never your code; a manifest with `shares` asks for `"1.5"`.

Step ids and setting names are lower-case letters, digits and hyphens, and unique inside the mod. Check the file with
`dotnet run --project integration\tool -- validate <mod folder>` from the Living Legends repo.

## Depend on core

The mod lists `living-legends` as a required dependency: at `>=1.0.2` for contract 1.0, at `>=1.0.3` for a mod that
uses choices, numbers or text lists, at `>=1.0.4` for one with its own intensity, at `>=1.1.0` for one that asks for
contract 1.3 and adds items, at `>=1.2.0` for one that asks for contract 1.4 and adds props, at `>=1.3.0` for one that
asks for contract 1.5, and at `>=1.4.0` for one that asks for contract 1.6
(`<KilnDependency Include="living-legends" Version=">=1.4.0" />`). On an older core Kiln itself
refuses to load the mod, says why in kiln.log and on its Mods page, and nothing crashes. The validator checks the
version.

Core 1.3.0 needs Kiln 0.2.0-dev.33.34 or newer on every PC and server. An older Kiln can't load it, so every Living
mod stays off there, and on a world you host they lose their placed things as any mod turned off does.
Core 1.4.0 needs Kiln 0.2.0-dev.33.45 or newer on every PC and server.

## Not in 1.6

No conditions joined with and or or in one `when` block. No keys for a mod's own NPCs in the survivor table. Villagers
don't walk to a spot for a mod yet. A bubble can't differ per player (Kiln shows one per villager), so only greetings
and goodbyes are picked for each player. Everything under Not in 1.5 still holds.

## Not in 1.5

No hooks, and no events but `Legends.IntensityChanged`: core calls no mod's code except the read and write callbacks a
mod hands to `Legends.Settings.Register`, the handlers it adds to `IntensityChanged`, the read callbacks of its shared
values and its pack's `Check`, `Unpacked` and `PackedUp`. The manifest has no `hooks`, `events` or `welcomeOrder`
fields, and the validator refuses them.

No items with an effect of their own, no loot, drops or trader lists, and no stations or workshops: a campfire is a
prop with comfort, and nothing cooks at it. No light or flame of a prop's own and no seats. No numbers as shared values,
no saved shared values and no signal when one changes. No shared materials in core. Taking one recipe off its station while the game runs has no Kiln call: a switch turned off
takes it away at the next start. A bed's or prop's recipe has no switch at all.

using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Kiln;

namespace LivingLegends.Api;

// An item a Living mod adds: a copy of the game item LooksLike, which brings its model, picture and behaviour (a copy of
// a food or potion keeps its effect), under the mod's own fixed GUID. Saved stacks find the item again by that GUID, so a
// released one never changes.
public sealed class ItemSpec
{
    public Guid Guid { get; init; }
    // The debug name recipes and `legends items give` use: 3 to 64 letters, digits and underscores, starting with a letter.
    public string Name { get; init; } = "";
    public string LooksLike { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string Description { get; init; } = "";
    // A PNG in the mod's own folder ("icons/rope.png"), or null for LooksLike's picture.
    public string? Icon { get; init; }
    // A glTF in the mod's own folder ("models/lantern.glb"), cooked by the mod's assets/cook.json with the step name
    // "models/lantern". Without a Light the item stays a copy of LooksLike with this as its equipment model. With a Light
    // it becomes a Kiln item block that keeps Guid, held as this model and lying on the ground as the light's GroundModel
    // (or this one), and LooksLike is only what players without the mod see in its place (a torch). The bag picture is
    // always Icon, so it needs one.
    public string? Model { get; init; }
    // Makes the item a held light, burning down as the game's torch does. Needs a Model.
    public HeldLightSpec? Light { get; init; }

    internal ItemSpec WithLight(HeldLightSpec light) => new()
    {
        Guid = Guid,
        Name = Name,
        LooksLike = LooksLike,
        DisplayName = DisplayName,
        Description = Description,
        Icon = Icon,
        Model = Model,
        Light = light,
    };
}

// A light held in the hand. The defaults are the game torch's.
public sealed class HeldLightSpec
{
    // Seconds it burns while held, 1 to 86400.
    public int BurnSeconds { get; init; } = 600;
    // What it becomes when burnt out: a game item's name or one of the mod's own items. Null: the torch's burnt torch.
    public string? BurnsOutInto { get; init; }
    // The light: a VFX block in the mod's own blocks/*.json ("lantern-light"), or one of the game's as "game:<name>".
    // Its radius, brightness, colour and flicker live in that block. The game lists its VFX once, before mod code runs,
    // so a light defined from code would show only from the next start. Kiln's light is a point light: it shines all
    // round, with no direction or cone.
    public string Vfx { get; init; } = "";
    // A glTF in the mod's own folder for the item lying on the ground, cooked like Model. Null: Model.
    public string? GroundModel { get; init; }

    internal HeldLightSpec WithBurnsOutInto(string burnt) =>
        new() { BurnSeconds = BurnSeconds, BurnsOutInto = burnt, Vfx = Vfx, GroundModel = GroundModel };
}

// A recipe a Living mod adds, unlocked for everyone. Station is "hand" (the player's own crafting menu) or a game
// workshop as "0x" and 8 hex digits. Switch names one of the mod's own switches: the recipe waits until it is on.
public sealed class RecipeSpec
{
    public Guid Guid { get; init; }
    public string Name { get; init; } = "";
    public string Station { get; init; } = "hand";
    public IReadOnlyList<(string Item, int Count)> Inputs { get; init; } = [];
    public IReadOnlyList<(string Item, int Count)> Outputs { get; init; } = [];
    public string? Switch { get; init; }
}

// A bed a Living mod adds: a copy of the game bed LooksLike. Left out (null), SpawnPoint and SkipsNight are both on, as
// every 1.1 bed is. Every other field left out keeps the look's own.
public sealed class BedSpec
{
    // 3 to 64 lower-case letters, digits and hyphens ("camp-bed"). Kiln makes the block's id from the mod and this
    // name, so a released one never changes.
    public string Name { get; init; } = "";
    // The starter: a game bed. With a Model of your own it is what shows until the model is cooked.
    public string LooksLike { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string Description { get; init; } = "";
    public bool? SpawnPoint { get; init; }
    public bool? SkipsNight { get; init; }
    public ComfortSpec? Comfort { get; init; }
    public BlockRecipeSpec? Recipe { get; init; }
    // A glTF in the mod's own folder ("models/bedroll.glb"), cooked by the mod's assets/cook.json. Needs Icon and Lies.
    public string? Model { get; init; }
    // A PNG in the mod's own folder ("icons/bedroll.png"), or "item:<name>" for a game item's picture.
    public string? Icon { get; init; }
    // Where the player lies. A model of your own keeps the starter's spot, so it needs one of its own.
    public SpotSpec? Lies { get; init; }
    // True: it places outside a base too. False: only inside one. Null: as the look places.
    public bool? OutsideBase { get; init; }
    // True on a piece of a camp pack: it gets the most health there is. Kiln takes each piece before its PackSpec is
    // registered, so the piece has to say it itself.
    public bool PackPiece { get; init; }

    internal BedSpec WithRecipe(BlockRecipeSpec recipe) => new()
    {
        Name = Name,
        LooksLike = LooksLike,
        DisplayName = DisplayName,
        Description = Description,
        SpawnPoint = SpawnPoint,
        SkipsNight = SkipsNight,
        Comfort = Comfort,
        Recipe = recipe,
        Model = Model,
        Icon = Icon,
        Lies = Lies,
        OutsideBase = OutsideBase,
        PackPiece = PackPiece,
    };
}

// Something placed that stands there (a tent, a campfire): a copy of the game prop LooksLike, with no GUID of its own.
public sealed class PropSpec
{
    // As a bed's: 3 to 64 lower-case letters, digits and hyphens, and never the name of one of the mod's beds.
    public string Name { get; init; } = "";
    public string LooksLike { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string Description { get; init; } = "";
    public ComfortSpec? Comfort { get; init; }
    public BlockRecipeSpec? Recipe { get; init; }
    public string? Model { get; init; }
    public string? Icon { get; init; }
    public bool? OutsideBase { get; init; }
    // 1 to 16 solid boxes, on a prop with a Model of its own only. Null keeps Kiln's: the box around the model.
    public IReadOnlyList<BoxSpec>? Colliders { get; init; }
    // The box that must be free to place it, centred on the prop's origin (Kiln has no offset for it), so a camp pack's
    // pieces are best set around the pack. The game's ghost goes red where it isn't free. Null keeps the look's own.
    public SizeSpec? PlacingSize { get; init; }
    // As a bed's: true on a piece of a camp pack.
    public bool PackPiece { get; init; }

    internal PropSpec WithRecipe(BlockRecipeSpec recipe) => new()
    {
        Name = Name,
        LooksLike = LooksLike,
        DisplayName = DisplayName,
        Description = Description,
        Comfort = Comfort,
        Recipe = recipe,
        Model = Model,
        Icon = Icon,
        OutsideBase = OutsideBase,
        Colliders = Colliders,
        PlacingSize = PlacingSize,
        PackPiece = PackPiece,
    };
}

// A size in metres along x, y and z, each more than 0 and at most 32.
public sealed class SizeSpec
{
    public double Width { get; init; }
    public double Height { get; init; }
    public double Depth { get; init; }
}

// One solid box of a prop, in metres in the prop's own axes as its model is drawn: X, Y and Z are its centre (each -32 to
// 32), Width, Height and Depth its size along x, y and z (each more than 0 and at most 32).
public sealed class BoxSpec
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
    public double Width { get; init; }
    public double Height { get; init; }
    public double Depth { get; init; }
}

// The comfort a bed or prop counts for whoever rests within Range. Category is one of the game's 17 by name, any case
// ("hearth", "bed", "carpet"). Only the best of a category counts near a player, as the game's rule goes.
public sealed class ComfortSpec
{
    public string Category { get; init; } = "";
    // 0 to 10.
    public int Amount { get; init; }
    // Metres, 1 to 30.
    public double Range { get; init; } = 5;
    // Resistance to the cold near it, 0 to 10.
    public int Warmth { get; init; } = 1;
}

// A spot on a bed, in its own axes: metres from its origin (each -4 to 4), and which way the player faces in degrees
// about the vertical (0 to 360, 0 is the bed's +z).
public sealed class SpotSpec
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
    public double Facing { get; init; }
}

// How the item that places a bed or prop is crafted: at "hand" or a game workshop ("0x" and 8 hex digits). It is part
// of the block, made once at load, so it is listed whenever the mod is installed: a switch can't hold it back.
public sealed class BlockRecipeSpec
{
    public string Station { get; init; } = "hand";
    public IReadOnlyList<(string Item, int Count)> Inputs { get; init; } = [];
}

// One thing a mod handed the pipeline. Kind is "item", "recipe", "bed", "prop" or "pack"; State "waiting",
// "registered" or "refused", with Problem saying why when it isn't registered. Guid is empty for a bed, prop or pack,
// whose id Kiln makes from its name. A pack's Id is its prop's: Kiln never gets a pack of its own.
public sealed record ItemRecord(string ModId, string Kind, string Name, Guid Guid, string State, uint Id, string Problem);

// Core's one road for the Living mods' items, recipes, beds and props: it checks each description, hands it to Kiln
// under the GUID the mod wrote and keeps a record of what became of it. Core registers items and recipes as its own, so
// two mods never both define one item; a bed or prop is defined during the add-on's OnLoad, so Kiln names its block
// after the add-on. Any thread; a mod calls Register in its OnLoad.
public sealed partial class ItemPipeline
{
    const int MaxStacks = 32;
    const int MaxCount = 65535;
    const int MaxGive = 999;
    // WorldLines runs once a second, so this many unchanged answers is a minute.
    const int MaxUnchangedPolls = 60;
    const string NoKiln = "core is not connected to Kiln yet";
    const double MaxSpot = 4;
    // Kiln's limits on a prop's boxes (world-blocks.md, "Several boxes").
    const int MaxBoxes = 16;
    const double MaxBox = 32;

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]{2,63}$")]
    private static partial Regex ItemName();

    [GeneratedRegex("^[a-z0-9-]{3,64}$")]
    private static partial Regex BedName();

    [GeneratedRegex("^0x[0-9A-Fa-f]{8}$")]
    private static partial Regex Workshop();

    // A game item's debug name, as `legends items give` takes it ("Material_T1_Twigs").
    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_.\-]*$")]
    private static partial Regex GameItemName();

    // A VFX block of the mod's own by its name, or one of the game's as game:<name>; never another mod's.
    [GeneratedRegex(@"^(game:)?[A-Za-z][A-Za-z0-9_.\-]*$")]
    private static partial Regex LightVfx();

    Func<ItemDefinition, uint>? sendItem;
    Func<RecipeDefinition, uint>? sendRecipe;
    Func<string, BedSpec, uint>? sendBed;
    Func<string, PropSpec, uint>? sendProp;
    Func<string, ItemSpec, uint>? sendItemBlock;
    // Each record with the description it was made from, to send it once Kiln is there (or its recipe's switch is on).
    readonly List<(ItemRecord Record, object Spec)> entries = [];
    // What WorldLines last said of each record (mod, kind, name), so the log hears an outcome once.
    readonly Dictionary<(string ModId, string Kind, string Name), string> worldsSaid = [];
    // Registered records Kiln may still be working on, each with how many polls in a row gave the same outcome. WorldLines
    // asks Kiln for nothing while this is empty.
    readonly Dictionary<(string ModId, string Kind, string Name), int> unsettled = [];
    readonly Lock gate = new();

    // No Kiln: everything waits until core connects it.
    public ItemPipeline() { }

    // Each sender gives back the Kiln id, or throws ArgumentException or NotSupportedException when Kiln refuses.
    public ItemPipeline(Func<ItemDefinition, uint> sendItem, Func<RecipeDefinition, uint> sendRecipe, Func<string, BedSpec, uint> sendBed)
    {
        this.sendItem = sendItem;
        this.sendRecipe = sendRecipe;
        this.sendBed = sendBed;
    }

    // With props too. On the constructor above a prop waits, as anything does before Kiln is connected.
    public ItemPipeline(Func<ItemDefinition, uint> sendItem, Func<RecipeDefinition, uint> sendRecipe, Func<string, BedSpec, uint> sendBed,
        Func<string, PropSpec, uint> sendProp)
        : this(sendItem, sendRecipe, sendBed)
    {
        this.sendProp = sendProp;
    }

    // With item blocks too, for an item with a Model of its own. On the constructors above such an item waits.
    public ItemPipeline(Func<ItemDefinition, uint> sendItem, Func<RecipeDefinition, uint> sendRecipe, Func<string, BedSpec, uint> sendBed,
        Func<string, PropSpec, uint> sendProp, Func<string, ItemSpec, uint> sendItemBlock)
        : this(sendItem, sendRecipe, sendBed, sendProp)
    {
        this.sendItemBlock = sendItemBlock;
    }

    // Each registration's line, for core's log.
    internal Action<string>? Log { get; set; }

    // Kiln's own word on every definition, to tell what a world really has. Null (offline, or before core connects
    // Kiln): Kiln taking a definition counts as registered, as in 1.2.
    internal Func<IReadOnlyList<ContentDefinition>>? Worlds { get; set; }

    // How many worlds this process runs: a dedicated server only the server world, a hosting game a client world too.
    internal int WorldsHere { get; set; } = 1;

    // Core in its OnLoad, before the add-ons' OnLoad: what waited for Kiln goes now, except recipes waiting for a switch.
    internal void Connect(Func<ItemDefinition, uint> items, Func<RecipeDefinition, uint> recipes, Func<string, BedSpec, uint> beds,
        Func<string, PropSpec, uint> props, Func<string, ItemSpec, uint> itemBlocks)
    {
        lock (gate)
        {
            sendItem = items;
            sendRecipe = recipes;
            sendBed = beds;
            sendProp = props;
            sendItemBlock = itemBlocks;
            foreach (var (record, spec) in entries.Where(e => e.Record.State == "waiting" && e.Record.Problem == NoKiln).ToList())
                Tell(Send(record, spec, switchOn: false));
        }
    }

    public static ItemDefinition ToKiln(ItemSpec spec) => new()
    {
        Guid = spec.Guid,
        Name = spec.Name,
        BaseOn = spec.LooksLike,
        DisplayName = spec.DisplayName,
        Description = spec.Description,
        Icon = spec.Icon,
    };

    // As ToKiln(spec), with the model the mod's own cook makes from Model, for an item with a model and no light. It stays
    // a copy of LooksLike, so it keeps the starter's item entity and what a mod stores on it.
    public static ItemDefinition ToKiln(string modId, ItemSpec spec)
    {
        var made = ToKiln(spec);
        if (spec.Model is not { } model) return made;
        return made with { Model = ModelGuid(modId, model) };
    }

    static string ModelGuid(string modId, string model) => BlockIds.Derive(modId, "model", model[..model.LastIndexOf('.')]).ToString();

    // A held light, an item with a Model and a Light. ItemDefinition.Model sets the equipment model only, so the game's
    // torch stayed in the hand and on the ground; an item block draws the model itself. Legacy identity keeps the item's GUID and so its
    // game id: stacks already in saves stay this item. Kiln names a cooked model <mod>:model:<path without its
    // extension> (models.md), so "models/lantern.glb" is the cook step "models/lantern". A tool shows its model in the
    // hand only once the look has a Vfx, which the light is; Kiln reads its plain name as a VFX of the mod the block is
    // defined for. Dropped by core it stands as its ground item (GroundOf); dropped from the bag it lies as the game's
    // torch, which the torch's own pickup draws, and clearing that pickup changed nothing in a game.
    public static ItemBlock ToBlock(string modId, ItemSpec spec)
    {
        var model = spec.Model!;
        return new ItemBlock
        {
            Name = spec.DisplayName,
            Description = TextOrNull(spec.Description),
            Identity = BlockIdentity.Legacy(spec.Guid),
            VanillaLook = spec.LooksLike,
            Visual = new VisualBlock
            {
                Model = ModelGuid(modId, model),
                Icon = spec.Icon,
                Vfx = spec.Light is { } lit ? new VfxRef(lit.Vfx) : null,
                Dropped = spec.Light is null ? (ItemRef?)null : new ItemRef(GroundName(spec)),
            },
            Tool = spec.Light is { } light
                ? new ToolBlock { Harvests = ToolClass.Torch, Durability = light.BurnSeconds, BreaksInto = light.BurnsOutInto is { } burnt ? burnt : (ItemRef?)null }
                : null,
            // Nothing of the torch's own fields is changed. Kiln skips a null tweak as it does an empty one.
            Tweak = null!,
        };
    }

    // A held light's look on the ground: a model-only item beside it, which Kiln gives an id of its own. A tool lying on
    // the ground otherwise lies as the item its look starts from, and the torch's model lay half in the ground. It is
    // never given, crafted or listed: nothing but Dropped names it.
    public static ItemBlock GroundOf(string modId, ItemSpec spec) => new()
    {
        Name = spec.DisplayName,
        Stack = 1,
        Visual = new VisualBlock { Model = ModelGuid(modId, spec.Light?.GroundModel ?? spec.Model!), Icon = spec.Icon },
        // Only a look, so nothing to change below it. Kiln skips a null tweak as it does an empty one.
        Tweak = null!,
    };

    internal static string GroundName(ItemSpec spec) => $"{spec.Name}_Ground";

    public static RecipeDefinition ToKiln(RecipeSpec spec) => new()
    {
        Guid = spec.Guid,
        Name = spec.Name,
        Station = spec.Station,
        Inputs = spec.Inputs.Select(s => new RecipeIngredient(s.Item, s.Count)).ToList(),
        Outputs = spec.Outputs.Select(s => new RecipeIngredient(s.Item, s.Count)).ToList(),
        Unlock = RecipeUnlock.Always,
    };

    // The block Kiln gets for a bed. Left out, SpawnPoint and SkipsNight are on, as a 1.1 bed's.
    public static BedBlock ToBlock(BedSpec spec) => new()
    {
        Name = spec.DisplayName,
        Description = TextOrNull(spec.Description),
        Visual = Visual(spec.LooksLike, spec.Model, spec.Icon),
        Comfort = Comfort(spec.Comfort),
        Lies = spec.Lies is { } spot ? new SpotBlock { At = new Vector3((float)spot.X, (float)spot.Y, (float)spot.Z), Facing = spot.Facing } : null,
        Recipe = Recipe(spec.Recipe),
        Placement = Placement(spec.OutsideBase),
        SpawnPoint = spec.SpawnPoint ?? true,
        SkipsNight = spec.SkipsNight ?? true,
        TweakPlaced = Health(spec.PackPiece, spec.Model),
    };

    // One box goes in Collider; Kiln takes two or more in Colliders and never both.
    public static PropBlock ToBlock(PropSpec spec) => new()
    {
        Name = spec.DisplayName,
        Description = TextOrNull(spec.Description),
        // A game item's look brings its own collision and refuses boxes of ours (world-blocks.md, "Its collision"), so a
        // prop with a model of its own goes without Like: a plain game prop for its surface brings the rest.
        Visual = spec.Model is null ? Visual(spec.LooksLike, null, spec.Icon) : new VisualBlock { Model = spec.Model, Icon = spec.Icon },
        Comfort = Comfort(spec.Comfort),
        Recipe = Recipe(spec.Recipe),
        Placement = Placement(spec.OutsideBase, spec.PlacingSize),
        Collider = spec.Colliders is [var one] ? Collider(one) : null,
        Colliders = spec.Colliders is { Count: > 1 } boxes ? boxes.Select(Collider).ToList() : null,
        TweakPlaced = Health(spec.PackPiece, spec.Model),
    };

    static readonly Field<ushort> MaxHealth = new("templates", "Destructible.maxHealth");

    // Set on the template Kiln makes for the block, never on the game's own. A prop with a model of its own starts from a
    // clay vase with 1 health, so it gets the standing banner's 50. A camp piece gets the most the field holds: Kiln
    // refuses god mode until the first hit has landed, and the piece must still stand after it.
    static FieldValues Health(bool packPiece, string? model)
    {
        if (packPiece) return new FieldValues { { MaxHealth, ushort.MaxValue } };
        return model is null ? new FieldValues() : new FieldValues { { MaxHealth, (ushort)50 } };
    }

    static BoxCollider Collider(BoxSpec box) => new()
    {
        Size = new Vector3((float)box.Width, (float)box.Height, (float)box.Depth),
        Center = new Vector3((float)box.X, (float)box.Y, (float)box.Z),
    };

    // A blank description keeps the look's own, as a 1.1 bed did.
    static string? TextOrNull(string text) => string.IsNullOrEmpty(text) ? null : text;

    static VisualBlock Visual(string looksLike, string? model, string? icon) => new() { Like = looksLike, Model = model, Icon = icon };

    static PartRef<ComfortBlock>? Comfort(ComfortSpec? comfort)
    {
        if (comfort is null) return null;
        return new ComfortBlock
        {
            Category = CategoryOf(comfort.Category) ?? throw new ArgumentException($"Comfort.Category '{comfort.Category}' is not one of Kiln's", nameof(comfort)),
            Amount = comfort.Amount,
            Range = comfort.Range,
            Warmth = comfort.Warmth,
        };
    }

    static RecipeBlock? Recipe(BlockRecipeSpec? recipe)
    {
        if (recipe is null) return null;
        var needs = new Dictionary<ItemRef, int>();
        foreach (var (item, count) in recipe.Inputs) needs[item] = count;
        return new RecipeBlock { Station = recipe.Station, Needs = needs };
    }

    // InBase is Kiln's "only inside a base"; OutsideBase says the other way round.
    static PartRef<PlacementBlock>? Placement(bool? outsideBase, SizeSpec? size = null)
    {
        if (outsideBase is null && size is null) return null;
        return new PlacementBlock
        {
            InBase = outsideBase is { } outside ? !outside : null,
            Size = size is null ? null : new Vector3((float)size.Width, (float)size.Height, (float)size.Depth),
        };
    }

    public (bool Ok, string Message) Register(string modId, ItemSpec spec)
    {
        // An item without a Model keeps its 1.1 checks: its Icon was never looked at.
        var why = CheckMod(modId) ?? CheckGuid(spec.Guid) ?? CheckName(spec.Name)
                  ?? Blank(spec.LooksLike, "LooksLike") ?? Blank(spec.DisplayName, "DisplayName")
                  ?? CheckModel(spec.Model) ?? (spec.Model is null ? null : CheckIcon(spec.Icon, spec.Model))
                  ?? CheckLight(spec.Light, spec.Model);
        return Register(modId, "item", spec.Name, spec.Guid, spec, why);
    }

    static string? CheckLight(HeldLightSpec? light, string? model)
    {
        if (light is null) return null;
        if (model is null) return "Light: a light needs a model of the item's own";
        if (light.BurnSeconds is < 1 or > 86400) return $"Light.BurnSeconds is {light.BurnSeconds}, not 1 to 86400 seconds";
        if (light.BurnsOutInto is { } burnt && !GameItemName().IsMatch(burnt))
            return $"Light.BurnsOutInto '{burnt}' is not an item's name (letters, digits, _, . and -, starting with a letter)";
        if (light.Vfx is null || !LightVfx().IsMatch(light.Vfx))
            return $"Light.Vfx '{light.Vfx}' is not a light of the mod's own blocks/*.json or game:<name>";
        if (light.GroundModel is { } ground && !InModFolder(ground, ".glb", ".gltf"))
            return $"Light.GroundModel '{ground}' is not a .glb or .gltf path in the mod's own folder";
        return null;
    }

    public (bool Ok, string Message) Register(string modId, RecipeSpec spec)
    {
        var why = CheckMod(modId) ?? CheckGuid(spec.Guid) ?? CheckName(spec.Name) ?? CheckStation(spec.Station)
                  ?? CheckStacks(spec.Inputs, "Inputs") ?? CheckStacks(spec.Outputs, "Outputs")
                  ?? (spec.Switch is { } s && string.IsNullOrWhiteSpace(s) ? "Switch is blank: name one of the mod's switches, or leave it null" : null);
        return Register(modId, "recipe", spec.Name, spec.Guid, spec, why);
    }

    public (bool Ok, string Message) Register(string modId, BedSpec spec)
    {
        var why = CheckMod(modId) ?? CheckBlockName(spec.Name) ?? Blank(spec.LooksLike, "LooksLike") ?? Blank(spec.DisplayName, "DisplayName")
                  ?? CheckComfort(spec.Comfort) ?? CheckRecipe(spec.Recipe) ?? CheckModel(spec.Model) ?? CheckIcon(spec.Icon, spec.Model)
                  ?? (spec.Model is not null && spec.Lies is null ? "Lies is needed with a Model: a model of your own keeps the starter's spot" : null)
                  ?? CheckSpot(spec.Lies);
        return Register(modId, "bed", spec.Name, Guid.Empty, spec, why);
    }

    public (bool Ok, string Message) Register(string modId, PropSpec spec)
    {
        var why = CheckMod(modId) ?? CheckBlockName(spec.Name) ?? Blank(spec.LooksLike, "LooksLike") ?? Blank(spec.DisplayName, "DisplayName")
                  ?? CheckComfort(spec.Comfort) ?? CheckRecipe(spec.Recipe) ?? CheckModel(spec.Model) ?? CheckIcon(spec.Icon, spec.Model)
                  ?? CheckColliders(spec.Colliders, spec.Model) ?? CheckPlacingSize(spec.PlacingSize);
        return Register(modId, "prop", spec.Name, Guid.Empty, spec, why);
    }

    (bool Ok, string Message) Register(string modId, string kind, string name, Guid guid, object spec, string? why)
    {
        lock (gate)
        {
            var mine = entries.Select(e => e.Record)
                .FirstOrDefault(r => r.ModId == modId && r.Kind == kind && r.Name == name && r.State != "refused");
            if (why is null && mine is not null && mine.Guid == guid)
            {
                if (mine.State == "waiting") return Tell((true, Line(mine, $"waiting: {mine.Problem}")));
                return Tell((true, Line(mine, $"already registered 0x{mine.Id:x8}")));
            }
            why ??= Conflict(modId, kind, name, guid);
            var record = new ItemRecord(modId, kind, name, guid, "waiting", 0, "");
            if (why is not null)
            {
                // A name the mod already has stays as it is; the refusal is only answered.
                if (mine is null) Keep(record with { State = "refused", Problem = why }, spec);
                return Tell((false, Line(record, $"refused: {why}")));
            }
            var sent = Tell(Send(record, spec, switchOn: false));
            if (spec is ItemSpec { Light: not null }) RenameInRecipes(modId, name);
            return sent;
        }
    }

    // Under the lock. What named a held light before it was registered (a recipe, a bed's or prop's own recipe, a light
    // that burns out into it) went with the bare name, so it is sent again: Kiln redefines what it already has.
    void RenameInRecipes(string modId, string item)
    {
        if (Registered(modId, "item", item) is null) return;
        var early = entries.Where(e => e.Record.ModId == modId && e.Record.State == "registered" && Names(e.Spec, item)).ToList();
        foreach (var (record, spec) in early) Tell(Send(record, spec, switchOn: true));
    }

    static bool Names(object spec, string item) => spec switch
    {
        RecipeSpec recipe => recipe.Inputs.Concat(recipe.Outputs).Any(s => s.Item == item),
        BedSpec { Recipe: { } own } => own.Inputs.Any(s => s.Item == item),
        PropSpec { Recipe: { } own } => own.Inputs.Any(s => s.Item == item),
        ItemSpec { Light: { } light } => light.BurnsOutInto == item,
        _ => false,
    };

    (bool Ok, string Message) Tell((bool Ok, string Message) answer)
    {
        Log?.Invoke(answer.Message);
        return answer;
    }

    static string Line(ItemRecord r, string what) => $"items: {r.ModId}:{r.Name} {what}";

    // A GUID is one thing of one mod under one name; a name is one item (or one recipe) of one mod. A block name is one
    // bed or one prop: Kiln makes both blocks' ids from the name.
    string? Conflict(string modId, string kind, string name, Guid guid)
    {
        var live = entries.Select(e => e.Record).Where(r => r.State != "refused").ToList();
        if (guid != Guid.Empty && live.FirstOrDefault(r => r.Guid == guid) is { } owner)
            return owner.ModId == modId
                ? $"GUID {guid} is already this mod's {owner.Kind} {owner.Name}"
                : $"GUID {guid} is already {owner.ModId}'s {owner.Kind} {owner.Name}";
        if (live.FirstOrDefault(r => SameKind(r.Kind, kind) && r.Name == name) is { } named)
            return $"the name {name} is already {named.ModId}'s {named.Kind}";
        return null;
    }

    static bool IsBlock(string kind) => kind is "bed" or "prop";

    static bool SameKind(string a, string b) => a == b || (IsBlock(a) && IsBlock(b));

    // Under the lock. Kiln refusing is the mod's problem to fix, never a reason to stop the next registration.
    (bool Ok, string Message) Send(ItemRecord record, object spec, bool switchOn)
    {
        if (spec is RecipeSpec { Switch: { } switchName } && !switchOn)
            return Wait(record with { State = "waiting", Problem = SwitchOff(record.ModId, switchName) }, spec);
        Func<uint>? send = spec switch
        {
            ItemSpec { Light: not null } item => sendItemBlock is { } blocks ? () => blocks(record.ModId, ByBlockNames(record.ModId, item)) : null,
            ItemSpec item when sendItem is { } items => () => items(ToKiln(record.ModId, item)),
            RecipeSpec recipe when sendRecipe is { } recipes => () => recipes(ByBlockNames(record.ModId, ToKiln(recipe))),
            BedSpec bed when sendBed is { } beds => () => beds(record.ModId, ByBlockNames(record.ModId, bed)),
            PropSpec prop when sendProp is { } props => () => props(record.ModId, ByBlockNames(record.ModId, prop)),
            // Checked against the mod's registered props before it got here, so its prop's id is there.
            PackSpec pack => () => Registered(record.ModId, "prop", pack.Pack)!.Value.Record.Id,
            _ => null,
        };
        if (send is null) return Wait(record with { State = "waiting", Problem = NoKiln }, spec);
        try
        {
            var id = send();
            var registered = record with { State = "registered", Id = id, Problem = "" };
            Keep(registered, spec);
            // Kiln took the definition; whether a world has it is WorldLines' to say.
            return (true, Line(registered, $"defined 0x{id:x8}"));
        }
        catch (Exception ex)
        {
            // Sent again for a held light's sake: Kiln still holds the first definition, so its record stands.
            if (record.State == "registered") return (false, Line(record, $"not sent again: {ex.Message}"));
            // Whatever Kiln throws, the record is refused: it is kept, so a recipe is not sent (and does not throw) again
            // each second, and the next registration still goes through.
            var refused = record with { State = "refused", Problem = ex.Message };
            Keep(refused, spec);
            return (false, Line(refused, $"refused: {ex.Message}"));
        }
    }

    // Kiln names an item block's item <mod>.<block name>, so the mod's own held lights are written that way wherever the
    // mod names them. Another mod's recipe naming the same name means an item of its own, and stays as it is.
    HashSet<string> BlockNames(string modId) =>
        entries.Where(e => e.Record.ModId == modId && e.Record.Kind == "item" && e.Record.State != "refused"
                           && e.Spec is ItemSpec { Light: not null })
            .Select(e => e.Record.Name).ToHashSet();

    RecipeDefinition ByBlockNames(string modId, RecipeDefinition recipe)
    {
        var blocks = BlockNames(modId);
        if (blocks.Count == 0) return recipe;
        RecipeIngredient Named(RecipeIngredient s) => s.Item is { } item && blocks.Contains(item) ? s with { Item = $"{modId}.{s.Item}" } : s;
        return recipe with { Inputs = recipe.Inputs.Select(Named).ToList(), Outputs = recipe.Outputs.Select(Named).ToList() };
    }

    ItemSpec ByBlockNames(string modId, ItemSpec item)
    {
        if (item.Light is not { BurnsOutInto: { } burnt } light || !BlockNames(modId).Contains(burnt)) return item;
        return item.WithLight(light.WithBurnsOutInto($"{modId}.{burnt}"));
    }

    BedSpec ByBlockNames(string modId, BedSpec bed) =>
        bed.Recipe is { } recipe ? bed.WithRecipe(ByBlockNames(modId, recipe)) : bed;

    PropSpec ByBlockNames(string modId, PropSpec prop) =>
        prop.Recipe is { } recipe ? prop.WithRecipe(ByBlockNames(modId, recipe)) : prop;

    BlockRecipeSpec ByBlockNames(string modId, BlockRecipeSpec recipe)
    {
        var blocks = BlockNames(modId);
        return new BlockRecipeSpec
        {
            Station = recipe.Station,
            Inputs = recipe.Inputs.Select(s => (blocks.Contains(s.Item) ? $"{modId}.{s.Item}" : s.Item, s.Count)).ToList(),
        };
    }

    (bool Ok, string Message) Wait(ItemRecord waiting, object spec)
    {
        Keep(waiting, spec);
        return (true, Line(waiting, $"waiting: {waiting.Problem}"));
    }

    static string SwitchOff(string modId, string switchName) => $"switch {modId}:{switchName} is off";

    // One record per mod, kind and name: a new answer replaces the old one in its place in the list.
    void Keep(ItemRecord record, object spec)
    {
        var at = entries.FindIndex(e => e.Record.ModId == record.ModId && e.Record.Kind == record.Kind && e.Record.Name == record.Name);
        if (at < 0) entries.Add((record, spec));
        else entries[at] = (record, spec);
        var key = (record.ModId, record.Kind, record.Name);
        if (record.State == "registered") unsettled[key] = 0;
        else unsettled.Remove(key);
    }

    // Recipes waiting for a switch go to Kiln once their switch (mod id, switch name) is on, once each. The answer is how
    // many went.
    public int SendRecipes(Func<string, string, bool> switchOn)
    {
        lock (gate)
        {
            if (sendRecipe is null) return 0;
            var due = entries.Where(e => e.Record.State == "waiting" && e.Spec is RecipeSpec { Switch: { } s }
                                         && e.Record.Problem == SwitchOff(e.Record.ModId, s) && switchOn(e.Record.ModId, s)).ToList();
            foreach (var (record, spec) in due) Tell(Send(record, spec, switchOn: true));
            return due.Count;
        }
    }

    // Whether a recipe waits for its switch: core asks the switches only then.
    internal bool WaitsForSwitches
    {
        get
        {
            lock (gate) return entries.Any(e => e.Record.State == "waiting" && e.Record.Problem != NoKiln);
        }
    }

    public IReadOnlyList<ItemRecord> All
    {
        get
        {
            lock (gate) return entries.Select(e => e.Record).ToList();
        }
    }

    // Every registered bed by its Kiln id (the id a placed prop gives back), with whether it skips the night. Core's
    // night keeper uses it to tell a Living mod's bed under a sleeper.
    internal IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)> BedsById()
    {
        lock (gate)
        {
            return entries.Where(e => e.Record.State == "registered" && e.Spec is BedSpec)
                .ToDictionary(e => e.Record.Id, e => ($"{e.Record.ModId}:{e.Record.Name}", ((BedSpec)e.Spec).SkipsNight ?? true));
        }
    }

    // A registered record of that mod, kind and name, with the description it was made from; null when there is none.
    internal (ItemRecord Record, object Spec)? Registered(string modId, string kind, string name)
    {
        lock (gate)
        {
            var at = entries.FindIndex(e => e.Record.ModId == modId && e.Record.Kind == kind && e.Record.Name == name && e.Record.State == "registered");
            return at < 0 ? null : entries[at];
        }
    }

    // "Items: N from M mods": the registered items, beds and props, and the mods they come from. A pack is one of the
    // mod's props, already counted.
    public string Summary
    {
        get
        {
            var shown = All.Where(r => r.State == "registered" && r.Kind is not ("recipe" or "pack")).ToList();
            return $"Items: {shown.Count} from {shown.Select(r => r.ModId).Distinct().Count()} mods";
        }
    }

    // The summary, then one line per thing.
    public string List()
    {
        var definitions = Worlds?.Invoke() is { } all ? ById(all) : null;
        var lines = new List<string> { Summary };
        foreach (var r in All)
        {
            if (r.State != "registered")
            {
                lines.Add($"{r.ModId}:{r.Name} {r.Kind} {r.State}: {r.Problem}");
                continue;
            }
            var head = $"{r.ModId}:{r.Name} {r.Kind} 0x{r.Id:x8}";
            if (definitions is null)
            {
                lines.Add($"{head} registered");
                continue;
            }
            var (inWorlds, what) = Outcome(r, definitions);
            lines.Add(inWorlds ? $"{head} registered in {what}" : $"{head} not registered: {what}");
        }
        return string.Join("\n", lines);
    }

    // Each second while a world runs: a log line for every registered record whose outcome in Kiln's worlds changed since
    // the last call. A definition still pending with no problem has nothing to say yet. A record is settled, and not
    // looked at again, once Kiln's state for it is no longer pending and, when registered, every world here has it:
    // a hosting game's client world gets definitions some seconds after its server world. One world may refuse what the
    // other takes, so an outcome that stays the same for a minute settles it too; List still reads it live.
    public IReadOnlyList<string> WorldLines()
    {
        lock (gate)
        {
            if (unsettled.Count == 0) return [];
        }
        if (Worlds?.Invoke() is not { } all) return [];
        var definitions = ById(all);
        var lines = new List<string>();
        lock (gate)
        {
            foreach (var r in entries.Select(e => e.Record))
            {
                var key = (r.ModId, r.Kind, r.Name);
                if (!unsettled.TryGetValue(key, out var unchanged)) continue;
                var (inWorlds, what) = Outcome(r, definitions);
                var found = definitions.GetValueOrDefault((r.Id, KindOf(r)));
                var comingToAWorld = found?.State == "registered" && (found.Worlds?.Count ?? 0) < WorldsHere;
                var same = worldsSaid.TryGetValue(key, out var said) && said == what;
                unchanged = same ? unchanged + 1 : 0;
                if ((found?.State != "pending" && !comingToAWorld) || unchanged >= MaxUnchangedPolls) unsettled.Remove(key);
                else unsettled[key] = unchanged;
                if (same) continue;
                worldsSaid[key] = what;
                if (what == "pending") continue;
                lines.Add(inWorlds
                    ? Line(r, $"registered 0x{r.Id:x8} in {what}")
                    : Line(r, $"not registered 0x{r.Id:x8}: {what}"));
            }
        }
        return lines;
    }

    static Dictionary<(uint Id, ContentKind Kind), ContentDefinition> ById(IReadOnlyList<ContentDefinition> definitions)
    {
        var found = new Dictionary<(uint Id, ContentKind Kind), ContentDefinition>();
        foreach (var d in definitions) found.TryAdd((d.Id, d.Kind), d);
        return found;
    }

    // A bed, prop or pack is the item that places it.
    static ContentKind KindOf(ItemRecord r) => r.Kind == "recipe" ? ContentKind.Recipes : ContentKind.Items;

    // The answer is the worlds that have the record, or why none does.
    static (bool InWorlds, string What) Outcome(ItemRecord r, Dictionary<(uint Id, ContentKind Kind), ContentDefinition> definitions)
    {
        if (!definitions.TryGetValue((r.Id, KindOf(r)), out var found)) return (false, "Kiln has no definition of it");
        if (found.State == "registered" && found.Worlds is { Count: > 0 } worlds) return (true, string.Join(", ", worlds));
        return (false, string.IsNullOrEmpty(found.Problem) ? found.State : $"{found.State}: {found.Problem}");
    }

    // `legends items give <mod>:<name> [count] [player name]`, or a game item's name in place of <mod>:<name>. Id is the
    // pipeline item's, bed's or prop's, 0 for a game item (given by name); Player is "" for whoever ran the command.
    public (bool Ok, string Message, uint Id, string Name, int Count, string Player) ParseGive(string text)
    {
        const string Usage = "legends items give <mod>:<name> [count] [player name]";
        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return Refuse(Usage);
        var count = 1;
        if (parts.Length > 1 && (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out count) || count < 1 || count > MaxGive))
            return Refuse($"'{parts[1]}' is not a count from 1 to {MaxGive}. {Usage}");
        var player = string.Join(' ', parts.Skip(2));

        var target = parts[0];
        var cut = target.IndexOf(':');
        if (cut < 0)
        {
            if (!GameItemName().IsMatch(target)) return Refuse($"'{target}' is not an item name. {Usage}");
            return (true, "", 0, target, count, player);
        }
        var (modId, name) = (target[..cut], target[(cut + 1)..]);
        var found = All.Where(r => r.ModId == modId && r.Name == name).ToList();
        if (found.Count == 0) return Refuse($"{target} is not an item core has. legends items lists them.");
        // A refused prop may share its name with the bed that made it a clash: the registered one is the one to give.
        if (found.Where(r => r.Kind is not ("recipe" or "pack")).OrderBy(r => r.State != "registered").FirstOrDefault() is not { } thing)
            return Refuse($"{target} is a recipe, not an item.");
        if (thing.State != "registered") return Refuse($"{target} is not registered ({thing.State}: {thing.Problem}).");
        return (true, "", thing.Id, name, count, player);
    }

    static (bool, string, uint, string, int, string) Refuse(string why) => (false, why, 0, "", 0, "");

    // `legends items show <mod>:<name>`: every field core handed Kiln for a bed or prop, fields joined by "; ".
    public (bool Ok, string Message) Show(string text)
    {
        const string Usage = "legends items show <mod>:<name>";
        var target = text.Trim();
        var cut = target.IndexOf(':');
        if (cut <= 0) return (false, $"'{target}' is not <mod>:<name>. {Usage}");
        var (modId, name) = (target[..cut], target[(cut + 1)..]);

        (ItemRecord Record, object Spec)? found;
        lock (gate)
            found = entries.Where(e => e.Record.ModId == modId && e.Record.Name == name)
                .OrderBy(e => !IsBlock(e.Record.Kind)).ThenBy(e => e.Record.State != "registered").Cast<(ItemRecord, object)?>().FirstOrDefault();
        if (found is not { } entry) return (false, $"{target} is not something core has. legends items lists them.");
        var (record, spec) = entry;
        if (!IsBlock(record.Kind)) return (false, $"{target} is {(record.Kind == "item" ? "an item" : "a recipe")}, not a bed or prop.");

        var state = record.State == "registered"
            ? $"{record.Kind} 0x{record.Id:x8} registered"
            : $"{record.Kind} {record.State}: {record.Problem}";
        var fields = new List<string> { Line(record, state) };
        if (spec is BedSpec bed)
        {
            fields.Add($"looks like {bed.LooksLike}");
            fields.Add($"spawn {YesNo(bed.SpawnPoint ?? true)}");
            fields.Add($"skips night {YesNo(bed.SkipsNight ?? true)}");
            fields.Add(ShowComfort(bed.Comfort));
            fields.Add($"model {bed.Model ?? "look"}");
            fields.Add($"icon {bed.Icon ?? "look"}");
            fields.Add(bed.Lies is { } spot ? $"lies {Number(spot.X)},{Number(spot.Y)},{Number(spot.Z)} facing {Number(spot.Facing)}" : "lies look");
            fields.Add(ShowRecipe(bed.Recipe));
            fields.Add(ShowOutside(bed.OutsideBase));
        }
        else if (spec is PropSpec prop)
        {
            fields.Add($"looks like {prop.LooksLike}");
            fields.Add(ShowComfort(prop.Comfort));
            fields.Add($"model {prop.Model ?? "look"}");
            fields.Add($"icon {prop.Icon ?? "look"}");
            fields.Add(ShowRecipe(prop.Recipe));
            fields.Add(ShowOutside(prop.OutsideBase));
            if (prop.Colliders is { Count: > 0 } boxes)
                fields.Add($"colliders {boxes.Count}: {string.Join(" | ", boxes.Select(b =>
                    $"{Number(b.Width)}x{Number(b.Height)}x{Number(b.Depth)} at {Number(b.X)},{Number(b.Y)},{Number(b.Z)}"))}");
        }
        return (true, string.Join("; ", fields));
    }

    // `legends test drop <mod>:<name>|<game item> [player name]`: one of the pipeline's own items, never a bed, prop or
    // recipe (those have no look on the ground), or a game item by its debug name, so ours can be compared with the
    // game's dropped the same way. Id is 0 for a game item, which the game looks up by Name. Player is "" for whoever ran
    // the command.
    public (bool Ok, string Message, uint Id, string Name, string Player) ParseDrop(string text)
    {
        const string Usage = "legends test drop <mod>:<name>|<game item> [player name]";
        static (bool, string, uint, string, string) No(string why) => (false, why, 0, "", "");
        var parts = text.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return No(Usage);
        var target = parts[0];
        var player = parts.Length > 1 ? parts[1].Trim() : "";
        var cut = target.IndexOf(':');
        if (cut < 0)
        {
            // Narrower than the names give takes (letters, digits, _, . and -) on purpose: a two-word item name typed by
            // mistake ("Tool Torch") must not read as an item and a player. All 4262 debug names in the item table of
            // Kiln.Items (SDK 33.4) carry an underscore, as Tool_Torch01 does.
            if (!GameItemName().IsMatch(target) || !target.Contains('_')) return No($"'{target}' is not <mod>:<name> or a game item's name. {Usage}");
            return (true, "", 0, target, player);
        }
        if (cut == 0) return No($"'{target}' is not <mod>:<name>. {Usage}");
        var (modId, name) = (target[..cut], target[(cut + 1)..]);
        var found = All.Where(r => r.ModId == modId && r.Name == name).ToList();
        if (found.Count == 0) return No($"{target} is not an item core has. legends items lists them.");
        if (found.FirstOrDefault(r => r.Kind == "item") is not { } item)
            return No(found.Any(r => IsBlock(r.Kind)) ? $"{target} is a bed or prop, not an item." : $"{target} is a recipe, not an item.");
        if (item.State != "registered") return No($"{target} is not registered ({item.State}: {item.Problem}).");
        return (true, "", item.Id, name, player);
    }

    static string YesNo(bool on) => on ? "yes" : "no";

    // Invariant and shortest: 5, 0.1.
    static string Number(double n) => n.ToString(CultureInfo.InvariantCulture);

    static string ShowComfort(ComfortSpec? comfort) => comfort is null
        ? "comfort look"
        : $"comfort {comfort.Category.Trim().ToLowerInvariant()} {comfort.Amount} range {Number(comfort.Range)} warmth {comfort.Warmth}";

    static string ShowRecipe(BlockRecipeSpec? recipe) => recipe is null
        ? "recipe none"
        : $"recipe {recipe.Station} {string.Join(", ", recipe.Inputs.Select(s => $"{s.Count} {s.Item}"))}";

    static string ShowOutside(bool? outsideBase) => outsideBase is { } outside ? $"outside base {YesNo(outside)}" : "outside base look";

    static string? CheckMod(string modId) => string.IsNullOrWhiteSpace(modId) ? "no mod id" : null;

    static string? CheckGuid(Guid guid) => guid == Guid.Empty ? "the GUID is empty: write a fixed one and never change it" : null;

    static string? CheckName(string name) =>
        name is not null && ItemName().IsMatch(name) ? null : $"Name '{name}' is not 3 to 64 letters, digits and underscores starting with a letter";

    static string? Blank(string text, string field) => string.IsNullOrWhiteSpace(text) ? $"{field} is blank" : null;

    static string? CheckStation(string station, string field = "Station") =>
        station == "hand" || (station is not null && Workshop().IsMatch(station)) ? null : $"{field} '{station}' is not hand or 0x and 8 hex digits";

    static string? CheckBlockName(string name) =>
        name is not null && BedName().IsMatch(name) ? null : $"Name '{name}' is not 3 to 64 lower-case letters, digits and hyphens";

    // Kiln's ComfortCategory by name, any case; null for anything else, a number included.
    static ComfortCategory? CategoryOf(string? name)
    {
        var trimmed = name?.Trim() ?? "";
        var match = Enum.GetNames<ComfortCategory>().FirstOrDefault(n => string.Equals(n, trimmed, StringComparison.OrdinalIgnoreCase));
        return match is null ? null : Enum.Parse<ComfortCategory>(match);
    }

    // Bounds inclusive. Written as !(in range) so NaN is refused too.
    static string? CheckComfort(ComfortSpec? comfort)
    {
        if (comfort is null) return null;
        if (CategoryOf(comfort.Category) is null)
            return $"Comfort.Category '{comfort.Category}' is not one of {string.Join(", ", Enum.GetNames<ComfortCategory>().Select(n => n.ToLowerInvariant()))}";
        if (comfort.Amount is < 0 or > 10) return $"Comfort.Amount is {comfort.Amount}, not 0 to 10";
        if (!(comfort.Range >= 1 && comfort.Range <= 30)) return $"Comfort.Range is {Number(comfort.Range)}, not 1 to 30 metres";
        if (comfort.Warmth is < 0 or > 10) return $"Comfort.Warmth is {comfort.Warmth}, not 0 to 10";
        return null;
    }

    static string? CheckRecipe(BlockRecipeSpec? recipe) =>
        recipe is null ? null : CheckStation(recipe.Station, "Recipe.Station") ?? CheckStacks(recipe.Inputs, "Recipe.Inputs");

    // A path in the mod's own folder: relative, no drive, no leading slash and no ".." part, either slash.
    static bool InModFolder(string path, params string[] endings)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Contains(':') || path[0] is '/' or '\\') return false;
        if (path.Split('/', '\\').Any(part => part.Length == 0 || part == "..")) return false;
        return endings.Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase) && path.Length > e.Length);
    }

    static string? CheckModel(string? model) =>
        model is null || InModFolder(model, ".glb", ".gltf") ? null : $"Model '{model}' is not a .glb or .gltf path in the mod's own folder";

    static string? CheckIcon(string? icon, string? model)
    {
        if (icon is null) return model is null ? null : "Icon is needed with a Model: the item's picture does not come from its model";
        if (icon.StartsWith("item:", StringComparison.Ordinal) && GameItemName().IsMatch(icon[5..])) return null;
        return InModFolder(icon, ".png") ? null : $"Icon '{icon}' is not a .png path in the mod's own folder or item:<name>";
    }

    // Bounds inclusive, written as !(in range) so NaN is refused too. A size of 0 has no inside, so it must be more.
    static string? CheckColliders(IReadOnlyList<BoxSpec>? boxes, string? model)
    {
        if (boxes is null) return null;
        if (model is null) return "Colliders need a Model of the prop's own: a game look keeps its own collision";
        if (boxes.Count is 0 or > MaxBoxes) return $"Colliders has {boxes.Count} boxes, not 1 to {MaxBoxes}";
        for (var i = 0; i < boxes.Count; i++)
        {
            if (boxes[i] is not { } box) return $"Colliders[{i}] is null";
            foreach (var (field, n) in new[] { ("Width", box.Width), ("Height", box.Height), ("Depth", box.Depth) })
                if (!(n > 0 && n <= MaxBox)) return $"Colliders[{i}].{field} is {Number(n)}, not more than 0 and at most {MaxBox} metres";
            foreach (var (field, n) in new[] { ("X", box.X), ("Y", box.Y), ("Z", box.Z) })
                if (!(n >= -MaxBox && n <= MaxBox)) return $"Colliders[{i}].{field} is {Number(n)}, not -{MaxBox} to {MaxBox} metres";
        }
        return null;
    }

    static string? CheckPlacingSize(SizeSpec? size)
    {
        if (size is null) return null;
        foreach (var (field, n) in new[] { ("Width", size.Width), ("Height", size.Height), ("Depth", size.Depth) })
            if (!(n > 0 && n <= MaxBox)) return $"PlacingSize.{field} is {Number(n)}, not more than 0 and at most {MaxBox} metres";
        return null;
    }

    static string? CheckSpot(SpotSpec? spot)
    {
        if (spot is null) return null;
        foreach (var (field, n) in new[] { ("Lies.X", spot.X), ("Lies.Y", spot.Y), ("Lies.Z", spot.Z) })
            if (!(n >= -MaxSpot && n <= MaxSpot)) return $"{field} is {Number(n)}, not -4 to 4 metres";
        if (!(spot.Facing >= 0 && spot.Facing <= 360)) return $"Lies.Facing is {Number(spot.Facing)}, not 0 to 360 degrees";
        return null;
    }

    static string? CheckStacks(IReadOnlyList<(string Item, int Count)>? stacks, string field)
    {
        if (stacks is null || stacks.Count is 0 or > MaxStacks) return $"{field} has {stacks?.Count ?? 0} stacks, not 1 to {MaxStacks}";
        foreach (var (item, count) in stacks)
        {
            if (string.IsNullOrWhiteSpace(item)) return $"{field} has a blank item name";
            if (count is < 1 or > MaxCount) return $"{field} asks {count} {item}, not 1 to {MaxCount}";
        }
        return null;
    }
}

using System.Numerics;
using Kiln;
using LivingLegends.Api;

namespace LegendsItemsProof;

// Registers its things through Legends.Items, as Larder 1.3.1 and Lethargy's camping kit will. Core logs a line for
// each (`items: legends-items-proof:<name> registered 0x...`), lists them with `legends items` and shows every field it
// handed Kiln for a bed or prop with `legends items show legends-items-proof:<name>`.
public sealed class LegendsItemsProofMod : Mod
{
    public const string Id = "legends-items-proof";

    const string Twigs = "Material_T1_Twigs";

    static readonly string[] Weathers = ["dry", "wet", "stormy"];

    // What the proof shares through core's mod links. Kept in memory only: the links promise nothing saved.
    readonly Dictionary<string, bool> lit = [];
    string weather = "dry";
    bool linked;

    // The second way to the hip, tried beside core's place: the proof lantern as a creature visual on the player's
    // pelvis. A visual ends with the body and isn't saved, so each player who asked for one is kept here by key, and
    // the tick asks again after a rejoin or a death.
    CreatureVisualHandle? hipVisual;
    readonly Dictionary<string, HipVisual> hipVisuals = [];
    ulong steps;

    sealed class HipVisual
    {
        public EntityId Player;
        public CreatureVisualAttachment? Visual;
        public bool ToldNull;
    }

    public override void OnLoad()
    {
        if (!Legends.Supports("1.4", Id) || !Legends.Has("props"))
        {
            Log.Warn("Living Legends core has no beds and props here; nothing registered");
            return;
        }

        // Shaped like Larder's spoiled items: a copy of Twigs with a picture of its own. A GUID of its own too: it must
        // never take one of Larder's.
        Legends.Items.Register(Id, new ItemSpec
        {
            Guid = Guid.Parse("5944a187-2395-4c90-a92b-0b2e7f4c119a"),
            Name = "LegendsProof_SpoiledThing",
            LooksLike = Twigs,
            DisplayName = "Proof Spoiled Thing",
            Description = "A test item from legends-items-proof. Its picture is the proof mod's own.",
            Icon = "icons/proof-spoiled.png",
        });
        // A 1.1 bed, unchanged: a spawn point that sleeps the night through.
        Legends.Items.Register(Id, new BedSpec
        {
            Name = "proof-bed",
            LooksLike = "Prop_Decoration_Comfort1_T0_Bed_Cot",
            DisplayName = "Proof Bed",
        });
        // Living Lethargy's sleeping bag from camp_kit.blend (CC BY 4.0, see LivingLethargy\art\source\CREDITS.md),
        // stretched to the game's bed, 1 m by 3 m (models-src/camp.py). It runs along x as the Camp Bed it starts from
        // does (2.8 m along x), so that bed's collision and lying spot run along it too: 0.155 m high with the head end
        // raised to 0.25 m at -x. The player lies on top of it, along it, head at -x.
        Legends.Items.Register(Id, new BedSpec
        {
            Name = "proof-bedroll",
            LooksLike = "Prop_Decoration_Comfort1_T0_Bed_Cot",
            DisplayName = "Proof Bedroll",
            Description = "A test bedroll from legends-items-proof. Sleep on it anywhere; the night still runs its course.",
            Model = "models/proof-bedroll.glb",
            Icon = "icons/proof-bedroll.png",
            Lies = new SpotSpec { X = 0, Y = 0.15, Z = 0, Facing = 90 },
            SkipsNight = false,
            Comfort = new ComfortSpec { Category = "bed", Amount = 3 },
            OutsideBase = true,
            Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [(Twigs, 1)] },
        });
        // The game has no tent, and a banner has no comfort of its own, so whatever comfort it shows is this one.
        Legends.Items.Register(Id, new PropSpec
        {
            Name = "proof-tent",
            LooksLike = "Prop_Decoration_Ancients_Banner_Standing_01",
            DisplayName = "Proof Tent",
            Description = "A test tent from legends-items-proof. It stands where a banner would.",
            // The Sketchfab tent from Lethargy's camp_kit.blend, raised to 1.2 m side walls under a 2.8 m ridge and
            // stretched to 4.2 m long, its back closed by a panel of its own fabric, its poles a frame inside each end
            // (models-src/camp.py): 3.2 m wide, so a player stands in it and a 3 m bag fits along a side. Its picture is
            // still the TIENDA tent's. Not cleared to ship: its licence isn't in CREDITS.md yet.
            Model = "models/proof-tent.glb",
            Icon = "icons/proof-tent.png",
            // Measured from the model: the ridge runs along z, the walls at x -1.6 and 1.6, z -2.1 to 2.1. Boxes have
            // no tilt, so the sides stop at the walls' 1.2 m and the roof is one slab at the ridge; the back (-z) is
            // closed and the front (+z) stays open to walk in.
            Colliders = Legends.Has("colliders")
                ?
                [
                    new BoxSpec { X = 0, Y = 1.4, Z = -2.05, Width = 3.2, Height = 2.8, Depth = 0.1 },
                    new BoxSpec { X = -1.45, Y = 0.6, Z = 0, Width = 0.3, Height = 1.2, Depth = 4.1 },
                    new BoxSpec { X = 1.45, Y = 0.6, Z = 0, Width = 0.3, Height = 1.2, Depth = 4.1 },
                    new BoxSpec { X = 0, Y = 2.75, Z = 0, Width = 1.2, Height = 0.1, Depth = 4.1 },
                ]
                : null,
            Comfort = new ComfortSpec { Category = "carpet", Amount = 2 },
            Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [(Twigs, 2)] },
        });
        // Warmer than the bonfire it looks like (its own warmth is 2).
        Legends.Items.Register(Id, new PropSpec
        {
            Name = "proof-campfire",
            LooksLike = "Prop_Decoration_Comfort2_T1_Hearth_Bonfire",
            DisplayName = "Proof Campfire",
            Description = "A test campfire from legends-items-proof. Stand beside it to keep warm.",
            Comfort = new ComfortSpec { Category = "hearth", Amount = 4, Range = 8, Warmth = 3 },
            OutsideBase = true,
            Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [(Twigs, 3)] },
        });

        if (!Legends.Supports("1.5", Id))
        {
            Log.Warn("Living Legends core has no contract 1.5 here; the models, hip, colliders, links and pack are left out");
            return;
        }
        RegisterModels();
        RegisterPack();
        ShareValues();
        DefineHipVisual();
    }

    // Core's old hip offset and turn, in the pelvis joint's axes (x up, y the wearer's left, z forward): the model hangs
    // from its origin at the right edge of the belt, its glTF +y turned to the joint's up.
    void DefineHipVisual()
    {
        try
        {
            hipVisual = Blocks.Define("proof-hip-visual", new CreatureVisualBlock
            {
                Model = "models/proof-lantern-hip",
                Point = "Pelvis",
                Offset = new Vector3(-0.05f, -0.26f, 0.04f),
                Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2),
            });
            Context.Tick.Pre += OnPre;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or ArgumentException or InvalidOperationException)
        {
            Log.Warn($"proof: no hip visual here: {ex.Message}");
        }
    }

    public override void OnUnload()
    {
        foreach (var asked in hipVisuals.Values) asked.Visual?.Remove();
        hipVisuals.Clear();
    }

    // Once a second: a player whose visual ended (a rejoin gives a new body, a death ends it) gets it asked for again.
    void OnPre(in TickInfo tick)
    {
        if (hipVisuals.Count == 0 || ++steps % 60 != 0) return;
        foreach (var (key, asked) in hipVisuals)
        {
            if (Current(key) is not { } p) continue;
            if (asked.Visual is { Status: not AttachmentStatus.Ended } && p.Entity == asked.Player) continue;
            AskHipVisual(p, asked, "asked again on");
        }
    }

    static Player? Current(string key)
    {
        try { return Players.All.FirstOrDefault(p => p.InGame && Legends.PlayerKey(p.Entity) == key); }
        catch (KilnUnavailableException) { return null; }
    }

    // A null answer is logged once until it attaches, so a player Kiln refuses doesn't fill the log each second.
    string AskHipVisual(Player p, HipVisual asked, string what)
    {
        asked.Player = p.Entity;
        // Kiln off reads as Kiln's null: the line below says why.
        try { asked.Visual = hipVisual!.Attach(EntityRef.Of(p.Entity)); }
        catch (KilnUnavailableException) { asked.Visual = null; }
        if (asked.Visual is { } visual)
        {
            asked.ToldNull = false;
            return Tell($"proof: hip visual {what} {p.Name}: {visual.Status}");
        }
        var line = $"proof: hip visual not attached to {p.Name}: Kiln answered null; points {PointsOf(p)}; attachments.visuals: "
                   + (Capabilities.Is("attachments.visuals") ? "yes" : Capabilities.Why("attachments.visuals"));
        if (asked.ToldNull) return line;
        asked.ToldNull = true;
        return Tell(line);
    }

    static string PointsOf(Player p)
    {
        try
        {
            var points = CreatureVisuals.Points(EntityRef.Of(p.Entity), new Dictionary<string, BodyAttachmentPoint>());
            return points.Count > 0 ? string.Join(", ", points) : "none";
        }
        catch (KilnUnavailableException ex) { return $"none ({ex.Message})"; }
    }

    string Tell(string line)
    {
        Log.Info(line);
        return line;
    }

    void RegisterModels()
    {
        if (!Legends.Has("item-models") || !Legends.Has("hip-models") || !Legends.Has("colliders")) return;

        // A few boxes 0.32 m tall, hanging below its origin at the grip, and standing on the ground as the upright lantern
        // (models-src/lanterns.py). A held light, so the hand holds this model and it burns down like the game's torch,
        // which players without the mod see instead. Three strengths of the same light (blocks/proof-lights.json), to
        // match one against the torch by eye.
        Legends.Items.Register(Id, new ItemSpec
        {
            Guid = Guid.Parse("52423ab7-e2ff-440e-96d9-4cdb4fc10b8f"),
            Name = "LegendsProof_Lantern",
            LooksLike = "Tool_Torch01",
            DisplayName = "Proof Lantern 10",
            Description = "A test lantern from legends-items-proof, the dimmest of three. Hold it like a torch: it lights the way for 30 minutes.",
            Model = "models/proof-lantern.glb",
            Icon = "icons/proof-lantern.png",
            Light = new HeldLightSpec { BurnSeconds = 1800, Vfx = "proof-light-10", GroundModel = "models/proof-lantern-ground.glb" },
        });
        Legends.Items.Register(Id, new ItemSpec
        {
            Guid = Guid.Parse("46dddbf0-3a0c-4a5c-ab65-3c3bd1848073"),
            Name = "LegendsProof_Lantern14",
            LooksLike = "Tool_Torch01",
            DisplayName = "Proof Lantern 14",
            Description = "A test lantern from legends-items-proof, the middle of three. Hold it like a torch: it lights the way for 30 minutes.",
            Model = "models/proof-lantern.glb",
            Icon = "icons/proof-lantern.png",
            Light = new HeldLightSpec { BurnSeconds = 1800, Vfx = "proof-light-14", GroundModel = "models/proof-lantern-ground.glb" },
        });
        Legends.Items.Register(Id, new ItemSpec
        {
            Guid = Guid.Parse("11f9fd31-37f4-41a8-abc9-aea1fe2f592f"),
            Name = "LegendsProof_Lantern18",
            LooksLike = "Tool_Torch01",
            DisplayName = "Proof Lantern 18",
            Description = "A test lantern from legends-items-proof, the brightest of three. Hold it like a torch: it lights the way for 30 minutes.",
            Model = "models/proof-lantern.glb",
            Icon = "icons/proof-lantern.png",
            Light = new HeldLightSpec { BurnSeconds = 1800, Vfx = "proof-light-18", GroundModel = "models/proof-lantern-ground.glb" },
        });
        // Its recipe names it as written; core sends Kiln's name for the block's item.
        Legends.Items.Register(Id, new RecipeSpec
        {
            Guid = Guid.Parse("26764e33-e940-4b74-97e2-c416306b1467"),
            Name = "LegendsProof_Lantern_Recipe",
            Station = "hand",
            Inputs = [(Twigs, 1)],
            Outputs = [("LegendsProof_Lantern", 1)],
        });
        // The game's Flat Bread with a picture of its own and its effect. A food with a model of its own would have to be
        // an item block, which can't start from a game food, so it has none.
        Legends.Items.Register(Id, new ItemSpec
        {
            Guid = Guid.Parse("494b68ee-107b-41ba-8fcc-58628b67ff86"),
            Name = "LegendsProof_Bread",
            LooksLike = "Food_T3_dish_grain_baked_FlatBread",
            DisplayName = "Proof Bread",
            Description = "A test bread from legends-items-proof. It is the game's flat bread with a picture of its own.",
            Icon = "icons/proof-bread.png",
        });
        // Hung at the hip by core up to 1.3.0-test.3 and kept registered, so a test world holding one keeps it. Never
        // built, so it has no recipe. It starts from the banner rather than a torch so it brings no flame of the game's.
        Legends.Items.Register(Id, new PropSpec
        {
            Name = "proof-lantern-hip",
            LooksLike = "Prop_Decoration_Ancients_Banner_Standing_01",
            DisplayName = "Proof Lantern (hip)",
            Description = "The proof lantern as it hangs at a player's hip.",
            Model = "models/proof-lantern-hip.glb",
            Icon = "icons/proof-lantern.png",
        });
    }

    void RegisterPack()
    {
        if (!Legends.Has("packs")) return;

        // A rolled bundle of its own (models-src/camp.py), 0.42 m high and 0.84 m long, so it places as itself and not
        // as the banner it starts from.
        Legends.Items.Register(Id, new PropSpec
        {
            Name = "proof-pack",
            LooksLike = "Prop_Decoration_Ancients_Banner_Standing_01",
            DisplayName = "Proof Camp Pack",
            Description = "A test camp pack from legends-items-proof. Place it and it turns into a tent, a bedroll and a campfire.",
            Model = "models/proof-pack.glb",
            Icon = "icons/proof-pack.png",
            OutsideBase = true,
            Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [(Twigs, 1)] },
            // From the tent's back to the far side of the fire: the game's ghost shows where the whole camp fits.
            PlacingSize = new SizeSpec { Width = 3.4, Height = 3, Depth = 7.4 },
        });
        // Centred on the pack, which is the camp's middle, since its placing box is centred on it: the tent from z -3.7
        // (its back) to 0.5 (its open end). The bag lies along the tent's left side (x -1.3 to -0.3), head to the closed
        // back, leaving a 1 m walkway beside the ridge; it runs along x, so it turns 270 to lie along the tent. The
        // campfire is 2.5 m in front of the open end.
        Legends.Items.Register(Id, new PackSpec
        {
            Pack = "proof-pack",
            Pieces =
            [
                new PieceSpec { Prop = "proof-tent", X = 0, Y = 0, Z = -1.6, Facing = 0 },
                new PieceSpec { Prop = "proof-bedroll", X = -0.8, Y = 0, Z = -2.1, Facing = 270 },
                new PieceSpec { Prop = "proof-campfire", X = 0, Y = 0, Z = 3, Facing = 0 },
            ],
            Check = place => Legends.Packs.Of(Id, place.PlayerKey).Count > 0 ? "You already have a camp set up." : null,
            Unpacked = camp => Log.Info($"proof: camp unpacked for {camp.PlayerKey} at {camp.X:0.##},{camp.Y:0.##},{camp.Z:0.##}"),
            PackedUp = camp => Log.Info($"proof: camp packed up for {camp.PlayerKey}"),
        });

        // Both use something up: the proof's own bedroll, by the name Kiln gives its block's item, and the stand-in
        // mod items-test's bundle, another Living mod's item.
        Legends.Items.Register(Id, new RecipeSpec
        {
            Guid = Guid.Parse("1842792b-09df-47d3-818a-7756e8fa5bce"),
            Name = "LegendsProof_UsesBedroll_Recipe",
            Station = "hand",
            Inputs = [("legends-items-proof.proof-bedroll", 1)],
            Outputs = [("LegendsProof_SpoiledThing", 1)],
        });
        Legends.Items.Register(Id, new RecipeSpec
        {
            Guid = Guid.Parse("0be39522-2897-4569-b68b-3ae5192433d4"),
            Name = "LegendsProof_UsesBundle_Recipe",
            Station = "hand",
            Inputs = [("LegendsTest_Bundle", 1)],
            Outputs = [("LegendsProof_SpoiledThing", 1)],
        });
    }

    void ShareValues()
    {
        if (!Legends.Has("links")) return;

        var (ok, message) = Legends.Links.Share(Id,
        [
            SharedValue.YesNo("proof-lit", playerKey => lit.GetValueOrDefault(playerKey)),
            SharedValue.Word("proof-weather", Weathers, () => weather),
        ]);
        linked = ok;
        if (!ok) Log.Warn(message);
    }

    [Command("proof hip", Description = "Test: puts the proof lantern in core's hip place on a player, or takes it off: proof hip on|off [player name]", Permission = CommandPermission.Admin)]
    string HipCommand(CommandContext c, [Greedy] string text = "")
    {
        var (word, player, why) = WordAndPlayer(c, text, ["on", "off"]);
        if (player is not { } p) return why;
        var (_, message) = word == "on" ? Legends.Hip.Show(Id, p.Entity, "proof-hip-lantern") : Legends.Hip.Hide(Id, p.Entity);
        Log.Info(message);
        return message;
    }

    [Command("proof hip visual", Description = "Test: the proof lantern as a creature visual on a player's pelvis: proof hip visual on|off|status [player name]", Permission = CommandPermission.Admin)]
    string HipVisualCommand(CommandContext c, [Greedy] string text = "")
    {
        var (word, player, why) = WordAndPlayer(c, text, ["on", "off", "status"]);
        if (player is not { } p) return why;
        if (hipVisual is null) return Tell("proof: no hip visual here (its block wasn't defined)");
        var key = Legends.PlayerKey(p.Entity);
        hipVisuals.TryGetValue(key, out var asked);
        switch (word)
        {
            case "on":
                asked?.Visual?.Remove();
                asked = new HipVisual();
                hipVisuals[key] = asked;
                return AskHipVisual(p, asked, "asked on");
            case "off":
                asked?.Visual?.Remove();
                hipVisuals.Remove(key);
                return Tell($"proof: hip visual off {p.Name}");
            default:
                return Tell(asked?.Visual is { } visual ? $"proof: hip visual on {p.Name}: {visual.Status}" : $"proof: no hip visual asked for {p.Name}");
        }
    }

    [Command("proof lit", Description = "Test: sets the shared value proof-lit for a player: proof lit on|off [player name]", Permission = CommandPermission.Admin)]
    string LitCommand(CommandContext c, [Greedy] string text = "")
    {
        if (!linked) return NotLinked;
        var (word, player, why) = WordAndPlayer(c, text, ["on", "off"]);
        if (player is not { } p) return why;
        lit[Legends.PlayerKey(p.Entity)] = word == "on";
        var answer = $"proof: proof-lit for {p.Name} is now {(word == "on" ? "yes" : "no")}";
        Log.Info(answer);
        return answer;
    }

    [Command("proof weather", Description = "Test: sets the shared value proof-weather: proof weather dry|wet|stormy", Permission = CommandPermission.Admin)]
    string WeatherCommand(CommandContext c, [Greedy] string text = "")
    {
        if (!linked) return NotLinked;
        var word = text.Trim().ToLowerInvariant();
        if (!Weathers.Contains(word)) return "proof weather dry|wet|stormy";
        weather = word;
        var answer = $"proof: proof-weather is now {word}";
        Log.Info(answer);
        return answer;
    }

    [Command("proof read", Description = "Test: reads a shared value through Living Legends core: proof read <mod>:<name> [player name]", Permission = CommandPermission.Admin)]
    string ReadCommand(CommandContext c, [Greedy] string text = "")
    {
        var parts = text.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts[0].Split(':') is not [{ Length: > 0 } modId, { Length: > 0 } name]) return "proof read <mod>:<name> [player name]";
        var named = parts.Length > 1 ? parts[1] : "";
        var player = PlayerNamed(c, named);
        if (player is null && named.Length > 0) return NoSuchPlayer;
        // A joined game and the server console find no caller. A world value needs none; a player value reads "not there".
        var key = player is null ? null : Legends.PlayerKey(player.Entity);
        var value = Legends.Links.Read(modId, name, key) ?? "not there";
        var answer = $"proof: {modId}:{name} = {value}";
        Log.Info(answer);
        return answer;
    }

    const string NotLinked = "proof: Living Legends core shares no values here (it needs contract 1.5)";
    const string NoSuchPlayer = "proof: no such player in the world (run it as a player, or name one)";

    static (string Word, Player? Player, string Why) WordAndPlayer(CommandContext c, string text, string[] words)
    {
        var parts = text.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var word = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";
        if (!words.Contains(word)) return (word, null, $"{string.Join("|", words)} [player name]");
        var player = PlayerNamed(c, parts.Length > 1 ? parts[1] : "");
        return (word, player, player is null ? NoSuchPlayer : "");
    }

    static Player? PlayerNamed(CommandContext c, string name)
    {
        try
        {
            if (name.Trim().Length > 0)
                return Players.All.FirstOrDefault(p => p.InGame && string.Equals(p.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
            return c.Source.Player != EntityId.None && Players.Find(c.Source.Player) is { InGame: true } caller ? caller : null;
        }
        catch (KilnUnavailableException)
        {
            return null;
        }
    }
}

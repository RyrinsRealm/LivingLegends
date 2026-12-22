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
        // Living Lethargy's sleeping bag from camp_kit.blend (CC BY 4.0, see LivingLethargy\art\source\CREDITS.md). It
        // runs along its z axis, 2 m long and 0.155 m high, with the head end raised to 0.25 m at -z: the player lies on
        // top of it, along it, head at -z. Facing 180 put the head at the foot in core 1.2.0-test.2, so it faces 0.
        // The mattress it starts from would put them across it.
        Legends.Items.Register(Id, new BedSpec
        {
            Name = "proof-bedroll",
            LooksLike = "Prop_Decoration_Comfort1_T0_Bed_CrudeMatress",
            DisplayName = "Proof Bedroll",
            Description = "A test bedroll from legends-items-proof. Sleep on it anywhere; the night still runs its course.",
            Model = "models/proof-bedroll.glb",
            Icon = "icons/proof-bedroll.png",
            Lies = new SpotSpec { X = 0, Y = 0.15, Z = 0, Facing = 0 },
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
            // The Sketchfab tent from Lethargy's camp_kit.blend: 3 m by 2.85 m of fabric, 4.2 m across its poles, 2.06 m high, so a player walks in. Its
            // picture is still the TIENDA tent's. Not cleared to ship: its licence isn't in CREDITS.md yet.
            Model = "models/proof-tent.glb",
            Icon = "icons/proof-tent.png",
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
    }
}

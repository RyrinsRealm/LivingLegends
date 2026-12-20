using Kiln;
using LivingLegends.Api;

namespace LegendsItemsProof;

// Registers its two things through Legends.Items, as Larder 1.3.1 and Lethargy's camping kit will. Core logs a line for
// each (`items: legends-items-proof:<name> registered 0x...`) and lists them with `legends items`.
public sealed class LegendsItemsProofMod : Mod
{
    public const string Id = "legends-items-proof";

    public override void OnLoad()
    {
        if (!Legends.Supports("1.3", Id) || !Legends.Has("items"))
        {
            Log.Warn("Living Legends core has no item pipeline here; nothing registered");
            return;
        }

        // Shaped like Larder's spoiled items: a copy of Twigs with a picture of its own. A GUID of its own too: it must
        // never take one of Larder's.
        Legends.Items.Register(Id, new ItemSpec
        {
            Guid = Guid.Parse("5944a187-2395-4c90-a92b-0b2e7f4c119a"),
            Name = "LegendsProof_SpoiledThing",
            LooksLike = "Material_T1_Twigs",
            DisplayName = "Proof Spoiled Thing",
            Description = "A test item from legends-items-proof. Its picture is the proof mod's own.",
            Icon = "icons/proof-spoiled.png",
        });
        Legends.Items.Register(Id, new BedSpec
        {
            Name = "proof-bed",
            LooksLike = "Prop_Decoration_Comfort1_T0_Bed_Cot",
            DisplayName = "Proof Bed",
        });
    }
}

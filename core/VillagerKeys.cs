namespace LivingLegends;

// The game's NpcId (Villager.NpcId) to the villager key chapters use in legends/*.json. Same ids as Living Larder's
// NpcKeys.cs. The "_8k_versionN" copies are the same crafter placed in another base; they share one key.
public static class VillagerKeys
{
    public static readonly Dictionary<uint, string> ByNpcId = new()
    {
        [0x45f99636] = "alchemist01",
        [0xfb1750bc] = "alchemist01",
        [0xa43a1c9c] = "alchemist01",
        [0x706005bf] = "alchemist01",
        [0xf1d74b27] = "alchemist01",
        [0xbc5392c2] = "alchemist_assistant_01",
        [0x4152e34b] = "ancientresearcher_lorainecrim",
        [0xdbe843b0] = "barber01",
        [0x61c3a227] = "bard_assistant_01",
        [0x0d03a526] = "bard01",
        [0xbe9e546a] = "blacksmith01",
        [0xa0e43e02] = "blacksmith01",
        [0xeb1bb837] = "blacksmith01",
        [0x8d401fab] = "blacksmith01",
        [0x47a2094a] = "blacksmith01",
        [0x672da6c9] = "blacksmith_assistant_01",
        [0xbed87b01] = "carpenter01",
        [0xc8712cfa] = "carpenter01",
        [0x570eceb6] = "carpenter01",
        [0x9e996d4f] = "carpenter01",
        [0x7d67b52d] = "carpenter01",
        [0x791af043] = "carpenter_assistant_01",
        [0xa6bc681b] = "chinesenewyear_trader",
        [0x80b21c38] = "cryptkeeper_assistant_01",
        [0x2d2bd59c] = "cryptkeeper01",
        [0x637b560c] = "farmer_assistant_01",
        [0x3a15c8aa] = "farmer01",
        [0xf9e8ff42] = "fisher_trader",
        [0x615888e2] = "hunter_assistant_01",
        [0x85a55c92] = "hunter01",
        [0xe66c53b5] = "hannah_reed",
        [0x5c74ee50] = "marianne_reed",
        [0x7a444dcd] = "gabrielle_fairburn",
        [0x84cd3e51] = "kaori_conway",
        [0xe58a38d5] = "gunther_galeforth",
        [0x6a0d3200] = "ramone_jones",
        [0x59419e19] = "oscar_godwin",
        [0x8ab373fb] = "anton_godwin",
        [0xabed4b43] = "robert_gibson",
        [0x0c8b314d] = "hugo_vanderhall",
    };

    // Who each key is, for logs and `legends villagers`.
    public static readonly Dictionary<string, string> Names = new()
    {
        ["blacksmith01"] = "Oswald Anders",
        ["blacksmith_assistant_01"] = "Rochelle Anders",
        ["alchemist01"] = "Balthazar",
        ["alchemist_assistant_01"] = "Lady LeClair",
        ["carpenter01"] = "Cade Hawthorn",
        ["carpenter_assistant_01"] = "Aunt Braelyn",
        ["hunter01"] = "Athalan Skree",
        ["hunter_assistant_01"] = "Galen Yager",
        ["farmer01"] = "Emily Fray",
        ["farmer_assistant_01"] = "Fenrig Mills, Jr.",
        ["cryptkeeper01"] = "the Collector",
        ["cryptkeeper_assistant_01"] = "the Nameless One",
        ["bard01"] = "Valory",
        ["bard_assistant_01"] = "Chester Loft",
        ["chinesenewyear_trader"] = "Mei-Yin Chen",
        ["fisher_trader"] = "Captain Melville Fontane",
        ["barber01"] = "Elio Ricci",
        ["ancientresearcher_lorainecrim"] = "Loraine Crim",
        ["hannah_reed"] = "Hannah Reed",
        ["marianne_reed"] = "Marianne Reed",
        ["gabrielle_fairburn"] = "Gabrielle Fairburn",
        ["kaori_conway"] = "Kaori Conway",
        ["gunther_galeforth"] = "Gunther Galeforth",
        ["ramone_jones"] = "Ramone Jones",
        ["oscar_godwin"] = "Oscar Godwin",
        ["anton_godwin"] = "Anton Godwin",
        ["robert_gibson"] = "Robert Gibson",
        ["hugo_vanderhall"] = "Hugo Vanderhall",
    };

    public static string? KeyOf(uint npcId) => ByNpcId.TryGetValue(npcId, out var k) ? k : null;
    public static string NameOf(string key) => Names.TryGetValue(key, out var n) ? n : key;
}

using Kiln;

namespace LivingLegends;

// The villagers who can fight, for Vanguards and Sidekicks alike: their template gets a combat body in OnBoot (a
// VillagerCombatBlock), and each has the one fighting style he uses for either role (phase 1: Unarmed, SwordAndShield,
// DualDaggers). Casters fight unarmed until Kiln has ranged and magic styles.
//
// Kiln 31.33 takes the villagers on the player's skeleton (townsfolk and crafters' assistants). The crafters on a skeleton
// of their own (Oswald, Cade, Valory, ...) have no body before Kiln's phase 2: they guard or follow without fighting.
internal static class Fighters
{
    // Vanguards (the design bible's five, minus Oswald).
    static readonly Dictionary<string, (string Template, VillagerFightStyle Style)> VanguardBodies = new()
    {
        ["blacksmith_assistant_01"] = ("game:npc_workshop_blacksmith_assistant_01", VillagerFightStyle.SwordAndShield), // Rochelle
        ["carpenter_assistant_01"] = ("game:npc_workshop_carpenter_assistant_01", VillagerFightStyle.DualDaggers),     // Aunt Braelyn
        ["oscar_godwin"] = ("game:townsfolk_male_villager_03_oscargodwin", VillagerFightStyle.Unarmed),
        ["ramone_jones"] = ("game:townsfolk_male_villager_02_ramonejones", VillagerFightStyle.Unarmed),
    };

    // Sidekicks (the design bible's seven, minus Valory).
    static readonly Dictionary<string, (string Template, VillagerFightStyle Style)> SidekickBodies = new()
    {
        ["alchemist_assistant_01"] = ("game:npc_workshop_alchemist_assistant_01", VillagerFightStyle.Unarmed),        // Lady LeClair, necromancer
        ["marianne_reed"] = ("game:townsfolk_female_villager_02_mariannereed", VillagerFightStyle.DualDaggers),         // archer: no bow yet
        ["gabrielle_fairburn"] = ("game:townsfolk_female_villager_03_gabriellefairburn", VillagerFightStyle.SwordAndShield), // guardian tank, ex-squire
        ["kaori_conway"] = ("game:townsfolk_female_villager_04_kaoriconway", VillagerFightStyle.Unarmed),               // healer
        ["hugo_vanderhall"] = ("game:townsfolk_male_villager_06_hugovanderhall", VillagerFightStyle.DualDaggers),       // thief, the Twin Fangs
        ["gunther_galeforth"] = ("game:townsfolk_male_villager_01_gunthergaleforth", VillagerFightStyle.Unarmed),      // storm mage
    };

    // Whether this villager gets a combat body in this build.
    public static bool Has(string key) => VanguardBodies.ContainsKey(key) || SidekickBodies.ContainsKey(key);

    // His style; a villager with a body from another mod fights with Kiln's default.
    public static VillagerFightStyle StyleOf(string key) =>
        VanguardBodies.TryGetValue(key, out var v) ? v.Style
        : SidekickBodies.TryGetValue(key, out var s) ? s.Style
        : VillagerFightStyle.SwordAndShield;

    public const string CombatCapability = "villagers.combat";

    // Why villager combat is off here (#52), from Kiln's row for it: its words and its code, "<text> (<Reason>)", or the
    // code alone when Kiln gives no words. A name with no row reads Unknown (Capabilities.Get): Kiln never reported it.
    public static string WhyCombatOff() => WhyOff(Capabilities.Get(CombatCapability));

    public static string WhyOff(Capability row) =>
        row.IsAvailable ? "its row reads available again"
        : !string.IsNullOrEmpty(row.ReasonText) ? $"{row.ReasonText} ({row.Reason})"
        : row.Reason == CapabilityReason.Unknown ? $"Kiln reported no {CombatCapability} row ({row.Reason})"
        : row.Reason.ToString();

    // OnBoot, on a throwaway instance of the mod. A body changes nothing by itself: he stays a civilian until the core
    // gives him an order. One block per villager, so a refusal names him; the Vanguards' keep the names they had.
    public static void DefineBodies(BootContext boot, Logger log)
    {
        BootDefinitions defs;
        try { defs = BootDefinitions.For(boot); }
        catch (KilnUnavailableException ex)
        {
            log.Warn($"fighters: no boot phase here ({ex.Message}); Vanguards and Sidekicks don't fight");
            return;
        }
        if (!Capabilities.Is("mods.boot"))
        {
            log.Warn("fighters: Kiln's mods.boot row is off; Vanguards and Sidekicks don't fight");
            return;
        }
        Define(defs, log, "vanguard", VanguardBodies);
        Define(defs, log, "sidekick", SidekickBodies);
    }

    static void Define(BootDefinitions defs, Logger log, string role, Dictionary<string, (string Template, VillagerFightStyle Style)> bodies)
    {
        foreach (var (key, f) in bodies)
        {
            var r = defs.Define($"{role}.{key}", new VillagerCombatBlock { Villagers = [f.Template], Styles = [f.Style] });
            if (!r.Ok) log.Warn($"{role}: no combat body for {VillagerKeys.NameOf(key)}: {r.Reason}");
        }
    }
}

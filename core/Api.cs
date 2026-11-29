using Kiln;

namespace LivingLegends.Api;

// The core's public face for chapters that have C#. Server side, tick thread. Everything here is also reachable from
// quests through Kiln's quest actions ({ "call": "legends.flag", ... }) once those are wired in M1.
public static class Legends
{
    internal static LivingLegendsMod? Core;

    // Whether the core is running in this world.
    public static bool Ready => Core is { Ready: true };

    public static string Side => Core?.State.Side ?? "none";
    public static bool HasFlag(string flag) => Core?.State.Flags.Contains(flag) ?? false;
    public static void SetFlag(string flag, bool on = true)
    {
        if (Core is not { Ready: true }) return;
        if (on) Core.State.Flags.Add(flag); else Core.State.Flags.Remove(flag);
    }

    // One line over a villager's head, by villager key ("carpenter01"). False if that villager isn't near a player.
    public static bool Say(string villagerKey, string line) => Core?.SayAs(villagerKey, line) ?? false;

    // Sidekicks. Unlocks a villager for the Sidekick role in this world (the flag "sidekick.<key>"); the villager also
    // needs "role": "sidekick" in a chapter. Quests do the same with { "call": "legends.unlock_sidekick.<key>" }.
    public static void UnlockSidekick(string villagerKey) => Core?.UnlockSidekick(villagerKey);

    // The villager key of this player's Sidekick (following, waiting, or home while the player was away), or null.
    public static string? SidekickOf(EntityId player) => Core?.SidekickOf(player);

    // Vanguards. Unlocks a villager for the Vanguard role in this world (the flag "vanguard.<key>"); the villager also
    // needs "role": "vanguard" in a chapter. Quests do the same with { "call": "legends.unlock_vanguard.<key>" }.
    public static void UnlockVanguard(string villagerKey) => Core?.UnlockVanguard(villagerKey);

    // The villager key of the Vanguard guarding the base at this place, or null (no base there, or no Vanguard).
    public static string? VanguardOf(WorldPosition at) => Core?.VanguardAt(at);
}

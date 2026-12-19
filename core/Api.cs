using Kiln;

namespace LivingLegends.Api;

// The core's public face for add-ons and chapters that have C#. Server side, tick thread, unless a member says
// otherwise. Add-ons call into core; core never calls an add-on's types.
public static class Legends
{
    internal static LivingLegendsMod? Core;

    // One store for both, so story flags and the welcome's seen mark switch between memory and the world's save together.
    internal static readonly PlayerCounters Counters = new();

    // The integration contract this core keeps (integration\CONTRACT.md). A Living mod asks Supports first in its OnLoad
    // and registers nothing when the answer is no. 1.1 adds the choice, number and text-list settings to 1.0; a mod
    // built for 1.0 runs unchanged.
    public const string Contract = "1.1";

    internal static readonly ContractCheck Contracts = new(Contract);

    // Capabilities beyond the contract, by name. None yet: "items" waits for the item pipeline.
    public static bool Has(string capability) => false;

    public static bool Supports(string contract) => Contracts.Supports(contract, "A Living mod");

    // As Supports(contract), with the mod's id in the host's notice when the answer is no.
    public static bool Supports(string contract, string modId) => Contracts.Supports(contract, modId);

    // Whether the core is running in this world.
    public static bool Ready => Core is { Ready: true };

    // The one intensity setting. Off until the player picks a step.
    public static Intensity Intensity => Core?.Intensity ?? Intensity.Off;

    // Add-ons register their Options page here, in their OnLoad.
    public static SettingsRegistry Settings { get; } = new();

    // Add-ons register their welcome steps here, in their OnLoad.
    public static Walkthrough Walkthrough { get; } = new();

    public static StoryFlags Flags { get; } = new(Counters);
    public static WelcomeBook Welcome { get; } = new(Counters);
    internal static WhatsNewBook WhatsNew { get; } = new(Counters);

    // The key core keeps per-player values under: the player's character on this world, stable across sessions.
    public static string PlayerKey(EntityId player) => CharacterData.KeyOf(player).Text;

    // The add-ons' one way to change a story flag. False when the world isn't running or Kiln refused the write (the
    // player must be in the game); the reason goes to core's log. A bad flag name throws (StoryFlags.IsValidName).
    public static bool SetFlag(string playerKey, string flag, long value)
    {
        if (!StoryFlags.IsValidName(flag)) throw new ArgumentException($"'{flag}' is not a flag name", nameof(flag));
        if (Core is not { Ready: true } core) return false;
        var (ok, why) = Flags.Set(playerKey, flag, value);
        if (!ok) core.ModLog.Warn($"story flag {flag} for {playerKey} not set: {why}");
        return ok;
    }

    public static string Side => Core?.State.Side ?? "none";

    // World-level flags, only for events that change the shared land. A player's own story goes in Flags.
    public static bool HasFlag(string flag) => Core?.State.Flags.Contains(flag) ?? false;
    public static void SetFlag(string flag, bool on = true)
    {
        if (Core is not { Ready: true }) return;
        if (on) Core.State.Flags.Add(flag); else Core.State.Flags.Remove(flag);
    }

    // One line over a villager's head, by villager key ("carpenter01"). False if that villager isn't near a player.
    public static bool Say(string villagerKey, string line) => Core?.SayAs(villagerKey, line) ?? false;
}

using Kiln;

namespace LivingLegends;

// What Living Legends remembers about one world (WorldData "legends"): the player's side in the feud, story flags
// set by quests and commands, and who is a Sidekick or Vanguard.
public sealed class LegendState
{
    // "none", "light" or "shadow". Picked by the first feud quest a player accepts; one per world.
    public string Side { get; set; } = "none";
    public HashSet<string> Flags { get; set; } = new();
    // Before Sidekicks were per player (0.0.1-m0.x): one villager key per world. Nothing ever set it; it stays so
    // those saves read as before, and is not used.
    public string Sidekick { get; set; } = "";
    // Each player's Sidekick, by the player's key (Sidekicks.PlayerKey: their character on this world, stable across
    // sessions). One per player.
    public Dictionary<string, SidekickRecord> Sidekicks { get; set; } = new();
    // Base name or altar id -> villager key guarding it as a Vanguard.
    public Dictionary<string, string> Vanguards { get; set; } = new();
}

// One player's Sidekick.
public sealed class SidekickRecord
{
    public string Villager { get; set; } = "";
    // The game's NpcId of that villager (which of the base copies of a crafter it is), for the bed calls.
    public uint NpcId { get; set; }
    // "follow": walks with the player. "wait": holds at a spot the player chose. "home": back home while the player
    // is away; still theirs, and follows again when they come back if it was following.
    public string Mode { get; set; } = SidekickMode.Follow;
    // Comes back to the player when they return (it was following when they left).
    public bool Resume { get; set; }
    // For status lines and refusals ("already Ryrin's Sidekick").
    public string PlayerName { get; set; } = "";
    // "wait": the spot the player chose. A hold is not saved with the world, so it is set again when the player is back.
    public Spot? WaitAt { get; set; }
    // Where home and the bed were when the villager left home. Go home teleports a far Sidekick to this home, and the
    // check on his return compares against both (#6). The bed is kept by position because entity ids change at every
    // load.
    public Spot? Home { get; set; }
    public Spot? Bed { get; set; }
}

public static class SidekickMode
{
    public const string Follow = "follow", Wait = "wait", Home = "home";
}

public sealed class Spot
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }

    public static Spot Of(WorldPosition p) => new() { X = p.X, Y = p.Y, Z = p.Z };
    public WorldPosition ToPosition() => new(X, Y, Z);
    public override string ToString() => $"({X:0.0}, {Y:0.0}, {Z:0.0})";
}

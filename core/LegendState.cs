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
    public List<HomeTrip> HomeTrips { get; set; } = [];

    // As with Kiln quest books, the first known character inherits account-only data.
    // If both already have records, keep them both.
    internal void AdoptAccount(QuestHolder holder)
    {
        if (holder.Account == 0 || !holder.Key.StartsWith("character:", StringComparison.Ordinal)) return;
        var previous = $"player:{holder.Account}";
        if (!Sidekicks.ContainsKey(holder.Key) && Sidekicks.Remove(previous, out var companion)) Sidekicks[holder.Key] = companion;
        if (!Listeners.ContainsKey(holder.Key) && Listeners.Remove(previous, out var listener)) Listeners[holder.Key] = listener;
    }
    // Each player's Sidekick, by the player's key (Sidekicks.PlayerKey: their character on this world, stable across
    // sessions). One per player.
    public Dictionary<string, SidekickRecord> Sidekicks { get; set; } = new();
    // Before Vanguards were built (0.0.1-m0.x to sk.x): planned as base -> villager key. Nothing ever set it; it stays so
    // those saves read as before, and is not used.
    public Dictionary<string, string> Vanguards { get; set; } = new();
    // Each base's Vanguard, by the post's key (Vanguards.cs: the id of one of the base's flame altars when he was posted).
    // One per base.
    public Dictionary<string, VanguardPost> VanguardPosts { get; set; } = new();
    // Tales of the raid each player has heard, by the player's key (Sidekicks.PlayerKey).
    public Dictionary<string, TaleListener> Listeners { get; set; } = new();
    // Where a worker stands at a station, taught by a player from the Options window, by the station's key
    // (LivingLegendsMod.StationKey: its template and where it stands, so moving the station means teaching it again).
    public Dictionary<string, Spot> WorkSpots { get; set; } = new();
    // The path points a worker walks through on the way to a station's work spot, in order, by the same key. Taught with
    // the work spot: points added in the Options window go with the next spot taught.
    public Dictionary<string, List<Spot>> WorkRoutes { get; set; } = new();
    // The "teach your villagers where to stand" notice has been shown in this world.
    public bool WorkSpotHintShown { get; set; }
}

// Saved until the villager is home and the bed check has finished. Delays belong to the running world.
public sealed class HomeTrip
{
    public string Key { get; set; } = "";
    public uint NpcId { get; set; }
    public Spot? Home { get; set; }
    public Spot? Bed { get; set; }
    public bool Move { get; set; }
    internal ulong Due;
    // Away: he was not in the world at the trip's last look; Sidekicks.Appeared takes it on.
    internal bool Checking, WaitingForStand, Away;
}

// One base's Vanguard.
public sealed class VanguardPost
{
    public string Villager { get; set; } = "";
    // The game's NpcId of that villager (which of the base copies of a crafter it is).
    public uint NpcId { get; set; }
    // The ids of the base's flame altars when it was last seen. A base's own id is its smallest altar's and changes when an
    // overlapping altar comes or goes; each altar's id never changes and is kept in the save, so a base is this post's
    // while it still holds one of these altars.
    public List<Guid> Altars { get; set; } = [];
    // Where he watches from: his home when it lies in the base, else where he stood. Also how the base is found again if
    // none of its altars is left.
    public Spot? At { get; set; }
    // For status lines.
    public string BaseName { get; set; } = "";
    public string PostedBy { get; set; } = "";
    // His fighting level (the posting player's level then); null for Kiln's default.
    public int? Level { get; set; }
}

// One player's tales of the raid.
public sealed class TaleListener
{
    public Dictionary<string, DateTime> LeftAt { get; set; } = new();
    // No tale before this (UTC): a cooldown after each tale, kept with the world so leaving and coming back doesn't skip it.
    public DateTime? NextTale { get; set; }
    // Homecomings in a row that could have had a tale and didn't: each one raises the next chance.
    public int Misses { get; set; }
    // By Vanguard (villager key): how many tales and which one was last.
    public Dictionary<string, TalesHeard> Heard { get; set; } = new();
}

public sealed class TalesHeard
{
    public int Count { get; set; }
    // A hash of the last tale's lines (Vanguards.TaleId), so the same one is never told twice in a row.
    public uint Last { get; set; }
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

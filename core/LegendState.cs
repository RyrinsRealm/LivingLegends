using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// What Living Legends remembers about one world (WorldData "legends"): each player's story, the old world side and
// the world's flags. Sidekicks, Vanguards, tales and work spots run in their own mods now; their records stay here as
// they were saved, so a world keeps them for those mods and a save never drops them.
public sealed class LegendState
{
    // "none", "light" or "shadow": the world's side from before each player had their own (PlayerStory.Side). Kept for
    // old saves, old chapters and mods built before contract 1.6; only `legends side world` changes it.
    public string Side { get; set; } = "none";
    // World-level flags, for events that change the shared land. Story flags are per player (Api.StoryFlags).
    public HashSet<string> Flags { get; set; } = new();
    // Every per-player counter id core has defined in this world ("flag.feud.accepted", "welcome.seen"), so they are
    // defined again at the next load before anyone reads them.
    public HashSet<string> Counters { get; set; } = new();
    // Before Sidekicks were per player (0.0.1-m0.x): one villager key per world. Nothing ever set it; it stays so
    // those saves read as before, and is not used.
    public string Sidekick { get; set; } = "";
    public List<HomeTrip> HomeTrips { get; set; } = [];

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
    // Every camp a Living mod's pack unpacked here (Legends.Packs), so one in a base still packs up as one after a
    // restart. Those outside a base are forgotten at each start, as the game forgets their props.
    public List<Camp> Camps { get; set; } = [];
    // Packs owed back to players (Legends.Packs.Owed): a camp outside a base gone at a restart, one that lost a piece
    // with a full bag, or a pack still on its way when the world ended. Each goes in its player's bag at their next join.
    public List<OwedPack> PacksOwed { get; set; } = [];
    // What legends test fill put in each bag, for legends test unfill after a restart too.
    public FilledTwigs FilledTwigs { get; set; } = new();
    // Each player's own story flags and side, by player key (Legends.PlayerKey). Since core 1.4.0: a 1.3.0 save has none,
    // and each player's old flags and the world's side are copied in at their next join (StoryFlags.CopyOnce).
    public Dictionary<string, PlayerStory> Story { get; set; } = new();
}

// One player's story in one world. A flag at 0 is left out.
public sealed class PlayerStory
{
    internal const string NoSide = "none";

    public Dictionary<string, long> Flags { get; set; } = new();
    // "none", "light" or "shadow".
    public string Side { get; set; } = NoSide;
    // Core 1.3.0's flags and the world's side were copied in, once.
    public bool Copied { get; set; }

    internal static bool IsSide(string side) => side is NoSide or "light" or "shadow";
}

// By player key: the Twigs a player had before the first fill, and how many fill has put in since. Twigs all look the
// same to Kiln, so the count is the only way to leave the player's own.
public sealed class FilledTwigs
{
    public Dictionary<string, int> Had { get; set; } = new();
    public Dictionary<string, int> Put { get; set; } = new();

    public void Add(string playerKey, int had, int put)
    {
        Had.TryAdd(playerKey, had);
        Put[playerKey] = Put.GetValueOrDefault(playerKey) + put;
    }

    // Null with no count for that player.
    public int? ToTakeBack(string playerKey, int now) =>
        Had.TryGetValue(playerKey, out var had) ? Math.Clamp(now - had, 0, Put.GetValueOrDefault(playerKey)) : null;

    public void Forget(string playerKey)
    {
        Had.Remove(playerKey);
        Put.Remove(playerKey);
    }
}

// A Sidekick's trip home that was under way when the world was saved.
public sealed class HomeTrip
{
    public string Key { get; set; } = "";
    public uint NpcId { get; set; }
    public Spot? Home { get; set; }
    public Spot? Bed { get; set; }
    public bool Move { get; set; }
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

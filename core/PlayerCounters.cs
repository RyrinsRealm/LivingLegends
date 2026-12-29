using System.Text.RegularExpressions;
using Kiln;

namespace LivingLegends.Api;

// Numbers core keeps per player (story flags, the welcome's seen mark), by the player's character key
// ("character:<account>:<id>", Legends.PlayerKey). While core runs a world they are core's own ModValues counters, saved
// with each character on that world and readable by every mod as "living-legends:<id>". Offline (unit tests, a client
// in its menu) they live in memory.
sealed partial class PlayerCounters
{
    // Kiln's rule for a ModValue id.
    [GeneratedRegex("^[a-z][a-z0-9._-]{0,63}$")]
    private static partial Regex ValueId();

    readonly Dictionary<(string Player, string Id), long> memory = new();
    readonly HashSet<string> defined = new();
    // The world's list of every id it has used (LegendState.Counters); new ones are added as they are defined.
    HashSet<string> worldIds = new();
    bool saved;
    // A world runs but Kiln's stats.own row is off: values still go to memory for this session, but every write says it
    // won't last, so a flag or a seen mark isn't reported as kept when a restart drops it.
    bool unsaved;

    public static bool IsValidId(string id) => ValueId().IsMatch(id);

    // Called by core on the tick thread when a world's data is open, with every id the world has used: a value Kiln
    // has not been told about this load reads as undefined, so they are defined again before anything reads them.
    // Kiln takes 128 definitions per mod.
    // False when Kiln's stats.own row is off: the world's values then live in memory only.
    public bool UseModValues(HashSet<string> ids)
    {
        if (!Capabilities.Is("stats.own"))
        {
            unsaved = true;
            return false;
        }
        saved = true;
        defined.Clear();
        worldIds = ids;
        foreach (var id in ids.ToList()) Define(id);
        return true;
    }

    public void UseMemory()
    {
        saved = false;
        unsaved = false;
        defined.Clear();
        memory.Clear();
        worldIds = new();
    }

    public long Get(string playerKey, string id) => Read(playerKey, id) ?? 0;

    // Null when the value couldn't be read, for callers that must not take that for a 0.
    public long? Read(string playerKey, string id)
    {
        if (!saved) return memory.GetValueOrDefault((playerKey, id));
        if (!CharacterKey.TryParse(playerKey, out var character) || !defined.Contains(id)) return null;
        try
        {
            var read = ModValues.Read(character, ModValues.Key(id));
            return read.Ok ? read.Value?.Value ?? 0 : null;
        }
        catch (KilnUnavailableException) { return null; }
    }

    // False with the reason when Kiln refused the write (the character is not in the game, the row is off).
    public (bool Ok, string? Why) Set(string playerKey, string id, long value)
    {
        if (!IsValidId(id)) throw new ArgumentException($"'{id}' is not a ModValue id ([a-z][a-z0-9._-], at most 64)", nameof(id));
        if (!saved)
        {
            memory[(playerKey, id)] = value;
            return unsaved ? (false, "kept until the world closes only: Kiln's stats.own row is off") : (true, null);
        }
        if (!CharacterKey.TryParse(playerKey, out var character)) return (false, $"'{playerKey}' is not a character key");
        if (!Capabilities.Is("stats.own")) return (false, "Kiln's stats.own row is off");
        if (!defined.Contains(id) && !Define(id)) return (false, $"Kiln refused to define {id}");
        var write = ModValues.Set(character, ModValues.Key(id), value, null);
        return write.Ok ? (true, null) : (false, write.Reason);
    }

    public IReadOnlyList<string> Ids => (saved ? defined : memory.Keys.Select(k => k.Id)).Distinct().Order().ToList();

    // Public: add-ons read flags straight from Kiln; only core can write them whatever the policy. Only the welcome mark
    // is OwnerMod: each player's own game gets a copy (ModValues.Synced) so a joined game can read it. Other counters
    // keep Kiln's default sync.
    public ModValueOptions OptionsFor(string id) => id == "welcome.seen"
        ? new(ModValueKind.Counter, id, ReadPolicy: ModValueReadPolicy.Public, Sync: ModValueSyncPolicy.OwnerMod)
        : new(ModValueKind.Counter, id, ReadPolicy: ModValueReadPolicy.Public);

    bool Define(string id)
    {
        if (!Capabilities.Is("stats.own")) return false;
        var r = ModValues.Define(id, OptionsFor(id));
        if (!r.Ok) return false;
        defined.Add(id);
        worldIds.Add(id);
        return true;
    }
}

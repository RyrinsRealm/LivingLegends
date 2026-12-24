using System.Text.RegularExpressions;

namespace LivingLegends.Api;

// One value a Living mod shares with the others: yes or no, or one word of its own list, for the whole world or for one
// player (by Legends.PlayerKey). Read live from the mod's callback each time another mod asks; never saved.
public sealed class SharedValue
{
    public string Name { get; }
    // "yes-no" or "word".
    public string Kind { get; }
    // "world" or "player".
    public string For { get; }
    // The words a word value can be, in the mod's order; empty for yes-no.
    public IReadOnlyList<string> Words { get; }

    // A player value gets the player's key, a world value null.
    internal Func<string?, string> Read { get; }

    SharedValue(string name, string kind, string forWhom, IReadOnlyList<string> words, Func<string?, string> read)
    {
        Name = name;
        Kind = kind;
        For = forWhom;
        Words = words;
        Read = read;
    }

    public static SharedValue YesNo(string name, Func<bool> read) =>
        new(name, "yes-no", "world", [], _ => read() ? "yes" : "no");

    public static SharedValue YesNo(string name, Func<string, bool> read) =>
        new(name, "yes-no", "player", [], key => read(key!) ? "yes" : "no");

    public static SharedValue Word(string name, IReadOnlyList<string> words, Func<string> read) =>
        new(name, "word", "world", words?.ToList() ?? [], _ => read());

    public static SharedValue Word(string name, IReadOnlyList<string> words, Func<string, string> read) =>
        new(name, "word", "player", words?.ToList() ?? [], key => read(key!));
}

// Mod links: whether another Living mod is here, and the values each mod shares. Only the game that runs the world reads
// (solo, the host or the server): a joined game gets null, "not there", for every value.
public sealed partial class ModLinks
{
    const int MinWords = 2, MaxWords = 16;

    [GeneratedRegex("^[a-z0-9-]+$")]
    private static partial Regex Name();

    readonly Func<string, bool> isLoaded;
    readonly Func<string, bool> keptOff;
    readonly Func<bool> runsWorld;
    readonly List<(string ModId, SharedValue Value)> shared = [];
    // A callback that throws is logged once per value, however often it is read.
    readonly HashSet<(string ModId, string Name)> failed = [];
    readonly Lock gate = new();

    // isLoaded: Kiln loaded the mod. keptOff: core told it no for its contract. runsWorld: this game runs the world.
    public ModLinks(Func<string, bool> isLoaded, Func<string, bool> keptOff, Func<bool> runsWorld)
    {
        this.isLoaded = isLoaded;
        this.keptOff = keptOff;
        this.runsWorld = runsWorld;
    }

    // A callback that failed. Core sets it to its log.
    public Action<string>? Log { get; set; }

    // Each Share's line, which core's log keeps beside the add-on's own.
    internal Action<string>? ShareLog { get; set; }

    // A mod with all its switches off is here too.
    public bool IsHere(string modId) => isLoaded(modId) && !keptOff(modId);

    // The `legends links here` answer.
    public string Here(string modId)
    {
        if (!isLoaded(modId)) return $"links: {modId} is not here: Kiln hasn't loaded it";
        if (keptOff(modId)) return $"links: {modId} is not here: core kept it off (it needs a newer contract)";
        return $"links: {modId} is here";
    }

    // All of the call's values or none of them. The message is the log line.
    public (bool Ok, string Message) Share(string modId, IReadOnlyList<SharedValue> values)
    {
        var answer = Check(modId, values);
        if (answer is null)
        {
            lock (gate)
            {
                answer = values.Select(v => v.Name).FirstOrDefault(n => shared.Any(s => s.ModId == modId && s.Value.Name == n)) is { } before
                    ? $"'{before}' is already shared by {modId}"
                    : null;
                if (answer is null) shared.AddRange(values.Select(v => (modId, v)));
            }
        }
        var line = answer is null ? $"links: {modId} shares {string.Join(", ", values.Select(v => v.Name))}" : $"links: {modId} refused: {answer}";
        ShareLog?.Invoke(line);
        return (answer is null, line);
    }

    static string? Check(string modId, IReadOnlyList<SharedValue>? values)
    {
        if (string.IsNullOrWhiteSpace(modId)) return "no mod id";
        if (values is null || values.Count == 0) return "no values to share";
        var names = new HashSet<string>();
        foreach (var value in values)
        {
            if (value is null) return "a value is null";
            if (value.Name is null || !Name().IsMatch(value.Name)) return $"'{value.Name}' is not a name of lower-case letters, digits and hyphens";
            if (!names.Add(value.Name)) return $"'{value.Name}' is in the list twice";
            if (value.Kind != "word") continue;
            if (value.Words.Count is < MinWords or > MaxWords) return $"'{value.Name}' has {value.Words.Count} words, not {MinWords} to {MaxWords}";
            foreach (var word in value.Words)
                if (word is null || !Name().IsMatch(word)) return $"'{value.Name}' has a word that is not lower-case letters, digits and hyphens: '{word}'";
            if (value.Words.GroupBy(w => w).FirstOrDefault(g => g.Count() > 1) is { } twice) return $"'{value.Name}' has the word '{twice.Key}' twice";
        }
        return null;
    }

    // "yes", "no" or the word, read now; null ("not there") when the mod isn't here, the name isn't shared, a player value
    // has no player key, the callback throws or answers a word not in its list, or this game doesn't run the world. A
    // world value read with a player key is the world value.
    public string? Read(string modId, string name, string? playerKey = null)
    {
        if (!runsWorld() || !IsHere(modId) || Find(modId, name) is not { } value) return null;
        if (value.For == "player" && playerKey is null) return null;
        string read;
        try { read = value.Read(value.For == "player" ? playerKey : null); }
        catch (Exception ex)
        {
            // Another mod's callback: whatever it throws is its own fault, never the reader's.
            bool first;
            lock (gate) first = failed.Add((modId, name));
            if (first) Log?.Invoke($"links: {modId}:{name} read failed: {ex.Message}");
            return null;
        }
        if (value.Kind == "yes-no") return read;
        return value.Words.Contains(read) ? read : null;
    }

    // True or false for a yes-no value; null for a word value, or whenever Read is.
    public bool? ReadYesNo(string modId, string name, string? playerKey = null)
    {
        if (Find(modId, name) is not { Kind: "yes-no" }) return null;
        return Read(modId, name, playerKey) switch
        {
            "yes" => true,
            "no" => false,
            _ => null,
        };
    }

    SharedValue? Find(string modId, string name)
    {
        lock (gate) return shared.FirstOrDefault(s => s.ModId == modId && s.Value.Name == name).Value;
    }

    // The `legends links` answer, lines joined by \n: player values for that player (none: they read as not there).
    public string List(string? playerKey)
    {
        List<(string ModId, SharedValue Value)> all;
        lock (gate) all = [.. shared];
        var lines = new List<string> { $"links: {all.Count} values from {all.Select(s => s.ModId).Distinct().Count()} mods" };
        foreach (var (modId, value) in all)
        {
            var words = value.Kind == "word" ? $" ({string.Join(", ", value.Words)})" : "";
            lines.Add($"{modId}:{value.Name} {value.Kind}{words} {value.For} = {Read(modId, value.Name, playerKey) ?? "not there"}");
        }
        return string.Join("\n", lines);
    }
}

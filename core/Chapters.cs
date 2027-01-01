using System.Text.Json;
using System.Text.Json.Serialization;
using Kiln;

namespace LivingLegends;

// legends/*.json (docs/legends-format.md). Read from the core's own folder and from every loaded mod that depends on
// living-legends, when the world starts and on `legends reload`.
public sealed class LegendsFile
{
    public int Format { get; set; } = 1;
    public string Chapter { get; set; } = "";
    public bool Spoilers { get; set; }
    public Dictionary<string, VillagerLines> Villagers { get; set; } = new();
}

public sealed class VillagerLines
{
    public string Name { get; set; } = "";
    public List<string> Greetings { get; set; } = [];
    public List<string> Farewells { get; set; } = [];
    public List<string> Idle { get; set; } = [];
    public Dictionary<string, List<string>> About { get; set; } = new();
    public List<WhenLines> When { get; set; } = [];
    // 1 to 10. A pool holds only its top-priority lines, and a bubble of core's is never cut off by a lower one.
    public int Priority { get; set; } = 5;

    // Filled by the merge, for neighbours whose lines came from a chapter with another priority than the first.
    internal Dictionary<string, int> AboutPriorities { get; } = new();

    internal int PriorityAbout(string neighbour) => AboutPriorities.GetValueOrDefault(neighbour, Priority);
}

public sealed class WhenLines
{
    public string If { get; set; } = "";
    // Null: the villager's.
    public int? Priority { get; set; }
    public List<string> Greetings { get; set; } = [];
    public List<string> Farewells { get; set; } = [];
    public List<string> Idle { get; set; } = [];
}

// Every chapter's villagers merged: later chapters add lines to earlier ones. A chapter's Sidekick, Vanguard and job
// sections belong to the add-ons that run those systems; the core skips them (unknown keys are ignored).
public sealed class Chapters
{
    // No world flag has an empty name, so this condition always holds.
    internal const string Always = "!flag:";

    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        RespectNullableAnnotations = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public Dictionary<string, VillagerLines> Villagers { get; } = new();
    public List<string> Loaded { get; } = [];
    public List<string> Problems { get; } = [];

    public static Chapters Load(string coreId)
    {
        var c = new Chapters();
        foreach (var m in Mods.All)
        {
            if (!m.IsLoaded) continue;
            var isCore = m.Id == coreId;
            var dependsOnCore = m.Dependencies.Any(d => d.Id == coreId);
            if (!isCore && !dependsOnCore) continue;
            var dir = Path.Combine(m.Directory, "legends");
            if (!Directory.Exists(dir)) continue;
            string[] files;
            try { files = Directory.GetFiles(dir, "*.json"); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                c.Problems.Add($"{m.Id}/legends: {ex.Message}");
                continue;
            }
            foreach (var file in files.OrderBy(f => f, StringComparer.Ordinal))
            {
                try
                {
                    var data = JsonSerializer.Deserialize<LegendsFile>(File.ReadAllText(file), Json);
                    if (data is null) throw new JsonException("expected a chapter object");
                    Validate(data);
                    c.Merge(data, $"{m.Id}/{Path.GetFileName(file)}");
                }
                catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
                {
                    c.Problems.Add($"{m.Id}/{Path.GetFileName(file)}: {ex.Message}");
                }
            }
        }
        return c;
    }

    // System.Text.Json enforces property nullability, but not elements of arrays or dictionary values.
    // Check the whole file before merging any of it into the live chapter set.
    internal static void Validate(LegendsFile data)
    {
        if (data.Format != 1) throw new JsonException($"unsupported legends format {data.Format}");
        static void Priority(int priority, string field)
        {
            if (priority is < 1 or > 10) throw new JsonException($"{field} {priority} is not 1 to 10");
        }
        static void Entries<T>(IEnumerable<T>? values, string field)
        {
            if (values is null || values.Any(x => x is null)) throw new JsonException($"null entry in {field}");
        }
        Entries(data.Villagers.Values, "villagers");
        foreach (var v in data.Villagers.Values)
        {
            Entries(v.Greetings, "greetings");
            Entries(v.Farewells, "farewells");
            Entries(v.Idle, "idle");
            foreach (var lines in v.About.Values) Entries(lines, "about");
            Priority(v.Priority, "priority");
            Entries(v.When, "when");
            foreach (var w in v.When)
            {
                Entries(w.Greetings, "when.greetings");
                Entries(w.Farewells, "when.farewells");
                Entries(w.Idle, "when.idle");
                if (w.Priority is { } own) Priority(own, "when.priority");
            }
        }
    }

    void Merge(LegendsFile data, string from)
    {
        Loaded.Add($"{from} ({data.Villagers.Count} villagers)");
        foreach (var (key, v) in data.Villagers)
        {
            if (!VillagerKeys.Names.ContainsKey(key)) Problems.Add($"{from}: unknown villager key '{key}' (see `legends villagers`)");
            if (!Villagers.TryGetValue(key, out var have)) { Villagers[key] = v; continue; }
            foreach (var w in v.When) w.Priority ??= v.Priority;
            // The base lists have one priority, so base lines at another one go in a block of their own.
            if (v.Priority == have.Priority)
            {
                have.Greetings.AddRange(v.Greetings);
                have.Farewells.AddRange(v.Farewells);
                have.Idle.AddRange(v.Idle);
            }
            else
                have.When.Add(new WhenLines { If = Always, Priority = v.Priority, Greetings = v.Greetings, Farewells = v.Farewells, Idle = v.Idle });
            have.When.AddRange(v.When);
            foreach (var (other, lines) in v.About)
            {
                if (lines.Count == 0) continue;
                var ranked = have.About.TryGetValue(other, out var list) && list.Count > 0 ? have.PriorityAbout(other) : 0;
                // Lines about a neighbour have no conditions, so a lower-priority one could never be picked.
                if (v.Priority < ranked) continue;
                if (v.Priority == ranked) list!.AddRange(lines);
                else
                {
                    have.About[other] = [.. lines];
                    have.AboutPriorities[other] = v.Priority;
                }
            }
        }
    }
}

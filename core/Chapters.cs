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
    public JobSpec? Job { get; set; }
    public string? Role { get; set; }
    // Optional: what a Sidekick says when told to come, wait or go home.
    public SidekickLines? Sidekick { get; set; }
}

public sealed class SidekickLines
{
    public List<string> Follow { get; set; } = [];
    public List<string> Wait { get; set; } = [];
    public List<string> Home { get; set; } = [];
}

public sealed class WhenLines
{
    public string If { get; set; } = "";
    public List<string> Greetings { get; set; } = [];
    public List<string> Farewells { get; set; } = [];
    public List<string> Idle { get; set; } = [];
}

public sealed class JobSpec
{
    // Words matched against a station's template name, lowercase ("sawmill", "oven", "loom").
    public List<string> Stations { get; set; } = [];
    // How far (metres) the villager will walk to a station.
    public double Range { get; set; } = 25;
}

// Every chapter's villagers merged: later chapters add lines (Sidekick lines too) to earlier ones; a job or role is the
// last one given.
public sealed class Chapters
{
    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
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
            foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                try
                {
                    var data = JsonSerializer.Deserialize<LegendsFile>(File.ReadAllText(file), Json);
                    if (data is null) continue;
                    c.Merge(data, $"{m.Id}/{Path.GetFileName(file)}");
                }
                catch (Exception ex) when (ex is JsonException or IOException)
                {
                    c.Problems.Add($"{m.Id}/{Path.GetFileName(file)}: {ex.Message}");
                }
            }
        }
        return c;
    }

    void Merge(LegendsFile data, string from)
    {
        Loaded.Add($"{from} ({data.Villagers.Count} villagers)");
        foreach (var (key, v) in data.Villagers)
        {
            if (!VillagerKeys.Names.ContainsKey(key)) Problems.Add($"{from}: unknown villager key '{key}' (see `legends villagers`)");
            if (!Villagers.TryGetValue(key, out var have)) { Villagers[key] = v; continue; }
            have.Greetings.AddRange(v.Greetings);
            have.Farewells.AddRange(v.Farewells);
            have.Idle.AddRange(v.Idle);
            have.When.AddRange(v.When);
            foreach (var (other, lines) in v.About)
            {
                if (!have.About.TryGetValue(other, out var list)) have.About[other] = list = [];
                list.AddRange(lines);
            }
            have.Job = v.Job ?? have.Job;
            have.Role = v.Role ?? have.Role;
            if (v.Sidekick is { } sk)
            {
                have.Sidekick ??= new SidekickLines();
                have.Sidekick.Follow.AddRange(sk.Follow);
                have.Sidekick.Wait.AddRange(sk.Wait);
                have.Sidekick.Home.AddRange(sk.Home);
            }
        }
    }
}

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
    // Optional: a Vanguard's base lines, tales of the raid and switches.
    public VanguardLines? Vanguard { get; set; }
}

public sealed class VanguardLines
{
    // Said now and then by the other villagers of the base he guards ("we feel safer").
    public List<string> Safer { get; set; } = [];
    // Tales of the raid by biome (the game's biome names in lower case, as Biomes.At gives them: "grassland",
    // "deepforest", ...), and "any" for a base whose biome has none.
    public Dictionary<string, List<TaleSpec>> Tales { get; set; } = new();
    // The protection buff in his base, a game buff id ("0xefc72030"); null for the core's default (Vanguards.DefaultAura).
    public string? Aura { get; set; }
    // false: he guards without fighting (no watch order). Null or true: he fights when a hostile comes near his base.
    public bool? Fight { get; set; }
}

// One tale: its lines, said in order, and maybe a gift at the end. In JSON a plain list of lines, or
// { "lines": [...], "gift": { "item": "...", "count": 1, "minTales": 3 } }.
[JsonConverter(typeof(TaleSpecConverter))]
public sealed class TaleSpec
{
    public List<string> Lines { get; set; } = [];
    public GiftSpec? Gift { get; set; }
}

public sealed class GiftSpec
{
    // A game item's name ("Ring_T1_Ring_of_Health") or a mod item's, as Items.Lookup knows it.
    public string Item { get; set; } = "";
    public int Count { get; set; } = 1;
    // A tale with a gift is told only once the player has heard this many of this Vanguard's tales: rarer gifts later.
    public int MinTales { get; set; }
}

public sealed class TaleSpecConverter : JsonConverter<TaleSpec>
{
    // The object form; its own type, so reading it does not come back to this converter.
    sealed class TaleObject
    {
        public List<string> Lines { get; set; } = [];
        public GiftSpec? Gift { get; set; }
    }

    public override TaleSpec Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.StartArray:
                return new TaleSpec { Lines = JsonSerializer.Deserialize<List<string>>(ref reader, options) ?? [] };
            case JsonTokenType.StartObject:
                var o = JsonSerializer.Deserialize<TaleObject>(ref reader, options) ?? new TaleObject();
                return new TaleSpec { Lines = o.Lines, Gift = o.Gift };
            default:
                throw new JsonException("a tale is a list of lines, or { \"lines\": [...], \"gift\": {...} }");
        }
    }

    public override void Write(Utf8JsonWriter writer, TaleSpec value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, new TaleObject { Lines = value.Lines, Gift = value.Gift }, options);
}

public sealed class SidekickLines
{
    public List<string> Follow { get; set; } = [];
    public List<string> Wait { get; set; } = [];
    public List<string> Home { get; set; } = [];
    // His role's buff on his player while he follows them and is near: game buff ids ("0x8e1bfb65"). More than one take
    // turns (a bard's songs), one at a time. Null: none.
    public List<string>? Buffs { get; set; }
    // Lines about where he is, by biome (the game's biome names in lower case, as for Vanguards' tales), and "any".
    public Dictionary<string, List<string>> Biomes { get; set; } = new();
    // Lines for when he comes into one of the game's named places, by the place's kind (Kiln's PlaceKind in lower case:
    // "region", "dungeon", "pointofinterest"); "{place}" in a line is the place's name. Said before a biome line.
    public Dictionary<string, List<string>> Places { get; set; } = new();
    // false: he follows without fighting. Null or true: he fights beside his player (when he has a combat body).
    public bool? Fight { get; set; }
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

// Every chapter's villagers merged: later chapters add lines (Sidekick, Vanguard, biome and place lines, tales too) to
// earlier ones; a job, a role, a Vanguard's aura, a Sidekick's buffs, a fight switch is the last one given.
public sealed class Chapters
{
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

    // Place-line keys, as Sidekicks.Roles.KindOf writes them.
    static readonly SortedSet<string> PlaceKinds =
        new(Enum.GetNames<PlaceKind>().Select(n => n.ToLowerInvariant()), StringComparer.OrdinalIgnoreCase);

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
            Entries(v.When, "when");
            foreach (var w in v.When)
            {
                Entries(w.Greetings, "when.greetings");
                Entries(w.Farewells, "when.farewells");
                Entries(w.Idle, "when.idle");
            }
            if (v.Job is { } job) Entries(job.Stations, "job.stations");
            if (v.Sidekick is { } sk)
            {
                Entries(sk.Follow, "sidekick.follow");
                Entries(sk.Wait, "sidekick.wait");
                Entries(sk.Home, "sidekick.home");
                if (sk.Buffs is not null) Entries(sk.Buffs, "sidekick.buffs");
                foreach (var lines in sk.Biomes.Values) Entries(lines, "sidekick.biomes");
                foreach (var lines in sk.Places.Values) Entries(lines, "sidekick.places");
            }
            if (v.Vanguard is not { } vg) continue;
            Entries(vg.Safer, "vanguard.safer");
            foreach (var tales in vg.Tales.Values)
            {
                Entries(tales, "vanguard.tales");
                foreach (var tale in tales) Entries(tale.Lines, "tale.lines");
            }
        }
    }

    void Merge(LegendsFile data, string from)
    {
        Loaded.Add($"{from} ({data.Villagers.Count} villagers)");
        foreach (var (key, v) in data.Villagers)
        {
            if (!VillagerKeys.Names.ContainsKey(key)) Problems.Add($"{from}: unknown villager key '{key}' (see `legends villagers`)");
            // A place key that isn't a Kiln PlaceKind ("village", "hollow-halls") loads but is never said: say so.
            foreach (var kind in v.Sidekick?.Places.Keys ?? Enumerable.Empty<string>())
                if (!PlaceKinds.Contains(kind))
                    Problems.Add($"{from}: {key}: unknown place kind '{kind}' (use {string.Join(", ", PlaceKinds)})");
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
                foreach (var (biome, lines) in sk.Biomes)
                {
                    if (!have.Sidekick.Biomes.TryGetValue(biome, out var list)) have.Sidekick.Biomes[biome] = list = [];
                    list.AddRange(lines);
                }
                foreach (var (kind, lines) in sk.Places)
                {
                    if (!have.Sidekick.Places.TryGetValue(kind, out var list)) have.Sidekick.Places[kind] = list = [];
                    list.AddRange(lines);
                }
                have.Sidekick.Buffs = sk.Buffs ?? have.Sidekick.Buffs;
                have.Sidekick.Fight = sk.Fight ?? have.Sidekick.Fight;
            }
            if (v.Vanguard is { } vg)
            {
                have.Vanguard ??= new VanguardLines();
                have.Vanguard.Safer.AddRange(vg.Safer);
                foreach (var (biome, tales) in vg.Tales)
                {
                    if (!have.Vanguard.Tales.TryGetValue(biome, out var list)) have.Vanguard.Tales[biome] = list = [];
                    list.AddRange(tales);
                }
                have.Vanguard.Aura = vg.Aura ?? have.Vanguard.Aura;
                have.Vanguard.Fight = vg.Fight ?? have.Vanguard.Fight;
            }
        }
    }
}

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using LivingLegends.Api;

namespace LivingLegends.Integration;

// What the brief needs from a manifest that passed.
sealed record Manifest(string ModuleId, string DisplayName, string? ComesAfter, IReadOnlyList<(string Id, string Text)> Steps,
    string Title, IReadOnlyList<string> Switches);

// Failures, one line each, as "<file>: <field>: expected <format>, found <value>". Manifest is set exactly when there are
// none.
sealed record Verdict(IReadOnlyList<string> Failures, Manifest? Manifest);

// Checks a Living mod's folder against contract 1.0: its legends.module.json field by field as
// module-manifest.schema.json describes it, repeated ids, the Kiln id and the living-legends dependency, the contract it
// asks for and its comesAfter.
static partial class Validator
{
    const string ManifestFile = "legends.module.json";
    const string NoSuchField = "no such field (contract 1.0 has none)";
    static readonly string[] Fields = ["moduleId", "displayName", "version", "contract", "comesAfter", "welcomeSteps", "settings"];

    [GeneratedRegex("^living-[a-z0-9-]+$")]
    private static partial Regex LivingId();

    [GeneratedRegex("^[a-z0-9-]+$")]
    private static partial Regex Name();

    [GeneratedRegex(@"^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$")]
    private static partial Regex Version();

    [GeneratedRegex(@"^[0-9]+\.[0-9]+$")]
    private static partial Regex Contract();

    [GeneratedRegex(@"\S")]
    private static partial Regex NotEmpty();

    public static Verdict Check(string folder)
    {
        var failures = new List<string>();
        var path = Path.Combine(folder, ManifestFile);
        if (!File.Exists(path))
        {
            failures.Add($"{ManifestFile}: file: expected {ManifestFile} in {folder}, found nothing");
            return new(failures, null);
        }
        JsonNode? parsed;
        try { parsed = JsonNode.Parse(File.ReadAllText(path)); }
        catch (JsonException ex)
        {
            failures.Add($"{ManifestFile}: file: expected JSON, found {ex.Message}");
            return new(failures, null);
        }
        if (parsed is not JsonObject root)
        {
            failures.Add($"{ManifestFile}: file: expected a JSON object, found {Found(parsed)}");
            return new(failures, null);
        }

        var manifest = new ManifestReader(failures);
        var moduleId = manifest.Text(root, "moduleId", "moduleId", LivingId(), "a Living mod id (^living-[a-z0-9-]+$)");
        var displayName = manifest.Text(root, "displayName", "displayName", NotEmpty(), "text, not empty");
        manifest.Text(root, "version", "version", Version(), "<major>.<minor>.<patch> with an optional -<pre>");
        var contract = manifest.Text(root, "contract", "contract", Contract(), "<major>.<minor>");
        if (contract is not null && !new ContractCheck(Legends.Contract).Supports(contract, moduleId ?? "this mod"))
            manifest.Fail("contract", $"a contract this core keeps ({Legends.Contract}, or an older one with the same major)", contract);
        var comesAfter = manifest.ComesAfter(root, moduleId);
        var steps = manifest.Steps(root);
        var (title, switches) = manifest.Settings(root);
        foreach (var (key, node) in root)
            if (!Fields.Contains(key)) manifest.Fail(key, NoSuchField, Found(node));

        CheckKilnMod(folder, moduleId, failures);

        if (failures.Count > 0) return new(failures, null);
        return new(failures, new Manifest(moduleId!, displayName!, comesAfter, steps, title!, switches));
    }

    // The mod's Kiln id and dependencies, from its .csproj (KilnModId, KilnDependency) or else its kiln.mod.json.
    static void CheckKilnMod(string folder, string? moduleId, List<string> failures)
    {
        string file;
        string? kilnId;
        bool needsCore;
        var projects = Directory.GetFiles(folder, "*.csproj").Order(StringComparer.Ordinal).ToList();
        var kilnJson = Path.Combine(folder, "kiln.mod.json");
        if (projects.Count > 0)
        {
            var path = projects.FirstOrDefault(p => File.ReadAllText(p).Contains("<KilnModId>", StringComparison.Ordinal)) ?? projects[0];
            file = Path.GetFileName(path);
            var project = XDocument.Load(path);
            kilnId = project.Descendants().FirstOrDefault(e => e.Name.LocalName == "KilnModId")?.Value.Trim();
            needsCore = project.Descendants().Any(e => e.Name.LocalName == "KilnDependency"
                && (string?)e.Attribute("Include") == LivingLegendsMod.Id
                && !string.Equals((string?)e.Attribute("Optional"), "true", StringComparison.OrdinalIgnoreCase));
        }
        else if (File.Exists(kilnJson))
        {
            file = "kiln.mod.json";
            // Kiln reads its manifest with // comments and trailing commas.
            var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            JsonObject? kiln;
            try { kiln = JsonNode.Parse(File.ReadAllText(kilnJson), null, options) as JsonObject; }
            catch (JsonException ex)
            {
                failures.Add($"{file}: file: expected JSON, found {ex.Message}");
                return;
            }
            kilnId = kiln?["id"] is JsonValue id && id.TryGetValue<string>(out var text) ? text : null;
            // "living-legends": ">=1.0.2", or { "version": ..., "optional": true } for one it can do without.
            needsCore = kiln?["dependencies"] is JsonObject dependencies && dependencies[LivingLegendsMod.Id] switch
            {
                JsonValue => true,
                JsonObject d => d["optional"]?.GetValueKind() != JsonValueKind.True,
                _ => false,
            };
        }
        else
        {
            failures.Add($"kiln.mod.json: id: expected the mod's .csproj with KilnModId, or its kiln.mod.json, in {folder}, found nothing");
            return;
        }

        if (string.IsNullOrEmpty(kilnId)) failures.Add($"{file}: {(file.EndsWith(".csproj") ? "KilnModId" : "id")}: expected the mod's Kiln id, found nothing");
        else if (moduleId is not null && moduleId != kilnId) failures.Add($"{ManifestFile}: moduleId: expected {kilnId} (the mod's Kiln id), found {moduleId}");
        if (!needsCore) failures.Add($"{file}: dependencies: expected {LivingLegendsMod.Id} as a required dependency, found none");
    }

    // A string shows as itself ("found Larder"), an empty one as "", anything else as its JSON.
    static string Found(JsonNode? node) => node switch
    {
        null => "null",
        JsonValue v when v.GetValueKind() == JsonValueKind.String => v.GetValue<string>() is { Length: > 0 } text ? text : "\"\"",
        _ => node.ToJsonString(),
    };

    // Reads the manifest's fields, adding a failure line for each one that doesn't fit.
    sealed class ManifestReader(List<string> failures)
    {
        public void Fail(string field, string expected, string found) =>
            failures.Add($"{ManifestFile}: {field}: expected {expected}, found {found}");

        // The field's text, or null when it is missing or doesn't fit (a failure says which).
        public string? Text(JsonObject parent, string key, string field, Regex shape, string expected)
        {
            if (!parent.TryGetPropertyValue(key, out var node))
            {
                Fail(field, expected, "nothing");
                return null;
            }
            if (node is not JsonValue v || v.GetValueKind() != JsonValueKind.String || !shape.IsMatch(v.GetValue<string>()))
            {
                Fail(field, expected, Found(node));
                return null;
            }
            return v.GetValue<string>();
        }

        public string? ComesAfter(JsonObject parent, string? moduleId)
        {
            const string Expected = "null or a Living mod id (^living-[a-z0-9-]+$)";
            if (!parent.TryGetPropertyValue("comesAfter", out var node))
            {
                Fail("comesAfter", Expected, "nothing");
                return null;
            }
            if (node is null) return null;
            if (node is not JsonValue v || v.GetValueKind() != JsonValueKind.String || !LivingId().IsMatch(v.GetValue<string>()))
            {
                Fail("comesAfter", Expected, Found(node));
                return null;
            }
            var after = v.GetValue<string>();
            if (after == moduleId) Fail("comesAfter", "null or another Living mod's id (not the mod's own)", after);
            return after;
        }

        public IReadOnlyList<(string Id, string Text)> Steps(JsonObject parent)
        {
            var steps = new List<(string Id, string Text)>();
            if (!parent.TryGetPropertyValue("welcomeSteps", out var node) || node is not JsonArray list)
            {
                Fail("welcomeSteps", "a list of { \"id\", \"text\" }", node is null && !parent.ContainsKey("welcomeSteps") ? "nothing" : Found(node));
                return steps;
            }
            var seen = new HashSet<string>();
            for (var i = 0; i < list.Count; i++)
            {
                var field = $"welcomeSteps[{i}]";
                if (list[i] is not JsonObject step)
                {
                    Fail(field, "{ \"id\", \"text\" }", Found(list[i]));
                    continue;
                }
                var id = Text(step, "id", $"{field}.id", Name(), "a step id (^[a-z0-9-]+$)");
                var text = Text(step, "text", $"{field}.text", NotEmpty(), "text, not empty");
                if (id is not null && !seen.Add(id)) Fail($"{field}.id", "a step id not used before in this mod", id);
                foreach (var (key, extra) in step)
                    if (key is not ("id" or "text")) Fail($"{field}.{key}", NoSuchField, Found(extra));
                if (id is not null && text is not null) steps.Add((id, text));
            }
            return steps;
        }

        public (string? Title, IReadOnlyList<string> Switches) Settings(JsonObject parent)
        {
            var switches = new List<string>();
            if (!parent.TryGetPropertyValue("settings", out var node) || node is not JsonObject settings)
            {
                Fail("settings", "{ \"title\", \"switches\" }", node is null && !parent.ContainsKey("settings") ? "nothing" : Found(node));
                return (null, switches);
            }
            var title = Text(settings, "title", "settings.title", NotEmpty(), "text, not empty");
            if (!settings.TryGetPropertyValue("switches", out var listNode) || listNode is not JsonArray list)
            {
                Fail("settings.switches", "a list of switch names", listNode is null && !settings.ContainsKey("switches") ? "nothing" : Found(listNode));
            }
            else
            {
                for (var i = 0; i < list.Count; i++)
                {
                    var field = $"settings.switches[{i}]";
                    var name = list[i] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;
                    if (name is null || !Name().IsMatch(name)) Fail(field, "a switch name (^[a-z0-9-]+$)", Found(list[i]));
                    else if (switches.Contains(name)) Fail(field, "a switch name not used before in this mod", name);
                    else switches.Add(name);
                }
            }
            foreach (var (key, extra) in settings)
                if (key is not ("title" or "switches")) Fail($"settings.{key}", NoSuchField, Found(extra));
            return (title, switches);
        }
    }
}

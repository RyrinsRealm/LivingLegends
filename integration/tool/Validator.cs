using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using LivingLegends.Api;

namespace LivingLegends.Integration;

// What the brief needs from a manifest that passed. Settings is every setting name with its kind ("intensity", "switch",
// "choice", "number", "textlist"), the mod's own intensity first, then switches.
sealed record Manifest(string ModuleId, string DisplayName, string? ComesAfter, IReadOnlyList<Step> Steps,
    string Title, IReadOnlyList<(string Name, string Kind)> Settings);

// A welcome step and the setting names it shows.
sealed record Step(string Id, string Text, IReadOnlyList<string> Settings);

// Failures, one line each, as "<file>: <field>: expected <format>, found <value>". Manifest is set exactly when there are
// none.
sealed record Verdict(IReadOnlyList<string> Failures, Manifest? Manifest);

// Checks a Living mod's folder against the contract: its legends.module.json field by field as
// module-manifest.schema.json describes it, repeated ids and names, the Kiln id and the living-legends dependency, the
// contract it asks for and its comesAfter. The names in provides are checked for form only, never looked up in the mod's
// code, and need no newer contract or core; so are the values in shares, which need contract 1.5. Choices, numbers and
// text lists need contract 1.1 and core 1.0.3; the mod's own intensity needs contract 1.2 and core 1.0.4; a mod that asks
// for contract 1.3, the item pipeline, needs core 1.1.0, one that asks for 1.4, beds and props, core 1.2.0, one that
// asks for 1.5 (item models, the hip, colliders, mod links and camp packs) core 1.3.0, and one that asks for 1.6 (story
// flags, sides and lines per player, speech priority, setting groups and survivor keys) core 1.4.0. Setting groups and
// readable setting names need contract 1.6.
static partial class Validator
{
    const string ManifestFile = "legends.module.json";
    const string NoSuchField = "no such field (the contract has none)";
    // The first core that keeps contract 1.1, which brought choices, numbers and text lists.
    static readonly Version CoreFor11 = new(1, 0, 3);
    // The first core that keeps contract 1.2, which brought each mod's own intensity.
    static readonly Version CoreFor12 = new(1, 0, 4);
    // The first core that keeps contract 1.3, which brought the item pipeline (Legends.Items).
    static readonly Version CoreFor13 = new(1, 1, 0);
    // The first core that keeps contract 1.4, which brought beds and props (PropSpec, ComfortSpec).
    static readonly Version CoreFor14 = new(1, 2, 0);
    // The first core that keeps contract 1.5: item models, the hip, colliders, mod links and camp packs.
    static readonly Version CoreFor15 = new(1, 3, 0);
    // The first core that keeps contract 1.6: story flags in the world's save, a side per player, lines per player, speech
    // priority, setting groups and survivor keys.
    static readonly Version CoreFor16 = new(1, 4, 0);
    static readonly string[] Fields = ["moduleId", "displayName", "version", "contract", "comesAfter", "welcomeSteps", "settings", "provides", "shares"];
    static readonly string[] ProvidesLists = ["items", "effects", "resources", "props"];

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

    // As core's Setting.In: letters, digits, spaces, ', & and -, 1 to 40 characters.
    [GeneratedRegex(@"^[\p{L}\p{Nd} '&-]{1,40}$")]
    private static partial Regex GroupName();

    // As core's Setting.Shown: letters, digits, spaces and ' & - , . ( ) : / %, 1 to 60 characters, no #.
    [GeneratedRegex(@"^[\p{L}\p{Nd} '&\-,.():/%]{1,60}$")]
    private static partial Regex ReadableName();

    const string ReadableRule = "a readable name (1 to 60 characters: letters, digits, spaces and ' & - , . ( ) : / %; no #)";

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
        var (title, settings, grouped, labeled) = manifest.Settings(root);
        manifest.Provides(root);
        var shares = manifest.Shares(root);
        foreach (var (key, node) in root)
            if (!Fields.Contains(key)) manifest.Fail(key, NoSuchField, Found(node));
        for (var i = 0; i < steps.Count; i++)
            foreach (var name in steps[i].Settings.Where(n => settings.All(s => s.Name != n)))
                manifest.Fail($"welcomeSteps[{i}].settings", "names from the mod's own settings", name);
        var newKinds = settings.Any(s => s.Kind != "switch") || steps.Any(s => s.Settings.Count > 0);
        var ownIntensity = settings.Any(s => s.Kind == "intensity");
        var asked = contract is null ? null : ContractCheck.Parse(contract);
        if (grouped && asked is { } a16 && a16.CompareTo((1, 6)) < 0)
            manifest.Fail("contract", "1.6 or newer (the mod groups its settings)", contract!);
        else if (labeled && asked is { } b16Labels && b16Labels.CompareTo((1, 6)) < 0)
            manifest.Fail("contract", "1.6 or newer (the mod names its settings)", contract!);
        else if (shares && asked is { } a15 && a15.CompareTo((1, 5)) < 0)
            manifest.Fail("contract", "1.5 or newer (the mod shares values)", contract!);
        else if (ownIntensity && asked is { } a12 && a12.CompareTo((1, 2)) < 0)
            manifest.Fail("contract", "1.2 or newer (the mod has its own intensity)", contract!);
        else if (newKinds && asked is { } a11 && a11.CompareTo((1, 1)) < 0)
            manifest.Fail("contract", "1.1 or newer (the mod has choices, numbers, text lists or settings in a welcome step)", contract!);

        var needs = CheckKilnMod(folder, moduleId, failures);
        if (asked is { } b16 && b16.CompareTo((1, 6)) >= 0 && needs is not null && (needs.Version is null || needs.Version < CoreFor16))
            failures.Add($"{needs.File}: dependencies: expected {LivingLegendsMod.Id} at >={CoreFor16} (contract 1.6: story flags in the world's save, "
                         + $"a side per player, lines per player, speech priority, setting groups and survivor keys came with it), found {needs.Text}");
        else if (asked is { } b15 && b15.CompareTo((1, 5)) >= 0 && needs is not null && (needs.Version is null || needs.Version < CoreFor15))
            failures.Add($"{needs.File}: dependencies: expected {LivingLegendsMod.Id} at >={CoreFor15} (contract 1.5: item models, the hip, "
                         + $"colliders, mod links and camp packs came with it), found {needs.Text}");
        else if (asked is { } a14 && a14.CompareTo((1, 4)) >= 0 && needs is not null && (needs.Version is null || needs.Version < CoreFor14))
            failures.Add($"{needs.File}: dependencies: expected {LivingLegendsMod.Id} at >={CoreFor14} (contract 1.4, beds and "
                         + $"props came with it), found {needs.Text}");
        else if (asked is { } a13 && a13.CompareTo((1, 3)) >= 0 && needs is not null && (needs.Version is null || needs.Version < CoreFor13))
            failures.Add($"{needs.File}: dependencies: expected {LivingLegendsMod.Id} at >={CoreFor13} (contract 1.3 and the item "
                         + $"pipeline came with it), found {needs.Text}");
        else if (ownIntensity && needs is not null && (needs.Version is null || needs.Version < CoreFor12))
            failures.Add($"{needs.File}: dependencies: expected {LivingLegendsMod.Id} at >={CoreFor12} (each mod's own intensity "
                         + $"came with it), found {needs.Text}");
        else if (newKinds && needs is not null && (needs.Version is null || needs.Version < CoreFor11))
            failures.Add($"{needs.File}: dependencies: expected {LivingLegendsMod.Id} at >={CoreFor11} (choices, numbers and text "
                         + $"lists came with it), found {needs.Text}");

        if (failures.Count > 0) return new(failures, null);
        return new(failures, new Manifest(moduleId!, displayName!, comesAfter, steps, title!, settings));
    }

    // The living-legends dependency as the mod's file has it: ">=1.0.3" gives 1.0.3, anything else no version.
    sealed record Dependency(string File, string Text, Version? Version);

    static Dependency DependencyOf(string file, string? range)
    {
        var text = string.IsNullOrWhiteSpace(range) ? "no version" : range.Trim();
        var lowest = text.StartsWith(">=", StringComparison.Ordinal) && System.Version.TryParse(text[2..].Trim().Split('-')[0], out var v) ? v : null;
        return new(file, text, lowest);
    }

    // The mod's Kiln id and dependencies, from its .csproj (KilnModId, KilnDependency) or else its kiln.mod.json. The
    // answer is its living-legends dependency, null when it has none or the file couldn't be read.
    static Dependency? CheckKilnMod(string folder, string? moduleId, List<string> failures)
    {
        string file;
        string? kilnId;
        bool needsCore;
        string? range;
        var projects = Directory.GetFiles(folder, "*.csproj").Order(StringComparer.Ordinal).ToList();
        var kilnJson = Path.Combine(folder, "kiln.mod.json");
        if (projects.Count > 0)
        {
            var path = projects.FirstOrDefault(p => File.ReadAllText(p).Contains("<KilnModId>", StringComparison.Ordinal)) ?? projects[0];
            file = Path.GetFileName(path);
            var project = XDocument.Load(path);
            kilnId = project.Descendants().FirstOrDefault(e => e.Name.LocalName == "KilnModId")?.Value.Trim();
            var core = project.Descendants().FirstOrDefault(e => e.Name.LocalName == "KilnDependency"
                && (string?)e.Attribute("Include") == LivingLegendsMod.Id
                && !string.Equals((string?)e.Attribute("Optional"), "true", StringComparison.OrdinalIgnoreCase));
            needsCore = core is not null;
            range = (string?)core?.Attribute("Version");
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
                return null;
            }
            kilnId = kiln?["id"] is JsonValue id && id.TryGetValue<string>(out var text) ? text : null;
            // "living-legends": ">=1.0.2", or { "version": ..., "optional": true } for one it can do without.
            var core = kiln?["dependencies"] is JsonObject dependencies ? dependencies[LivingLegendsMod.Id] : null;
            needsCore = core switch
            {
                JsonValue => true,
                JsonObject d => d["optional"]?.GetValueKind() != JsonValueKind.True,
                _ => false,
            };
            range = core switch
            {
                JsonValue v when v.TryGetValue<string>(out var t) => t,
                JsonObject d when d["version"] is JsonValue v && v.TryGetValue<string>(out var t) => t,
                _ => null,
            };
        }
        else
        {
            failures.Add($"kiln.mod.json: id: expected the mod's .csproj with KilnModId, or its kiln.mod.json, in {folder}, found nothing");
            return null;
        }

        if (string.IsNullOrEmpty(kilnId)) failures.Add($"{file}: {(file.EndsWith(".csproj") ? "KilnModId" : "id")}: expected the mod's Kiln id, found nothing");
        else if (moduleId is not null && moduleId != kilnId) failures.Add($"{ManifestFile}: moduleId: expected {kilnId} (the mod's Kiln id), found {moduleId}");
        if (!needsCore)
        {
            failures.Add($"{file}: dependencies: expected {LivingLegendsMod.Id} as a required dependency, found none");
            return null;
        }
        return DependencyOf(file, range);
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

        public IReadOnlyList<Step> Steps(JsonObject parent)
        {
            var steps = new List<Step>();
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
                var settings = new List<string>();
                if (step.TryGetPropertyValue("settings", out var names))
                {
                    if (names is not JsonArray shown || shown.Any(n => n is not JsonValue v || v.GetValueKind() != JsonValueKind.String))
                        Fail($"{field}.settings", "a list of setting names", Found(names));
                    else settings.AddRange(shown.Select(n => n!.GetValue<string>()));
                }
                foreach (var (key, extra) in step)
                    if (key is not ("id" or "text" or "settings")) Fail($"{field}.{key}", NoSuchField, Found(extra));
                if (id is not null && text is not null) steps.Add(new Step(id, text, settings));
            }
            return steps;
        }

        // Grouped and Labeled are true when the manifest has settings.groups or settings.labels at all, so a contract below
        // 1.6 can be told.
        public (string? Title, IReadOnlyList<(string Name, string Kind)> Settings, bool Grouped, bool Labeled) Settings(JsonObject parent)
        {
            var named = new List<(string Name, string Kind)>();
            if (!parent.TryGetPropertyValue("settings", out var node) || node is not JsonObject settings)
            {
                Fail("settings", "{ \"title\", \"switches\" }", node is null && !parent.ContainsKey("settings") ? "nothing" : Found(node));
                return (null, named, false, false);
            }
            var title = Text(settings, "title", "settings.title", NotEmpty(), "text, not empty");
            // Contract 1.2: true when the mod registers Setting.Intensity, which is named "intensity" and goes first.
            if (settings.TryGetPropertyValue("intensity", out var own))
            {
                if (own is not JsonValue v || (v.GetValueKind() != JsonValueKind.True && v.GetValueKind() != JsonValueKind.False))
                    Fail("settings.intensity", "true or false", Found(own));
                else if (v.GetValue<bool>()) named.Add(("intensity", "intensity"));
            }
            if (!settings.TryGetPropertyValue("switches", out var listNode) || listNode is not JsonArray list)
            {
                Fail("settings.switches", "a list of switch names", listNode is null && !settings.ContainsKey("switches") ? "nothing" : Found(listNode));
            }
            else
            {
                for (var i = 0; i < list.Count; i++)
                    Add(named, $"settings.switches[{i}]", list[i] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null,
                        list[i], "switch");
            }
            Each(settings, "choices", "a list of { \"name\", \"states\" }", (field, item) =>
            {
                Add(named, $"{field}.name", SettingName(item), item["name"], "choice");
                var states = item["states"] as JsonArray;
                var texts = states?.Select(s => s is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null).ToList();
                if (texts is null || texts.Count == 0 || texts.Any(string.IsNullOrWhiteSpace))
                    Fail($"{field}.states", "a list of state names, not empty", Found(item["states"]));
                else if (texts.Distinct().Count() != texts.Count)
                    Fail($"{field}.states", "state names not used twice", Found(states));
                Extra(item, field, "name", "states");
            });
            Each(settings, "numbers", "a list of { \"name\", \"min\", \"max\", \"step\" }", (field, item) =>
            {
                Add(named, $"{field}.name", SettingName(item), item["name"], "number");
                var min = Number(item, $"{field}.min");
                var max = Number(item, $"{field}.max");
                var step = Number(item, $"{field}.step");
                if (min is { } lo && max is { } hi && lo > hi) Fail($"{field}.max", $"a number not below min ({lo})", Found(item["max"]));
                if (step is <= 0) Fail($"{field}.step", "a number above 0", Found(item["step"]));
                Extra(item, field, "name", "min", "max", "step");
            });
            if (settings.TryGetPropertyValue("textLists", out var textNode))
            {
                if (textNode is not JsonArray lists) Fail("settings.textLists", "a list of text-list names", Found(textNode));
                else
                    for (var i = 0; i < lists.Count; i++)
                        Add(named, $"settings.textLists[{i}]", lists[i] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null,
                            lists[i], "textlist");
            }
            var grouped = Groups(settings, named);
            var labeled = Labels(settings, named);
            foreach (var (key, extra) in settings)
                if (key is not ("title" or "intensity" or "switches" or "choices" or "numbers" or "textLists" or "groups" or "labels"))
                    Fail($"settings.{key}", NoSuchField, Found(extra));
            return (title, named, grouped, labeled);
        }

        // Contract 1.6: { "<setting>": "<readable name>" }, each key one of the mod's own settings other than its intensity.
        bool Labels(JsonObject settings, List<(string Name, string Kind)> named)
        {
            if (!settings.TryGetPropertyValue("labels", out var node)) return false;
            if (node is not JsonObject labels)
            {
                Fail("settings.labels", "a map of setting names to readable names", Found(node));
                return true;
            }
            foreach (var (key, label) in labels)
            {
                if (key == "intensity") Fail("settings.labels", "a setting other than intensity (it always shows as Intensity)", key);
                else if (named.All(n => n.Name != key)) Fail("settings.labels", "names from the mod's own settings", key);
                var text = label is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>().Trim() : null;
                if (text is null || !ReadableName().IsMatch(text)) Fail($"settings.labels.{key}", ReadableRule, Found(label));
            }
            return true;
        }

        // Contract 1.6: { "name", "settings" } per group, each name from the mod's own settings and in one group only.
        bool Groups(JsonObject settings, List<(string Name, string Kind)> named)
        {
            if (!settings.TryGetPropertyValue("groups", out var node)) return false;
            if (node is not JsonArray list)
            {
                Fail("settings.groups", "a list of { \"name\", \"settings\" }", Found(node));
                return true;
            }
            var names = new HashSet<string>();
            var placed = new HashSet<string>();
            for (var i = 0; i < list.Count; i++)
            {
                var field = $"settings.groups[{i}]";
                if (list[i] is not JsonObject group)
                {
                    Fail(field, "{ \"name\", \"settings\" }", Found(list[i]));
                    continue;
                }
                var name = group["name"] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>().Trim() : null;
                if (name is null || !GroupName().IsMatch(name))
                    Fail($"{field}.name", "a group name (letters, digits, spaces, ', & and -, 1 to 40 characters)", group.ContainsKey("name") ? Found(group["name"]) : "nothing");
                else if (!names.Add(name)) Fail($"{field}.name", "a group name not used before in this mod", name);
                if (group["settings"] is not JsonArray members || members.Any(m => m is not JsonValue mv || mv.GetValueKind() != JsonValueKind.String))
                    Fail($"{field}.settings", "a list of setting names", group.ContainsKey("settings") ? Found(group["settings"]) : "nothing");
                else
                {
                    foreach (var member in members.Select(m => m!.GetValue<string>()))
                    {
                        if (named.All(n => n.Name != member)) Fail($"{field}.settings", "names from the mod's own settings", member);
                        else if (member == "intensity") Fail($"{field}.settings", "a setting other than the mod's intensity, which goes first", member);
                        else if (!placed.Add(member)) Fail($"{field}.settings", "a setting in one group only", member);
                    }
                }
                Extra(group, field, "name", "settings");
            }
            return true;
        }

        // Optional, and so is each list in it. A name goes in one list only; the schema can't compare two lists, so a name
        // that is in both is only found here.
        public void Provides(JsonObject parent)
        {
            if (!parent.TryGetPropertyValue("provides", out var node)) return;
            if (node is not JsonObject provides)
            {
                Fail("provides", "{ \"items\", \"effects\", \"resources\", \"props\" }", Found(node));
                return;
            }
            var seen = new HashSet<string>();
            foreach (var key in ProvidesLists)
            {
                if (!provides.TryGetPropertyValue(key, out var listNode)) continue;
                if (listNode is not JsonArray list)
                {
                    Fail($"provides.{key}", "a list of names", Found(listNode));
                    continue;
                }
                for (var i = 0; i < list.Count; i++)
                {
                    var field = $"provides.{key}[{i}]";
                    if (list[i] is not JsonValue v || v.GetValueKind() != JsonValueKind.String || !NotEmpty().IsMatch(v.GetValue<string>()))
                        Fail(field, "a name, not empty", Found(list[i]));
                    else if (!seen.Add(v.GetValue<string>()))
                        Fail(field, "a name not used before in provides", v.GetValue<string>());
                }
            }
            Extra(provides, "provides", ProvidesLists);
        }

        // Optional. True when the manifest has a shares list at all, so a contract below 1.5 can be told. The values are
        // checked for form only: the validator never reads the mod's code.
        public bool Shares(JsonObject parent)
        {
            if (!parent.TryGetPropertyValue("shares", out var node)) return false;
            if (node is not JsonArray list)
            {
                Fail("shares", "a list of shared values", Found(node));
                return true;
            }
            var seen = new HashSet<string>();
            for (var i = 0; i < list.Count; i++)
            {
                var field = $"shares[{i}]";
                if (list[i] is not JsonObject value)
                {
                    Fail(field, "{ \"name\", \"kind\", \"for\" }", Found(list[i]));
                    continue;
                }
                var name = Text(value, "name", $"{field}.name", Name(), "lower-case letters, digits and hyphens");
                if (name is not null && !seen.Add(name)) Fail($"{field}.name", "a name not shared before", name);
                var kind = value["kind"] is JsonValue k && k.GetValueKind() == JsonValueKind.String ? k.GetValue<string>() : null;
                if (kind is not ("yes-no" or "word")) Fail($"{field}.kind", "yes-no or word", value.ContainsKey("kind") ? Found(value["kind"]) : "nothing");
                if (value["for"] is not JsonValue f || f.GetValueKind() != JsonValueKind.String || f.GetValue<string>() is not ("player" or "world"))
                    Fail($"{field}.for", "player or world", value.ContainsKey("for") ? Found(value["for"]) : "nothing");
                var hasWords = value.TryGetPropertyValue("words", out var words);
                if (kind == "word" && !GoodWords(words))
                    Fail($"{field}.words", "2 to 16 different words of lower-case letters, digits and hyphens", hasWords ? Found(words) : "nothing");
                else if (kind == "yes-no" && hasWords)
                    Fail($"{field}.words", "no words (a yes-no value has none)", Found(words));
                Extra(value, field, "name", "kind", "for", "words");
            }
            return true;
        }

        static bool GoodWords(JsonNode? node)
        {
            if (node is not JsonArray words || words.Count is < 2 or > 16) return false;
            var texts = words.Select(w => w is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null).ToList();
            return texts.All(t => t is not null && Name().IsMatch(t)) && texts.Distinct().Count() == texts.Count;
        }

        // A setting name, unique across all of the mod's settings.
        void Add(List<(string Name, string Kind)> named, string field, string? name, JsonNode? node, string kind)
        {
            if (name is null || !Name().IsMatch(name)) Fail(field, $"a {kind} name (^[a-z0-9-]+$)", Found(node));
            else if (named.Any(n => n.Name == name)) Fail(field, "a setting name not used before in this mod", name);
            else named.Add((name, kind));
        }

        static string? SettingName(JsonObject item) =>
            item["name"] is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;

        double? Number(JsonObject item, string field)
        {
            var key = field[(field.LastIndexOf('.') + 1)..];
            if (item[key] is JsonValue v && v.GetValueKind() == JsonValueKind.Number) return v.GetValue<double>();
            Fail(field, "a number", item.ContainsKey(key) ? Found(item[key]) : "nothing");
            return null;
        }

        void Extra(JsonObject item, string field, params string[] keys)
        {
            foreach (var (key, extra) in item)
                if (!keys.Contains(key)) Fail($"{field}.{key}", NoSuchField, Found(extra));
        }

        // An optional list of objects under settings, each handed over with its field name ("settings.numbers[2]").
        void Each(JsonObject settings, string key, string expected, Action<string, JsonObject> check)
        {
            if (!settings.TryGetPropertyValue(key, out var node)) return;
            if (node is not JsonArray list)
            {
                Fail($"settings.{key}", expected, Found(node));
                return;
            }
            for (var i = 0; i < list.Count; i++)
            {
                var field = $"settings.{key}[{i}]";
                if (list[i] is JsonObject item) check(field, item);
                else Fail(field, expected, Found(list[i]));
            }
        }
    }
}

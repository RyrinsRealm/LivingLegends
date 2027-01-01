using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShape140;
using static LivingLegends.Tests.CoreShape140Labels;

namespace LivingLegends.Tests;

// Core 1.4.0-test.1, readable setting names (spec: .modkit/specs/core-1.4-labels/SPEC.md): Setting.Shown, the automatic
// form of a key, the search box and the console list, the groups stand-in's names, the manifest's labels, contract 1.6.
public class Core140LabelsTests
{
    const string Mod = "living-test";
    const string Manifest = "legends.module.json";
    const string LabelRule = "a readable name (1 to 60 characters: letters, digits, spaces and ' & - , . ( ) : / %; no #)";

    static string OneLine(string text) => Regex.Replace(text, @"\s+", " ");

    static Setting Days(string name, Dictionary<string, double>? store = null) =>
        Setting.Number(name, 1, 30, 1, () => store?.GetValueOrDefault(name, 5) ?? 5, d => { if (store is not null) store[name] = d; });

    static string CoreFile(string name) => ReadModFile("core", name).Replace("\r\n", "\n");

    // ---- The name on a setting (rules 1 to 5)

    [Fact]
    public void SettingsCanBeShownByName()
    {
        var beef = Days("beef-days");
        Assert.Same(beef, Shown(beef, "  Beef: days kept "));
        Assert.Equal("Beef: days kept", LabelOf(beef)); // kept trimmed
        Assert.Equal("beef-days", beef.Name); // the key doesn't change

        var veal = Shown(Days("veal-days"), "Veal");
        Shown(veal, "Veal: days kept");
        Assert.Equal("Veal: days kept", LabelOf(veal)); // the last call wins

        // Chains with In either way round.
        var pork = Shown(InGroup(Days("pork-days"), "Meat"), "Pork: days kept");
        var lamb = InGroup(Shown(Days("lamb-days"), "Lamb: days kept"), "Meat");
        Assert.Equal(("Meat", "Pork: days kept"), (GroupOf(pork), LabelOf(pork)));
        Assert.Equal(("Meat", "Lamb: days kept"), (GroupOf(lamb), LabelOf(lamb)));

        // legends set, Get and Find still go by the key.
        var store = new Dictionary<string, double>();
        var registry = new SettingsRegistry();
        registry.Register(Mod, "Living Test", [Shown(Days("beef-days", store), "Beef: days kept"), Days("carrot-days", store)]);
        Assert.Equal(["beef-days", "carrot-days"], registry.NamesOf(Mod));
        Assert.True(registry.TrySet(Mod, "beef-days", "7").Ok);
        Assert.Equal(7, store["beef-days"]);
        Assert.Equal("7", registry.Get(Mod, "beef-days"));
        Assert.False(registry.TrySet(Mod, "Beef: days kept", "8").Ok); // the readable name is no key
        Assert.True(registry.SetFromCommand($"{Mod}:beef-days", "9").Ok);
        Assert.Equal(["beef-days"], registry.Find(Mod, "kept"));
    }

    [Fact]
    public void UnnamedSettingsReadFromTheirKey()
    {
        Assert.Equal("Beef days", AutoLabel("beef-days"));
        Assert.Equal("Villagers eat", AutoLabel("villagers_eat"));
        Assert.Equal("Pie crust days", AutoLabel("pie-crust-days"));
        Assert.Equal("Pause factories", AutoLabel("pause-factories"));
        Assert.Equal("ABC x", AutoLabel("ABC-x")); // the rest is unchanged
        Assert.Equal("9 lives", AutoLabel("9-lives"));
        Assert.Equal("Éclair days", AutoLabel("éclair-days"));

        // With no name given, Label is the automatic form; a given name wins.
        Assert.Equal("Carrot days", LabelOf(Days("carrot-days")));
        Assert.Equal("Villagers eat", LabelOf(Setting.Switch("villagers-eat", () => true, _ => { })));
        Assert.Equal("Coffee", LabelOf(Setting.TextList("coffee", () => [], _ => { })));
        Assert.Equal("Rest", LabelOf(Setting.Choice("rest", ["light", "normal"], () => "light", _ => { })));
        Assert.Equal("Beef: days kept", LabelOf(Shown(Days("beef-days"), "Beef: days kept")));

        // A code-only key that breaks the readable-name rule is still shown: it is never refused.
        Assert.Equal("Odd#key", LabelOf(Days("odd#key")));
        var longKey = new string('x', 70);
        Assert.Equal("X" + new string('x', 69), LabelOf(Days(longKey)));
        var registry = new SettingsRegistry();
        registry.Register(Mod, "Living Test", [Days("odd#key"), Days(longKey)]);
        Assert.Equal(["odd#key", longKey], registry.NamesOf(Mod));
    }

    [Fact]
    public void BadReadableNamesAreRefused()
    {
        foreach (var good in new[]
                 {
                     "Beef: days kept", "Villagers eat", "50% (max)", "Cade's tools & parts, v1.0 / spring", "Sauerkraut-Tage",
                     "Мясо: дни", "9", new string('a', 60), "  padded  ",
                 })
            Assert.Equal(good.Trim(), LabelOf(Shown(Days("beef-days"), good)));

        foreach (var bad in new[]
                 {
                     null, "", "   ", "Meal ## hour", "#1", "Meal # hour", new string('a', 61), "Stop!", "Who?", "a;b", "tab\there",
                     "two\nlines", "quote\"d", "a+b", "<b>",
                 })
            Assert.ThrowsAny<ArgumentException>(() => Shown(Days("beef-days"), bad));
    }

    [Fact]
    public void IntensityIsAlwaysShownAsIntensity()
    {
        var intensity = Setting.Intensity(() => IntensityChoice.Linked, _ => { });
        Assert.Equal("Intensity", LabelOf(intensity));
        Assert.ThrowsAny<ArgumentException>(() => Shown(intensity, "How hard"));
        Assert.Equal("Intensity", LabelOf(intensity));
    }

    // ---- Where the name shows (rules 6 to 10)

    [Fact]
    public void SearchMatchesNameOrKey()
    {
        Assert.True(Matches("beef-days", "Beef: days kept", "kept"));
        Assert.True(Matches("beef-days", "Beef: days kept", " KEPT "));
        Assert.True(Matches("beef-days", "Beef: days kept", "beef-d")); // the key
        Assert.True(Matches("beef-days", "Beef: days kept", ""));
        Assert.False(Matches("beef-days", "Beef: days kept", "pork"));

        var registry = new SettingsRegistry();
        registry.Register(Mod, "Living Test",
            [Shown(InGroup(Days("beef-days"), "Meat"), "Beef: days kept"), Shown(InGroup(Days("pork-days"), "Meat"), "Pork: days kept"), Days("carrot-days")]);
        Assert.Equal(["beef-days", "pork-days"], registry.Find(Mod, "kept"));
        Assert.Equal(["carrot-days"], registry.Find(Mod, "carrot-days"));
        Assert.Equal(["carrot-days"], registry.Find(Mod, "Carrot days")); // the automatic form counts too
        Assert.Equal(["beef-days", "pork-days", "carrot-days"], registry.Find(Mod, "days"));
        Assert.Empty(registry.Find(Mod, "fish"));

        // The page's search box filters with the same check, on the readable name and the key.
        Assert.Matches(@"Matches\(\s*s\.Name,\s*s\.Label,", CoreFile("OptionsWindow.cs"));
    }

    [Fact]
    public void SetListShowsTheNameInBrackets()
    {
        Assert.Equal($"{Mod}:beef-days (Beef: days kept): 5 (number 1 to 30, step 1)",
            ListRow(Mod, Shown(Days("beef-days"), "Beef: days kept"), "5"));
        Assert.Equal($"{Mod}:villagers-eat (Villagers eat): on (switch)",
            ListRow(Mod, Setting.Switch("villagers-eat", () => true, _ => { }), "on"));
        Assert.Equal($"{Mod}:rest (Rest): normal (choice: light, normal)",
            ListRow(Mod, Setting.Choice("rest", ["light", "normal"], () => "normal", _ => { }), "normal"));
        Assert.Equal($"{Mod}:coffee (Coffee): a, b (text list, names separated by commas)",
            ListRow(Mod, Setting.TextList("coffee", () => ["a", "b"], _ => { }), "a, b"));
        Assert.Equal($"{Mod}:intensity (Intensity): Linked (intensity: Linked, Gentle, Normal, Harsh)",
            ListRow(Mod, Setting.Intensity(() => IntensityChoice.Linked, _ => { }), "Linked"));
        Assert.Equal($"{Mod}:foods (Foods): (its own settings) (switch)",
            ListRow(Mod, Setting.Switch("foods", () => true, _ => { }), null));

        // `legends set` builds its rows with it, and core's own rows carry the page's names.
        var core = CoreFile("LivingLegendsMod.cs");
        Assert.Contains("ListRow(", core);
        foreach (var row in new[]
                 {
                     ":intensity (Shared intensity): ", ":lines (Villager lines): ", ":whatsnew (Show What's new after core updates): ",
                     ":playerlines (Greetings and goodbyes picked for each player): ",
                 })
            Assert.Contains(row, core);
    }

    [Fact]
    public void PageAndWelcomeDrawReadableNames()
    {
        var view = TypeNamed("LivingLegends.SettingView");
        var label = view.GetProperty("Label");
        if (label is null) Missing("SettingView.Label");
        Assert.Equal(typeof(string), label.PropertyType);

        var core = CoreFile("LivingLegendsMod.cs");
        var viewOf = Regex.Match(core, @"SettingView ViewOf\([^;]*;");
        if (!viewOf.Success) Missing("SettingView ViewOf(...) in LivingLegendsMod.cs");
        Assert.Contains("setting.Label", viewOf.Value);

        // The page shows the readable name and keeps the key in the id.
        var window = CoreFile("OptionsWindow.cs");
        Assert.Contains("{setting.Label}##{id}", window);
        Assert.DoesNotContain("{setting.Name}##", window);
        Assert.DoesNotContain("ui.Text(setting.Name)", window);
        Assert.DoesNotContain("{setting.Name}: ", window);
        Assert.DoesNotContain("\"Intensity\" : setting.Name", window);
        Assert.Contains("var id = $\"{page.ModId}:{setting.Name}\"", window);

        // Welcome steps draw through the page's own DrawSetting (Q7), and the stand-in's message carries no names.
        Assert.Matches(@"void DrawStepSettings[\s\S]*?DrawSetting\(ui, v, page, setting\)", window);
        var message = TypeNamed("LivingLegends.GroupsTestMessage");
        Assert.Equal(new[] { "Days", "On" }, message.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).Order().ToArray());
    }

    // ---- The groups stand-in (rule 11)

    [Fact]
    public void GroupsStandInNamesItsMeat()
    {
        var store = new Dictionary<string, double>();
        var settings = GroupsTestSettings(name => store.GetValueOrDefault(name, 5), (name, days) => store[name] = days);
        Assert.Equal(100, settings.Count);

        var meat = settings.Where(s => GroupOf(s) == "Meat").ToList();
        Assert.Equal(20, meat.Count);
        foreach (var s in meat) Assert.Equal($"{Capital(s.Name[..^"-days".Length])}: days kept", LabelOf(s));
        Assert.Equal("Beef: days kept", LabelOf(meat.Single(s => s.Name == "beef-days")));
        Assert.Equal("Jerky: days kept", LabelOf(meat.Single(s => s.Name == "jerky-days")));

        foreach (var s in settings.Where(s => GroupOf(s) != "Meat")) Assert.Equal(Capital(s.Name.Replace('-', ' ')), LabelOf(s));
        Assert.Equal("Carrot days", LabelOf(settings.Single(s => s.Name == "carrot-days")));
        Assert.Equal("Pie crust days", LabelOf(settings.Single(s => s.Name == "pie-crust-days")));
        Assert.Equal("Goat milk days", LabelOf(settings.Single(s => s.Name == "goat-milk-days")));

        var registry = new SettingsRegistry();
        registry.Register("groups-test", "groups-test", settings);
        Assert.Equal(meat.Select(s => s.Name).ToArray(), registry.Find("groups-test", "kept").ToArray());
        Assert.Equal(["carrot-days"], registry.Find("groups-test", "carrot-days"));
        Assert.True(registry.TrySet("groups-test", "beef-days", "7").Ok);
        Assert.Equal(7, store["beef-days"]);

        // The host and a joined game's copy come from the same list.
        Assert.Contains("GroupsTestFoods.Settings(", CoreFile("GroupsStandIn.cs"));
    }

    // ---- Contract, manifest and validator (rules 12 to 14)

    static JsonObject Labeled(string contract, JsonNode? labels)
    {
        var manifest = GoodManifest();
        manifest["contract"] = contract;
        var settings = manifest["settings"]!.AsObject();
        settings["intensity"] = true;
        settings["numbers"] = new JsonArray(
            new JsonObject { ["name"] = "beef-days", ["min"] = 1, ["max"] = 30, ["step"] = 1 },
            new JsonObject { ["name"] = "carrot-days", ["min"] = 1, ["max"] = 30, ["step"] = 1 });
        settings["labels"] = labels;
        return manifest;
    }

    static JsonObject Map(params (string Key, JsonNode? Label)[] labels) =>
        new(labels.Select(l => new KeyValuePair<string, JsonNode?>(l.Key, l.Label)));

    static (int Code, string Output) ValidateOn(string core, JsonObject manifest)
    {
        var folder = SampleMod(manifest);
        var project = Path.Combine(folder, "LivingTest.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace(">=1.0.2", core));
        return RunTool("validate", folder);
    }

    static IReadOnlyList<string> Validate(JsonObject manifest) => Lines(ValidateOn(">=1.4.0", manifest).Output);

    [Fact]
    public void ValidatorChecksSettingLabels()
    {
        var (code, output) = ValidateOn(">=1.4.0", Labeled("1.6", Map(("beef-days", "Beef: days kept"), ("foods", "Foods"), ("carrot-days", "Carrot days"))));
        Assert.DoesNotContain(": expected ", output);
        Assert.Equal(0, code);

        Assert.Contains($"{Manifest}: settings.labels: expected names from the mod's own settings, found fish-days",
            Validate(Labeled("1.6", Map(("fish-days", "Fish")))));
        Assert.Contains($"{Manifest}: settings.labels: expected a setting other than intensity (it always shows as Intensity), found intensity",
            Validate(Labeled("1.6", Map(("intensity", "How hard")))));
        Assert.Contains($"{Manifest}: settings.labels.beef-days: expected {LabelRule}, found Beef ## days",
            Validate(Labeled("1.6", Map(("beef-days", "Beef ## days")))));
        var tooLong = new string('a', 61);
        Assert.Contains($"{Manifest}: settings.labels.beef-days: expected {LabelRule}, found {tooLong}",
            Validate(Labeled("1.6", Map(("beef-days", tooLong)))));
        Assert.Contains(Validate(Labeled("1.6", new JsonArray("beef-days"))),
            l => l.StartsWith($"{Manifest}: settings.labels: expected a map of setting names to readable names, found ", StringComparison.Ordinal));
        Assert.Contains($"{Manifest}: contract: expected 1.6 or newer (the mod names its settings), found 1.5",
            Validate(Labeled("1.5", Map(("beef-days", "Beef: days kept")))));
    }

    [Fact]
    public void ContractHasSettingLabels()
    {
        Assert.True(Legends.Has("setting-labels")); // the capability (rule 12)
        Assert.Equal("1.6", StaticValue(typeof(Legends), "Contract"));
        Assert.Contains("setting-labels: ", AllSources()); // in the legends contract answer

        var contract = OneLine(ReadModFile("integration", "CONTRACT.md"));
        foreach (var text in new[]
                 {
                     "## Readable setting names", ".Shown(\"", "Legends.Has(\"setting-labels\")", "1 to 60 characters", "\"labels\"",
                     "villager-keys: yes; setting-labels: yes",
                 })
            Assert.Contains(text, contract);
        Assert.True(contract.IndexOf("## Setting groups", StringComparison.Ordinal) < contract.IndexOf("## Readable setting names", StringComparison.Ordinal)); // after ## Setting groups

        Assert.Contains(".Shown(\"", ReadModFile("integration", "module-template.md"));

        var schema = JsonNode.Parse(ReadModFile("integration", "module-manifest.schema.json"))!.AsObject();
        var labels = schema["properties"]?["settings"]?["properties"]?["labels"];
        if (labels is null) Missing("settings.labels in module-manifest.schema.json");
        Assert.Equal("object", labels["type"]?.GetValue<string>());
        Assert.Equal(60, labels["additionalProperties"]?["maxLength"]?.GetValue<int>());

        var surface = ReadModFile("integration", "api-surface.json");
        Assert.Contains("\"contract\": \"1.6\"", surface);
        Assert.Contains("Setting Shown(string label)", surface);
        Assert.Contains("string Label { get; }", surface);
    }

    // ---- Player docs and the commands doc (rules 16, 17)

    [Fact]
    public void PlayersReadAboutReadableNames()
    {
        var changelog = ReadModFile("CHANGELOG.md").Replace("\r\n", "\n");
        var start = changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal);
        if (start < 0) Missing("## [Unreleased] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        var entry = OneLine(end < 0 ? changelog[start..] : changelog[start..end]);
        Assert.Contains("readable names", entry);
        Assert.Contains(".Shown(", entry);

        Assert.Contains("readable names", OneLine(ReadModFile("core", "package", "README.md")));

        var notes = (IReadOnlyList<string>)StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Lines")!;
        Assert.Contains("own story", notes[0]); // the story line stays first
        Assert.Contains(notes, l => l.Contains("readable names", StringComparison.Ordinal));

        var commands = OneLine(KilnCommands());
        Assert.Contains("<mod>:<name> (<readable name>): <value>", commands);
        Assert.Contains("villager-keys: yes; setting-labels: yes", commands);
        Assert.Contains(".Shown", commands);
    }
}

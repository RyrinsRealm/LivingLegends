using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape140;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of the provides field in legends.module.json: the items, effects, resources and props a mod adds, by
// the names in its code (spec: .modkit/specs/core-1.3-provides/SPEC.md). Everything here is in integration\: the
// manifest schema, the validator, CONTRACT.md and module-template.md. Core102Tests.ManifestSchemaHasTheAgreedFields has
// the field list.
public class Core130ProvidesTests
{
    const string Manifest = "legends.module.json";

    static readonly string[] ListNames = ["items", "effects", "resources", "props"];

    [Fact]
    public void SchemaDescribesProvides()
    {
        var provides = Schema()["properties"]!["provides"];
        if (provides is null) Missing("provides in module-manifest.schema.json");
        Assert.Equal("object", provides["type"]?.GetValue<string>());
        Assert.Equal(false, provides["additionalProperties"]?.GetValue<bool>());
        Assert.Null(provides["required"]); // each list can be left out
        Assert.Contains("1.5", provides["description"]?.GetValue<string>() ?? "");

        var lists = provides["properties"]!.AsObject();
        Assert.Equal(ListNames, lists.Select(p => p.Key));
        foreach (var (name, list) in lists)
        {
            Assert.Equal("array", list!["type"]?.GetValue<string>());
            Assert.Equal(true, list["uniqueItems"]?.GetValue<bool>());
            Assert.Equal("string", list["items"]?["type"]?.GetValue<string>());
            var pattern = list["items"]?["pattern"]?.GetValue<string>();
            if (pattern is null) Missing($"a pattern on the names in provides.{name}");
            foreach (var good in new[] { "LivingLarder_SpoiledMeat", "slow-exhausted", "icebox" }) Assert.Matches(pattern, good);
            foreach (var empty in new[] { "", "  " }) Assert.DoesNotMatch(pattern, empty);
        }
    }

    // The field is only a description, so it asks for no newer contract and no newer core.
    [Fact]
    public void ValidatorAcceptsProvidesOnAnyContract()
    {
        foreach (var (contract, core) in new[] { ("1.0", ">=1.0.2"), ("1.3", ">=1.1.0"), ("1.4", ">=1.2.0") })
        {
            var manifest = With(new JsonObject
            {
                ["items"] = new JsonArray("LivingLarder_SpoiledMeat"),
                ["effects"] = new JsonArray("tired", "slow-exhausted"),
                ["resources"] = new JsonArray("LivingTest_Resin"),
                ["props"] = new JsonArray("icebox", "tent"),
            });
            manifest["contract"] = contract;
            AssertPasses(SampleModOn(core, manifest));
        }
    }

    [Fact]
    public void EachProvidesListCanBeLeftOut()
    {
        AssertPasses(SampleMod(With(new JsonObject())));
        foreach (var name in ListNames)
        {
            AssertPasses(SampleMod(With(new JsonObject { [name] = new JsonArray("tent") })));
            AssertPasses(SampleMod(With(new JsonObject { [name] = new JsonArray() })));
        }
    }

    [Fact]
    public void ValidatorNamesWhatIsWrongInProvides()
    {
        AssertFails(new JsonArray("tent"), "provides: expected { \"items\", \"effects\", \"resources\", \"props\" }, found [\"tent\"]");
        AssertFails(null, "provides: expected { \"items\", \"effects\", \"resources\", \"props\" }, found null");
        AssertFails(new JsonObject
        {
            ["items"] = new JsonArray("rope", "", 5),
            ["effects"] = "tired",
            ["resources"] = null,
            ["props"] = 3,
            ["recipes"] = new JsonArray("campfire"),
        },
            "provides.items[1]: expected a name, not empty, found \"\"",
            "provides.items[2]: expected a name, not empty, found 5",
            "provides.effects: expected a list of names, found tired",
            "provides.resources: expected a list of names, found null",
            "provides.props: expected a list of names, found 3",
            "provides.recipes: expected no such field (the contract has none), found [\"campfire\"]");
        var blank = RunTool("validate", SampleMod(With(new JsonObject { ["items"] = new JsonArray("  ") })));
        Assert.Equal(1, blank.Code);
        Assert.NotEmpty(FailuresFor(blank.Output, Manifest, "provides.items[0]"));
    }

    [Fact]
    public void ValidatorRefusesANameListedTwice()
    {
        AssertFails(new JsonObject { ["props"] = new JsonArray("tent", "icebox", "tent") },
            "provides.props[2]: expected a name not used before in provides, found tent");
        AssertFails(new JsonObject { ["items"] = new JsonArray("tent"), ["props"] = new JsonArray("tent") },
            "provides.props[0]: expected a name not used before in provides, found tent");
        // Lists are read items, effects, resources, props, whatever their order in the file.
        AssertFails(new JsonObject { ["resources"] = new JsonArray("resin"), ["items"] = new JsonArray("resin") },
            "provides.resources[0]: expected a name not used before in provides, found resin");
        AssertPasses(SampleMod(With(new JsonObject { ["items"] = new JsonArray("tent", "Tent") }))); // two names in code
    }

    [Fact]
    public void ContractTellsModMakersAboutProvides()
    {
        var section = OneLine(Section(ReadModFile("integration", "CONTRACT.md"), "## Describe the mod"));
        if (!section.Contains("`provides`")) Missing("`provides` under \"Describe the mod\" in CONTRACT.md");
        foreach (var text in new[]
                 {
                     "optional", "contract 1.5", "core 1.3.0", "`items`", "anything you carry", "`effects`", "buffs and debuffs",
                     "`resources`", "raw materials", "`props`", "things you place", "one list only", "whenever you add something",
                     "without changing its `contract` or its core dependency",
                 })
            Assert.Contains(text, section);
        Assert.DoesNotContain("all of them required", section);
    }

    [Fact]
    public void TemplateManifestListsWhatItsCodeAdds()
    {
        var template = ReadModFile("integration", "module-template.md").Replace("\r\n", "\n");
        var block = Regex.Match(template, "```json\n(.*?)```", RegexOptions.Singleline).Groups[1].Value;
        var manifest = JsonNode.Parse(block.Replace("{ModuleId}", "living-test").Replace("{DisplayName}", "Living Test")
            .Replace("{ComesAfter}", "null"))!.AsObject();
        if (manifest["provides"] is not { } provides)
        {
            Missing("provides in module-template.md's legends.module.json");
            return;
        }
        // The item and the prop the template's OnLoad registers. Its recipe is not listed.
        Assert.Equal(["LivingMod_Bundle"], provides["items"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Equal(["living-mod-tent"], provides["props"]!.AsArray().Select(n => n!.GetValue<string>()));
        AssertPasses(SampleModOn(">=1.2.0", manifest));
    }

    [Fact]
    public void ChangelogTellsModMakersAboutProvides()
    {
        var changelog = ReadModFile("CHANGELOG.md").Replace("\r\n", "\n");
        // [Unreleased] becomes [1.3.0] at release.
        var heading = new[] { "## [1.3.0]", "## [Unreleased]" }.FirstOrDefault(changelog.Contains);
        if (heading is null) Missing("## [Unreleased] in CHANGELOG.md");
        var entries = Section(changelog, heading).Split("\n- ").Select(OneLine);
        Assert.Contains(entries, e => e.Contains("For mod makers:") && e.Contains("`provides`") && e.Contains("`legends.module.json`"));
    }

    static JsonObject Schema() => JsonNode.Parse(ReadModFile("integration", "module-manifest.schema.json"))!.AsObject();

    static JsonObject With(JsonNode? provides)
    {
        var manifest = GoodManifest();
        manifest["provides"] = provides;
        return manifest;
    }

    static string SampleModOn(string core, JsonObject manifest)
    {
        var folder = SampleMod(manifest);
        var project = Path.Combine(folder, "LivingTest.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace(">=1.0.2", core));
        return folder;
    }

    static void AssertPasses(string folder)
    {
        var (code, output) = RunTool("validate", folder);
        Assert.Equal(["pass: living-test"], Lines(output));
        Assert.Equal(0, code);
    }

    // Exactly these failures, in any order.
    static void AssertFails(JsonNode? provides, params string[] failures)
    {
        var (code, output) = RunTool("validate", SampleMod(With(provides)));
        Assert.Equal(1, code);
        Assert.Equal(failures.Select(f => $"{Manifest}: {f}").Order(StringComparer.Ordinal), Lines(output).Order(StringComparer.Ordinal));
    }

    // From a "## " heading to the next one.
    static string Section(string markdown, string heading)
    {
        var text = markdown.Replace("\r\n", "\n");
        var start = text.IndexOf(heading, StringComparison.Ordinal);
        if (start < 0) Missing(heading);
        var end = text.IndexOf("\n## ", start, StringComparison.Ordinal);
        return end < 0 ? text[start..] : text[start..end];
    }

    static string OneLine(string text) => Regex.Replace(text, @"\s+", " ");
}

using System.Text.Json.Nodes;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape140;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.0.2 (spec: .modkit/specs/core-1.0.2/SPEC.md). They name what 1.0.2 adds:
//   core/LivingLegends.csproj                     Version 1.0.2 (or 1.0.2-<pre>), still Kiln.Sdk/0.2.0-dev.33.4
//   one Ui.Menus.Add entry, "Living Legends", that opens the page (MenuPage.Open); no floating "Living Legends" screen
//   LivingLegends.MenuPage.F8Does(bool pageShowing)  OpenPage / ClosePage; the F8 binding has WhileCapturing = true
//   LivingLegends.Api.Legends.Contract ("1.0"), Has(name), Supports(contract), Supports(contract, modId)
//   LivingLegends.Api.ContractCheck(string coreContract)  Supports(needs, modId) / Notices
//   LivingLegends.Api.WhatsNewBook(PlayerCounters)   ShouldShow(playerKey, coreVersion, switchOn) / MarkSeen / Forget
//   LivingLegends.WhatsNewNotes                      Version, Lines
//   LivingLegends.LegendsConfig.WhatsNew             [Synced] bool, default false
//   commands "legends contract", "legends contract needs", "legends whatsnew show", "legends whatsnew reset"
//   integration\: module-manifest.schema.json, api-surface.json, CONTRACT.md, module-template.md, and the tool
//   integration\tool\LegendsTool.csproj: LivingLegends.Integration.Program.Run(args, output), ApiSurface.Generate()
public class Core102Tests
{
    const string Manifest = "legends.module.json";

    [Fact]
    public void CoreIs102OnKiln33_4()
    {
        var project = ReadModFile("core", "LivingLegends.csproj");
        // Kiln.Sdk 0.2.0-dev.33.4 until core 1.3.0-test.4 (core-1.3-fix3 moved it to 33.34): any 0.2.0-dev.33 SDK.
        Assert.Matches(new System.Text.RegularExpressions.Regex("Sdk=\"Kiln\\.Sdk/0\\.2\\.0-dev\\.33\\.(4|34)\""), project);
        CoreIsAtLeast("1.3.0");
    }

    [Fact]
    public void FloatingWindowIsGoneAndMenuEntryOpensThePage()
    {
        // The floating Options window was a Ui.Screen called "Living Legends" (Q1, 1.0.1 rule 4).
        var floating = CoreSources().Where(s => s.Text.Contains("Ui.Screen(\"Living Legends\"", StringComparison.Ordinal))
            .Select(s => s.Name).ToList();
        Assert.Empty(floating); // files that still make the floating window

        // One game-menu entry: Kiln shows it as the gold button on the Mods list too, and it opens the page (Q1).
        var entry = Assert.Single(StatementsStartingWith("Ui.Menus.Add("));
        Assert.Contains("\"Living Legends\"", entry);
        Assert.Contains("MenuPage.Open", entry);
    }

    [Fact]
    public void F8OpensAndClosesThePage()
    {
        var f8 = Method(TypeNamed("LivingLegends.MenuPage"), "F8Does", typeof(bool));
        Assert.Equal("OpenPage", f8.Invoke(null, [false])?.ToString());
        Assert.Equal("ClosePage", f8.Invoke(null, [true])?.ToString()); // F8 again closes the menu (Q2)
        // F8 must fire while Kiln's menu has the keyboard, or the second press never reaches core.
        Assert.Contains(CoreSources(), s => s.Text.Contains("WhileCapturing = true", StringComparison.Ordinal));
    }

    [Fact]
    public void WelcomeResetOpensItForTheHost()
    {
        var reset = DescriptionOf(Command("legends welcome reset"));
        Assert.Contains("opens", reset, StringComparison.OrdinalIgnoreCase); // at once, for the host or solo player (Q3)
        Assert.Contains("next join", reset, StringComparison.OrdinalIgnoreCase); // a joined player named in it
    }

    [Fact]
    public void ContractIsOnePointZero()
    {
        ContractIsAtLeast("1.5");
        var has = Method(typeof(Legends), "Has", typeof(string));
        Assert.Equal(true, has.Invoke(null, ["items"])); // the item pipeline came with core 1.1.0
        Assert.Equal(false, has.Invoke(null, ["no-such-capability"]));
        var supports = Method(typeof(Legends), "Supports", typeof(string));
        Method(typeof(Legends), "Supports", typeof(string), typeof(string));
        Assert.Equal(true, supports.Invoke(null, ["1.0"]));
    }

    [Fact]
    public void TooNewContractStaysOffWithOneNotice()
    {
        var check = MakeWith(TypeNamed("LivingLegends.Api.ContractCheck"), "1.0");
        Assert.Equal(true, Call(check, "Supports", "1.0", "living-a"));
        Assert.Equal(false, Call(check, "Supports", "1.1", "living-b"));
        Assert.Equal(false, Call(check, "Supports", "1.1", "living-b")); // asked twice, told once
        Assert.Equal(false, Call(check, "Supports", "2.0", "living-c"));
        Assert.Equal(false, Call(check, "Supports", "one", "living-d"));
        var notices = ((IEnumerable<string>)Member(check, "Notices")!).ToList();
        Assert.Single(notices, n => n == "living-b needs Living Legends contract 1.1; this core has 1.0, so it stays off.");
        Assert.DoesNotContain(notices, n => n.StartsWith("living-a ", StringComparison.Ordinal));

        var newer = MakeWith(TypeNamed("LivingLegends.Api.ContractCheck"), "1.1");
        Assert.Equal(true, Call(newer, "Supports", "1.0", "living-a")); // an older minor still works
    }

    [Fact]
    public void ContractCommandsExist()
    {
        var contract = CommandNamed("legends contract");
        Assert.NotNull(contract);
        Assert.NotEqual("Admin", PermissionOf(contract)); // anyone may read it (Q11)
        Assert.Equal("Admin", PermissionOf(Command("legends contract needs")));
        Assert.Null(CommandNamed("legends brief")); // no brief in the game (Q11)
    }

    [Fact]
    public void ManifestSchemaHasTheAgreedFields()
    {
        var schema = JsonNode.Parse(ReadModFile("integration", "module-manifest.schema.json"))!.AsObject();
        var fields = schema["properties"]!.AsObject().Select(p => p.Key).Order().ToList();
        Assert.Equal(new[] { "comesAfter", "contract", "displayName", "moduleId", "provides", "settings", "shares", "version", "welcomeSteps" }, fields);
        Assert.Equal(false, schema["additionalProperties"]?.GetValue<bool>()); // no hooks, events or welcomeOrder (Q6)
        var required = schema["required"]!.AsArray().Select(r => r!.GetValue<string>()).Order().ToList();
        Assert.Equal(fields.Where(f => f is not ("provides" or "shares")), required); // a mod may leave provides out (core-1.3-provides)
        Assert.StartsWith("^living-", schema["properties"]!["moduleId"]!["pattern"]!.GetValue<string>());
    }

    [Fact]
    public void ValidatorPassesAGoodModule()
    {
        var (code, output) = RunTool("validate", SampleMod(GoodManifest()));
        Assert.Equal(0, code);
        Assert.DoesNotContain(Lines(output), l => l.Contains(": expected ", StringComparison.Ordinal));

        // A mod that keeps its Kiln id in kiln.mod.json instead of a .csproj.
        var folder = Path.Combine(Path.GetTempPath(), "legends-tests", Guid.NewGuid().ToString("n"));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "kiln.mod.json"),
            "{ \"id\": \"living-test\", \"version\": \"1.0.0\", \"dependencies\": { \"living-legends\": \">=1.0.2\" } }");
        File.WriteAllText(Path.Combine(folder, Manifest), GoodManifest().ToJsonString());
        Assert.Equal(0, RunTool("validate", folder).Code);
    }

    [Fact]
    public void ValidatorNamesTheFieldAndTheFormat()
    {
        var manifest = GoodManifest();
        manifest["moduleId"] = "Larder";
        manifest.Remove("displayName");
        manifest["version"] = "one";
        manifest["hooks"] = new JsonArray();
        var (code, output) = RunTool("validate", SampleMod(manifest, kilnId: "Larder"));
        Assert.Equal(1, code);
        Assert.Contains(FailuresFor(output, Manifest, "moduleId"), l => l.EndsWith(", found Larder", StringComparison.Ordinal));
        Assert.Contains(FailuresFor(output, Manifest, "displayName"), l => l.EndsWith(", found nothing", StringComparison.Ordinal));
        Assert.Contains(FailuresFor(output, Manifest, "version"), l => l.EndsWith(", found one", StringComparison.Ordinal));
        Assert.NotEmpty(FailuresFor(output, Manifest, "hooks")); // contract 1.0 has no hooks (Q6)
    }

    [Fact]
    public void ValidatorFindsDuplicateIds()
    {
        var manifest = GoodManifest();
        manifest["welcomeSteps"] = new JsonArray(
            new JsonObject { ["id"] = "intro", ["text"] = "One." },
            new JsonObject { ["id"] = "intro", ["text"] = "Two." });
        manifest["settings"] = new JsonObject { ["title"] = "Living Test", ["switches"] = new JsonArray("foods", "foods") };
        var (code, output) = RunTool("validate", SampleMod(manifest));
        Assert.Equal(1, code);
        Assert.Contains(FailuresFor(output, Manifest, "welcomeSteps[1].id"), l => l.EndsWith(", found intro", StringComparison.Ordinal));
        Assert.Contains(FailuresFor(output, Manifest, "settings.switches[1]"), l => l.EndsWith(", found foods", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorChecksKilnIdAndDependency()
    {
        var (code, output) = RunTool("validate", SampleMod(GoodManifest(), kilnId: "living-other", dependsOnLegends: false));
        Assert.Equal(1, code);
        Assert.Contains(FailuresFor(output, Manifest, "moduleId"),
            l => l.Contains("living-other", StringComparison.Ordinal) && l.EndsWith(", found living-test", StringComparison.Ordinal));
        Assert.Contains(FailuresFor(output, "LivingTest.csproj", "dependencies"), l => l.Contains("living-legends", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorRefusesANewerContract()
    {
        var manifest = GoodManifest();
        manifest["contract"] = NextContract();
        var (code, output) = RunTool("validate", SampleMod(manifest));
        Assert.Equal(1, code);
        Assert.Contains(FailuresFor(output, Manifest, "contract"), l => l.EndsWith($", found {NextContract()}", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidatorChecksComesAfter()
    {
        foreach (var bad in new[] { "living-test", "larder" })
        {
            var manifest = GoodManifest();
            manifest["comesAfter"] = bad;
            var (code, output) = RunTool("validate", SampleMod(manifest));
            Assert.Equal(1, code);
            Assert.Contains(FailuresFor(output, Manifest, "comesAfter"), l => l.EndsWith($", found {bad}", StringComparison.Ordinal));
        }
        var good = GoodManifest();
        good["comesAfter"] = "living-larder";
        Assert.Equal(0, RunTool("validate", SampleMod(good)).Code);
    }

    [Fact]
    public void BriefIsWrittenToDistAndPrinted()
    {
        var (code, output) = RunTool("brief", SampleMod(GoodManifest()));
        Assert.Equal(0, code);
        var path = Path.Combine(ModFolder(), "dist", "module-integration-brief.md");
        Assert.True(File.Exists(path), $"no brief at {path}");
        var brief = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal($"Living Legends integration contract {ContractText()} (core {NumericVersion(VersionOfCore())})", brief.Split('\n')[0]);
        Assert.Contains("living-test", brief); // ModuleId filled in
        Assert.Contains("Living Test", brief); // DisplayName filled in
        foreach (var part in new[] { "CONTRACT.md", "module-manifest.schema.json", "module-template.md" })
            Assert.Contains(ReadModFile("integration", part).Replace("\r\n", "\n").Trim(), brief);
        Assert.Contains("PASS", brief); // the load checklist
        Assert.Equal(brief.Trim(), output.Replace("\r\n", "\n").Trim()); // printed as written, to paste
        Assert.Contains(ReadModFile(".gitignore").Replace("\r\n", "\n").Split('\n'), l => l.Trim() is "dist/" or "/dist/");
    }

    [Fact]
    public void ApiSurfaceMatchesTheBuiltCore()
    {
        var committed = ReadModFile("integration", "api-surface.json").Replace("\r\n", "\n").Trim();
        var generate = ToolType("LivingLegends.Integration.ApiSurface").GetMethod("Generate", Type.EmptyTypes);
        if (generate is null) Missing("ApiSurface.Generate() returning api-surface.json's text");
        var made = ((string)generate.Invoke(null, null)!).Replace("\r\n", "\n").Trim();
        Assert.Equal(made, committed); // run the tool's brief to regenerate integration\api-surface.json
        var surface = JsonNode.Parse(committed)!;
        VersionIsAtLeast(surface["contract"]!.GetValue<string>(), "1.5", "api-surface.json");
        Assert.Contains("Supports", committed);
    }

    [Fact]
    public void WhatsNewShowsOncePerVersion()
    {
        var counters = Make(TypeNamed("LivingLegends.Api.PlayerCounters"));
        var welcome = MakeWith(TypeNamed("LivingLegends.Api.WelcomeBook"), counters);
        var news = MakeWith(TypeNamed("LivingLegends.Api.WhatsNewBook"), counters);
        const string me = "character:2", other = "character:3";

        Assert.Equal(false, Call(news, "ShouldShow", me, "1.0.2", true)); // the welcome comes first
        Call(welcome, "MarkSeen", me);
        var before = ((IEnumerable<string>)Member(counters, "Ids")!).ToList();
        Assert.Equal(true, Call(news, "ShouldShow", me, "1.0.2", true));
        Assert.Equal(before, ((IEnumerable<string>)Member(counters, "Ids")!).ToList()); // asking writes nothing
        Assert.Equal(false, Call(news, "ShouldShow", me, "1.0.2", false)); // switch off

        Call(news, "MarkSeen", me, "1.0.2-rc.1");
        Assert.Equal(false, Call(news, "ShouldShow", me, "1.0.2", true)); // once per version, test builds included
        Assert.Equal(true, Call(news, "ShouldShow", me, "1.0.3", true)); // core changed again
        Call(welcome, "MarkSeen", other);
        Assert.Equal(true, Call(news, "ShouldShow", other, "1.0.2", true)); // per player
        Call(news, "Forget", me);
        Assert.Equal(true, Call(news, "ShouldShow", me, "1.0.2", true));
    }

    [Fact]
    public void WhatsNewNotesAreForThisVersion()
    {
        var notes = TypeNamed("LivingLegends.WhatsNewNotes");
        Assert.Equal(NumericVersion(VersionOfCore()), StaticValue(notes, "Version"));
        var lines = ((IEnumerable<string>)StaticValue(notes, "Lines")!).ToList();
        Assert.NotEmpty(lines);
        Assert.Contains(lines, l => l.Contains("F8", StringComparison.Ordinal));
    }

    [Fact]
    public void WhatsNewSwitchStartsOff()
    {
        var property = typeof(LegendsConfig).GetProperty("WhatsNew");
        if (property is null) Missing("LegendsConfig.WhatsNew");
        Assert.Equal(typeof(bool), property.PropertyType);
        Assert.Equal(false, property.GetValue(new LegendsConfig())); // off on an existing world's settings file
        Assert.Contains(property.CustomAttributes, a => a.AttributeType.FullName == "Kiln.SyncedAttribute");
    }

    [Fact]
    public void WhatsNewTestCommandsExist()
    {
        var missing = new[] { "legends whatsnew show", "legends whatsnew reset" }.Where(c => CommandNamed(c) is null).ToList();
        Assert.Empty(missing);
        foreach (var admin in new[] { "legends whatsnew show", "legends whatsnew reset" })
            Assert.Equal("Admin", PermissionOf(CommandNamed(admin)!));
    }
}

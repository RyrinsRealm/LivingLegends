using System.Reflection;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.1.0-test.2 (spec: .modkit/specs/core-1.1-fix/SPEC.md). The stand-in items-test
// registers in OnLoad when a PC-local test switch is on, so a joined game has it in its registry like a real add-on's
// items. The members it needs don't exist until the build adds them, so they are reached by name:
//   LegendsConfig.TestItems                                   bool, not [Synced]
//   LivingLegendsMod.TestItemsSwitch(bool on, string text)    static, not public, (bool On, string Answer)
//   LivingLegendsMod.RegisterStandIn(ItemPipeline items)      static, not public, IReadOnlyList<string>
public class Core110FixTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static readonly Guid BundleGuid = Guid.Parse("ad681d13-7800-448f-83a7-a722c8878807");
    static readonly Guid BundleRecipeGuid = Guid.Parse("396fd2f9-cfe0-4e61-8650-fcb5cac3286a");

    const string On = "items: test switch on; the stand-in items-test registers at the next start of this game or server";
    const string Off = "items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)";

    static (bool On, string Answer) Switch(bool on, string text)
    {
        var method = typeof(LivingLegendsMod).GetMethod("TestItemsSwitch", Any, null, [typeof(bool), typeof(string)], null);
        if (method is null) Missing("static LivingLegendsMod.TestItemsSwitch(bool on, string text)");
        var answer = method.Invoke(null, [on, text])!;
        return ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!);
    }

    static uint Fnv(Guid guid)
    {
        var hash = 2166136261u;
        foreach (var b in guid.ToByteArray()) hash = (hash ^ b) * 16777619u;
        return hash;
    }

    // The source of a member from its first line (an attribute or a signature) to its closing brace.
    static string BodyFrom(string text, string start)
    {
        var at = text.IndexOf(start, StringComparison.Ordinal);
        if (at < 0) Missing($"\"{start}\" in core's sources");
        var open = text.IndexOf('{', at);
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '{') depth++;
            else if (text[i] == '}' && --depth == 0) return text[at..(i + 1)];
        }
        Missing($"the closing brace after \"{start}\"");
        return "";
    }

    static string SourceWith(string start)
    {
        var file = CoreSources().FirstOrDefault(f => f.Text.Contains(start, StringComparison.Ordinal));
        if (file.Text is null) Missing($"\"{start}\" in core's sources");
        return BodyFrom(file.Text, start);
    }

    [Fact]
    public void TestSwitchIsSavedPerPc()
    {
        var property = typeof(LegendsConfig).GetProperty("TestItems", Any);
        if (property is null) Missing("LegendsConfig.TestItems");
        Assert.Equal(typeof(bool), property.PropertyType);
        Assert.False((bool)property.GetValue(new LegendsConfig())!);
        Assert.DoesNotContain(property.GetCustomAttributes(), a => a.GetType().Name == "SyncedAttribute");
        Assert.Contains(property.GetCustomAttributes(), a => a.GetType().Name == "CommentAttribute");
    }

    [Fact]
    public void TestSwitchAnswers()
    {
        Assert.Equal((true, On), Switch(false, "on"));
        Assert.Equal((true, On), Switch(false, "  ON "));
        Assert.Equal((true, "items: test switch already on"), Switch(true, "on"));
        Assert.Equal((false, Off), Switch(true, "off"));
        Assert.Equal((false, "items: test switch already off"), Switch(false, "off"));
        Assert.Equal((false, "legends test items on|off"), Switch(false, "maybe"));
        Assert.Equal((true, "legends test items on|off"), Switch(true, ""));
    }

    [Fact]
    public void TestCommandRegistersNothing()
    {
        var command = Command("legends test items");
        Assert.Equal("Admin", PermissionOf(command));
        Assert.Contains("on|off", DescriptionOf(command));
        Assert.Contains("next start", DescriptionOf(command));

        // A joined game runs no world, and the switch must still be set there.
        var body = SourceWith("[Command(\"legends test items\"");
        Assert.Contains("TestItemsSwitch(", body);
        Assert.Contains("Save()", body);
        Assert.Contains("LastWriteError", body);
        Assert.DoesNotContain("Register", body);
        Assert.DoesNotContain("Idle", body);
        Assert.DoesNotContain("Started", body);
        Assert.DoesNotContain("Ready", body);
        Assert.DoesNotContain(CoreSources(), f => f.Text.Contains("AddItemsStandIn", StringComparison.Ordinal));
    }

    [Fact]
    public void StandInRegistersAtLoad()
    {
        var method = typeof(LivingLegendsMod).GetMethod("RegisterStandIn", Any, null, [typeof(ItemPipeline)], null);
        if (method is null) Missing("static LivingLegendsMod.RegisterStandIn(ItemPipeline items)");

        var items = new List<ItemDefinition>();
        var recipes = new List<RecipeDefinition>();
        var pipeline = new ItemPipeline(
            item => { items.Add(item); return Fnv(item.Guid); },
            recipe => { recipes.Add(recipe); return Fnv(recipe.Guid); },
            (_, _) => 0xbed00001u);

        var messages = ((IEnumerable<string>)method.Invoke(null, [pipeline])!).ToList();
        Assert.Equal(3, messages.Count);
        Assert.Equal($"items: items-test:LegendsTest_Bundle registered 0x{Fnv(BundleGuid):x8}", messages[0]);
        Assert.Equal($"items: items-test:LegendsTest_Bundle_Recipe registered 0x{Fnv(BundleRecipeGuid):x8}", messages[1]);
        Assert.StartsWith("items: items-test:LegendsTest_Copy refused:", messages[2]);
        Assert.Contains(BundleGuid.ToString(), messages[2]);

        var bundle = Assert.Single(items);
        Assert.Equal(BundleGuid, bundle.Guid);
        Assert.Equal("LegendsTest_Bundle", bundle.Name);
        Assert.Equal("Material_T1_Twigs", bundle.BaseOn);
        Assert.Equal("Test Bundle", bundle.DisplayName);
        var recipe = Assert.Single(recipes);
        Assert.Equal(BundleRecipeGuid, recipe.Guid);
        Assert.Equal("hand", recipe.Station);
    }

    [Fact]
    public void OnLoadRegistersStandInWhenOn()
    {
        var onLoad = SourceWith("public override void OnLoad()");
        var connect = onLoad.IndexOf("ConnectItems();", StringComparison.Ordinal);
        if (connect < 0) Missing("ConnectItems(); in OnLoad");
        var standIn = onLoad.IndexOf("RegisterStandIn(Legends.Items)", StringComparison.Ordinal);
        if (standIn < connect) Missing("RegisterStandIn(Legends.Items) in OnLoad, after ConnectItems();");
        Assert.Contains("TestItems", onLoad[connect..]);

        var all = string.Join("\n", CoreSources().Select(f => f.Text));
        Assert.Contains("items: stand-in items-test registered at load (test switch on)", all);
    }

    [Fact]
    public void DocsWarnAboutChestsAndPlacedThings()
    {
        var changelog = ReadModFile("CHANGELOG.md");
        var start = changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal);
        if (start < 0) Missing("## [Unreleased] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        var unreleased = end < 0 ? changelog[start..] : changelog[start..end];
        Assert.DoesNotContain("never lost", unreleased);
        Assert.Contains("[Missing: ...]", unreleased);
        Assert.Contains("chests", unreleased);
        Assert.Contains("placed", unreleased);
        Assert.Contains("Kiln", unreleased);

        var readme = ReadModFile("core", "package", "README.md");
        Assert.DoesNotContain("so your stacks are kept", readme);
        Assert.Contains("chests", readme);
        Assert.Contains("placed", readme);

        foreach (var parts in new[] { new[] { "integration", "CONTRACT.md" }, new[] { "dist", "module-integration-brief.md" } })
        {
            var text = ReadModFile(parts);
            Assert.DoesNotContain("never go missing", text);
            Assert.Contains("chests", text);
            Assert.Contains("placed", text);
        }

        var template = ReadModFile("integration", "module-template.md");
        Assert.Contains("chests", template);
        Assert.Contains("placed", template);
    }

    [Fact]
    public void WhatsNewKeepsItsTextButDropsTheStacksPromise()
    {
        var lines = ((IEnumerable<string>)StaticValue(typeof(WhatsNewNotes), "Lines")!).ToList();
        var notes = string.Join("\n", lines);
        Assert.DoesNotContain("so your stacks are kept", notes);
        // Only the false promise goes; the rest of the 1.1.0 notes stay.
        Assert.Contains(lines, l => l.StartsWith("Living mods can now bring their own items and recipes through Living Legends.", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.StartsWith("Take a mod out and its stacks wait as [Missing: ...] until you put it back.", StringComparison.Ordinal));
        Assert.Contains("chests", notes);
    }

    [Fact]
    public void KilnCommandsDescribeTestSwitch()
    {
        var path = Path.GetFullPath(Path.Combine(ModFolder(), "..", "_toolchain", "KILN-COMMANDS.md"));
        if (!File.Exists(path)) Missing(path);
        var row = File.ReadAllLines(path).FirstOrDefault(l => l.StartsWith("| `legends test items", StringComparison.Ordinal));
        if (row is null) Missing("the `legends test items` row in KILN-COMMANDS.md");
        Assert.Contains("next start", row);
        Assert.Contains("testItems", row);
        Assert.DoesNotContain("in memory", row);
    }

    [Fact]
    public void PlayerGuideCovers110()
    {
        var readme = ReadModFile("core", "package", "README.md");
        var start = readme.IndexOf("\n## Player guide", StringComparison.Ordinal);
        if (start < 0) Missing("## Player guide in core/package/README.md");
        var end = readme.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
        var guide = end < 0 ? readme[start..] : readme[start..end];

        Assert.Contains(guide.Split('\n'), l => l.StartsWith("#", StringComparison.Ordinal) && l.Contains("1.1.0", StringComparison.Ordinal));
        Assert.Contains("[Missing: ...]", guide);
        Assert.Contains("chests", guide);
        Assert.Contains("placed", guide);
        Assert.Contains("Insert menu", guide);
        Assert.Contains("legends items", guide);
        foreach (var codeTerm in new[] { "Legends.", "ItemSpec", "RecipeSpec", "BedSpec", "GUID", "api-surface" })
            Assert.DoesNotContain(codeTerm, guide);

        var page = readme.Split('\n').FirstOrDefault(l => l.Contains("Living Legends page", StringComparison.Ordinal));
        if (page is null) Missing("the README's line about the Living Legends page");
        Assert.Contains("Insert menu", page);
    }

    [Fact]
    public void ReleaseZipIsPascalCase()
    {
        var project = ReadModFile("core", "LivingLegends.csproj");
        Assert.Contains("AfterTargets=\"KilnPack\"", project);
        Assert.Contains("$(_KilnReleaseFile)", project);
        Assert.Contains("LivingLegends-$(KilnResolvedModVersion).zip", project);
        Assert.Contains("LivingLegends-<version>.zip", project);
        Assert.DoesNotContain("living-legends-<version>.zip", project);
        Assert.Contains("<KilnModId>living-legends</KilnModId>", project);

        var contributing = ReadModFile("CONTRIBUTING.md");
        Assert.Contains("LivingLegends-<version>.zip", contributing);
        Assert.DoesNotContain("living-legends-<version>.zip", contributing);
    }

    [Fact]
    public void ApiSurfaceUnchanged()
    {
        var surface = ReadModFile("integration", "api-surface.json");
        foreach (var name in new[] { "TestItems", "TestItemsSwitch", "RegisterStandIn" })
            Assert.DoesNotContain(name, surface);

        var members = typeof(LivingLegendsMod).GetMethods(Any).Where(m => m.Name is "TestItemsSwitch" or "RegisterStandIn").ToList();
        if (members.Count < 2) Missing("LivingLegendsMod.TestItemsSwitch and LivingLegendsMod.RegisterStandIn");
        Assert.DoesNotContain(members, m => m.IsPublic);
    }

    [Fact]
    public void VersionIsTest2()
    {
        Assert.Equal("1.1.0-test.2", VersionOfCore());
        Assert.Equal("1.3", StaticValue(typeof(Legends), "Contract"));
    }
}

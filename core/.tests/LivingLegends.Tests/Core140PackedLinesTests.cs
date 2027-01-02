using System.Text;
using System.Text.RegularExpressions;
using Xunit;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShape140;
using static LivingLegends.Tests.CoreShape140Packed;

namespace LivingLegends.Tests;

// Core 1.4.0-test.2, story files read through Kiln (spec: .modkit/specs/core-1.4-packed-lines/SPEC.md). A mod installed as
// a .kiln has no folder on disk, so its lines were never found.
public class Core140PackedLinesTests
{
    const string Core = "living-legends";

    static string OneLine(string text) => Regex.Replace(text, @"\s+", " ");

    [Fact]
    public void StoryFilesLoadThroughAModsFiles()
    {
        var story = File.ReadAllBytes(Path.Combine(ModFolder(), "proof", "LegendsItemsProof", "legends", "proof-story.json"));
        var chapters = LoadFrom(Source(Core), Source("legends-items-proof", ("legends/proof-story.json", story)));

        Assert.Equal(["legends-items-proof/proof-story.json (1 villagers)"], chapters.Loaded);
        Assert.Empty(chapters.Problems);
        Assert.Contains(chapters.Villagers["carpenter01"].When, w => w.If == "side:light" && w.Greetings.Contains("Proof: light greeting."));
    }

    [Fact]
    public void OnlyJsonDirectlyInLegendsIsRead()
    {
        var read = new List<string>();
        string[] paths = ["legends/b.json", "legends/drafts/c.json", "legends/a.json", "legends/notes.txt", "legends/Z.JSON"];
        var chapters = LoadFrom(Source("living-test", () => paths, path =>
        {
            read.Add(path);
            return Chapter(path);
        }));

        // Ordinal: capitals sort before small letters.
        Assert.Equal(["legends/Z.JSON", "legends/a.json", "legends/b.json"], read);
        Assert.Equal(read, CadesGreetings(chapters));
        Assert.Equal(["living-test/Z.JSON (1 villagers)", "living-test/a.json (1 villagers)", "living-test/b.json (1 villagers)"], chapters.Loaded);
    }

    [Fact]
    public void FilesWithAByteOrderMarkStillLoad()
    {
        var text = Encoding.UTF8.GetString(Chapter("Grüß dich."));
        byte[] Marked(Encoding encoding) => [.. encoding.GetPreamble(), .. encoding.GetBytes(text)];
        var chapters = LoadFrom(Source("living-test",
            ("legends/1-plain.json", Encoding.UTF8.GetBytes(text)),
            ("legends/2-utf8.json", Marked(new UTF8Encoding(true))),
            ("legends/3-utf16.json", Marked(Encoding.Unicode))));

        Assert.Empty(chapters.Problems);
        Assert.Equal(Enumerable.Repeat("Grüß dich.", 3), CadesGreetings(chapters));
    }

    [Fact]
    public void ModsAreReadInLoadOrder()
    {
        // Kiln hands the dependents over by id; b-mod is one that isn't loaded.
        object[] sources =
        [
            Source(Core, ("legends/core.json", Chapter("core"))),
            Source("a-mod", ("legends/a.json", Chapter("a"))),
            Source("b-mod", ("legends/b.json", Chapter("b"))),
            Source("z-mod", ("legends/z.json", Chapter("z"))),
        ];
        var ordered = InLoadOrder(["some-library", Core, "z-mod", "a-mod"], sources);

        Assert.Equal([Core, "z-mod", "a-mod"], ordered.Select(IdOf));
        Assert.Equal(["core", "z", "a"], CadesGreetings(LoadFrom(ordered)));
    }

    [Fact]
    public void WhatCantBeReadIsNamedAndTheRestLoads()
    {
        static IEnumerable<string> BreaksHalfway()
        {
            yield return "legends/a.json";
            throw new InvalidOperationException("the package was replaced");
        }
        var chapters = LoadFrom(
            Source("no-list", () => throw new IOException("the package is damaged"), _ => []),
            Source("half-list", BreaksHalfway, _ => Chapter("half")),
            Source("one-bad", () => ["legends/a.json", "legends/b.json", "legends/c.json"], path => path switch
            {
                "legends/a.json" => throw new InvalidOperationException("this version was replaced"),
                "legends/b.json" => Encoding.UTF8.GetBytes("{ \"format\": 2 }"),
                _ => Chapter("still here"),
            }),
            Source("last", ("legends/last.json", Chapter("last"))));

        Assert.Equal(
        [
            "no-list/legends: the package is damaged",
            "half-list/legends: the package was replaced",
            "one-bad/a.json: this version was replaced",
            "one-bad/b.json: unsupported legends format 2",
        ], chapters.Problems);
        Assert.Equal(["one-bad/c.json (1 villagers)", "last/last.json (1 villagers)"], chapters.Loaded);
        Assert.Equal(["still here", "last"], CadesGreetings(chapters));
    }

    [Fact]
    public void CoreAsksKilnForTheFiles()
    {
        var sources = CoreSources();
        Assert.Contains(sources, s => Regex.IsMatch(s.Text, @"\b[Cc]ontext\.Dependents\b"));
        Assert.Contains(sources, s => Regex.IsMatch(s.Text, @"\b[Cc]ontext\.Files\b"));
        // A mod's Directory is the .kiln file's own path when it's packed.
        Assert.Empty(sources.Where(s => Regex.IsMatch(s.Text, @"\.Directory\b|\bZip(File|Archive)\b")).Select(s => s.Name));

        CoreSdkIsAtLeast(45);
        Assert.DoesNotContain("beta", CoreSdk());
    }

    [Fact]
    public void DocsNameTheNewKilnFloor()
    {
        var readme = OneLine(ReadModFile("core", "package", "README.md"));
        Assert.Contains("Kiln 0.2.0-dev.33.45 or newer", readme);
        Assert.DoesNotContain("0.2.0-dev.33.34", readme);
        Assert.Contains("Core 1.4.0 needs Kiln 0.2.0-dev.33.45 or newer on every PC and server", OneLine(ReadModFile("integration", "CONTRACT.md")));

        var format = OneLine(ReadModFile("docs", "legends-format.md"));
        foreach (var text in new[] { ".kiln", "required dependency", "subfolder" }) Assert.Contains(text, format);

        var entry = OneLine(ChangelogFor140());
        foreach (var text in new[] { "### Fixed", "installed as a .kiln", "Kiln 0.2.0-dev.33.45 or newer" }) Assert.Contains(text, entry);

        var status = KilnCommands().Split('\n').Single(l => l.StartsWith("| `legends status` |", StringComparison.Ordinal));
        Assert.Contains("couldn't be read", status);

        CoreIsAtLeastTest("1.4.0", 2);
    }
}

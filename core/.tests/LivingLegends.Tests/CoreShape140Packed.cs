using System.Collections;
using System.Text;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape140;

namespace LivingLegends.Tests;

// What the story-file tests need (spec: .modkit/specs/core-1.4-packed-lines/SPEC.md). ChapterSource is reached by name,
// so until the build makes it a test reads "missing: <what>", never a crash or a compile error.
static class CoreShape140Packed
{
    static Type SourceType => TypeNamed("LivingLegends.ChapterSource");

    // ChapterSource(Id, List, Read): List answers as Kiln's ModFiles.Enumerate("legends") does, with paths from the mod's root.
    public static object Source(string id, Func<IEnumerable<string>> list, Func<string, byte[]> read)
    {
        var type = SourceType;
        var ctor = type.GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
            null, [typeof(string), typeof(Func<IEnumerable<string>>), typeof(Func<string, byte[]>)], null);
        if (ctor is null) Missing("ChapterSource(string Id, Func<IEnumerable<string>> List, Func<string, byte[]> Read)");
        return ctor.Invoke([id, list, read]);
    }

    public static object Source(string id, params (string Path, byte[] Bytes)[] files) =>
        Source(id, () => files.Select(f => f.Path), path => files.Single(f => f.Path == path).Bytes);

    public static Chapters LoadFrom(params object[] sources) =>
        (Chapters)RunStatic(typeof(Chapters), "Load", [SourcesType], ListOfType(SourceType, sources))!;

    public static object[] InLoadOrder(string[] loaded, params object[] sources)
    {
        var ordered = RunStatic(SourceType, "InLoadOrder", [typeof(IEnumerable<string>), SourcesType], loaded, ListOfType(SourceType, sources)) as IEnumerable;
        if (ordered is null) Missing("ChapterSource.InLoadOrder returning IEnumerable<ChapterSource>");
        return ordered.Cast<object>().ToArray();
    }

    public static string IdOf(object source) => (string)Member(source, "Id")!;

    static Type SourcesType => typeof(IEnumerable<>).MakeGenericType(SourceType);

    public static byte[] Chapter(string greeting) =>
        Encoding.UTF8.GetBytes($$"""{ "format": 1, "villagers": { "carpenter01": { "greetings": ["{{greeting}}"] } } }""");

    public static IReadOnlyList<string> CadesGreetings(Chapters chapters) =>
        chapters.Villagers.TryGetValue("carpenter01", out var cade) ? cade.Greetings : [];

    // The changelog entry for 1.4.0: [Unreleased] until the release names it.
    public static string ChangelogFor140()
    {
        var changelog = ReadModFile("CHANGELOG.md").Replace("\r\n", "\n");
        var start = changelog.IndexOf("## [1.4.0]", StringComparison.Ordinal);
        if (start < 0) start = changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal);
        if (start < 0) Missing("## [Unreleased] (or [1.4.0]) in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        return end < 0 ? changelog[start..] : changelog[start..end];
    }
}

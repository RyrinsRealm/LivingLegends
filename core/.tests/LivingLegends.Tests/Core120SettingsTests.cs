using System.Reflection;
using System.Text.Json.Nodes;
using Kiln;
using Kiln.TestKit;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.2.0-test.2, the Settings screen cleanup (spec:
// .modkit/specs/core-1.2-settings-cleanup/SPEC.md). Kiln draws its Settings > Living Legends form from the entries of
// core's two config files, so most tests load core into Kiln.TestKit's harness and read those entries as Kiln's own
// config code makes them. What the build adds is reached by name, and anything missing fails as "missing: <what>":
//   LivingLegends.SharedStep                                    public enum Gentle, Normal, Harsh
//   LegendsWorldConfig: a SharedStep property with [ConfigKey("intensity")], [Synced]; Intensity and PcValueCopied [ConfigIgnore]
//   LegendsConfig: Intensity and TestItems [ConfigIgnore]
//   LivingLegends.TestSwitches                                  static Load(string directory), bool TestItems, Save(), string? LastWriteError
//   IntensityLinks.SharedEdited(Intensity before, ConfigChangeSource source)        bool, not public
//   LivingLegendsMod.ScreenChangeLines(IReadOnlyList<string>, ConfigChangeSource, bool lines, bool whatsNew)   static, not public
public class Core120SettingsTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    const string MainId = "living-legends";
    const string WorldId = "living-legends-world";
    const string IntensityText = "How hard the Living mods push in this world when set to Linked: Gentle, Normal or Harsh.";
    const string LinesText = "Villagers greet you, chat now and then and say goodbye, with lines from the Living Legends chapters.";
    const string WhatsNewText = "After a Living Legends update, each player sees a short What's new window once.";
    const string StandInLine = "items: stand-in items-test registered at load (test switch on)";

    // ---- The harness: core loaded as the game loads it, with files from an older core put in place first

    sealed class LoadedCore : IDisposable
    {
        public required KilnHarness Kiln { get; init; }
        public required ModHandle Mod { get; init; }
        public string MainFile => Path.Combine(Kiln.ConfigDirectory, MainId + ".json");
        public string WorldFile => Path.Combine(Kiln.World.Directory, "config", WorldId + ".json");

        public ConfigFile File(string id)
        {
            var file = Kiln.As(Mod, () => Config.Find(id));
            if (file is null) Missing($"Kiln config {id} (core's Config.Register / RegisterWorld)");
            return file;
        }

        public IReadOnlyList<string> Paths(string id) => File(id).Entries.Select(e => e.Path).ToList();

        public ConfigEntry Entry(string id, string path)
        {
            var entry = File(id).Entries.FirstOrDefault(e => e.Path == path);
            if (entry is null) Missing($"entry {path} of {id}");
            return entry;
        }

        public void Set(string id, string path, string value)
        {
            var file = File(id);
            Kiln.As(Mod, () => file.Set(path, value));
            Kiln.Step(3);
        }

        public int Count(string text) => Kiln.LogsOf(MainId).Count(l => l.Text.Contains(text, StringComparison.Ordinal));

        public void Dispose() => Kiln.Dispose();
    }

    static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    static LoadedCore LoadCore(string? mainFile = null, string? worldFile = null, string? testSwitches = null)
    {
        var kiln = new KilnHarness();
        try
        {
            if (mainFile is not null) Write(Path.Combine(kiln.ConfigDirectory, MainId + ".json"), mainFile);
            if (worldFile is not null) Write(Path.Combine(kiln.World.Directory, "config", WorldId + ".json"), worldFile);
            if (testSwitches is not null) Write(Path.Combine(kiln.DataDirectory, MainId, "test-switches.json"), testSwitches);
            var mod = kiln.Load<LivingLegendsMod>(new ModManifest(MainId) { Side = ModSide.Both });
            kiln.Step(3);
            Assert.True(mod.IsLoaded, $"core did not load: {mod.Error}\n{kiln.DumpLogs()}");
            return new LoadedCore { Kiln = kiln, Mod = mod };
        }
        catch
        {
            kiln.Dispose();
            throw;
        }
    }

    static void AssertHas(MemberInfo member, string attribute) =>
        Assert.Contains(attribute, member.CustomAttributes.Select(a => a.AttributeType.Name));

    static PropertyInfo Property(Type type, string name)
    {
        var property = type.GetProperty(name, Any);
        if (property is null) Missing($"{type.Name}.{name}");
        return property;
    }

    // The member of LegendsWorldConfig the world's file keeps under "intensity" (rule 4).
    static PropertyInfo SavedStep()
    {
        var property = typeof(LegendsWorldConfig).GetProperties(Any).FirstOrDefault(p =>
            p.GetCustomAttributesData().Any(a => a.AttributeType.Name == "ConfigKeyAttribute"
                                                 && a.ConstructorArguments is [{ Value: "intensity" }]));
        if (property is null) Missing("a LegendsWorldConfig property with [ConfigKey(\"intensity\")]");
        return property;
    }

    static object Links(Func<Intensity> readShared, List<string> log, List<Intensity> told)
    {
        var links = new IntensityLinks(new SettingsRegistry(), readShared, _ => { });
        Property(typeof(IntensityLinks), "Log").SetValue(links, (Action<string>)log.Add);
        links.SharedChanged += told.Add;
        return links;
    }

    static bool SharedEdited(object links, Intensity before, ConfigChangeSource source)
    {
        var method = typeof(IntensityLinks).GetMethod("SharedEdited", Any, null, [typeof(Intensity), typeof(ConfigChangeSource)], null);
        if (method is null) Missing("IntensityLinks.SharedEdited(Intensity before, ConfigChangeSource source)");
        return (bool)method.Invoke(links, [before, source])!;
    }

    static IReadOnlyList<string> ScreenChangeLines(string[] changed, ConfigChangeSource source, bool lines, bool whatsNew)
    {
        var method = typeof(LivingLegendsMod).GetMethod("ScreenChangeLines", Any, null,
            [typeof(IReadOnlyList<string>), typeof(ConfigChangeSource), typeof(bool), typeof(bool)], null);
        if (method is null) Missing("static LivingLegendsMod.ScreenChangeLines(IReadOnlyList<string> changed, ConfigChangeSource source, bool lines, bool whatsNew)");
        return ((IEnumerable<string>)method.Invoke(null, [changed, source, lines, whatsNew])!).ToList();
    }

    // ---- TestSwitches (rule 3), by name

    static Type SwitchesType => TypeNamed("LivingLegends.TestSwitches");

    static object LoadSwitches(string directory)
    {
        var load = SwitchesType.GetMethod("Load", Any, null, [typeof(string)], null);
        if (load is null || !load.IsStatic) Missing("static TestSwitches.Load(string directory)");
        return load.Invoke(null, [directory])!;
    }

    static string NewFolder() => Path.Combine(Path.GetTempPath(), "legends-switches-" + Guid.NewGuid().ToString("n"));

    // The body of a member, from its first line to its closing brace (as Core110FixTests reads it).
    static string SourceWith(string start)
    {
        var file = CoreSources().FirstOrDefault(f => f.Text.Contains(start, StringComparison.Ordinal));
        if (file.Text is null) Missing($"\"{start}\" in core's sources");
        var text = file.Text;
        var at = text.IndexOf(start, StringComparison.Ordinal);
        var depth = 0;
        for (var i = text.IndexOf('{', at); i < text.Length; i++)
        {
            if (text[i] == '{') depth++;
            else if (text[i] == '}' && --depth == 0) return text[at..(i + 1)];
        }
        Missing($"the closing brace after \"{start}\"");
        return "";
    }

    // _toolchain\KILN-COMMANDS.md, from the mod folder up (a worktree has no ..\_toolchain).
    static string KilnCommands()
    {
        for (var dir = new DirectoryInfo(ModFolder()); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "_toolchain", "KILN-COMMANDS.md");
            if (File.Exists(path)) return File.ReadAllText(path);
        }
        Missing("_toolchain\\KILN-COMMANDS.md above the mod folder");
        return "";
    }

    // ---- Tests

    [Fact]
    public void OldEntriesLeaveKilnsSettings()
    {
        using var core = LoadCore();
        // What Kiln's form, the launcher's snapshot and the file are made of: only what players should change.
        Assert.Equal(["lines", "whatsNew"], core.Paths(MainId));
        Assert.Equal(["intensity"], core.Paths(WorldId));

        // Kept in code (CoreTests, Core104Tests, Core110FixTests), out of Kiln's files.
        AssertHas(Property(typeof(LegendsConfig), "Intensity"), "ConfigIgnoreAttribute");
        AssertHas(Property(typeof(LegendsConfig), "TestItems"), "ConfigIgnoreAttribute");
        AssertHas(Property(typeof(LegendsWorldConfig), "PcValueCopied"), "ConfigIgnoreAttribute");
        AssertHas(Property(typeof(LegendsWorldConfig), "Intensity"), "ConfigIgnoreAttribute");
    }

    [Fact]
    public void WorldIntensityOffersOnlyThreeSteps()
    {
        using (var core = LoadCore())
        {
            var entry = core.Entry(WorldId, "intensity");
            Assert.Equal("enum", entry.Type);
            Assert.Equal(["Gentle", "Normal", "Harsh"], entry.Options);
            Assert.True(entry.Synced);
            Assert.Equal("Normal", entry.Default?.ToString());
        }

        var saved = SavedStep();
        Assert.Equal("LivingLegends.SharedStep", saved.PropertyType.FullName);
        Assert.Equal(["Gentle", "Normal", "Harsh"], Enum.GetNames(saved.PropertyType));
        AssertHas(saved, "SyncedAttribute");

        // Code still sees an Intensity; Off has no place in the file and is kept as Normal.
        var world = new LegendsWorldConfig();
        Assert.Equal("Normal", saved.GetValue(world)!.ToString());
        foreach (var (set, kept) in new[] { (Intensity.Harsh, "Harsh"), (Intensity.Gentle, "Gentle"), (Intensity.Off, "Normal"), (Intensity.Normal, "Normal") })
        {
            world.Intensity = set;
            Assert.Equal(kept, saved.GetValue(world)!.ToString());
            Assert.Equal(kept, world.Intensity.ToString());
        }
        saved.SetValue(world, Enum.Parse(saved.PropertyType, "Harsh"));
        Assert.Equal(Intensity.Harsh, world.Intensity);
    }

    [Fact]
    public void ScreenTextIsWrittenForPlayers()
    {
        using var core = LoadCore();
        Assert.Equal(IntensityText, core.Entry(WorldId, "intensity").Comment);
        Assert.Equal(LinesText, core.Entry(MainId, "lines").Comment);
        Assert.Equal(WhatsNewText, core.Entry(MainId, "whatsNew").Comment);

        var shown = core.File(MainId).Entries.Concat(core.File(WorldId).Entries).Select(e => e.Comment ?? "").ToList();
        foreach (var word in new[] { "1.0.4", "Test only", "PC", "Kiln", "copied", "Off" })
            Assert.DoesNotContain(shown, c => c.Contains(word, StringComparison.Ordinal));
    }

    [Fact]
    public void OldFilesLoadCleanly()
    {
        // A PC or server that ran core 1.1.0, and a world it opened.
        const string main = """{ "intensity": "Harsh", "lines": true, "whatsNew": true, "testItems": true }""";
        const string world = """{ "intensity": "Off", "pcValueCopied": true }""";
        using var core = LoadCore(main, world);

        Assert.Equal(true, core.Kiln.As(core.Mod, () => core.File(MainId).Get("lines")));
        Assert.Equal(true, core.Kiln.As(core.Mod, () => core.File(MainId).Get("whatsNew")));
        Assert.Equal("Normal", core.Kiln.As(core.Mod, () => core.File(WorldId).Get("intensity"))?.ToString());

        // The old lines stay, marked by Kiln, and are not read back.
        var mainText = File.ReadAllText(core.MainFile);
        Assert.Contains("testItems", mainText);
        Assert.Contains("Unknown key", mainText);
        var worldText = File.ReadAllText(core.WorldFile);
        Assert.Contains("pcValueCopied", worldText);
        Assert.Contains("Unknown key", worldText);

        Assert.Equal(0, core.Count(StandInLine)); // an "on" in the old file is not carried over
        Assert.Equal(0, core.Count("takes the PC's old intensity"));
        Assert.DoesNotContain(core.Kiln.LogsOf(MainId), l => l.Level == LogLevel.Error);
    }

    [Fact]
    public void CoreNoLongerCopiesThePcIntensity()
    {
        // CopyFromPc stays for Core104Tests and mods' old code, but nothing in core calls it or reads the old values.
        Assert.NotNull(typeof(LegendsWorldConfig).GetMethod("CopyFromPc", [typeof(Intensity)]));
        var uses = (from f in CoreSources().Where(f => f.Name != "LegendsConfig.cs")
                    from used in new[] { "CopyFromPc(", "PcValueCopied", "config.Value.Intensity", "config.Value.TestItems" }
                    where f.Text.Contains(used, StringComparison.Ordinal)
                    select $"{f.Name}: {used}").ToList();
        Assert.Empty(uses);
    }

    [Fact]
    public void TestSwitchHasItsOwnFile()
    {
        var folder = NewFolder();
        try
        {
            var switches = LoadSwitches(folder);
            Assert.Equal(false, Member(switches, "TestItems")); // no file: off

            Property(SwitchesType, "TestItems").SetValue(switches, true);
            Call(switches, "Save");
            Assert.Null(Member(switches, "LastWriteError"));
            var path = Path.Combine(folder, "test-switches.json");
            Assert.Contains(path, Directory.GetFiles(folder)); // Save writes test-switches.json in the folder
            Assert.Equal(true, JsonNode.Parse(File.ReadAllText(path))?["testItems"]?.GetValue<bool>());
            Assert.Equal(true, Member(LoadSwitches(folder), "TestItems"));

            Property(SwitchesType, "TestItems").SetValue(switches, false);
            Call(switches, "Save");
            Assert.Equal(false, Member(LoadSwitches(folder), "TestItems"));

            File.WriteAllText(path, "{ not json");
            Assert.Equal(false, Member(LoadSwitches(folder), "TestItems")); // a broken file reads off

            // A folder that can't be written: no throw, and the reason is kept for the command's answer.
            var blocked = Path.Combine(folder, "blocked");
            File.WriteAllText(blocked, "a file where the folder should be");
            var stuck = LoadSwitches(blocked);
            Property(SwitchesType, "TestItems").SetValue(stuck, true);
            Call(stuck, "Save");
            Assert.False(string.IsNullOrEmpty(Member(stuck, "LastWriteError") as string));
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        // The command saves there, not in Kiln's settings.
        var body = SourceWith("[Command(\"legends test items\"");
        Assert.DoesNotContain("config.", body);
        Assert.Contains("items: test switch not saved: ", body);
    }

    [Fact]
    public void TestSwitchIsReadFromTheDataFolderAtLoad()
    {
        using (var on = LoadCore(testSwitches: """{ "testItems": true }"""))
            Assert.Equal(1, on.Count(StandInLine));
        using (var off = LoadCore(testSwitches: """{ "testItems": false }"""))
            Assert.Equal(0, off.Count(StandInLine));
    }

    [Fact]
    public void SettingsScreenChangesReachCore()
    {
        using var core = LoadCore();
        // ConfigFile.Set is what Kiln's form calls: ConfigChangeSource.Api.
        core.Set(WorldId, "intensity", "Harsh");
        Assert.Equal(1, core.Count("intensity: shared is now Harsh (from Kiln's Settings)"));
        core.Set(WorldId, "intensity", "Harsh"); // no change, no second line
        core.Set(WorldId, "intensity", "Gentle");
        Assert.Equal(1, core.Count("intensity: shared is now Harsh (from Kiln's Settings)"));
        Assert.Equal(1, core.Count("intensity: shared is now Gentle (from Kiln's Settings)"));

        core.Set(MainId, "lines", "on");
        Assert.Equal(1, core.Count("options: lines on (from Kiln's Settings)"));
        core.Set(MainId, "whatsNew", "on");
        Assert.Equal(1, core.Count("options: whatsnew on (from Kiln's Settings)"));
        core.Set(MainId, "lines", "off");
        Assert.Equal(1, core.Count("options: lines off (from Kiln's Settings)"));
        Assert.DoesNotContain(core.Kiln.LogsOf(MainId), l => l.Level == LogLevel.Error);
    }

    [Fact]
    public void SharedEditTellsLinkedMods()
    {
        var now = Intensity.Harsh;
        var log = new List<string>();
        var told = new List<Intensity>();
        var links = Links(() => now, log, told);

        Assert.True(SharedEdited(links, Intensity.Normal, ConfigChangeSource.Api));
        Assert.Equal([Intensity.Harsh], told);
        Assert.Equal(["intensity: shared is now Harsh (from Kiln's Settings)"], log);

        now = Intensity.Gentle;
        Assert.True(SharedEdited(links, Intensity.Harsh, ConfigChangeSource.File));
        Assert.Equal("intensity: shared is now Gentle (from the settings file)", log[^1]);
        Assert.Equal(Intensity.Gentle, told[^1]);

        // Nothing changed, an old Off that already read as Normal, or a world switch (its handling stays as it was).
        log.Clear();
        told.Clear();
        Assert.False(SharedEdited(links, Intensity.Gentle, ConfigChangeSource.Api));
        now = Intensity.Normal;
        Assert.False(SharedEdited(links, Intensity.Off, ConfigChangeSource.File));
        Assert.False(SharedEdited(links, Intensity.Harsh, ConfigChangeSource.World));
        Assert.Empty(log);
        Assert.Empty(told);
    }

    [Fact]
    public void ScreenSwitchLinesNameTheSource()
    {
        Assert.Equal(["options: lines on (from Kiln's Settings)"], ScreenChangeLines(["lines"], ConfigChangeSource.Api, true, false));
        Assert.Equal(["options: whatsnew off (from the settings file)"], ScreenChangeLines(["whatsNew"], ConfigChangeSource.File, true, false));
        Assert.Equal(["options: whatsnew on (from Kiln's Settings)"], ScreenChangeLines(["WHATSNEW"], ConfigChangeSource.Api, false, true));
        Assert.Equal(["options: lines off (from Kiln's Settings)", "options: whatsnew on (from Kiln's Settings)"],
            ScreenChangeLines(["whatsNew", "lines"], ConfigChangeSource.Api, false, true));
        Assert.Empty(ScreenChangeLines(["lines"], ConfigChangeSource.World, true, true));
        Assert.Empty(ScreenChangeLines(["lines"], ConfigChangeSource.Server, true, true));
        Assert.Empty(ScreenChangeLines(["intensity", "testItems"], ConfigChangeSource.Api, true, true));
    }

    [Fact]
    public void VersionAndDocsSayWhatChanged()
    {
        Assert.StartsWith("1.2.0", VersionOfCore()); // 1.2.0-test.3 moved on (core-1.2-fix)

        var changelog = ReadModFile("CHANGELOG.md");
        var start = changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal);
        if (start < 0) Missing("## [Unreleased] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        var unreleased = end < 0 ? changelog[start..] : changelog[start..end];
        foreach (var text in new[] { "Settings", "Test items", "legends test items on", "1.0.3", "Normal" })
            Assert.Contains(text, unreleased);

        var row = KilnCommands().Split('\n').FirstOrDefault(l => l.StartsWith("| `legends test items", StringComparison.Ordinal));
        if (row is null) Missing("the `legends test items` row in KILN-COMMANDS.md");
        Assert.Contains("test-switches.json", row);
        Assert.Contains("testItems", row);
        Assert.Contains("next start", row);
        Assert.DoesNotContain("settings file", row);
    }
}

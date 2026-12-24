using System.Reflection;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.0.4 (spec: .modkit/specs/core-1.0.4/SPEC.md, rule 15 has the shape). The new
// types don't exist until the build adds them, so they are reached by name and a missing one reads "missing: <what>":
//   IntensityChoice   enum Linked, Gentle, Normal, Harsh: what a mod saves in its own per-world settings
//   Setting           static Intensity(Func<IntensityChoice> read, Action<IntensityChoice> write): name and kind "intensity"
//   IntensityLinks    IntensityLinks(SettingsRegistry settings, Func<Intensity> readShared, Action<Intensity> writeShared)
//                     Shared, SetShared(text), StepOf(modId), Describe(modId), LinkAll(), Command(text), event SharedChanged
//   Legends           IntensityOf(modId), event IntensityChanged; Contract "1.2"
//   LivingLegends.LegendsWorldConfig   Intensity (default Normal), PcValueCopied, CopyFromPc(Intensity pcValue)
public class Core104Tests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static Type ChoiceType => TypeNamed("LivingLegends.Api.IntensityChoice");
    static Type LinksType => TypeNamed("LivingLegends.Api.IntensityLinks");

    // A mod's own step, kept as its name, the way it sits in the mod's settings file.
    sealed class Store(string step = "Normal")
    {
        public string Step = step;
        public int Writes;
    }

    static Func<T> Reader<T>(Store s) => () => (T)Enum.Parse(typeof(T), s.Step);
    static Action<T> Writer<T>(Store s) => v => { s.Step = v!.ToString()!; s.Writes++; };

    static object Delegate(string maker, Store s) =>
        typeof(Core104Tests).GetMethod(maker, Any)!.MakeGenericMethod(ChoiceType).Invoke(null, [s])!;

    // Setting.Intensity(read, write) for the store.
    static object IntensitySetting(Store s)
    {
        var settingType = TypeNamed("LivingLegends.Api.Setting");
        var read = typeof(Func<>).MakeGenericType(ChoiceType);
        var write = typeof(Action<>).MakeGenericType(ChoiceType);
        var factory = settingType.GetMethod("Intensity", BindingFlags.Public | BindingFlags.Static, null, [read, write], null);
        if (factory is null) Missing("Setting.Intensity(Func<IntensityChoice> read, Action<IntensityChoice> write)");
        return factory.Invoke(null, [Delegate(nameof(Reader), s), Delegate(nameof(Writer), s)])!;
    }

    static void RegisterWithIntensity(SettingsRegistry registry, string modId, Store s)
    {
        var list = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(typeof(Setting)))!;
        list.Add(IntensitySetting(s));
        list.Add(Setting.Switch("foods", () => false, _ => { }));
        registry.Register(modId, modId, (IReadOnlyList<Setting>)list);
    }

    sealed class Shared(Intensity step = Intensity.Normal)
    {
        public Intensity Step = step;
        public int Writes;
    }

    static object Links(SettingsRegistry registry, Shared shared)
    {
        var ctor = LinksType.GetConstructor(Any, null, [typeof(SettingsRegistry), typeof(Func<Intensity>), typeof(Action<Intensity>)], null);
        if (ctor is null) Missing("IntensityLinks(SettingsRegistry settings, Func<Intensity> readShared, Action<Intensity> writeShared)");
        return ctor.Invoke([registry, (Func<Intensity>)(() => shared.Step), (Action<Intensity>)(v => { shared.Step = v; shared.Writes++; })]);
    }

    static (bool Ok, string Message) Answer(object answer) =>
        ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!);

    static Intensity StepOf(object links, string modId) => (Intensity)Call(links, "StepOf", modId)!;

    static (SettingsRegistry Registry, object Links, Store A, Store B, Shared Shared) TwoMods(string a = "Linked", string b = "Harsh")
    {
        var registry = new SettingsRegistry();
        var (storeA, storeB, shared) = (new Store(a), new Store(b), new Shared());
        RegisterWithIntensity(registry, "living-a", storeA);
        RegisterWithIntensity(registry, "living-b", storeB);
        return (registry, Links(registry, shared), storeA, storeB, shared);
    }

    // ---- Tests

    [Fact]
    public void ModIntensityChoicesAreLinkedGentleNormalHarsh()
    {
        Assert.True(ChoiceType.IsEnum);
        Assert.Equal(["Linked", "Gentle", "Normal", "Harsh"], Enum.GetNames(ChoiceType));

        var registry = new SettingsRegistry();
        var store = new Store();
        RegisterWithIntensity(registry, "living-test", store);
        Assert.Equal("intensity", registry.NamesOf("living-test")[0]); // the mod's block starts with it
        Assert.Equal("intensity", registry.KindOf("living-test", "intensity"));
        Assert.Equal("Normal", registry.Get("living-test", "intensity"));
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public void ModIntensityRefusesOff()
    {
        var registry = new SettingsRegistry();
        var store = new Store();
        RegisterWithIntensity(registry, "living-test", store);

        foreach (var bad in new[] { "off", "Off", "furious", "", "0" })
        {
            var (ok, why) = registry.TrySet("living-test", "intensity", bad);
            Assert.False(ok, $"'{bad}' should be refused");
            Assert.False(string.IsNullOrWhiteSpace(why));
        }
        Assert.Equal("Normal", store.Step);
        Assert.Equal(0, store.Writes);

        Assert.True(registry.TrySet("living-test", "intensity", "harsh").Ok);
        Assert.Equal("Harsh", store.Step);
        Assert.True(registry.TrySet("living-test", "intensity", "LINKED").Ok);
        Assert.Equal("Linked", store.Step);
    }

    [Fact]
    public void SetCommandAcceptsLinked()
    {
        var registry = new SettingsRegistry();
        var store = new Store("Harsh");
        RegisterWithIntensity(registry, "living-test", store);

        var (ok, message) = registry.SetFromCommand("living-test:intensity", "linked");
        Assert.True(ok, message);
        Assert.Equal("Linked", store.Step);
        Assert.False(registry.SetFromCommand("living-test:intensity", "off").Ok);
        Assert.Equal("Linked", store.Step);
    }

    [Fact]
    public void LinkedModFollowsShared()
    {
        var (registry, links, _, storeB, shared) = TwoMods();
        registry.Register("living-old", "Living Old", ["drinks"]); // a 1.0 mod with no intensity of its own

        Assert.Equal(Intensity.Normal, StepOf(links, "living-a"));
        Assert.Equal(Intensity.Harsh, StepOf(links, "living-b"));
        Assert.Equal(Intensity.Normal, StepOf(links, "living-old"));

        Assert.True(Answer(Call(links, "SetShared", "gentle")!).Ok);
        Assert.Equal(Intensity.Gentle, shared.Step);
        Assert.Equal(Intensity.Gentle, StepOf(links, "living-a")); // linked: follows
        Assert.Equal(Intensity.Harsh, StepOf(links, "living-b")); // its own step: stays
        Assert.Equal(Intensity.Gentle, StepOf(links, "living-old")); // no step of its own: the shared one
        Assert.Equal("Harsh", storeB.Step);
    }

    [Fact]
    public void DescribeShowsLinkedWithShared()
    {
        var (_, links, _, _, shared) = TwoMods();
        Assert.Equal("Linked (Normal)", Call(links, "Describe", "living-a"));
        Assert.Equal("Harsh", Call(links, "Describe", "living-b"));
        shared.Step = Intensity.Harsh; // the page reads the shared step each time it draws
        Assert.Equal("Linked (Harsh)", Call(links, "Describe", "living-a"));
    }

    [Fact]
    public void LinkAllLinksEveryMod()
    {
        var (registry, links, storeA, storeB, _) = TwoMods("Gentle", "Harsh");
        var thirdStore = new Store("Linked");
        RegisterWithIntensity(registry, "living-c", thirdStore);

        Assert.Equal(2, Call(links, "LinkAll")); // the two that weren't linked
        Assert.Equal(["Linked", "Linked", "Linked"], new[] { storeA.Step, storeB.Step, thirdStore.Step });
        Assert.Equal(0, thirdStore.Writes); // already linked: not written again

        // No unlink-all: picking a step in one mod unlinks that mod only.
        Assert.True(registry.TrySet("living-a", "intensity", "gentle").Ok);
        Assert.Equal("Gentle", storeA.Step);
        Assert.Equal("Linked", storeB.Step);
    }

    [Fact]
    public void SharedChangeNotifiesEveryMod()
    {
        var (_, links, _, _, shared) = TwoMods();
        var heard = new List<Intensity>();
        var changed = LinksType.GetEvent("SharedChanged", Any);
        if (changed is null) Missing("event Action<Intensity> IntensityLinks.SharedChanged");
        changed.AddEventHandler(links, (Action<Intensity>)heard.Add);

        Assert.True(Answer(Call(links, "SetShared", "harsh")!).Ok);
        Assert.Equal([Intensity.Harsh], heard);
        Assert.Equal(1, shared.Writes);

        Assert.True(Answer(Call(links, "SetShared", "Harsh")!).Ok); // the step it already has: nobody is told again
        Assert.False(Answer(Call(links, "SetShared", "off")!).Ok); // Off isn't a step any more
        Assert.False(Answer(Call(links, "SetShared", "furious")!).Ok);
        Assert.Equal([Intensity.Harsh], heard);
        Assert.Equal(Intensity.Harsh, shared.Step);
        Assert.Equal(1, shared.Writes);
    }

    [Fact]
    public void SavedOffReadsNormal()
    {
        var (_, links, _, _, shared) = TwoMods();
        shared.Step = Intensity.Off; // a world or PC file saved by core 1.0.3 or older
        Assert.Equal(Intensity.Normal, Call(links, "get_Shared"));
        Assert.Equal(Intensity.Normal, StepOf(links, "living-a"));
        Assert.Equal("Linked (Normal)", Call(links, "Describe", "living-a"));
        Assert.Equal(0, shared.Writes); // reading writes nothing

        // Off stays in the enum, with its old number, so mods built for 1.0 and 1.1 still load.
        Assert.Equal(0, (int)Enum.Parse<Intensity>("Off"));
    }

    [Fact]
    public void IntensityCommandListsAndSets()
    {
        var (_, links, storeA, storeB, shared) = TwoMods();
        (bool Ok, string Message) Run(string text) => Answer(Call(links, "Command", text)!);

        var list = Run("");
        Assert.True(list.Ok);
        var lines = Lines(list.Message);
        Assert.Contains("Shared intensity: Normal", lines);
        Assert.Contains("living-a Linked (Normal)", lines);
        Assert.Contains("living-b Harsh", lines);

        Assert.True(Run("gentle").Ok);
        Assert.Equal(Intensity.Gentle, shared.Step);
        Assert.True(Run("living-a harsh").Ok);
        Assert.Equal("Harsh", storeA.Step);
        Assert.True(Run("living-b linked").Ok);
        Assert.Equal("Linked", storeB.Step);
        Assert.True(Run("link-all").Ok);
        Assert.Equal("Linked", storeA.Step);

        foreach (var bad in new[] { "off", "living-a off", "living-nobody harsh", "living-a", "furious" })
            Assert.False(Run(bad).Ok, $"'{bad}' should be refused");
        Assert.Equal(Intensity.Gentle, shared.Step);
        Assert.Equal(["Linked", "Linked"], new[] { storeA.Step, storeB.Step });
    }

    [Fact]
    public void SharedStepIsPerWorldAndCopiedOnce()
    {
        var worldType = TypeNamed("LivingLegends.LegendsWorldConfig");
        var copy = Method(worldType, "CopyFromPc", typeof(Intensity));

        var world = Make(worldType);
        Assert.Equal(Intensity.Normal, Member(world, "Intensity")); // a new world starts at Normal
        Assert.Equal(false, Member(world, "PcValueCopied"));

        Assert.Equal(true, copy.Invoke(world, [Intensity.Harsh])); // first open on 1.0.4: the PC value comes across
        Assert.Equal(Intensity.Harsh, Member(world, "Intensity"));
        Assert.Equal(true, Member(world, "PcValueCopied"));
        Assert.Equal(false, copy.Invoke(world, [Intensity.Gentle])); // once only
        Assert.Equal(Intensity.Harsh, Member(world, "Intensity"));

        var old = Make(worldType);
        Assert.Equal(true, copy.Invoke(old, [Intensity.Off])); // the old PC default
        Assert.Equal(Intensity.Normal, Member(old, "Intensity"));
    }

    [Fact]
    public void LoadingWritesNoStep()
    {
        // Registering, reading each mod's step and listing them all happen at load and on the page; none may write.
        var (registry, links, storeA, storeB, shared) = TwoMods("Gentle", "Linked");
        _ = registry.PagesFor(_ => true);
        _ = registry.Get("living-a", "intensity");
        foreach (var mod in new[] { "living-a", "living-b" })
        {
            _ = StepOf(links, mod);
            _ = Call(links, "Describe", mod);
        }
        _ = Call(links, "Command", "");
        Assert.Equal(0, storeA.Writes + storeB.Writes + shared.Writes);
        Assert.Equal("Gentle", storeA.Step); // a step the world already saved is kept
    }

    [Fact]
    public void IntensityCommandsAreThere()
    {
        var intensity = Command("legends intensity");
        Assert.Contains("link-all", DescriptionOf(intensity));
        var test = CommandNamed("legends test intensity");
        if (test is null) Missing("command \"legends test intensity\"");
        Assert.Equal("Admin", PermissionOf(test));
        Assert.Contains("on|off", DescriptionOf(test));
        Assert.Contains(CoreSources(), f => f.Text.Contains("\"intensity-test\"")); // the stand-in mod's id
    }

    [Fact]
    public void ContractIs12AndAcceptsOldMods()
    {
        Assert.Equal("1.5", StaticValue(typeof(Legends), "Contract"));
        foreach (var old in new[] { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5" }) Assert.True(Legends.Supports(old, "living-old"));
        Assert.False(Legends.Supports("1.6", "living-future"));
        Assert.False(Legends.Supports("2.0", "living-later"));
        Assert.StartsWith("1.3.0", VersionOfCore());

        if (typeof(Legends).GetMethod("IntensityOf", [typeof(string)]) is not { } of || of.ReturnType != typeof(Intensity))
            Missing("static Intensity Legends.IntensityOf(string modId)");
        if (typeof(Legends).GetEvent("IntensityChanged") is not { } changed || changed.EventHandlerType != typeof(Action<Intensity>))
            Missing("static event Action<Intensity> Legends.IntensityChanged");
        Assert.Equal(typeof(Intensity), typeof(Legends).GetProperty("Intensity")!.PropertyType); // still the shared step
    }

    [Fact]
    public void ApiSurfaceListsIntensityTypes()
    {
        var surface = ReadModFile("integration", "api-surface.json");
        Assert.Contains("\"contract\": \"1.5\"", surface);
        Assert.Contains("LivingLegends.Api.IntensityChoice", surface);
        Assert.Contains("LivingLegends.Api.IntensityLinks", surface);
        Assert.Contains("static Setting Intensity(", surface);
        Assert.Contains("IntensityOf(string modId)", surface);
        Assert.Contains("IntensityChanged", surface);
    }

    [Fact]
    public void DocsDescribeLinked()
    {
        var contract = ReadModFile("integration", "CONTRACT.md");
        Assert.StartsWith("# Living Legends integration contract 1.5", contract);
        Assert.Contains("Linked", contract);
        Assert.Contains("IntensityChanged", contract);

        var template = ReadModFile("integration", "module-template.md");
        Assert.Contains("Legends.Supports(\"1.4\", Id)", template);
        Assert.Contains("Setting.Intensity(", template);

        // From the mod folder up, as Core120Tests.KilnCommands: in a worktree ..\_toolchain isn't there.
        var commands = "";
        for (var dir = new DirectoryInfo(ModFolder()); dir is not null && commands.Length == 0; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "_toolchain", "KILN-COMMANDS.md");
            if (File.Exists(path)) commands = path;
        }
        if (commands.Length == 0) Missing("_toolchain/KILN-COMMANDS.md above the mod folder");
        var text = File.ReadAllText(commands);
        Assert.Contains("legends intensity link-all", text);
        Assert.Contains("legends test intensity", text);
        Assert.Contains("linked", text);
    }

    [Fact]
    public void PageAndWelcomeText()
    {
        var all = string.Join("\n", CoreSources().Select(f => f.Text));
        Assert.Contains("\"Shared intensity\"", all);
        Assert.Contains("Mods set to Linked follow this", all);
        Assert.Contains("\"Link every mod\"", all);

        var welcome = StatementsStartingWith("Legends.Walkthrough.Add(Id, \"intensity\"");
        Assert.Single(welcome);
        Assert.Contains("on its own", welcome[0]);
        Assert.DoesNotContain("Off does nothing", welcome[0]);
    }
}

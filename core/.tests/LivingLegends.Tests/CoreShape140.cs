using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// What the core 1.4.0 tests need (spec: .modkit/specs/core-1.4/SPEC.md, rule 30 has the shape). New types and members
// are reached by name, so one the build hasn't made yet reads "missing: <what>", never a crash or a compile error.
// The version helpers at the end are for the older tests, which spec core-1.4 rule 29 moved from "exactly 1.3.0" to
// "1.3.0 or later".
static class CoreShape140
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    public static Type StoryType => TypeNamed("LivingLegends.PlayerStory");
    public static Type ConditionType => TypeNamed("LivingLegends.LineCondition");
    public static Type PickerType => TypeNamed("LivingLegends.LinePicker");
    public static Type ChoiceType => TypeNamed("LivingLegends.LineChoice");
    public static Type RanksType => TypeNamed("LivingLegends.BubbleRanks");
    public static Type KeysType => TypeNamed("LivingLegends.Api.SurvivorKeys");

    // ---- One player's story (rule 1)

    public static object Story(string side = "none", params (string Flag, long Value)[] flags)
    {
        var story = Make(StoryType);
        SetProperty(story, "Side", side);
        var held = FlagsOf(story);
        foreach (var (flag, value) in flags) held[flag] = value;
        return story;
    }

    public static IDictionary<string, long> FlagsOf(object story)
    {
        var flags = Member(story, "Flags") as IDictionary<string, long>;
        if (flags is null) Missing("PlayerStory.Flags as Dictionary<string, long>");
        return flags;
    }

    public static string SideOfStory(object story) => (string)Member(story, "Side")!;

    // LegendState.Story: each player's story by player key.
    public static IDictionary StoriesOf(LegendState state)
    {
        var property = typeof(LegendState).GetProperty("Story", Any);
        if (property is null) Missing("LegendState.Story (Dictionary<string, PlayerStory> by player key)");
        var stories = property.GetValue(state) as IDictionary;
        if (stories is null) Missing("LegendState.Story, a dictionary that starts empty");
        return stories;
    }

    // StoryFlags over a world's state (rule 1): internal StoryFlags(Func<LegendState?> world).
    public static StoryFlags FlagsOver(LegendState state)
    {
        var ctor = typeof(StoryFlags).GetConstructor(Any, null, [typeof(Func<LegendState?>)], null);
        if (ctor is null) Missing("StoryFlags(Func<LegendState?> world), the store in the world's save");
        Func<LegendState?> world = () => state;
        return (StoryFlags)ctor.Invoke([world]);
    }

    public static (bool Ok, string? Why) SetIn(StoryFlags flags, string player, string flag, long value) =>
        Pair(Run(flags, "Set", [typeof(string), typeof(string), typeof(long)], player, flag, value));

    public static (bool Ok, string? Why) SetSideIn(StoryFlags flags, string player, string side) =>
        Pair(Run(flags, "SetSide", [typeof(string), typeof(string)], player, side));

    public static bool CopyOnce(StoryFlags flags, string player, IReadOnlyDictionary<string, long> old) =>
        (bool)Run(flags, "CopyOnce", [typeof(string), typeof(IReadOnlyDictionary<string, long>)], player, old)!;

    public static string SideIn(StoryFlags flags, string player) =>
        (string)Run(flags, "SideOf", [typeof(string)], player)!;

    static (bool Ok, string? Why) Pair(object? answer)
    {
        if (answer is ValueTuple<bool, string> pair) return (pair.Item1, pair.Item2);
        Missing("an answer (bool Ok, string? Why)");
        return default;
    }

    // ---- Conditions and lines (rules 6 to 12)

    public static bool Holds(string condition, LegendState world, object story) =>
        (bool)RunStatic(ConditionType, "Holds", [typeof(string), typeof(LegendState), StoryType], condition, world, story)!;

    public static bool HoldsForAll(string condition, LegendState world, params object[] near) =>
        (bool)RunStatic(ConditionType, "HoldsForAll", [typeof(string), typeof(LegendState), ListType(StoryType)], condition, world, ListOfType(StoryType, near))!;

    public static bool IsPerPlayer(string condition) =>
        (bool)RunStatic(ConditionType, "IsPerPlayer", [typeof(string)], condition)!;

    public static IReadOnlyList<string> PoolFor(VillagerLines lines, string kind, LegendState world, params object[] near)
    {
        var pool = RunStatic(PickerType, "PoolFor", [typeof(VillagerLines), typeof(string), typeof(LegendState), ListType(StoryType)],
            lines, kind, world, ListOfType(StoryType, near));
        var texts = pool as IEnumerable<string>;
        if (texts is null) Missing("LinePicker.PoolFor returning the lines as strings");
        return texts.ToList();
    }

    public static IList Choices(VillagerLines lines, string kind)
    {
        var choices = RunStatic(PickerType, "Choices", [typeof(VillagerLines), typeof(string)], lines, kind) as IList;
        if (choices is null) Missing("LinePicker.Choices returning IReadOnlyList<LineChoice>");
        return choices;
    }

    public static string TextOf(object choice) => (string)Member(choice, "Text")!;

    public static int IndexFor(IList choices, LegendState world, object story, int last = -1) =>
        (int)RunStatic(PickerType, "IndexFor", [ListType(ChoiceType), typeof(LegendState), StoryType, typeof(int)], choices, world, story, last)!;

    public static int PriorityOf(object target, string name = "Priority") => Member(target, name) switch
    {
        int n => n,
        null => 0,
        var other => Convert.ToInt32(other),
    };

    // ---- Speech priority (rules 13 to 16)

    public static bool Take(object ranks, ulong npc, int priority, ulong now, ulong until) =>
        (bool)Run(ranks, "Take", [typeof(ulong), typeof(int), typeof(ulong), typeof(ulong)], npc, priority, now, until)!;

    // ---- Settings groups (rules 18 to 21)

    public static Setting InGroup(Setting setting, string group) =>
        (Setting)Run(setting, "In", [typeof(string)], group)!;

    public static string? GroupOf(Setting setting) => (string?)Member(setting, "Group");

    public static IReadOnlyList<string> Names(object? answer)
    {
        var names = answer as IEnumerable<string>;
        if (names is null) Missing("a list of names (IReadOnlyList<string>)");
        return names.ToList();
    }

    // ---- Small reflection helpers

    static Type ListType(Type element) => typeof(IReadOnlyList<>).MakeGenericType(element);

    public static IList ListOfType(Type element, IEnumerable<object> items)
    {
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(element))!;
        foreach (var item in items) list.Add(item);
        return list;
    }

    static MethodInfo MethodNamed(Type type, string name, Type[] parameters)
    {
        var found = type.GetMethod(name, Any, null, parameters, null);
        if (found is null) Missing($"{type.Name}.{name}({string.Join(", ", parameters.Select(p => p.Name))})");
        return found;
    }

    public static object? Run(object target, string name, Type[] parameters, params object?[] args) =>
        Unwrap(() => MethodNamed(target.GetType(), name, parameters).Invoke(target, args));

    public static object? RunStatic(Type type, string name, Type[] parameters, params object?[] args) =>
        Unwrap(() => MethodNamed(type, name, parameters).Invoke(null, args));

    // What the member itself threw, so a test can expect an ArgumentException from the build's code.
    static object? Unwrap(Func<object?> call)
    {
        try { return call(); }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }

    static void SetProperty(object target, string name, object? value)
    {
        var property = target.GetType().GetProperty(name, Any);
        if (property?.SetMethod is null) Missing($"{target.GetType().Name}.{name} with a setter");
        property.SetValue(target, value);
    }

    public static Version Numeric(string version) => Version.Parse(NumericVersion(version));

    // ---- The older tests' pins (rule 29): "this release or a later one"

    public static void CoreIsAtLeast(string least) => VersionIsAtLeast(VersionOfCore(), least, "core");

    public static void VersionIsAtLeast(string? version, string least, string what)
    {
        Assert.False(string.IsNullOrEmpty(version), $"{what} has no version");
        Assert.True(Numeric(version!) >= Version.Parse(least), $"{what} {version} is before {least}");
    }

    // 1.3.0-test.<n> with n at least the given test, 1.3.0 itself, or any later core.
    public static void CoreIsAtLeastTest(string release, int test)
    {
        var core = VersionOfCore();
        var match = Regex.Match(core, $@"^{Regex.Escape(release)}-test\.(\d+)$");
        if (match.Success) Assert.True(int.Parse(match.Groups[1].Value) >= test, $"core {core} is before {release}-test.{test}");
        else CoreIsAtLeast(release);
    }

    public static string CoreSdk()
    {
        var sdk = Regex.Match(ReadModFile("core", "LivingLegends.csproj"), "Sdk=\"Kiln\\.Sdk/([^\"]+)\"");
        Assert.True(sdk.Success, "core/LivingLegends.csproj names no Kiln.Sdk");
        return sdk.Groups[1].Value;
    }

    // Kiln.Sdk 0.2.0-dev.33.<n> with n at least the given build, or any later Kiln.
    public static void CoreSdkIsAtLeast(int build)
    {
        var sdk = CoreSdk();
        var dev = Regex.Match(sdk, @"^0\.2\.0-dev\.(\d+\.\d+)$");
        if (dev.Success) Assert.True(Version.Parse(dev.Groups[1].Value) >= new Version(33, build), $"core is on Kiln.Sdk {sdk}, before 0.2.0-dev.33.{build}");
        else VersionIsAtLeast(sdk, "0.2.1", "core's Kiln.Sdk");
    }

    public static (int Major, int Minor) ContractNow()
    {
        var text = (string)StaticValue(typeof(Legends), "Contract")!;
        return ContractCheck.Parse(text) ?? throw new Xunit.Sdk.XunitException($"Legends.Contract '{text}' is not <major>.<minor>");
    }

    public static void ContractIsAtLeast(string least)
    {
        var (major, minor) = ContractNow();
        var wanted = ContractCheck.Parse(least)!.Value;
        Assert.Equal(wanted.Major, major);
        Assert.True(minor >= wanted.Minor, $"contract {major}.{minor} is before {least}");
    }

    // The first contract this core does not keep yet.
    public static string NextContract()
    {
        var (major, minor) = ContractNow();
        return $"{major}.{minor + 1}";
    }

    public static string ContractText() => (string)StaticValue(typeof(Legends), "Contract")!;

    // "# Living Legends integration contract 1.5" or a later 1.x.
    public static void ContractDocIsAtLeast(string doc, string least)
    {
        var title = Regex.Match(doc, @"^# Living Legends integration contract (\d+\.\d+)");
        Assert.True(title.Success, "CONTRACT.md doesn't start with '# Living Legends integration contract <n>'");
        VersionIsAtLeast(title.Groups[1].Value, least, "CONTRACT.md");
    }

    // api-surface.json's "contract": "1.5" or later.
    public static void SurfaceIsAtLeast(string surface, string least)
    {
        var contract = Regex.Match(surface, "\"contract\": \"(\\d+\\.\\d+)\"");
        Assert.True(contract.Success, "api-surface.json has no contract");
        VersionIsAtLeast(contract.Groups[1].Value, least, "api-surface.json");
    }

    // KILN-COMMANDS.md's legends contract answer: "contract: 1.5; <rest>" or a later contract with the same rest first.
    public static void ContractAnswerIsAtLeast(string commands, string least, string rest)
    {
        // The file keeps each release's answer: the newest one counts.
        var answers = Regex.Matches(commands, $@"contract: (\d+\.\d+); {Regex.Escape(rest)}");
        Assert.True(answers.Count > 0, $"no 'contract: <n>; {rest}' in KILN-COMMANDS.md");
        VersionIsAtLeast(answers.Select(m => m.Groups[1].Value).MaxBy(Version.Parse), least, "the legends contract answer");
    }
}

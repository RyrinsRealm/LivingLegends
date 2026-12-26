using System.Reflection;
using System.Text.RegularExpressions;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.2.0-test.3, the bedroll keeps the night (spec:
// .modkit/specs/core-1.2-fix/SPEC.md, rule 2 has the shape). What the build adds is reached by name, and anything
// missing fails as "missing: <what>":
//   LivingLegends.ClockAction       enum None, Hold, Release, LeaveAlone
//   LivingLegends.NightKeeper       internal sealed class, constructor that takes nothing:
//     (ClockAction Action, string? Line) Step(sleepers, props, beds, double? heldSpeed)
//     void SpeedChanged(string by, double? after)
//     void HoldFailed()
//     string ClockLine(double hours, double speed, double? heldSpeed, sleepers, props, beds)
//   where sleepers = IReadOnlyList<(string Player, double X, double Y, double Z)>,
//         props    = IReadOnlyList<(uint ItemId, string Template, double X, double Y, double Z)>,
//         beds     = IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)>
//   ItemPipeline.BedsById()          internal, the beds dictionary above for every registered bed
public class Core120FixTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    const string Roll = "legends-items-proof:proof-bedroll";
    const string Cot = "legends-items-proof:proof-bed";
    const uint RollId = 0xbed00002u;
    const uint CotId = 0xbed00001u;
    const uint GameCotId = 0x11112222u;
    const uint ChestId = 0x33334444u;
    const string RollTemplate = "legends-items-proof.proof-bedroll";
    const string CotTemplate = "legends-items-proof.proof-bed";
    const string GameCotTemplate = "Prop_Decoration_Comfort1_T0_Bed_Cot";
    const string ChestTemplate = "Prop_Container_Chest_T1";

    static readonly IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)> Beds =
        new Dictionary<uint, (string Bed, bool SkipsNight)> { [CotId] = (Cot, true), [RollId] = (Roll, false) };

    static IReadOnlyList<(string Player, double X, double Y, double Z)> Asleep(params (string, double, double, double)[] sleepers) =>
        sleepers.ToList();

    static IReadOnlyList<(uint ItemId, string Template, double X, double Y, double Z)> Placed(
        params (uint, string, double, double, double)[] props) => props.ToList();

    static readonly IReadOnlyList<(string Player, double X, double Y, double Z)> Nobody = Asleep();

    // Marshall lies at (100, 50, 200); the bedroll's origin is 0.8 m along it.
    static readonly (string, double, double, double) MarshallInBed = ("Marshall", 100, 50, 200);
    static readonly (uint, string, double, double, double) RollHere = (RollId, RollTemplate, 100.3, 49.9, 200.8);

    // ---- NightKeeper, by name

    static Type KeeperType => TypeNamed("LivingLegends.NightKeeper");

    static object Keeper() => Make(KeeperType);

    static (string Action, string? Line) Step(object keeper,
        IReadOnlyList<(string Player, double X, double Y, double Z)> sleepers,
        IReadOnlyList<(uint ItemId, string Template, double X, double Y, double Z)> props,
        double? heldSpeed,
        IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)>? beds = null)
    {
        var step = KeeperType.GetMethod("Step", Any, null,
            [typeof(IReadOnlyList<(string, double, double, double)>), typeof(IReadOnlyList<(uint, string, double, double, double)>),
             typeof(IReadOnlyDictionary<uint, (string, bool)>), typeof(double?)], null);
        if (step is null)
            Missing("NightKeeper.Step(IReadOnlyList<(string, double, double, double)> sleepers, "
                    + "IReadOnlyList<(uint, string, double, double, double)> props, IReadOnlyDictionary<uint, (string, bool)> beds, double? heldSpeed)");
        var answer = step.Invoke(keeper, [sleepers, props, beds ?? Beds, heldSpeed])!;
        return (Member(answer, "Item1")!.ToString()!, (string?)Member(answer, "Item2"));
    }

    static void SpeedChanged(object keeper, string by, double? after)
    {
        var changed = KeeperType.GetMethod("SpeedChanged", Any, null, [typeof(string), typeof(double?)], null);
        if (changed is null) Missing("NightKeeper.SpeedChanged(string by, double? after)");
        changed.Invoke(keeper, [by, after]);
    }

    static void HoldFailed(object keeper)
    {
        var failed = KeeperType.GetMethod("HoldFailed", Any, null, Type.EmptyTypes, null);
        if (failed is null) Missing("NightKeeper.HoldFailed()");
        failed.Invoke(keeper, null);
    }

    static string ClockLine(object keeper, double hours, double speed, double? heldSpeed,
        IReadOnlyList<(string Player, double X, double Y, double Z)> sleepers,
        IReadOnlyList<(uint ItemId, string Template, double X, double Y, double Z)> props)
    {
        var line = KeeperType.GetMethod("ClockLine", Any, null,
            [typeof(double), typeof(double), typeof(double?), typeof(IReadOnlyList<(string, double, double, double)>),
             typeof(IReadOnlyList<(uint, string, double, double, double)>), typeof(IReadOnlyDictionary<uint, (string, bool)>)], null);
        if (line is null)
            Missing("NightKeeper.ClockLine(double hours, double speed, double? heldSpeed, sleepers, props, beds)");
        return (string)line.Invoke(keeper, [hours, speed, heldSpeed, sleepers, props, Beds])!;
    }

    static string HoldLine(string player) => $"time: holding the clock at normal speed ({player} asleep on {Roll})";

    const string ReleaseLine = "time: released the clock (nobody asleep on a no-skip bed)";

    // ---- Source text

    // The body of a member, from its first line to its closing brace.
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

    // A file in a system folder above the mod folder (a worktree has no ..\_toolchain).
    static string Above(string folder, string name)
    {
        for (var dir = new DirectoryInfo(ModFolder()); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, folder, name);
            if (File.Exists(path)) return File.ReadAllText(path);
        }
        Missing($"{folder}\\{name} above the mod folder");
        return "";
    }

    // ---- The pipeline, as Core120Tests makes it

    static Type PipelineType => TypeNamed("LivingLegends.Api.ItemPipeline");

    static object Pipeline()
    {
        var beds = 0u;
        var props = 0u;
        var ctor = PipelineType.GetConstructor(Any, null,
            [typeof(Func<ItemDefinition, uint>), typeof(Func<RecipeDefinition, uint>), typeof(Func<string, BedSpec, uint>),
             typeof(Func<string, PropSpec, uint>)], null);
        if (ctor is null) Missing("ItemPipeline(sendItem, sendRecipe, sendBed, sendProp)");
        return ctor.Invoke([
            (Func<ItemDefinition, uint>)(_ => 0x17e00001u), (Func<RecipeDefinition, uint>)(_ => 0x4ec00001u),
            (Func<string, BedSpec, uint>)((_, _) => 0xbed00000u + ++beds), (Func<string, PropSpec, uint>)((_, _) => 0xb0b00000u + ++props),
        ]);
    }

    static void Register(object pipeline, object spec)
    {
        var register = PipelineType.GetMethod("Register", Any, null, [typeof(string), spec.GetType()], null);
        if (register is null) Missing($"ItemPipeline.Register(string, {spec.GetType().Name})");
        register.Invoke(pipeline, ["legends-items-proof", spec]);
    }

    // ---- Tests

    [Fact]
    public void SleeperOnNoSkipBedHoldsTheClock()
    {
        var keeper = Keeper();
        Assert.Equal(("Hold", HoldLine("Marshall")), Step(keeper, Asleep(MarshallInBed), Placed(RollHere), null));
        // Kiln tells core of its own hold; still asleep, core keeps it and says nothing more.
        SpeedChanged(keeper, "living-legends", 1);
        Assert.Equal(("None", (string?)null), Step(keeper, Asleep(MarshallInBed), Placed(RollHere), 1));
        Assert.Equal(("None", (string?)null), Step(keeper, Asleep(MarshallInBed), Placed(RollHere), 1));

        // A day nap on the bedroll holds too: the hold is 1, the game's normal speed.
        var nap = Keeper();
        Assert.Equal("Hold", Step(nap, Asleep(("Marshall", 100, 50, 200)), Placed(RollHere), null).Action);

        // A bed core never registered for Living mods is no reason to hold.
        Assert.Equal(("None", (string?)null),
            Step(Keeper(), Asleep(MarshallInBed), Placed(RollHere), null, new Dictionary<uint, (string, bool)>()));
    }

    [Fact]
    public void ClockIsReleasedWhenNobodySleepsOnANoSkipBed()
    {
        var keeper = Keeper();
        Assert.Equal("Hold", Step(keeper, Asleep(MarshallInBed), Placed(RollHere), null).Action);
        Assert.Equal(("Release", ReleaseLine), Step(keeper, Nobody, Placed(RollHere), 1));
        Assert.Equal(("None", (string?)null), Step(keeper, Nobody, Placed(RollHere), null));

        // Awake but still standing on it counts as nobody asleep.
        Assert.Equal("Hold", Step(keeper, Asleep(MarshallInBed), Placed(RollHere), null).Action);
        Assert.Equal(("Release", ReleaseLine), Step(keeper, Nobody, Placed(RollHere), 1));

        // A hold Kiln refused (SetSpeed threw) is no hold: it is tried again, and never released.
        var failed = Keeper();
        Assert.Equal("Hold", Step(failed, Asleep(MarshallInBed), Placed(RollHere), null).Action);
        HoldFailed(failed);
        Assert.Equal("Hold", Step(failed, Asleep(MarshallInBed), Placed(RollHere), null).Action);
        HoldFailed(failed);
        Assert.Equal(("None", (string?)null), Step(failed, Nobody, Placed(RollHere), null));
    }

    [Fact]
    public void OneNoSkipSleeperKeepsTheNightForAll()
    {
        var keeper = Keeper();
        var ana = ("Ana", 100.0, 50.0, 200.0);
        var bo = ("Bo", 120.0, 50.0, 200.0);
        var cotByAna = (CotId, CotTemplate, 100.2, 50.0, 200.5);
        var rollByBo = (RollId, RollTemplate, 120.3, 49.9, 200.8);

        // Ana on a cot (skips the night), Bo on the bedroll: Bo's bed holds the clock for both.
        Assert.Equal(("Hold", HoldLine("Bo")), Step(keeper, Asleep(ana, bo), Placed(cotByAna, rollByBo), null));
        Assert.Equal(("None", (string?)null), Step(keeper, Asleep(ana, bo), Placed(cotByAna, rollByBo), 1));
        // Bo gets up, Ana sleeps on: the game decides again.
        Assert.Equal(("Release", ReleaseLine), Step(keeper, Asleep(ana), Placed(cotByAna, rollByBo), 1));

        // Both on beds that skip the night (one core's, one the game's): no hold.
        var gameCotByBo = (GameCotId, GameCotTemplate, 120.2, 50.0, 200.4);
        Assert.Equal(("None", (string?)null), Step(Keeper(), Asleep(ana, bo), Placed(cotByAna, gameCotByBo), null));
    }

    [Fact]
    public void NearestBedInTheTwoMetreBoxDecides()
    {
        // A cot 0.3 m away and the bedroll 1.5 m away: the cot is nearest, so no hold.
        var cotClose = (CotId, CotTemplate, 100.2, 50.0, 200.2);
        var rollFurther = (RollId, RollTemplate, 101.5, 50.0, 200.0);
        Assert.Equal(("None", (string?)null), Step(Keeper(), Asleep(MarshallInBed), Placed(rollFurther, cotClose), null));

        // A game bed nearer than the bedroll decides the same way.
        var gameCotClose = (GameCotId, GameCotTemplate, 100.1, 50.0, 200.1);
        Assert.Equal(("None", (string?)null), Step(Keeper(), Asleep(MarshallInBed), Placed(rollFurther, gameCotClose), null));

        // Something that isn't a bed (a chest) is never the nearest bed.
        var chestClose = (ChestId, ChestTemplate, 100.1, 50.0, 200.0);
        Assert.Equal(("Hold", HoldLine("Marshall")), Step(Keeper(), Asleep(MarshallInBed), Placed(chestClose, rollFurther), null));

        // Just inside the box on every axis (1.9 m each way) still counts.
        var rollAtCorner = (RollId, RollTemplate, 101.9, 51.9, 198.1);
        Assert.Equal("Hold", Step(Keeper(), Asleep(MarshallInBed), Placed(rollAtCorner), null).Action);

        // Outside it on any one axis (2.5 m) is no bed.
        foreach (var outside in new[] { (102.5, 50.0, 200.0), (100.0, 47.5, 200.0), (100.0, 50.0, 202.5) })
        {
            var far = (RollId, RollTemplate, outside.Item1, outside.Item2, outside.Item3);
            Assert.Equal(("None", (string?)null), Step(Keeper(), Asleep(MarshallInBed), Placed(far), null));
        }
    }

    [Fact]
    public void AnotherModsHoldIsLeftAlone()
    {
        var keeper = Keeper();
        SpeedChanged(keeper, "fast-days", 4);
        Assert.Equal(("LeaveAlone", "time: left the clock alone, fast-days holds it at 4"),
            Step(keeper, Asleep(MarshallInBed), Placed(RollHere), 4));
        // Logged once for that hold.
        Assert.Equal(("None", (string?)null), Step(keeper, Asleep(MarshallInBed), Placed(RollHere), 4));
        Assert.Equal(("None", (string?)null), Step(keeper, Nobody, Placed(RollHere), 4));

        // The other mod lets go while Marshall still sleeps on the bedroll: core holds now.
        SpeedChanged(keeper, "fast-days", null);
        Assert.Equal(("Hold", HoldLine("Marshall")), Step(keeper, Asleep(MarshallInBed), Placed(RollHere), null));

        // Kiln's /creative cycle stopped the sun (speed 0); a hold whose maker core never heard of is "another mod".
        var creative = Keeper();
        SpeedChanged(creative, "kiln", 0);
        Assert.Equal(("LeaveAlone", "time: left the clock alone, kiln holds it at 0"),
            Step(creative, Asleep(MarshallInBed), Placed(RollHere), 0));
        Assert.Equal(("LeaveAlone", "time: left the clock alone, another mod holds it at 2.5"),
            Step(Keeper(), Asleep(MarshallInBed), Placed(RollHere), 2.5));

        // Nobody on a no-skip bed: nothing to say about another mod's hold.
        Assert.Equal(("None", (string?)null), Step(Keeper(), Nobody, Placed(RollHere), 4));
    }

    [Fact]
    public void AnotherModTakingTheClockEndsCoresHold()
    {
        var keeper = Keeper();
        Assert.Equal("Hold", Step(keeper, Asleep(MarshallInBed), Placed(RollHere), null).Action);
        SpeedChanged(keeper, "living-legends", 1);
        SpeedChanged(keeper, "fast-days", 4);

        var still = Step(keeper, Asleep(MarshallInBed), Placed(RollHere), 4);
        Assert.Equal(("LeaveAlone", "time: left the clock alone, fast-days holds it at 4"), still);
        // Marshall gets up: core never releases a hold that is no longer its own.
        Assert.Equal(("None", (string?)null), Step(keeper, Nobody, Placed(RollHere), 4));
        Assert.Equal(("None", (string?)null), Step(keeper, Nobody, Placed(RollHere), null));

        // The clock let go by someone else while core held it (HeldSpeed reads null): core's hold is gone, not released.
        var dropped = Keeper();
        Assert.Equal("Hold", Step(dropped, Asleep(MarshallInBed), Placed(RollHere), null).Action);
        SpeedChanged(dropped, "kiln", null);
        Assert.Equal(("None", (string?)null), Step(dropped, Nobody, Placed(RollHere), null));
    }

    [Fact]
    public void ClockLineSaysTimeSpeedHolderAndSleepers()
    {
        var keeper = Keeper();
        Assert.Equal("clock: 13:30 speed 1 held none by game; nobody asleep",
            ClockLine(keeper, 13.5, 1, null, Nobody, Placed()));

        Step(keeper, Asleep(MarshallInBed), Placed(RollHere), null);
        SpeedChanged(keeper, "living-legends", 1);
        Assert.Equal($"clock: 22:05 speed 1 held 1 by living-legends; Marshall asleep on {Roll}",
            ClockLine(keeper, 22 + 5 / 60.0, 1, 1, Asleep(MarshallInBed), Placed(RollHere)));

        // The game's own sleep speeding the night up, as test.2 step F saw it (6.87 h): one on a game bed, one on none.
        var game = Keeper();
        var ana = ("Ana", 100.0, 50.0, 200.0);
        var bo = ("Bo", 300.0, 50.0, 200.0);
        Assert.Equal("clock: 06:52 speed 12.5 held none by game; Ana asleep on a game bed; Bo asleep on no bed",
            ClockLine(game, 6.87, 12.5, null, Asleep(ana, bo), Placed((GameCotId, GameCotTemplate, 100.2, 50.0, 200.3))));

        var other = Keeper();
        SpeedChanged(other, "fast-days", 4);
        Assert.Equal($"clock: 23:59 speed 4 held 4 by fast-days; Marshall asleep on {Cot}",
            ClockLine(other, 23.999, 4, 4, Asleep(MarshallInBed), Placed((CotId, CotTemplate, 100.2, 50.0, 200.2))));
    }

    [Fact]
    public void ClockCommandIsAdminAndReadOnly()
    {
        var command = Command("legends test clock");
        Assert.Equal("Admin", PermissionOf(command));
        Assert.Contains("clock", DescriptionOf(command), StringComparison.OrdinalIgnoreCase);

        var method = CoreSources().Select(f => f.Text)
            .Select(t => Regex.Match(t, "\\[Command\\(\"legends test clock\"[^\\n]*\\n\\s*string (\\w+)\\("))
            .FirstOrDefault(m => m.Success);
        if (method is null) Missing("the method under [Command(\"legends test clock\")]");
        var body = SourceWith($"string {method.Groups[1].Value}(");
        Assert.Contains("ClockLine(", body);
        Assert.Contains("Log.Info(", body);
        Assert.DoesNotContain("SetSpeed", body);
        Assert.DoesNotContain("Time.Set(", body);
    }

    [Fact]
    public void CoreHoldsTheClockFromTheWorldTick()
    {
        var hold = SourceWith("void HoldTheNight(");
        foreach (var text in new[] { "Time.CanSetSpeed", "Time.SetSpeed(1)", "Time.SetSpeed(null)", "Time.HeldSpeed", "IsSleeping",
                                     "Build.Props(", ".Step(", "HoldFailed(", "BedsById(" })
            Assert.Contains(text, hold);

        var tick = SourceWith("void OnPre(");
        Assert.Contains("HoldTheNight()", tick);

        var heard = CoreSources().Select(f => f.Text).Any(t => Regex.IsMatch(t, "\\[Subscribe\\]\\s*\\n\\s*void \\w+\\(TimeSpeedChangedEvent "));
        Assert.True(heard, "missing: a [Subscribe] method taking TimeSpeedChangedEvent");
        Assert.Contains(StatementsStartingWith(".SpeedChanged("), s => s.Contains("e.By") && s.Contains("e.After"));

        // No Options switch of its own (Q5).
        foreach (var config in new[] { typeof(LegendsConfig), typeof(LegendsWorldConfig) })
            Assert.DoesNotContain(config.GetProperties(Any), p => p.Name.Contains("Night", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BedsByIdLinksPlacedBedsToTheirSpecs()
    {
        var pipeline = Pipeline();
        Register(pipeline, new BedSpec { Name = "proof-bed", LooksLike = GameCotTemplate, DisplayName = "Proof Bed" });
        Register(pipeline, new BedSpec
        {
            Name = "proof-bedroll", LooksLike = "Prop_Decoration_Comfort1_T0_Bed_CrudeMatress", DisplayName = "Proof Bedroll",
            SkipsNight = false,
        });
        Register(pipeline, new BedSpec { Name = "Bad Name", LooksLike = GameCotTemplate, DisplayName = "Refused" });
        Register(pipeline, new PropSpec { Name = "proof-tent", LooksLike = "Prop_Decoration_Ancients_Banner_Standing_01", DisplayName = "Tent" });

        var byId = PipelineType.GetMethod("BedsById", Any, null, Type.EmptyTypes, null);
        if (byId is null) Missing("ItemPipeline.BedsById()");
        Assert.False(byId.IsPublic, "BedsById stays off the public API (api-surface.json unchanged)");
        var beds = (IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)>)byId.Invoke(pipeline, null)!;
        Assert.Equal(2, beds.Count);
        Assert.Equal((Cot, true), beds[CotId]);
        Assert.Equal((Roll, false), beds[RollId]);
    }

    [Fact]
    public void ProofBedrollLiesHeadOnPillow()
    {
        var folder = Path.Combine(ModFolder(), "proof", "LegendsItemsProof");
        var project = Path.Combine(folder, "LegendsItemsProof.csproj");
        if (!File.Exists(project)) Missing("proof/LegendsItemsProof/LegendsItemsProof.csproj");
        Assert.Matches(new Regex("<Version>0\\.2\\.0-test\\.[0-9]+</Version>"), File.ReadAllText(project));

        var code = File.ReadAllText(Path.Combine(folder, "LegendsItemsProofMod.cs"));
        var at = code.IndexOf("Name = \"proof-bedroll\"", StringComparison.Ordinal);
        if (at < 0) Missing("the proof-bedroll BedSpec in LegendsItemsProofMod.cs");
        var lies = Regex.Match(code[at..], "Lies\\s*=\\s*new SpotSpec\\s*\\{[^}]*Facing\\s*=\\s*(-?[0-9.]+)");
        if (!lies.Success) Missing("Lies = new SpotSpec { ... Facing = ... } on the proof bedroll");
        Assert.Equal("90", lies.Groups[1].Value);
    }

    [Fact]
    public void VersionAndDocsSayWhatChanged()
    {
        Assert.StartsWith("1.3.0", VersionOfCore());
        Assert.Equal("1.5", StaticValue(typeof(Legends), "Contract"));
        var surface = ReadModFile("integration", "api-surface.json");
        foreach (var name in new[] { "NightKeeper", "ClockAction", "BedsById", "HoldTheNight" })
            Assert.DoesNotContain(name, surface);

        var changelog = ReadModFile("CHANGELOG.md");
        var start = changelog.IndexOf("## [1.2.0]", StringComparison.Ordinal);
        if (start < 0) Missing("## [1.2.0] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        var unreleased = end < 0 ? changelog[start..] : changelog[start..end];
        foreach (var text in new[] { "speed", "legends test clock" })
            Assert.Contains(text, unreleased);

        var row = Above("_toolchain", "KILN-COMMANDS.md").Split('\n')
            .FirstOrDefault(l => l.StartsWith("| `legends test clock", StringComparison.Ordinal));
        if (row is null) Missing("the `legends test clock` row in KILN-COMMANDS.md");
        foreach (var text in new[] { "Admin", "clock:", "held", "asleep on" })
            Assert.Contains(text, row);

        var limits = Above("_workspace", "MODDING-LIMITS.md").Split('\n');
        Assert.Contains(limits, l => l.Contains("SkipsNight") && l.Contains("speed") && l.Contains("skip no night"));
    }
}

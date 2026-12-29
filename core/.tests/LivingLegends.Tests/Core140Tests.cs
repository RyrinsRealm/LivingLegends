using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShape140;

namespace LivingLegends.Tests;

// Core 1.4.0, story and speech (spec: .modkit/specs/core-1.4/SPEC.md): story flags and a side per player in the world's
// save, lines that follow a player's own story, speech priority, survivor keys behind the door, setting groups and
// search, contract 1.6.
public class Core140Tests
{
    const string P1 = "character:76561198000000001:1";
    const string P2 = "character:76561198000000002:1";
    const string P3 = "character:76561198000000003:1";
    const string Manifest = "legends.module.json";

    static string OneLine(string text) => Regex.Replace(text, @"\s+", " ");

    // ---- Story flags in the world's save (rules 1 to 5, Q3)

    [Fact]
    public void StoryFlagsLiveInTheWorldSave()
    {
        var state = new LegendState();
        var flags = FlagsOver(state);
        Assert.True(SetIn(flags, P1, "lore.step", 3).Ok);
        Assert.Equal(3, flags.Get(P1, "lore.step"));
        Assert.Equal(0, flags.Get(P2, "lore.step"));

        var stories = StoriesOf(state);
        Assert.True(stories.Contains(P1), "the flag isn't under the player's key in LegendState.Story");
        Assert.Equal(3L, FlagsOf(stories[P1]!)["lore.step"]);

        // Saved with the world and read back.
        var back = JsonSerializer.Deserialize<LegendState>(JsonSerializer.Serialize(state))!;
        Assert.Equal(3, FlagsOver(back).Get(P1, "lore.step"));

        // 0 is "not set", so it leaves the save.
        Assert.True(SetIn(flags, P1, "lore.step", 0).Ok);
        Assert.False(FlagsOf(stories[P1]!).ContainsKey("lore.step"));
    }

    [Fact]
    public void StoryFlagsHaveNoCap()
    {
        var state = new LegendState();
        var flags = FlagsOver(state);
        var names = Enumerable.Range(1, 300).Select(i => $"lore.step{i}").ToList();
        // Nobody is in the game: a flag can be set for a player who is away.
        foreach (var name in names) Assert.True(SetIn(flags, P3, name, 1).Ok, name);
        foreach (var name in names) Assert.Equal(1, flags.Get(P3, name));
        Assert.Equal(300, flags.Names.Intersect(names).Count());
        Assert.Empty(state.Counters); // no ModValue is defined for a story flag any more
    }

    [Fact]
    public void OldFlagsCopyOnceAtJoin()
    {
        var state = new LegendState();
        var flags = FlagsOver(state);
        Assert.True(SetIn(flags, P1, "lore.met", 9).Ok); // set from 1.4.0 before the player came back
        var old = new Dictionary<string, long> { ["lore.step"] = 3, ["lore.none"] = 0, ["lore.met"] = 5 };

        Assert.True(CopyOnce(flags, P1, old));
        Assert.Equal(3, flags.Get(P1, "lore.step"));
        Assert.Equal(9, flags.Get(P1, "lore.met")); // what 1.4.0 already holds wins
        var story = StoriesOf(state)[P1]!;
        Assert.False(FlagsOf(story).ContainsKey("lore.none"));
        Assert.Equal(true, Member(story, "Copied"));

        // Once only: a flag cleared later doesn't come back at the next join.
        Assert.True(SetIn(flags, P1, "lore.step", 0).Ok);
        Assert.False(CopyOnce(flags, P1, old));
        Assert.Equal(0, flags.Get(P1, "lore.step"));

        // Core runs it from the join and from a world whose data opens with players in it (rule 3).
        Assert.Contains(".CopyOnce(", AllSources());
    }

    [Fact]
    public void WorldSideGoesToEachPlayerOnce()
    {
        var state = new LegendState { Side = "shadow" };
        var flags = FlagsOver(state);
        var none = new Dictionary<string, long>();

        Assert.True(CopyOnce(flags, P1, none));
        Assert.Equal("shadow", SideIn(flags, P1));
        Assert.True(SetSideIn(flags, P1, "light").Ok);
        Assert.False(CopyOnce(flags, P1, none));
        Assert.Equal("light", SideIn(flags, P1)); // copied once, never again

        Assert.True(SetSideIn(flags, P2, "light").Ok); // picked their own before their copy ran
        Assert.True(CopyOnce(flags, P2, none));
        Assert.Equal("light", SideIn(flags, P2));

        Assert.True(CopyOnce(flags, P3, none));
        Assert.Equal("shadow", SideIn(flags, P3));
        Assert.Equal("shadow", state.Side); // the old world side stays for old chapters and mods
    }

    [Fact]
    public void OldSavesLoadUnchanged()
    {
        // What core 1.3.0 keeps in WorldData "legends".
        const string saved = """
            {"Side":"light","Flags":["bridge.built"],"Counters":["flag.lore.step","welcome.seen"],"WorkSpotHintShown":true,
             "Camps":[],"PacksOwed":[]}
            """;
        var state = JsonSerializer.Deserialize<LegendState>(saved)!;
        Assert.Empty(StoriesOf(state));
        Assert.Equal("light", state.Side);
        Assert.Contains("bridge.built", state.Flags);
        Assert.Equal(2, state.Counters.Count);

        var again = JsonNode.Parse(JsonSerializer.Serialize(state))!.AsObject();
        Assert.Equal("light", again["Side"]!.GetValue<string>());
        Assert.Equal(["bridge.built"], again["Flags"]!.AsArray().Select(f => f!.GetValue<string>()));
        Assert.Equal(2, again["Counters"]!.AsArray().Count);
        Assert.True(again["WorkSpotHintShown"]!.GetValue<bool>());

        // A player who hasn't joined since keeps nothing new until their copy runs.
        var flags = FlagsOver(state);
        Assert.Equal(0, flags.Get(P1, "lore.step"));
        Assert.Equal("none", SideIn(flags, P1));
    }

    [Fact]
    public void EachPlayerHasASide()
    {
        var sideOf = typeof(Legends).GetMethod("SideOf", BindingFlags.Public | BindingFlags.Static, [typeof(string)]);
        if (sideOf is null || sideOf.ReturnType != typeof(string)) Missing("static string Legends.SideOf(string playerKey)");
        var setSide = typeof(Legends).GetMethod("SetSide", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(string)]);
        if (setSide is null || setSide.ReturnType != typeof(bool)) Missing("static bool Legends.SetSide(string playerKey, string side)");
        // No world runs here: nothing is set and nothing throws.
        Assert.Equal("none", sideOf.Invoke(null, [P1]));
        Assert.Equal(false, setSide.Invoke(null, [P1, "light"]));
        Assert.Equal("none", Legends.Side); // the world side, as before

        var flags = FlagsOver(new LegendState());
        Assert.Equal("none", SideIn(flags, P1));
        Assert.True(SetSideIn(flags, P1, "shadow").Ok);
        Assert.Equal("shadow", SideIn(flags, P1));
        Assert.Equal("none", SideIn(flags, P2));
        var (ok, why) = SetSideIn(flags, P1, "purple");
        Assert.False(ok);
        Assert.Contains("light", why ?? "");
        Assert.Equal("shadow", SideIn(flags, P1));
    }

    // ---- Lines that follow a player's own story (rules 6 to 12, Q2, Q4, Q5)

    [Fact]
    public void WhenReadsThePlayersOwnStory()
    {
        var world = new LegendState { Side = "shadow" };
        world.Flags.Add("bridge.built");
        var light = Story("light", ("lore.step", 2));

        Assert.True(Holds("side:light", world, light));
        Assert.False(Holds("side:shadow", world, light)); // the world's side is not the player's
        Assert.True(Holds("story:lore.step", world, light));
        Assert.False(Holds("!story:lore.step", world, light));
        Assert.False(Holds("story:lore.met", world, light));
        Assert.True(Holds("!story:lore.met", world, light));
        Assert.True(Holds("story:lore.step>=2", world, light));
        Assert.False(Holds("story:lore.step>=3", world, light));
        Assert.True(Holds("story:lore.step=2", world, light));
        Assert.False(Holds("story:lore.step=3", world, light));
        Assert.True(Holds("flag:bridge.built", world, light)); // world flags as before
        Assert.False(Holds("!flag:bridge.built", world, light));
        Assert.False(Holds("flag:bridge.burnt", world, light));
        Assert.False(Holds("moon:full", world, light));

        foreach (var c in new[] { "side:light", "story:lore.step", "!story:lore.step", "story:lore.step>=2" }) Assert.True(IsPerPlayer(c), c);
        foreach (var c in new[] { "flag:bridge.built", "!flag:bridge.built" }) Assert.False(IsPerPlayer(c), c);
    }

    [Fact]
    public void PerPlayerLinesNeedEveryoneNearToMatch()
    {
        var world = new LegendState();
        world.Flags.Add("bridge.built");
        var light = Story("light");
        var shadow = Story("shadow");

        Assert.False(HoldsForAll("side:light", world, light, shadow));
        Assert.True(HoldsForAll("side:light", world, light, Story("light")));
        Assert.True(HoldsForAll("flag:bridge.built", world, light, shadow));
        Assert.False(HoldsForAll("side:light", world)); // nobody near: a per-player line has nobody to match

        var lines = new VillagerLines
        {
            Idle = ["plain"],
            When = [new WhenLines { If = "side:light", Idle = ["for light"] }],
        };
        Assert.Equal(["plain"], PoolFor(lines, "idle", world, light, shadow));
        var both = PoolFor(lines, "idle", world, light);
        Assert.Contains("plain", both);
        Assert.Contains("for light", both);
    }

    [Fact]
    public void GreetingIsPickedForEachPlayer()
    {
        var world = new LegendState { Side = "shadow" };
        var lines = new VillagerLines
        {
            When =
            [
                new WhenLines { If = "side:light", Greetings = ["for light"] },
                new WhenLines { If = "side:shadow", Greetings = ["for shadow"] },
                new WhenLines { If = "side:light", Greetings = ["Hello, {player}."] },
            ],
        };
        var choices = Choices(lines, "greetings");
        var texts = choices.Cast<object>().Select(TextOf).ToList();
        Assert.Contains("for light", texts);
        Assert.Contains("for shadow", texts);
        Assert.DoesNotContain("Hello, {player}.", texts); // one text for every game: a name would be wrong for the others

        Assert.Equal("for light", texts[IndexFor(choices, world, Story("light"))]);
        Assert.Equal("for shadow", texts[IndexFor(choices, world, Story("shadow"))]);
        Assert.Equal(-1, IndexFor(choices, world, Story("none"))); // the game's own greeting

        var all = AllSources();
        Assert.Contains("SpeechPick.By(", all); // Kiln asks the host for each player's line
        Assert.Contains("Npcs.Farewells(", all); // goodbyes picked the same way
    }

    // ---- Speech priority (rules 13 to 16, Q10)

    [Fact]
    public void ChapterLinesCarryAPriority()
    {
        var villager = new VillagerLines();
        Assert.Equal(5, PriorityOf(villager));
        var when = new WhenLines();
        Assert.Null(Member(when, "Priority")); // null: the villager's

        var validate = Method(typeof(Chapters), "Validate", typeof(LegendsFile));
        void Check(int villagerPriority, int? whenPriority)
        {
            var v = new VillagerLines { Greetings = ["Hi."], When = [new WhenLines { If = "side:light", Idle = ["Light."] }] };
            SetMember(v, "Priority", villagerPriority);
            SetMember(v.When[0], "Priority", whenPriority);
            var file = new LegendsFile { Chapter = "test", Villagers = new() { ["carpenter01"] = v } };
            try { validate.Invoke(null, [file]); }
            catch (TargetInvocationException e) when (e.InnerException is JsonException) { throw e.InnerException; }
        }
        Check(10, 1);
        Check(1, null);
        foreach (var (villagerPriority, whenPriority) in new[] { (11, (int?)null), (0, null), (5, 11), (5, 0) })
            Assert.Throws<JsonException>(() => Check(villagerPriority, whenPriority));
    }

    [Fact]
    public void HigherPriorityLinesArePickedFirst()
    {
        var lines = new VillagerLines
        {
            Idle = ["plain"],
            When = [new WhenLines { If = "flag:bridge.built", Idle = ["news"] }],
        };
        SetMember(lines.When[0], "Priority", 8);
        var quiet = new LegendState();
        var news = new LegendState();
        news.Flags.Add("bridge.built");
        Assert.Equal(["news"], PoolFor(lines, "idle", news, Story()));
        Assert.Equal(["plain"], PoolFor(lines, "idle", quiet, Story()));
    }

    [Fact]
    public void ALowerLineNeverCutsOffAHigherOne()
    {
        var ranks = Make(RanksType);
        Assert.True(Take(ranks, 1, 10, 0, 360)); // Larder's hunger line, shown for 6 s
        Assert.False(Take(ranks, 1, 5, 100, 460)); // a chapter's idle line waits
        Assert.True(Take(ranks, 2, 5, 100, 460)); // another villager is free
        Assert.True(Take(ranks, 1, 10, 200, 560)); // as high replaces it
        Assert.False(Take(ranks, 1, 9, 559, 900));
        Assert.True(Take(ranks, 1, 1, 560, 900)); // it has ended
        Assert.False(Take(ranks, 3, 0, 0, 360)); // 1 to 10 only
        Assert.False(Take(ranks, 3, 11, 0, 360));
        Assert.True(Take(ranks, 3, 1, 0, 360));
    }

    [Fact]
    public void SayTakesAPriorityAndACondition()
    {
        Assert.Equal(5, StaticValue(typeof(Legends), "DefaultSpeechPriority"));
        var say = typeof(Legends).GetMethod("Say", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(string), typeof(int)]);
        if (say is null || say.ReturnType != typeof(bool)) Missing("static bool Legends.Say(string villagerKey, string line, int priority)");
        var sayIf = typeof(Legends).GetMethod("Say", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(string), typeof(int), typeof(string)]);
        if (sayIf is null || sayIf.ReturnType != typeof(bool)) Missing("static bool Legends.Say(string villagerKey, string line, int priority, string when)");
        Assert.NotNull(typeof(Legends).GetMethod("Say", [typeof(string), typeof(string)])); // contract 1.0's call stays

        // No world here: each says no and none throws, a bad priority or condition included.
        Assert.Equal(false, say.Invoke(null, ["carpenter01", "Hm.", 10]));
        Assert.Equal(false, say.Invoke(null, ["carpenter01", "Hm.", 0]));
        Assert.Equal(false, say.Invoke(null, ["carpenter01", "Hm.", 11]));
        Assert.Equal(false, sayIf.Invoke(null, ["carpenter01", "Hm.", 5, "side:light"]));
        Assert.Equal(false, sayIf.Invoke(null, ["carpenter01", "Hm.", 5, "moon:full"]));
    }

    [Fact]
    public void PlayerLinesSwitchStartsOff()
    {
        var property = typeof(LegendsConfig).GetProperty("PlayerLines");
        if (property is null || property.PropertyType != typeof(bool)) Missing("bool LegendsConfig.PlayerLines");
        Assert.Equal(false, property.GetValue(new LegendsConfig()));
        Assert.Contains(property.CustomAttributes, a => a.AttributeType.Name == "SyncedAttribute");
        Assert.Contains("\"playerlines\"", AllSources()); // legends switch playerlines on|off, and living-legends:playerlines
    }

    // ---- Survivor keys behind the door (rule 17)

    [Fact]
    public void SurvivorKeysAreReadOnlyInTheApi()
    {
        var property = typeof(Legends).GetProperty("Villagers", BindingFlags.Public | BindingFlags.Static);
        if (property is null || property.PropertyType != KeysType) Missing("static SurvivorKeys Legends.Villagers { get; }");
        var keys = property.GetValue(null)!;

        Assert.Equal("carpenter01", Run(keys, "KeyOf", [typeof(uint)], 0xbed87b01u));
        Assert.Equal("carpenter01", Run(keys, "KeyOf", [typeof(uint)], 0xc8712cfau)); // a copy in another base
        Assert.Null(Run(keys, "KeyOf", [typeof(uint)], 1u));
        Assert.Equal("Cade Hawthorn", Run(keys, "NameOf", [typeof(string)], "carpenter01"));
        Assert.Null(Run(keys, "NameOf", [typeof(string)], "nobody01"));
        var ids = (IReadOnlyCollection<uint>)Run(keys, "NpcIdsOf", [typeof(string)], "carpenter01")!;
        Assert.Equal(5, ids.Count);

        var all = Names(Member(keys, "All"));
        Assert.Equal(28, all.Count);
        Assert.Equal(VillagerKeys.Names.Keys.Order(), all.Order());

        // Nothing a mod gets back changes the table.
        if (Member(keys, "All") is IList<string> list && !list.IsReadOnly) list.Clear();
        Assert.Equal(28, Names(Member(keys, "All")).Count);
        Assert.DoesNotContain(KeysType.GetProperties(), p => p.SetMethod is { IsPublic: true });
        Assert.Empty(KeysType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && m.Name is not ("KeyOf" or "NameOf" or "NpcIdsOf")));
    }

    // ---- Setting groups and search (rules 18 to 21, Q11)

    static Setting Days(string name, Action<double>? write = null) => Setting.Number(name, 1, 30, 1, () => 5, write ?? (_ => { }));

    [Fact]
    public void SettingsCanBeGrouped()
    {
        var written = new List<double>();
        var beef = InGroup(Days("beef-days"), "Meat");
        var pork = InGroup(Days("pork-days"), "Meat");
        var carrot = InGroup(Days("carrot-days", written.Add), "Vegetables");
        var spoilage = Setting.Switch("spoilage", () => true, _ => { });
        Assert.Equal("Meat", GroupOf(beef));
        Assert.Null(GroupOf(spoilage));

        var registry = new SettingsRegistry();
        registry.Register("living-test", "Living Test", [spoilage, beef, carrot, pork]);
        Assert.Equal(["Meat", "Vegetables"], Names(Run(registry, "GroupsOf", [typeof(string)], "living-test")));
        Assert.Equal(["beef-days", "pork-days"], Names(Run(registry, "NamesIn", [typeof(string), typeof(string)], "living-test", "Meat")));
        Assert.Empty(Names(Run(registry, "NamesIn", [typeof(string), typeof(string)], "living-test", "Fish")));

        // legends set reaches a grouped setting by its name, as before.
        Assert.True(registry.SetFromCommand("living-test:carrot-days", "7").Ok);
        Assert.Equal([7.0], written);

        var intensity = Setting.Intensity(() => IntensityChoice.Linked, _ => { });
        Assert.Throws<ArgumentException>(() => InGroup(intensity, "Meat")); // it always goes first
        Assert.Throws<ArgumentException>(() => InGroup(Days("x"), ""));
        Assert.Throws<ArgumentException>(() => InGroup(Days("x"), new string('a', 41)));
        Assert.Throws<ArgumentException>(() => InGroup(Days("x"), "Meat!"));
    }

    [Fact]
    public void SearchShowsOnlyMatchingSettings()
    {
        var registry = new SettingsRegistry();
        registry.Register("living-test", "Living Test",
            [Setting.Switch("spoilage", () => true, _ => { }), InGroup(Days("beef-days"), "Meat"), InGroup(Days("pork-days"), "Meat"), Days("carrot-days")]);
        IReadOnlyList<string> Find(string mod, string text) => Names(Run(registry, "Find", [typeof(string), typeof(string)], mod, text));

        Assert.Equal(["beef-days", "pork-days", "carrot-days"], Find("living-test", "DAYS"));
        Assert.Equal(["beef-days"], Find("living-test", " beef "));
        Assert.Equal(["spoilage", "beef-days", "pork-days", "carrot-days"], Find("living-test", ""));
        Assert.Empty(Find("living-test", "fish"));
        Assert.Empty(Find("living-other", "beef"));
    }

    static string SampleModOn(string core, JsonObject manifest)
    {
        var folder = SampleMod(manifest);
        var project = Path.Combine(folder, "LivingTest.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace(">=1.0.2", core));
        return folder;
    }

    static JsonObject Grouped(string contract, params (string Name, string[] Settings)[] groups)
    {
        var manifest = GoodManifest();
        manifest["contract"] = contract;
        var settings = manifest["settings"]!.AsObject();
        settings["numbers"] = new JsonArray(
            new JsonObject { ["name"] = "beef-days", ["min"] = 1, ["max"] = 30, ["step"] = 1 },
            new JsonObject { ["name"] = "pork-days", ["min"] = 1, ["max"] = 30, ["step"] = 1 },
            new JsonObject { ["name"] = "carrot-days", ["min"] = 1, ["max"] = 30, ["step"] = 1 });
        settings["groups"] = new JsonArray(groups.Select(g =>
            (JsonNode)new JsonObject { ["name"] = g.Name, ["settings"] = new JsonArray(g.Settings.Select(s => (JsonNode)JsonValue.Create(s)!).ToArray()) }).ToArray());
        return manifest;
    }

    static IReadOnlyList<string> Validate(string core, JsonObject manifest) => Lines(RunTool("validate", SampleModOn(core, manifest)).Output);

    [Fact]
    public void ValidatorChecksSettingGroups()
    {
        var good = Grouped("1.6", ("Meat", ["beef-days", "pork-days"]), ("Vegetables", ["carrot-days"]));
        var (code, output) = RunTool("validate", SampleModOn(">=1.4.0", good));
        Assert.DoesNotContain(": expected ", output);
        Assert.Equal(0, code);

        Assert.Contains($"{Manifest}: contract: expected 1.6 or newer (the mod groups its settings), found 1.5",
            Validate(">=1.4.0", Grouped("1.5", ("Meat", ["beef-days"]))));
        Assert.Contains("LivingTest.csproj: dependencies: expected living-legends at >=1.4.0 (contract 1.6: story flags in the world's save, "
                        + "a side per player, lines per player, speech priority, setting groups and survivor keys came with it), found >=1.3.0",
            Validate(">=1.3.0", Grouped("1.6", ("Meat", ["beef-days"]))));
        Assert.Contains($"{Manifest}: settings.groups[0].settings: expected names from the mod's own settings, found fish-days",
            Validate(">=1.4.0", Grouped("1.6", ("Meat", ["fish-days"]))));
        Assert.Contains($"{Manifest}: settings.groups[1].settings: expected a setting in one group only, found beef-days",
            Validate(">=1.4.0", Grouped("1.6", ("Meat", ["beef-days"]), ("Vegetables", ["beef-days"]))));
        Assert.Contains($"{Manifest}: settings.groups[0].name: expected a group name (letters, digits, spaces, ', & and -, 1 to 40 characters), found Meat!",
            Validate(">=1.4.0", Grouped("1.6", ("Meat!", ["beef-days"]))));
        Assert.Contains($"{Manifest}: settings.groups[1].name: expected a group name not used before in this mod, found Meat",
            Validate(">=1.4.0", Grouped("1.6", ("Meat", ["beef-days"]), ("Meat", ["pork-days"]))));
    }

    // ---- Contract 1.6, commands, the proof mod and the docs (rules 22 to 28)

    [Fact]
    public void ContractIs16WithStoryAndSpeech()
    {
        Assert.Equal("1.6", StaticValue(typeof(Legends), "Contract"));
        foreach (var old in new[] { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5", "1.6" }) Assert.True(Legends.Supports(old, "living-old"), old);
        Assert.False(Legends.Supports("1.7", "living-future"));
        Assert.False(Legends.Supports("2.0", "living-later"));
        foreach (var part in new[] { "items", "props", "item-models", "hip-models", "colliders", "links", "packs",
                     "story", "player-lines", "speech-priority", "setting-groups", "villager-keys" })
            Assert.True(Legends.Has(part), part);
        foreach (var other in new[] { "walking", "work-spots", "remake", "" }) Assert.False(Legends.Has(other), other);
        Assert.StartsWith("1.4.0", VersionOfCore());
        Assert.Equal("1.4.0", StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Version"));
    }

    [Fact]
    public void StoryCommandsAreThere()
    {
        var story = Command("legends story");
        Assert.Equal("Admin", PermissionOf(story));
        Assert.Contains("[player name]", DescriptionOf(story));

        var side = DescriptionOf(Command("legends side"));
        Assert.Contains("[player name]", side);
        Assert.Contains("legends side world", side);
        Assert.Contains("[player name or key]", DescriptionOf(Command("legends flags set")));

        var say = Command("legends test say");
        Assert.Equal("Admin", PermissionOf(say));
        Assert.Contains("<villager key> <priority> <line>", DescriptionOf(say));
        var sayIf = Command("legends test say-if");
        Assert.Equal("Admin", PermissionOf(sayIf));
        Assert.Contains("<villager key> <condition> <line>", DescriptionOf(sayIf));
        var groups = Command("legends test groups");
        Assert.Equal("Admin", PermissionOf(groups));
        Assert.Contains("on|off", DescriptionOf(groups));

        var all = AllSources();
        foreach (var line in new[] { "story: ", "say: ", "story-lines: " }) Assert.Contains(line, all); // kiln.log lines (rule 27)
        foreach (var part in new[] { "story", "player-lines", "speech-priority", "setting-groups", "villager-keys" })
            Assert.Contains($"{part}: ", all); // in the legends contract answer
    }

    [Fact]
    public void ProofSetsAFlagThroughCore()
    {
        var project = Core130Fix2Tests.ProofFile("LegendsItemsProof.csproj");
        var version = Regex.Match(project, @"<Version>0\.2\.0-test\.(\d+)</Version>");
        Assert.InRange(version.Success ? int.Parse(version.Groups[1].Value) : 0, 18, int.MaxValue);
        var source = Core130Fix2Tests.ProofFile("LegendsItemsProofMod.cs");
        Assert.Contains("[Command(\"proof flag\"", source);
        Assert.Contains("Legends.SetFlag(", source);
        Assert.Contains("[Command(\"proof say\"", source); // a mod's line at a priority, through core
        Assert.Contains("Legends.Say(", source);

        // Cade's lines for the in-game steps: one greeting per side and one for a story flag (rule 26).
        var chapter = OneLine(Core130Fix2Tests.ProofFile("legends", "proof-story.json"));
        foreach (var text in new[] { "\"carpenter01\"", "\"side:light\"", "\"side:shadow\"", "\"story:test.proof\"", "Proof: light greeting.", "Proof: shadow greeting." })
            Assert.Contains(text, chapter);
    }

    [Fact]
    public void ContractDocCoversStoryAndSpeech()
    {
        var contract = ReadModFile("integration", "CONTRACT.md").Replace("\r\n", "\n");
        Assert.StartsWith("# Living Legends integration contract 1.6", contract);
        var flat = OneLine(contract);
        foreach (var text in new[]
                 {
                     "core 1.4.0 the first that keeps 1.6", "## Story flags and sides", "Legends.SideOf(", "Legends.SetSide(",
                     "the next time they join", "## Lines for each player", "story:<flag>", "## Speech priority", "1 to 10",
                     "## Survivor keys", "Legends.Villagers.KeyOf(", "## Setting groups", ".In(\"", "## Legends.Say and talk topics",
                     "Npcs.Topics", "## Your own commands", "Commands.Register", ">=1.4.0", "## Not in 1.6",
                 })
            Assert.Contains(text, flat);

        var format = OneLine(ReadModFile("docs", "legends-format.md"));
        foreach (var text in new[] { "story:<name>", "!story:<name>", "story:<name>>=<n>", "\"priority\"", "the player's own side" })
            Assert.Contains(text, format);

        var schema = JsonNode.Parse(ReadModFile("integration", "module-manifest.schema.json"))!.AsObject();
        Assert.Contains("contract 1.6", schema["title"]?.GetValue<string>() ?? "");
        if (schema["properties"]?["settings"]?["properties"]?["groups"] is null) Missing("settings.groups in module-manifest.schema.json");
    }

    [Fact]
    public void ApiSurfaceListsStoryAndSpeech()
    {
        var surface = ReadModFile("integration", "api-surface.json");
        Assert.Contains("\"contract\": \"1.6\"", surface);
        foreach (var text in new[]
                 {
                     "\"LivingLegends.Api.SurvivorKeys\"", "SideOf(string playerKey)", "SetSide(string playerKey, string side)",
                     "Say(string villagerKey, string line, int priority)", "Say(string villagerKey, string line, int priority, string when)",
                     "Setting In(string group)", "GroupsOf(string modId)", "Find(string modId, string text)", "static SurvivorKeys Villagers { get; }",
                 })
            Assert.Contains(text, surface);
    }

    [Fact]
    public void PlayersReadWhatIsNew()
    {
        var notes = (IReadOnlyList<string>)StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Lines")!;
        Assert.Contains("own story", notes[0]);
        Assert.Contains(notes, l => l.StartsWith("For mod makers: integration contract 1.6", StringComparison.Ordinal));
        Assert.Contains(notes, l => l.Contains("back in your bag the next time you join", StringComparison.Ordinal)); // 1.3.0's lines stay

        var readme = ReadModFile("core", "package", "README.md");
        Assert.StartsWith("# Living Legends 1.4.0", readme);
        var changelog = ReadModFile("CHANGELOG.md").Replace("\r\n", "\n");
        var start = new[] { "## [Unreleased]", "## [1.4.0]" }.Select(h => changelog.IndexOf(h, StringComparison.Ordinal)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
        if (start < 0) Missing("## [Unreleased] (or [1.4.0]) in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        var entry = OneLine(end < 0 ? changelog[start..] : changelog[start..end]);
        foreach (var text in new[] { OneLine(readme), entry })
        {
            Assert.Contains("own side", text);
            Assert.Contains("Going back to 1.3.0", text); // the one way a save can lose something (rule 5)
        }
        Assert.Contains("contract 1.6", entry);

        var commands = KilnCommands();
        foreach (var text in new[] { "`legends story [player name]`", "`legends test say ", "`legends test say-if ", "`legends test groups on|off`",
                     "`proof flag ", "contract: 1.6; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes; "
                                  + "story: yes; player-lines: yes; speech-priority: yes; setting-groups: yes; villager-keys: yes" })
            Assert.Contains(text, commands);
    }
}

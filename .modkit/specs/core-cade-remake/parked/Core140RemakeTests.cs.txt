using System.Collections;
using System.Text.Json;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShapeKit;

namespace LivingLegends.Tests;

// Core 1.4.0: Cade Hawthorn remakes a lost camp kit for 5 Gold Coins (spec: .modkit/specs/core-cade-kit/SPEC.md,
// part 2). New members are reached by name, so one the build hasn't made yet reads "missing: <what>".
public class Core140RemakeTests
{
    const string Name = $"{Proof}:{Pack}";

    static (CampPacks Packs, FakeWorld World, List<string> Log) Remaking(Dictionary<string, int>? purse = null)
    {
        var (packs, _, world, log) = Camping(ProofPipeline(("RemadeBy", Cade)));
        SetMember(packs, "RemakesOn", true);
        if (purse is not null) Purse(packs, purse);
        return (packs, world, log);
    }

    // Gold Coins in each player's bag: read, taken and given back.
    static void Purse(CampPacks packs, Dictionary<string, int> purse)
    {
        SetMember(packs, "Coins", (Func<string, int?>)(player => purse.TryGetValue(player, out var n) ? n : 0));
        SetMember(packs, "TakeCoins", (Func<string, int, Task<bool>>)((player, n) =>
        {
            if (purse.GetValueOrDefault(player) < n) return Task.FromResult(false);
            purse[player] -= n;
            return Task.FromResult(true);
        }));
        SetMember(packs, "GiveCoins", (Func<string, int, Task<bool>>)((player, n) =>
        {
            purse[player] = purse.GetValueOrDefault(player) + n;
            return Task.FromResult(true);
        }));
    }

    static bool CanGivePlans(CampPacks packs, string player) => (bool)Invoke(packs, "CanGivePlans", [typeof(string), typeof(string)], player, Cade)!;
    static (bool Ok, string Message) GivePlans(CampPacks packs, string player) => Answer(Invoke(packs, "GivePlans", [typeof(string), typeof(string)], player, Cade));
    static bool CanRemake(CampPacks packs, string player) => (bool)Invoke(packs, "CanRemake", [typeof(string), typeof(string)], player, Cade)!;
    static (bool Ok, string Message) Remake(CampPacks packs, string player) =>
        Answer(Awaited(Invoke(packs, "Remake", [typeof(string), typeof(string)], player, Cade), "CampPacks.Remake(string, string)"));

    static object MarksOf(CampPacks packs, string player)
    {
        var marks = Member(packs, "Marks") as IDictionary;
        if (marks is null) Missing("CampPacks.Marks, each player's remake marks");
        if (!marks.Contains(player)) Missing($"remake marks for {player}");
        return marks[player]!;
    }

    static List<string> SetUp(CampPacks packs, string player) => ListMember(MarksOf(packs, player), "SetUp").Cast<string>().ToList();

    static List<string> PlansWithCade(CampPacks packs, string player)
    {
        var plans = Member(MarksOf(packs, player), "Plans") as IDictionary;
        if (plans is null) Missing("RemakeMarks.Plans by villager key");
        return plans.Contains(Cade) ? ((IEnumerable<string>)plans[Cade]!).ToList() : [];
    }

    [Fact]
    public void PackSaysWhoRemakesIt()
    {
        var remadeBy = PropertyOf(typeof(PackSpec), "RemadeBy");
        Assert.Equal(typeof(string), remadeBy.PropertyType);
        Assert.Null(remadeBy.GetValue(new PackSpec()));

        foreach (var bad in new[] { "", "carpenter_assistant_01", "Cade", "nobody" })
        {
            var pipeline = (ItemPipeline)Pipeline(new FakeKiln());
            Registered(pipeline, Proof, ModelProp("proof-tent"));
            Registered(pipeline, Proof, Prop(Pack, Banner));
            var spec = (PackSpec)Spec(typeof(PackSpec), ("Pack", Pack), ("Pieces", new List<PieceSpec> { new() { Prop = "proof-tent" } }), ("RemadeBy", bad));
            var (ok, message) = pipeline.Register(Proof, spec);
            Assert.False(ok, $"RemadeBy '{bad}' should be refused");
            Assert.Contains("RemadeBy", message);
        }
        ProofPipeline(("RemadeBy", Cade)); // asserts it registers

        Assert.True(Legends.Has("remakes"));
        Assert.True(Legends.Supports("1.6", "living-remake"));
        Assert.Contains("remakes: yes", AllSources());
    }

    [Fact]
    public void FirstCampMarksThePlayer()
    {
        var (packs, _, _) = Remaking();
        Assert.True(packs.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false).Ok);
        Assert.Equal([Name], SetUp(packs, "p1"));
        packs.PackUp("p1");
        Assert.True(packs.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false).Ok);
        Assert.Equal([Name], SetUp(packs, "p1")); // once, however often

        // A pack that isn't remade marks nobody.
        var (plain, _, _, _) = Camping();
        SetMember(plain, "RemakesOn", true);
        Assert.True(plain.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false).Ok);
        var marks = Member(plain, "Marks") as IDictionary;
        if (marks is null) Missing("CampPacks.Marks");
        Assert.False(marks.Contains("p1") && ListMember(marks["p1"]!, "SetUp").Count > 0);

        // A refused unpack marks nobody either.
        var (refused, _, _) = Remaking();
        SetMember(refused, "Room", (Func<string, CampPiece, (bool?, string)>)((_, _) => (false, "rock")));
        Assert.False(refused.Unpack(Proof, Pack, "p2", 0, 0, 0, 0, false).Ok);
        var none = Member(refused, "Marks") as IDictionary;
        if (none is null) Missing("CampPacks.Marks");
        Assert.False(none.Contains("p2") && ListMember(none["p2"]!, "SetUp").Count > 0);
    }

    [Fact]
    public void CadeTakesThePlans()
    {
        var (packs, _, log) = Remaking();
        Assert.False(CanGivePlans(packs, "p1")); // never set the camp up

        Assert.True(packs.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false).Ok);
        SetMember(packs, "RemakesOn", false);
        Assert.False(CanGivePlans(packs, "p1")); // the switch is off
        SetMember(packs, "RemakesOn", true);
        Assert.True(CanGivePlans(packs, "p1"));
        Assert.False((bool)Invoke(packs, "CanGivePlans", [typeof(string), typeof(string)], "p1", "carpenter_assistant_01")!);

        var line = $"remakes: {Cade} has the plans of {Name} from p1";
        Assert.Equal((true, line), GivePlans(packs, "p1"));
        Assert.Contains(line, log);
        Assert.Equal([Name], PlansWithCade(packs, "p1"));
        Assert.False(CanGivePlans(packs, "p1")); // he has them now
        Assert.False(GivePlans(packs, "p1").Ok);
        Assert.False(CanGivePlans(packs, "p2")); // per player
    }

    [Fact]
    public void CadeRemakesForGold()
    {
        var purse = new Dictionary<string, int> { ["p1"] = 4 };
        var (packs, world, log) = Remaking(purse);
        Assert.True(packs.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false).Ok);
        Assert.False(CanRemake(packs, "p1")); // no plans yet
        Assert.True(GivePlans(packs, "p1").Ok);
        Assert.False(CanRemake(packs, "p1")); // 4 coins
        Assert.Equal((false, "You need 5 Gold Coins for a new camp kit."), Remake(packs, "p1"));
        purse["p1"] = 12;
        Assert.True(CanRemake(packs, "p1"));

        // A full bag: nothing is taken.
        SetFits(packs, (_, _, _) => (false, "NoRoom"));
        Assert.Equal((false, "Make room in your bag first."), Remake(packs, "p1"));
        SetFits(packs, (_, _, _) => (null, "the player isn't in the game"));
        Assert.Equal((false, "Couldn't check your bag; try again."), Remake(packs, "p1"));
        Assert.Equal(12, purse["p1"]);
        Assert.Empty(world.Given);

        // Room: 5 coins for one pack, as many times as paid for.
        SetFits(packs, (_, _, _) => (true, ""));
        Assert.Equal((true, "Cade made you a new Proof Camp Pack for 5 Gold Coins."), Remake(packs, "p1"));
        Assert.Equal(7, purse["p1"]);
        Assert.Equal(("p1", Proof, Pack), Assert.Single(world.Given));
        Assert.Contains($"remakes: {Cade} remade {Name} for p1 for 5 Gold Coins", log);
        Assert.True(Remake(packs, "p1").Ok);
        Assert.Equal(2, purse["p1"]);
        Assert.False(CanRemake(packs, "p1"));

        // The pack won't go in after the coins were taken: they come back.
        purse["p1"] = 5;
        world.Gives = false;
        Assert.Equal((false, "The kit couldn't be put in your bag; your Gold Coins are back."), Remake(packs, "p1"));
        Assert.Equal(5, purse["p1"]);
        Assert.Contains($"remakes: {Name} not remade for p1: the pack couldn't be put in their bag", log);

        // The switch off: no topic and no remake.
        world.Gives = true;
        SetMember(packs, "RemakesOn", false);
        Assert.False(CanRemake(packs, "p1"));
        Assert.False(Remake(packs, "p1").Ok);
        Assert.Equal(5, purse["p1"]);
    }

    [Fact]
    public void MarksStayWhileThePackModIsOff()
    {
        var (packs, _, _) = Remaking(new Dictionary<string, int> { ["p1"] = 10 });
        Assert.True(packs.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false).Ok);
        Assert.True(GivePlans(packs, "p1").Ok);
        var marks = Member(packs, "Marks");

        // The world starts without the proof: its marks stay, and Cade offers nothing for it.
        var without = new CampPacks((ItemPipeline)Pipeline(new FakeKiln()), [], (_, _, _, _, _, _, _) => true, (_, _, _, _, _) => true, (_, _, _) => true);
        SetMember(without, "RemakesOn", true);
        SetMember(without, "Marks", marks);
        Purse(without, new Dictionary<string, int> { ["p1"] = 10 });
        Assert.False(CanRemake(without, "p1"));
        Assert.Equal([Name], SetUp(without, "p1"));
        Assert.Equal([Name], PlansWithCade(without, "p1"));

        // It comes back: so does the remake.
        var (back, _, _) = Remaking(new Dictionary<string, int> { ["p1"] = 10 });
        SetMember(back, "Marks", marks);
        Assert.True(CanRemake(back, "p1"));

        var state = TypeNamed("LivingLegends.LegendState");
        var saved = PropertyOf(state, "Remakes");
        Assert.Equal(typeof(Dictionary<,>).MakeGenericType(typeof(string), ApiType("RemakeMarks")), saved.PropertyType);
        Assert.Contains("Legends.Packs.Marks = State.Remakes", AllSources());
    }

    [Fact]
    public void CadeHasTwoTalkTopics()
    {
        using var data = JsonDocument.Parse(ReadModFile("core", "quests", "cade-kit.json"),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var root = data.RootElement;
        var npc = root.GetProperty("npcs").GetProperty("cade_kit");
        Assert.Equal("NPC_Workshop_Carpenter01", npc.GetProperty("template").GetString());
        Assert.Equal("cade_kit", npc.GetProperty("dialogue").GetString());

        var dialogue = root.GetProperty("dialogues").GetProperty("cade_kit");
        var start = dialogue.GetProperty("start").GetString()!;
        var options = dialogue.GetProperty("nodes").GetProperty(start).GetProperty("options").EnumerateArray().ToList();
        Assert.Equal(2, options.Count);
        string En(JsonElement e, string key) => e.GetProperty(key).GetProperty("en").GetString()!;

        Assert.Equal("I've drawn up plans for my camp kit.", En(options[0], "text"));
        Assert.Equal("Leave them with me. Bring me five gold and I'll make you another.", En(options[0], "reply"));
        Assert.Equal("living-legends.remake.plans", options[0].GetProperty("if").GetProperty("predicate").GetString());
        Assert.Equal("living-legends.remake.plans", options[0].GetProperty("do")[0].GetProperty("call").GetString());

        Assert.Equal("Make me a new camp kit.", En(options[1], "text"));
        Assert.Equal("living-legends.remake.make", options[1].GetProperty("if").GetProperty("predicate").GetString());
        Assert.Equal("living-legends.remake.make", options[1].GetProperty("do")[0].GetProperty("call").GetString());
        Assert.True(options[1].GetProperty("close").GetBoolean());
        Assert.False(root.TryGetProperty("quests", out var quests) && quests.EnumerateObject().Any()); // no journal entry

        var sources = AllSources();
        foreach (var text in new[]
                 {
                     "Quests.RegisterPredicate(\"living-legends.remake.plans\"", "Quests.RegisterPredicate(\"living-legends.remake.make\"",
                     "Quests.RegisterAction(\"living-legends.remake.plans\"", "Quests.RegisterAction(\"living-legends.remake.make\"",
                     "Legends.Packs.Remake(", $"\"{Coins}\"", "Items.Take(",
                 })
            Assert.Contains(text, sources);
    }

    [Fact]
    public void RemakeSwitchAndTestCommands()
    {
        var config = TypeNamed("LivingLegends.LegendsConfig");
        var remake = PropertyOf(config, "Remake");
        Assert.Equal(typeof(bool), remake.PropertyType);
        Assert.False((bool)remake.GetValue(Make(config))!);
        Assert.Contains("\"remake\"", AllSources());

        var test = CommandThere("legends test remake");
        Assert.Equal("Admin", PermissionOf(test));
        Assert.Contains("legends test remake unlock|reset [player name]", DescriptionOf(test));

        var (packs, _, _) = Remaking(new Dictionary<string, int> { ["p1"] = 5 });
        Assert.Equal($"remakes: p1 has set up {Name}", (string)Invoke(packs, "TestUnlock", [typeof(string)], "p1")!);
        Assert.Equal([Name], SetUp(packs, "p1"));
        Assert.True(GivePlans(packs, "p1").Ok);
        Assert.Equal(["camps: 0", $"set up by p1: {Name}", $"plans with {Cade} from p1: {Name}"], packs.List().Split('\n'));
        Assert.Equal("remakes: p1's camps set up and plans with Cade cleared", (string)Invoke(packs, "TestReset", [typeof(string)], "p1")!);
        Assert.False(CanGivePlans(packs, "p1"));
        Assert.False(CanRemake(packs, "p1"));
        Assert.Equal(["camps: 0"], packs.List().Split('\n'));

        var (plain, _, _, _) = Camping();
        Assert.Equal("remakes: no pack here is remade by a villager", (string)Invoke(plain, "TestUnlock", [typeof(string)], "p1")!);
    }

    [Fact]
    public void DocsDescribeTheRemake()
    {
        Assert.StartsWith("1.4.0", VersionOfCore());

        var contract = ReadModFile("integration", "CONTRACT.md");
        foreach (var text in new[] { "RemadeBy", "Has(\"remakes\")", "Gold Coins", "Make me a new camp kit." })
            Assert.Contains(text, contract);

        var commands = KilnCommands();
        foreach (var text in new[] { "`legends test remake unlock|reset [player name]`", "`legends switch remake on|off`", "remakes: yes", "plans with carpenter01 from" })
            Assert.Contains(text, commands);

        var surface = ReadModFile("integration", "api-surface.json");
        foreach (var text in new[] { "string RemadeBy { get; init; }", "RemakeMarks" })
            Assert.Contains(text, surface);

        var proof = string.Join("\n", Directory.GetFiles(Path.Combine(ModFolder(), "proof", "LegendsItemsProof"), "*.cs").Select(File.ReadAllText));
        Assert.Contains($"RemadeBy = \"{Cade}\"", proof);
        Assert.Contains("Legends.Has(\"remakes\")", proof);

        Assert.Contains("Cade", UnreleasedChangelog());
    }
}

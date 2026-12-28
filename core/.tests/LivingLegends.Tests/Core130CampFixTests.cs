using System.Collections;
using System.Text.RegularExpressions;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShapeKit;
using static LivingLegends.Tests.Core130Fix2Tests;

namespace LivingLegends.Tests;

// Core 1.3.0-test.6: what test.5 found wrong with camps in a game (spec: .modkit/specs/core-cade-kit/SPEC.md, rules 11 to
// 19). New members are reached by name, so one the build hasn't made yet reads "missing: <what>".
public class Core130CampFixTests
{
    const string MakeRoom = "Make room in your bag to pack up this camp.";
    const string LostTent = "Your camp lost its Proof Tent, so it was packed up for you.";
    const string LostFire = "Your camp lost its Proof Campfire, so it was packed up for you.";
    const string ComesBack = "Your Proof Camp Pack comes back the next time you join.";

    // The proof's camp with the names players read, which the lines to the player use.
    static ItemPipeline NamedCamp()
    {
        var pipeline = (ItemPipeline)Pipeline(new FakeKiln());
        Registered(pipeline, Proof, ModelProp("proof-tent", ("DisplayName", "Proof Tent")));
        Registered(pipeline, Proof, Spec(BedSpecType, ("Name", "proof-bedroll"), ("LooksLike", Mattress), ("DisplayName", "Proof Bedroll")));
        Registered(pipeline, Proof, Prop("proof-campfire", Bonfire, ("DisplayName", "Proof Campfire")));
        Registered(pipeline, Proof, Prop(Pack, Banner, ("DisplayName", "Proof Camp Pack"), ("OutsideBase", true)));
        var spec = new PackSpec
        {
            Pack = Pack,
            Pieces = [new PieceSpec { Prop = "proof-tent" }, new PieceSpec { Prop = "proof-bedroll", Z = 0.2 }, new PieceSpec { Prop = "proof-campfire", Z = 4 }],
        };
        var (ok, message) = pipeline.Register(Proof, spec);
        Assert.True(ok, message);
        return pipeline;
    }

    static IList OwedList(params object[] owed)
    {
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(ApiType("OwedPack")))!;
        foreach (var o in owed) list.Add(o);
        return list;
    }

    static List<(string PlayerKey, string Line)> Lost(CampPacks packs)
    {
        var lines = Awaited(Invoke(packs, "Lost", []), "CampPacks.Lost()");
        var all = lines as IEnumerable<(string, string)>;
        if (all is null) Missing("CampPacks.Lost() answering (player key, line) pairs");
        return all.ToList();
    }

    static (bool Ok, string Message) Lose(CampPacks packs, string player, int piece) =>
        Answer(Invoke(packs, "Lose", [typeof(string), typeof(int)], player, piece));

    static string FileWith(string text)
    {
        var file = CoreSources().FirstOrDefault(f => f.Text.Contains(text, StringComparison.Ordinal));
        if (file.Text is null) Missing($"a core source with {text}");
        return file.Text;
    }

    // ---- God mode on every piece (rule 11)

    [Fact]
    public void CampPiecesCantBeBroken()
    {
        var sources = AllSources();
        foreach (var text in new[] { "Combat.SetInvulnerable(", "Combat.IsInvulnerable(", "can't be broken now", "could not be made unbreakable" })
            Assert.Contains(text, sources);
        // God mode only: listening to every hit would hold every hit of the world a step.
        Assert.DoesNotContain("EntityHurtEvent", sources);
    }

    // ---- A camp that lost a piece is packed up (rule 12)

    [Fact]
    public void LostPiecePacksTheCampUp()
    {
        var (packs, camps, world, log) = Camping(NamedCamp());
        SetMember(packs, "Owed", OwedList());
        SetFits(packs, (_, _, _) => (true, ""));
        Assert.True(packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false).Ok);
        var removed = world.Removed.Count;

        // Nobody near (Kiln can't tell) is never a loss, and one read that isn't gone starts the count again.
        var gone = new HashSet<string>();
        bool? nobodyNear = null;
        SetMember(packs, "Stands", (Func<string, CampPiece, bool?>)((_, piece) => nobodyNear is null ? null : !gone.Contains(piece.Prop)));
        for (var i = 0; i < 5; i++) Assert.Empty(Lost(packs));
        nobodyNear = false;
        gone.Add("proof-tent");
        Assert.Empty(Lost(packs));
        Assert.Empty(Lost(packs));
        gone.Clear();
        Assert.Empty(Lost(packs));
        gone.Add("proof-tent");
        Assert.Empty(Lost(packs));
        Assert.Empty(Lost(packs));
        Assert.Single(camps);

        // The third read in a row: the rest comes up, the camp is forgotten and the pack goes back.
        Assert.Equal([("p1", LostTent)], Lost(packs));
        Assert.Empty(camps);
        Assert.Equal(["proof-bedroll", "proof-campfire"], world.Removed.Skip(removed).Select(r => r.Prop));
        Assert.Equal([("p1", Proof, Pack)], world.Given);
        Assert.Contains($"packs: {Proof}:{Pack} for p1 lost its proof-tent, so it was packed up: 2 pieces taken up", log);
        Assert.Contains($"packs: {Proof}:{Pack} for p1 given back: its camp lost its proof-tent", log);

        // Given back, so the next restart owes nothing for it.
        Assert.Equal(0, packs.WorldStarted());
        Assert.Empty(ListMember(packs, "Owed"));

        Assert.Contains("Legends.Packs.Lost()", AllSources());
    }

    [Fact]
    public void LostPieceWithAFullBagIsOwedOnce()
    {
        var (packs, camps, world, log) = Camping(NamedCamp());
        SetMember(packs, "Owed", OwedList());
        Assert.True(packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false).Ok);
        SetFits(packs, (_, _, _) => (false, "NoRoom"));
        SetMember(packs, "Stands", (Func<string, CampPiece, bool?>)((_, piece) => piece.Prop != "proof-campfire"));

        Lost(packs);
        Lost(packs);
        Assert.Equal([("p1", LostFire), ("p1", MakeRoom), ("p1", ComesBack)], Lost(packs));
        Assert.Empty(camps);
        Assert.Empty(world.Given);
        Assert.Equal([$"{Proof}:{Pack} to p1"], ListMember(packs, "Owed").Cast<object>().Select(OwedText));
        Assert.Contains($"packs: {Proof}:{Pack} owed to p1: its camp lost its proof-campfire and their bag is full", log);

        // A camp outside a base, already owed: the restart adds nothing, and the next join gives it once.
        Assert.Equal(0, packs.WorldStarted());
        Assert.Single(ListMember(packs, "Owed"));
        SetFits(packs, (_, _, _) => (true, ""));
        Assert.Equal(["Your Proof Camp Pack is back in your bag."], Joined(packs, "p1"));
        Assert.Equal([("p1", Proof, Pack)], world.Given);
        Assert.Empty(ListMember(packs, "Owed"));

        // Kiln can't tell about the bag: owed too, with no "make room".
        Assert.True(packs.Unpack(Proof, Pack, "p2", 50, 0, 50, 0, false).Ok);
        SetFits(packs, (_, _, _) => (null, "the player isn't in the game"));
        Lost(packs);
        Lost(packs);
        Assert.Equal([("p2", LostFire), ("p2", ComesBack)], Lost(packs));
        Assert.Contains($"packs: {Proof}:{Pack} owed to p2: its camp lost its proof-campfire and Kiln can't tell whether it fits their bag: the player isn't in the game", log);
        Assert.Equal([$"{Proof}:{Pack} to p2"], ListMember(packs, "Owed").Cast<object>().Select(OwedText));
    }

    // ---- The test command that takes a piece away (rule 13)

    [Fact]
    public void TestCommandTakesAPieceAway()
    {
        var (packs, camps, world, _) = Camping(NamedCamp());
        Assert.True(packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false).Ok);
        var removed = world.Removed.Count;

        Assert.Equal((true, "test: took up piece 1 (proof-tent) of p1's camp without packing up"), Lose(packs, "p1", 1));
        Assert.Equal("proof-tent", Assert.Single(world.Removed.Skip(removed)).Prop);
        // Still listed whole, so the once-a-second check finds the piece gone.
        Assert.Equal(3, Assert.Single(camps).Pieces.Count);
        Assert.Empty(world.Given);

        Assert.Equal((false, "test: p1's camp has no piece 4"), Lose(packs, "p1", 4));
        Assert.Equal((false, "test: p9 has no camp"), Lose(packs, "p9", 1));

        var command = CommandThere("legends test camps");
        Assert.Equal("Admin", PermissionOf(command));
        Assert.Contains("legends test camps lose <piece number> [player name]", DescriptionOf(command));
    }

    // ---- Every camp line under the game's XP line (rule 14)

    [Fact]
    public void CampLinesGoUnderTheXpLine()
    {
        var parts = FileWith("void TellPlayer(");
        foreach (var text in new[] { "Notices.ShowAt(", "NoticePlace.GameLine", "packs: told " })
            Assert.Contains(text, parts);
        // Text chat off on a server hides chat; Kiln falls back to chat only for a game that can't draw the line.
        Assert.DoesNotContain("Chat.Tell(", parts);
    }

    // ---- The room check and what it can't measure (rules 15 and 16)

    [Fact]
    public void RoomAsksEachThingItCantMeasure()
    {
        var sources = AllSources();
        foreach (var text in new[] { "Build.PropColliderBounds(", "ColliderKnown", " is in the way", "couldn't all be measured", "RoomBox.IsScatter(" })
            Assert.Contains(text, sources);
        Assert.DoesNotContain("ghost checked them", sources);
    }

    [Fact]
    public void PlantsDontBlockACamp()
    {
        var isScatter = MethodOf(TypeNamed("LivingLegends.RoomBox"), "IsScatter", typeof(string), typeof(string));
        bool Plant(string template, string shown) => (bool)isScatter.Invoke(null, [template, shown])!;

        // test.5's fern and bush, by template name or by the name players read.
        Assert.True(Plant("Scatter_Grassland_Ripfern_C", "Scatter Grassland Ripfern C"));
        Assert.True(Plant("Scatter_Grassland_Above_Bush", "Some Bush"));
        Assert.True(Plant("", "Scatter Grassland Above Bush"));
        Assert.True(Plant("scatter_grass_tall", ""));
        // test.5's rock still counts, and so does everything else.
        Assert.False(Plant("Destructible_Resource_Stone_Grassland", "Destructible Resource Stone Grassland"));
        Assert.False(Plant("Prop_Decoration_Ancients_Banner_Standing_01", "Proof Tent"));
        Assert.False(Plant("Bush_Scatter_Wall", "Scattered Bones"));
        Assert.False(Plant("", ""));
    }

    // ---- The proof's pack shows the whole camp while it is placed (rule 17)

    [Fact]
    public void ProofPackShowsTheWholeCamp()
    {
        var pack = SpecBlock(ProofCode(), Pack);
        Assert.Contains("Model = \"models/proof-pack.glb\"", pack);
        Assert.Contains("PlacingSize = new SizeSpec { Width = 3.4, Height = 3, Depth = 7.4 }", pack);
        Assert.Contains("\"name\": \"models/proof-pack\"", ProofFile("assets", "cook.json"));

        // The tent from its back at z -3.7, the bag inside it, a ring of stones where the fire stands at z 3.
        var (min, max) = Bounds("models", "proof-pack.glb");
        Assert.InRange(min.Y, -0.02f, 0.02f);
        Assert.InRange(max.Y, 2.7f, 2.9f);
        Assert.InRange(max.X - min.X, 3.1f, 3.3f);
        Assert.InRange(min.Z, -3.8f, -3.6f);
        Assert.InRange(max.Z, 3.4f, 3.8f);
        Assert.Contains("fire", ProofFile("models-src", "camp.py"));
    }

    // ---- Numbers and docs (rules 10 and 19)

    [Fact]
    public void DocsDescribeTheCampFix()
    {
        var core = VersionOfCore();
        Assert.StartsWith("1.3.0", core);
        Assert.DoesNotContain(core, new[] { "1.3.0-test.1", "1.3.0-test.2", "1.3.0-test.3", "1.3.0-test.4", "1.3.0-test.5" });
        var proof = Regex.Match(ProofFile("LegendsItemsProof.csproj"), @"<Version>0\.2\.0-test\.(\d+)</Version>");
        Assert.True(proof.Success && int.Parse(proof.Groups[1].Value) >= 15, "the proof is before 0.2.0-test.15");

        var contract = ReadModFile("integration", "CONTRACT.md");
        foreach (var text in new[] { "can't be broken", "packed up for you", "+XP line", "Scatter_" })
            Assert.Contains(text, contract);
        Assert.StartsWith("# Living Legends integration contract 1.5", contract);

        var commands = KilnCommands();
        foreach (var text in new[] { "`legends test camps lose <piece number> [player name]`", "can't be broken now", "lost its <piece>, so it was packed up" })
            Assert.Contains(text, commands);

        var surface = ReadModFile("integration", "api-surface.json");
        Assert.Contains("Lost()", surface);

        var unreleased = UnreleasedChangelog();
        foreach (var text in new[] { "can't be broken", "under your XP", "Ferns" })
            Assert.Contains(text, unreleased);
        Assert.Matches(new Regex("lost (a|its) piece", RegexOptions.IgnoreCase), unreleased);
    }
}

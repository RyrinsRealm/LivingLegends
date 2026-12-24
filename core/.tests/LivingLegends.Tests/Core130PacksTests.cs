using System.Collections;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;

namespace LivingLegends.Tests;

// Core 1.3.0 camp packs: a pack placed turns into its pieces, all or nothing, and picking up any piece packs the camp up
// (spec: .modkit/specs/core-1.3-parts/SPEC.md rules 23 to 30 and 38).
public class Core130PacksTests
{
    const string Pack = "proof-pack";
    const string NoRoom = "There's no room to unpack here.";
    const string CantNow = "This pack can't be unpacked right now.";

    static Type PackSpecType => ApiType("PackSpec");
    static Type PieceSpecType => ApiType("PieceSpec");
    static Type CampType => ApiType("Camp");

    static object Piece(string prop, double x = 0, double y = 0, double z = 0, double facing = 0) =>
        Spec(PieceSpecType, ("Prop", prop), ("X", x), ("Y", y), ("Z", z), ("Facing", facing));

    static readonly (string Prop, double X, double Y, double Z, double Facing)[] ProofCamp =
        [("proof-tent", 0, 0, 0, 0), ("proof-bedroll", 0, 0, 0.2, 0), ("proof-campfire", 0, 0, 4, 0)];

    static Func<T, string?> CheckOf<T>(Func<object, string?> check) => place => check(place!);
    static Action<T> TellOf<T>(Action<object> tell) => camp => tell(camp!);

    static object Delegate(string maker, Type of, object inner) =>
        typeof(Core130PacksTests).GetMethod(maker, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .MakeGenericMethod(of).Invoke(null, [inner])!;

    static object PackOf(string pack, IEnumerable<object> pieces, Func<object, string?>? check = null, Action<object>? unpacked = null,
        Action<object>? packedUp = null)
    {
        var values = new List<(string, object?)> { ("Pack", pack), ("Pieces", ListOf(PieceSpecType, pieces)) };
        if (check is not null) values.Add(("Check", Delegate(nameof(CheckOf), ApiType("PackPlace"), check)));
        if (unpacked is not null) values.Add(("Unpacked", Delegate(nameof(TellOf), CampType, unpacked)));
        if (packedUp is not null) values.Add(("PackedUp", Delegate(nameof(TellOf), CampType, packedUp)));
        return Spec(PackSpecType, [.. values]);
    }

    static object ProofPack(Func<object, string?>? check = null, Action<object>? unpacked = null, Action<object>? packedUp = null) =>
        PackOf(Pack, ProofCamp.Select(p => Piece(p.Prop, p.X, p.Y, p.Z, p.Facing)), check, unpacked, packedUp);

    // The proof mod's props, as rule 30 has them, registered before the pack.
    static object ProofPipeline()
    {
        var pipeline = Pipeline(new FakeKiln());
        Registered(pipeline, Proof, ModelProp("proof-tent"));
        Registered(pipeline, Proof, Bed("proof-bedroll"));
        Registered(pipeline, Proof, Prop("proof-campfire", Bonfire));
        Registered(pipeline, Proof, Prop(Pack, Banner, ("OutsideBase", true)));
        Registered(pipeline, "living-other", Prop("other-tent"));
        return pipeline;
    }

    sealed class FakeWorld
    {
        public readonly List<(string ModId, string Piece, string Pack, double X, double Y, double Z, double Facing)> Placed = [];
        public readonly List<(string ModId, string Prop, double X, double Y, double Z)> Removed = [];
        public readonly List<(string Player, string ModId, string Pack)> Given = [];
        public int RefuseCall = -1;
        public bool RemovesPack = true;
        int calls;

        public bool Place(string modId, string piece, string pack, double x, double y, double z, double facing)
        {
            if (++calls == RefuseCall) return false;
            Placed.Add((modId, piece, pack, x, y, z, facing));
            return true;
        }

        public bool RemoveAt(string modId, string prop, double x, double y, double z)
        {
            if (prop == Pack && !RemovesPack) return false;
            Removed.Add((modId, prop, x, y, z));
            return true;
        }

        public bool GiveBack(string player, string modId, string pack)
        {
            Given.Add((player, modId, pack));
            return true;
        }
    }

    static (object Packs, IList Camps) Packs(object pipeline, FakeWorld world)
    {
        var camps = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(CampType))!;
        var packs = New(ApiType("CampPacks"),
            [PipelineType, camps.GetType(), typeof(Func<string, string, string, double, double, double, double, bool>),
             typeof(Func<string, string, double, double, double, bool>), typeof(Func<string, string, string, bool>)],
            pipeline, camps, (Func<string, string, string, double, double, double, double, bool>)world.Place,
            (Func<string, string, double, double, double, bool>)world.RemoveAt, (Func<string, string, string, bool>)world.GiveBack);
        return (packs, camps);
    }

    static (bool Ok, string Message) Unpack(object packs, string player, double x, double y, double z, double facing, bool inBase = false) =>
        Answer(Invoke(packs, "Unpack",
            [typeof(string), typeof(string), typeof(string), typeof(double), typeof(double), typeof(double), typeof(double), typeof(bool)],
            Proof, Pack, player, x, y, z, facing, inBase));

    static (bool Ok, string Message) PickedUp(object packs, string player, double x, double y, double z) =>
        Answer(Invoke(packs, "PickedUp", [typeof(string), typeof(double), typeof(double), typeof(double)], player, x, y, z));

    static List<object> Of(object packs, string modId, string? player = null) =>
        ((IEnumerable)Invoke(packs, "Of", [typeof(string), typeof(string)], modId, player)!).Cast<object>().ToList();

    static void Near(double expected, double actual) => Assert.Equal(expected, actual, 3);

    [Fact]
    public void PackRegistersAgainstTheModsOwnProps()
    {
        var pipeline = ProofPipeline();
        var summary = (string)Member(pipeline, "Summary")!;
        var (ok, message) = Register(pipeline, Proof, ProofPack());
        Assert.True(ok, message);
        var packProp = IdOf(pipeline, Proof, Pack, "prop");
        Assert.Equal(("registered", packProp), ((string)Member(Record(pipeline, Proof, Pack, "pack"), "State")!, IdOf(pipeline, Proof, Pack, "pack")));
        Assert.Contains($"{Proof}:{Pack} pack 0x{packProp:x8} registered", Lines((string)Invoke(pipeline, "List", [])!));
        Assert.Equal(summary, Member(pipeline, "Summary")); // a pack is no item of its own

        var nine = Enumerable.Range(0, 9).Select(_ => Piece("proof-campfire"));
        var bad = new (object Spec, string Field)[]
        {
            (PackOf("nothing", [Piece("proof-tent")]), "Pack"),
            (PackOf("proof-bedroll", [Piece("proof-tent")]), "Pack"), // a bed is no pack
            (PackOf("other-tent", [Piece("proof-tent")]), "Pack"), // another mod's prop
            (PackOf(Pack, []), "Pieces"),
            (PackOf(Pack, nine), "Pieces"),
            (PackOf(Pack, [Piece("nothing")]), "Pieces[0].Prop"),
            (PackOf(Pack, [Piece("proof-tent"), Piece(Pack)]), "Pieces[1].Prop"),
            (PackOf(Pack, [Piece("other-tent")]), "Pieces[0].Prop"),
            (PackOf(Pack, [Piece("proof-tent", x: 8.5)]), "Pieces[0].X"),
            (PackOf(Pack, [Piece("proof-tent", y: -9)]), "Pieces[0].Y"),
            (PackOf(Pack, [Piece("proof-tent", z: double.NaN)]), "Pieces[0].Z"),
            (PackOf(Pack, [Piece("proof-tent", facing: 361)]), "Pieces[0].Facing"),
            (PackOf(Pack, [Piece("proof-tent", facing: -1)]), "Pieces[0].Facing"),
        };
        var fresh = ProofPipeline();
        foreach (var (spec, field) in bad)
        {
            var refused = Register(fresh, Proof, spec);
            Assert.False(refused.Ok, $"should be refused for {field}: {refused.Message}");
            Assert.Contains(" refused: ", refused.Message);
            Assert.Contains(field, refused.Message);
        }
        Assert.True(Register(fresh, Proof, PackOf(Pack, Enumerable.Range(0, 8).Select(i => Piece("proof-campfire", 8, -8, i - 4, 360)))).Ok);
    }

    [Fact]
    public void PiecesTurnWithThePack()
    {
        var pipeline = ProofPipeline();
        Registered(pipeline, Proof, PackOf(Pack, [Piece("proof-tent"), Piece("proof-bedroll", 1, 0.5, 2, 90), Piece("proof-campfire", 0, 0, 4, 300)]));
        var world = new FakeWorld();
        var (packs, _) = Packs(pipeline, world);

        var (ok, message) = Unpack(packs, "p1", 10, 5, 20, 90);
        Assert.True(ok, message);
        Assert.Equal((Proof, Pack, 10.0, 5.0, 20.0), world.Removed[0]); // the pack comes up first
        Assert.Equal(3, world.Placed.Count);
        var expected = new[] { ("proof-tent", 10.0, 5.0, 20.0, 90.0), ("proof-bedroll", 12.0, 5.5, 19.0, 180.0), ("proof-campfire", 14.0, 5.0, 20.0, 30.0) };
        foreach (var (want, got) in expected.Zip(world.Placed))
        {
            Assert.Equal((Proof, want.Item1, Pack), (got.ModId, got.Piece, got.Pack)); // each dismantles into the pack
            Near(want.Item2, got.X);
            Near(want.Item3, got.Y);
            Near(want.Item4, got.Z);
            Near(want.Item5, got.Facing);
        }

        var straight = new FakeWorld();
        var (ahead, _) = Packs(pipeline, straight);
        Assert.True(Unpack(ahead, "p1", 10, 5, 20, 0).Ok);
        Near(24, straight.Placed[2].Z);
        Near(10, straight.Placed[2].X);
        Near(300, straight.Placed[2].Facing);
    }

    [Fact]
    public void UnpackIsAllOrNothing()
    {
        var pipeline = ProofPipeline();
        Registered(pipeline, Proof, ProofPack());

        var world = new FakeWorld { RefuseCall = 3 };
        var (packs, _) = Packs(pipeline, world);
        Assert.Equal((false, NoRoom), Unpack(packs, "p1", 0, 0, 0, 0));
        Assert.Equal(2, world.Placed.Count);
        Assert.Equal(new[] { Pack, "proof-bedroll", "proof-tent" }.Order(), world.Removed.Select(r => r.Prop).Order());
        foreach (var placed in world.Placed) // each taken up where it was put down
            Assert.Contains((placed.ModId, placed.Piece, placed.X, placed.Y, placed.Z), world.Removed);
        Assert.Equal(("p1", Proof, Pack), Assert.Single(world.Given));
        Assert.Empty(Of(packs, Proof));

        var forced = new FakeWorld();
        var (test, _) = Packs(pipeline, forced);
        SetMember(test, "FailPiece", (int?)2);
        Assert.Equal((false, NoRoom), Unpack(test, "p1", 0, 0, 0, 0));
        Assert.Single(forced.Placed);
        Assert.Contains(forced.Removed, r => r.Prop == "proof-tent");
        Assert.Single(forced.Given);
        SetMember(test, "FailPiece", null);
        Assert.True(Unpack(test, "p1", 0, 0, 0, 0).Ok);

        var stuck = new FakeWorld { RemovesPack = false };
        var (held, _) = Packs(pipeline, stuck);
        Assert.Equal((false, CantNow), Unpack(held, "p1", 0, 0, 0, 0));
        Assert.Empty(stuck.Placed);
        Assert.Empty(stuck.Given);
    }

    [Fact]
    public void CheckCanRefuseAndIsTold()
    {
        object? asked = null, told = null, packed = null;
        var pipeline = ProofPipeline();
        Registered(pipeline, Proof, ProofPack(
            check: place =>
            {
                asked = place;
                return (string)Member(place, "PlayerKey")! == "p2" ? "You already have a camp set up." : null;
            },
            unpacked: camp => told = camp,
            packedUp: camp => packed = camp));
        var world = new FakeWorld();
        var (packs, _) = Packs(pipeline, world);

        Assert.Equal((false, "You already have a camp set up."), Unpack(packs, "p2", 1, 2, 3, 45));
        Assert.Equal(("p2", 1.0, 2.0, 3.0, 45.0),
            ((string)Member(asked!, "PlayerKey")!, (double)Member(asked!, "X")!, (double)Member(asked!, "Y")!, (double)Member(asked!, "Z")!, (double)Member(asked!, "Facing")!));
        Assert.Empty(world.Placed);
        Assert.Equal(("p2", Proof, Pack), Assert.Single(world.Given));
        Assert.Null(told);

        Assert.Equal((true, $"packs: {Proof}:{Pack} unpacked for p1: proof-tent, proof-bedroll, proof-campfire"), Unpack(packs, "p1", 1, 2, 3, 0));
        if (told is null) Missing("Unpacked called with the camp");
        Assert.Equal((Proof, Pack, "p1", false, 3),
            ((string)Member(told, "ModId")!, (string)Member(told, "Pack")!, (string)Member(told, "PlayerKey")!, (bool)Member(told, "InBase")!,
             ((IEnumerable)Member(told, "Pieces")!).Cast<object>().Count()));
        Assert.True(PickedUp(packs, "p1", 1, 2, 3).Ok);
        if (packed is null) Missing("PackedUp called with the camp");

        // A throwing Unpacked changes nothing; a throwing Check is a refusal.
        var loud = ProofPipeline();
        Registered(loud, Proof, ProofPack(unpacked: _ => throw new InvalidOperationException("boom")));
        var (fine, _) = Packs(loud, new FakeWorld());
        Assert.True(Unpack(fine, "p1", 0, 0, 0, 0).Ok);
        Assert.Single(Of(fine, Proof));

        var broken = ProofPipeline();
        Registered(broken, Proof, ProofPack(check: _ => throw new InvalidOperationException("boom")));
        var brokenWorld = new FakeWorld();
        var (refusing, _) = Packs(broken, brokenWorld);
        Assert.Equal((false, CantNow), Unpack(refusing, "p1", 0, 0, 0, 0));
        Assert.Empty(brokenWorld.Placed);
        Assert.Single(brokenWorld.Given);
    }

    [Fact]
    public void PickingUpAPiecePacksUpTheCamp()
    {
        var pipeline = ProofPipeline();
        Registered(pipeline, Proof, ProofPack());
        var world = new FakeWorld();
        var (packs, camps) = Packs(pipeline, world);
        Assert.True(Unpack(packs, "p1", 0, 0, 0, 0).Ok);
        Assert.Single(camps);
        var before = world.Removed.Count;

        Assert.Equal((false, ""), PickedUp(packs, "p1", 50, 0, 50)); // nothing of a camp there
        Assert.Equal(before, world.Removed.Count);

        Assert.Equal((true, $"packs: {Proof}:{Pack} packed up by p2: 2 more pieces taken up"), PickedUp(packs, "p2", 0.3, 0, 4.2));
        var taken = world.Removed.Skip(before).ToList();
        Assert.Equal(new[] { "proof-bedroll", "proof-tent" }, taken.Select(r => r.Prop).Order());
        Assert.DoesNotContain(taken, r => r.Prop == "proof-campfire"); // the game gave that one back as the pack
        Assert.Empty(Of(packs, Proof));
        Assert.Empty(camps);
        Assert.False(PickedUp(packs, "p2", 0, 0, 0).Ok);
    }

    [Fact]
    public void CampsOutsideABaseAreForgottenAtStart()
    {
        var pipeline = ProofPipeline();
        Registered(pipeline, Proof, ProofPack());
        var (packs, camps) = Packs(pipeline, new FakeWorld());
        Assert.True(Unpack(packs, "p1", 0, 0, 0, 0, inBase: true).Ok);
        Assert.True(Unpack(packs, "p2", 100, 0, 100, 0, inBase: false).Ok);
        Assert.Equal(2, camps.Count);

        Assert.Equal(1, Invoke(packs, "WorldStarted", []));
        Assert.Equal("p1", Member(Assert.Single(Of(packs, Proof)), "PlayerKey"));
        Assert.Single(Of(packs, Proof, "p1"));
        Assert.Empty(Of(packs, Proof, "p2"));
        Assert.Single(camps);

        var state = Member(Make(TypeNamed("LivingLegends.LegendState")), "Camps");
        Assert.IsType(typeof(List<>).MakeGenericType(CampType), state); // kept in the world's save
    }

    [Fact]
    public void CampsListAndPackCommandsAreThere()
    {
        var pipeline = ProofPipeline();
        Registered(pipeline, Proof, ProofPack());
        var (packs, _) = Packs(pipeline, new FakeWorld());
        Assert.Equal(["camps: 0"], Lines((string)Invoke(packs, "List", [])!));
        Assert.True(Unpack(packs, "p1", 10, 0, 20, 90).Ok);
        Assert.Equal(["camps: 1", $"{Proof}:{Pack} for p1 at 10,0,20 facing 90, outside a base: proof-tent, proof-bedroll, proof-campfire"],
            Lines((string)Invoke(packs, "List", [])!));

        Assert.NotEqual("Admin", PermissionOf(CommandThere("legends camps")));
        var fail = CommandThere("legends test packs");
        Assert.Equal("Admin", PermissionOf(fail));
        Assert.Contains("fail <piece number>|off", DescriptionOf(fail));
        var sources = AllSources();
        Assert.Contains("packs: piece ", sources);
        Assert.Contains("packs: pieces place as normal", sources);
        Assert.IsType(ApiType("CampPacks"), StaticValue(typeof(Legends), "Packs"));
    }
}

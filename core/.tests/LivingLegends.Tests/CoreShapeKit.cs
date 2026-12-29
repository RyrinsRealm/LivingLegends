using System.Collections;
using System.Reflection;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape130;

namespace LivingLegends.Tests;

// What the camp-kit tests need (spec: .modkit/specs/core-cade-kit/SPEC.md): a world that records what core placed, took
// up and gave, the proof's camp registered, and Kiln's answers as tasks. New members are reached by name, so one the
// build hasn't made yet reads "missing: <what>".
static class CoreShapeKit
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    public const string Pack = "proof-pack";
    public const string Cade = "carpenter01";
    public const string Coins = "Build_TerrainMaterial_T6_Wetlands_Gold_Coins";

    public sealed class FakeWorld
    {
        public readonly List<(string ModId, string Piece, string Pack, double X, double Y, double Z, double Facing)> Placed = [];
        public readonly List<(string ModId, string Prop, double X, double Y, double Z)> Removed = [];
        public readonly List<(string Player, string ModId, string Pack)> Given = [];
        public bool Gives = true;

        public bool Place(string modId, string piece, string pack, double x, double y, double z, double facing)
        {
            Placed.Add((modId, piece, pack, x, y, z, facing));
            return true;
        }

        public bool RemoveAt(string modId, string prop, double x, double y, double z)
        {
            Removed.Add((modId, prop, x, y, z));
            return true;
        }

        public bool GiveBack(string player, string modId, string pack)
        {
            if (!Gives) return false;
            Given.Add((player, modId, pack));
            return true;
        }
    }

    // The proof's camp: a tent, a bedroll and a campfire. A pack spec's extra fields (RemadeBy) go in by name.
    public static ItemPipeline ProofPipeline(params (string Name, object? Value)[] packFields)
    {
        var pipeline = (ItemPipeline)Pipeline(new FakeKiln());
        Registered(pipeline, Proof, ModelProp("proof-tent"));
        Registered(pipeline, Proof, Bed("proof-bedroll"));
        Registered(pipeline, Proof, Prop("proof-campfire", Bonfire));
        Registered(pipeline, Proof, Prop(Pack, Banner, ("DisplayName", "Proof Camp Pack"), ("OutsideBase", true)));
        var spec = (PackSpec)Spec(typeof(PackSpec), [("Pack", Pack),
            ("Pieces", new List<PieceSpec> { new() { Prop = "proof-tent" }, new() { Prop = "proof-bedroll", Z = 0.2 }, new() { Prop = "proof-campfire", Z = 4 } }),
            .. packFields]);
        var (ok, message) = pipeline.Register(Proof, spec);
        Assert.True(ok, message);
        return pipeline;
    }

    public static (CampPacks Packs, List<Camp> Camps, FakeWorld World, List<string> Log) Camping(ItemPipeline? pipeline = null)
    {
        var world = new FakeWorld();
        var camps = new List<Camp>();
        var log = new List<string>();
        var packs = new CampPacks(pipeline ?? ProofPipeline(), camps, world.Place, world.RemoveAt, world.GiveBack) { Log = log.Add };
        return (packs, camps, world, log);
    }

    // CampPacks.Fits: (player key, mod id, pack) to whether one pack would go in the bag.
    public static void SetFits(CampPacks packs, Func<string, string, string, (bool? Fits, string Why)> answer) =>
        SetMember(packs, "Fits", (Func<string, string, string, Task<(bool?, string)>>)((player, modId, pack) => Task.FromResult<(bool?, string)>(answer(player, modId, pack))));

    public static (bool Ok, string Message) PackUp(CampPacks packs, string player) => Answer(Invoke(packs, "PackUp", [typeof(string)], player));

    // The value of a Task a member answered, waited for.
    public static object? Awaited(object? task, string what)
    {
        var t = task as Task;
        if (t is null) Missing($"{what} answering a Task");
        Assert.True(t.Wait(TimeSpan.FromSeconds(5)), $"{what} didn't finish");
        return t.GetType().GetProperty("Result")?.GetValue(t);
    }

    public static IList ListMember(object target, string name)
    {
        var list = Member(target, name) as IList;
        if (list is null) Missing($"{target.GetType().Name}.{name} as a list");
        return list;
    }

    public static object Owed(string player, string modId = Proof, string pack = Pack) =>
        Spec(ApiType("OwedPack"), ("PlayerKey", player), ("ModId", modId), ("Pack", pack));

    public static string OwedText(object owed) => $"{Member(owed, "ModId")}:{Member(owed, "Pack")} to {Member(owed, "PlayerKey")}";

    public static List<string> Joined(CampPacks packs, string player)
    {
        var lines = Awaited(Invoke(packs, "Joined", [typeof(string)], player), "CampPacks.Joined(string)");
        var all = lines as IEnumerable<string>;
        if (all is null) Missing("CampPacks.Joined(string) answering its chat lines");
        return all.ToList();
    }

    public static Camp OutsideCamp(string player, double x) => new()
    {
        ModId = Proof, Pack = Pack, PlayerKey = player, X = x, InBase = false,
        Pieces = [new CampPiece { Prop = "proof-tent", X = x }, new CampPiece { Prop = "proof-bedroll", X = x }, new CampPiece { Prop = "proof-campfire", X = x }],
    };

    public static string UnreleasedChangelog()
    {
        var changelog = ReadModFile("CHANGELOG.md");
        // [Unreleased] becomes [1.3.0] at release.
        var start = Math.Max(changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal), changelog.IndexOf("## [1.3.0]", StringComparison.Ordinal));
        if (start < 0) Missing("## [Unreleased] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        return end < 0 ? changelog[start..] : changelog[start..end];
    }

    public static PropertyInfo PropertyOf(Type type, string name)
    {
        var property = type.GetProperty(name, Any);
        if (property is null) Missing($"{type.Name}.{name}");
        return property;
    }
}

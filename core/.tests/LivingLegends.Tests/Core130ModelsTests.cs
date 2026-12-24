using System.Collections;
using System.Numerics;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;

namespace LivingLegends.Tests;

// Core 1.3.0: the contract and its capabilities, item models, the hip and a prop's colliders
// (spec: .modkit/specs/core-1.3-parts/SPEC.md rules 1, 2, 5 to 16 and 38).
public class Core130ModelsTests
{
    static readonly Guid LanternGuid = Guid.Parse("52423ab7-e2ff-440e-96d9-4cdb4fc10b8f");
    static readonly string[] Parts = ["items", "props", "item-models", "hip-models", "colliders", "links", "packs"];
    const string ContractAnswer = "contract: 1.5; items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes";

    static object Lantern(params (string Name, object? Value)[] more) =>
        Item(LanternGuid, "LegendsProof_Lantern", [("Model", "models/proof-lantern.glb"), ("Icon", "icons/proof-lantern.png"), .. more]);

    static ItemDefinition ToKiln(string modId, object spec)
    {
        var made = InvokeStatic(PipelineType, "ToKiln", [typeof(string), ItemSpecType], modId, spec);
        if (made is ItemDefinition definition) return definition;
        Missing("ItemPipeline.ToKiln(string modId, ItemSpec spec) returning an ItemDefinition");
        return null!;
    }

    static Guid ModelGuid(string modId, string name) => BlockIds.Derive(modId, "model", name);

    static void Refused(object pipeline, object spec, string field, FakeKiln kiln)
    {
        var (items, props) = (kiln.Items.Count, kiln.Props.Count);
        var (ok, message) = Register(pipeline, "living-test", spec);
        Assert.False(ok, $"should be refused for {field}: {message}");
        Assert.Contains(" refused: ", message);
        Assert.Contains(field, message);
        Assert.Equal((items, props), (kiln.Items.Count, kiln.Props.Count)); // Kiln was never asked
    }

    // ---- Contract (rules 1, 2)

    [Fact]
    public void ContractIs15WithTheNewParts()
    {
        Assert.Equal("1.5", StaticValue(typeof(Legends), "Contract"));
        foreach (var old in new[] { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5" }) Assert.True(Legends.Supports(old, "living-old"));
        Assert.False(Legends.Supports("1.6", "living-future"));
        Assert.False(Legends.Supports("2.0", "living-later"));
        Assert.StartsWith("1.3.0", VersionOfCore());
        foreach (var part in Parts) Assert.True(Legends.Has(part), part);
        foreach (var other in new[] { "stations", "", "Links", "models", "provides" }) Assert.False(Legends.Has(other), other);
        Assert.Equal("1.3.0", StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Version"));
    }

    [Fact]
    public void ContractAnswerNamesEveryPart()
    {
        var sources = AllSources();
        foreach (var part in Parts.Skip(2)) Assert.Contains($"{part}: ", sources);
        Assert.Contains(ContractAnswer, KilnCommands());
    }

    // ---- Item models (rules 5 to 8)

    [Fact]
    public void ItemModelGoesToKilnAsTheCooksGuid()
    {
        var made = ToKiln(Proof, Lantern());
        Assert.Equal(ModelGuid(Proof, "models/proof-lantern"), Guid.Parse(made.Model!));
        Assert.Equal((LanternGuid, "LegendsProof_Lantern", "icons/proof-lantern.png"), (made.Guid, made.Name, made.Icon));
        Assert.Equal(ModelGuid(Proof, "models/camp/lamp"), Guid.Parse(ToKiln(Proof, Lantern(("Model", "models/camp/lamp.gltf"))).Model!));
        Assert.NotEqual(ModelGuid(Proof, "models/proof-lantern"), Guid.Parse(ToKiln("living-lanterns", Lantern()).Model!)); // the mod's own cook
        Assert.Null(ToKiln(Proof, Item(LanternGuid, "LegendsProof_Plain")).Model);

        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        var (ok, message) = Register(pipeline, Proof, Lantern());
        Assert.True(ok, message);
        Assert.Single(kiln.Items);
        Assert.Equal(ModelGuid(Proof, "models/proof-lantern"), Guid.Parse(kiln.Items[0].Model!));
        Assert.True(Register(pipeline, Proof, Item(Guid.Parse("494b68ee-107b-41ba-8fcc-58628b67ff86"), "LegendsProof_Plain")).Ok);
        Assert.Null(kiln.Items[1].Model);
    }

    [Fact]
    public void ItemModelPathAndIconAreChecked()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        foreach (var path in new[] { "models/lantern.fbx", "models/lantern", "", " ", "C:/mods/lantern.glb", "/models/lantern.glb",
                     "../lantern.glb", "models/../../lantern.glb", "item:Material_T1_Twigs" })
            Refused(pipeline, Lantern(("Model", path)), "Model", kiln);
        Refused(pipeline, Lantern(("Icon", null)), "Icon", kiln); // the bag picture never comes from the model
        Assert.Empty(kiln.Items);

        Assert.True(Register(pipeline, Proof, Lantern()).Ok);
        Assert.True(Register(pipeline, Proof, Item(Guid.Parse("1842792b-09df-47d3-818a-7756e8fa5bce"), "LegendsProof_Lamp",
            ("Model", "models/lamp.gltf"), ("Icon", "item:Material_T1_Twigs"))).Ok);
        Assert.Equal(2, kiln.Items.Count);
    }

    [Fact]
    public void TestDropCommandIsThere()
    {
        var drop = CommandThere("legends test drop");
        Assert.Equal("Admin", PermissionOf(drop));
        Assert.Contains("<mod>:<name>", DescriptionOf(drop));
        Assert.Contains("[player name]", DescriptionOf(drop));
        var sources = AllSources();
        Assert.Contains("items: dropped 1 ", sources);
        Assert.Contains("items: drop '", sources);
        Assert.Contains("Spawn.Item(", sources);
    }

    // ---- At the hip (rules 9 to 11)

    sealed class FakeHip
    {
        public readonly List<(string ModId, EntityId Player, uint Prop)> Attached = [];
        public readonly List<(string ModId, EntityId Player)> Detached = [];
        public bool Takes = true;

        public bool Attach(string modId, EntityId player, uint prop)
        {
            if (!Takes) return false;
            Attached.Add((modId, player, prop));
            return true;
        }

        public bool Detach(string modId, EntityId player)
        {
            Detached.Add((modId, player));
            return true;
        }
    }

    static (object Hip, object Pipeline, FakeHip Fake) HipWorld()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Registered(pipeline, Proof, ModelProp("proof-lantern-hip"));
        Registered(pipeline, Proof, ModelProp("proof-lantern-hip2"));
        Registered(pipeline, Proof, Prop("proof-campfire", Bonfire));
        Registered(pipeline, Proof, Bed("proof-bed"));
        Registered(pipeline, Proof, Item(Guid.Parse("5944a187-2395-4c90-a92b-0b2e7f4c119a"), "LegendsProof_SpoiledThing"));
        Registered(pipeline, "living-other", ModelProp("other-hip"));
        Register(pipeline, Proof, ModelProp("Bad Name")); // refused
        var fake = new FakeHip();
        var hip = New(ApiType("HipModels"), [PipelineType, typeof(Func<string, EntityId, uint, bool>), typeof(Func<string, EntityId, bool>)],
            pipeline, (Func<string, EntityId, uint, bool>)fake.Attach, (Func<string, EntityId, bool>)fake.Detach);
        return (hip, pipeline, fake);
    }

    static (bool Ok, string Message) Show(object hip, string modId, EntityId player, string prop) =>
        Answer(Invoke(hip, "Show", [typeof(string), typeof(EntityId), typeof(string)], modId, player, prop));

    static (bool Ok, string Message) Hide(object hip, string modId, EntityId player) =>
        Answer(Invoke(hip, "Hide", [typeof(string), typeof(EntityId)], modId, player));

    [Fact]
    public void HipShowsOnlyTheModsOwnModelledProp()
    {
        var (hip, pipeline, fake) = HipWorld();
        var me = new EntityId(7);

        var shown = Show(hip, Proof, me, "proof-lantern-hip");
        Assert.True(shown.Ok, shown.Message);
        Assert.Equal($"hip: {Proof}:proof-lantern-hip on {me}", shown.Message);
        Assert.Equal((Proof, me, IdOf(pipeline, Proof, "proof-lantern-hip", "prop")), Assert.Single(fake.Attached));

        foreach (var notMine in new[] { "proof-bed", "LegendsProof_SpoiledThing", "other-hip", "Bad Name", "nothing" })
        {
            var refused = Show(hip, Proof, me, notMine);
            Assert.False(refused.Ok, refused.Message);
            Assert.Equal($"hip: {Proof}:{notMine} refused: {notMine} is not a registered prop of {Proof}", refused.Message);
        }
        var noModel = Show(hip, Proof, me, "proof-campfire");
        Assert.Equal((false, $"hip: {Proof}:proof-campfire refused: proof-campfire has no Model of its own"), noModel);
        Assert.False(Show(hip, "", me, "proof-lantern-hip").Ok);
        Assert.Single(fake.Attached); // Kiln was never asked

        fake.Takes = false;
        var turnedDown = Show(hip, Proof, new EntityId(8), "proof-lantern-hip");
        Assert.Equal((false, $"hip: {Proof}:proof-lantern-hip refused: Kiln did not attach it"), turnedDown);

        Assert.IsType(ApiType("HipModels"), StaticValue(typeof(Legends), "Hip"));
    }

    [Fact]
    public void HipIsOneModelPerModPerPlayer()
    {
        var (hip, _, fake) = HipWorld();
        var me = new EntityId(7);
        Assert.True(Show(hip, Proof, me, "proof-lantern-hip").Ok);

        Assert.Equal((true, $"hip: {Proof}:proof-lantern-hip already on {me}"), Show(hip, Proof, me, "proof-lantern-hip"));
        Assert.Single(fake.Attached);

        Assert.True(Show(hip, Proof, me, "proof-lantern-hip2").Ok); // the old one comes off first
        Assert.Equal((Proof, me), Assert.Single(fake.Detached));
        Assert.Equal(2, fake.Attached.Count);

        Assert.True(Show(hip, "living-other", me, "other-hip").Ok); // another mod keeps its own
        Assert.Single(fake.Detached);
        Assert.Equal(2, ((IEnumerable)Member(hip, "All")!).Cast<object>().Count());

        Assert.Equal((true, $"hip: {Proof} off {me}"), Hide(hip, Proof, me));
        Assert.Equal(2, fake.Detached.Count);
        Assert.Single(((IEnumerable)Member(hip, "All")!).Cast<object>());
        Assert.Equal((false, $"hip: {Proof} has nothing at the hip of {me}"), Hide(hip, Proof, me));
        Assert.Equal(2, fake.Detached.Count);
    }

    // ---- Colliders (rules 12 to 16)

    static object Tent(params object[] boxes) => ModelProp("camp-tent", ("Colliders", Boxes(boxes)));

    static object ToBlock(object spec)
    {
        var block = InvokeStatic(PipelineType, "ToBlock", [spec.GetType()], spec);
        if (block is null) Missing($"a block from ItemPipeline.ToBlock({spec.GetType().Name})");
        return block;
    }

    static (Vector3 Size, Vector3? Center) BoxOf(object collider) => ((Vector3)Member(collider, "Size")!, (Vector3?)Member(collider, "Center"));

    [Fact]
    public void PropCollidersGoToKilnAsBoxes()
    {
        var one = ToBlock(Tent(Box(0, 1, -1.4, 3, 2, 0.1)));
        var collider = Member(one, "Collider");
        if (collider is null) Missing("PropBlock.Collider set from one box");
        Assert.Equal((new Vector3(3, 2, 0.1f), (Vector3?)new Vector3(0, 1, -1.4f)), BoxOf(collider));
        Assert.Null(Member(one, "Colliders"));

        var four = ToBlock(Tent(Box(0, 1, -1.4, 3, 2, 0.1), Box(-1.5, 1, 0, 0.1, 2, 2.85), Box(1.5, 1, 0, 0.1, 2, 2.85), Box(0, 2.05, 0, 3, 0.1, 2.85)));
        Assert.Null(Member(four, "Collider"));
        var list = ((IEnumerable?)Member(four, "Colliders"))?.Cast<object>().ToList();
        if (list is null) Missing("PropBlock.Colliders set from several boxes");
        Assert.Equal(
            new[] { (new Vector3(3, 2, 0.1f), new Vector3(0, 1, -1.4f)), (new Vector3(0.1f, 2, 2.85f), new Vector3(-1.5f, 1, 0)),
                    (new Vector3(0.1f, 2, 2.85f), new Vector3(1.5f, 1, 0)), (new Vector3(3, 0.1f, 2.85f), new Vector3(0, 2.05f, 0)) },
            list.Select(c => (BoxOf(c).Size, BoxOf(c).Center ?? default)));

        var none = ToBlock(ModelProp("camp-tent"));
        Assert.Null(Member(none, "Collider"));
        Assert.Null(Member(none, "Colliders"));
    }

    [Fact]
    public void PropCollidersAreChecked()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        var good = Box(0, 1, 0, 1, 2, 1);
        Refused(pipeline, Prop("camp-tent", Banner, ("Colliders", Boxes(good))), "Colliders", kiln); // no model of its own
        Refused(pipeline, Tent(), "Colliders", kiln);
        Refused(pipeline, Tent(Enumerable.Range(0, 17).Select(_ => Box(0, 1, 0, 1, 1, 1)).ToArray()), "Colliders", kiln);
        foreach (var bad in new[] { 0, -1, 32.5, double.NaN })
        {
            Refused(pipeline, Tent(Box(0, 1, 0, bad, 1, 1)), "Colliders[0].Width", kiln);
            Refused(pipeline, Tent(good, Box(0, 1, 0, 1, bad, 1)), "Colliders[1].Height", kiln);
            Refused(pipeline, Tent(Box(0, 1, 0, 1, 1, bad)), "Colliders[0].Depth", kiln);
        }
        foreach (var bad in new[] { 32.5, -33, double.NaN })
        {
            Refused(pipeline, Tent(Box(bad, 1, 0, 1, 1, 1)), "Colliders[0].X", kiln);
            Refused(pipeline, Tent(Box(0, bad, 0, 1, 1, 1)), "Colliders[0].Y", kiln);
            Refused(pipeline, Tent(good, good, Box(0, 1, bad, 1, 1, 1)), "Colliders[2].Z", kiln);
        }
        Assert.Empty(kiln.Props);

        var edges = Enumerable.Range(0, 16).Select(i => Box(i % 2 == 0 ? 32 : -32, -32, 32, 32, 32, 0.01)).ToArray();
        var (ok, message) = Register(pipeline, "living-test", Tent(edges));
        Assert.True(ok, message);
        Assert.Single(kiln.Props);
        Assert.Null(BedSpecType.GetProperty("Colliders")); // Kiln refuses colliders on a bed
    }

    [Fact]
    public void ShowListsColliders()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Registered(pipeline, Proof, ModelProp("proof-tent", ("Colliders", Boxes(Box(0, 1, -1.4, 3, 2, 0.1), Box(-1.5, 1, 0, 0.1, 2, 2.85)))));
        Registered(pipeline, Proof, ModelProp("proof-sign"));

        var tent = Answer(Invoke(pipeline, "Show", [typeof(string)], $"{Proof}:proof-tent"));
        Assert.True(tent.Ok, tent.Message);
        Assert.EndsWith("; outside base look; colliders 2: 3x2x0.1 at 0,1,-1.4 | 0.1x2x2.85 at -1.5,1,0", tent.Message);
        var sign = Answer(Invoke(pipeline, "Show", [typeof(string)], $"{Proof}:proof-sign"));
        Assert.True(sign.Ok, sign.Message);
        Assert.EndsWith("; outside base look", sign.Message);
        Assert.DoesNotContain("colliders", sign.Message);
    }
}

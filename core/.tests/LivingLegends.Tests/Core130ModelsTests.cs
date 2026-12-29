using System.Collections;
using System.Numerics;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape140;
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
    const string ContractAnswer = "items: yes; props: yes; item-models: yes; hip-models: yes; colliders: yes; links: yes; packs: yes";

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
        var (items, props, blocks) = (kiln.Items.Count, kiln.Props.Count, kiln.ItemBlocks.Count);
        var (ok, message) = Register(pipeline, "living-test", spec);
        Assert.False(ok, $"should be refused for {field}: {message}");
        Assert.Contains(" refused: ", message);
        Assert.Contains(field, message);
        Assert.Equal((items, props, blocks), (kiln.Items.Count, kiln.Props.Count, kiln.ItemBlocks.Count)); // Kiln was never asked
    }

    // ---- Contract (rules 1, 2)

    [Fact]
    public void ContractIs15WithTheNewParts()
    {
        ContractIsAtLeast("1.5");
        foreach (var old in new[] { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5" }) Assert.True(Legends.Supports(old, "living-old"));
        Assert.False(Legends.Supports(NextContract(), "living-future"));
        Assert.False(Legends.Supports("2.0", "living-later"));
        CoreIsAtLeast("1.3.0");
        foreach (var part in Parts) Assert.True(Legends.Has(part), part);
        foreach (var other in new[] { "stations", "", "Links", "models", "provides" }) Assert.False(Legends.Has(other), other);
        VersionIsAtLeast((string?)StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Version"), "1.3.0", "What's new");
    }

    [Fact]
    public void ContractAnswerNamesEveryPart()
    {
        var sources = AllSources();
        foreach (var part in Parts.Skip(2)) Assert.Contains($"{part}: ", sources);
        ContractAnswerIsAtLeast(KilnCommands(), "1.5", ContractAnswer);
    }

    // ---- Item models (rules 5 to 8)

    // ItemModelGoesToKilnAsTheCooksGuid moved to Core130FixTests.ItemWithAModelGoesToKilnAsAnItemBlock: an item with a
    // Model goes to Kiln as an item block now (core-1.3-fix rule 2), not as ItemDefinition.Model.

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
        Assert.Empty(kiln.ItemBlocks);

        Assert.True(Register(pipeline, Proof, Lantern()).Ok);
        Assert.True(Register(pipeline, Proof, Item(Guid.Parse("1842792b-09df-47d3-818a-7756e8fa5bce"), "LegendsProof_Lamp",
            ("Model", "models/lamp.gltf"), ("Icon", "item:Material_T1_Twigs"))).Ok);
        Assert.Equal(2, kiln.Items.Count + kiln.ItemBlocks.Count); // item blocks since core-1.3-fix rule 2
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

    // ---- At the hip (rules 9 to 11): since core-1.3-fix3 the hip holds a body part of the mod's data file in a place of
    // core's own, not a registered prop; Core130Fix3Tests has it.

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

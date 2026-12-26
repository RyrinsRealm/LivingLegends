using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;

namespace LivingLegends.Tests;

// Core 1.3.0-test.2: the fixes for what core 1.3.0-test.1 got wrong in a game (spec: .modkit/specs/core-1.3-fix/SPEC.md).
// New types and members are reached by name, so one the build hasn't made yet reads "missing: <what>".
public class Core130FixTests
{
    static readonly Guid LanternGuid = Guid.Parse("52423ab7-e2ff-440e-96d9-4cdb4fc10b8f");
    static readonly Guid BreadGuid = Guid.Parse("494b68ee-107b-41ba-8fcc-58628b67ff86");
    static readonly Guid SpoiledGuid = Guid.Parse("5944a187-2395-4c90-a92b-0b2e7f4c119a");
    static readonly Guid LanternRecipeGuid = Guid.Parse("26764e33-e940-4b74-97e2-c416306b1467");
    const string Torch = "Tool_Torch01";
    const string FlatBread = "Food_T3_dish_grain_baked_FlatBread";

    static Type LightType => ApiType("HeldLightSpec");

    static object Light(params (string Name, object? Value)[] values) => Spec(LightType, values);

    // The proof lantern as the fix registers it: a torch with a model, a picture and a light of its own.
    static object Lantern(params (string Name, object? Value)[] more) =>
        Spec(ItemSpecType, [("Guid", LanternGuid), ("Name", "LegendsProof_Lantern"), ("LooksLike", Torch), ("DisplayName", "Proof Lantern"),
            ("Description", "A test lantern."), ("Model", "models/proof-lantern.glb"), ("Icon", "icons/proof-lantern.png"),
            ("Light", Light(("BurnSeconds", 1800), ("Radius", 8.0), ("Color", "#ffc890"), ("Brightness", 1.5))), .. more]);

    static object PartInline(object? part) => part is null ? null! : part.GetType().GetProperty("Inline") is { } inline ? inline.GetValue(part)! : part;

    static object VisualOf(object block)
    {
        var visual = PartInline(Member(block, "Visual"));
        if (visual is null) Missing("a VisualBlock in the block's Visual");
        return visual;
    }

    static string? ItemRefText(object? itemRef) => itemRef?.ToString();

    static object ItemBlockOf(string modId, object spec)
    {
        var block = InvokeStatic(PipelineType, "ToBlock", [typeof(string), ItemSpecType], modId, spec);
        if (block is not ItemBlock) Missing("ItemPipeline.ToBlock(string modId, ItemSpec spec) returning an ItemBlock");
        return block;
    }

    static void Refused(object pipeline, object spec, string field, FakeKiln kiln)
    {
        var asked = (kiln.Items.Count, kiln.ItemBlocks.Count, kiln.Props.Count);
        var (ok, message) = Register(pipeline, Proof, spec);
        Assert.False(ok, $"should be refused for {field}: {message}");
        Assert.Contains(" refused: ", message);
        Assert.Contains(field, message);
        Assert.Equal(asked, (kiln.Items.Count, kiln.ItemBlocks.Count, kiln.Props.Count)); // Kiln was never asked
    }

    static string Code(string folder) => string.Join("\n", Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
        .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).Select(File.ReadAllText));

    static string ProofFolder() => Path.Combine(ModFolder(), "proof", "LegendsItemsProof");

    // ---- The tent (rule 1)

    [Fact]
    public void PropWithAModelGoesToKilnWithNoLike()
    {
        var tent = InvokeStatic(PipelineType, "ToBlock", [PropSpecType],
            ModelProp("camp-tent", ("Colliders", Boxes(Box(0, 1, -1.4, 3, 2, 0.1), Box(-1.5, 1, 0, 0.1, 2, 2.85)))))!;
        var visual = VisualOf(tent);
        // Kiln refuses a box of your own beside a game item's look (world-blocks.md "Its collision"): the tent's fault.
        Assert.Null(Member(visual, "Like"));
        Assert.Equal(("models/camp-tent.glb", "icons/camp-tent.png"), ((string?)Member(visual, "Model"), (string?)Member(visual, "Icon")));

        var hip = VisualOf(InvokeStatic(PipelineType, "ToBlock", [PropSpecType], ModelProp("proof-lantern-hip"))!);
        Assert.Null(Member(hip, "Like"));

        // A prop without a model still starts from its look, and a bed keeps its starter beside a model of its own.
        var plain = VisualOf(InvokeStatic(PipelineType, "ToBlock", [PropSpecType], Prop("camp-fire", Bonfire))!);
        Assert.Equal(Bonfire, ItemRefText(Member(plain, "Like")));
        var bedroll = Spec(BedSpecType, ("Name", "proof-bedroll"), ("LooksLike", Mattress), ("DisplayName", "Bedroll"),
            ("Model", "models/proof-bedroll.glb"), ("Icon", "icons/proof-bedroll.png"), ("Lies", Spec(ApiType("SpotSpec"), ("Y", 0.15))));
        Assert.Equal(Mattress, ItemRefText(Member(VisualOf(InvokeStatic(PipelineType, "ToBlock", [BedSpecType], bedroll)!), "Like")));
    }

    // ---- Items with a model of their own (rules 2 to 4)

    [Fact]
    public void ItemWithAModelGoesToKilnAsAnItemBlock()
    {
        var block = (ItemBlock)ItemBlockOf(Proof, Lantern());
        Assert.Equal(("Proof Lantern", "A test lantern."), (block.Name, block.Description));
        // Its released GUID, and so the id test.1's world gave it (FNV-1a of the GUID: 0xb313907d in kiln.log).
        Assert.Equal(BlockIdentity.Legacy(LanternGuid), block.Identity);
        Assert.Equal(0xb313907du, block.Identity!.Id);
        Assert.Equal(Torch, block.VanillaLook);

        var visual = VisualOf(block);
        Assert.Equal(BlockIds.Derive(Proof, "model", "models/proof-lantern").ToString(), (string?)Member(visual, "Model"));
        Assert.Equal("icons/proof-lantern.png", (string?)Member(visual, "Icon"));
        Assert.Null(Member(visual, "Like"));
        Assert.Null(Member(visual, "Dropped")); // its own model lies on the ground
        Assert.Equal("LegendsProof_Lantern-light", ((VfxRef?)Member(visual, "Vfx"))?.Name); // the look's VFX puts the model in the hand

        var tool = block.Tool;
        if (tool is null) Missing("ItemBlock.Tool for an item with a Light");
        Assert.Equal("torch", tool.Harvests?.Key);
        Assert.Equal(1800.0, tool.Durability);
        Assert.Null(tool.BreaksInto); // the game torch's own burnt torch

        var light = InvokeStatic(PipelineType, "LightOf", [ItemSpecType], Lantern()) as VfxBlock;
        if (light?.Light is null) Missing("ItemPipeline.LightOf(ItemSpec) returning a VfxBlock with a Light");
        Assert.Equal(("#ffc890", 8f, 1.5f), (light.Light.Color, light.Light.Radius, light.Light.Brightness));
        Assert.Null(InvokeStatic(PipelineType, "LightOf", [ItemSpecType], Item(SpoiledGuid, "LegendsProof_SpoiledThing")));

        // The cook's model is the mod's own, and any path works.
        Assert.Equal(BlockIds.Derive(Proof, "model", "models/camp/lamp").ToString(),
            (string?)Member(VisualOf(ItemBlockOf(Proof, Lantern(("Model", "models/camp/lamp.gltf")))), "Model"));
        Assert.NotEqual(BlockIds.Derive(Proof, "model", "models/proof-lantern").ToString(),
            (string?)Member(VisualOf(ItemBlockOf("living-lanterns", Lantern())), "Model"));

        // Through the pipeline: an item with a model and a light goes to the item-block sender with the mod's id, the rest
        // to Content.Items (a model with no light stays there too: ItemWithAModelButNoLightStaysOnItemContent).
        var kiln = new FakeKiln();
        var pipeline = BlockPipeline(kiln);
        var (ok, message) = Register(pipeline, Proof, Lantern());
        Assert.True(ok, message);
        Assert.Equal($"items: {Proof}:LegendsProof_Lantern defined 0x1b100001", message);
        var (modId, sent) = Assert.Single(kiln.ItemBlocks);
        Assert.Equal(Proof, modId);
        Assert.Equal("LegendsProof_Lantern", Member(sent, "Name"));
        Assert.Empty(kiln.Items);
        var record = Record(pipeline, Proof, "LegendsProof_Lantern", "item");
        Assert.Equal((LanternGuid, "registered"), ((Guid)Member(record, "Guid")!, (string)Member(record, "State")!));

        Assert.True(Register(pipeline, Proof, Item(SpoiledGuid, "LegendsProof_SpoiledThing")).Ok);
        Assert.Null(Assert.Single(kiln.Items).Model);
        Assert.Single(kiln.ItemBlocks);
    }

    [Fact]
    public void ItemWithAModelButNoLightStaysOnItemContent()
    {
        // Living Lanterns' Belt Lantern: a model, no light, a copy of the club. An item block without a light is a material,
        // which stacks and has no item entity, so Kiln's InstanceData (the lantern's fuel) would be lost on it.
        const string Lanterns = "living-lanterns";
        const string Club = "Weapon_T0_1H_Mace_Club_Craft";
        var beltGuid = Guid.Parse("31f57288-8c96-49dd-ab40-c4712dc9839a");
        var belt = Spec(ItemSpecType, ("Guid", beltGuid), ("Name", "LivingLanterns_Lantern"), ("LooksLike", Club), ("DisplayName", "Belt Lantern"),
            ("Description", "A test belt lantern."), ("Model", "models/lantern.glb"), ("Icon", "icons/lantern.png"));
        var cooked = BlockIds.Derive(Lanterns, "model", "models/lantern").ToString();

        // As in core 1.3.0-test.1: started from its look, its GUID kept, the cook's model as the equipment model.
        var made = InvokeStatic(PipelineType, "ToKiln", [typeof(string), ItemSpecType], Lanterns, belt) as ItemDefinition;
        if (made is null) Missing("ItemPipeline.ToKiln(string modId, ItemSpec spec) returning an ItemDefinition");
        Assert.Equal((beltGuid, "LivingLanterns_Lantern", Club, cooked, "icons/lantern.png"),
            (made.Guid, made.Name, made.BaseOn, made.Model, made.Icon));

        var kiln = new FakeKiln();
        var pipeline = BlockPipeline(kiln);
        var (ok, message) = Register(pipeline, Lanterns, belt);
        Assert.True(ok, message);
        Assert.Equal($"items: {Lanterns}:LivingLanterns_Lantern defined 0x17e00001", message);
        Assert.Empty(kiln.ItemBlocks); // never an item block
        var sent = Assert.Single(kiln.Items);
        Assert.Equal((beltGuid, Club, cooked), (sent.Guid, sent.BaseOn, sent.Model));
        var record = Record(pipeline, Lanterns, "LivingLanterns_Lantern", "item");
        Assert.Equal((beltGuid, "registered"), ((Guid)Member(record, "Guid")!, (string)Member(record, "State")!));

        // Not a block, so a recipe of the same mod names it as written, not <mod>.<Name>.
        var recipe = Spec(ApiType("RecipeSpec"), ("Guid", Guid.Parse("8d0f5a43-6a1e-4f55-b0e4-2f6c3c9e7a11")), ("Name", "LivingLanterns_Lantern_Recipe"),
            ("Station", "hand"), ("Inputs", new List<(string, int)> { (Twigs, 1) }), ("Outputs", new List<(string, int)> { ("LivingLanterns_Lantern", 1) }));
        Assert.True(Register(pipeline, Lanterns, recipe).Ok);
        Assert.Equal(["LivingLanterns_Lantern"], Assert.Single(kiln.Recipes).Outputs.Select(o => o.Item));
    }

    [Fact]
    public void ItemLightIsChecked()
    {
        var kiln = new FakeKiln();
        var pipeline = BlockPipeline(kiln);
        Refused(pipeline, Lantern(("Model", null)), "Light", kiln); // a light needs a model of its own
        foreach (var bad in new[] { 0, -5, 86401 })
            Refused(pipeline, Lantern(("Light", Light(("BurnSeconds", bad)))), "Light.BurnSeconds", kiln);
        foreach (var bad in new[] { 0, 0.4, 30.5, double.NaN })
            Refused(pipeline, Lantern(("Light", Light(("Radius", bad)))), "Light.Radius", kiln);
        foreach (var bad in new[] { 0, -1, 10.5, double.NaN })
            Refused(pipeline, Lantern(("Light", Light(("Brightness", bad)))), "Light.Brightness", kiln);
        foreach (var bad in new[] { "orange", "#fff", "ffc890", "#ffc89g", "" })
            Refused(pipeline, Lantern(("Light", Light(("Color", bad)))), "Light.Color", kiln);
        foreach (var bad in new[] { " ", "Burnt Torch", "item:Tool_Torch01" })
            Refused(pipeline, Lantern(("Light", Light(("BurnsOutInto", bad)))), "Light.BurnsOutInto", kiln);

        // The defaults are the game torch's: 600 s, white, radius 6, brightness 1.
        var plain = Light();
        Assert.Equal((600, 6.0, "#ffffff", 1.0, (string?)null),
            ((int)Member(plain, "BurnSeconds")!, (double)Member(plain, "Radius")!, (string)Member(plain, "Color")!,
                (double)Member(plain, "Brightness")!, (string?)Member(plain, "BurnsOutInto")));
        var edges = Lantern(("Light", Light(("BurnSeconds", 86400), ("Radius", 30), ("Brightness", 10), ("Color", "#A0b1C2"),
            ("BurnsOutInto", "Tool_Torch01_Burnt"))));
        var (ok, message) = Register(pipeline, Proof, edges);
        Assert.True(ok, message);
        Assert.Single(kiln.ItemBlocks);
    }

    [Fact]
    public void ModelItemsInRecipesGoByTheirBlockName()
    {
        var kiln = new FakeKiln();
        var pipeline = BlockPipeline(kiln);
        Registered(pipeline, Proof, Lantern());
        Registered(pipeline, Proof, Item(SpoiledGuid, "LegendsProof_SpoiledThing"));
        var recipe = Spec(ApiType("RecipeSpec"), ("Guid", LanternRecipeGuid), ("Name", "LegendsProof_Lantern_Recipe"), ("Station", "hand"),
            ("Inputs", new List<(string, int)> { (Twigs, 1), ("LegendsProof_SpoiledThing", 1) }),
            ("Outputs", new List<(string, int)> { ("LegendsProof_Lantern", 1) }));
        var (ok, message) = Register(pipeline, Proof, recipe);
        Assert.True(ok, message);
        var sent = Assert.Single(kiln.Recipes);
        // Kiln names a block's item after the mod and the block, as the bedroll's is legends-items-proof.proof-bedroll.
        Assert.Equal([$"{Proof}.LegendsProof_Lantern"], sent.Outputs.Select(o => o.Item));
        Assert.Equal([Twigs, "LegendsProof_SpoiledThing"], sent.Inputs.Select(i => i.Item));

        // Another mod's recipe naming the same name means its own item, not this mod's block.
        var theirs = Spec(ApiType("RecipeSpec"), ("Guid", Guid.Parse("0be39522-2897-4569-b68b-3ae5192433d4")), ("Name", "Other_Recipe"),
            ("Station", "hand"), ("Inputs", new List<(string, int)> { (Twigs, 1) }), ("Outputs", new List<(string, int)> { ("LegendsProof_Lantern", 1) }));
        Assert.True(Register(pipeline, "living-other", theirs).Ok);
        Assert.Equal(["LegendsProof_Lantern"], kiln.Recipes[1].Outputs.Select(o => o.Item));
    }

    [Fact]
    public void ProofBreadStartsFromFlatBread()
    {
        var folder = ProofFolder();
        var code = Code(folder);
        var bread = Regex.Match(code, "Name = \"LegendsProof_Bread\"[^}]*\\}", RegexOptions.Singleline);
        Assert.True(bread.Success, "missing: the proof bread's ItemSpec");
        Assert.Contains($"LooksLike = \"{FlatBread}\"", bread.Value);
        Assert.Contains(BreadGuid.ToString(), code[..bread.Index][^400..]); // its GUID stays: no world ever had it
        Assert.DoesNotContain("Model =", bread.Value); // a food keeps its starter only on Content.Items (rule 4)
        Assert.Contains("Icon = \"icons/proof-bread.png\"", bread.Value);
        Assert.DoesNotContain("Food_WheatProduct_Bread", code); // an unused game item no world has
        Assert.DoesNotContain("proof-bread", File.ReadAllText(Path.Combine(folder, "assets", "cook.json")));
    }

    // ---- What a world has (rule 5)

    static ContentDefinition Defined(uint id, string name, string state, string[] worlds, string? problem = null, bool recipe = false) =>
        new(recipe ? ContentKind.Recipes : ContentKind.Items, Guid.NewGuid(), id, name, state, worlds, Owner: null!, Problem: problem!);

    [Fact]
    public void ItemsSaysRegisteredOnlyWhenAWorldHasIt()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        var spoiled = Register(pipeline, Proof, Item(SpoiledGuid, "LegendsProof_SpoiledThing"));
        // Kiln took the definition; no world has it yet.
        Assert.Equal((true, $"items: {Proof}:LegendsProof_SpoiledThing defined 0x17e00001"), spoiled);
        Registered(pipeline, Proof, Item(BreadGuid, "LegendsProof_Bread"));
        Registered(pipeline, Proof, Spec(ApiType("RecipeSpec"), ("Guid", LanternRecipeGuid), ("Name", "LegendsProof_UsesBundle_Recipe"),
            ("Station", "hand"), ("Inputs", new List<(string, int)> { (Twigs, 1) }), ("Outputs", new List<(string, int)> { ("LegendsProof_SpoiledThing", 1) })));
        Registered(pipeline, Proof, Prop("proof-campfire", Bonfire));

        // Without Kiln's worlds (offline, or a core with no NewContent) the list says what Kiln took, as before.
        Assert.Contains($"{Proof}:LegendsProof_SpoiledThing item 0x17e00001 registered", Lines((string)Invoke(pipeline, "List", [])!));

        var definitions = new List<ContentDefinition>
        {
            Defined(0x17e00001, "LegendsProof_SpoiledThing", "registered", ["server", "client"]),
            Defined(0x17e00002, "LegendsProof_Bread", "pending", [], "base item Food_WheatProduct_Bread not found"),
            Defined(0x4ec00001, "LegendsProof_UsesBundle_Recipe", "pending", [], recipe: true),
            Defined(0xb0b00001, "proof-campfire", "registered", ["server"], recipe: true), // a recipe of that id is not the prop's item
        };
        SetMember(pipeline, "Worlds", (Func<IReadOnlyList<ContentDefinition>>)(() => definitions));

        var lines = Lines((string)Invoke(pipeline, "List", [])!);
        Assert.Contains($"{Proof}:LegendsProof_SpoiledThing item 0x17e00001 registered in server, client", lines);
        Assert.Contains($"{Proof}:LegendsProof_Bread item 0x17e00002 not registered: pending: base item Food_WheatProduct_Bread not found", lines);
        Assert.Contains($"{Proof}:LegendsProof_UsesBundle_Recipe recipe 0x4ec00001 not registered: pending", lines);
        Assert.Contains($"{Proof}:proof-campfire prop 0xb0b00001 not registered: Kiln has no definition of it", lines);

        // The log hears each outcome once, and again when it changes; a definition still waiting with no problem says nothing.
        var worldLines = MethodOf(PipelineType, "WorldLines");
        var first = ((IEnumerable<string>)worldLines.Invoke(pipeline, [])!).ToList();
        Assert.Equal(
            [
                $"items: {Proof}:LegendsProof_SpoiledThing registered 0x17e00001 in server, client",
                $"items: {Proof}:LegendsProof_Bread not registered 0x17e00002: pending: base item Food_WheatProduct_Bread not found",
                $"items: {Proof}:proof-campfire not registered 0xb0b00001: Kiln has no definition of it",
            ], first);
        Assert.Empty((IEnumerable<string>)worldLines.Invoke(pipeline, [])!);
        definitions[2] = Defined(0x4ec00001, "LegendsProof_UsesBundle_Recipe", "registered", ["server"], recipe: true);
        Assert.Equal([$"items: {Proof}:LegendsProof_UsesBundle_Recipe registered 0x4ec00001 in server"],
            ((IEnumerable<string>)worldLines.Invoke(pipeline, [])!).ToList());

        var sources = AllSources();
        Assert.Contains("NewContent.Definitions()", sources);
        Assert.Contains("WorldLines()", sources.Replace("Legends.Items.WorldLines()", "WorldLines()"));
    }

    static string[] Lines(string text) => text.Split('\n');

    // ---- The hip (rule 6)

    [Fact]
    public void HipFindsThePelvisSlotByName()
    {
        var find = MethodOf(TypeNamed("LivingLegends.HipSlot"), "Find", typeof(IReadOnlyList<(string, long)>), typeof(string));
        (byte? Slot, string Why) Find(IReadOnlyList<(string, long)>? values)
        {
            var answer = find.Invoke(null, [values, "Pelvis"])!;
            return ((byte?)Member(answer, "Item1"), (string)Member(answer, "Item2")!);
        }

        Assert.Equal(((byte?)7, ""), Find([("Root", 0), ("Head", 1), ("Chest", 2), ("Pelvis", 7)]));
        Assert.Equal(((byte?)null, "keen::AttachmentSlot has no Pelvis"), Find([("Root", 0), ("Head", 1), ("pelvis", 3)]));
        Assert.Equal(((byte?)null, "the game has no keen::AttachmentSlot here"), Find(null));
        Assert.Equal(((byte?)null, "keen::AttachmentSlot has Pelvis twice"), Find([("Pelvis", 3), ("Pelvis", 4)]));
        Assert.Equal(((byte?)null, "keen::AttachmentSlot's Pelvis is 40, not a slot from 0 to 35"), Find([("Pelvis", 40)]));
        Assert.Equal(((byte?)null, "keen::AttachmentSlot's Pelvis is -1, not a slot from 0 to 35"), Find([("Pelvis", -1)]));

        var sources = AllSources();
        Assert.Contains("GameTypes.Find(\"keen::AttachmentSlot\")", sources);
        Assert.Contains("HipSlot.Find(", sources);
        Assert.DoesNotContain("PelvisSlot = 3", sources); // the guessed number of test.1
        Assert.DoesNotContain("HipOffset = new(0.2f, 0, 0)", sources); // up the spine in the pelvis joint's frame
    }

    sealed class FakeHip
    {
        public readonly List<(string ModId, EntityId Player, uint Prop)> Attached = [];

        public bool Attach(string modId, EntityId player, uint prop)
        {
            Attached.Add((modId, player, prop));
            return true;
        }

        public bool Detach(string modId, EntityId player) => true;
    }

    [Fact]
    public void HipSaysWhyKilnEndedAHold()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Registered(pipeline, Proof, ModelProp("proof-lantern-hip"));
        var fake = new FakeHip();
        var hip = New(ApiType("HipModels"), [PipelineType, typeof(Func<string, EntityId, uint, bool>), typeof(Func<string, EntityId, bool>)],
            pipeline, (Func<string, EntityId, uint, bool>)fake.Attach, (Func<string, EntityId, bool>)fake.Detach);
        var me = new EntityId(7);
        Assert.True(Answer(Invoke(hip, "Show", [typeof(string), typeof(EntityId), typeof(string)], Proof, me, "proof-lantern-hip")).Ok);

        SetMember(hip, "EndedWhy", (Func<string, EntityId, string>)((_, _) => "ParentDied"));
        var keep = MethodOf(hip.GetType(), "Keep", typeof(Func<string, EntityId, bool>));
        var lines = ((IEnumerable<string>)keep.Invoke(hip, [(Func<string, EntityId, bool>)((_, _) => false)])!).ToList();
        Assert.Equal([$"hip: Kiln ended {Proof}:proof-lantern-hip on {me}: ParentDied", $"hip: {Proof}:proof-lantern-hip on {me} again"], lines);
        Assert.Equal(2, fake.Attached.Count);

        // Still held: nothing to say.
        Assert.Empty((IEnumerable<string>)keep.Invoke(hip, [(Func<string, EntityId, bool>)((_, _) => true)])!);
        Assert.Contains(".Current.Reason", AllSources()); // Kiln's own reason, read from the handle
    }

    // ---- A game item on the ground (rule 7)

    [Fact]
    public void TestDropTakesAGameItemName()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Registered(pipeline, Proof, Item(LanternGuid, "LegendsProof_Lantern", ("LooksLike", Torch)));
        Registered(pipeline, Proof, Prop("proof-campfire", Bonfire));

        (bool Ok, string Message, uint Id, string Name, string Player) Drop(string text)
        {
            var answer = Invoke(pipeline, "ParseDrop", [typeof(string)], text)!;
            return ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!, (uint)Member(answer, "Item3")!,
                (string)Member(answer, "Item4")!, (string)Member(answer, "Item5")!);
        }

        var torch = Drop("Tool_Torch01 Ryrin of the Shroud");
        Assert.True(torch.Ok, torch.Message);
        Assert.Equal((0u, "Tool_Torch01", "Ryrin of the Shroud"), (torch.Id, torch.Name, torch.Player));
        var mine = Drop($"{Proof}:LegendsProof_Lantern");
        Assert.True(mine.Ok, mine.Message);
        Assert.Equal((IdOf(pipeline, Proof, "LegendsProof_Lantern", "item"), "LegendsProof_Lantern", ""), (mine.Id, mine.Name, mine.Player));
        Assert.False(Drop("Tool Torch!").Ok);
        Assert.False(Drop($"{Proof}:proof-campfire").Ok); // a prop has no look on the ground
        Assert.False(Drop("").Ok);

        var drop = CommandThere("legends test drop");
        Assert.Equal("Admin", PermissionOf(drop));
        Assert.Contains("<mod>:<name>|<game item>", DescriptionOf(drop));
        Assert.Contains("Items.Lookup(", AllSources());
    }

    // ---- The proof mod, the versions and the docs (rules 8 to 12)

    [Fact]
    public void ProofModHasTheFixParts()
    {
        var folder = ProofFolder();
        var project = File.ReadAllText(Path.Combine(folder, "LegendsItemsProof.csproj"));
        var sdk = Regex.Match(project, "Sdk=\"Kiln\\.Sdk/0\\.2\\.0-dev\\.(\\d+)\\.(\\d+)\"");
        Assert.True(sdk.Success, "missing: the proof's Kiln.Sdk version");
        var (major, minor) = (int.Parse(sdk.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(sdk.Groups[2].Value, CultureInfo.InvariantCulture));
        // Places of your own need Kiln.Sdk 0.2.0-dev.33.34 or newer (rule 8).
        Assert.InRange(major * 1000 + minor, 33034, int.MaxValue);
        Assert.DoesNotContain("<Version>0.2.0-test.9</Version>", project);
        Assert.Matches(new Regex("Include=\"living-legends\" Version=\"(&gt;|>)=1\\.3\\.0-test\\.2\""), project);

        var core = ReadModFile("core", "LivingLegends.csproj");
        Assert.Contains("Sdk=\"Kiln.Sdk/0.2.0-dev.33.4\"", core); // core stays on the Kiln every Living mod has
        Assert.StartsWith("1.3.0", VersionOfCore());
        Assert.NotEqual("1.3.0-test.1", VersionOfCore());

        var code = Code(folder);
        foreach (var text in new[]
                 {
                     "Light = new HeldLightSpec", "\"LegendsProof_Lantern_Recipe\"", LanternRecipeGuid.ToString(), "[Command(\"proof belt\"",
                     "BodyPlaces.Set(", "BodyPlaces.Clear(", "BodyPlaces.Capability", "\"legends-items-proof:proof-belt\"",
                     "\"legends-items-proof:proof-lantern-belt\"", "proof: belt lantern on ", "proof: belt lantern off ", "proof: belt refused: ",
                 })
            Assert.Contains(text, code);

        var belt = Directory.GetFiles(Path.Combine(folder, "blocks"), "*.json").Select(File.ReadAllText)
            .FirstOrDefault(t => t.Contains("\"bodyPlaces\""));
        if (belt is null) Missing("proof/LegendsItemsProof/blocks/*.json with bodyPlaces");
        foreach (var text in new[] { "\"proof-belt\"", "\"bodyParts\"", "\"proof-lantern-belt\"", "\"place\": \"proof-belt\"",
                     "\"models/proof-lantern-belt.glb\"", "\"attach\": \"Pelvis\"" })
            Assert.Contains(text, belt);
        Assert.True(File.Exists(Path.Combine(folder, "models", "proof-lantern-belt.glb")), "missing: proof/LegendsItemsProof/models/proof-lantern-belt.glb");
    }

    [Fact]
    public void DocsDescribeTheFix()
    {
        var contract = ReadModFile("integration", "CONTRACT.md");
        foreach (var text in new[] { "Light = new HeldLightSpec", "BurnSeconds", "BurnsOutInto", "item block", "registered in server", "defined 0x" })
            Assert.Contains(text, contract);
        var commands = KilnCommands();
        foreach (var text in new[] { "legends test drop <mod>:<name>|<game item> [player name]", "proof belt on|off [player name]",
                     "registered in server", "1.3.0-test.2" })
            Assert.Contains(text, commands);
    }
}

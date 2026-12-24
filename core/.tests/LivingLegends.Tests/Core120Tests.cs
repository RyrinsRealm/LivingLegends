using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.2.0, beds, props and models (spec: .modkit/specs/core-1.2-beds-props/SPEC.md,
// rule 17 has the shape). The new types and fields don't exist until the build adds them, so they are reached by name
// and a missing one reads "missing: <what>":
//   ComfortSpec, SpotSpec, BlockRecipeSpec, PropSpec   descriptions a mod hands core, init setters
//   BedSpec                                            gains Description, SpawnPoint, SkipsNight, Comfort, Recipe, Model,
//                                                      Icon, Lies, OutsideBase
//   ItemPipeline                                       (sendItem, sendRecipe, sendBed, sendProp); Register(PropSpec);
//                                                      static ToBlock(BedSpec) / ToBlock(PropSpec); Show(text)
//   Legends                                            Contract "1.4"; Has("props")
public class Core120Tests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static Type PipelineType => TypeNamed("LivingLegends.Api.ItemPipeline");
    static Type BedSpecType => TypeNamed("LivingLegends.Api.BedSpec");
    static Type PropSpecType => TypeNamed("LivingLegends.Api.PropSpec");
    static Type ComfortSpecType => TypeNamed("LivingLegends.Api.ComfortSpec");
    static Type SpotSpecType => TypeNamed("LivingLegends.Api.SpotSpec");
    static Type BlockRecipeSpecType => TypeNamed("LivingLegends.Api.BlockRecipeSpec");
    static Type ItemSpecType => TypeNamed("LivingLegends.Api.ItemSpec");

    const string Cot = "Prop_Decoration_Comfort1_T0_Bed_Cot";
    const string Mattress = "Prop_Decoration_Comfort1_T0_Bed_CrudeMatress";
    const string Banner = "Prop_Decoration_Ancients_Banner_Standing_01";
    const string Bonfire = "Prop_Decoration_Comfort2_T1_Hearth_Bonfire";
    const string Twigs = "Material_T1_Twigs";

    static readonly string[] Categories =
    [
        "hearth", "bed", "chair", "table", "bench", "throne", "bathtub", "sink", "toilet", "shower", "carpet",
        "illumination", "flame", "trophy", "stool", "kitchen", "wellness",
    ];

    // A description with its init setters filled in, by property name. A number is turned into the property's own number
    // type, so 5 fills a double Range.
    static object Spec(Type type, params (string Name, object? Value)[] values)
    {
        var spec = Make(type);
        foreach (var (name, value) in values)
        {
            var property = type.GetProperty(name, Any);
            if (property?.SetMethod is null) Missing($"{type.Name}.{name} with a setter");
            var target = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            var given = value is IConvertible && value is not string && target.IsPrimitive && value.GetType() != target
                ? Convert.ChangeType(value, target, CultureInfo.InvariantCulture)
                : value;
            property.SetValue(spec, given);
        }
        return spec;
    }

    static object Comfort(string category, int amount, double? range = null, int? warmth = null)
    {
        var values = new List<(string, object?)> { ("Category", category), ("Amount", amount) };
        if (range is { } r) values.Add(("Range", r));
        if (warmth is { } w) values.Add(("Warmth", w));
        return Spec(ComfortSpecType, [.. values]);
    }

    static object Spot(double x, double y, double z, double facing) =>
        Spec(SpotSpecType, ("X", x), ("Y", y), ("Z", z), ("Facing", facing));

    static object BlockRecipe(string station = "hand", List<(string Item, int Count)>? inputs = null) =>
        Spec(BlockRecipeSpecType, ("Station", station), ("Inputs", (IReadOnlyList<(string Item, int Count)>)(inputs ?? [(Twigs, 1)])));

    // A 1.1-shaped bed (Name, LooksLike, DisplayName) with any of the 1.2 fields on top.
    static object Bed(string name, string looksLike = Cot, string shown = "Camp Bed", params (string Name, object? Value)[] more) =>
        Spec(BedSpecType, [("Name", name), ("LooksLike", looksLike), ("DisplayName", shown), .. more]);

    static object Prop(string name, string looksLike = Banner, string shown = "Camp Tent", params (string Name, object? Value)[] more) =>
        Spec(PropSpecType, [("Name", name), ("LooksLike", looksLike), ("DisplayName", shown), .. more]);

    // Lethargy-shaped bedroll with its own model: Model needs Icon and Lies (Q6, Q7).
    static object Bedroll(params (string Name, object? Value)[] more) =>
        Bed("proof-bedroll", Mattress, "Proof Bedroll",
        [
            ("Description", "A roll to sleep on away from home."),
            ("Model", "models/proof-bedroll.glb"),
            ("Icon", "icons/proof-bedroll.png"),
            ("Lies", Spot(0, 0.1, 0, 90)),
            .. more,
        ]);

    // What the pipeline handed Kiln.
    sealed class FakeKiln
    {
        public readonly List<ItemDefinition> Items = [];
        public readonly List<(string ModId, object Bed)> Beds = [];
        public readonly List<(string ModId, object Prop)> Props = [];

        public uint SendItem(ItemDefinition item)
        {
            Items.Add(item);
            return 0x17e00000u + (uint)Items.Count;
        }

        public uint SendRecipe(RecipeDefinition recipe) => 0x4ec00001u;
    }

    static Func<string, T, uint> BedSender<T>(FakeKiln kiln) => (modId, bed) =>
    {
        kiln.Beds.Add((modId, bed!));
        return 0xbed00000u + (uint)kiln.Beds.Count;
    };

    static Func<string, T, uint> PropSender<T>(FakeKiln kiln) => (modId, prop) =>
    {
        kiln.Props.Add((modId, prop!));
        return 0xb0b00000u + (uint)kiln.Props.Count;
    };

    static object Pipeline(FakeKiln kiln)
    {
        var bedSink = typeof(Func<,,>).MakeGenericType(typeof(string), BedSpecType, typeof(uint));
        var propSink = typeof(Func<,,>).MakeGenericType(typeof(string), PropSpecType, typeof(uint));
        var ctor = PipelineType.GetConstructor(Any, null,
            [typeof(Func<ItemDefinition, uint>), typeof(Func<RecipeDefinition, uint>), bedSink, propSink], null);
        if (ctor is null)
            Missing("ItemPipeline(Func<ItemDefinition, uint> sendItem, Func<RecipeDefinition, uint> sendRecipe, "
                    + "Func<string, BedSpec, uint> sendBed, Func<string, PropSpec, uint> sendProp)");
        var bed = typeof(Core120Tests).GetMethod(nameof(BedSender), Any)!.MakeGenericMethod(BedSpecType).Invoke(null, [kiln])!;
        var prop = typeof(Core120Tests).GetMethod(nameof(PropSender), Any)!.MakeGenericMethod(PropSpecType).Invoke(null, [kiln])!;
        return ctor.Invoke([(Func<ItemDefinition, uint>)kiln.SendItem, (Func<RecipeDefinition, uint>)kiln.SendRecipe, bed, prop]);
    }

    static (bool Ok, string Message) Register(object pipeline, string modId, object spec)
    {
        var register = PipelineType.GetMethod("Register", Any, null, [typeof(string), spec.GetType()], null);
        if (register is null) Missing($"ItemPipeline.Register(string modId, {spec.GetType().Name})");
        var answer = register.Invoke(pipeline, [modId, spec])!;
        return ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!);
    }

    // The Kiln block core makes of a bed or prop description: BedBlock or PropBlock.
    static object ToBlock(object spec)
    {
        var toBlock = PipelineType.GetMethod("ToBlock", BindingFlags.Public | BindingFlags.Static, null, [spec.GetType()], null);
        if (toBlock is null) Missing($"static ItemPipeline.ToBlock({spec.GetType().Name})");
        var block = toBlock.Invoke(null, [spec]);
        if (block is null) Missing($"a block from ItemPipeline.ToBlock({spec.GetType().Name})");
        return block;
    }

    static (bool Ok, string Message) Show(object pipeline, string text)
    {
        var answer = Call(pipeline, "Show", text)!;
        return ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!);
    }

    // The block a PartRef holds inline (Visual, Comfort, Placement); null when the field is null.
    static object? Inline(object block, string field)
    {
        var part = Member(block, field);
        return part is null ? null : Member(part, "Inline");
    }

    static object VisualOf(object block)
    {
        var visual = Inline(block, "Visual");
        if (visual is null) Missing("a VisualBlock inline in the block's Visual");
        return visual;
    }

    static object Record(object pipeline, string modId, string name)
    {
        var found = ((IEnumerable)Member(pipeline, "All")!).Cast<object>()
            .FirstOrDefault(r => (string)Member(r, "ModId")! == modId && (string)Member(r, "Name")! == name);
        if (found is null) Missing($"an ItemRecord for {modId}:{name}");
        return found;
    }

    static void Refused(object pipeline, object spec, string field, FakeKiln kiln)
    {
        var (beds, props) = (kiln.Beds.Count, kiln.Props.Count);
        var (ok, message) = Register(pipeline, "living-test", spec);
        Assert.False(ok, $"should be refused for {field}: {message}");
        Assert.Contains(" refused: ", message);
        Assert.Contains(field, message);
        Assert.Equal((beds, props), (kiln.Beds.Count, kiln.Props.Count)); // Kiln was never asked
    }

    // The text an ItemRef or StationRef field holds (its Value).
    static string? ValueOf(object holder, string field)
    {
        var reference = Member(holder, field);
        if (reference is null) Missing($"{holder.GetType().Name}.{field} set");
        return (string?)Member(reference, "Value");
    }

    static double Number(object? value) => Convert.ToDouble(value, CultureInfo.InvariantCulture);

    // C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md, found from the mod folder up (a worktree sits one level deeper).
    static string KilnCommands()
    {
        for (var dir = new DirectoryInfo(ModFolder()); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "_toolchain", "KILN-COMMANDS.md");
            if (File.Exists(path)) return File.ReadAllText(path);
        }
        Missing("_toolchain/KILN-COMMANDS.md above the mod folder");
        return "";
    }

    // ---- Tests

    [Fact]
    public void BedKeepsSpawnAndNightWhenLeftOut()
    {
        // A 1.1 bed, as the proof mod's proof-bed is written: both on, nothing else set (Q1).
        var old = ToBlock(Bed("camp-bed"));
        Assert.Equal("BedBlock", old.GetType().Name);
        Assert.Equal(true, Member(old, "SpawnPoint"));
        Assert.Equal(true, Member(old, "SkipsNight"));
        Assert.Equal("Camp Bed", Member(old, "Name"));
        var visual = VisualOf(old);
        Assert.Equal(Cot, ValueOf(visual, "Like"));
        Assert.Null(Member(visual, "Model"));
        Assert.Null(Member(visual, "Icon"));
        Assert.Null(Member(old, "Comfort"));
        Assert.Null(Member(old, "Lies"));
        Assert.Null(Member(old, "Recipe"));
        Assert.Null(Member(old, "Placement"));

        // Each one on its own.
        var noNight = ToBlock(Bed("bedroll", more: ("SkipsNight", false)));
        Assert.Equal((true, false), ((bool)Member(noNight, "SpawnPoint")!, (bool)Member(noNight, "SkipsNight")!));
        var noSpawn = ToBlock(Bed("cot", more: ("SpawnPoint", false)));
        Assert.Equal((false, true), ((bool)Member(noSpawn, "SpawnPoint")!, (bool)Member(noSpawn, "SkipsNight")!));
        var both = ToBlock(Bed("cot", more: [("SpawnPoint", true), ("SkipsNight", true)]));
        Assert.Equal((true, true), ((bool)Member(both, "SpawnPoint")!, (bool)Member(both, "SkipsNight")!));
    }

    [Fact]
    public void ComfortGoesToKilnAsGiven()
    {
        var bed = ToBlock(Bed("bedroll", more: ("Comfort", Comfort("bed", 3))));
        var comfort = Inline(bed, "Comfort");
        if (comfort is null) Missing("a ComfortBlock inline in the bed's Comfort");
        Assert.Equal("Bed", Member(comfort, "Category")!.ToString());
        Assert.Equal(3, Member(comfort, "Amount"));
        Assert.Equal(5.0, Number(Member(comfort, "Range")), 3); // default range 5 m
        Assert.Equal(1, Member(comfort, "Warmth")); // default warmth 1

        var fire = ToBlock(Prop("camp-fire", Bonfire, "Campfire", ("Comfort", Comfort("hearth", 4, 8, 3))));
        Assert.Equal("PropBlock", fire.GetType().Name);
        var hearth = Inline(fire, "Comfort");
        if (hearth is null) Missing("a ComfortBlock inline in the prop's Comfort");
        Assert.Equal(("Hearth", 4, 8.0, 3),
            (Member(hearth, "Category")!.ToString(), (int)Member(hearth, "Amount")!, Number(Member(hearth, "Range")), (int)Member(hearth, "Warmth")!));

        // Every one of Kiln's 17 categories by name, in any case; the bounds themselves are taken.
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        foreach (var (category, i) in Categories.Select((c, i) => (c, i)))
        {
            var name = $"prop-{i:00}";
            var spec = Prop(name, more: ("Comfort", Comfort(i % 2 == 0 ? category : category.ToUpperInvariant(), i % 11, 1 + i, i % 11)));
            var (ok, message) = Register(pipeline, "living-test", spec);
            Assert.True(ok, message);
            var made = Inline(ToBlock(spec), "Comfort");
            if (made is null) Missing($"a ComfortBlock for category {category}");
            Assert.Equal(category, Member(made, "Category")?.ToString()?.ToLowerInvariant());
        }
        Assert.True(Register(pipeline, "living-test", Prop("prop-top", more: ("Comfort", Comfort("flame", 10, 30, 10)))).Ok);
        Assert.True(Register(pipeline, "living-test", Prop("prop-low", more: ("Comfort", Comfort("flame", 0, 1, 0)))).Ok);
        Assert.Equal(Categories.Length + 2, kiln.Props.Count);
    }

    [Fact]
    public void ComfortOutOfBoundsIsRefusedByField()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        var bad = new (object Comfort, string Field)[]
        {
            (Comfort("bed", -1), "Comfort.Amount"),
            (Comfort("bed", 11), "Comfort.Amount"),
            (Comfort("bed", 3, range: 0.5), "Comfort.Range"),
            (Comfort("bed", 3, range: 31), "Comfort.Range"),
            (Comfort("bed", 3, warmth: -1), "Comfort.Warmth"),
            (Comfort("bed", 3, warmth: 11), "Comfort.Warmth"),
            (Comfort("sofa", 3), "Comfort.Category"),
            (Comfort("", 3), "Comfort.Category"),
        };
        foreach (var (comfort, field) in bad)
        {
            Refused(pipeline, Bed("bedroll", more: ("Comfort", comfort)), field, kiln);
            Refused(pipeline, Prop("camp-tent", more: ("Comfort", comfort)), field, kiln);
        }
        Assert.Empty(kiln.Beds);
        Assert.Empty(kiln.Props);

        // Null keeps the look's own comfort: no Comfort on the block.
        Assert.True(Register(pipeline, "living-test", Bed("bedroll", more: ("Comfort", null))).Ok);
        Assert.Null(Member(ToBlock(Bed("bedroll")), "Comfort"));
    }

    [Fact]
    public void PropRegistersAsKindProp()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);

        var (ok, message) = Register(pipeline, "living-lethargy", Prop("camp-tent", more: ("Description", "Somewhere dry to sleep.")));
        Assert.True(ok, message);
        Assert.Equal("items: living-lethargy:camp-tent registered 0xb0b00001", message);
        Assert.Single(kiln.Props);
        Assert.Equal("living-lethargy", kiln.Props[0].ModId);
        Assert.Equal("Camp Tent", Member(kiln.Props[0].Prop, "DisplayName"));
        var record = Record(pipeline, "living-lethargy", "camp-tent");
        Assert.Equal(("prop", "registered", 0xb0b00001u, Guid.Empty),
            ((string)Member(record, "Kind")!, (string)Member(record, "State")!, (uint)Member(record, "Id")!, (Guid)Member(record, "Guid")!));

        // What Kiln gets: a PropBlock with the item's name, text and the look.
        var block = ToBlock(Prop("camp-tent", more: ("Description", "Somewhere dry to sleep.")));
        Assert.Equal("PropBlock", block.GetType().Name);
        Assert.Equal(("Camp Tent", "Somewhere dry to sleep."), ((string)Member(block, "Name")!, (string?)Member(block, "Description")));
        Assert.Equal(Banner, ValueOf(VisualOf(block), "Like"));

        // A bed has a description now too.
        Assert.Equal("Rolled up tight.", Member(ToBlock(Bed("camp-bed", more: ("Description", "Rolled up tight."))), "Description"));

        // Same rules as a bed's name, look and shown name; a block name is one bed or one prop.
        foreach (var bad in new[] { Prop(""), Prop("Camp Tent"), Prop("ab"), Prop("tent", looksLike: ""), Prop("tent", shown: " ") })
            Assert.False(Register(pipeline, "living-lethargy", bad).Ok);
        Assert.True(Register(pipeline, "living-lethargy", Bed("camp-bed")).Ok);
        var clash = Register(pipeline, "living-lethargy", Prop("camp-bed"));
        Assert.False(clash.Ok, clash.Message);
        Assert.Contains("camp-bed", clash.Message);

        var again = Register(pipeline, "living-lethargy", Prop("camp-tent", more: ("Description", "Somewhere dry to sleep.")));
        Assert.True(again.Ok, again.Message);
        Assert.Contains("already registered", again.Message);
        Assert.Single(kiln.Props);
    }

    [Fact]
    public void PropsCountListAndGive()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Register(pipeline, "living-test", Spec(ItemSpecType, ("Guid", Guid.Parse("0f4c2a91-55e3-4b7a-9d1c-7e8f9a0b1c2d")),
            ("Name", "LivingTest_Rope"), ("LooksLike", Twigs), ("DisplayName", "Rope"), ("Description", "Rope.")));
        Register(pipeline, "living-lethargy", Bed("camp-bed"));
        Register(pipeline, "living-lethargy", Prop("camp-tent"));
        Register(pipeline, "living-lethargy", Prop("Bad Name"));

        Assert.Equal("Items: 3 from 2 mods", Member(pipeline, "Summary"));
        var lines = Lines((string)Call(pipeline, "List")!);
        Assert.Contains("living-lethargy:camp-tent prop 0xb0b00001 registered", lines);
        Assert.Contains("living-lethargy:camp-bed bed 0xbed00001 registered", lines);
        Assert.Contains(lines, l => l.StartsWith("living-lethargy:Bad Name prop refused: ", StringComparison.Ordinal));

        var give = Call(pipeline, "ParseGive", "living-lethargy:camp-tent 2")!;
        Assert.True((bool)Member(give, "Item1")!, (string)Member(give, "Item2")!);
        Assert.Equal((0xb0b00001u, "camp-tent", 2), ((uint)Member(give, "Item3")!, (string)Member(give, "Item4")!, (int)Member(give, "Item5")!));
    }

    [Fact]
    public void BlockRecipeGoesWithTheBlock()
    {
        var bed = ToBlock(Bed("bedroll", more: ("Recipe", BlockRecipe())));
        var recipe = Member(bed, "Recipe");
        if (recipe is null) Missing("a RecipeBlock in the bed's Recipe");
        Assert.Equal("hand", ValueOf(recipe, "Station"));
        var needs = ((IEnumerable)Member(recipe, "Needs")!).Cast<object>()
            .Select(kv => ((string)Member(Member(kv, "Key")!, "Value")!, (int)Member(kv, "Value")!)).ToList();
        Assert.Equal(new List<(string, int)> { (Twigs, 1) }, needs);

        var bench = ToBlock(Prop("camp-fire", Bonfire, "Campfire",
            ("Recipe", BlockRecipe("0x6b8247d6", [(Twigs, 3), ("Material_T1_Wood", 2)]))));
        var benchRecipe = Member(bench, "Recipe");
        if (benchRecipe is null) Missing("a RecipeBlock in the prop's Recipe");
        Assert.Equal("0x6b8247d6", ValueOf(benchRecipe, "Station"));
        Assert.Equal(2, ((IEnumerable)Member(benchRecipe, "Needs")!).Cast<object>().Count());

        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Assert.True(Register(pipeline, "living-test", Bed("bedroll", more: ("Recipe", BlockRecipe()))).Ok);
        var tooMany = Enumerable.Range(0, 33).Select(i => ($"Material_{i}", 1)).ToList();
        var bad = new (object Recipe, string Field)[]
        {
            (BlockRecipe("bench"), "Recipe.Station"),
            (BlockRecipe("0x12"), "Recipe.Station"),
            (BlockRecipe(""), "Recipe.Station"),
            (BlockRecipe(inputs: []), "Recipe.Inputs"),
            (BlockRecipe(inputs: tooMany), "Recipe.Inputs"),
            (BlockRecipe(inputs: [(Twigs, 0)]), "Recipe.Inputs"),
            (BlockRecipe(inputs: [(Twigs, 65536)]), "Recipe.Inputs"),
            (BlockRecipe(inputs: [(" ", 1)]), "Recipe.Inputs"),
        };
        foreach (var (recipeSpec, field) in bad)
        {
            Refused(pipeline, Prop("camp-fire", more: ("Recipe", recipeSpec)), field, kiln);
            Refused(pipeline, Bed("camp-cot", more: ("Recipe", recipeSpec)), field, kiln);
        }
        Assert.Single(kiln.Beds);
    }

    [Fact]
    public void ModelPathMustBeGltfInTheModsFolder()
    {
        var block = ToBlock(Bedroll());
        var visual = VisualOf(block);
        Assert.Equal("models/proof-bedroll.glb", Member(visual, "Model"));
        Assert.Equal(Mattress, ValueOf(visual, "Like")); // the starter, and what shows until it's cooked

        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Assert.True(Register(pipeline, "living-test", Bedroll()).Ok);
        Assert.True(Register(pipeline, "living-test", Prop("camp-tent", more: [("Model", "models/camp/tent.gltf"), ("Icon", "icons/tent.png")])).Ok);
        Assert.Equal("models/camp/tent.gltf", Member(VisualOf(ToBlock(Prop("camp-tent", more: [("Model", "models/camp/tent.gltf"), ("Icon", "icons/tent.png")]))), "Model"));

        foreach (var path in new[] { "models/tent.fbx", "models/tent", "", " ", "C:/mods/tent.glb", "/models/tent.glb", "../tent.glb",
                     "models/../../tent.glb", "models\\..\\..\\tent.glb", "item:Material_T1_Twigs" })
            Refused(pipeline, Prop("camp-tent2", more: [("Model", path), ("Icon", "icons/tent.png")]), "Model", kiln);
        Refused(pipeline, Bedroll(("Name", "proof-roll2"), ("LooksLike", "")), "LooksLike", kiln); // still needs its starter
        Assert.Single(kiln.Beds);
        Assert.Single(kiln.Props);
    }

    [Fact]
    public void IconRequiredWithModel()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Refused(pipeline, Bedroll(("Icon", null)), "Icon", kiln);
        Refused(pipeline, Prop("camp-tent", more: ("Model", "models/tent.glb")), "Icon", kiln);

        Assert.Equal("icons/proof-bedroll.png", Member(VisualOf(ToBlock(Bedroll())), "Icon"));
        Assert.True(Register(pipeline, "living-test", Bedroll()).Ok);
        Assert.True(Register(pipeline, "living-test", Bedroll(("Name", "proof-roll2"), ("Icon", "item:Material_T1_Twigs"))).Ok);
        Assert.True(Register(pipeline, "living-test", Prop("camp-sign", more: ("Icon", "icons/sign.png"))).Ok); // a picture without a model
        Assert.Equal("icons/sign.png", Member(VisualOf(ToBlock(Prop("camp-sign", more: ("Icon", "icons/sign.png")))), "Icon"));

        foreach (var icon in new[] { "icons/tent.jpg", "../tent.png", "C:/icons/tent.png", "item:", " " })
            Refused(pipeline, Prop("camp-tent", more: ("Icon", icon)), "Icon", kiln);
        Assert.Equal(2, kiln.Beds.Count);
        Assert.Single(kiln.Props);
    }

    [Fact]
    public void LiesGoesToKilnAndIsNeededWithModel()
    {
        var lies = Member(ToBlock(Bedroll()), "Lies");
        if (lies is null) Missing("a SpotBlock in the bed's Lies");
        var at = Member(lies, "At")!;
        Assert.Equal((0.0, 0.1, 0.0), (Math.Round(Number(Member(at, "X")), 3), Math.Round(Number(Member(at, "Y")), 3), Math.Round(Number(Member(at, "Z")), 3)));
        Assert.Equal(90.0, Number(Member(lies, "Facing")), 3);

        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Refused(pipeline, Bedroll(("Lies", null)), "Lies", kiln); // our own model keeps the starter's spot
        Assert.True(Register(pipeline, "living-test", Bed("camp-cot", more: ("Lies", Spot(0, 0.45, 0, 0)))).Ok); // a look's bed may move it too
        Assert.True(Register(pipeline, "living-test", Bedroll(("Lies", Spot(4, -4, 4, 360)))).Ok);
        Assert.True(Register(pipeline, "living-test", Bedroll(("Name", "proof-roll2"), ("Lies", Spot(-4, 4, -4, 0)))).Ok);

        foreach (var (spot, field) in new[]
                 {
                     (Spot(4.5, 0, 0, 0), "Lies.X"), (Spot(-4.5, 0, 0, 0), "Lies.X"), (Spot(0, 4.5, 0, 0), "Lies.Y"),
                     (Spot(0, -4.5, 0, 0), "Lies.Y"), (Spot(0, 0, 5, 0), "Lies.Z"), (Spot(0, 0, 0, -1), "Lies.Facing"),
                     (Spot(0, 0, 0, 361), "Lies.Facing"),
                 })
            Refused(pipeline, Bedroll(("Name", "proof-roll3"), ("Lies", spot)), field, kiln);
        Assert.Equal(3, kiln.Beds.Count);
    }

    [Fact]
    public void OutsideBaseSetsPlacement()
    {
        foreach (var make in new Func<(string, object?)[], object>[] { more => Bed("bedroll", more: more), more => Prop("camp-fire", more: more) })
        {
            var anywhere = Inline(ToBlock(make([("OutsideBase", true)])), "Placement");
            if (anywhere is null) Missing("a PlacementBlock inline in the block's Placement when OutsideBase is set");
            Assert.Equal(false, Member(anywhere, "InBase"));

            var home = Inline(ToBlock(make([("OutsideBase", false)])), "Placement");
            if (home is null) Missing("a PlacementBlock inline in the block's Placement when OutsideBase is set");
            Assert.Equal(true, Member(home, "InBase"));

            Assert.Null(Member(ToBlock(make([("OutsideBase", null)])), "Placement")); // the look's own rule
        }
    }

    [Fact]
    public void ShowNamesEveryFieldHandedToKiln()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Register(pipeline, "legends-items-proof", Bed("proof-bed", Cot, "Proof Bed"));
        Register(pipeline, "legends-items-proof", Bedroll(("SkipsNight", false), ("Comfort", Comfort("bed", 3)),
            ("Recipe", BlockRecipe()), ("OutsideBase", true)));
        Register(pipeline, "legends-items-proof", Prop("proof-campfire", Bonfire, "Proof Campfire",
            ("Comfort", Comfort("hearth", 4, 8, 3)), ("Recipe", BlockRecipe(inputs: [(Twigs, 3), ("Material_T1_Wood", 2)])), ("OutsideBase", true)));
        Register(pipeline, "legends-items-proof", Spec(ItemSpecType, ("Guid", Guid.Parse("5944a187-2395-4c90-a92b-0b2e7f4c119a")),
            ("Name", "LegendsProof_SpoiledThing"), ("LooksLike", Twigs), ("DisplayName", "Proof Spoiled Thing"), ("Description", "Test.")));

        var bed = Show(pipeline, "legends-items-proof:proof-bed");
        Assert.True(bed.Ok, bed.Message);
        Assert.Equal("items: legends-items-proof:proof-bed bed 0xbed00001 registered; looks like Prop_Decoration_Comfort1_T0_Bed_Cot; "
                     + "spawn yes; skips night yes; comfort look; model look; icon look; lies look; recipe none; outside base look", bed.Message);

        var roll = Show(pipeline, "legends-items-proof:proof-bedroll");
        Assert.True(roll.Ok, roll.Message);
        Assert.Equal("items: legends-items-proof:proof-bedroll bed 0xbed00002 registered; looks like Prop_Decoration_Comfort1_T0_Bed_CrudeMatress; "
                     + "spawn yes; skips night no; comfort bed 3 range 5 warmth 1; model models/proof-bedroll.glb; icon icons/proof-bedroll.png; "
                     + "lies 0,0.1,0 facing 90; recipe hand 1 Material_T1_Twigs; outside base yes", roll.Message);

        var fire = Show(pipeline, "legends-items-proof:proof-campfire");
        Assert.True(fire.Ok, fire.Message);
        Assert.Equal("items: legends-items-proof:proof-campfire prop 0xb0b00001 registered; looks like Prop_Decoration_Comfort2_T1_Hearth_Bonfire; "
                     + "comfort hearth 4 range 8 warmth 3; model look; icon look; recipe hand 3 Material_T1_Twigs, 2 Material_T1_Wood; outside base yes",
            fire.Message);

        foreach (var bad in new[] { "", "legends-items-proof:nothing", "legends-items-proof:LegendsProof_SpoiledThing", "proof-bed" })
        {
            var refused = Show(pipeline, bad);
            Assert.False(refused.Ok, $"'{bad}' should be refused: {refused.Message}");
            Assert.False(string.IsNullOrWhiteSpace(refused.Message));
        }
    }

    [Fact]
    public void ContractIs14WithProps()
    {
        Assert.Equal("1.5", StaticValue(typeof(Legends), "Contract"));
        foreach (var old in new[] { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5" }) Assert.True(Legends.Supports(old, "living-old"));
        Assert.False(Legends.Supports("1.6", "living-future"));
        Assert.False(Legends.Supports("2.0", "living-later"));
        Assert.StartsWith("1.3.0", VersionOfCore());

        Assert.True(Legends.Has("items"));
        Assert.True(Legends.Has("props"));
        Assert.False(Legends.Has("stations"));
        Assert.False(Legends.Has(""));
        Assert.Equal("1.3.0", StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Version"));
    }

    [Fact]
    public void BedAndPropCommandsAreThere()
    {
        var show = CommandNamed("legends items show");
        if (show is null) Missing("command \"legends items show\"");
        Assert.NotEqual("Admin", PermissionOf(show));
        Assert.Contains("<mod>:<name>", DescriptionOf(show));

        var comfort = CommandNamed("legends test comfort");
        if (comfort is null) Missing("command \"legends test comfort\"");
        Assert.Equal("Admin", PermissionOf(comfort));
        Assert.Contains("[player name]", DescriptionOf(comfort));

        var all = string.Join("\n", CoreSources().Select(f => f.Text));
        Assert.Contains("; props: ", all); // the legends contract answer
        Assert.Contains("comfort: ", all); // the test comfort line
        Assert.Contains(".Snapshot()", all); // read as the game holds it, not worked out by core
    }

    [Fact]
    public void ApiSurfaceListsPropTypes()
    {
        var surface = ReadModFile("integration", "api-surface.json");
        Assert.Contains("\"contract\": \"1.5\"", surface);
        foreach (var type in new[] { "PropSpec", "ComfortSpec", "SpotSpec", "BlockRecipeSpec", "BedSpec" })
            Assert.Contains($"\"LivingLegends.Api.{type}\"", surface);
        Assert.Contains("ToBlock(", surface);
        Assert.Contains("Show(", surface);
    }

    [Fact]
    public void DocsDescribeProps()
    {
        var contract = ReadModFile("integration", "CONTRACT.md");
        Assert.StartsWith("# Living Legends integration contract 1.5", contract);
        foreach (var text in new[] { "new PropSpec", "ComfortSpec", "Legends.Has(\"props\")", ">=1.2.0", "assets/cook.json" })
            Assert.Contains(text, contract);
        // The three things a player can lose or can't hold back, said plainly (Q4, Q9).
        Assert.Contains("listed whenever", contract);
        Assert.Contains("outside a base", contract);
        Assert.Contains("turned off", contract);

        var template = ReadModFile("integration", "module-template.md");
        Assert.Contains("Legends.Supports(\"1.4\", Id)", template);
        Assert.Contains("Legends.Has(\"props\")", template);
        Assert.Contains("new PropSpec", template);

        var commands = KilnCommands();
        Assert.Contains("legends items show", commands);
        Assert.Contains("legends test comfort", commands);
        Assert.Contains("contract: 1.5; items: yes; props: yes", commands);
    }

    [Fact]
    public void ValidatorWantsCore120ForContract14()
    {
        var manifest = GoodManifest();
        manifest["contract"] = "1.4";

        var old = SampleMod((JsonObject)manifest.DeepClone()); // depends on living-legends >=1.0.2
        var (code, output) = RunTool("validate", old);
        Assert.Equal(1, code);
        Assert.Contains(Lines(output), l => l.StartsWith("LivingTest.csproj: dependencies: expected living-legends at >=1.2.0", StringComparison.Ordinal));

        var onCore11 = SampleMod((JsonObject)manifest.DeepClone());
        var project11 = Path.Combine(onCore11, "LivingTest.csproj");
        File.WriteAllText(project11, File.ReadAllText(project11).Replace(">=1.0.2", ">=1.1.0"));
        Assert.Equal(1, RunTool("validate", onCore11).Code); // 1.1.0 keeps only 1.3

        var current = SampleMod((JsonObject)manifest.DeepClone());
        var project = Path.Combine(current, "LivingTest.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace(">=1.0.2", ">=1.2.0"));
        var good = RunTool("validate", current);
        Assert.True(good.Code == 0, good.Output);
    }

    [Fact]
    public void ProofModHasBedrollTentAndCampfire()
    {
        var folder = Path.Combine(ModFolder(), "proof", "LegendsItemsProof");
        if (!Directory.Exists(folder)) Missing("proof/LegendsItemsProof (the test-only mod legends-items-proof)");
        var project = Directory.GetFiles(folder, "*.csproj").FirstOrDefault();
        if (project is null) Missing("a .csproj in proof/LegendsItemsProof");
        var projectText = File.ReadAllText(project);
        Assert.Matches(new Regex("<Version>0\\.2\\.0-test\\.[0-9]+</Version>"), projectText); // each proof build moves on (core-1.2-fix)
        Assert.Matches(new Regex("Include=\"living-legends\" Version=\"(&gt;|>)=1\\.3\\.0"), projectText);
        Assert.Contains("models", projectText); // the models folder ships with the mod

        foreach (var file in new[] { "models/proof-bedroll.glb", "icons/proof-bedroll.png", "icons/proof-spoiled.png" })
            Assert.True(File.Exists(Path.Combine(folder, file)), $"missing: proof/LegendsItemsProof/{file}");
        var cook = Path.Combine(folder, "assets", "cook.json");
        Assert.True(File.Exists(cook), "missing: proof/LegendsItemsProof/assets/cook.json (the bedroll's model step)");
        var cookText = File.ReadAllText(cook);
        Assert.Contains("\"model\"", cookText);
        Assert.Contains("models/proof-bedroll.glb", cookText);

        var code = string.Join("\n", Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).Select(File.ReadAllText));
        foreach (var text in new[]
                 {
                     "Legends.Supports(\"1.4\", Id)", "Legends.Has(\"props\")", "new PropSpec", "new ComfortSpec", "new SpotSpec",
                     "new BlockRecipeSpec", "\"proof-bedroll\"", "\"proof-tent\"", "\"proof-campfire\"", "\"proof-bed\"",
                     "\"models/proof-bedroll.glb\"", "\"icons/proof-bedroll.png\"", "SkipsNight = false", "OutsideBase = true",
                 })
            Assert.Contains(text, code);
        Assert.DoesNotContain("f209a9b3", code); // never one of Larder's GUIDs
    }
}

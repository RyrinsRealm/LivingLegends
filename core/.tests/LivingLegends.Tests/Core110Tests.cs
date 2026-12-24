using System.Reflection;
using System.Text.Json.Nodes;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.1.0, the shared item pipeline (spec: .modkit/specs/core-1.1-items/SPEC.md,
// rule 18 has the shape). The new types don't exist until the build adds them, so they are reached by name and a
// missing one reads "missing: <what>":
//   ItemSpec, RecipeSpec, BedSpec   descriptions a mod hands core, init setters
//   ItemRecord                      ModId, Kind, Name, Guid, State, Id, Problem
//   ItemPipeline                    (sendItem, sendRecipe, sendBed); Register x3, ToKiln x2, SendRecipes, All, Summary,
//                                   List(), ParseGive(text)
//   Legends.Items                   the one pipeline; Contract "1.3"; Has("items")
public class Core110Tests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static Type PipelineType => TypeNamed("LivingLegends.Api.ItemPipeline");
    static Type ItemSpecType => TypeNamed("LivingLegends.Api.ItemSpec");
    static Type RecipeSpecType => TypeNamed("LivingLegends.Api.RecipeSpec");
    static Type BedSpecType => TypeNamed("LivingLegends.Api.BedSpec");

    // A description with its init setters filled in, by property name.
    static object Spec(Type type, params (string Name, object? Value)[] values)
    {
        var spec = Make(type);
        foreach (var (name, value) in values)
        {
            var property = type.GetProperty(name, Any);
            if (property?.SetMethod is null) Missing($"{type.Name}.{name} with a setter");
            property.SetValue(spec, value);
        }
        return spec;
    }

    static object Item(string name, Guid guid, string looksLike = "Material_T1_Twigs", string shown = "Rope", string? icon = null) =>
        Spec(ItemSpecType, ("Guid", guid), ("Name", name), ("LooksLike", looksLike), ("DisplayName", shown),
            ("Description", "A coil of rope."), ("Icon", icon));

    static object Recipe(string name, Guid guid, string station = "hand", string? switchName = null,
        List<(string Item, int Count)>? inputs = null, List<(string Item, int Count)>? outputs = null) =>
        Spec(RecipeSpecType, ("Guid", guid), ("Name", name), ("Station", station),
            ("Inputs", (IReadOnlyList<(string Item, int Count)>)(inputs ?? [("Material_T1_Twigs", 2)])),
            ("Outputs", (IReadOnlyList<(string Item, int Count)>)(outputs ?? [("LivingTest_Rope", 1)])),
            ("Switch", switchName));

    static object Bed(string name, string looksLike = "Prop_Decoration_Comfort1_T0_Bed_Cot", string shown = "Camp Bed") =>
        Spec(BedSpecType, ("Name", name), ("LooksLike", looksLike), ("DisplayName", shown));

    // What the pipeline handed Kiln, and how to answer it.
    sealed class FakeKiln
    {
        public readonly List<ItemDefinition> Items = [];
        public readonly List<RecipeDefinition> Recipes = [];
        public readonly List<(string ModId, object Bed)> Beds = [];
        public Exception? Refuse;

        public uint SendItem(ItemDefinition item)
        {
            if (Refuse is { } e) throw e;
            Items.Add(item);
            return Fnv(item.Guid);
        }

        public uint SendRecipe(RecipeDefinition recipe)
        {
            Recipes.Add(recipe);
            return Fnv(recipe.Guid);
        }
    }

    static Func<string, T, uint> BedSender<T>(FakeKiln kiln) => (modId, bed) =>
    {
        kiln.Beds.Add((modId, bed!));
        return 0xbed00000u + (uint)kiln.Beds.Count;
    };

    static object Pipeline(FakeKiln kiln)
    {
        var bedSink = typeof(Func<,,>).MakeGenericType(typeof(string), BedSpecType, typeof(uint));
        var ctor = PipelineType.GetConstructor(Any, null,
            [typeof(Func<ItemDefinition, uint>), typeof(Func<RecipeDefinition, uint>), bedSink], null);
        if (ctor is null)
            Missing("ItemPipeline(Func<ItemDefinition, uint> sendItem, Func<RecipeDefinition, uint> sendRecipe, Func<string, BedSpec, uint> sendBed)");
        var bed = typeof(Core110Tests).GetMethod(nameof(BedSender), Any)!.MakeGenericMethod(BedSpecType).Invoke(null, [kiln])!;
        return ctor.Invoke([(Func<ItemDefinition, uint>)kiln.SendItem, (Func<RecipeDefinition, uint>)kiln.SendRecipe, bed]);
    }

    static (bool Ok, string Message) Register(object pipeline, string modId, object spec)
    {
        var register = PipelineType.GetMethod("Register", Any, null, [typeof(string), spec.GetType()], null);
        if (register is null) Missing($"ItemPipeline.Register(string modId, {spec.GetType().Name})");
        var answer = register.Invoke(pipeline, [modId, spec])!;
        return ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!);
    }

    static object ToKiln(object spec)
    {
        var toKiln = PipelineType.GetMethod("ToKiln", BindingFlags.Public | BindingFlags.Static, null, [spec.GetType()], null);
        if (toKiln is null) Missing($"static ItemPipeline.ToKiln({spec.GetType().Name})");
        return toKiln.Invoke(null, [spec])!;
    }

    static List<object> Records(object pipeline) =>
        ((System.Collections.IEnumerable)Member(pipeline, "All")!).Cast<object>().ToList();

    static object RecordOf(object pipeline, string modId, string name)
    {
        var found = Records(pipeline).FirstOrDefault(r => (string)Member(r, "ModId")! == modId && (string)Member(r, "Name")! == name);
        if (found is null) Missing($"an ItemRecord for {modId}:{name}");
        return found;
    }

    // The game's ItemId / RecipeId rule, written out here so the test doesn't take Kiln's word for it: FNV-1a-32 over
    // the GUID's 16 bytes in .NET's memory order.
    static uint Fnv(Guid guid)
    {
        var hash = 2166136261u;
        foreach (var b in guid.ToByteArray()) hash = (hash ^ b) * 16777619u;
        return hash;
    }

    static readonly Guid Rope = Guid.Parse("3a7c1e52-0b44-4c1f-9d6e-1f2a3b4c5d60");
    static readonly Guid Oil = Guid.Parse("b81d0f6e-6a2c-4e7d-8f10-2c3d4e5f6a71");
    static readonly Guid RopeRecipe = Guid.Parse("c92e1a7f-7b3d-4f8e-9a21-3d4e5f6a7b82");

    // ---- Tests

    [Fact]
    public void ItemSpecGoesToKilnUnchanged()
    {
        var spec = Item("LivingTest_Rope", Rope, icon: "icons/rope.png");
        var definition = Assert.IsType<ItemDefinition>(ToKiln(spec));
        Assert.Equal(Rope, definition.Guid);
        Assert.Equal("LivingTest_Rope", definition.Name);
        Assert.Equal("Material_T1_Twigs", definition.BaseOn);
        Assert.Equal("Rope", definition.DisplayName);
        Assert.Equal("A coil of rope.", definition.Description);
        Assert.Equal("icons/rope.png", definition.Icon);
        Assert.Null(Assert.IsType<ItemDefinition>(ToKiln(Item("LivingTest_Oil", Oil))).Icon); // no picture: the base's
    }

    [Fact]
    public void RegisterSendsItemAndLogsId()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);

        var (ok, message) = Register(pipeline, "living-test", Item("LivingTest_Rope", Rope));
        Assert.True(ok, message);
        Assert.Equal($"items: living-test:LivingTest_Rope registered 0x{Fnv(Rope):x8}", message);
        Assert.Single(kiln.Items);
        Assert.Equal("LivingTest_Rope", kiln.Items[0].Name);

        var record = RecordOf(pipeline, "living-test", "LivingTest_Rope");
        Assert.Equal("item", Member(record, "Kind"));
        Assert.Equal("registered", Member(record, "State"));
        Assert.Equal(Fnv(Rope), Member(record, "Id"));
        Assert.Equal(Rope, Member(record, "Guid"));
    }

    [Fact]
    public void RegisterRefusesBadItems()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        var bad = new (string ModId, object Spec)[]
        {
            ("living-test", Item("LivingTest_Rope", Guid.Empty)),
            ("", Item("LivingTest_Rope", Rope)),
            ("living-test", Item("", Rope)),
            ("living-test", Item("Rope with spaces", Rope)),
            ("living-test", Item("9Rope", Rope)),
            ("living-test", Item("LivingTest_Rope", Rope, looksLike: " ")),
            ("living-test", Item("LivingTest_Rope", Rope, shown: "")),
        };
        foreach (var (modId, spec) in bad)
        {
            var (ok, message) = Register(pipeline, modId, spec);
            Assert.False(ok, $"should be refused: {message}");
            Assert.Contains(" refused: ", message);
        }
        Assert.Empty(kiln.Items);
    }

    [Fact]
    public void GuidAndNameAreOneItemEach()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Assert.True(Register(pipeline, "living-test", Item("LivingTest_Rope", Rope)).Ok);

        var other = Register(pipeline, "living-other", Item("LivingOther_Rope", Rope)); // another mod, same GUID
        Assert.False(other.Ok);
        Assert.Contains(Rope.ToString(), other.Message);
        Assert.False(Register(pipeline, "living-test", Item("LivingTest_Cord", Rope)).Ok); // same GUID, second name
        Assert.False(Register(pipeline, "living-other", Item("LivingTest_Rope", Oil)).Ok); // name already taken
        Assert.Single(kiln.Items);

        var again = Register(pipeline, "living-test", Item("LivingTest_Rope", Rope)); // the same item handed over again
        Assert.True(again.Ok, again.Message);
        Assert.Contains("already registered", again.Message);
        Assert.Single(kiln.Items);
    }

    [Fact]
    public void KilnRefusalIsRecorded()
    {
        var kiln = new FakeKiln { Refuse = new ArgumentException("a name another definition uses") };
        var pipeline = Pipeline(kiln);

        var (ok, message) = Register(pipeline, "living-test", Item("LivingTest_Rope", Rope));
        Assert.False(ok);
        Assert.Equal("items: living-test:LivingTest_Rope refused: a name another definition uses", message);
        var record = RecordOf(pipeline, "living-test", "LivingTest_Rope");
        Assert.Equal("refused", Member(record, "State"));
        Assert.Equal("a name another definition uses", Member(record, "Problem"));

        kiln.Refuse = new NotSupportedException("new content is not supported on this build");
        Assert.False(Register(pipeline, "living-test", Item("LivingTest_Oil", Oil)).Ok);

        kiln.Refuse = null;
        Assert.True(Register(pipeline, "living-test", Item("LivingTest_Cord", RopeRecipe)).Ok); // still works
    }

    [Fact]
    public void ReleasedGuidKeepsItsKilnId()
    {
        // Larder 1.3's spoiled items, as SpoiledItems.cs released them: their ids are in players' saves.
        var released = new (string Guid, string Name, string Icon)[]
        {
            ("f209a9b3-fbc6-4f63-946b-18f372a81e34", "LivingLarder_SpoiledMeat", "icons/spoiled-meat.png"),
            ("a99caec8-6227-4b7c-b123-5004145b74c9", "LivingLarder_SpoiledDairy", "icons/spoiled-dairy.png"),
            ("1bc85fd6-a4db-4730-a308-ea0becbc48c0", "LivingLarder_SpoiledProduce", "icons/spoiled-produce.png"),
            ("928d2f09-8e5c-4aea-86d4-85dd5319ad5e", "LivingLarder_SpoiledMeal", "icons/spoiled-meal.png"),
        };
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        foreach (var (text, name, icon) in released)
        {
            var guid = Guid.Parse(text);
            var spec = Item(name, guid, shown: name, icon: icon);
            var definition = Assert.IsType<ItemDefinition>(ToKiln(spec));
            Assert.Equal((guid, name, "Material_T1_Twigs", icon), (definition.Guid, definition.Name, definition.BaseOn, definition.Icon));
            Assert.Equal(Fnv(guid), definition.Id); // the id 1.3 saved its stacks under

            var (ok, message) = Register(pipeline, "living-larder", spec);
            Assert.True(ok, message);
            Assert.EndsWith($"0x{Fnv(guid):x8}", message);
            Assert.Equal(Fnv(guid), Member(RecordOf(pipeline, "living-larder", name), "Id"));
        }

        // Nobody else can define them once Larder has.
        Assert.False(Register(pipeline, "living-legends", Item("Legends_SpoiledMeat", Guid.Parse(released[0].Guid))).Ok);
        Assert.Equal(4, kiln.Items.Count);
    }

    [Fact]
    public void RecipeChecksStationsAndCounts()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);

        var definition = Assert.IsType<RecipeDefinition>(ToKiln(Recipe("LivingTest_Rope_Recipe", RopeRecipe, station: "0x6b8247d6")));
        Assert.Equal((RopeRecipe, "LivingTest_Rope_Recipe", "0x6b8247d6"), (definition.Guid, definition.Name, definition.Station));
        Assert.Equal(RecipeUnlock.Always, definition.Unlock);

        Assert.True(Register(pipeline, "living-test", Recipe("LivingTest_Rope_Recipe", RopeRecipe)).Ok);
        Assert.True(Register(pipeline, "living-test", Recipe("LivingTest_Rope_Bench", Oil, station: "0x6b8247d6")).Ok);

        var tooMany = Enumerable.Range(0, 33).Select(i => ($"Material_{i}", 1)).ToList();
        var bad = new[]
        {
            Recipe("LivingTest_Bad1", Guid.NewGuid(), station: "bench"),
            Recipe("LivingTest_Bad2", Guid.NewGuid(), station: "0x12"),
            Recipe("LivingTest_Bad3", Guid.NewGuid(), station: ""),
            Recipe("LivingTest_Bad4", Guid.NewGuid(), inputs: []),
            Recipe("LivingTest_Bad5", Guid.NewGuid(), inputs: tooMany),
            Recipe("LivingTest_Bad6", Guid.NewGuid(), inputs: [("Material_T1_Twigs", 0)]),
            Recipe("LivingTest_Bad7", Guid.NewGuid(), inputs: [("Material_T1_Twigs", 65536)]),
            Recipe("LivingTest_Bad8", Guid.NewGuid(), outputs: []),
            Recipe("LivingTest_Bad9", Guid.NewGuid(), outputs: [(" ", 1)]),
            Recipe("LivingTest_BadA", Guid.Empty),
        };
        foreach (var spec in bad)
        {
            var (ok, message) = Register(pipeline, "living-test", spec);
            Assert.False(ok, $"should be refused: {message}");
            Assert.Contains(" refused: ", message);
        }
        Assert.Equal(2, kiln.Recipes.Count);
    }

    [Fact]
    public void RecipeWaitsForItsModsSwitch()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        var sendRecipes = Method(PipelineType, "SendRecipes", typeof(Func<string, string, bool>));

        var (ok, message) = Register(pipeline, "living-test", Recipe("LivingTest_Rope_Recipe", RopeRecipe, switchName: "kit"));
        Assert.True(ok, message);
        Assert.Equal("items: living-test:LivingTest_Rope_Recipe waiting: switch living-test:kit is off", message);
        Assert.Equal("waiting", Member(RecordOf(pipeline, "living-test", "LivingTest_Rope_Recipe"), "State"));
        Assert.Empty(kiln.Recipes);

        var on = false;
        Func<string, string, bool> switchOn = (mod, name) => on && mod == "living-test" && name == "kit";
        Assert.Equal(0, sendRecipes.Invoke(pipeline, [switchOn]));
        Assert.Empty(kiln.Recipes);

        on = true;
        Assert.Equal(1, sendRecipes.Invoke(pipeline, [switchOn]));
        Assert.Equal(0, sendRecipes.Invoke(pipeline, [switchOn])); // once each
        Assert.Single(kiln.Recipes);
        Assert.Equal("registered", Member(RecordOf(pipeline, "living-test", "LivingTest_Rope_Recipe"), "State"));

        Assert.True(Register(pipeline, "living-test", Recipe("LivingTest_Oil_Recipe", Oil)).Ok); // no switch: at once
        Assert.Equal(2, kiln.Recipes.Count);
    }

    [Fact]
    public void BedGoesThroughBlocks()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);

        var (ok, message) = Register(pipeline, "living-lethargy", Bed("camp-bed"));
        Assert.True(ok, message);
        Assert.Equal("items: living-lethargy:camp-bed registered 0xbed00001", message);
        Assert.Single(kiln.Beds);
        Assert.Equal("living-lethargy", kiln.Beds[0].ModId);
        Assert.Equal("Camp Bed", Member(kiln.Beds[0].Bed, "DisplayName"));
        Assert.Equal("bed", Member(RecordOf(pipeline, "living-lethargy", "camp-bed"), "Kind"));

        foreach (var bad in new[] { Bed(""), Bed("Camp Bed"), Bed("tent", looksLike: ""), Bed("tent", shown: " ") })
            Assert.False(Register(pipeline, "living-lethargy", bad).Ok);

        Assert.Contains("already registered", Register(pipeline, "living-lethargy", Bed("camp-bed")).Message);
        Assert.Single(kiln.Beds);
    }

    [Fact]
    public void ItemsListAndSummary()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Register(pipeline, "living-test", Item("LivingTest_Rope", Rope));
        Register(pipeline, "living-test", Recipe("LivingTest_Rope_Recipe", RopeRecipe, switchName: "kit"));
        Register(pipeline, "living-lethargy", Bed("camp-bed"));
        Register(pipeline, "living-lethargy", Item("LivingLethargy_Oil", Oil));
        Register(pipeline, "living-other", Item("LivingOther_Rope", Rope)); // refused: the GUID is living-test's

        Assert.Equal("Items: 3 from 2 mods", Member(pipeline, "Summary"));
        var lines = Lines((string)Call(pipeline, "List")!);
        Assert.Equal("Items: 3 from 2 mods", lines[0]);
        Assert.Contains($"living-test:LivingTest_Rope item 0x{Fnv(Rope):x8} registered", lines);
        Assert.Contains("living-test:LivingTest_Rope_Recipe recipe waiting: switch living-test:kit is off", lines);
        Assert.Contains("living-lethargy:camp-bed bed 0xbed00001 registered", lines);
        Assert.Contains(lines, l => l.StartsWith("living-other:LivingOther_Rope item refused: ", StringComparison.Ordinal));
        Assert.Equal(6, lines.Count);
    }

    [Fact]
    public void GiveParsesModItemsAndGameItems()
    {
        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        Register(pipeline, "living-test", Item("LivingTest_Rope", Rope));
        Register(pipeline, "living-test", Recipe("LivingTest_Rope_Recipe", RopeRecipe));
        Register(pipeline, "living-other", Item("LivingOther_Rope", Rope)); // refused

        (bool Ok, string Message, uint Id, string Name, int Count, string Player) Give(string text)
        {
            var answer = Call(pipeline, "ParseGive", text)!;
            return ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!, (uint)Member(answer, "Item3")!,
                (string)Member(answer, "Item4")!, (int)Member(answer, "Item5")!, (string)Member(answer, "Item6")!);
        }

        var one = Give("living-test:LivingTest_Rope");
        Assert.True(one.Ok, one.Message);
        Assert.Equal((Fnv(Rope), "LivingTest_Rope", 1, ""), (one.Id, one.Name, one.Count, one.Player));

        var five = Give("living-test:LivingTest_Rope 5 Marshall");
        Assert.True(five.Ok, five.Message);
        Assert.Equal((5, "Marshall"), (five.Count, five.Player));

        var twigs = Give("Material_T1_Twigs 4"); // a game item, so a recipe's materials are on hand
        Assert.True(twigs.Ok, twigs.Message);
        Assert.Equal((0u, "Material_T1_Twigs", 4), (twigs.Id, twigs.Name, twigs.Count));

        foreach (var bad in new[] { "", "living-test:Nothing", "living-test:LivingTest_Rope_Recipe", "living-other:LivingOther_Rope",
                     "living-test:LivingTest_Rope 0", "living-test:LivingTest_Rope 1000", "living-test:LivingTest_Rope many" })
        {
            var refused = Give(bad);
            Assert.False(refused.Ok, $"'{bad}' should be refused");
            Assert.False(string.IsNullOrWhiteSpace(refused.Message));
        }
    }

    [Fact]
    public void ItemCommandsAreThere()
    {
        var list = Command("legends items");
        Assert.NotEqual("Admin", PermissionOf(list));
        var give = CommandNamed("legends items give");
        if (give is null) Missing("command \"legends items give\"");
        Assert.Equal("Admin", PermissionOf(give));
        Assert.Contains("<mod>:<name>", DescriptionOf(give));
        var test = CommandNamed("legends test items");
        if (test is null) Missing("command \"legends test items\"");
        Assert.Equal("Admin", PermissionOf(test));
        Assert.Contains("on|off", DescriptionOf(test));

        var all = string.Join("\n", CoreSources().Select(f => f.Text));
        Assert.Contains("\"items-test\"", all); // the stand-in mod's id
        Assert.Contains("\"LegendsTest_Bundle\"", all);
        Assert.Contains("\"LegendsTest_Copy\"", all);
        Assert.Contains("Items.Summary", all); // the page's read-only line
    }

    [Fact]
    public void ContractIs13WithItems()
    {
        Assert.Equal("1.5", StaticValue(typeof(Legends), "Contract"));
        foreach (var old in new[] { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5" }) Assert.True(Legends.Supports(old, "living-old"));
        Assert.False(Legends.Supports("1.6", "living-future"));
        Assert.False(Legends.Supports("2.0", "living-later"));
        Assert.StartsWith("1.3.0", VersionOfCore());

        Assert.True(Legends.Has("items"));
        Assert.False(Legends.Has("loot"));
        Assert.False(Legends.Has(""));

        var items = typeof(Legends).GetProperty("Items", BindingFlags.Public | BindingFlags.Static);
        if (items is null || items.PropertyType != PipelineType) Missing("static ItemPipeline Legends.Items { get; }");
        Assert.NotNull(items.GetValue(null));
        Assert.Equal("1.3.0", StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Version"));
    }

    [Fact]
    public void ApiSurfaceListsItemTypes()
    {
        var surface = ReadModFile("integration", "api-surface.json");
        Assert.Contains("\"contract\": \"1.5\"", surface);
        foreach (var type in new[] { "ItemPipeline", "ItemSpec", "RecipeSpec", "BedSpec", "ItemRecord" })
            Assert.Contains($"\"LivingLegends.Api.{type}\"", surface);
        Assert.Contains("static ItemPipeline Items { get; }", surface);
    }

    [Fact]
    public void DocsDescribeItems()
    {
        var contract = ReadModFile("integration", "CONTRACT.md");
        Assert.StartsWith("# Living Legends integration contract 1.5", contract);
        Assert.Contains("Legends.Items.Register", contract);
        Assert.Contains("Legends.Has(\"items\")", contract);
        Assert.Contains(">=1.1.0", contract);

        var template = ReadModFile("integration", "module-template.md");
        Assert.Contains("Legends.Supports(\"1.4\", Id)", template);
        Assert.Contains("Legends.Has(\"items\")", template);
        Assert.Contains("new ItemSpec", template);

        // From the mod folder up, as Core120Tests.KilnCommands: in a worktree ..\_toolchain isn't there.
        var commands = "";
        for (var dir = new DirectoryInfo(ModFolder()); dir is not null && commands.Length == 0; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "_toolchain", "KILN-COMMANDS.md");
            if (File.Exists(path)) commands = path;
        }
        if (commands.Length == 0) Missing("_toolchain/KILN-COMMANDS.md above the mod folder");
        var text = File.ReadAllText(commands);
        Assert.Contains("legends items give", text);
        Assert.Contains("legends test items", text);
        Assert.Contains("contract: 1.5; items: yes", text);
    }

    [Fact]
    public void ValidatorWantsCore110ForContract13()
    {
        var manifest = GoodManifest();
        manifest["contract"] = "1.3";

        var old = SampleMod((JsonObject)manifest.DeepClone()); // depends on living-legends >=1.0.2
        var (code, output) = RunTool("validate", old);
        Assert.Equal(1, code);
        Assert.Contains(Lines(output), l => l.StartsWith("LivingTest.csproj: dependencies: expected living-legends at >=1.1.0", StringComparison.Ordinal));

        var current = SampleMod((JsonObject)manifest.DeepClone());
        var project = Path.Combine(current, "LivingTest.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace("&gt;=1.0.2", "&gt;=1.1.0").Replace(">=1.0.2", ">=1.1.0"));
        var good = RunTool("validate", current);
        Assert.True(good.Code == 0, good.Output);
    }

    [Fact]
    public void ProofModIsThere()
    {
        var folder = Path.Combine(ModFolder(), "proof", "LegendsItemsProof");
        if (!Directory.Exists(folder)) Missing("proof/LegendsItemsProof (the test-only mod legends-items-proof)");
        var project = Directory.GetFiles(folder, "*.csproj").FirstOrDefault();
        if (project is null) Missing("a .csproj in proof/LegendsItemsProof");
        var projectText = File.ReadAllText(project);
        Assert.Contains("<KilnModId>legends-items-proof</KilnModId>", projectText);
        Assert.Contains("living-legends", projectText);
        Assert.Contains("<KilnClients>mod</KilnClients>", projectText);
        Assert.True(File.Exists(Path.Combine(folder, "icons", "proof-spoiled.png")), "missing: proof/LegendsItemsProof/icons/proof-spoiled.png");

        var code = string.Join("\n", Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).Select(File.ReadAllText));
        Assert.Contains("Legends.Items.Register", code);
        Assert.Contains("\"icons/proof-spoiled.png\"", code);
        Assert.Contains("new BedSpec", code);
        Assert.Contains("\"proof-bed\"", code);
        Assert.DoesNotContain("f209a9b3", code); // never one of Larder's GUIDs
    }
}

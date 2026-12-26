using System.Collections;
using System.Globalization;
using System.Reflection;
using Kiln;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// What the core 1.3.0 tests need (spec: .modkit/specs/core-1.3-parts/SPEC.md, rule 38 has the shape). The new types and
// members are reached by name, so one the build hasn't made yet reads "missing: <what>", never a crash or a compile error.
static class CoreShape130
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    public const string Proof = "legends-items-proof";
    public const string Banner = "Prop_Decoration_Ancients_Banner_Standing_01";
    public const string Bonfire = "Prop_Decoration_Comfort2_T1_Hearth_Bonfire";
    public const string Mattress = "Prop_Decoration_Comfort1_T0_Bed_CrudeMatress";
    public const string Twigs = "Material_T1_Twigs";

    public static Type ApiType(string name) => TypeNamed($"LivingLegends.Api.{name}");
    public static Type PipelineType => ApiType("ItemPipeline");
    public static Type ItemSpecType => ApiType("ItemSpec");
    public static Type PropSpecType => ApiType("PropSpec");
    public static Type BedSpecType => ApiType("BedSpec");

    // A description with its init setters filled in, by property name. A number becomes the property's own number type.
    public static object Spec(Type type, params (string Name, object? Value)[] values)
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

    // A list of the element type, as an IReadOnlyList<T> property wants it.
    public static Array ListOf(Type element, IEnumerable<object> items)
    {
        var all = items.ToList();
        var array = Array.CreateInstance(element, all.Count);
        for (var i = 0; i < all.Count; i++) array.SetValue(all[i], i);
        return array;
    }

    public static object Box(double x, double y, double z, double width, double height, double depth) =>
        Spec(ApiType("BoxSpec"), ("X", x), ("Y", y), ("Z", z), ("Width", width), ("Height", height), ("Depth", depth));

    public static Array Boxes(params object[] boxes) => ListOf(ApiType("BoxSpec"), boxes);

    public static object Item(Guid guid, string name, params (string Name, object? Value)[] more) =>
        Spec(ItemSpecType, [("Guid", guid), ("Name", name), ("LooksLike", Twigs), ("DisplayName", name), ("Description", "Test."), .. more]);

    public static object Prop(string name, string looksLike = Banner, params (string Name, object? Value)[] more) =>
        Spec(PropSpecType, [("Name", name), ("LooksLike", looksLike), ("DisplayName", name), .. more]);

    // A prop with a model and a picture of its own: the only kind that may have colliders or hang at the hip.
    public static object ModelProp(string name, params (string Name, object? Value)[] more) =>
        Prop(name, Banner, [("Model", $"models/{name}.glb"), ("Icon", $"icons/{name}.png"), .. more]);

    public static object Bed(string name) =>
        Spec(BedSpecType, ("Name", name), ("LooksLike", Mattress), ("DisplayName", name));

    // What the pipeline handed Kiln.
    public sealed class FakeKiln
    {
        public readonly List<ItemDefinition> Items = [];
        public readonly List<(string ModId, object Bed)> Beds = [];
        public readonly List<(string ModId, object Prop)> Props = [];
        // Items with a Model of their own (core-1.3-fix rule 2): they go to Kiln as item blocks.
        public readonly List<(string ModId, object Item)> ItemBlocks = [];
        public readonly List<RecipeDefinition> Recipes = [];

        public uint SendItem(ItemDefinition item)
        {
            Items.Add(item);
            return 0x17e00000u + (uint)Items.Count;
        }

        public uint SendRecipe(RecipeDefinition recipe)
        {
            Recipes.Add(recipe);
            return 0x4ec00000u + (uint)Recipes.Count;
        }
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

    static Func<string, T, uint> ItemBlockSender<T>(FakeKiln kiln) => (modId, item) =>
    {
        kiln.ItemBlocks.Add((modId, item!));
        return 0x1b100000u + (uint)kiln.ItemBlocks.Count;
    };

    // With the item-block sender when core has it (core-1.3-fix rule 2), so a model item goes to kiln.ItemBlocks; before
    // the build, the 1.3.0-test.1 pipeline of four senders.
    public static object Pipeline(FakeKiln kiln)
    {
        var bedSink = typeof(Func<,,>).MakeGenericType(typeof(string), BedSpecType, typeof(uint));
        var propSink = typeof(Func<,,>).MakeGenericType(typeof(string), PropSpecType, typeof(uint));
        var itemSink = typeof(Func<,,>).MakeGenericType(typeof(string), ItemSpecType, typeof(uint));
        var bed = typeof(CoreShape130).GetMethod(nameof(BedSender), Any)!.MakeGenericMethod(BedSpecType).Invoke(null, [kiln])!;
        var prop = typeof(CoreShape130).GetMethod(nameof(PropSender), Any)!.MakeGenericMethod(PropSpecType).Invoke(null, [kiln])!;
        var five = PipelineType.GetConstructor(Any, null,
            [typeof(Func<ItemDefinition, uint>), typeof(Func<RecipeDefinition, uint>), bedSink, propSink, itemSink], null);
        if (five is not null)
        {
            var item = typeof(CoreShape130).GetMethod(nameof(ItemBlockSender), Any)!.MakeGenericMethod(ItemSpecType).Invoke(null, [kiln])!;
            return five.Invoke([(Func<ItemDefinition, uint>)kiln.SendItem, (Func<RecipeDefinition, uint>)kiln.SendRecipe, bed, prop, item]);
        }
        var ctor = PipelineType.GetConstructor(Any, null,
            [typeof(Func<ItemDefinition, uint>), typeof(Func<RecipeDefinition, uint>), bedSink, propSink], null);
        if (ctor is null) Missing("ItemPipeline(sendItem, sendRecipe, sendBed, sendProp)");
        return ctor.Invoke([(Func<ItemDefinition, uint>)kiln.SendItem, (Func<RecipeDefinition, uint>)kiln.SendRecipe, bed, prop]);
    }

    // Item-blocks pipeline only: the five-sender constructor of core-1.3-fix rule 2, or "missing".
    public static object BlockPipeline(FakeKiln kiln)
    {
        var itemSink = typeof(Func<,,>).MakeGenericType(typeof(string), ItemSpecType, typeof(uint));
        var bedSink = typeof(Func<,,>).MakeGenericType(typeof(string), BedSpecType, typeof(uint));
        var propSink = typeof(Func<,,>).MakeGenericType(typeof(string), PropSpecType, typeof(uint));
        if (PipelineType.GetConstructor(Any, null,
                [typeof(Func<ItemDefinition, uint>), typeof(Func<RecipeDefinition, uint>), bedSink, propSink, itemSink], null) is null)
            Missing("ItemPipeline(sendItem, sendRecipe, sendBed, sendProp, sendItemBlock)");
        return Pipeline(kiln);
    }

    // (bool Ok, string Message) as two values.
    public static (bool Ok, string Message) Answer(object? answer)
    {
        if (answer is null) Missing("an answer (bool Ok, string Message)");
        return ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!);
    }

    public static (bool Ok, string Message) Register(object pipeline, string modId, object spec)
    {
        var register = PipelineType.GetMethod("Register", Any, null, [typeof(string), spec.GetType()], null);
        if (register is null) Missing($"ItemPipeline.Register(string modId, {spec.GetType().Name})");
        return Answer(register.Invoke(pipeline, [modId, spec]));
    }

    public static object Registered(object pipeline, string modId, object spec)
    {
        var (ok, message) = Register(pipeline, modId, spec);
        if (!ok) Missing($"a registration that should pass: {message}");
        return spec;
    }

    public static object Record(object pipeline, string modId, string name, string kind)
    {
        var found = ((IEnumerable)Member(pipeline, "All")!).Cast<object>().FirstOrDefault(r =>
            (string)Member(r, "ModId")! == modId && (string)Member(r, "Name")! == name && (string)Member(r, "Kind")! == kind);
        if (found is null) Missing($"an ItemRecord for {modId}:{name} of kind {kind}");
        return found;
    }

    public static uint IdOf(object pipeline, string modId, string name, string kind) => (uint)Member(Record(pipeline, modId, name, kind), "Id")!;

    // A method by name and exact parameter types, static or not, any visibility.
    public static MethodInfo MethodOf(Type type, string name, params Type[] parameters)
    {
        var found = type.GetMethod(name, Any, null, parameters, null);
        if (found is null) Missing($"{type.Name}.{name}({string.Join(", ", parameters.Select(p => p.Name))})");
        return found;
    }

    public static object? Invoke(object target, string name, Type[] parameters, params object?[] args) =>
        MethodOf(target.GetType(), name, parameters).Invoke(target, args);

    public static object? InvokeStatic(Type type, string name, Type[] parameters, params object?[] args) =>
        MethodOf(type, name, parameters).Invoke(null, args);

    public static object New(Type type, Type[] parameters, params object?[] args)
    {
        var ctor = type.GetConstructor(Any, null, parameters, null);
        if (ctor is null) Missing($"{type.Name}({string.Join(", ", parameters.Select(p => p.Name))})");
        return ctor.Invoke(args);
    }

    public static void SetMember(object target, string name, object? value)
    {
        var property = target.GetType().GetProperty(name, Any);
        if (property?.SetMethod is null) Missing($"{target.GetType().Name}.{name} with a setter");
        property.SetValue(target, value);
    }

    public static string AllSources() => string.Join("\n", CoreSources().Select(f => f.Text));

    // C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md, found from the mod folder up (a worktree sits one level deeper).
    public static string KilnCommands()
    {
        for (var dir = new DirectoryInfo(ModFolder()); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "_toolchain", "KILN-COMMANDS.md");
            if (File.Exists(path)) return File.ReadAllText(path);
        }
        Missing("_toolchain/KILN-COMMANDS.md above the mod folder");
        return "";
    }

    public static CustomAttributeData CommandThere(string text)
    {
        var command = CommandNamed(text);
        if (command is null) Missing($"command \"{text}\"");
        return command;
    }

    public static string N(double n) => n.ToString(CultureInfo.InvariantCulture);
}

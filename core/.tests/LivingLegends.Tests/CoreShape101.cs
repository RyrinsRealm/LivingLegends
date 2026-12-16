using System.Reflection;
using static LivingLegends.Tests.CoreShape;

namespace LivingLegends.Tests;

// What the 1.0.1 tests need beyond CoreShape: the mod's own files (its project, its docs, its source) and its commands.
// Missing pieces fail through CoreShape.Missing, so they read as "missing: <what>", never as a crash.
static class CoreShape101
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    // The mod folder: the first folder above the test's output that holds core\LivingLegends.csproj.
    public static string ModFolder()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "core", "LivingLegends.csproj"))) return dir.FullName;
        Missing("the mod folder (core\\LivingLegends.csproj above the test output)");
        return "";
    }

    public static string ReadModFile(params string[] parts)
    {
        var path = Path.Combine([ModFolder(), .. parts]);
        if (!File.Exists(path)) Missing(string.Join('/', parts));
        return File.ReadAllText(path);
    }

    // A static field, constant or property, by name.
    public static object? StaticValue(Type type, string name)
    {
        if (type.GetField(name, Any) is { } field) return field.GetValue(null);
        if (type.GetProperty(name, Any) is { } property) return property.GetValue(null);
        Missing($"{type.Name}.{name}");
        return null;
    }

    public static object? Member(object target, string name)
    {
        var type = target.GetType();
        if (type.GetProperty(name, Any) is { } property) return property.GetValue(target);
        if (type.GetField(name, Any) is { } field) return field.GetValue(target);
        Missing($"{type.Name}.{name}");
        return null;
    }

    public static object MakeWith(Type type, params object[] args)
    {
        var ctor = type.GetConstructor(Any, null, args.Select(a => a.GetType()).ToArray(), null);
        if (ctor is null) Missing($"{type.Name}({string.Join(", ", args.Select(a => a.GetType().Name))})");
        return ctor.Invoke(args);
    }

    // The [Command("...")] attribute on one of core's methods, by its command text; null when no method has it.
    // Read as metadata: making the attributes would load every attribute type on the method, some of them game-only.
    public static CustomAttributeData? CommandNamed(string text) =>
        LoadableTypes()
            .SelectMany(MethodsOf)
            .SelectMany(m => m.CustomAttributes)
            .FirstOrDefault(a => a.AttributeType.FullName == "Kiln.CommandAttribute"
                                 && a.ConstructorArguments is [{ Value: string path }] && path == text);

    // Who may run a command by default, by the CommandPermission name ("Admin"); null when the attribute doesn't say.
    public static string? PermissionOf(CustomAttributeData command)
    {
        var named = command.NamedArguments.FirstOrDefault(n => n.MemberName == "Permission");
        if (named.MemberName is null) return null;
        return Enum.GetName(named.TypedValue.ArgumentType, named.TypedValue.Value!);
    }

    // Outside the game some of core's types can't load (they lean on game-only parts of Kiln); commands live on the
    // ones that can.
    static IEnumerable<Type> LoadableTypes()
    {
        try { return Core.GetTypes(); }
        catch (ReflectionTypeLoadException e) { return e.Types.OfType<Type>(); }
    }

    static IEnumerable<MethodInfo> MethodsOf(Type type)
    {
        try { return type.GetMethods(Any | BindingFlags.DeclaredOnly); }
        catch (TypeLoadException) { return []; }
    }
}

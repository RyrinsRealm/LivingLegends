using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using LivingLegends.Api;

namespace LivingLegends.Integration;

// integration\api-surface.json: the contract and every public type in LivingLegends.Api with its public members, read
// from core's built LivingLegends.dll. Sorted, so the same DLL always gives the same text and a diff shows a real change.
// Reference nullability (string?) is left out of signatures; value-type nullability (int?) stays.
public static class ApiSurface
{
    const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    // Signatures keep their < > and quotes as written; the default encoder would write \u003C.
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    static readonly Dictionary<Type, string> Keywords = new()
    {
        [typeof(void)] = "void",
        [typeof(object)] = "object",
        [typeof(string)] = "string",
        [typeof(bool)] = "bool",
        [typeof(byte)] = "byte",
        [typeof(short)] = "short",
        [typeof(int)] = "int",
        [typeof(long)] = "long",
        [typeof(uint)] = "uint",
        [typeof(ulong)] = "ulong",
        [typeof(float)] = "float",
        [typeof(double)] = "double",
    };

    public static string Generate()
    {
        var types = typeof(Legends).Assembly.GetExportedTypes()
            .Where(t => t.Namespace == "LivingLegends.Api")
            .OrderBy(t => t.FullName, StringComparer.Ordinal);
        var list = new JsonArray();
        foreach (var type in types)
        {
            var members = new JsonArray();
            foreach (var member in MembersOf(type).Order(StringComparer.Ordinal)) members.Add(member);
            list.Add(new JsonObject { ["name"] = Name(type), ["kind"] = KindOf(type), ["members"] = members });
        }
        var surface = new JsonObject { ["contract"] = Legends.Contract, ["types"] = list };
        return surface.ToJsonString(Json).Replace("\r\n", "\n") + "\n";
    }

    static string KindOf(Type type)
    {
        if (type.IsEnum) return "enum";
        if (type.IsInterface) return "interface";
        if (type.IsValueType) return "struct";
        if (type.IsAbstract && type.IsSealed) return "static class";
        return type.IsSealed ? "sealed class" : "class";
    }

    static IEnumerable<string> MembersOf(Type type)
    {
        if (type.IsEnum)
        {
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                yield return $"{field.Name} = {Convert.ToInt64(field.GetRawConstantValue())}";
            yield break;
        }
        foreach (var ctor in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
            yield return $"{ShortName(type)}({Parameters(ctor)})";
        foreach (var method in type.GetMethods(Declared).Where(m => !m.IsSpecialName))
            yield return $"{Static(method.IsStatic)}{TypeName(method.ReturnType)} {method.Name}{TypeArguments(method)}({Parameters(method)})";
        foreach (var property in type.GetProperties(Declared))
        {
            var get = property.GetMethod is { IsPublic: true } g ? g : null;
            var set = property.SetMethod is { IsPublic: true } s ? s : null;
            if (get is null && set is null) continue;
            var accessors = $"{(get is null ? "" : "get; ")}{(set is null ? "" : "set; ")}";
            yield return $"{Static((get ?? set)!.IsStatic)}{TypeName(property.PropertyType)} {property.Name} {{ {accessors}}}";
        }
        foreach (var field in type.GetFields(Declared))
        {
            if (field.IsLiteral) yield return $"const {TypeName(field.FieldType)} {field.Name} = {JsonSerializer.Serialize(field.GetRawConstantValue(), Json)}";
            else yield return $"{Static(field.IsStatic)}{(field.IsInitOnly ? "readonly " : "")}{TypeName(field.FieldType)} {field.Name}";
        }
        foreach (var e in type.GetEvents(Declared))
            yield return $"{Static(e.AddMethod!.IsStatic)}event {TypeName(e.EventHandlerType!)} {e.Name}";
    }

    static string Static(bool isStatic) => isStatic ? "static " : "";

    static string TypeArguments(MethodInfo method) =>
        method.IsGenericMethodDefinition ? $"<{string.Join(", ", method.GetGenericArguments().Select(a => a.Name))}>" : "";

    static string Parameters(MethodBase method) => string.Join(", ", method.GetParameters().Select(p =>
    {
        var type = p.ParameterType;
        var modifier = "";
        if (type.IsByRef)
        {
            modifier = p.IsOut ? "out " : p.IsIn ? "in " : "ref ";
            type = type.GetElementType()!;
        }
        var optional = p.HasDefaultValue ? $" = {JsonSerializer.Serialize(p.DefaultValue, Json)}" : "";
        return $"{modifier}{TypeName(type)} {p.Name}{optional}";
    }));

    static string Name(Type type) => $"{type.Namespace}.{ShortName(type)}";

    // "Walkthrough", or "Outer.Inner" for a nested type.
    static string ShortName(Type type) =>
        type.IsNested ? $"{ShortName(type.DeclaringType!)}.{type.Name}" : type.Name;

    // As C# writes it: "IReadOnlyList<string>", "(bool, string)", "int?", "string[]".
    static string TypeName(Type type)
    {
        if (Keywords.TryGetValue(type, out var keyword)) return keyword;
        if (type.IsArray) return $"{TypeName(type.GetElementType()!)}[]";
        if (type.IsGenericParameter) return type.Name;
        if (Nullable.GetUnderlyingType(type) is { } inner) return $"{TypeName(inner)}?";
        if (!type.IsGenericType) return type.IsNested ? ShortName(type) : type.Name;
        var arguments = type.GetGenericArguments().Select(TypeName).ToList();
        if (type.FullName?.StartsWith("System.ValueTuple`", StringComparison.Ordinal) == true) return $"({string.Join(", ", arguments)})";
        var name = type.Name[..type.Name.IndexOf('`')];
        return $"{name}<{string.Join(", ", arguments)}>";
    }
}

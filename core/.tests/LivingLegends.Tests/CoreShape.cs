using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Xunit;

namespace LivingLegends.Tests;

// Finds the types and members core 1.0 must have, by name. Anything missing fails the test on an assertion that says
// "missing: <what>", never on a null reference, so a missing feature reads differently from a broken test.
static class CoreShape
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    public static readonly Assembly Core = typeof(LegendsConfig).Assembly;

    [DoesNotReturn]
    public static void Missing(string what)
    {
        Assert.Null((object)$"missing: {what}");
        throw new UnreachableException();
    }

    public static Type TypeNamed(string fullName)
    {
        var type = Core.GetType(fullName);
        if (type is null) Missing($"type {fullName}");
        return type;
    }

    public static MethodInfo Method(Type type, string name, params Type[] parameters)
    {
        var found = type.GetMethod(name, Any, null, parameters, null);
        if (found is null) Missing($"{type.Name}.{name}({string.Join(", ", parameters.Select(p => p.Name))})");
        return found;
    }

    public static object Make(Type type)
    {
        var made = Activator.CreateInstance(type, nonPublic: true);
        if (made is null) Missing($"{type.Name} with a constructor that takes nothing");
        return made;
    }

    public static object? Call(object target, string name, params object?[] args)
    {
        var types = args.Select(a => a?.GetType() ?? typeof(object)).ToArray();
        var found = target.GetType().GetMethods(Any).FirstOrDefault(m => m.Name == name && m.GetParameters().Length == args.Length
            && m.GetParameters().Zip(args).All(p => p.Second is null || p.First.ParameterType.IsInstanceOfType(p.Second)));
        if (found is null) Missing($"{target.GetType().Name}.{name}({string.Join(", ", types.Select(t => t.Name))})");
        return found.Invoke(target, args);
    }
}

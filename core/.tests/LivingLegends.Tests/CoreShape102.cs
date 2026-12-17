using System.Reflection;
using System.Text.Json.Nodes;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;

namespace LivingLegends.Tests;

// What the 1.0.2 tests need beyond CoreShape and CoreShape101: core's source text, the integration tool (a separate
// project the build adds at integration\tool) and sample mod folders to run it on. Anything not built yet fails through
// CoreShape.Missing, so it reads as "missing: <what>", never as a crash or a compile error.
static class CoreShape102
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    // Every .cs file directly in core\, as (file name, text).
    public static IReadOnlyList<(string Name, string Text)> CoreSources() =>
        Directory.GetFiles(Path.Combine(ModFolder(), "core"), "*.cs", SearchOption.TopDirectoryOnly)
            .Select(f => (Path.GetFileName(f), File.ReadAllText(f))).ToList();

    // Each statement in core's sources that starts with the given call, up to its closing semicolon.
    public static IReadOnlyList<string> StatementsStartingWith(string call)
    {
        var found = new List<string>();
        foreach (var (_, text) in CoreSources())
        {
            for (var at = text.IndexOf(call, StringComparison.Ordinal); at >= 0; at = text.IndexOf(call, at + 1, StringComparison.Ordinal))
            {
                var end = text.IndexOf(';', at);
                found.Add(end < 0 ? text[at..] : text[at..(end + 1)]);
            }
        }
        return found;
    }

    public static string VersionOfCore() =>
        Core.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "";

    // "1.0.2" of "1.0.2-rc.1".
    public static string NumericVersion(string version) => version.Split('-')[0];

    public static CustomAttributeData Command(string text)
    {
        var command = CommandNamed(text);
        if (command is null) Missing($"command \"{text}\"");
        return command;
    }

    public static string DescriptionOf(CustomAttributeData command) =>
        command.NamedArguments.FirstOrDefault(n => n.MemberName == "Description").TypedValue.Value as string ?? "";

    // ---- The integration tool (integration\tool\LegendsTool.csproj, referenced by the test project once it exists)

    public static Assembly Tool()
    {
        try { return Assembly.Load("LegendsTool"); }
        catch (FileNotFoundException)
        {
            Missing("the integration tool: integration\\tool\\LegendsTool.csproj (assembly LegendsTool)");
            return null!;
        }
    }

    public static Type ToolType(string fullName)
    {
        var type = Tool().GetType(fullName);
        if (type is null) Missing($"type {fullName} in LegendsTool");
        return type;
    }

    // Program.Run(args, output) in-process: the exit code and the lines it printed.
    public static (int Code, string Output) RunTool(params string[] args)
    {
        var run = ToolType("LivingLegends.Integration.Program").GetMethod("Run", Any, null, [typeof(string[]), typeof(TextWriter)], null);
        if (run is null) Missing("LivingLegends.Integration.Program.Run(string[] args, TextWriter output) returning the exit code");
        var output = new StringWriter();
        if (run.Invoke(null, [args, output]) is int code) return (code, output.ToString());
        Missing("Program.Run returning an int exit code");
        return default;
    }

    public static IReadOnlyList<string> Lines(string output) =>
        output.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // ---- Sample mod folders for the validator and the brief

    public static JsonObject GoodManifest() => new()
    {
        ["moduleId"] = "living-test",
        ["displayName"] = "Living Test",
        ["version"] = "1.0.0",
        ["contract"] = "1.0",
        ["comesAfter"] = null,
        ["welcomeSteps"] = new JsonArray(new JsonObject { ["id"] = "intro", ["text"] = "Turn on what you want in Options." }),
        ["settings"] = new JsonObject { ["title"] = "Living Test", ["switches"] = new JsonArray("foods") },
    };

    // A Kiln mod's project folder: LivingTest.csproj (KilnModId, and living-legends as a required dependency unless
    // dependsOnLegends is false) and legends.module.json. A new folder each call, under the test's temp folder.
    public static string SampleMod(JsonObject manifest, string kilnId = "living-test", bool dependsOnLegends = true)
    {
        var folder = Path.Combine(Path.GetTempPath(), "legends-tests", Guid.NewGuid().ToString("n"));
        Directory.CreateDirectory(folder);
        var dependency = dependsOnLegends ? "    <KilnDependency Include=\"living-legends\" Version=\">=1.0.2\" />\n" : "";
        File.WriteAllText(Path.Combine(folder, "LivingTest.csproj"),
            "<Project Sdk=\"Kiln.Sdk/0.2.0-dev.33.4\">\n"
            + "  <PropertyGroup>\n"
            + $"    <KilnModId>{kilnId}</KilnModId>\n"
            + "    <Version>1.0.0</Version>\n"
            + "  </PropertyGroup>\n"
            + "  <ItemGroup>\n"
            + dependency
            + "  </ItemGroup>\n"
            + "</Project>\n");
        File.WriteAllText(Path.Combine(folder, "legends.module.json"), manifest.ToJsonString());
        return folder;
    }

    // The validator's failure lines for one field: "<file>: <field>: expected <format>, found <value>".
    public static IReadOnlyList<string> FailuresFor(string output, string file, string field) =>
        Lines(output).Where(l => l.StartsWith($"{file}: {field}: expected ", StringComparison.Ordinal)).ToList();
}

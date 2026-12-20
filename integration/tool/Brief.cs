using System.Reflection;
using System.Text;
using LivingLegends.Api;

namespace LivingLegends.Integration;

// The integration brief for one Living mod: everything someone building it needs in one paste. Written to
// dist\module-integration-brief.md at the repo root, which also gets a fresh integration\api-surface.json.
static class Brief
{
    public static string Write(Manifest mod)
    {
        var root = RepoRoot();
        var integration = Path.Combine(root, "integration");
        string Read(string name) => File.ReadAllText(Path.Combine(integration, name)).Replace("\r\n", "\n").Trim();

        var template = Read("module-template.md");
        var filled = template
            .Replace("{ModuleId}", mod.ModuleId)
            .Replace("{DisplayName}", mod.DisplayName)
            .Replace("{ComesAfter}", mod.ComesAfter is null ? "null" : $"\"{mod.ComesAfter}\"");

        var brief = new StringBuilder();
        brief.Append($"Living Legends integration contract {Legends.Contract} (core {CoreVersion()})\n\n");
        brief.Append($"ModuleId: {mod.ModuleId}\n");
        brief.Append($"DisplayName: {mod.DisplayName}\n");
        brief.Append($"ComesAfter: {mod.ComesAfter ?? "none"}\n\n");
        brief.Append("---\n\n").Append(Read("CONTRACT.md")).Append("\n\n");
        brief.Append("---\n\n## module-manifest.schema.json\n\n```json\n").Append(Read("module-manifest.schema.json")).Append("\n```\n\n");
        // The template as kept in the repo, then the same text filled in for this mod, ready to copy.
        brief.Append("---\n\n## module-template.md\n\n").Append(template).Append("\n\n");
        brief.Append($"---\n\n## module-template.md, filled in for {mod.ModuleId}\n\n").Append(filled).Append("\n\n");
        brief.Append("---\n\n## Load checklist\n\n");
        foreach (var line in Checklist(mod)) brief.Append($"- {line}\n");
        var text = brief.ToString();

        var dist = Path.Combine(root, "dist");
        Directory.CreateDirectory(dist);
        File.WriteAllText(Path.Combine(dist, "module-integration-brief.md"), text);
        WriteIfChanged(Path.Combine(integration, "api-surface.json"), ApiSurface.Generate());
        return text;
    }

    static IEnumerable<string> Checklist(Manifest mod)
    {
        yield return "Build: `dotnet build -warnaserror` in the mod's folder. PASS: no errors and no warnings.";
        yield return $"Validate: `dotnet run --project integration\\tool -- validate <mod folder>`. PASS: it prints `pass: {mod.ModuleId}`.";
        yield return $"Load: start a world with core and {mod.DisplayName}. PASS: kiln.log has `mod {mod.ModuleId} <version> loaded`, "
                     + "no `[E]` line for it, and Faults 0.";
        yield return $"Contract: read kiln.log. PASS: no `contract: {mod.ModuleId} needs Living Legends contract` warning.";
        if (mod.Steps.Count > 0)
        {
            var steps = string.Join("; ", mod.Steps.Select(s => $"\"{s.Text}\""
                + (s.Settings.Count == 0 ? "" : $" with {string.Join(", ", s.Settings)} under it")));
            yield return $"Welcome: `legends welcome now`. PASS: the welcome shows {steps}"
                         + (mod.ComesAfter is null ? "." : $", after {mod.ComesAfter}'s steps when it is loaded.");
        }
        if (mod.Settings.Count > 0)
        {
            yield return $"Page: press F8. PASS: the Living Legends page has a \"{mod.Title}\" block with "
                         + $"{string.Join(", ", mod.Settings.Select(s => $"{s.Name} ({Control(s.Kind)})"))}.";
            yield return $"Settings: `legends set`. PASS: it lists {string.Join(", ", mod.Settings.Select(s => $"`{mod.ModuleId}:{s.Name}`"))} "
                         + "with their values.";
        }
        // Settings holds value tuples, so FirstOrDefault on them never gives null; pick the name, which can be.
        if (mod.Settings.Where(s => s.Kind != "switch").Select(s => s.Name).FirstOrDefault() is { } first)
            yield return $"Refusal: `legends set {mod.ModuleId}:{first} ?`. PASS: it answers `not set`, kiln.log has "
                         + $"`options: refused {mod.ModuleId}:{first}`, and the page still shows the old value.";
    }

    static string Control(string kind) => kind switch
    {
        "intensity" => "a dropdown of Linked, Gentle, Normal and Harsh",
        "choice" => "a dropdown",
        "number" => "- and + buttons",
        "textlist" => "a text box",
        _ => "a tick box",
    };

    // "1.0.2" of core 1.0.2-rc.1.
    static string CoreVersion() =>
        typeof(Legends).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('-', '+')[0];

    // The first folder above the tool's output that holds core\LivingLegends.csproj.
    static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "core", "LivingLegends.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException($"no LivingLegends repo (core\\LivingLegends.csproj) above {AppContext.BaseDirectory}");
    }

    // A rewrite with the same text would only churn line endings in git.
    static void WriteIfChanged(string path, string text)
    {
        if (File.Exists(path) && File.ReadAllText(path).Replace("\r\n", "\n") == text) return;
        File.WriteAllText(path, text);
    }
}

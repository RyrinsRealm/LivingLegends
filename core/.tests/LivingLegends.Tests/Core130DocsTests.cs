using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape140;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;

namespace LivingLegends.Tests;

// Core 1.3.0 outside the game: the validator and schema (shares, contract 1.5 on core 1.3.0), the proof mod, CONTRACT.md,
// api-surface.json, KILN-COMMANDS.md, the player guide, the CHANGELOG and What's new
// (spec: .modkit/specs/core-1.3-parts/SPEC.md rules 3, 4 and 31 to 36).
public class Core130DocsTests
{
    const string Manifest = "legends.module.json";

    static string SampleModOn(string core, JsonObject manifest)
    {
        var folder = SampleMod(manifest);
        var project = Path.Combine(folder, "LivingTest.csproj");
        File.WriteAllText(project, File.ReadAllText(project).Replace(">=1.0.2", core));
        return folder;
    }

    static JsonObject On15(JsonNode? shares = null)
    {
        var manifest = GoodManifest();
        manifest["contract"] = "1.5";
        if (shares is not null) manifest["shares"] = shares;
        return manifest;
    }

    static JsonArray GoodShares() =>
    [
        new JsonObject { ["name"] = "torch-lit", ["kind"] = "yes-no", ["for"] = "player" },
        new JsonObject { ["name"] = "weather", ["kind"] = "word", ["words"] = new JsonArray("dry", "wet", "stormy"), ["for"] = "world" },
    ];

    static void AssertPasses(string folder)
    {
        var (code, output) = RunTool("validate", folder);
        Assert.DoesNotContain(": expected ", output); // shows the validator's lines when it fails
        Assert.Equal(0, code);
    }

    static IReadOnlyList<string> Failures(JsonObject manifest)
    {
        var (code, output) = RunTool("validate", SampleModOn(">=1.3.0", manifest));
        Assert.Equal(1, code);
        return Lines(output);
    }

    [Fact]
    public void ValidatorWantsCore130ForContract15()
    {
        var (code, output) = RunTool("validate", SampleModOn(">=1.2.0", On15()));
        Assert.Equal(1, code);
        Assert.Contains(Lines(output), l => l.StartsWith(
            "LivingTest.csproj: dependencies: expected living-legends at >=1.3.0 (contract 1.5: item models, the hip, colliders, mod links and camp packs came with it), found >=1.2.0",
            StringComparison.Ordinal));
        AssertPasses(SampleModOn(">=1.3.0", On15()));
    }

    [Fact]
    public void ValidatorChecksShares()
    {
        AssertPasses(SampleModOn(">=1.3.0", On15(GoodShares())));
        AssertPasses(SampleModOn(">=1.3.0", On15(new JsonArray())));

        var cases = new (JsonNode Shares, string Line)[]
        {
            (JsonValue.Create(5), $"{Manifest}: shares: expected a list of shared values, found 5"),
            (new JsonArray("lit"), $"{Manifest}: shares[0]: expected {{ \"name\", \"kind\", \"for\" }}, found lit"),
            (new JsonArray(new JsonObject { ["name"] = "Torch Lit", ["kind"] = "yes-no", ["for"] = "world" }),
                $"{Manifest}: shares[0].name: expected lower-case letters, digits and hyphens, found Torch Lit"),
            (new JsonArray(new JsonObject { ["kind"] = "yes-no", ["for"] = "world" }),
                $"{Manifest}: shares[0].name: expected lower-case letters, digits and hyphens, found nothing"),
            (new JsonArray(new JsonObject { ["name"] = "lit", ["kind"] = "yes-no", ["for"] = "world" }, new JsonObject { ["name"] = "lit", ["kind"] = "yes-no", ["for"] = "player" }),
                $"{Manifest}: shares[1].name: expected a name not shared before, found lit"),
            (new JsonArray(new JsonObject { ["name"] = "fuel", ["kind"] = "number", ["for"] = "world" }),
                $"{Manifest}: shares[0].kind: expected yes-no or word, found number"),
            (new JsonArray(new JsonObject { ["name"] = "lit", ["kind"] = "yes-no", ["for"] = "everyone" }),
                $"{Manifest}: shares[0].for: expected player or world, found everyone"),
            (new JsonArray(new JsonObject { ["name"] = "lit", ["kind"] = "yes-no", ["for"] = "world" }, new JsonObject { ["name"] = "mood", ["kind"] = "word", ["words"] = new JsonArray("dry"), ["for"] = "world" }),
                $"{Manifest}: shares[1].words: expected 2 to 16 different words of lower-case letters, digits and hyphens, found [\"dry\"]"),
            (new JsonArray(new JsonObject { ["name"] = "mood", ["kind"] = "word", ["for"] = "world" }),
                $"{Manifest}: shares[0].words: expected 2 to 16 different words of lower-case letters, digits and hyphens, found nothing"),
            (new JsonArray(new JsonObject { ["name"] = "mood", ["kind"] = "word", ["words"] = new JsonArray("dry", "dry"), ["for"] = "world" }),
                $"{Manifest}: shares[0].words: expected 2 to 16 different words of lower-case letters, digits and hyphens, found [\"dry\",\"dry\"]"),
            (new JsonArray(new JsonObject { ["name"] = "lit", ["kind"] = "yes-no", ["words"] = new JsonArray("a", "b"), ["for"] = "world" }),
                $"{Manifest}: shares[0].words: expected no words (a yes-no value has none), found [\"a\",\"b\"]"),
            (new JsonArray(new JsonObject { ["name"] = "lit", ["kind"] = "yes-no", ["for"] = "world", ["colour"] = "red" }),
                $"{Manifest}: shares[0].colour: expected no such field (the contract has none), found red"),
        };
        foreach (var (shares, line) in cases) Assert.Contains(line, Failures(On15(shares)));

        var old = GoodManifest();
        old["contract"] = "1.4";
        old["shares"] = GoodShares();
        var (code, output) = RunTool("validate", SampleModOn(">=1.2.0", old));
        Assert.Equal(1, code);
        Assert.Contains($"{Manifest}: contract: expected 1.5 or newer (the mod shares values), found 1.4", Lines(output));
    }

    [Fact]
    public void SchemaDescribesShares()
    {
        var schema = JsonNode.Parse(ReadModFile("integration", "module-manifest.schema.json"))!.AsObject();
        VersionIsAtLeast(Regex.Match(schema["title"]?.GetValue<string>() ?? "", @"contract (\d+\.\d+)").Groups[1].Value, "1.5", "the schema's title");
        var shares = schema["properties"]?["shares"];
        if (shares is null) Missing("shares in module-manifest.schema.json");
        Assert.DoesNotContain("shares", schema["required"]!.AsArray().Select(r => r!.GetValue<string>()));
        Assert.Equal("array", shares["type"]?.GetValue<string>());
        Assert.Contains("1.5", shares["description"]?.GetValue<string>() ?? "");
        var entry = shares["items"]!;
        Assert.Equal("object", entry["type"]?.GetValue<string>());
        Assert.Equal(false, entry["additionalProperties"]?.GetValue<bool>());
        Assert.Equal(new[] { "for", "kind", "name" }, entry["required"]!.AsArray().Select(r => r!.GetValue<string>()).Order());
        var fields = entry["properties"]!.AsObject();
        Assert.Equal(new[] { "for", "kind", "name", "words" }, fields.Select(f => f.Key).Order());
        Assert.Equal(new[] { "yes-no", "word" }, fields["kind"]!["enum"]!.AsArray().Select(v => v!.GetValue<string>()));
        Assert.Equal(new[] { "player", "world" }, fields["for"]!["enum"]!.AsArray().Select(v => v!.GetValue<string>()));
        Assert.Equal("array", fields["words"]!["type"]?.GetValue<string>());
    }

    [Fact]
    public void ProofModHasThe130Parts()
    {
        var folder = Path.Combine(ModFolder(), "proof", "LegendsItemsProof");
        var project = Directory.GetFiles(folder, "*.csproj").FirstOrDefault();
        if (project is null) Missing("a .csproj in proof/LegendsItemsProof");
        var projectText = File.ReadAllText(project);
        Assert.Matches(new Regex("Include=\"living-legends\" Version=\"(&gt;|>)=1\\.3\\.0"), projectText);
        Assert.Matches(new Regex("<Version>0\\.2\\.0-test\\.[0-9]+</Version>"), projectText);
        Assert.DoesNotContain("<Version>0.2.0-test.8</Version>", projectText); // the proof build moves on

        // The bread has no model of its own since core-1.3-fix rule 4: it is a food on Content.Items.
        foreach (var file in new[] { "models/proof-lantern.glb", "icons/proof-lantern.png", "icons/proof-bread.png" })
            Assert.True(File.Exists(Path.Combine(folder, file)), $"missing: proof/LegendsItemsProof/{file}");
        var cook = File.ReadAllText(Path.Combine(folder, "assets", "cook.json"));
        foreach (var name in new[] { "models/proof-lantern", "models/proof-bedroll", "models/proof-tent" })
            Assert.Contains($"\"name\": \"{name}\"", cook);

        var code = string.Join("\n", Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).Select(File.ReadAllText));
        foreach (var text in new[]
                 {
                     "Legends.Supports(\"1.5\", Id)", "\"LegendsProof_Lantern\"", "52423ab7-e2ff-440e-96d9-4cdb4fc10b8f",
                     "\"models/proof-lantern.glb\"", "\"icons/proof-lantern.png\"", "\"LegendsProof_Bread\"", "494b68ee-107b-41ba-8fcc-58628b67ff86",
                     "\"icons/proof-bread.png\"", "\"proof-lantern-hip\"",
                     "Legends.Hip.Show(", "Legends.Hip.Hide(", "Colliders =", "new BoxSpec", "Legends.Links.Share(", "SharedValue.YesNo(",
                     "SharedValue.Word(", "\"proof-lit\"", "\"proof-weather\"", "Legends.Links.Read(", "\"proof-pack\"", "new PackSpec",
                     "new PieceSpec", "You already have a camp set up.", "Legends.Packs.Of(", "LegendsProof_UsesBedroll_Recipe",
                     "1842792b-09df-47d3-818a-7756e8fa5bce", "\"legends-items-proof.proof-bedroll\"", "LegendsProof_UsesBundle_Recipe",
                     "0be39522-2897-4569-b68b-3ae5192433d4", "\"LegendsTest_Bundle\"", "[Command(\"proof hip\"", "[Command(\"proof lit\"",
                     "[Command(\"proof weather\"", "[Command(\"proof read\"", "\"proof-bed\"", "\"proof-campfire\"",
                 })
            Assert.Contains(text, code);
    }

    [Fact]
    public void DocsDescribe130()
    {
        var contract = ReadModFile("integration", "CONTRACT.md");
        ContractDocIsAtLeast(contract, "1.5");
        foreach (var text in new[]
                 {
                     "core 1.3.0 the first that keeps 1.5", "Model = \"models/", "Colliders =", "new BoxSpec", "Legends.Hip.Show(",
                     "Legends.Links.Share(", "SharedValue.YesNo(", "SharedValue.Word(", "Legends.Links.IsHere(", "Legends.Links.Read(",
                     "new PackSpec", "new PieceSpec", "Legends.Packs.Of(", "`shares`", ">=1.3.0", "Legends.Has(\"links\")",
                     "There's no room to unpack here.", "another Living mod's item", "## Not in 1.5", "listed whenever", "outside a base", "turned off",
                 })
            Assert.Contains(text, contract);
        Assert.DoesNotContain("no colliders of your own", contract);
        Assert.DoesNotContain("## Not in 1.4", contract);

        var surface = ReadModFile("integration", "api-surface.json");
        Assert.Contains("\"contract\": \"1.5\"", surface);
        foreach (var type in new[] { "BoxSpec", "HipModels", "SharedValue", "ModLinks", "PackSpec", "PieceSpec", "PackPlace", "Camp", "CampPiece", "CampPacks" })
            Assert.Contains($"\"LivingLegends.Api.{type}\"", surface);

        var commands = KilnCommands();
        foreach (var text in new[]
                 {
                     "`legends links", "`legends links here", "`legends camps`", "`legends test drop", "`legends test packs", "`proof lit",
                     "`proof weather", "`proof read", "`proof hip", "1.3.0",
                 })
            Assert.Contains(text, commands);
    }

    [Fact]
    public void PlayerGuideCovers130()
    {
        var readme = ReadModFile("core", "package", "README.md");
        VersionIsAtLeast(Regex.Match(readme, @"^# Living Legends (\d+\.\d+\.\d+)").Groups[1].Value, "1.3.0", "the README's title");
        var start = readme.IndexOf("\n## Player guide", StringComparison.Ordinal);
        if (start < 0) Missing("## Player guide in core/package/README.md");
        var end = readme.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
        var guide = end < 0 ? readme[start..] : readme[start..end];

        var heading = guide.IndexOf("\n### ", StringComparison.Ordinal);
        var section = guide.Split("\n### ").FirstOrDefault(s => s.Split('\n')[0].Contains("1.3.0", StringComparison.Ordinal));
        if (heading < 0 || section is null) Missing("a ### section of the player guide whose heading names 1.3.0");
        foreach (var text in new[] { "hand", "ground", "hip", "tent", "pack", "There's no room to unpack here.", "outside a base", "turned off" })
            Assert.Contains(text, section);
        Assert.Contains("legends camps", guide);
        Assert.Contains("legends links", guide);
        foreach (var codeTerm in new[] { "Legends.", "ItemSpec", "PropSpec", "PackSpec", "SharedValue", "Colliders", "GUID", "BoxSpec" })
            Assert.DoesNotContain(codeTerm, guide);
    }

    [Fact]
    public void ChangelogAndWhatsNewSay130()
    {
        var changelog = ReadModFile("CHANGELOG.md");
        // [Unreleased] becomes [1.3.0] at release.
        var start = Math.Max(changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal), changelog.IndexOf("## [1.3.0]", StringComparison.Ordinal));
        if (start < 0) Missing("## [Unreleased] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        var unreleased = end < 0 ? changelog[start..] : changelog[start..end];
        Assert.Contains("provides", unreleased);
        foreach (var text in new[] { "contract 1.5", "ItemSpec.Model", "PropSpec.Colliders", "Legends.Hip", "Legends.Links", "PackSpec", "shares" })
            Assert.Contains(text, unreleased);
        var forPlayers = Lines(unreleased).Where(l => l.StartsWith("- ", StringComparison.Ordinal) && !l.StartsWith("- For mod makers:", StringComparison.Ordinal)).ToList();
        Assert.Contains(forPlayers, l => l.Contains("pack", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(forPlayers, l => l.Contains("tent", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(forPlayers, l => l.Contains("model", StringComparison.OrdinalIgnoreCase));

        VersionIsAtLeast((string?)StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Version"), "1.3.0", "What's new");
        var notes = (IReadOnlyList<string>)StaticValue(TypeNamed("LivingLegends.WhatsNewNotes"), "Lines")!;
        Assert.Contains(notes, l => l.StartsWith("For mod makers: integration contract 1.5", StringComparison.Ordinal));
        Assert.Contains(notes, l => l.Contains("pack", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(notes, l => l.Contains("tent", StringComparison.OrdinalIgnoreCase));
    }
}

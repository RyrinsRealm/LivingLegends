using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.Core130Fix2Tests;

namespace LivingLegends.Tests;

// Core 1.3.0-test.5: the fixes for what core 1.3.0-test.4 got wrong in a game (spec: .modkit/specs/core-1.3-fix4/SPEC.md).
// New members are reached by name, so one the build hasn't made yet reads "missing: <what>".
public class Core130Fix4Tests
{
    const string HipPart = "proof-hip-lantern";

    static Type RoomBoxType => TypeNamed("LivingLegends.RoomBox");

    static List<(string Name, double X, double Z)> Samples(double x, double z, double halfWidth, double halfDepth)
    {
        var samples = MethodOf(RoomBoxType, "Samples", typeof(double), typeof(double), typeof(double), typeof(double))
            .Invoke(null, [x, z, halfWidth, halfDepth]);
        if (samples is null) Missing("a list from RoomBox.Samples");
        return ((IEnumerable)samples).Cast<object>()
            .Select(s => ((string)Member(s, "Item1")!, Math.Round((double)Member(s, "Item2")!, 3), Math.Round((double)Member(s, "Item3")!, 3)))
            .ToList();
    }

    static (double From, double To)? Ray(double pieceGround, double sampleGround, double top)
    {
        var ray = MethodOf(RoomBoxType, "Ray", typeof(double), typeof(double), typeof(double)).Invoke(null, [pieceGround, sampleGround, top]);
        if (ray is null) return null;
        return (Math.Round((double)Member(ray, "Item1")!, 3), Math.Round((double)Member(ray, "Item2")!, 3));
    }

    static string ProofServices() =>
        Regex.Match(ProofFile("LegendsItemsProof.csproj"), "<KilnServices>(.*)</KilnServices>").Groups[1].Value;

    static string Unreleased()
    {
        var changelog = ReadModFile("CHANGELOG.md");
        // [Unreleased] becomes [1.3.0] at release.
        var start = Math.Max(changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal), changelog.IndexOf("## [1.3.0]", StringComparison.Ordinal));
        if (start < 0) Missing("## [Unreleased] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        return end < 0 ? changelog[start..] : changelog[start..end];
    }

    // ---- The room check casts its own rays (rules 1 and 2)

    [Fact]
    public void RoomCheckCastsItsOwnRays()
    {
        var sources = AllSources();
        foreach (var text in new[]
                 {
                     "Legends.Packs.Ground =", "Legends.Packs.Retry()", "Queries.GroundBelow(", "Queries.VoxelLineOfSightBetween(",
                     "RoomBox.Samples(", "RoomBox.Ray(", "rock or ground in the way at ", "PropExtent.Collider", "couldn't all be measured",
                 })
            Assert.Contains(text, sources);
        // Kiln 33.40 won't run headroom without corner support, and corner support refused every slope.
        foreach (var text in new[]
                 {
                     "Queries.CheckBodyPlacement(", "BodyPlacementRequest", "BodyPlacementCoverage", "BodyPlacementStatus", "SeeDoors",
                     "LineOfSight.Doors", "PropExtent.Model", "props aren't checked for room on this server",
                 })
            Assert.DoesNotContain(text, sources);
    }

    [Fact]
    public void RoomRaysStartOnEachSamplesOwnGround()
    {
        // The middle, then the corners round the box.
        Assert.Equal(
            [("the middle", 1.0, 2.0), ("corner 1", -0.7, -0.1), ("corner 2", 2.7, -0.1), ("corner 3", 2.7, 4.1), ("corner 4", -0.7, 4.1)],
            Samples(1, 2, 1.7, 2.1));

        // From 0.3 m above the sample's own ground to the top of the piece's box.
        Assert.Equal((10.3, 12.8), Ray(10, 10, 12.8));
        Assert.Equal((10.9, 12.8), Ray(10, 10.6, 12.8));
        Assert.Equal((9.7, 12.8), Ray(10, 9.4, 12.8));
        // 0.6 exactly still counts, though 10.8 - 10.2 is a little more in doubles.
        Assert.Equal((11.1, 13.0), Ray(10.2, 10.8, 13));
        // A boulder's top or a hole is no ground for the piece.
        Assert.Null(Ray(10, 11.01, 12.8));
        Assert.Null(Ray(10, 8.99, 12.8));
        Assert.Null(Ray(10, 8.5, 12.8));
        // Kiln throws on a ray whose ends are the same, so a ray is never shorter than the box's least half.
        Assert.Equal((10.9, 10.95), Ray(10, 10.6, 10.2));
    }

    [Fact]
    public void RoomMeasuresFromTheGroundNotARaisedPiece()
    {
        var pipeline = (ItemPipeline)Pipeline(new FakeKiln());
        Registered(pipeline, Proof, ModelProp("proof-tent"));
        Registered(pipeline, Proof, Bed("proof-bedroll"));
        Registered(pipeline, Proof, Prop("proof-campfire", Bonfire));
        Registered(pipeline, Proof, Prop("proof-pack", Banner, ("OutsideBase", true)));
        // A bed up on a platform and a fire set down in a pit: a piece's Y moves it off its ground.
        var (ok, message) = pipeline.Register(Proof, new PackSpec
        {
            Pack = "proof-pack",
            Pieces = [new PieceSpec { Prop = "proof-tent" }, new PieceSpec { Prop = "proof-bedroll", Y = 1 }, new PieceSpec { Prop = "proof-campfire", Y = -0.4, Z = 4 }],
        });
        Assert.True(ok, message);

        // Unpack turns a throw inside Room into "can't tell", so a missing member is caught here instead.
        var groundOf = typeof(CampPiece).GetProperty("Ground", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (groundOf?.PropertyType != typeof(double)) Missing("CampPiece.Ground (a double), the ground under the piece's spot");

        var world = new FakeWorld();
        var packs = new CampPacks(pipeline, [], world.Place, world.RemoveAt, world.GiveBack);
        var roomSaw = new List<(string Prop, double Y, double Ground)>();
        packs.Room = (_, piece) =>
        {
            roomSaw.Add((piece.Prop, Math.Round(piece.Y, 3), Math.Round((double)groundOf!.GetValue(piece)!, 3)));
            return (true, "");
        };

        // Offline there is no Ground answer, so the pack's own height is the ground.
        Assert.True(packs.Unpack(Proof, "proof-pack", "p1", 0, 5, 0, 0, false).Ok);
        Assert.Equal([("proof-tent", 5.0, 5.0), ("proof-bedroll", 6.0, 5.0), ("proof-campfire", 4.6, 5.0)], roomSaw);

        roomSaw.Clear();
        packs.Ground = (_, _) => 5.2;
        Assert.True(packs.Unpack(Proof, "proof-pack", "p2", 20, 5, 0, 0, false).Ok);
        Assert.Equal([("proof-tent", 5.2, 5.2), ("proof-bedroll", 6.2, 5.2), ("proof-campfire", 4.8, 5.2)], roomSaw);

        // The corners are measured against that ground, not against the raised piece.
        Assert.Contains("RockAt(sample, piece.Ground,", AllSources());
    }

    // ---- The dropped lantern (rule 3)

    [Fact]
    public void HeldLightKeepsTheTorchsPickup()
    {
        // Clearing the torch's pickup changed nothing in test.4, so the tweak goes.
        Assert.Null(Member(ItemBlockOf(Lantern()), "Tweak"));
        Assert.DoesNotContain("overridePickupEntity", AllSources());
    }

    // ---- The hip: core's place only (rules 4 and 5)

    [Fact]
    public void ProofKeepsOnlyCoresHipPlace()
    {
        var code = ProofCode();
        foreach (var text in new[]
                 {
                     "CreatureVisualBlock", "CreatureVisualHandle", "CreatureVisuals.", "attachments.visuals", "proof-hip-visual",
                     "[Command(\"proof hip visual\"", "hip visual",
                 })
            Assert.DoesNotContain(text, code);
        Assert.DoesNotContain("proof-hip-visual", ProofFile("assets", "cook.json"));
        Assert.DoesNotContain("proof-hip-visual", ProofFile("assets", "assets.json"));
        Assert.False(File.Exists(Path.Combine(ProofFolder(), "blocks", "proof-hip-visual.materials.json")),
            "blocks/proof-hip-visual.materials.json is still in the proof");
        Assert.Equal(["Chat", "Players"], ProofServices().Split(';').Order());

        // Core's place stays as test.4 had it.
        foreach (var text in new[] { $"\"{HipPart}\"", "Legends.Hip.Show(", "Legends.Hip.Hide(", "[Command(\"proof hip\"", "Name = \"proof-lantern-hip\"" })
            Assert.Contains(text, code);
        using var blocks = JsonDocument.Parse(ProofFile("blocks", "proof-hip.json"));
        var part = blocks.RootElement.GetProperty("bodyParts").GetProperty(HipPart);
        Assert.Equal("living-legends:hip", part.GetProperty("place").GetString());
        Assert.Equal("models/proof-lantern-hip-part.glb", part.GetProperty("look").GetProperty("model").GetString());
        Assert.Equal("Pelvis", part.GetProperty("look").GetProperty("attach").GetString());
        // kiln cook finds a look in blocks/*.json by itself; a model step of its own would cook it as a prop's model.
        Assert.DoesNotContain("proof-lantern-hip-part", ProofFile("assets", "cook.json"));

        Assert.DoesNotContain("`proof hip visual", KilnCommands());
    }

    [Fact]
    public void HipLanternSitsClearOfTheLeg()
    {
        Assert.Contains("x - 0.30", ProofFile("models-src", "lanterns.py"));
        Assert.DoesNotContain("x - 0.22", ProofFile("models-src", "lanterns.py"));

        // 16 cm wide, its middle 30 cm out to the wearer's right (-x), so its inner edge is where its middle was.
        var (min, max) = Bounds("models", "proof-lantern-hip-part.glb");
        Assert.InRange((min.X + max.X) / 2, -0.31f, -0.29f);
        Assert.InRange(max.X - min.X, 0.14f, 0.18f);
        Assert.InRange(max.Y, -0.3f, 0.1f);
        Assert.InRange((min.Z + max.Z) / 2, 0.0f, 0.1f);
    }

    // ---- The kept lantern's light (rule 6)

    [Fact]
    public void LanternEighteenLightsTwentyMetres()
    {
        using var blocks = JsonDocument.Parse(ProofFile("blocks", "proof-lights.json"));
        var vfx = blocks.RootElement.GetProperty("vfx");
        if (!vfx.TryGetProperty("proof-light-18", out var block)) Missing("proof-light-18 in blocks/proof-lights.json");
        var light = block.GetProperty("light");
        Assert.Equal(20, light.GetProperty("radius").GetDouble());
        Assert.Equal(4, light.GetProperty("brightness").GetDouble());
        Assert.Equal(10, vfx.GetProperty("proof-light-10").GetProperty("light").GetProperty("radius").GetDouble());
        Assert.Equal(14, vfx.GetProperty("proof-light-14").GetProperty("light").GetProperty("radius").GetDouble());
        Assert.False(vfx.TryGetProperty("proof-light-20", out _)); // the name stays, so every step still uses Lantern 18
        Assert.Contains("Vfx = \"proof-light-18\"", SpecBlock(ProofCode(), "LegendsProof_Lantern18"));
    }

    // ---- Numbers and docs (rule 7)

    [Fact]
    public void DocsDescribeTheFourthFix()
    {
        // Narrowed by core-cade-kit rule 20, Marshall's OK 2026-12-28: test.5 or later, not exactly test.5.
        var core = Regex.Match(VersionOfCore(), @"^1\.3\.0(?:-test\.(\d+))?$");
        Assert.True(core.Success && (!core.Groups[1].Success || int.Parse(core.Groups[1].Value) >= 5), $"core {VersionOfCore()} is before 1.3.0-test.5");
        Assert.Contains("Sdk=\"Kiln.Sdk/0.2.0-dev.33.34\"", ReadModFile("core", "LivingLegends.csproj"));

        var project = ProofFile("LegendsItemsProof.csproj");
        var proof = Regex.Match(project, @"<Version>0\.2\.0-test\.(\d+)</Version>");
        Assert.True(proof.Success && int.Parse(proof.Groups[1].Value) >= 14, "the proof is before 0.2.0-test.14");
        var needs = Regex.Match(project, "Include=\"living-legends\" Version=\"(?:&gt;|>)=1\\.3\\.0-test\\.(\\d+)\"");
        Assert.True(needs.Success && int.Parse(needs.Groups[1].Value) >= 5, "the proof's core dependency is before >=1.3.0-test.5");

        var contract = ReadModFile("integration", "CONTRACT.md");
        foreach (var text in new[] { "lies as the game's torch", "its middle and four corners" })
            Assert.Contains(text, contract);

        var commands = KilnCommands();
        Assert.Contains("1.3.0-test.5 fixes test.4", commands);
        Assert.Contains("rock or ground in the way at ", commands);
        // The camp kit moves on to test.6.
        Assert.DoesNotContain("after test.4)", commands);
        Assert.DoesNotContain("Core 1.3.0-test.5 (spec'd", commands);

        var unreleased = Unreleased();
        Assert.Contains("game's torch", unreleased);
        Assert.DoesNotMatch(new Regex(@"stands on the ground as its own model when you\s+drop it"), unreleased);
    }
}

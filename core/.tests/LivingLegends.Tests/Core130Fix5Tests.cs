using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kiln;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShapeKit;
using static LivingLegends.Tests.Core130Fix2Tests;

namespace LivingLegends.Tests;

// Core 1.3.0-test.7: what test.6 found wrong with camps in a game (spec: .modkit/specs/core-1.3-fix5/SPEC.md). New
// members are reached by name, so one the build hasn't made yet reads "missing: <what>".
public class Core130Fix5Tests
{
    const string TooSteep = "The ground here is too steep to unpack.";
    const string Health = "Destructible.maxHealth";

    // The health core sets on what the block places, or null when it leaves the look's own.
    static int? PlacedHealth(object spec)
    {
        var block = InvokeStatic(PipelineType, "ToBlock", [spec.GetType()], spec);
        if (block is null) Missing($"ItemPipeline.ToBlock({spec.GetType().Name}) returning a block");
        if (Member(block, "TweakPlaced") is not FieldValues tweaks || !tweaks.ContainsKey(Health)) return null;
        return int.Parse(tweaks[Health]!.ToString()!);
    }

    static object ModelBed(string name, params (string Name, object? Value)[] more) =>
        Spec(BedSpecType, [("Name", name), ("LooksLike", Mattress), ("DisplayName", name), ("Model", $"models/{name}.glb"),
            ("Icon", $"icons/{name}.png"), ("Lies", new SpotSpec { Y = 0.15 }), .. more]);

    // ---- Hits (rules 1 to 5)

    [Fact]
    public void PackPiecesGetTheMostHealth()
    {
        // The most a uint16 holds, whatever the piece starts from: the first hit then leaves it standing.
        Assert.Equal(65535, PlacedHealth(ModelProp("proof-tent", ("PackPiece", true))));
        Assert.Equal(65535, PlacedHealth(Prop("proof-campfire", Bonfire, ("PackPiece", true))));
        Assert.Equal(65535, PlacedHealth(ModelBed("proof-bedroll", ("PackPiece", true))));
        Assert.Equal(65535, PlacedHealth(Spec(BedSpecType, ("Name", "camp-cot"), ("LooksLike", Mattress), ("DisplayName", "Cot"), ("PackPiece", true))));

        // A piece whose recipe names a held light goes to Kiln as a copy of its spec, and stays a piece.
        var kiln = new FakeKiln();
        var pipeline = BlockPipeline(kiln);
        Registered(pipeline, Proof, Lantern());
        var recipe = new BlockRecipeSpec { Inputs = [("LegendsProof_Lantern", 1)] };
        Registered(pipeline, Proof, ModelProp("camp-tent", ("PackPiece", true), ("Recipe", recipe)));
        Registered(pipeline, Proof, ModelBed("camp-bag", ("PackPiece", true), ("Recipe", recipe)));
        Assert.Equal(65535, PlacedHealth(Assert.Single(kiln.Props).Prop));
        Assert.Equal(65535, PlacedHealth(Assert.Single(kiln.Beds).Bed));
    }

    [Fact]
    public void OtherPlacedThingsGetFurnitureStrength()
    {
        // Kiln starts a prop with a model of its own from a clay vase that has 1 health.
        Assert.Equal(50, PlacedHealth(ModelProp("lamp")));
        Assert.Equal(50, PlacedHealth(ModelBed("fine-bed")));
        // A copy of a game thing keeps that thing's own.
        Assert.Null(PlacedHealth(Prop("bonfire-copy", Bonfire)));
        Assert.Null(PlacedHealth(Bed("mattress-copy")));
    }

    [Fact]
    public void PackSaysWhichPieceIsntMarked()
    {
        var pipeline = (ItemPipeline)Pipeline(new FakeKiln());
        var log = new List<string>();
        SetMember(pipeline, "Log", (Action<string>)log.Add);
        Registered(pipeline, Proof, ModelProp("proof-tent", ("PackPiece", true)));
        Registered(pipeline, Proof, Bed("proof-bedroll"));
        Registered(pipeline, Proof, Prop(Pack));
        var (ok, message) = pipeline.Register(Proof, new PackSpec
        {
            Pack = Pack,
            Pieces = [new PieceSpec { Prop = "proof-tent" }, new PieceSpec { Prop = "proof-bedroll" }],
        });

        // Only told: a mod built against test.6 keeps its pack.
        Assert.True(ok, message);
        Assert.Equal([$"items: {Proof}:proof-bedroll is a piece of {Pack} but isn't marked PackPiece, so hits can break it"],
            log.Where(l => l.Contains("PackPiece", StringComparison.Ordinal)));
    }

    [Fact]
    public void ProofMarksItsPiecesAndHasALamp()
    {
        var code = ProofCode();
        foreach (var piece in new[] { "proof-tent", "proof-bedroll", "proof-campfire" })
            Assert.Contains("PackPiece = true", SpecBlock(code, piece));
        Assert.DoesNotContain("PackPiece", SpecBlock(code, Pack));

        // Something with a model of its own that is no piece of a camp, to hit in a game.
        var lamp = SpecBlock(code, "proof-lamp");
        Assert.Contains("Model = \"models/proof-lantern-ground.glb\"", lamp);
        Assert.DoesNotContain("PackPiece", lamp);
    }

    // ---- Plants and trees (rule 6)

    // The names the plant rule gets wrong, each tried as the template's name alone, as the name players read alone, as both
    // (as a placed thing has them) and in lower case.
    static List<string> Wrong(bool plant, params (string Template, string Shown)[] things)
    {
        var isScatter = MethodOf(TypeNamed("LivingLegends.RoomBox"), "IsScatter", typeof(string), typeof(string));
        return things.SelectMany(t => new[] { (t.Template, Shown: ""), (Template: "", t.Shown), t, (Template: t.Template.ToLowerInvariant(), Shown: t.Shown.ToLowerInvariant()) })
            .Where(n => (bool)isScatter.Invoke(null, [n.Template, n.Shown])! != plant)
            .Select(n => $"'{n.Template}' / '{n.Shown}'").ToList();
    }

    [Fact]
    public void TwigBushesAndPlantsLetACampUp()
    {
        Assert.Empty(Wrong(true,
            ("LootPickup_Material_Wood_Bush_Twigs_b", "Pickup Material Wood Bush Twigs B"),
            ("LootPickup_Material_Wood_BushLeafless_Twigs_a", "Pickup Material Wood Bush Leafless Twigs A"),
            ("Scatter_Loot_Grassland_Ripfern_01_c", "Scatter Grassland Ripfern"),
            ("Scatter_Loot_Grassland_Above_Bush_01_a", "Scatter Grassland Above Bush"),
            ("Scatter_Loot_Tall_Trees_Treefern_01_a", "Scatter Tall Trees Treefern"),
            ("Scatter_Loot_DeepWoods_Fog_GreenFogFlower_a_DEPRECATED", "Scatter Deep Woods Fog Green Fog Flower A"),
            ("Scatter_Loot_Greenhillzone_Stjohnswort_01_c_harvest", "Scatter Greenhillzone Stjohnswort 01 C Harvest"),
            ("Scatter_Loot_Steppes_Bush_02_twigs_leafless_d_axe", "Scatter Steppes Bush 02 Twigs Leafless D Axe")));
    }

    [Fact]
    public void TreesAndUnknownThingsBlockACamp()
    {
        Assert.Empty(Wrong(false,
            ("Scatter_Loot_Grassland_Above_Tree_01_e", "Scatter Grassland Above Tree"),
            ("Scatter_Loot_Grassland_Above_Tree_Stump_01_c", "Scatter Grassland Above Tree Stump"),
            ("Scatter_Loot_Tall_Trees_Above_Tree_01_a", "Scatter Tall Trees Above Tree"),
            ("Scatter_Loot_Wetland_Above_MangroveTree_01_a", "Scatter Wetland Above Mangrove Tree"),
            ("Scatter_Loot_Wetland_Above_Coconutpalm_01_c_bent1", "Scatter Wetland Above Coconutpalm 01 C Bent"),
            ("Scatter_Loot_Wetland_Above_Bambooplant_01_a", "Scatter Wetland Above Bambooplant"),
            ("Scatter_Loot_Coldheights_Above_Mountainpine_01_a", "Scatter Coldheights Above Mountainpine"),
            ("Scatter_Loot_Desert_Above_Cactus_01_a", "Scatter Desert Above Cactus"),
            // A name that fits neither blocks: a refusal is safe, going up through a tree is not.
            ("Scatter_Something_New_01", "Scatter Something New"),
            // Pickups that are no bush, and test.5's rock.
            ("LootPickup_Material_Wood_Logs", "Pickup Material Wood Logs"),
            ("LootPickup_Material_Wood_Twigs_Bundle", "Pickup Material Wood Twigs Bundle"),
            ("Destructible_Resource_Stone_Grassland", "Destructible Resource Stone Grassland")));
    }

    // ---- The ground (rule 8)

    [Fact]
    public void PiecesMayStandAMetreOffThePack()
    {
        (bool Ok, string Message) UnpackOn(double fire, List<string> log)
        {
            var (packs, _, _, lines) = CoreShapeKit.Camping();
            packs.Ground = (_, piece) => piece.Prop == "proof-campfire" ? 10.2 + fire : 10.2;
            var answer = packs.Unpack(Proof, Pack, "p1", 0, 10.2, 0, 0, false);
            log.AddRange(lines);
            return answer;
        }

        // 1 m exactly still counts, though 11.2 - 10.2 isn't quite 1 in doubles.
        foreach (var fine in new[] { 0.61, 1.0, -1.0 })
        {
            var (ok, message) = UnpackOn(fine, []);
            Assert.Equal((fine, true, message), (fine, ok, message));
        }
        foreach (var (steep, line) in new[] { (1.01, "1.01 m above the pack"), (-1.01, "1.01 m below the pack") })
        {
            var log = new List<string>();
            Assert.Equal((false, TooSteep), UnpackOn(steep, log));
            Assert.Contains(log, l => l.Contains($"piece 3 (proof-campfire) would stand on ground {line}", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void CornersMayBeAtLeastThreeQuartersOfAMetreOff()
    {
        var ray = MethodOf(TypeNamed("LivingLegends.RoomBox"), "Ray", typeof(double), typeof(double), typeof(double));
        object? Ray(double sampleGround) => ray.Invoke(null, [10.2, sampleGround, 13.0]);

        foreach (var ground in new[] { 10.81, 10.95, 9.45 }) Assert.NotNull(Ray(ground));
        foreach (var ground in new[] { 11.21, 9.19 }) Assert.Null(Ray(ground));
    }

    // ---- The fire in the ghost (rule 9)

    sealed record Part(List<Vector3> Points, List<Vector3> Normals, List<int> Corners, JsonElement Material);

    // One mesh of the proof's pack model by name, its node's transform applied.
    static Part MeshOf(JsonElement root, byte[] file, string name)
    {
        var blob = 28 + BitConverter.ToInt32(file, 12);
        var node = root.GetProperty("nodes").EnumerateArray().FirstOrDefault(n =>
            n.TryGetProperty("mesh", out var m) && root.GetProperty("meshes")[m.GetInt32()].GetProperty("name").GetString() == name);
        if (node.ValueKind == JsonValueKind.Undefined) Missing($"the mesh {name} in models/proof-pack.glb");
        var primitive = root.GetProperty("meshes")[node.GetProperty("mesh").GetInt32()].GetProperty("primitives")[0];

        (int Start, int Stride, int Count, int Kind) Rows(int index, int width)
        {
            var accessor = root.GetProperty("accessors")[index];
            var view = root.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()];
            int Of(JsonElement e, string field, int otherwise) => e.TryGetProperty(field, out var n) ? n.GetInt32() : otherwise;
            return (blob + Of(view, "byteOffset", 0) + Of(accessor, "byteOffset", 0), Of(view, "byteStride", width),
                accessor.GetProperty("count").GetInt32(), accessor.GetProperty("componentType").GetInt32());
        }
        List<Vector3> Vectors(string attribute)
        {
            var (start, stride, count, _) = Rows(primitive.GetProperty("attributes").GetProperty(attribute).GetInt32(), 12);
            return Enumerable.Range(0, count).Select(i => start + i * stride)
                .Select(at => new Vector3(BitConverter.ToSingle(file, at), BitConverter.ToSingle(file, at + 4), BitConverter.ToSingle(file, at + 8))).ToList();
        }

        const int UShort = 5123;
        var indices = primitive.GetProperty("indices").GetInt32();
        var (from, _, corners, kind) = Rows(indices, 0);
        var world = Local(node);
        return new Part(
            Vectors("POSITION").Select(p => Vector3.Transform(p, world)).ToList(),
            Vectors("NORMAL").Select(n => Vector3.TransformNormal(n, world)).ToList(),
            Enumerable.Range(0, corners).Select(i => kind == UShort ? BitConverter.ToUInt16(file, from + i * 2) : (int)BitConverter.ToUInt32(file, from + i * 4)).ToList(),
            root.GetProperty("materials")[primitive.GetProperty("material").GetInt32()]);
    }

    [Fact]
    public void GhostShowsTheFire()
    {
        var file = File.ReadAllBytes(Path.Combine(ProofFolder(), "models", "proof-pack.glb"));
        using var gltf = JsonDocument.Parse(file.AsMemory(20, BitConverter.ToInt32(file, 12)));
        using var cooked = JsonDocument.Parse(ProofFile("blocks", "proof-pack.materials.json"));
        var ring = MeshOf(gltf.RootElement, file, "proof-pack-fire-ring");
        var logs = MeshOf(gltf.RootElement, file, "proof-pack-fire-logs");

        foreach (var (name, part) in new[] { ("ring", ring), ("logs", logs) })
        {
            // Lit from the side it is seen from: each triangle's normals point the way its corners wind, and the whole
            // shape winds outwards (a closed shape that winds inwards has a negative volume).
            var volume = 0f;
            foreach (var t in part.Corners.Chunk(3))
            {
                var (a, b, c) = (part.Points[t[0]], part.Points[t[1]], part.Points[t[2]]);
                var facing = Vector3.Cross(b - a, c - a);
                Assert.True(t.All(i => Vector3.Dot(facing, part.Normals[i]) > 0), $"a triangle of the {name} at {a} has a normal pointing inwards");
                volume += Vector3.Dot(a, Vector3.Cross(b, c));
            }
            Assert.True(volume > 0, $"the {name} is inside out");

            Assert.True(part.Material.TryGetProperty("doubleSided", out var both) && both.GetBoolean(), $"the {name}'s material is drawn from one side only");
            // The game draws the cooked material, so the model was cooked again too.
            var material = $"proof-pack.{part.Material.GetProperty("name").GetString()}";
            Assert.True(cooked.RootElement.GetProperty("materials").TryGetProperty(material, out var made), $"{material} isn't cooked");
            Assert.True(made.TryGetProperty("doubleSided", out var cookedBoth) && cookedBoth.GetBoolean(), $"{material} is cooked one-sided");

            // Round the fire's spot, 3 m in front of the pack, and standing on the ground.
            Assert.InRange((part.Points.Min(p => p.X) + part.Points.Max(p => p.X)) / 2, -0.15f, 0.15f);
            Assert.InRange((part.Points.Min(p => p.Z) + part.Points.Max(p => p.Z)) / 2, 2.85f, 3.15f);
            Assert.InRange(part.Points.Min(p => p.Y), -0.02f, 0.02f);
        }
        Assert.InRange(ring.Points.Max(p => p.Y), 0.3f, 0.5f);
        Assert.InRange(ring.Points.Max(p => p.X) - ring.Points.Min(p => p.X), 0.9f, 1.4f);
        Assert.InRange(logs.Points.Max(p => p.Y), 1.8f, 2.2f);
        // Crossed logs lean, so they are wider than one upright post.
        Assert.InRange(logs.Points.Max(p => p.X) - logs.Points.Min(p => p.X), 0.4f, 1.2f);
        Assert.InRange(logs.Points.Max(p => p.Z) - logs.Points.Min(p => p.Z), 0.4f, 1.2f);
    }

    // ---- Unfill (rule 10)

    [Fact]
    public void UnfillTakesOnlyWhatFillPutIn()
    {
        var kept = Member(Make(TypeNamed("LivingLegends.LegendState")), "FilledTwigs");
        if (kept is null) Missing("LegendState.FilledTwigs, a count kept with the world");
        void Add(string player, int had, int put) => Invoke(kept, "Add", [typeof(string), typeof(int), typeof(int)], player, had, put);
        int? ToTakeBack(string player, int now) => (int?)Invoke(kept, "ToTakeBack", [typeof(string), typeof(int)], player, now);

        // No count (never filled, or lost): nothing is known to be fill's.
        Assert.Null(ToTakeBack("p1", 40));

        Add("p1", 10, 5);
        Assert.Equal(5, ToTakeBack("p1", 15));
        Assert.Equal(5, ToTakeBack("p1", 40));
        // Some were used up since: the player still keeps the 10 they had.
        Assert.Equal(2, ToTakeBack("p1", 12));
        Assert.Equal(0, ToTakeBack("p1", 10));
        Assert.Equal(0, ToTakeBack("p1", 3));
        Assert.Null(ToTakeBack("p2", 40));

        // Filled again before unfilling: what fill put in the first time isn't the player's own.
        Add("p1", 15, 3);
        Assert.Equal(8, ToTakeBack("p1", 18));

        // The world's save is JSON, and a restart comes between fill and unfill.
        kept = JsonSerializer.Deserialize(JsonSerializer.Serialize(kept, kept.GetType()), kept.GetType())!;
        Assert.Equal(8, ToTakeBack("p1", 18));

        Invoke(kept, "Forget", [typeof(string)], "p1");
        Assert.Null(ToTakeBack("p1", 18));

        var unfill = Body(SourceWith("Task<string> UnfillBag("), "Task<string> UnfillBag(");
        foreach (var text in new[] { "FilledTwigs.ToTakeBack(", "FilledTwigs.Forget(", "has no count of Twigs put in" })
            Assert.Contains(text, unfill);
        Assert.Contains("FilledTwigs.Add(", Body(SourceWith("Task<string> FillBag("), "Task<string> FillBag("));
        Assert.DoesNotContain("every Twigs", DescriptionOf(CommandThere("legends test unfill")));
    }

    // ---- Numbers and docs (rules 11 and 12)

    // The number after "-test.", 0 when the version isn't one, and past every test build for the release itself.
    static int TestNumber(Match version) =>
        !version.Success ? 0 : version.Groups[1].Success ? int.Parse(version.Groups[1].Value) : int.MaxValue;

    static string OneLine(string text) => Regex.Replace(text, @"\s+", " ");

    [Fact]
    public void DocsDescribeTheFifthFix()
    {
        var core = Regex.Match(VersionOfCore(), @"^1\.3\.0(?:-test\.(\d+))?$");
        Assert.InRange(TestNumber(core), 7, int.MaxValue);
        var project = ProofFile("LegendsItemsProof.csproj");
        var proof = Regex.Match(project, @"<Version>0\.2\.0-test\.(\d+)</Version>");
        Assert.InRange(TestNumber(proof), 16, int.MaxValue);
        // The proof sets PackPiece, which test.6 doesn't have.
        var needs = Regex.Match(project, "Include=\"living-legends\" Version=\"(?:&gt;|>)=1\\.3\\.0-test\\.(\\d+)\"");
        Assert.InRange(TestNumber(needs), 7, int.MaxValue);

        var contract = OneLine(ReadModFile("integration", "CONTRACT.md"));
        Assert.StartsWith("# Living Legends integration contract 1.5", contract);
        foreach (var text in new[] { "PackPiece", "65,535", "more than 1 m above or below the pack's spot", "Trees and stumps" })
            Assert.Contains(text, contract);
        Assert.DoesNotContain("0.6 m", contract);

        Assert.Contains("PackPiece", ReadModFile("integration", "api-surface.json"));

        var commands = KilnCommands();
        foreach (var text in new[] { "1.3.0-test.7 fixes test.6", "has no count of Twigs put in", "isn't marked PackPiece" })
            Assert.Contains(text, commands);
        Assert.DoesNotContain("takes every Twigs out", commands);

        var unreleased = OneLine(UnreleasedChangelog());
        foreach (var text in new[] { "twig bush", "Trees and stumps", "uneven ground", "first hit" })
            Assert.Contains(text, unreleased);
    }
}

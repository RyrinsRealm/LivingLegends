using System.Globalization;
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

namespace LivingLegends.Tests;

// Core 1.3.0-test.3: the fixes for what core 1.3.0-test.2 got wrong in a game (spec: .modkit/specs/core-1.3-fix2/SPEC.md).
// New types and members are reached by name, so one the build hasn't made yet reads "missing: <what>".
public class Core130Fix2Tests
{
    static readonly Guid LanternGuid = Guid.Parse("52423ab7-e2ff-440e-96d9-4cdb4fc10b8f");
    const string Torch = "Tool_Torch01";
    const string CampBed = "Prop_Decoration_Comfort1_T0_Bed_Cot";
    const string Pack = "proof-pack";
    const string NoRoom = "There's no room to unpack here.";

    static Type LightType => ApiType("HeldLightSpec");

    static object Light(params (string Name, object? Value)[] values) => Spec(LightType, values);

    static object Lantern(params (string Name, object? Value)[] more) =>
        Spec(ItemSpecType, [("Guid", LanternGuid), ("Name", "LegendsProof_Lantern"), ("LooksLike", Torch), ("DisplayName", "Proof Lantern 10"),
            ("Description", "A test lantern."), ("Model", "models/proof-lantern.glb"), ("Icon", "icons/proof-lantern.png"),
            ("Light", Light(("BurnSeconds", 1800), ("Vfx", "proof-light-10"))), .. more]);

    static object PartInline(object? part) => part is null ? null! : part.GetType().GetProperty("Inline") is { } inline ? inline.GetValue(part)! : part;

    static object VisualOf(object block)
    {
        var visual = PartInline(Member(block, "Visual"));
        if (visual is null) Missing("a VisualBlock in the block's Visual");
        return visual;
    }

    static ItemBlock ItemBlockOf(object spec)
    {
        var block = InvokeStatic(PipelineType, "ToBlock", [typeof(string), ItemSpecType], Proof, spec) as ItemBlock;
        if (block is null) Missing("ItemPipeline.ToBlock(string modId, ItemSpec spec) returning an ItemBlock");
        return block;
    }

    static string? VfxName(object visual) => ((VfxRef?)Member(visual, "Vfx"))?.Name;

    static void Refused(object pipeline, object spec, string field, FakeKiln kiln)
    {
        var asked = (kiln.Items.Count, kiln.ItemBlocks.Count);
        var (ok, message) = Register(pipeline, Proof, spec);
        Assert.False(ok, $"should be refused for {field}: {message}");
        Assert.Contains(" refused: ", message);
        Assert.Contains(field, message);
        Assert.Equal(asked, (kiln.Items.Count, kiln.ItemBlocks.Count)); // Kiln was never asked
    }

    static string ProofFolder() => Path.Combine(ModFolder(), "proof", "LegendsItemsProof");

    static string ProofCode() => string.Join("\n", Directory.GetFiles(ProofFolder(), "*.cs", SearchOption.AllDirectories)
        .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).Select(File.ReadAllText));

    static string ProofFile(params string[] parts)
    {
        var path = Path.Combine([ProofFolder(), .. parts]);
        if (!File.Exists(path)) Missing($"proof/LegendsItemsProof/{string.Join('/', parts)}");
        return File.ReadAllText(path);
    }

    // The proof's registration of the spec with that Name, up to the next registration.
    static string SpecBlock(string code, string name)
    {
        var at = code.IndexOf($"Name = \"{name}\"", StringComparison.Ordinal);
        if (at < 0) Missing($"the proof's spec with Name = \"{name}\"");
        var start = code.LastIndexOf("Legends.Items.Register(", at, StringComparison.Ordinal);
        var end = code.IndexOf("Legends.Items.Register(", at, StringComparison.Ordinal);
        return code[Math.Max(start, 0)..(end < 0 ? code.Length : end)];
    }

    // Every "new <Type> { A = 1, B = -0.5 }" in the text, its numbers by name (left out: 0) and its strings by name.
    static List<Dictionary<string, object>> Initializers(string text, string type)
    {
        var found = new List<Dictionary<string, object>>();
        foreach (Match m in Regex.Matches(text, $@"new {type}\s*\{{([^}}]*)\}}"))
        {
            var fields = new Dictionary<string, object>();
            foreach (Match f in Regex.Matches(m.Groups[1].Value, @"(\w+)\s*=\s*(?:""([^""]*)""|(-?\d+(?:\.\d+)?))"))
                fields[f.Groups[1].Value] = f.Groups[2].Success
                    ? f.Groups[2].Value
                    : double.Parse(f.Groups[3].Value, CultureInfo.InvariantCulture);
            found.Add(fields);
        }
        return found;
    }

    static double Number(Dictionary<string, object> fields, string name) => fields.TryGetValue(name, out var n) ? (double)n : 0;

    // A model's bounds in its own axes, node transforms applied, read from the .glb's JSON chunk (accessor min and max).
    static (Vector3 Min, Vector3 Max) Bounds(params string[] parts)
    {
        var path = Path.Combine([ProofFolder(), .. parts]);
        if (!File.Exists(path)) Missing($"proof/LegendsItemsProof/{string.Join('/', parts)}");
        var bytes = File.ReadAllBytes(path);
        using var gltf = JsonDocument.Parse(bytes.AsMemory(20, BitConverter.ToInt32(bytes, 12)));
        var root = gltf.RootElement;
        var nodes = root.GetProperty("nodes");
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));

        void Visit(int index, Matrix4x4 parent)
        {
            var node = nodes[index];
            var world = Local(node) * parent;
            if (node.TryGetProperty("mesh", out var mesh))
                foreach (var primitive in root.GetProperty("meshes")[mesh.GetInt32()].GetProperty("primitives").EnumerateArray())
                {
                    var accessor = root.GetProperty("accessors")[primitive.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
                    var (lo, hi) = (Vec(accessor.GetProperty("min")), Vec(accessor.GetProperty("max")));
                    for (var corner = 0; corner < 8; corner++)
                    {
                        var p = Vector3.Transform(new Vector3((corner & 1) == 0 ? lo.X : hi.X, (corner & 2) == 0 ? lo.Y : hi.Y, (corner & 4) == 0 ? lo.Z : hi.Z), world);
                        (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
                    }
                }
            if (node.TryGetProperty("children", out var children))
                foreach (var child in children.EnumerateArray()) Visit(child.GetInt32(), world);
        }

        var tops = root.TryGetProperty("scenes", out var scenes)
            ? scenes[root.TryGetProperty("scene", out var s) ? s.GetInt32() : 0].GetProperty("nodes").EnumerateArray().Select(n => n.GetInt32()).ToList()
            : Enumerable.Range(0, nodes.GetArrayLength()).ToList();
        foreach (var top in tops) Visit(top, Matrix4x4.Identity);
        if (min.X > max.X) Missing($"a mesh in proof/LegendsItemsProof/{string.Join('/', parts)}");
        return (min, max);
    }

    static Vector3 Vec(JsonElement a) => new(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle());

    // glTF's column-major matrix read in order is System.Numerics' row-vector matrix.
    static Matrix4x4 Local(JsonElement node)
    {
        if (node.TryGetProperty("matrix", out var m))
        {
            var v = m.EnumerateArray().Select(e => e.GetSingle()).ToArray();
            return new Matrix4x4(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13], v[14], v[15]);
        }
        var scale = node.TryGetProperty("scale", out var sc) ? Vec(sc) : Vector3.One;
        var turn = node.TryGetProperty("rotation", out var r)
            ? new Quaternion(r[0].GetSingle(), r[1].GetSingle(), r[2].GetSingle(), r[3].GetSingle())
            : Quaternion.Identity;
        var move = node.TryGetProperty("translation", out var t) ? Vec(t) : Vector3.Zero;
        return Matrix4x4.CreateScale(scale) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(move);
    }

    // The body of the method whose declaration has this text: its braces, or an expression body up to its semicolon.
    static string Body(string text, string declaration)
    {
        var at = text.IndexOf(declaration, StringComparison.Ordinal);
        if (at < 0) Missing($"a method {declaration.TrimEnd('(')}) in core's sources");
        var open = text.IndexOf('{', at);
        var arrow = text.IndexOf("=>", at, StringComparison.Ordinal);
        if (arrow >= 0 && (open < 0 || arrow < open)) return text[arrow..(text.IndexOf(";\n", arrow, StringComparison.Ordinal) + 1)];
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '{') depth++;
            else if (text[i] == '}' && --depth == 0) return text[open..(i + 1)];
        }
        Missing($"the end of {declaration}");
        return "";
    }

    static string SourceWith(string text)
    {
        var (_, found) = CoreSources().FirstOrDefault(s => s.Text.Contains(text, StringComparison.Ordinal));
        if (found is null) Missing($"a core source with {text}");
        return found;
    }

    // ---- The held light (rules 1 and 2)

    [Fact]
    public void HeldLightNamesALightOfItsOwnMod()
    {
        foreach (var added in new[] { "Vfx", "GroundModel" })
            if (LightType.GetProperty(added)?.SetMethod is null) Missing($"HeldLightSpec.{added} with a setter");
        foreach (var gone in new[] { "Radius", "Brightness", "Color" })
            Assert.Null(LightType.GetProperty(gone)); // its strength is the light block's, in the mod's data file

        Assert.Equal("proof-light-10", VfxName(VisualOf(ItemBlockOf(Lantern()))));
        var wall = ItemBlockOf(Lantern(("Light", Light(("Vfx", "game:Prop_Buildings_Lantern_01_A_Wall_On")))));
        Assert.Equal("game:Prop_Buildings_Lantern_01_A_Wall_On", VfxName(VisualOf(wall)));

        var kiln = new FakeKiln();
        var pipeline = BlockPipeline(kiln);
        foreach (var bad in new[] { "", "proof light", "other-mod:proof-light", "game:" })
            Refused(pipeline, Lantern(("Light", Light(("Vfx", bad)))), "Light.Vfx", kiln);
        Refused(pipeline, Lantern(("Light", Light(("Vfx", "proof-light-10"), ("GroundModel", "models/ground.fbx")))), "Light.GroundModel", kiln);
        var (ok, message) = Register(pipeline, Proof, Lantern());
        Assert.True(ok, message);
        Assert.Single(kiln.ItemBlocks);

        // A VFX core defines from code shows only from the next game start, so core defines none.
        Assert.Null(PipelineType.GetMethod("LightOf", [ItemSpecType]));
        var sources = AllSources();
        Assert.DoesNotContain("ItemPipeline.LightOf(", sources);
        Assert.DoesNotContain("LightName(", sources);
    }

    // ---- On the ground (rule 3)

    [Fact]
    public void HeldLightLiesOnTheGroundAsItsModel()
    {
        var standing = Lantern(("Light", Light(("Vfx", "proof-light-10"), ("GroundModel", "models/proof-lantern-ground.glb"))));
        if (InvokeStatic(PipelineType, "GroundOf", [typeof(string), ItemSpecType], Proof, standing) is not ItemBlock ground)
        {
            Missing("ItemPipeline.GroundOf(string modId, ItemSpec spec) returning an ItemBlock");
            return;
        }
        Assert.Equal("Proof Lantern 10", ground.Name);
        Assert.Equal("1", Member(ground, "Stack")?.ToString());
        foreach (var none in new[] { "Identity", "Tool", "Recipe" })
            Assert.Null(Member(ground, none)); // only a look: Kiln derives its id, and nobody holds, crafts or is given it
        var look = VisualOf(ground);
        Assert.Equal(BlockIds.Derive(Proof, "model", "models/proof-lantern-ground").ToString(), (string?)Member(look, "Model"));
        Assert.Equal("icons/proof-lantern.png", (string?)Member(look, "Icon"));
        foreach (var none in new[] { "Vfx", "Like", "Dropped" })
            Assert.Null(Member(look, none));

        // Without a ground model of its own it lies as the item's own model.
        var plain = (ItemBlock)InvokeStatic(PipelineType, "GroundOf", [typeof(string), ItemSpecType], Proof, Lantern())!;
        Assert.Equal(BlockIds.Derive(Proof, "model", "models/proof-lantern").ToString(), (string?)Member(VisualOf(plain), "Model"));

        Assert.Equal("LegendsProof_Lantern_Ground", InvokeStatic(PipelineType, "GroundName", [ItemSpecType], standing));
        Assert.Equal("LegendsProof_Lantern_Ground", Member(VisualOf(ItemBlockOf(standing)), "Dropped")?.ToString());

        // The ground item is defined before the item that names it.
        var send = Body(SourceWith("uint SendItemBlock("), "uint SendItemBlock(");
        var groundAt = send.IndexOf("GroundOf(", StringComparison.Ordinal);
        Assert.Contains("GroundOf(", send);
        Assert.True(groundAt < send.IndexOf("ToBlock(", StringComparison.Ordinal));
    }

    // ---- The proof's lanterns (rules 4 and 7)

    [Fact]
    public void ProofHasThreeLanternStrengthsInItsDataFile()
    {
        var lights = ProofFile("blocks", "proof-lights.json");
        using var blocks = JsonDocument.Parse(lights, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        if (!blocks.RootElement.TryGetProperty("vfx", out var vfx)) Missing("\"vfx\" in proof/LegendsItemsProof/blocks/proof-lights.json");

        var code = ProofCode();
        foreach (var (radius, brightness, name, guid) in new[]
                 {
                     (10, 2, "LegendsProof_Lantern", "52423ab7-e2ff-440e-96d9-4cdb4fc10b8f"),
                     (14, 3, "LegendsProof_Lantern14", "46dddbf0-3a0c-4a5c-ab65-3c3bd1848073"),
                     (18, 4, "LegendsProof_Lantern18", "11f9fd31-37f4-41a8-abc9-aea1fe2f592f"),
                 })
        {
            if (!vfx.TryGetProperty($"proof-light-{radius}", out var block) || !block.TryGetProperty("light", out var light))
            {
                Missing($"the light block proof-light-{radius} in blocks/proof-lights.json");
                return;
            }
            Assert.Equal(radius, light.GetProperty("radius").GetDouble());
            Assert.Equal(brightness, light.GetProperty("brightness").GetDouble());
            Assert.Equal("#ffa040", light.GetProperty("color").GetString()?.ToLowerInvariant());
            Assert.Equal(0.1, light.GetProperty("flicker").GetDouble(), 3);
            Assert.Equal(0.5, light.GetProperty("fadeIn").GetDouble(), 3);
            Assert.Equal(0.5, light.GetProperty("fadeOut").GetDouble(), 3);

            var spec = SpecBlock(code, name);
            foreach (var text in new[]
                     {
                         guid, $"DisplayName = \"Proof Lantern {radius}\"", $"Vfx = \"proof-light-{radius}\"", "LooksLike = \"Tool_Torch01\"",
                         "Model = \"models/proof-lantern.glb\"", "GroundModel = \"models/proof-lantern-ground.glb\"", "BurnSeconds = 1800",
                     })
                Assert.Contains(text, spec);
        }

        // Upright, its origin at its base, so it stands on the ground.
        var (min, max) = Bounds("models", "proof-lantern-ground.glb");
        Assert.InRange(min.Y, -0.02f, 0.02f);
        Assert.InRange(max.Y, 0.2f, 0.6f);
        Assert.Contains("\"name\": \"models/proof-lantern-ground\"", ProofFile("assets", "cook.json"));
        Assert.Contains("proof-lantern-ground.glb", ProofFile("models-src", "lanterns.py"));

        // The belt is out until a Kiln draws places of your own on this game build.
        Assert.DoesNotContain("BodyPlaces.", code);
        Assert.DoesNotContain("[Command(\"proof belt\"", code);
        Assert.DoesNotContain(Directory.GetFiles(Path.Combine(ProofFolder(), "blocks"), "*.json"), f => File.ReadAllText(f).Contains("\"bodyPlaces\""));
    }

    // ---- The hip (rules 5 and 6)

    [Fact]
    public void HipCallsKilnOnlyFromCoresTick()
    {
        var parts = SourceWith("bool AttachAtHip(");
        // Kiln ended a hold made inside the proof's command with NotOwner; these run inside another mod's call.
        foreach (var declaration in new[] { "bool AttachAtHip(", "bool DetachFromHip(" })
        {
            var body = Body(parts, declaration);
            foreach (var call in new[] { "HipHold.Hang(", "Attachments.", "Spawn.", ".End()" })
                Assert.DoesNotContain(call, body);
        }

        var keep = Body(parts, "void KeepHip(");
        Assert.DoesNotContain("if (Legends.Hip.All.Count == 0) return;", keep); // a hold to end outlives the last entry
        var hangers = new List<string>();
        for (var at = parts.IndexOf("HipHold.Hang(", StringComparison.Ordinal); at >= 0; at = parts.IndexOf("HipHold.Hang(", at + 1, StringComparison.Ordinal))
        {
            var declared = Regex.Matches(parts[..at], @"^    [^\s/][^\n;=]*?\b(\w+)\([^\n;]*\)\s*$", RegexOptions.Multiline).LastOrDefault();
            if (declared is not null) hangers.Add(declared.Groups[1].Value);
        }
        // KeepHip hangs the hold itself or through a method it calls.
        Assert.True(keep.Contains("HipHold.Hang(", StringComparison.Ordinal) || hangers.Any(h => h != "KeepHip" && keep.Contains($"{h}(", StringComparison.Ordinal)));

        var sources = AllSources();
        Assert.Contains(" hung on ", sources);
        Assert.Contains("from core's tick", sources);
    }

    [Fact]
    public void HipCommandSaysWhatKilnHolds()
    {
        var report = MethodOf(ApiType("HipModels"), "Report", typeof(string), typeof(string), typeof(EntityId), typeof(string),
            typeof((double, double, double)?), typeof((double, double, double)?));
        var me = new EntityId(7);
        string Line(string status, (double, double, double)? prop, (double, double, double)? you) =>
            (string)report.Invoke(null, [Proof, "proof-lantern-hip", me, status, prop, you])!;

        var head = $"hip: {Proof}:proof-lantern-hip on {me}: ";
        Assert.Equal($"{head}Active; prop at 1.5,2,3; you at 1,1,3; 1.12 m apart", Line("Active", (1.5, 2, 3), (1, 1, 3)));
        Assert.Equal($"{head}Ended: NotOwner; prop at unknown; you at 1,1,3", Line("Ended: NotOwner", null, (1, 1, 3)));
        Assert.Equal($"{head}asked, not hung yet; prop at unknown; you at unknown", Line("asked, not hung yet", null, null));
        Assert.Equal($"{head}Pending; prop at 1.23,0.5,10; you at 1.23,0.5,12; 2 m apart", Line("Pending", (1.234567, 0.5, 10), (1.234567, 0.5, 12)));

        var hip = CommandThere("legends hip");
        Assert.NotEqual("Admin", PermissionOf(hip));
        Assert.Contains("HipModels.Report(", AllSources());
    }

    // ---- Camps (rules 9 to 12)

    sealed class FakeWorld
    {
        public readonly List<(string ModId, string Piece, string Pack, double X, double Y, double Z, double Facing)> Placed = [];
        public readonly List<(string ModId, string Prop, double X, double Y, double Z)> Removed = [];
        public readonly List<(string Player, string ModId, string Pack)> Given = [];
        public string? Stuck;
        public bool Gives = true;

        public bool Place(string modId, string piece, string pack, double x, double y, double z, double facing)
        {
            Placed.Add((modId, piece, pack, x, y, z, facing));
            return true;
        }

        public bool RemoveAt(string modId, string prop, double x, double y, double z)
        {
            if (prop == Stuck) return false;
            Removed.Add((modId, prop, x, y, z));
            return true;
        }

        public bool GiveBack(string player, string modId, string pack)
        {
            if (!Gives) return false;
            Given.Add((player, modId, pack));
            return true;
        }
    }

    // The proof's camp: a tent, a bedroll 0.2 m into it and a campfire 4 m in front.
    static (CampPacks Packs, List<Camp> Camps, FakeWorld World, List<string> Log) Camping(Func<PackPlace, string?>? check = null,
        Action<Camp>? packedUp = null)
    {
        var pipeline = (ItemPipeline)Pipeline(new FakeKiln());
        Registered(pipeline, Proof, ModelProp("proof-tent"));
        Registered(pipeline, Proof, Bed("proof-bedroll"));
        Registered(pipeline, Proof, Prop("proof-campfire", Bonfire));
        Registered(pipeline, Proof, Prop(Pack, Banner, ("OutsideBase", true)));
        var (ok, message) = pipeline.Register(Proof, new PackSpec
        {
            Pack = Pack,
            Pieces = [new PieceSpec { Prop = "proof-tent" }, new PieceSpec { Prop = "proof-bedroll", Z = 0.2 }, new PieceSpec { Prop = "proof-campfire", Z = 4 }],
            Check = check,
            PackedUp = packedUp,
        });
        Assert.True(ok, message);
        var world = new FakeWorld();
        var camps = new List<Camp>();
        var log = new List<string>();
        var packs = new CampPacks(pipeline, camps, world.Place, world.RemoveAt, world.GiveBack) { Log = log.Add };
        return (packs, camps, world, log);
    }

    static (bool Ok, string Message) PackUp(CampPacks packs, string player) => Answer(Invoke(packs, "PackUp", [typeof(string)], player));

    static (bool Ok, string Message) PackUp(CampPacks packs, Camp camp, string player) =>
        Answer(Invoke(packs, "PackUp", [typeof(Camp), typeof(string)], camp, player));

    static List<string> Watch(CampPacks packs) => ((IEnumerable<string>)Invoke(packs, "Watch", [])!).ToList();

    [Fact]
    public void CampPacksUpByPromptOrCommand()
    {
        Camp? told = null;
        var (packs, camps, world, log) = Camping(packedUp: camp => told = camp);
        Assert.True(packs.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false).Ok);
        var before = world.Removed.Count;

        var line = $"packs: {Proof}:{Pack} packed up by p1: 3 pieces taken up";
        Assert.Equal((true, line), PackUp(packs, "p1"));
        Assert.Equal(new[] { "proof-bedroll", "proof-campfire", "proof-tent" }, world.Removed.Skip(before).Select(r => r.Prop).Order());
        Assert.Equal(("p1", Proof, Pack), world.Given.Last());
        Assert.Empty(camps);
        Assert.Contains(line, log);
        if (told is null) Missing("PackedUp called with the camp");
        Assert.Equal((false, "You have no camp to pack up."), PackUp(packs, "p1"));

        // Only the camp's own player packs it up, and nothing changes otherwise.
        Assert.True(packs.Unpack(Proof, Pack, "p2", 50, 0, 50, 0, false).Ok);
        var theirs = Assert.Single(camps);
        var (removed, given) = (world.Removed.Count, world.Given.Count);
        Assert.Equal((false, "This camp isn't yours to pack up."), PackUp(packs, theirs, "p1"));
        Assert.Equal((removed, given, 3), (world.Removed.Count, world.Given.Count, theirs.Pieces.Count));

        // A piece that won't come up keeps the camp, and no pack is given until every piece is up.
        world.Stuck = "proof-bedroll";
        Assert.Equal((false, "Part of this camp won't pack up yet."), PackUp(packs, "p2"));
        Assert.Contains($"packs: {Proof}:{Pack} not packed up for p2: proof-bedroll would not come up", log);
        Assert.Equal(["proof-bedroll"], Assert.Single(camps).Pieces.Select(p => p.Prop));
        Assert.Equal(given, world.Given.Count);

        world.Stuck = null;
        world.Gives = false;
        Assert.Equal((false, "The pack couldn't be put in your bag."), PackUp(packs, "p2"));
        Assert.Empty(Assert.Single(camps).Pieces);
        world.Gives = true;
        Assert.Equal((true, $"packs: {Proof}:{Pack} packed up by p2: 0 pieces taken up"), PackUp(packs, "p2"));
        Assert.Equal(("p2", Proof, Pack), world.Given.Last());
        Assert.Empty(camps);

        var command = CommandThere("legends camps pack");
        Assert.Equal("Admin", PermissionOf(command));
        Assert.Contains("legends camps pack [player name]", DescriptionOf(command));
        var sources = AllSources();
        foreach (var text in new[] { "Offers.TryAdd(", "\"Pack up\"", "packs: pack-up prompt on ", "packs: no pack-up prompt on ", "Legends.Packs.PackUp(" })
            Assert.Contains(text, sources);
    }

    [Fact]
    public void UnpackChecksRoomBeforeAnyPiece()
    {
        var (packs, _, world, log) = Camping();
        var asked = new List<(string ModId, CampPiece Piece, int Placed, int Removed)>();
        Func<CampPiece, (bool?, string)> answer = _ => (true, "");
        SetMember(packs, "Room", (Func<string, CampPiece, (bool?, string)>)((modId, piece) =>
        {
            asked.Add((modId, piece, world.Placed.Count, world.Removed.Count));
            return answer(piece);
        }));

        answer = piece => piece.Prop == "proof-campfire" ? (false, "rock") : (true, "");
        Assert.Equal((false, NoRoom), packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false));
        Assert.Equal(3, asked.Count);
        Assert.All(asked, a => Assert.Equal((Proof, 0), (a.ModId, a.Placed))); // every piece asked before any goes down
        Assert.Equal(Pack, world.Removed[0].Prop); // after the pack itself is taken up
        Assert.True(asked[0].Removed >= 1);
        var fire = asked[2].Piece;
        Assert.Equal(("proof-campfire", 10.0, 24.0), (fire.Prop, Math.Round(fire.X, 3), Math.Round(fire.Z, 3)));
        Assert.Empty(world.Placed);
        Assert.Equal(("p1", Proof, Pack), Assert.Single(world.Given));
        Assert.Contains($"packs: {Proof}:{Pack} not unpacked for p1: no room for piece 3 (proof-campfire): rock", log);
        Assert.Empty(packs.Of(Proof));

        // Kiln not being able to tell, or the check throwing, refuses too.
        asked.Clear();
        answer = _ => (null, "ground not loaded");
        Assert.Equal((false, NoRoom), packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false));
        Assert.Contains($"packs: {Proof}:{Pack} not unpacked for p1: Kiln can't tell whether piece 1 (proof-tent) has room: ground not loaded", log);
        answer = _ => throw new InvalidOperationException("no world step");
        Assert.Equal((false, NoRoom), packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false));
        Assert.Contains($"packs: {Proof}:{Pack} not unpacked for p1: Kiln can't tell whether piece 1 (proof-tent) has room: no world step", log);
        Assert.Empty(world.Placed);
        Assert.Equal(3, world.Given.Count);

        asked.Clear();
        answer = _ => (true, "");
        Assert.True(packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false).Ok);
        Assert.Equal(3, asked.Count);
        Assert.All(asked, a => Assert.Equal(0, a.Placed));
        Assert.Equal(3, world.Placed.Count);

        // The mod's own Check refuses first, and then nobody asks Kiln about room.
        var (refusing, _, _, _) = Camping(check: _ => "You already have a camp set up.");
        var never = 0;
        SetMember(refusing, "Room", (Func<string, CampPiece, (bool?, string)>)((_, _) => { never++; return (true, ""); }));
        Assert.Equal((false, "You already have a camp set up."), refusing.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        Assert.Equal(0, never);

        var sources = AllSources();
        foreach (var text in new[] { "Legends.Packs.Room", "RoomBox.Around(", "Queries.CheckBodyPlacement(", "Build.PropsOverlapping(", "Build.CheckPlacement(" })
            Assert.Contains(text, sources);
    }

    [Fact]
    public void RoomBoxTurnsWithThePiece()
    {
        var around = MethodOf(TypeNamed("LivingLegends.RoomBox"), "Around", typeof(IReadOnlyList<BoxSpec>), typeof(double));
        (double X, double Z, double HalfWidth, double HalfDepth, double Bottom, double Height) Box(double facing, params BoxSpec[] boxes)
        {
            var box = around.Invoke(null, [boxes.ToList(), facing])!;
            double At(string item) => Math.Round((double)Member(box, item)!, 3);
            return (At("Item1"), At("Item2"), At("Item3"), At("Item4"), At("Item5"), At("Item6"));
        }

        BoxSpec[] tent =
        [
            new BoxSpec { X = 0, Y = 1, Z = -1.75, Width = 3, Height = 2, Depth = 0.1 },
            new BoxSpec { X = 1.3, Y = 0.5, Z = 0, Width = 0.4, Height = 1, Depth = 3.5 },
        ];
        Assert.Equal((0.0, -0.025, 1.5, 1.775, 0.0, 2.0), Box(0, tent));
        // Turned as CampPacks turns an offset: x' = x cos f + z sin f, z' = -x sin f + z cos f.
        Assert.Equal((-0.025, 0.0, 1.775, 1.5, 0.0, 2.0), Box(90, tent));
        Assert.Equal((0.0, 0.025, 1.5, 1.775, 0.0, 2.0), Box(180, tent));
        Assert.Equal((0.0, 0.0, 1.414, 1.414, 0.0, 1.0), Box(45, new BoxSpec { Width = 2, Height = 1, Depth = 2, Y = 0.5 }));
        Assert.Equal((0.0, 0.0, 0.5, 0.5, 1.5, 1.0), Box(0, new BoxSpec { Width = 1, Height = 1, Depth = 1, Y = 2 }));

        // Kiln's body box: each half 0.05 to 8 m, the height 0.05 to 16 m.
        Assert.Equal((0.0, 0.0, 0.05, 0.05, 0.0, 0.05), Box(0, new BoxSpec { Width = 0.02, Height = 0.01, Depth = 0.02, Y = 0.005 }));
        Assert.Equal((0.0, 0.0, 8.0, 8.0, 0.0, 16.0), Box(0, new BoxSpec { Width = 20, Height = 20, Depth = 20, Y = 10 }));
    }

    [Fact]
    public void CampsSayWhichPiecesStand()
    {
        var (packs, _, _, _) = Camping();
        Assert.True(packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 90, false).Ok);
        SetMember(packs, "Stands", (Func<string, CampPiece, bool?>)((_, piece) => piece.Prop switch
        {
            "proof-campfire" => false,
            "proof-bedroll" => null,
            _ => true,
        }));
        Assert.Equal(["camps: 1", $"{Proof}:{Pack} for p1 at 10,0,20 facing 90, outside a base: proof-tent (stands), proof-bedroll (can't tell), proof-campfire (gone)"],
            packs.List().Split('\n'));

        // Told once, the first time it is found gone in the first minute after unpacking.
        var (watched, _, _, _) = Camping();
        Assert.True(watched.Unpack(Proof, Pack, "p1", 10, 0, 20, 90, false).Ok);
        var fireGone = false;
        SetMember(watched, "Stands", (Func<string, CampPiece, bool?>)((_, piece) => !(fireGone && piece.Prop == "proof-campfire")));
        Assert.Empty(Watch(watched));
        fireGone = true;
        Assert.Equal([$"packs: {Proof}:{Pack}'s proof-campfire for p1 at 14,0,20 is gone 2 s after unpacking"], Watch(watched));
        Assert.Empty(Watch(watched));

        var (later, _, _, _) = Camping();
        Assert.True(later.Unpack(Proof, Pack, "p2", 0, 0, 0, 0, false).Ok);
        var tentGone = false;
        SetMember(later, "Stands", (Func<string, CampPiece, bool?>)((_, piece) => !(tentGone && piece.Prop == "proof-tent")));
        for (var second = 1; second <= 60; second++) Assert.Empty(Watch(later));
        tentGone = true;
        Assert.Empty(Watch(later)); // past its first minute

        var sources = AllSources();
        Assert.Contains("Legends.Packs.Stands", sources);
        Assert.Contains("Legends.Packs.Watch()", sources);
    }

    // ---- The proof's camp (rules 13 and 14)

    [Fact]
    public void ProofPackIsARolledBundle()
    {
        var pack = SpecBlock(ProofCode(), Pack);
        Assert.Contains("Model = \"models/proof-pack.glb\"", pack);
        Assert.Contains("Icon = \"icons/proof-pack.png\"", pack);
        Assert.True(File.Exists(Path.Combine(ProofFolder(), "icons", "proof-pack.png")));
        Assert.Contains("\"name\": \"models/proof-pack\"", ProofFile("assets", "cook.json"));
        var scripts = Directory.GetFiles(Path.Combine(ProofFolder(), "models-src"), "*.py").Select(File.ReadAllText);
        Assert.Contains(scripts, s => s.Contains("proof-pack.glb", StringComparison.Ordinal));

        // Knee high and small, sitting on the ground.
        var (min, max) = Bounds("models", "proof-pack.glb");
        var size = max - min;
        Assert.InRange(min.Y, -0.02f, 0.02f);
        Assert.InRange(size.Y, 0.3f, 0.6f);
        Assert.InRange(Math.Max(size.X, size.Z), 0.1f, 1.2f);
    }

    [Fact]
    public void ProofTentFitsAGameSizedBag()
    {
        var code = ProofCode();
        var bag = SpecBlock(code, "proof-bedroll");
        Assert.Contains($"LooksLike = \"{CampBed}\"", bag);
        Assert.Contains("Model = \"models/proof-bedroll.glb\"", bag);

        // The game's bed: 2 by 6 half-metre blocks.
        var (bagMin, bagMax) = Bounds("models", "proof-bedroll.glb");
        var bagSize = bagMax - bagMin;
        var alongZ = bagSize.Z >= bagSize.X;
        Assert.InRange(Math.Min(bagSize.X, bagSize.Z), 0.95f, 1.05f);
        Assert.InRange(Math.Max(bagSize.X, bagSize.Z), 2.95f, 3.05f);
        Assert.InRange(bagSize.Y, 0.02f, 0.3f);

        var (tentMin, tentMax) = Bounds("models", "proof-tent.glb");
        Assert.InRange(tentMax.Z - tentMin.Z, 3.5f, 3.8f);
        Assert.InRange(tentMax.Y - tentMin.Y, 2.0f, 2.4f);

        var boxes = Initializers(SpecBlock(code, "proof-tent"), "BoxSpec")
            .Select(b => (Number(b, "X"), Number(b, "Y"), Number(b, "Z"), Number(b, "Width"), Number(b, "Height"), Number(b, "Depth")))
            .Order().ToList();
        Assert.Equal(new[]
        {
            (-1.3, 0.5, 0.0, 0.4, 1.0, 3.5), (0.0, 1.03, -1.75, 3.0, 2.06, 0.1), (0.0, 2.0, 0.0, 2.0, 0.12, 3.5), (1.3, 0.5, 0.0, 0.4, 1.0, 3.5),
        }, boxes);

        var pieces = Initializers(code, "PieceSpec").Where(p => p.ContainsKey("Prop"))
            .GroupBy(p => (string)p["Prop"]).ToDictionary(g => g.Key, g => g.First());
        foreach (var prop in new[] { "proof-tent", "proof-bedroll", "proof-campfire" })
            if (!pieces.ContainsKey(prop)) Missing($"a PieceSpec for {prop} in the proof's pack");
        Assert.Equal((0.0, 0.0, 0.0, 0.0), (Number(pieces["proof-tent"], "X"), Number(pieces["proof-tent"], "Y"), Number(pieces["proof-tent"], "Z"), Number(pieces["proof-tent"], "Facing")));
        Assert.Equal((-0.6, 0.0, -0.15), (Number(pieces["proof-bedroll"], "X"), Number(pieces["proof-bedroll"], "Y"), Number(pieces["proof-bedroll"], "Z")));
        // Along the tent's length, whichever way the bag's model runs.
        Assert.Contains(Number(pieces["proof-bedroll"], "Facing"), alongZ ? new[] { 0.0, 180.0 } : new[] { 90.0, 270.0 });
        Assert.Equal((0.0, 0.0, 4.3, 0.0), (Number(pieces["proof-campfire"], "X"), Number(pieces["proof-campfire"], "Y"), Number(pieces["proof-campfire"], "Z"), Number(pieces["proof-campfire"], "Facing")));
    }

    // ---- Numbers and docs (rules 15 and 16)

    [Fact]
    public void DocsDescribeTheSecondFix()
    {
        var core = VersionOfCore();
        Assert.StartsWith("1.3.0", core);
        Assert.DoesNotContain(core, new[] { "1.3.0-test.1", "1.3.0-test.2" });

        var project = ProofFile("LegendsItemsProof.csproj");
        Assert.DoesNotContain("<Version>0.2.0-test.10</Version>", project);
        Assert.Matches(new Regex("<Version>0\\.2\\.0-test\\.[0-9]+</Version>"), project);
        Assert.Matches(new Regex("Include=\"living-legends\" Version=\"(&gt;|>)=1\\.3\\.0-test\\.3\""), project);
        Assert.DoesNotContain("Visuals", Regex.Match(project, "<KilnServices>(.*)</KilnServices>").Groups[1].Value);

        var contract = ReadModFile("integration", "CONTRACT.md");
        foreach (var text in new[] { "Vfx = \"", "GroundModel", "_Ground", "point light", "Pack up", "legends camps pack" })
            Assert.Contains(text, contract);

        var commands = KilnCommands();
        foreach (var text in new[] { "`legends hip`", "legends camps pack [player name]", "1.3.0-test.3", "from core's tick", " is gone ", "(stands)" })
            Assert.Contains(text, commands);
        Assert.DoesNotContain("| `proof belt", commands);

        var surface = ReadModFile("integration", "api-surface.json");
        foreach (var text in new[] { "string Vfx { get; set; }", "string GroundModel { get; set; }", "PackUp(string playerKey)" })
            Assert.Contains(text, surface);
        Assert.DoesNotContain("double Radius { get; set; }", surface);

        var changelog = ReadModFile("CHANGELOG.md");
        var start = changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal);
        if (start < 0) Missing("## [Unreleased] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        var unreleased = end < 0 ? changelog[start..] : changelog[start..end];
        foreach (var text in new[] { "HeldLightSpec.Vfx", "Pack up" })
            Assert.Contains(text, unreleased);
    }
}

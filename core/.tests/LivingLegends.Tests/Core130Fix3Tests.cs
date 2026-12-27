using System.Collections;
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
using static LivingLegends.Tests.Core130Fix2Tests;

namespace LivingLegends.Tests;

// Core 1.3.0-test.4: the fixes for what core 1.3.0-test.3 got wrong in a game (spec: .modkit/specs/core-1.3-fix3/SPEC.md).
// New types and members are reached by name, so one the build hasn't made yet reads "missing: <what>".
public class Core130Fix3Tests
{
    const string Pack = "proof-pack";
    const string NoRoom = "There's no room to unpack here.";
    const string TooSteep = "The ground here is too steep to unpack.";
    const string CantCheck = "Couldn't check for room here; try again.";
    const string HipPart = "proof-hip-lantern";

    static JsonDocument Json(string text) =>
        JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

    static object PropBlock(object spec)
    {
        var block = InvokeStatic(PipelineType, "ToBlock", [PropSpecType], spec);
        if (block is null) Missing("a PropBlock from ItemPipeline.ToBlock(PropSpec)");
        return block;
    }

    static object Size(double width, double height, double depth) =>
        Spec(ApiType("SizeSpec"), ("Width", width), ("Height", height), ("Depth", depth));

    static List<(string PlayerKey, bool Ok, string Message)> Retry(CampPacks packs) =>
        ((IEnumerable<(string, bool, string)>)Invoke(packs, "Retry", [])!).ToList();

    static string Unreleased()
    {
        var changelog = ReadModFile("CHANGELOG.md");
        var start = changelog.IndexOf("## [Unreleased]", StringComparison.Ordinal);
        if (start < 0) Missing("## [Unreleased] in CHANGELOG.md");
        var end = changelog.IndexOf("\n## [", start + 1, StringComparison.Ordinal);
        return end < 0 ? changelog[start..] : changelog[start..end];
    }

    // ---- The pack's placing box (rule 1)

    [Fact]
    public void PackPlacingBoxCoversTheCamp()
    {
        if (PropSpecType.GetProperty("PlacingSize")?.SetMethod is null) Missing("PropSpec.PlacingSize with a setter");

        // The game's ghost goes red wherever this box isn't free; Kiln centres it on the pack.
        var pack = PropBlock(Prop(Pack, Banner, ("OutsideBase", true), ("PlacingSize", Size(3.4, 3, 7.4))));
        var placement = PartInline(Member(pack, "Placement"));
        if (placement is null) Missing("a PlacementBlock on a prop with a PlacingSize");
        Assert.Equal<object>(new Vector3(3.4f, 3, 7.4f), Member(placement, "Size")!);
        Assert.Equal<object>(false, Member(placement, "InBase")!);

        var sizeOnly = PartInline(Member(PropBlock(Prop(Pack, Banner, ("PlacingSize", Size(1, 0.5, 2)))), "Placement"));
        if (sizeOnly is null) Missing("a PlacementBlock on a prop with only a PlacingSize");
        Assert.Equal<object>(new Vector3(1, 0.5f, 2), Member(sizeOnly, "Size")!);
        Assert.Null(Member(PropBlock(Prop(Pack)), "Placement"));

        var kiln = new FakeKiln();
        var pipeline = Pipeline(kiln);
        var tries = 0;
        foreach (var bad in new[] { 0, -1, 32.5, double.NaN })
            foreach (var (field, size) in new[] { ("Width", Size(bad, 1, 1)), ("Height", Size(1, bad, 1)), ("Depth", Size(1, 1, bad)) })
            {
                var (ok, message) = Register(pipeline, Proof, Prop($"camp-pack-{++tries}", Banner, ("PlacingSize", size)));
                Assert.False(ok, $"should be refused for PlacingSize.{field} {bad}: {message}");
                Assert.Contains($"PlacingSize.{field}", message);
            }
        Assert.Empty(kiln.Props); // Kiln was never asked
        var (fits, why) = Register(pipeline, Proof, Prop("camp-pack-big", Banner, ("PlacingSize", Size(32, 32, 32))));
        Assert.True(fits, why);
    }

    // ---- Each piece on its own ground (rule 2)

    [Fact]
    public void UnpackSetsEachPieceOnItsOwnGround()
    {
        var (packs, camps, world, log) = Camping();
        var grounds = new Dictionary<string, double?> { ["proof-tent"] = 0.2, ["proof-bedroll"] = -0.6, ["proof-campfire"] = 0.6 };
        var groundAsked = new List<(string ModId, string Prop, double X, double Z)>();
        if (typeof(CampPacks).GetProperty("Ground")?.SetMethod is null) Missing("CampPacks.Ground with a setter");
        SetMember(packs, "Ground", (Func<string, CampPiece, double?>)((modId, piece) =>
        {
            groundAsked.Add((modId, piece.Prop, Math.Round(piece.X, 3), Math.Round(piece.Z, 3)));
            return grounds[piece.Prop];
        }));
        var roomSaw = new List<(string Prop, double Y)>();
        SetMember(packs, "Room", (Func<string, CampPiece, (bool?, string)>)((_, piece) =>
        {
            roomSaw.Add((piece.Prop, Math.Round(piece.Y, 3)));
            return (true, "");
        }));

        // 0.6 m up or down is still a gentle hillside.
        var (ok, message) = packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false);
        Assert.True(ok, message);
        Assert.Contains((Proof, "proof-campfire", 10.0, 24.0), groundAsked);
        Assert.Equal([("proof-tent", 0.2), ("proof-bedroll", -0.6), ("proof-campfire", 0.6)], roomSaw);
        Assert.Equal(new[] { 0.2, -0.6, 0.6 }, world.Placed.Select(p => Math.Round(p.Y, 3)));
        Assert.Equal(new[] { 0.2, -0.6, 0.6 }, Assert.Single(camps).Pieces.Select(p => Math.Round(p.Y, 3)));

        foreach (var (prop, ground, number, line) in new[]
                 {
                     ("proof-campfire", 0.61, 3, "would stand on ground 0.61 m above the pack"),
                     ("proof-bedroll", -0.75, 2, "would stand on ground 0.75 m below the pack"),
                 })
        {
            var (steep, _, steepWorld, steepLog) = Camping();
            var spots = new Dictionary<string, double?> { ["proof-tent"] = 0, ["proof-bedroll"] = 0, ["proof-campfire"] = 0, [prop] = ground };
            SetMember(steep, "Ground", (Func<string, CampPiece, double?>)((_, piece) => spots[piece.Prop]));
            Assert.Equal((false, TooSteep), steep.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false));
            Assert.Contains($"packs: {Proof}:{Pack} not unpacked for p1: piece {number} ({prop}) {line}", steepLog);
            Assert.Empty(steepWorld.Placed);
            Assert.Equal(("p1", Proof, Pack), Assert.Single(steepWorld.Given));
            Assert.Empty(steep.Of(Proof));
        }
    }

    // ---- Kiln can't tell (rule 3)

    [Fact]
    public void UnpackAsksAgainWhenKilnCantTell()
    {
        var waiting = $"packs: {Proof}:{Pack} for p1 waits for Kiln: ";
        var (packs, camps, world, log) = Camping();
        (bool?, string) tent = (null, "InvalidHit");
        SetMember(packs, "Room", (Func<string, CampPiece, (bool?, string)>)((_, piece) => piece.Prop == "proof-tent" ? tent : (true, "")));

        // Nothing goes down and nothing comes back yet: the pack waits, and the player is told nothing.
        Assert.Equal((false, ""), packs.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        Assert.Contains($"{waiting}Kiln can't tell whether piece 1 (proof-tent) has room: InvalidHit", log);
        Assert.Empty(world.Placed);
        Assert.Empty(world.Given);
        Assert.Empty(camps);
        for (var second = 1; second <= 4; second++) Assert.Empty(Retry(packs));
        Assert.Equal([("p1", false, CantCheck)], Retry(packs));
        Assert.Equal(("p1", Proof, Pack), Assert.Single(world.Given));
        Assert.Contains($"packs: {Proof}:{Pack} not unpacked for p1: still can't tell after 5 s: Kiln can't tell whether piece 1 (proof-tent) has room: InvalidHit", log);
        Assert.Empty(Retry(packs));
        Assert.Empty(world.Placed);

        // An answer within the five seconds settles it.
        var (later, laterCamps, laterWorld, _) = Camping();
        (bool?, string) answer = (null, "PendingBudget");
        SetMember(later, "Room", (Func<string, CampPiece, (bool?, string)>)((_, _) => answer));
        Assert.Equal((false, ""), later.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        Assert.Empty(Retry(later));
        answer = (true, "");
        Assert.Equal([("p1", true, $"packs: {Proof}:{Pack} unpacked for p1: proof-tent, proof-bedroll, proof-campfire")], Retry(later));
        Assert.Equal(3, laterWorld.Placed.Count);
        Assert.Single(laterCamps);
        Assert.Empty(laterWorld.Given);

        var (blocked, _, blockedWorld, blockedLog) = Camping();
        answer = (null, "Unresolved");
        SetMember(blocked, "Room", (Func<string, CampPiece, (bool?, string)>)((_, _) => answer));
        Assert.Equal((false, ""), blocked.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        answer = (false, "rock or ground in the way");
        Assert.Equal([("p1", false, NoRoom)], Retry(blocked));
        Assert.Contains($"packs: {Proof}:{Pack} not unpacked for p1: no room for piece 1 (proof-tent): rock or ground in the way", blockedLog);
        Assert.Single(blockedWorld.Given);

        // Ground Kiln can't find, and a check that throws, wait too.
        var (unseen, _, unseenWorld, unseenLog) = Camping();
        SetMember(unseen, "Ground", (Func<string, CampPiece, double?>)((_, piece) => piece.Prop == "proof-bedroll" ? null : 0));
        Assert.Equal((false, ""), unseen.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        Assert.Contains($"{waiting}Kiln can't tell where the ground is under piece 2 (proof-bedroll)", unseenLog);
        Assert.Empty(unseenWorld.Given);
        var (throwing, _, _, throwingLog) = Camping();
        SetMember(throwing, "Room", (Func<string, CampPiece, (bool?, string)>)((_, _) => throw new InvalidOperationException("no world step")));
        Assert.Equal((false, ""), throwing.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        Assert.Contains($"{waiting}Kiln can't tell whether piece 1 (proof-tent) has room: no world step", throwingLog);

        // A piece with no room refuses at once, whatever Kiln can't tell about another.
        var (mixed, _, mixedWorld, _) = Camping();
        SetMember(mixed, "Room", (Func<string, CampPiece, (bool?, string)>)((_, piece) => piece.Prop switch
        {
            "proof-tent" => (null, "InvalidHit"),
            "proof-campfire" => (false, "rock"),
            _ => (true, ""),
        }));
        Assert.Equal((false, NoRoom), mixed.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        Assert.Single(mixedWorld.Given);
        Assert.Empty(Retry(mixed));

        // The world's camps read again (a world ending too): a waiting pack goes back to its player first.
        var (ending, _, endingWorld, endingLog) = Camping();
        SetMember(ending, "Room", (Func<string, CampPiece, (bool?, string)>)((_, _) => (null, "Unresolved")));
        Assert.Equal((false, ""), ending.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        Invoke(ending, "Use", [typeof(List<Camp>)], new List<Camp>());
        Assert.Equal(("p1", Proof, Pack), Assert.Single(endingWorld.Given));
        Assert.Contains($"packs: {Proof}:{Pack} for p1 given back: the world's camps were read again", endingLog);
        Assert.Empty(Retry(ending));
    }

    // ---- Core's room check in the game (rules 2 and 4)

    [Fact]
    public void RoomCheckUsesTheGroundAndSolidBoxes()
    {
        var sources = AllSources();
        foreach (var text in new[]
                 {
                     "Legends.Packs.Ground =", "Queries.GroundBelow(", "PropExtent.Collider", "Legends.Packs.Retry()", "couldn't all be measured",
                     "Queries.CheckBodyPlacement(", "BodyPlacementCoverage.VoxelHeadroomSamples",
                 })
            Assert.Contains(text, sources);
        // Corner support refused every slope, a model box can't be measured on a server, and the collider box can.
        foreach (var text in new[] { "BodyPlacementCoverage.VoxelSupportSamples", "PropExtent.Model", "props aren't checked for room on this server" })
            Assert.DoesNotContain(text, sources);
    }

    // ---- Kiln 33.34 and core's hip place (rules 5 and 6)

    [Fact]
    public void CoreIsOnKiln33_34WithAHipPlace()
    {
        Assert.Contains("Sdk=\"Kiln.Sdk/0.2.0-dev.33.34\"", ReadModFile("core", "LivingLegends.csproj"));

        using var blocks = Json(ReadModFile("core", "blocks", "hip.json"));
        if (!blocks.RootElement.TryGetProperty("bodyPlaces", out var places) || !places.TryGetProperty("hip", out var hip))
        {
            Missing("bodyPlaces.hip in core/blocks/hip.json");
            return;
        }
        Assert.Equal("Hip", hip.GetProperty("name").GetString());
        Assert.False(blocks.RootElement.TryGetProperty("bodyParts", out _)); // each mod's part is in its own data file

        Assert.Contains("0.2.0-dev.33.34", ReadModFile("integration", "CONTRACT.md"));
    }

    sealed class FakeBody
    {
        public readonly Dictionary<EntityId, string> Worn = [];
        public readonly List<(EntityId Player, string Part)> Sets = [];
        public string? Refuse;

        public (bool, string) Set(EntityId player, string part)
        {
            if (Refuse is not null) return (false, Refuse);
            Sets.Add((player, part));
            Worn[player] = part;
            return (true, "");
        }

        public (bool, string) Clear(EntityId player)
        {
            Worn.Remove(player);
            return (true, "");
        }

        public string? Wearing(EntityId player) => Worn.GetValueOrDefault(player);
    }

    static (bool Ok, string Message) Show(object hip, string modId, EntityId player, string part) =>
        Answer(Invoke(hip, "Show", [typeof(string), typeof(EntityId), typeof(string)], modId, player, part));

    static (bool Ok, string Message) Hide(object hip, string modId, EntityId player) =>
        Answer(Invoke(hip, "Hide", [typeof(string), typeof(EntityId)], modId, player));

    [Fact]
    public void HipHoldsOnePartAtATime()
    {
        var body = new FakeBody();
        var hip = New(ApiType("HipModels"), [typeof(Func<EntityId, string, (bool, string)>), typeof(Func<EntityId, (bool, string)>), typeof(Func<EntityId, string>)],
            (Func<EntityId, string, (bool, string)>)body.Set, (Func<EntityId, (bool, string)>)body.Clear, (Func<EntityId, string?>)body.Wearing);
        var log = new List<string>();
        SetMember(hip, "Log", (Action<string>)log.Add);
        var me = new EntityId(7);
        var mine = $"{Proof}:{HipPart}";

        Assert.Equal((true, $"hip: {mine} on {me}"), Show(hip, Proof, me, HipPart));
        Assert.Equal(mine, body.Worn[me]);
        Assert.Equal((true, $"hip: {mine} already on {me}"), Show(hip, Proof, me, HipPart));
        Assert.Single(body.Sets);
        Assert.Single(((IEnumerable)Member(hip, "All")!).Cast<object>());

        // The same mod's other part takes its place.
        Assert.True(Show(hip, Proof, me, "proof-hip-lantern2").Ok);
        Assert.Equal($"{Proof}:proof-hip-lantern2", body.Worn[me]);

        // One hip, one thing: another mod waits until it is free, and the log says whose it is.
        var taken = Show(hip, "living-lanterns", me, "belt-lantern");
        Assert.Equal((false, $"hip: living-lanterns:belt-lantern refused: {me}'s hip holds {Proof}:proof-hip-lantern2"), taken);
        Assert.Contains(taken.Message, log);
        Assert.Equal(2, body.Sets.Count);
        // What the character's save holds counts the same.
        var you = new EntityId(8);
        body.Worn[you] = "living-lanterns:belt-lantern";
        Assert.False(Show(hip, Proof, you, HipPart).Ok);

        foreach (var bad in new[] { "", "Proof Lantern", "other-mod:proof-hip-lantern", "9lantern" })
            Assert.Equal((false, $"hip: {Proof}:{bad} refused: '{bad}' is not a body part name of {Proof}"), Show(hip, Proof, new EntityId(9), bad));
        Assert.False(Show(hip, "", new EntityId(9), HipPart).Ok);
        Assert.Equal(2, body.Sets.Count); // Kiln was never asked

        body.Refuse = "No loaded mod has the place or the part.";
        Assert.Equal((false, $"hip: {Proof}:proof-missing refused: No loaded mod has the place or the part."), Show(hip, Proof, new EntityId(9), "proof-missing"));
        body.Refuse = null;

        Assert.Equal((false, $"hip: living-lanterns has nothing at the hip of {me}"), Hide(hip, "living-lanterns", me));
        Assert.True(body.Worn.ContainsKey(me));
        Assert.Equal((true, $"hip: {Proof} off {me}"), Hide(hip, Proof, me));
        Assert.False(body.Worn.ContainsKey(me));
        Assert.Equal((false, $"hip: {Proof} has nothing at the hip of {me}"), Hide(hip, Proof, me));
        Assert.True(Show(hip, "living-lanterns", me, "belt-lantern").Ok);

        Assert.IsType(ApiType("HipModels"), StaticValue(typeof(Legends), "Hip"));
    }

    [Fact]
    public void HipPutsThePartInCoresPlace()
    {
        var report = MethodOf(ApiType("HipModels"), "Report", typeof(string), typeof(EntityId), typeof(string), typeof(string));
        var me = new EntityId(7);
        var mine = $"{Proof}:{HipPart}";
        Assert.Equal($"hip: {mine} on {me} (set by {Proof}): Drawn", report.Invoke(null, [mine, me, $"set by {Proof}", "Drawn"]));
        Assert.Equal($"hip: {mine} on {me} (from the character's save): Unavailable",
            report.Invoke(null, [mine, me, "from the character's save", "Unavailable"]));

        var hip = CommandThere("legends hip");
        Assert.NotEqual("Admin", PermissionOf(hip));

        var sources = AllSources();
        foreach (var text in new[]
                 {
                     "\"living-legends:hip\"", "BodyPlaces.Set(", "BodyPlaces.Clear(", "BodyPlaces.Of(", "BodyPlaces.StateOf(",
                     "Capabilities.Why(BodyPlaces.Capability)", "HipModels.Report(", " worn; parts in places here: ",
                 })
            Assert.Contains(text, sources);
        // The prop hung at the pelvis slot never showed, and its tick, slot search and re-hang went with it.
        foreach (var text in new[] { "HipHold", "HipSlot", "KeepHip", "Attachments.Attach(", "keen::AttachmentSlot" })
            Assert.DoesNotContain(text, sources);
    }

    // ---- The proof's two hip routes (rule 7)

    [Fact]
    public void ProofTriesBothHipRoutes()
    {
        var folder = ProofFolder();
        JsonElement? part = null;
        foreach (var file in Directory.GetFiles(Path.Combine(folder, "blocks"), "*.json"))
        {
            using var blocks = Json(File.ReadAllText(file));
            if (blocks.RootElement.TryGetProperty("bodyParts", out var parts) && parts.TryGetProperty(HipPart, out var found)) part = found.Clone();
        }
        if (part is not { } hipPart)
        {
            Missing($"bodyParts.{HipPart} in a proof/LegendsItemsProof/blocks/*.json");
            return;
        }
        Assert.Equal("living-legends:hip", hipPart.GetProperty("place").GetString());
        Assert.False(hipPart.TryGetProperty("part", out _)); // a place or a game slot, never both
        var look = hipPart.GetProperty("look");
        Assert.Equal("models/proof-lantern-hip-part.glb", look.GetProperty("model").GetString());
        Assert.Equal("Pelvis", look.GetProperty("attach").GetString());

        // Rigid: its origin is the pelvis joint, y up, the wearer faces +z and their right is -x.
        var (min, max) = Bounds("models", "proof-lantern-hip-part.glb");
        var size = max - min;
        Assert.InRange((min.X + max.X) / 2, -0.35f, -0.12f);
        Assert.InRange(max.Y, -0.3f, 0.1f);
        Assert.InRange(min.Y, -0.5f, 0.1f);
        Assert.InRange((min.Z + max.Z) / 2, -0.2f, 0.2f);
        Assert.InRange(Math.Max(size.X, Math.Max(size.Y, size.Z)), 0.1f, 0.45f);
        // kiln cook finds a look in blocks/*.json by itself; a model step of its own would cook it as a prop's model.
        Assert.DoesNotContain("proof-lantern-hip-part", ProofFile("assets", "cook.json"));
        Assert.Contains(Directory.GetFiles(Path.Combine(folder, "models-src"), "*.py").Select(File.ReadAllText),
            s => s.Contains("proof-lantern-hip-part.glb", StringComparison.Ordinal));

        var code = ProofCode();
        foreach (var text in new[]
                 {
                     $"\"{HipPart}\"", "Legends.Hip.Show(", "Legends.Hip.Hide(", "new CreatureVisualBlock", "Point = \"Pelvis\"",
                     "Model = \"models/proof-lantern-hip\"", ".Attach(", "Capabilities.Why(\"attachments.visuals\")", "CreatureVisuals.Points(",
                     ".Remove()", "[Command(\"proof hip visual\"", "Name = \"proof-lantern-hip\"",
                 })
            Assert.Contains(text, code);
        var services = Regex.Match(ProofFile("LegendsItemsProof.csproj"), "<KilnServices>(.*)</KilnServices>").Groups[1].Value.Split(';');
        Assert.Contains("Blocks", services);
        Assert.Contains("World", services);
    }

    // ---- The dropped lantern (rule 8)

    [Fact]
    public void HeldLightUsesTheGamesPlainPickup()
    {
        var block = ItemBlockOf(Lantern());
        var tweak = Member(block, "Tweak");
        if (tweak is null) Missing("ItemBlock.Tweak set on a held light");
        var keys = ((IEnumerable)Member(tweak, "Keys")!).Cast<object>().Select(k => k.ToString()).ToList();
        Assert.Contains("overridePickupEntity", keys);

        // The ground item is only a look: nothing to clear there.
        var ground = (ItemBlock)InvokeStatic(PipelineType, "GroundOf", [typeof(string), ItemSpecType], Proof, Lantern())!;
        Assert.Null(Member(ground, "Tweak"));
    }

    // ---- The proof's tent and pack (rule 9)

    [Fact]
    public void ProofTentIsTallEnoughToStandIn()
    {
        var code = ProofCode();
        var (tentMin, tentMax) = Bounds("models", "proof-tent.glb");
        var tent = tentMax - tentMin;
        Assert.InRange(tent.X, 3.1f, 3.3f);
        Assert.InRange(tent.Z, 4.1f, 4.3f);
        Assert.InRange(tent.Y, 2.7f, 2.9f);
        Assert.InRange(tentMin.Y, -0.02f, 0.02f);

        var boxes = Initializers(SpecBlock(code, "proof-tent"), "BoxSpec")
            .Select(b => (Number(b, "X"), Number(b, "Y"), Number(b, "Z"), Number(b, "Width"), Number(b, "Height"), Number(b, "Depth")))
            .Order().ToList();
        Assert.Equal(new[]
        {
            (-1.45, 0.6, 0.0, 0.3, 1.2, 4.1), (0.0, 1.4, -2.05, 3.2, 2.8, 0.1), (0.0, 2.75, 0.0, 1.2, 0.1, 4.1), (1.45, 0.6, 0.0, 0.3, 1.2, 4.1),
        }, boxes);

        // The pack is the camp's middle, so the ghost's box, centred on it, covers the whole camp.
        var pieces = Initializers(code, "PieceSpec").Where(p => p.ContainsKey("Prop"))
            .GroupBy(p => (string)p["Prop"]).ToDictionary(g => g.Key, g => g.First());
        foreach (var prop in new[] { "proof-tent", "proof-bedroll", "proof-campfire" })
            if (!pieces.ContainsKey(prop)) Missing($"a PieceSpec for {prop} in the proof's pack");
        (double, double, double, double) At(string prop) =>
            (Number(pieces[prop], "X"), Number(pieces[prop], "Y"), Number(pieces[prop], "Z"), Number(pieces[prop], "Facing"));
        Assert.Equal((0.0, 0.0, -1.6, 0.0), At("proof-tent"));
        Assert.Equal((-0.8, 0.0, -2.1), (At("proof-bedroll").Item1, At("proof-bedroll").Item2, At("proof-bedroll").Item3));
        Assert.Equal((0.0, 0.0, 3.0, 0.0), At("proof-campfire"));

        var size = Initializers(SpecBlock(code, Pack), "SizeSpec").SingleOrDefault();
        if (size is null) Missing("PlacingSize = new SizeSpec { ... } on the proof's pack");
        Assert.Equal((3.4, 3.0, 7.4), (Number(size, "Width"), Number(size, "Height"), Number(size, "Depth")));
        // The tent from its back to its open end, and the fire 2.5 m in front of it.
        Assert.Equal(-3.7, Math.Round(At("proof-tent").Item3 - tent.Z / 2, 1));
        Assert.Equal(2.5, Math.Round(At("proof-campfire").Item3 - (At("proof-tent").Item3 + tent.Z / 2), 1));
    }

    // ---- Numbers and docs (rules 10 and 11)

    [Fact]
    public void DocsDescribeTheThirdFix()
    {
        var core = VersionOfCore();
        Assert.StartsWith("1.3.0", core);
        Assert.DoesNotContain(core, new[] { "1.3.0-test.1", "1.3.0-test.2", "1.3.0-test.3" });

        var project = ProofFile("LegendsItemsProof.csproj");
        Assert.DoesNotContain("<Version>0.2.0-test.11</Version>", project);
        Assert.Matches(new Regex("<Version>0\\.2\\.0-test\\.[0-9]+</Version>"), project);
        Assert.Matches(new Regex("Include=\"living-legends\" Version=\"(&gt;|>)=1\\.3\\.0-test\\.4\""), project);

        var contract = ReadModFile("integration", "CONTRACT.md");
        foreach (var text in new[] { "0.2.0-dev.33.34", "living-legends:hip", "bodyParts", "PlacingSize", TooSteep, CantCheck })
            Assert.Contains(text, contract);

        var commands = KilnCommands();
        foreach (var text in new[] { "1.3.0-test.4", "`proof hip visual", "living-legends:hip", "waits for Kiln", "too steep" })
            Assert.Contains(text, commands);

        var surface = ReadModFile("integration", "api-surface.json");
        foreach (var text in new[] { "LivingLegends.Api.SizeSpec", "PlacingSize", "Retry()", "Ground" })
            Assert.Contains(text, surface);

        var unreleased = Unreleased();
        foreach (var text in new[] { "PlacingSize", "Kiln 0.2.0-dev.33.34", "slope" })
            Assert.Contains(text, unreleased);
    }
}

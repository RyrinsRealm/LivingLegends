using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Kiln's side of the 1.5 parts: the hip (core's body place), camp packs (BuildEvent, Build.PlaceProp and RemoveProp),
// mod links and their commands, and `legends test drop` for an item's look on the ground.
public sealed partial class LivingLegendsMod
{
    IDisposable? buildEvents;
    // Packs placed, waiting for core's tick: Kiln's rays run only in the tick's Pre or Post handler.
    readonly ConcurrentQueue<BuildEvent> unpacksDue = new();
    // While a pack unpacks: where core put each piece down this tick, so taking it up again doesn't wait on a search,
    // and the pack's own prop core took up, which may still stand for a step and must not count against the room.
    readonly List<(string ModId, string Prop, double X, double Y, double Z, EntityId Entity)> justPlaced = new();
    readonly List<EntityId> justRemoved = new();
    bool unpacking;
    // Each camp's "Pack up" prompt. Weak, so a packed-up camp takes its entry with it.
    readonly ConditionalWeakTable<Camp, CampPrompt> prompts = new();
    // As far as an offer reaches (Kiln's default), and near enough that a player keeps the spot loaded.
    const double LoadedRange = 32;

    sealed class CampPrompt
    {
        public EntityId? Tent;
        public int SecondsNotFound;
        public bool ToldNone;
    }

    // OnLoad. Where Kiln produces no BuildEvent a [Subscribe] fails the whole load, so packs ask first and stay
    // packs there.
    void ConnectParts()
    {
        Legends.Links.Log = Log.Info;
        Legends.Links.ShareLog = Log.Info;
        Legends.Packs.Log = Log.Info;
        Legends.Packs.Room = RoomFor;
        Legends.Packs.Stands = PieceStands;
        Legends.Packs.GiveConfirmed = GivePackConfirmed;
        Legends.Packs.Ground = GroundUnder;
        Legends.Hip.Log = Log.Info;
        if (!Capabilities.Is("gameplay.build"))
        {
            Log.Info("packs: Kiln reports no building here (gameplay.build is off), so a placed pack stays a pack");
            return;
        }
        try
        {
            // Without this Kiln posts no gameplay events to an Events.On handler.
            Gameplay.Enable();
            buildEvents = Events.On<BuildEvent>(OnBuild);
        }
        catch (KilnUnavailableException ex) { Log.Info($"packs: no building events here, so a placed pack stays a pack: {ex.Message}"); }
    }

    void DisconnectParts()
    {
        buildEvents?.Dispose();
        buildEvents = null;
    }

    // Set in the process while a world's camps are in use, so it outlives a hot reload of core.
    const string CampsWorldKey = "living-legends.camps-world";

    // A world's data is open: its camps, less those outside a base (the game didn't keep their props). The save is also
    // read again in a running world, on a hot reload or when its data arrives late, and those props still stand.
    void LoadCamps()
    {
        Legends.Packs.Use(State.Camps);
        prompts.Clear();
        if (AppDomain.CurrentDomain.GetData(CampsWorldKey) is not true)
        {
            AppDomain.CurrentDomain.SetData(CampsWorldKey, true);
            var forgotten = Legends.Packs.WorldStarted();
            if (forgotten > 0) Log.Info($"packs: forgot {forgotten} camps placed outside a base (the game doesn't keep their props)");
        }
    }

    void EndParts()
    {
        Legends.Hip.Clear();
        unpacksDue.Clear();
        prompts.Clear();
        Legends.Packs.Use([]);
    }

    // ---- The hip

    // Core's place: living-legends:hip, in core/blocks/hip.json.
    const string HipPlace = "living-legends:hip";

    // Kiln's places are experimental (KILNX037). Each call to them is in a lambda marked so, which is C#'s own opt-in for
    // that code alone. Server tick thread: off it Kiln throws, and the answer says so.
    static readonly Func<EntityId, string, (bool Ok, string Why)> PutOnHip = [Experimental("KILNX037")] (EntityId player, string part) =>
    {
        try { return BodyPlaces.Set(player, HipPlace, part) ? (true, "") : (false, "Kiln didn't change the character's look"); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException) { return (false, ex.Message); }
    };

    static readonly Func<EntityId, (bool Ok, string Why)> TakeOffHip = [Experimental("KILNX037")] (EntityId player) =>
    {
        try { return BodyPlaces.Clear(player, HipPlace) ? (true, "") : (false, "Kiln didn't change the character's look"); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException) { return (false, ex.Message); }
    };

    // The full name of the part in core's place. Kiln keeps only the item of a worn part and lists full names for loaded
    // mods' parts alone, so one whose mod isn't loaded reads as unknown, with Kiln's name and item id for it. Every place
    // is searched: a part made for another place can be put in this one.
    static readonly Func<EntityId, string?> WornAtHip = [Experimental("KILNX037")] (EntityId player) =>
    {
        try
        {
            if (!BodyPlaces.Of(player).TryGetValue(HipPlace, out var worn)) return null;
            return BodyPlaces.All.SelectMany(p => p.Parts).FirstOrDefault(p => p.Id == worn.Part)?.BlockKey
                ?? $"unknown part (mod not loaded): {worn.DisplayName} {worn.Part}";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KilnUnavailableException) { return null; }
    };

    internal static (bool Ok, string Why) SetHip(EntityId player, string part) => PutOnHip(player, part);

    internal static (bool Ok, string Why) ClearHip(EntityId player) => TakeOffHip(player);

    internal static string? HipWorn(EntityId player) => WornAtHip(player);

    // A dedicated server has no client, so it reads Unavailable: what counts is what the player sees.
    static readonly Func<IReadOnlyList<Player>, List<string>> HipLines = [Experimental("KILNX037")] (IReadOnlyList<Player> players) =>
    {
        var lines = new List<string>();
        foreach (var p in players)
        {
            if (WornAtHip(p.Entity) is not { } part) continue;
            var setBy = Legends.Hip.SetHere(p.Entity, part) ? $"set by {part[..part.IndexOf(':')]}" : "from the character's save";
            string state;
            try { state = BodyPlaces.StateOf(p.Entity, HipPlace).ToString(); }
            catch (KilnUnavailableException ex) { state = ex.Message; }
            lines.Add(HipModels.Report(part, p.Entity, setBy, state));
        }
        var here = Capabilities.Is(BodyPlaces.Capability) ? "yes" : $"no: {Capabilities.Why(BodyPlaces.Capability)}";
        lines.Insert(0, $"hip: {lines.Count} worn; parts in places here: {here}");
        return lines;
    };

    [Command("legends hip", Description = "The Living mods' parts in core's place at each player's hip, who set them and whether this game draws them", Permission = CommandPermission.Everyone)]
    string HipCommand(CommandContext c)
    {
        List<Player> players;
        try { players = Players.All.Where(p => p.InGame).ToList(); }
        catch (KilnUnavailableException ex) { return ex.Message; }
        var lines = HipLines(players);
        foreach (var line in lines) Log.Info(line);
        return string.Join("\n", lines);
    }

    // ---- Camp packs

    // The game placed it already (BuildEvent comes after the step and can't be cancelled), so core takes it up again, on
    // its next tick.
    void OnBuild(BuildEvent e)
    {
        if (!Ready || e.Outcome != BuildOutcome.Done) return;
        if (e.Kind == BuildKind.PlaceProp) unpacksDue.Enqueue(e);
        else if (e.Kind == BuildKind.PickUpProp)
            Guard("packs", () => Legends.Packs.PickedUp(Legends.PlayerKey(e.Player), e.Position.X, e.Position.Y, e.Position.Z,
                (modId, piece) => PieceGone(modId, piece, e.Target)));
    }

    // Every tick, from OnPre.
    void UnpackDue()
    {
        while (unpacksDue.TryDequeue(out var e)) Guard("packs", () => UnpackAt(e));
    }

    // Each second: pieces gone soon after unpacking, and prompts for camps without one.
    void KeepCamps()
    {
        RetryUnpacks();
        foreach (var line in Legends.Packs.Watch()) Log.Info(line);
        foreach (var camp in Legends.Packs.All) KeepPrompt(camp);
    }

    // Whether a piece's own prop still stands within 0.5 m of where core put it down; null when Kiln can't say.
    static bool? PieceStands(string modId, CampPiece piece)
    {
        if (BlockId(modId, piece.Prop) is not { } id) return null;
        const double Reach = 0.5;
        try
        {
            if (Build.TemplateOf(id) is not { } template) return null;
            var at = new WorldPosition(piece.X, piece.Y, piece.Z);
            if (Build.Props(new WorldPosition(at.X - Reach, at.Y - Reach, at.Z - Reach), new WorldPosition(at.X + Reach, at.Y + Reach, at.Z + Reach), PropFilter.All)
                .Any(p => p.Template == template && p.Position.DistanceTo(at) <= Reach))
                return true;
            // Build.Props lists only loaded props, so a piece it doesn't list is gone only where a player keeps the world loaded.
            return PlayerNear(at) ? false : null;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or BuildException or InvalidOperationException) { return null; }
    }

    static bool PlayerNear(WorldPosition at) =>
        Players.All.Any(p => p.InGame && Players.PositionOf(p.Entity) is { } near && near.DistanceTo(at) <= LoadedRange);

    // Whether the piece's own prop is the one picked up: it has left its spot, or it is the event's target and Kiln
    // still lists it. Something else picked up beside it leaves it standing.
    static bool PieceGone(string modId, CampPiece piece, EntityId target)
    {
        if (BlockId(modId, piece.Prop) is not { } id) return false;
        try
        {
            if (Build.TemplateOf(id) is null) return false;
            var standing = PropNear(id, new WorldPosition(piece.X, piece.Y, piece.Z));
            return standing is null || standing.Entity == target;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or BuildException or InvalidOperationException) { return false; }
    }

    void UnpackAt(BuildEvent e)
    {
        if (Legends.Items.All.FirstOrDefault(r => r.Kind == "pack" && r.State == "registered" && r.Id == e.ItemId) is not { } pack) return;
        var placed = PropNear(pack.Id, e.Position);
        // Core's own pieces dismantle into the pack, so placing one may come back here as the pack. No pack prop stands
        // there then, while a player's own pack does, however near a camp.
        if (placed is null && Legends.Packs.PieceNear(e.Position.X, e.Position.Y, e.Position.Z)) return;
        var at = placed?.Position ?? e.Position;
        var facing = placed is null ? 0 : FacingOf(placed.Rotation);
        var inBase = Bases.Available && Bases.At(at) is not null;
        var playerKey = Legends.PlayerKey(e.Player);
        bool ok;
        string message;
        unpacking = true;
        try
        {
            (ok, message) = Legends.Packs.Unpack(pack.ModId, pack.Name, playerKey, at.X, at.Y, at.Z, facing, inBase);
            if (ok && Legends.Packs.Of(pack.ModId, playerKey).LastOrDefault() is { } camp) PromptPackUp(camp);
        }
        finally
        {
            unpacking = false;
            justPlaced.Clear();
            justRemoved.Clear();
        }
        // An empty message is a pack waiting for Kiln: RetryUnpacks tells the player.
        if (!ok && message.Length > 0) TellPlayer(e.Player, message);
    }

    // Each second: packs Kiln couldn't tell about ask again, up to 5 times. Pieces placed here are new and empty, as in
    // UnpackAt.
    void RetryUnpacks()
    {
        IReadOnlyList<(string PlayerKey, bool Ok, string Message)> settled;
        unpacking = true;
        try
        {
            settled = Legends.Packs.Retry();
            foreach (var (playerKey, ok, _) in settled)
                if (ok && Legends.Packs.All.LastOrDefault(c => c.PlayerKey == playerKey) is { } camp) PromptPackUp(camp);
        }
        finally
        {
            unpacking = false;
            justPlaced.Clear();
            justRemoved.Clear();
        }
        foreach (var (playerKey, ok, message) in settled)
        {
            if (ok) continue;
            Player? player;
            try { player = Players.All.FirstOrDefault(p => p.InGame && Legends.PlayerKey(p.Entity) == playerKey); }
            catch (KilnUnavailableException) { player = null; }
            if (player is not null) TellPlayer(player.Entity, message);
            else Log.Info($"packs: '{message}' was not shown in chat: {playerKey} isn't in the game");
        }
    }

    void TellPlayer(EntityId player, string message)
    {
        try
        {
            if (!Chat.Tell(player, message)) Log.Info($"packs: '{message}' was not shown in chat");
        }
        catch (KilnUnavailableException ex) { Log.Info($"packs: '{message}' was not shown in chat: {ex.Message}"); }
    }

    // A prompt lives on the tent's entity: a camp read from a save has none yet, and Kiln drops one when the entity goes
    // away (the tent unloading). The tent is only searched for when a player is near enough to have it loaded.
    void KeepPrompt(Camp camp)
    {
        if (camp.Pieces.Count == 0) return;
        try
        {
            if (prompts.TryGetValue(camp, out var prompt) && prompt.Tent is { } tent && Offers.IsActive(tent)) return;
            var piece = camp.Pieces[0];
            if (!PlayerNear(new WorldPosition(piece.X, piece.Y, piece.Z))) return;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException)
        {
            TellNoPrompt(camp, ex.Message);
            return;
        }
        PromptPackUp(camp);
    }

    // A "Pack up" prompt on the camp's first piece, the tent. A refusal isn't final: Kiln may not see a tent core has
    // only just placed, so KeepPrompt asks again.
    void PromptPackUp(Camp camp)
    {
        if (camp.Pieces.Count == 0) return;
        var piece = camp.Pieces[0];
        var mine = justPlaced.FindIndex(p => p.ModId == camp.ModId && p.Prop == piece.Prop && p.X == piece.X && p.Y == piece.Y && p.Z == piece.Z);
        var entity = mine >= 0 ? justPlaced[mine].Entity
            : BlockId(camp.ModId, piece.Prop) is { } id ? PropNear(id, new WorldPosition(piece.X, piece.Y, piece.Z))?.Entity : null;
        var prompt = prompts.GetOrCreateValue(camp);
        if (entity is not { } tent)
        {
            // A tent can take a while to load in after its player arrives.
            if (++prompt.SecondsNotFound == 30) TellNoPrompt(camp, "its piece isn't where core put it down");
            return;
        }
        string why;
        try
        {
            if (Offers.TryAdd(tent, "Pack up", 0, accepted => PackUpAccepted(camp, accepted), out why))
            {
                prompt.Tent = tent;
                prompt.SecondsNotFound = 0;
                Log.Info($"packs: pack-up prompt on {PromptName(camp)}");
                return;
            }
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException) { why = ex.Message; }
        TellNoPrompt(camp, why);
    }

    // Once per camp each time the camps are read, however often core asks again.
    void TellNoPrompt(Camp camp, string why)
    {
        var prompt = prompts.GetOrCreateValue(camp);
        if (prompt.ToldNone) return;
        prompt.ToldNone = true;
        Log.Info($"packs: no pack-up prompt on {PromptName(camp)}: {why}; legends camps pack packs it up");
    }

    static string PromptName(Camp camp) => $"{camp.ModId}:{camp.Pack}'s {camp.Pieces[0].Prop} for {camp.PlayerKey}";

    // Tick thread, as core: the player who pressed E packs up that camp, if it is theirs.
    void PackUpAccepted(Camp camp, OfferAccepted accepted)
    {
        string key;
        try { key = Legends.PlayerKey(accepted.Player); }
        catch (KilnUnavailableException ex)
        {
            Log.Info($"packs: Pack up on {camp.ModId}:{camp.Pack} not done: {ex.Message}");
            return;
        }
        Legends.Packs.PackUp(camp, key, (ok, message) =>
        {
            if (!ok) TellPlayer(accepted.Player, message);
        });
    }

    [Command("legends camps pack", Description = "Packs up a player's newest camp from a Living mod's pack (yours with no name), as its Pack up prompt does: legends camps pack [player name]", Permission = CommandPermission.Admin)]
    Task CampsPackCommand(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready)
        {
            c.Reply(Idle);
            return Task.CompletedTask;
        }
        if (PlayerNamed(c, text) is not { } p)
        {
            c.Reply(NoSuchPlayer(text));
            return Task.CompletedTask;
        }
        // The game answers the give a step or two later, and the command's reply waits for it.
        var replied = new TaskCompletionSource();
        Legends.Packs.PackUp(Legends.PlayerKey(p.Entity), (_, answer) =>
        {
            Log.Info(answer);
            c.Reply(answer);
            replied.SetResult();
        });
        return replied.Task;
    }

    // The ground under a piece's spot: the first voxel surface from 1.5 m above the pack's height, which is what the
    // piece's Y holds here, at most 3 m down (a roof counts).
    // Nothing within reach reads as ground 1.5 m below, so too steep. Null is Kiln not able to tell. Tick thread.
    static double? GroundUnder(string modId, CampPiece piece)
    {
        const double Above = 1.5;
        try
        {
            var ray = Queries.GroundBelow(new WorldPosition(piece.X, piece.Y + Above, piece.Z), 2 * Above);
            if (!ray.Ok) return null;
            return ray.Hit is { } hit ? hit.Position.Y : piece.Y - Above;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException) { return null; }
    }

    // Whether a piece has room where it would go, standing on its ground: its boxes, or its item's placement box, clear
    // of rock and terrain (a ray up at its middle and each corner), and of every other prop and wall by its solid boxes.
    // Tick thread: the unpack runs from OnPre and Retry from the tick.
    (bool? Room, string Why) RoomFor(string modId, CampPiece piece)
    {
        var found = Legends.Items.Registered(modId, "prop", piece.Prop) ?? Legends.Items.Registered(modId, "bed", piece.Prop);
        if (found is not { } entry) return (null, $"{piece.Prop} is not a registered bed or prop");
        try
        {
            var box = entry.Spec is PropSpec { Colliders: { Count: > 0 } boxes } ? RoomBox.Around(boxes, piece.Facing) : PlacementBox(entry.Record.Id, piece);
            var x = piece.X + box.X;
            var z = piece.Z + box.Z;
            var bottom = piece.Y + box.Bottom;
            // Kiln 33.40 won't check headroom without corner support, which refused every gentle slope, so core casts
            // its own rays. A no-room sample settles it; a can't-tell one waits on the rest.
            (bool? Room, string Why)? unsure = null;
            foreach (var sample in RoomBox.Samples(x, z, box.HalfWidth, box.HalfDepth))
            {
                var room = RockAt(sample, piece.Ground, bottom + box.Height);
                if (room.Room is false) return room;
                if (room.Room is null) unsure ??= room;
            }
            if (unsure is { } cantTell) return cantTell;
            var overlap = Build.PropsOverlapping(new WorldPosition(x - box.HalfWidth, bottom, z - box.HalfDepth),
                new WorldPosition(x + box.HalfWidth, bottom + box.Height, z + box.HalfDepth), PropExtent.Collider, PropFilter.All);
            if (overlap.Matches.FirstOrDefault(m => !justRemoved.Contains(m.Prop.Entity)) is { } other) return (false, $"{other.DisplayName} is in the way");
            // The pack's ghost was free before the game placed it, so what Kiln couldn't measure stood clear of it.
            if (!overlap.Complete) Log.Info($"packs: things near {modId}:{piece.Prop} couldn't all be measured: {overlap.Reason}; the pack's ghost checked them");
            return (true, "");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or BuildException or InvalidOperationException or ArgumentException)
        {
            return (null, ex.Message);
        }
    }

    // One sample of a piece's box: its own ground, as GroundUnder finds it, then a voxel ray from just above that ground
    // to the box's top. A ray that starts inside rock or ground is a hit at once, hence the lift.
    static (bool? Room, string Why) RockAt((string Name, double X, double Z) sample, double pieceGround, double top)
    {
        try
        {
            var down = Queries.GroundBelow(new WorldPosition(sample.X, pieceGround + 1.5, sample.Z), 3);
            if (!down.Ok) return (null, $"Kiln can't find the ground at {sample.Name}: {down.Reason}");
            var ground = down.Hit is { } hit ? hit.Position.Y : pieceGround - 1.5;
            if (RoomBox.Ray(pieceGround, ground, top) is not { } ray)
            {
                var off = Math.Round(Math.Abs(ground - pieceGround), 2).ToString(CultureInfo.InvariantCulture);
                return (false, $"the ground at {sample.Name} is {off} m {(ground > pieceGround ? "above" : "below")} the piece's");
            }
            var sight = Queries.VoxelLineOfSightBetween(new WorldPosition(sample.X, ray.From, sample.Z), new WorldPosition(sample.X, ray.To, sample.Z));
            // Visible is also false when Kiln couldn't read the line, so Ok comes first.
            if (!sight.Ok) return (null, $"Kiln can't tell about rock at {sample.Name}: {sight.Reason}");
            if (sight.Visible) return (true, "");
            if (sight.Obstruction is not { } rock) return (false, $"rock or ground in the way at {sample.Name}");
            var up = Math.Round(rock.Position.Y - ground, 2).ToString(CultureInfo.InvariantCulture);
            return (false, $"rock or ground in the way at {sample.Name} ({up} m up)");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            return (null, ex.Message);
        }
    }

    // The game's own placement box for the piece's item at its spot and facing, as RoomBox gives one: a bed, or a
    // campfire with the game's look, has no boxes of core's.
    static (double X, double Z, double HalfWidth, double HalfDepth, double Bottom, double Height) PlacementBox(uint itemId, CampPiece piece)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)(piece.Facing * Math.PI / 180));
        var check = Build.CheckPlacement($"0x{itemId:x8}", new WorldPosition(piece.X, piece.Y, piece.Z), turn);
        var (lo, hi) = (check.BoundsMin, check.BoundsMax);
        return ((lo.X + hi.X) / 2 - piece.X, (lo.Z + hi.Z) / 2 - piece.Z,
            Math.Clamp(Math.Abs(hi.X - lo.X) / 2, RoomBox.MinHalf, RoomBox.MaxHalf),
            Math.Clamp(Math.Abs(hi.Z - lo.Z) / 2, RoomBox.MinHalf, RoomBox.MaxHalf),
            Math.Min(lo.Y, hi.Y) - piece.Y,
            Math.Clamp(Math.Abs(hi.Y - lo.Y), RoomBox.MinHalf, RoomBox.MaxHeight));
    }

    // Degrees about +y from +z towards +x, 0 to 360.
    static double FacingOf(Quaternion rotation)
    {
        var ahead = Vector3.Transform(Vector3.UnitZ, rotation);
        var degrees = Math.Atan2(ahead.X, ahead.Z) * 180 / Math.PI;
        return (degrees + 360) % 360;
    }

    // The prop of that item's template standing within 0.5 m of the spot, nearest first.
    static PlacedProp? PropNear(uint itemId, WorldPosition at)
    {
        const double Reach = 0.5;
        try
        {
            if (Build.TemplateOf(itemId) is not { } template) return null;
            return Build.Props(new WorldPosition(at.X - Reach, at.Y - Reach, at.Z - Reach), new WorldPosition(at.X + Reach, at.Y + Reach, at.Z + Reach), PropFilter.All)
                .FirstOrDefault(p => p.Template == template && p.Position.DistanceTo(at) <= Reach);
        }
        catch (Exception ex) when (ex is KilnUnavailableException or BuildException) { return null; }
    }

    // A registered bed's or prop's Kiln id: the item that places it.
    static uint? BlockId(string modId, string name) =>
        (Legends.Items.Registered(modId, "prop", name) ?? Legends.Items.Registered(modId, "bed", name))?.Record.Id;

    internal bool PlacePiece(string modId, string piece, string pack, double x, double y, double z, double facing)
    {
        if (BlockId(modId, piece) is not { } pieceId || BlockId(modId, pack) is not { } packId) return false;
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)(facing * Math.PI / 180));
        try
        {
            if (Build.TemplateOf(pieceId) is not { } template) return false;
            // Camps are set up in bases too, which Kiln leaves alone unless asked.
            var placed = Build.PlaceProp(template, new WorldPosition(x, y, z), turn, packId, new BuildOptions { Flags = BuildFlags.InBases });
            if (placed.IsNone) return false;
            justPlaced.Add((modId, piece, x, y, z, placed));
            return true;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or BuildException or ArgumentException or InvalidOperationException)
        {
            Log.Warn($"packs: {modId}:{piece} not placed: {ex.Message}");
            return false;
        }
    }

    internal bool RemovePropAt(string modId, string prop, double x, double y, double z)
    {
        if (BlockId(modId, prop) is not { } id) return false;
        var mine = justPlaced.FindIndex(p => p.ModId == modId && p.Prop == prop && p.X == x && p.Y == y && p.Z == z);
        if ((mine >= 0 ? justPlaced[mine].Entity : PropNear(id, new WorldPosition(x, y, z))?.Entity) is not { } entity) return false;
        // Packing up must not destroy what a player stored in a piece. While unpacking, the pack and the pieces are new
        // and empty, and Kiln can't read a new prop's inventory, so asking it to check would leave them standing.
        var options = new BuildOptions { Flags = BuildFlags.InBases, KeepFilledContainers = !unpacking };
        try
        {
            if (!Build.RemoveProp(entity, options))
            {
                Log.Info($"packs: {modId}:{prop} left where it stands: Kiln didn't remove it (it may hold items)");
                return false;
            }
        }
        catch (Exception ex) when (ex is KilnUnavailableException or BuildException or ArgumentException or InvalidOperationException)
        {
            Log.Warn($"packs: {modId}:{prop} not taken up: {ex.Message}");
            return false;
        }
        if (mine >= 0) justPlaced.RemoveAt(mine);
        if (unpacking) justRemoved.Add(entity);
        return true;
    }

    // True also while the game hasn't answered yet: a pack that didn't go in is only logged then.
    internal bool GivePack(string playerKey, string modId, string pack)
    {
        var given = GivePackConfirmed(playerKey, modId, pack);
        return !given.IsCompleted || given.Result;
    }

    // An owed pack is tried every second, so each reason it fails is logged once until a give goes through.
    readonly Dictionary<(string PlayerKey, string ModId, string Pack), string> packNotGiven = [];

    // Whether the whole pack reached the bag, known once the game has run the give.
    async Task<bool> GivePackConfirmed(string playerKey, string modId, string pack)
    {
        var owed = (playerKey, modId, pack);
        bool NotGiven(string why)
        {
            if (packNotGiven.GetValueOrDefault(owed) != why) Log.Warn($"items: {modId}:{pack} not given to {playerKey}: {why}");
            packNotGiven[owed] = why;
            return false;
        }

        if (BlockId(modId, pack) is not { } id) return NotGiven("the pack is not a registered prop");
        try
        {
            if (Players.All.FirstOrDefault(p => p.InGame && Legends.PlayerKey(p.Entity) == playerKey) is not { } player)
                return NotGiven("that player isn't in the game");
            var given = await Items.Give(player.Entity, new ItemId(id), 1, options: GiveOptions.AllOrNothing);
            if (given.Status != ItemsStatus.Done) return NotGiven($"{given.Status} {given.Message}");
            packNotGiven.Remove(owed);
            Log.Info($"items: gave 1 {modId}:{pack} to {player.Name}");
            return true;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            return NotGiven(ex.Message);
        }
    }

    [Command("legends camps", Description = "Every camp a Living mod's pack unpacked in this world, with its pieces", Permission = CommandPermission.Everyone)]
    string CampsCommand(CommandContext c)
    {
        var answer = Legends.Packs.List();
        Log.Info(answer);
        return answer;
    }

    [Command("legends test packs", Description = "Test: the next unpacks treat one piece as refused, to try all or nothing on purpose: legends test packs fail <piece number>|off", Permission = CommandPermission.Admin)]
    string TestPacksCommand(CommandContext c, [Greedy] string text = "")
    {
        var parts = text.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string answer;
        if (parts is ["fail", "off"])
        {
            Legends.Packs.FailPiece = null;
            answer = "packs: pieces place as normal";
        }
        else if (parts is ["fail", var number] && int.TryParse(number, out var n) && n is >= 1 and <= 8)
        {
            Legends.Packs.FailPiece = n;
            answer = $"packs: piece {n} fails until legends test packs fail off";
        }
        else return "legends test packs fail <piece number>|off (a piece number is 1 to 8)";
        Log.Info(answer);
        return answer;
    }

    // ---- Mod links

    [Command("legends links", Description = "Every value the Living mods share, read now (player values for that player, or you): legends links [player name]", Permission = CommandPermission.Everyone)]
    string LinksCommand(CommandContext c, [Greedy] string text = "")
    {
        string? key = null;
        if (text.Trim().Length > 0)
        {
            if (PlayerNamed(c, text) is not { } named) return NoSuchPlayer(text);
            key = Legends.PlayerKey(named.Entity);
        }
        else if (Caller(c) is { } me) key = Legends.PlayerKey(me.Entity);
        var answer = Legends.Links.List(key);
        Log.Info(answer);
        return answer;
    }

    [Command("legends links here", Description = "Whether a Living mod is here: loaded by Kiln and let in by core: legends links here <mod id>", Permission = CommandPermission.Everyone)]
    string LinksHereCommand(CommandContext c, [Greedy] string text = "")
    {
        var modId = text.Trim();
        if (modId.Length == 0) return "legends links here <mod id>";
        var answer = Legends.Links.Here(modId);
        Log.Info(answer);
        return answer;
    }

    // ---- An item's look on the ground

    [Command("legends test drop", Description = "Test: drops one of a Living mod's items, or a game item, at a player's feet (yours with no name), with none of the game's drop rules: legends test drop <mod>:<name>|<game item> [player name]", Permission = CommandPermission.Admin)]
    string TestDropCommand(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        string Refuse(string why)
        {
            Log.Info($"items: drop '{text.Trim()}' refused: {why}");
            return why;
        }
        var (ok, problem, id, name, playerName) = Legends.Items.ParseDrop(text);
        if (!ok) return Refuse(problem);
        if (id == 0)
        {
            ItemInfo? item;
            try { item = Items.Lookup(name); }
            catch (KilnUnavailableException ex) { return Refuse(ex.Message); }
            if (item is null) return Refuse($"{name} is not an item here");
            id = item.Id.Value;
        }
        if (PlayerNamed(c, playerName) is not { } p) return Refuse(NoSuchPlayer(playerName));
        if (PosOf(p) is not { } at) return Refuse($"{p.Name}'s position isn't known");
        var shown = text.Trim().Split(' ')[0];
        _ = DropItem(id, at, shown, p.Name);
        return $"items: dropped 1 {shown} at {p.Name}'s feet";
    }

    // Spawn.Item answers with a Task; a command must not wait on the tick thread.
    async Task DropItem(uint id, WorldPosition at, string shown, string playerName)
    {
        try
        {
            await Spawn.Item(id, 1, at);
            Log.Info($"items: dropped 1 {shown} at {playerName}'s feet");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"items: drop '{shown}' refused: {ex.Message}");
        }
    }
}

// The one upright box along the world's axes that holds every box of a piece turned about +y by its facing, the way
// CampPacks turns a piece's offset, for core's room rays and the overlap check: X and Z are its centre from the piece's
// spot, Bottom its lowest y.
static class RoomBox
{
    // Core's own clamps on a box. A ray is never shorter than MinHalf, since Kiln throws on one whose ends are the same.
    public const double MinHalf = 0.05;
    public const double MaxHalf = 8;
    public const double MaxHeight = 16;

    // A sample's ground this far above or below the piece's is a boulder's top or a hole, not ground to stand on.
    const double MostOff = 0.6;
    const double Lift = 0.3;

    // The middle, then the corners round the box.
    public static IReadOnlyList<(string Name, double X, double Z)> Samples(double x, double z, double halfWidth, double halfDepth) =>
    [
        ("the middle", x, z),
        ("corner 1", x - halfWidth, z - halfDepth),
        ("corner 2", x + halfWidth, z - halfDepth),
        ("corner 3", x + halfWidth, z + halfDepth),
        ("corner 4", x - halfWidth, z + halfDepth),
    ];

    // Rounded to 3 places first: 10.8 - 10.2 is a little more than 0.6 in doubles.
    public static (double From, double To)? Ray(double pieceGround, double sampleGround, double top)
    {
        if (Math.Abs(Math.Round(sampleGround - pieceGround, 3)) > MostOff) return null;
        var from = sampleGround + Lift;
        return (from, Math.Max(top, from + MinHalf));
    }

    public static (double X, double Z, double HalfWidth, double HalfDepth, double Bottom, double Height) Around(IReadOnlyList<BoxSpec> boxes, double facing)
    {
        var (sin, cos) = Math.SinCos(facing * Math.PI / 180);
        var (minX, maxX, minZ, maxZ) = (double.MaxValue, double.MinValue, double.MaxValue, double.MinValue);
        var (bottom, top) = (double.MaxValue, double.MinValue);
        foreach (var b in boxes)
        {
            var x = b.X * cos + b.Z * sin;
            var z = -b.X * sin + b.Z * cos;
            var halfX = Math.Abs(cos) * b.Width / 2 + Math.Abs(sin) * b.Depth / 2;
            var halfZ = Math.Abs(sin) * b.Width / 2 + Math.Abs(cos) * b.Depth / 2;
            (minX, maxX) = (Math.Min(minX, x - halfX), Math.Max(maxX, x + halfX));
            (minZ, maxZ) = (Math.Min(minZ, z - halfZ), Math.Max(maxZ, z + halfZ));
            (bottom, top) = (Math.Min(bottom, b.Y - b.Height / 2), Math.Max(top, b.Y + b.Height / 2));
        }
        return ((minX + maxX) / 2, (minZ + maxZ) / 2,
            Math.Clamp((maxX - minX) / 2, MinHalf, MaxHalf), Math.Clamp((maxZ - minZ) / 2, MinHalf, MaxHalf),
            bottom, Math.Clamp(top - bottom, MinHalf, MaxHeight));
    }
}

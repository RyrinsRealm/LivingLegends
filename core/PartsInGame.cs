using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.CompilerServices;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Kiln's side of the 1.5 parts: the hip (Kiln's attachments), camp packs (BuildEvent, Build.PlaceProp and RemoveProp),
// mod links and their commands, and `legends test drop` for an item's look on the ground.
public sealed partial class LivingLegendsMod
{
    // What core hung at a hip, by mod and player.
    readonly Dictionary<(string ModId, EntityId Player), HipHold> hipHeld = new();
    // Requests a mod made and holds it ended, kept for core's tick: Kiln ended a hold made inside another mod's call with
    // NotOwner in a game, so only the tick calls Kiln for the hip.
    readonly Dictionary<(string ModId, EntityId Player), uint> hipAsked = new();
    readonly HashSet<(string ModId, EntityId Player)> hipToEnd = new();
    // Requests already logged as not hung, so the log hears it once until it hangs.
    readonly HashSet<(string ModId, EntityId Player)> hipToldNotHung = new();
    // Each hip player's key, so a player who reconnects with a new body gets their models back.
    readonly Dictionary<EntityId, string> hipKeys = new();
    IDisposable? buildEvents;
    // Packs placed, waiting for core's tick: Kiln's body check runs only in the tick's Pre or Post handler.
    readonly ConcurrentQueue<BuildEvent> unpacksDue = new();
    // While a pack unpacks: where core put each piece down this tick, so taking it up again doesn't wait on a search,
    // and the pack's own prop core took up, which may still stand for a step and must not count against the room.
    readonly List<(string ModId, string Prop, double X, double Y, double Z, EntityId Entity)> justPlaced = new();
    readonly List<EntityId> justRemoved = new();
    bool unpacking;
    bool toldPropsUnseen;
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
        Legends.Hip.Current = HipPlayerNow;
        Legends.Hip.EndedWhy = (modId, player) => hipHeld.TryGetValue((modId, player), out var held) ? held.Reason : "core held nothing";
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
        foreach (var held in hipHeld.Values) held.End();
        hipHeld.Clear();
        hipAsked.Clear();
        hipToEnd.Clear();
        hipToldNotHung.Clear();
        hipKeys.Clear();
        toldPropsUnseen = false;
        Legends.Hip.Clear();
        unpacksDue.Clear();
        prompts.Clear();
        Legends.Packs.Use([]);
    }

    // ---- The hip

    // Only recorded: KeepHip hangs it from core's tick.
    internal bool AttachAtHip(string modId, EntityId player, uint propId)
    {
        if (!Ready || !Capabilities.Is("attachments.slot")) return false;
        if (hipHeld.ContainsKey((modId, player))) hipToEnd.Add((modId, player));
        hipAsked[(modId, player)] = propId;
        return true;
    }

    internal bool DetachFromHip(string modId, EntityId player)
    {
        var asked = hipAsked.Remove((modId, player));
        hipToldNotHung.Remove((modId, player));
        if (!hipHeld.ContainsKey((modId, player))) return asked;
        hipToEnd.Add((modId, player));
        return true;
    }

    // Each second: a death, a reconnect or a world change ends Kiln's relation, and a player away has nothing at the hip.
    // Holds to end go before requests hang, so a model shown again on the same player replaces the old one.
    void KeepHip()
    {
        foreach (var line in Legends.Hip.Keep(HipIsOn)) Log.Info(line);
        foreach (var key in hipToEnd)
            if (hipHeld.Remove(key, out var old)) old.End();
        hipToEnd.Clear();
        HangAsked();
        foreach (var ((modId, player), held) in hipHeld)
            if (held.StillPending()) Log.Info($"hip: {modId}:{PropAtHip(modId, player)} on {player} still pending after 5 s");
    }

    void HangAsked()
    {
        foreach (var ((modId, player), propId) in hipAsked.ToList())
        {
            var (hold, why) = HipHold.Hang(propId, player);
            if (hold is null)
            {
                if (hipToldNotHung.Add((modId, player))) Log.Warn($"hip: {modId}'s model not hung on {player}: {why}");
                continue;
            }
            hipAsked.Remove((modId, player));
            hipToldNotHung.Remove((modId, player));
            hipHeld[(modId, player)] = hold;
            hipKeys[player] = Legends.PlayerKey(player);
            Log.Info($"hip: {modId}:{PropAtHip(modId, player)} hung on {player} from core's tick");
        }
    }

    // Players off for a moment: nobody counts as gone.
    EntityId? HipPlayerNow(EntityId player)
    {
        try
        {
            if (Players.Find(player) is { InGame: true }) return player;
            if (!hipKeys.TryGetValue(player, out var key)) return null;
            if (Players.All.FirstOrDefault(p => p.InGame && Legends.PlayerKey(p.Entity) == key) is not { } back) return null;
            // The new body needs the key too: Kiln may not take the model on it before they leave again.
            hipKeys[back.Entity] = key;
            return back.Entity;
        }
        catch (KilnUnavailableException) { return player; }
    }

    static string PropAtHip(string modId, EntityId player) =>
        Legends.Hip.All.FirstOrDefault(s => s.ModId == modId && s.Player == player).Prop ?? "?";

    // A request the tick hasn't hung yet counts as held, so Keep doesn't ask for it again.
    bool HipIsOn(string modId, EntityId player) =>
        hipAsked.ContainsKey((modId, player)) || (hipHeld.TryGetValue((modId, player), out var held) && held.IsOn);

    [Command("legends hip", Description = "What Kiln holds at each player's hip for the Living mods, with where the prop and the player are", Permission = CommandPermission.Everyone)]
    string HipCommand(CommandContext c)
    {
        var all = Legends.Hip.All;
        var lines = new List<string> { $"hip: {all.Count} held" };
        foreach (var (modId, player, prop) in all)
            lines.Add(HipModels.Report(modId, prop, player, HipStatus(modId, player), PropPosition(modId, player), PlayerPosition(player)));
        foreach (var line in lines) Log.Info(line);
        return string.Join("\n", lines);
    }

    string HipStatus(string modId, EntityId player)
    {
        if (hipAsked.ContainsKey((modId, player))) return "asked, not hung yet";
        if (!hipHeld.TryGetValue((modId, player), out var held)) return "not held: core holds nothing for it";
        return held.Status;
    }

    (double X, double Y, double Z)? PropPosition(string modId, EntityId player)
    {
        if (!hipHeld.TryGetValue((modId, player), out var held)) return null;
        try { return Build.Prop(held.Prop)?.Position is { } at ? (at.X, at.Y, at.Z) : null; }
        catch (Exception ex) when (ex is KilnUnavailableException or BuildException or InvalidOperationException) { return null; }
    }

    static (double X, double Y, double Z)? PlayerPosition(EntityId player)
    {
        try { return Players.PositionOf(player) is { } at ? (at.X, at.Y, at.Z) : null; }
        catch (KilnUnavailableException) { return null; }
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
        if (!ok) TellPlayer(e.Player, message);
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

    // Whether a piece has room where it would go: its boxes, or its item's placement box, clear of rock and terrain with
    // ground under them (the body check), and of every other prop and wall by its extent (the body check sees only an
    // entity's origin) where Kiln can size them. Tick thread: the unpack runs from OnPre.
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
            // Lifted off the ground a little, so uneven ground under a 3 m box doesn't read as rock; support is still
            // looked for 0.5 m below the lifted feet. The voxel samples only: the entity origin check would count props
            // the overlap below already finds, and full clearance asks for a collider check Kiln may not be able to give.
            const double Lift = 0.25;
            var body = Queries.CheckBodyPlacement(new BodyPlacementRequest(new WorldPosition(x, bottom + Lift, z), box.HalfWidth, box.HalfDepth,
                Math.Max(box.Height - Lift, RoomBox.MinHalf))
            {
                RequiredCoverage = BodyPlacementCoverage.VoxelSupportSamples | BodyPlacementCoverage.VoxelHeadroomSamples,
            });
            if (body.Status == BodyPlacementStatus.Blocked) return (false, $"rock or ground in the way: {body.Reason}");
            if (body.Status != BodyPlacementStatus.Candidate) return (null, $"{body.Status}: {body.Reason}");
            var overlap = Build.PropsOverlapping(new WorldPosition(x - box.HalfWidth, bottom, z - box.HalfDepth),
                new WorldPosition(x + box.HalfWidth, bottom + box.Height, z + box.HalfDepth), PropExtent.Model, PropFilter.All);
            if (overlap.Matches.FirstOrDefault(m => !justRemoved.Contains(m.Prop.Entity)) is { } other) return (false, $"{other.DisplayName} is in the way");
            if (overlap.Complete) return (true, "");
            // A dedicated server's game data has no models, so Kiln can't size props there and the body check's answer
            // stands. Anywhere else an unfinished answer may be hiding a prop.
            if (!Client.IsDedicatedServer) return (null, overlap.Reason);
            if (!toldPropsUnseen)
            {
                toldPropsUnseen = true;
                Log.Info("packs: props aren't checked for room on this server (Kiln can't see their size)");
            }
            return (true, "");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or BuildException or InvalidOperationException or ArgumentException)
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

    // Whether the whole pack reached the bag, known once the game has run the give.
    async Task<bool> GivePackConfirmed(string playerKey, string modId, string pack)
    {
        if (BlockId(modId, pack) is not { } id) return false;
        try
        {
            if (Players.All.FirstOrDefault(p => p.InGame && Legends.PlayerKey(p.Entity) == playerKey) is not { } player) return false;
            var given = await Items.Give(player.Entity, new ItemId(id), 1, options: GiveOptions.AllOrNothing);
            if (given.Status != ItemsStatus.Done)
            {
                Log.Warn($"items: {modId}:{pack} for {player.Name}: {given.Status} {given.Message}");
                return false;
            }
            Log.Info($"items: gave 1 {modId}:{pack} to {player.Name}");
            return true;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"items: {modId}:{pack} not given to {playerKey}: {ex.Message}");
            return false;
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

// One prop core spawned and attached to a player's pelvis. Kept out of LivingLegendsMod's own fields and methods: a Kiln
// runtime older than the SDK's has no attachments, and core must still load there (TestKit 0.2.0-dev.31.33 is one).
sealed class HipHold(AttachmentHandle handle, EntityId prop)
{
    // The pelvis joint's axes are x up, y the wearer's left and z forward. The model hangs from its origin at the right
    // edge of the belt, a little forward and below the joint, where a belt lantern sits. Not yet seen in a game.
    static readonly Vector3 HipOffset = new(-0.05f, -0.26f, 0.04f);
    // A glTF's up is +y; this turns it to the joint's up (+x) and leaves its +z facing forward.
    static readonly Quaternion HipTurn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2);

    readonly long hungAt = Environment.TickCount64;
    bool toldPending;

    public EntityId Prop => prop;

    public bool IsOn => handle.Current.Status is AttachmentStatus.Pending or AttachmentStatus.Active;

    public string Reason => handle.Current.Reason.ToString();

    // "Active", or "Ended: NotOwner" when Kiln gives a reason.
    public string Status
    {
        get
        {
            var now = handle.Current;
            return now.Reason == AttachmentReason.None ? now.Status.ToString() : $"{now.Status}: {now.Reason}";
        }
    }

    // True once, when Kiln has held the request pending for 5 seconds.
    public bool StillPending()
    {
        if (toldPending || handle.Current.Status != AttachmentStatus.Pending || Environment.TickCount64 - hungAt < 5000) return false;
        toldPending = true;
        return true;
    }

    // Spawns the prop's own entity at the player and attaches it to their pelvis; no hold, and why, when Kiln can't.
    public static (HipHold? Hold, string Why) Hang(uint propId, EntityId player)
    {
        try
        {
            // The server's own slot numbers, by name: Kiln's Slot enum need not agree with them (attachments.md).
            var (pelvis, why) = HipSlot.Find(GameTypes.Find("keen::AttachmentSlot")?.EnumValues, "Pelvis");
            if (pelvis is not { } slot) return (null, why);
            if (Build.TemplateOf(propId) is not { } template) return (null, $"no template places 0x{propId:x8}");
            if (Players.PositionOf(player) is not { } at) return (null, "the player's position isn't known");
            // Never saved: a crash or an autosave would otherwise leave a stray prop in the world.
            var spawned = Spawn.TryEntity(template, at, 0, new SpawnOptions { Flags = SpawnFlags.Transient });
            if (!spawned.Ok) return (null, $"the prop wasn't spawned: {spawned.Reason}");
            if (Attachments.Capture(EntityRef.Of(player)) is not { } parent || Attachments.Capture(spawned.Entity) is not { } child)
            {
                Spawn.Destroy(spawned.Entity.Id);
                return (null, "Kiln could not capture the player or the prop");
            }
            var start = Attachments.Attach(new AttachmentRelation(parent, child, AttachmentTarget.Point(slot),
                new AttachmentOffset(HipOffset, HipTurn), InheritScale: false));
            if (start.Handle is not { } handle)
            {
                Spawn.Destroy(spawned.Entity.Id);
                return (null, $"Kiln refused the attachment: {start.Reason}");
            }
            return (new HipHold(handle, spawned.Entity.Id), "");
        }
        catch (KilnUnavailableException ex) { return (null, ex.Message); }
    }

    public void End()
    {
        handle.End();
        // Without spawn.destroy the prop stays where it was spawned.
        try { Spawn.Destroy(prop); }
        catch (KilnUnavailableException) { }
    }
}

// A slot of keen::AttachmentSlot by its name, from the values the running game reports.
static class HipSlot
{
    public static (byte? Slot, string Why) Find(IReadOnlyList<(string Name, long Value)>? values, string name)
    {
        if (values is null) return (null, "the game has no keen::AttachmentSlot here");
        var found = values.Where(v => v.Name == name).ToList();
        if (found.Count == 0) return (null, $"keen::AttachmentSlot has no {name}");
        if (found.Count > 1) return (null, $"keen::AttachmentSlot has {name} twice");
        var value = found[0].Value;
        // A point slot is one of the server's 36.
        if (value is < 0 or > 35) return (null, $"keen::AttachmentSlot's {name} is {value}, not a slot from 0 to 35");
        return ((byte)value, "");
    }
}

// The one upright box along the world's axes that holds every box of a piece turned about +y by its facing, the way
// CampPacks turns a piece's offset, for Kiln's body check: X and Z are its centre from the piece's spot, Bottom its
// lowest y.
static class RoomBox
{
    // Kiln's limits on a body's box (BodyPlacementRequest).
    public const double MinHalf = 0.05;
    public const double MaxHalf = 8;
    public const double MaxHeight = 16;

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

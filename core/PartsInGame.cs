using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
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
        Legends.Packs.Fits = PackFits;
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
        Legends.Packs.Owed = State.PacksOwed;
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
        playersIn.Clear();
        unbreakableTold.Clear();
        breakableTold.Clear();
        // Before the camps are let go and while Owed is still the save's list, which a server's shutdown save writes.
        var owed = Legends.Packs.WorldEnded();
        if (owed > 0) Log.Info($"packs: {owed} packs still on their way are owed to their players at their next join");
        Legends.Packs.Use([]);
        Legends.Packs.Owed = [];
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

    // Each second: pieces gone soon after unpacking, camps that lost a piece, prompts for camps without one, god mode on
    // pieces that loaded in again, and owed packs for players who just joined.
    void KeepCamps()
    {
        RetryUnpacks();
        foreach (var line in Legends.Packs.Watch()) Log.Info(line);
        _ = TellLost();
        foreach (var camp in Legends.Packs.All)
        {
            KeepPrompt(camp);
            KeepUnbreakable(camp);
        }
        GiveOwedToJoined();
    }

    async Task TellLost()
    {
        foreach (var (playerKey, line) in await Legends.Packs.Lost()) TellPlayer(playerKey, line);
    }

    // Players in the game at the last second, by key: one who wasn't has just joined (or loaded the world).
    readonly HashSet<string> playersIn = [];

    void GiveOwedToJoined()
    {
        List<Player> inGame;
        try { inGame = Players.All.Where(p => p.InGame).ToList(); }
        catch (KilnUnavailableException) { return; }
        var keys = new HashSet<string>();
        foreach (var p in inGame)
        {
            var key = Legends.PlayerKey(p.Entity);
            keys.Add(key);
            if (!playersIn.Contains(key)) _ = TellJoined(p.Entity, key);
        }
        playersIn.Clear();
        playersIn.UnionWith(keys);
    }

    async Task TellJoined(EntityId player, string playerKey)
    {
        foreach (var line in await Legends.Packs.Joined(playerKey)) TellPlayer(player, line);
    }

    // Entities core made unbreakable, or logged as not, so each is logged once. Kiln lets go of an entity that unloads,
    // and the piece comes back as a new one.
    readonly HashSet<EntityId> unbreakableTold = [];
    readonly HashSet<EntityId> breakableTold = [];

    // Only where a player is near: Build.Props lists loaded props alone.
    void KeepUnbreakable(Camp camp)
    {
        foreach (var piece in camp.Pieces)
        {
            var at = new WorldPosition(piece.X, piece.Y, piece.Z);
            if (BlockId(camp.ModId, piece.Prop) is not { } id) continue;
            try
            {
                if (!PlayerNear(at)) continue;
            }
            catch (KilnUnavailableException) { return; }
            if (PropNear(id, at) is { } prop) MakeUnbreakable(camp, piece, prop.Entity);
        }
    }

    // Right after its pieces went down, on the entities Build.PlaceProp answered.
    void MakePlacedUnbreakable(Camp camp)
    {
        foreach (var piece in camp.Pieces)
        {
            var mine = justPlaced.FindIndex(p => p.ModId == camp.ModId && p.Prop == piece.Prop && p.X == piece.X && p.Y == piece.Y && p.Z == piece.Z);
            if (mine >= 0) MakeUnbreakable(camp, piece, justPlaced[mine].Entity);
        }
    }

    // Kiln's god mode drops every hit on the piece before it lands. A hold that didn't take is tried again the next second.
    void MakeUnbreakable(Camp camp, CampPiece piece, EntityId entity)
    {
        var name = $"packs: {camp.ModId}:{camp.Pack}'s {piece.Prop} for {camp.PlayerKey}";
        string why;
        try
        {
            if (Combat.IsInvulnerable(entity)) return;
            Combat.SetInvulnerable(entity, true);
            if (Combat.IsInvulnerable(entity))
            {
                if (unbreakableTold.Add(entity)) Log.Info($"{name} can't be broken now");
                return;
            }
            why = "Kiln's god mode didn't take";
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException) { why = ex.Message; }
        if (breakableTold.Add(entity)) Log.Info($"{name} could not be made unbreakable: {why}");
    }

    // Whether a piece's own prop still stands within 0.5 m of where core put it down; null when Kiln can't say.
    static bool? PieceStands(string modId, CampPiece piece)
    {
        if (BlockId(modId, piece.Prop) is not { } id) return null;
        const double Reach = 0.5;
        try
        {
            var at = new WorldPosition(piece.X, piece.Y, piece.Z);
            // Build.Props lists only loaded props, and only a player keeps the world loaded. This runs every second for
            // every piece of every camp, so with nobody near, Kiln isn't asked about props at all.
            if (!PlayerNear(at)) return null;
            if (Build.TemplateOf(id) is not { } template) return null;
            return Build.Props(new WorldPosition(at.X - Reach, at.Y - Reach, at.Z - Reach), new WorldPosition(at.X + Reach, at.Y + Reach, at.Z + Reach), PropFilter.All)
                .Any(p => p.Template == template && p.Position.DistanceTo(at) <= Reach);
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
            if (ok && Legends.Packs.Of(pack.ModId, playerKey).LastOrDefault() is { } camp)
            {
                MakePlacedUnbreakable(camp);
                PromptPackUp(camp);
            }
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
                if (ok && Legends.Packs.All.LastOrDefault(c => c.PlayerKey == playerKey) is { } camp)
                {
                    MakePlacedUnbreakable(camp);
                    PromptPackUp(camp);
                }
        }
        finally
        {
            unpacking = false;
            justPlaced.Clear();
            justRemoved.Clear();
        }
        foreach (var (playerKey, ok, message) in settled)
            if (!ok) TellPlayer(playerKey, message);
    }

    void TellPlayer(string playerKey, string message)
    {
        Player? player;
        try { player = Players.All.FirstOrDefault(p => p.InGame && Legends.PlayerKey(p.Entity) == playerKey); }
        catch (KilnUnavailableException) { player = null; }
        if (player is not null) TellPlayer(player.Entity, message);
        else Log.Info($"packs: '{message}' was not shown: {playerKey} isn't in the game");
    }

    // On the game's own line under the +XP line, which shows with a server's text chat off. A game that can't draw it
    // gets Kiln's toast, and a player without Kiln gets chat.
    void TellPlayer(EntityId player, string message)
    {
        try
        {
            var shown = Notices.ShowAt(player, message, NoticePlace.GameLine, ToastKind.Info, 8, true);
            if (shown.Ok) Log.Info($"packs: told {Players.Find(player)?.Name ?? player.ToString()} ({shown.Delivery}): {message}");
            else Log.Info($"packs: '{message}' was not shown: {shown.Reason}");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Info($"packs: '{message}' was not shown: {ex.Message}");
        }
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
            var (min, max) = (new WorldPosition(x - box.HalfWidth, bottom, z - box.HalfDepth), new WorldPosition(x + box.HalfWidth, bottom + box.Height, z + box.HalfDepth));
            var overlap = Build.PropsOverlapping(min, max, PropExtent.Collider, PropFilter.All);
            // A plant stays where it is and may poke through the tent's floor.
            bool Counts(PlacedProp p) => !justRemoved.Contains(p.Entity) && !RoomBox.IsScatter(p.TemplateName, p.DisplayName);
            if (overlap.Matches.FirstOrDefault(m => Counts(m.Prop)) is { } other) return (false, $"{other.DisplayName} is in the way");
            if (overlap.Complete) return (true, "");
            // The pack's placing box doesn't keep the ghost off a wall (test.5), so whatever Kiln couldn't measure in the
            // piece's space is asked on its own, and one it still can't measure is in the way.
            Log.Info($"packs: things near {modId}:{piece.Prop} couldn't all be measured: {overlap.Reason}; each thing in its space was asked on its own");
            var space = new WorldAabb(min, max);
            var matched = overlap.Matches.Select(m => m.Prop.Entity).ToHashSet();
            foreach (var near in Build.Props(min, max, PropFilter.All))
            {
                if (matched.Contains(near.Entity) || !Counts(near)) continue;
                if (Build.PropColliderBounds(near.Entity) is not { } measured) continue;
                if (measured.ColliderKnown && (measured.Collider is not { } collider || !collider.Intersects(space))) continue;
                return (false, $"{near.DisplayName} is in the way");
            }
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

    // A trial give the game rolls back: whether one pack would go into the player's bag now. Null is Kiln not able to tell.
    async Task<(bool? Fits, string Why)> PackFits(string playerKey, string modId, string pack)
    {
        if (BlockId(modId, pack) is not { } id) return (null, "the pack is not a registered prop");
        try
        {
            if (Players.All.FirstOrDefault(p => p.InGame && Legends.PlayerKey(p.Entity) == playerKey) is not { } player)
                return (null, "that player isn't in the game");
            var trial = await Items.Give(player.Entity, new ItemId(id), 1, options: GiveOptions.AllOrNothing | GiveOptions.DryRun);
            return trial.Status switch
            {
                ItemsStatus.Done => (true, ""),
                ItemsStatus.NoRoom or ItemsStatus.Partial => (false, trial.Status.ToString()),
                _ => (null, $"{trial.Status} {trial.Message}"),
            };
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            return (null, ex.Message);
        }
    }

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

    [Command("legends test camps", Description = "Test: takes up one piece (1 to 8, the pack's order) of a player's newest camp (yours with no name) without packing up, so core finds the camp lost a piece: legends test camps lose <piece number> [player name]", Permission = CommandPermission.Admin)]
    string TestCampsCommand(CommandContext c, [Greedy] string text = "")
    {
        const string Usage = "legends test camps lose <piece number> [player name]";
        if (!Ready) return Idle;
        var parts = text.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || !parts[0].Equals("lose", StringComparison.OrdinalIgnoreCase)) return Usage;
        if (!int.TryParse(parts[1], out var n) || n is < 1 or > 8) return $"{Usage} (a piece number is 1 to 8, not {parts[1]})";
        var name = parts.Length > 2 ? parts[2] : "";
        if (PlayerNamed(c, name) is not { } p) return $"{Usage}: {NoSuchPlayer(name)}";
        var (_, answer) = Legends.Packs.Lose(Legends.PlayerKey(p.Entity), n);
        Log.Info(answer);
        return answer;
    }

    // Test.6 fills a bag on purpose with something cheap that is easy to take back out again.
    const string Twigs = "Material_T1_Twigs";

    [Command("legends test fill", Description = "Test: fills every empty slot of a player's bag (yours with no name) with one Twigs each, so a full bag can be tried: legends test fill [player name]", Permission = CommandPermission.Admin)]
    Task TestFillCommand(CommandContext c, [Greedy] string text = "") => Answered(c, () => FillBag(c, text));

    [Command("legends test unfill", Description = "Test: takes back the Twigs legends test fill put in a player's bag (yours with no name) and leaves the player's own: legends test unfill [player name]", Permission = CommandPermission.Admin)]
    Task TestUnfillCommand(CommandContext c, [Greedy] string text = "") => Answered(c, () => UnfillBag(c, text));

    // The gives and takes answer a step later; the command's reply waits for them.
    static async Task Answered(CommandContext c, Func<Task<string>> run) => c.Reply(await run());

    async Task<string> FillBag(CommandContext c, string text)
    {
        if (!Ready) return Idle;
        if (!Capabilities.Is("kiln.items")) return $"test: no bags here: {Capabilities.Why("kiln.items")}";
        if (PlayerNamed(c, text) is not { } p) return NoSuchPlayer(text);
        if (Items.Read(p.Entity) is not { } bag) return $"test: {p.Name}'s bag can't be read";
        var empty = bag.FreeSlots();
        if (empty == 0) return Logged($"test: {p.Name}'s bag has no empty slot");
        if (Items.Lookup(Twigs) is not { } twigs) return $"test: {Twigs} is not an item here";
        // The world may close, or the player leave, while the gives are answered; the count belongs to who they started with.
        var state = State;
        var key = Legends.PlayerKey(p.Entity);
        var had = bag.Count(twigs.Id);
        var filled = 0;
        // One give per slot, unstacked, so each Twigs takes a slot of its own.
        for (var i = 0; i < empty; i++)
            if ((await Items.Give(p.Entity, Twigs, 1, options: GiveOptions.NoMerge)).Status == ItemsStatus.Done) filled++;
        state.FilledTwigs.Add(key, had, filled);
        return Logged($"test: filled {filled} empty slots of {p.Name}'s bag with Twigs");
    }

    async Task<string> UnfillBag(CommandContext c, string text)
    {
        if (!Ready) return Idle;
        if (!Capabilities.Is("kiln.items")) return $"test: no bags here: {Capabilities.Why("kiln.items")}";
        if (PlayerNamed(c, text) is not { } p) return NoSuchPlayer(text);
        if (Items.Lookup(Twigs) is not { } twigs) return $"test: {Twigs} is not an item here";
        if (Items.Read(p.Entity) is not { } bag) return $"test: {p.Name}'s bag can't be read";
        var state = State;
        var key = Legends.PlayerKey(p.Entity);
        if (state.FilledTwigs.ToTakeBack(key, bag.Count(twigs.Id)) is not { } count)
            return Logged($"test: core has no count of Twigs put in {p.Name}'s bag, so it took none");
        if (count == 0)
        {
            // Fill's are used up. An old count would take the player's own once they pick up more.
            state.FilledTwigs.Forget(key);
            return Logged($"test: {p.Name} has no Twigs to take back");
        }
        var taken = await Items.Take(p.Entity, twigs.Id, count);
        if (taken.Status != ItemsStatus.Done) return Logged($"test: Twigs not taken back from {p.Name}: {taken.Status} {taken.Message}");
        state.FilledTwigs.Forget(key);
        return Logged($"test: took back {count} Twigs from {p.Name}");
    }

    string Logged(string line)
    {
        Log.Info(line);
        return line;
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
static partial class RoomBox
{
    // Core's own clamps on a box. A ray is never shorter than MinHalf, since Kiln throws on one whose ends are the same.
    public const double MinHalf = 0.05;
    public const double MaxHalf = 8;
    public const double MaxHeight = 16;

    static readonly string[] TreeEnds = ["tree", "trees", "palm", "pine", "mangrove", "stump", "trunk", "cactus"];
    static readonly string[] TreeStarts = ["bamboo", "banana", "yucca"];
    static readonly string[] PlantEnds = ["fern", "grass", "bush", "flower", "plant", "berry", "berries", "mushroom", "mushrooms"];
    static readonly HashSet<string> Plants =
    [
        "artichoke", "bean", "cabbage", "pomegranate", "thyme", "wolfsbane", "gentian", "hazelnut", "beets", "chamomille",
        "flax", "indigo", "nettle", "saffron", "aloe", "corn", "tomato", "pepper", "rooibos", "sage", "sugarcane", "pumpkin",
        "lycopodium", "reed", "cattails", "papyrus", "gunnera", "algae", "taro", "ginger", "rice", "shiitake", "stjohnswort",
        "lily", "daylily", "claw", "coffee",
    ];

    // Whether a thing is one of the world's plants, which stay where they are when a camp goes up, by its template or by
    // the name players read: Kiln has no plant group for props, and the game's Scatter_ templates hold its trees and
    // stumps too. A name this doesn't know is in the way: a refusal is safe, going up through a tree is not.
    public static bool IsScatter(string templateName, string displayName)
    {
        var (template, shown) = (Words(templateName), Words(displayName));
        return !IsTree(template) && !IsTree(shown) && (IsPlant(templateName, template) || IsPlant(displayName, shown));
    }

    // "Scatter_Loot_Wetland_Above_MangroveTree_01_a" becomes scatter, loot, wetland, above, mangrove, tree, a. Tall Trees is
    // a region's name and says nothing about the thing.
    static List<string> Words(string name)
    {
        var words = new List<string>();
        foreach (var match in Word().EnumerateMatches(name))
        {
            var word = name.Substring(match.Index, match.Length).ToLowerInvariant();
            if (word == "trees" && words is [.., "tall"]) words.RemoveAt(words.Count - 1);
            else words.Add(word);
        }
        return words;
    }

    [GeneratedRegex("[A-Z]+(?![a-z])|[A-Z]?[a-z]+")]
    private static partial Regex Word();

    static bool EndsIn(string word, string[] ends) => ends.Any(e => word.EndsWith(e, StringComparison.Ordinal));

    static bool IsTree(List<string> words) => words.Any(w => EndsIn(w, TreeEnds) || TreeStarts.Any(s => w.StartsWith(s, StringComparison.Ordinal)));

    static bool IsPlant(string name, List<string> words)
    {
        // A bush twigs are picked from is a pickup to the game: LootPickup_Material_Wood_BushLeafless_Twigs_a.
        if (name.StartsWith("LootPickup_Material_Wood_Bush", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Pickup Material Wood Bush", StringComparison.OrdinalIgnoreCase))
            return words.Contains("twigs");
        return words is ["scatter", ..] && words.Any(w => Plants.Contains(w) || EndsIn(w, PlantEnds));
    }

    // A sample's ground this far above or below the piece's is a boulder's top or a hole, not ground to stand on.
    const double MostOff = 0.75;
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

    // Rounded to 3 places first: a corner 0.75 m off can come out a little more in doubles.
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

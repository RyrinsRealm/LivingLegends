using System.Numerics;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Kiln's side of the 1.5 parts: the hip (Kiln's attachments), camp packs (BuildEvent, Build.PlaceProp and RemoveProp),
// mod links and their commands, and `legends test drop` for an item's look on the ground.
public sealed partial class LivingLegendsMod
{
    // What core hung at a hip, by mod and player.
    readonly Dictionary<(string ModId, EntityId Player), HipHold> hipHeld = new();
    // Each hip player's key, so a player who reconnects with a new body gets their models back.
    readonly Dictionary<EntityId, string> hipKeys = new();
    IDisposable? buildEvents;
    // While a pack unpacks: where core put each piece down this tick, so taking it up again doesn't wait on a search.
    readonly List<(string ModId, string Prop, double X, double Y, double Z, EntityId Entity)> justPlaced = new();
    bool unpacking;

    // OnLoad. Where Kiln produces no BuildEvent a [Subscribe] fails the whole load, so packs ask first and stay
    // packs there.
    void ConnectParts()
    {
        Legends.Links.Log = Log.Info;
        Legends.Links.ShareLog = Log.Info;
        Legends.Packs.Log = Log.Info;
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
        if (AppDomain.CurrentDomain.GetData(CampsWorldKey) is true) return;
        AppDomain.CurrentDomain.SetData(CampsWorldKey, true);
        var forgotten = Legends.Packs.WorldStarted();
        if (forgotten > 0) Log.Info($"packs: forgot {forgotten} camps placed outside a base (the game doesn't keep their props)");
    }

    void EndParts()
    {
        foreach (var held in hipHeld.Values) held.End();
        hipHeld.Clear();
        hipKeys.Clear();
        Legends.Hip.Clear();
        Legends.Packs.Use([]);
    }

    // ---- The hip

    internal bool AttachAtHip(string modId, EntityId player, uint propId)
    {
        if (!Ready || !Capabilities.Is("attachments.slot")) return false;
        if (hipHeld.Remove((modId, player), out var old)) old.End();
        var (hold, why) = HipHold.Hang(propId, player);
        if (hold is null)
        {
            Log.Warn($"hip: {modId}'s model not hung on {player}: {why}");
            return false;
        }
        hipHeld[(modId, player)] = hold;
        hipKeys[player] = Legends.PlayerKey(player);
        return true;
    }

    internal bool DetachFromHip(string modId, EntityId player)
    {
        if (!hipHeld.Remove((modId, player), out var held)) return false;
        held.End();
        return true;
    }

    // Each second: a death, a reconnect or a world change ends Kiln's relation, and a player away has nothing at the hip.
    void KeepHip()
    {
        if (Legends.Hip.All.Count == 0) return;
        foreach (var line in Legends.Hip.Keep(HipIsOn)) Log.Info(line);
        foreach (var ((modId, player), held) in hipHeld)
            if (held.StillPending()) Log.Info($"hip: {modId}:{PropAtHip(modId, player)} on {player} still pending after 5 s");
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

    bool HipIsOn(string modId, EntityId player) => hipHeld.TryGetValue((modId, player), out var held) && held.IsOn;

    // ---- Camp packs

    // The game placed it already (BuildEvent comes after the step and can't be cancelled), so core takes it up again.
    void OnBuild(BuildEvent e)
    {
        if (!Ready || e.Outcome != BuildOutcome.Done) return;
        if (e.Kind == BuildKind.PlaceProp) Guard("packs", () => UnpackAt(e));
        else if (e.Kind == BuildKind.PickUpProp)
            Guard("packs", () => Legends.Packs.PickedUp(Legends.PlayerKey(e.Player), e.Position.X, e.Position.Y, e.Position.Z,
                (modId, piece) => PieceGone(modId, piece, e.Target)));
    }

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
        bool ok;
        string message;
        unpacking = true;
        try { (ok, message) = Legends.Packs.Unpack(pack.ModId, pack.Name, Legends.PlayerKey(e.Player), at.X, at.Y, at.Z, facing, inBase); }
        finally
        {
            unpacking = false;
            justPlaced.Clear();
        }
        if (ok) return;
        try
        {
            if (!Chat.Tell(e.Player, message)) Log.Info($"packs: '{message}' was not shown in chat");
        }
        catch (KilnUnavailableException ex) { Log.Info($"packs: '{message}' was not shown in chat: {ex.Message}"); }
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
        return true;
    }

    internal bool GivePack(string playerKey, string modId, string pack)
    {
        if (BlockId(modId, pack) is not { } id) return false;
        Player? player;
        try { player = Players.All.FirstOrDefault(p => p.InGame && Legends.PlayerKey(p.Entity) == playerKey); }
        catch (KilnUnavailableException) { return false; }
        if (player is null) return false;
        _ = GiveItem(player, id, pack, $"{modId}:{pack}", 1);
        return true;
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
    // The lantern model's up is its -z (so a hand holds it hanging down); this turns that to the joint's up.
    static readonly Quaternion HipTurn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.PI / 2);

    readonly long hungAt = Environment.TickCount64;
    bool toldPending;

    public bool IsOn => handle.Current.Status is AttachmentStatus.Pending or AttachmentStatus.Active;

    public string Reason => handle.Current.Reason.ToString();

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

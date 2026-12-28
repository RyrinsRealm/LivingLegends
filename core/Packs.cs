using System.Globalization;

namespace LivingLegends.Api;

// A camp pack: one of the mod's own props that, once placed, turns into its pieces (a tent, a bedroll, a campfire), and
// comes back as the pack when a player picks up any one of them. Registered after the props it names.
public sealed class PackSpec
{
    // The mod's registered prop that is the pack as it is placed.
    public string Pack { get; init; } = "";
    // 1 to 8, each one of the mod's registered beds or props, never the pack.
    public IReadOnlyList<PieceSpec> Pieces { get; init; } = [];
    // Asked before the pack unpacks: a text back refuses, and the player reads it on the line under their XP. Null: always fine.
    public Func<PackPlace, string?>? Check { get; init; }
    public Action<Camp>? Unpacked { get; init; }
    public Action<Camp>? PackedUp { get; init; }
}

// One piece of a pack: metres from the pack's spot in the pack's own axes (each -8 to 8), and its facing in degrees about
// the vertical (0 to 360) on top of the pack's.
public sealed class PieceSpec
{
    public string Prop { get; init; } = "";
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
    public double Facing { get; init; }
}

// Where a player put a pack down, for its Check.
public sealed class PackPlace
{
    public string PlayerKey { get; init; } = "";
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
    public double Facing { get; init; }
}

// A pack unpacked, kept with the world's Living Legends save (settable for that).
public sealed class Camp
{
    public string ModId { get; set; } = "";
    public string Pack { get; set; } = "";
    public string PlayerKey { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double Facing { get; set; }
    // The game keeps props placed inside a base over a restart, and none placed outside one.
    public bool InBase { get; set; }
    public List<CampPiece> Pieces { get; set; } = [];
}

// One piece of a camp, where core put it down.
public sealed class CampPiece
{
    public string Prop { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double Facing { get; set; }

    // The ground under the piece's spot, without its PieceSpec.Y: the room check measures slopes from here, not from a
    // piece a mod raised or sank.
    internal double Ground { get; set; }
}

// A pack owed back to a player whose camp the game took away, kept with the world's Living Legends save until it is in
// their bag (settable for that).
public sealed class OwedPack
{
    public string PlayerKey { get; set; } = "";
    public string ModId { get; set; } = "";
    public string Pack { get; set; } = "";
}

public sealed partial class ItemPipeline
{
    const int MaxPieces = 8;
    const double MaxOffset = 8;

    // Recorded as kind "pack" under the pack's name, with its prop's id; Kiln is never asked.
    public (bool Ok, string Message) Register(string modId, PackSpec spec)
    {
        var why = CheckMod(modId) ?? CheckPack(modId, spec);
        var known = why is null && Registered(modId, "pack", spec.Pack) is not null;
        var answer = Register(modId, "pack", spec.Pack, Guid.Empty, spec, why);
        if (!answer.Ok || known) return answer;
        foreach (var piece in spec.Pieces.Select(p => p.Prop).Distinct())
        {
            var made = Registered(modId, "prop", piece) ?? Registered(modId, "bed", piece);
            if (made?.Spec is PropSpec { PackPiece: true } or BedSpec { PackPiece: true }) continue;
            Log?.Invoke($"items: {modId}:{piece} is a piece of {spec.Pack} but isn't marked PackPiece, so hits can break it");
        }
        return answer;
    }

    string? CheckPack(string modId, PackSpec spec)
    {
        if (Registered(modId, "prop", spec.Pack) is null) return $"Pack '{spec.Pack}' is not a registered prop of {modId}";
        if (spec.Pieces is null || spec.Pieces.Count is 0 or > MaxPieces) return $"Pieces has {spec.Pieces?.Count ?? 0} pieces, not 1 to {MaxPieces}";
        for (var i = 0; i < spec.Pieces.Count; i++)
        {
            var field = $"Pieces[{i}]";
            if (spec.Pieces[i] is not { } piece) return $"{field} is null";
            if (piece.Prop == spec.Pack) return $"{field}.Prop '{piece.Prop}' is the pack itself";
            if (Registered(modId, "prop", piece.Prop) is null && Registered(modId, "bed", piece.Prop) is null)
                return $"{field}.Prop '{piece.Prop}' is not a registered bed or prop of {modId}";
            foreach (var (axis, n) in new[] { ("X", piece.X), ("Y", piece.Y), ("Z", piece.Z) })
                if (!(n >= -MaxOffset && n <= MaxOffset)) return $"{field}.{axis} is {Number(n)}, not -8 to 8 metres";
            if (!(piece.Facing >= 0 && piece.Facing <= 360)) return $"{field}.Facing is {Number(piece.Facing)}, not 0 to 360 degrees";
        }
        return null;
    }
}

// The camps the Living mods' packs unpacked in this world. Tick thread.
public sealed class CampPacks
{
    const string NoRoom = "There's no room to unpack here.";
    const string TooSteep = "The ground here is too steep to unpack.";
    const string CantCheck = "Couldn't check for room here; try again.";
    const string CantNow = "This pack can't be unpacked right now.";
    // Said while the earlier pack is waiting or owed, when there may be no camp at all.
    const string LastPackUnsettled = "Your last camp pack is still being sorted out; try again in a moment.";
    // How far a piece's ground may be above or below the pack's own spot, in metres.
    const double Steepest = 1;
    // Retry calls (one a second) a pack waits for Kiln before it goes back.
    const int Tries = 5;
    const string OnItsWay = "The pack is on its way to your bag.";
    const string MakeRoom = "Make room in your bag to pack up this camp.";
    const string CantCheckBag = "Couldn't check your bag; try again.";
    // How near a picked-up prop must be to where core put a piece down for it to be that piece.
    const double Near = 0.5;
    // Lost calls (one a second) in a row a piece must read gone before its camp counts as having lost it.
    const int GoneReads = 3;

    readonly ItemPipeline items;
    readonly Func<string, string, string, double, double, double, double, bool> place;
    readonly Func<string, string, double, double, double, bool> removeAt;
    readonly Func<string, string, string, bool> giveBack;
    List<Camp> camps;

    // place(modId, piece, pack, x, y, z, facing) places a piece that dismantles into the pack; removeAt(modId, prop, x,
    // y, z) takes up that mod's prop standing within 0.5 m of the spot; giveBack(playerKey, modId, pack) puts one pack in
    // the player's bag. camps is the list the world's save keeps.
    public CampPacks(ItemPipeline items, List<Camp> camps, Func<string, string, string, double, double, double, double, bool> place,
        Func<string, string, double, double, double, bool> removeAt, Func<string, string, string, bool> giveBack)
    {
        this.items = items;
        this.camps = camps;
        this.place = place;
        this.removeAt = removeAt;
        this.giveBack = giveBack;
    }

    // The game answers a give a sim step or two later, so in a game this says whether the pack really reached the bag.
    // Null (offline): giveBack's answer is final.
    internal Func<string, string, string, Task<bool>>? GiveConfirmed { get; set; }

    // Camps with every piece up whose pack is being given: a second try meanwhile must not give a second pack.
    readonly HashSet<Camp> giving = new(ReferenceEqualityComparer.Instance);

    // Test: the piece with this number (from 1) is treated as refused, so all or nothing is tried on purpose.
    public int? FailPiece { get; set; }

    public Action<string>? Log { get; set; }

    // Asked for every piece, with the mod's id and the piece where it would go, before any piece goes down: true has room,
    // false has none and null is Kiln not able to tell. Why is for the log. Null (offline): every piece has room.
    public Func<string, CampPiece, (bool? Room, string Why)>? Room { get; set; }

    // The height of the ground under a piece's spot (its X and Z), asked before Room with the piece at the pack's height;
    // null is Kiln not able to tell. Null (offline): each piece stands at the pack's height plus its own Y.
    public Func<string, CampPiece, double?>? Ground { get; set; }

    // Asked with the player's key, the mod's id and the pack before a pack goes to a player: true it would go into their
    // bag, false it wouldn't, null Kiln can't tell. Why is for the log. Null (offline): it fits.
    public Func<string, string, string, Task<(bool? Fits, string Why)>>? Fits { get; set; }

    // Packs owed back to players, the list the world's save keeps.
    public List<OwedPack> Owed { get; set; } = [];

    // Owed packs a join is giving right now, so a quick second join doesn't give one twice.
    readonly HashSet<OwedPack> givingOwed = new(ReferenceEqualityComparer.Instance);

    // Camps with every piece up and the pack's give unanswered, oldest first.
    readonly List<PackingUp> packingUp = [];

    sealed class PackingUp(Camp camp)
    {
        public Camp Camp => camp;
        // Set when the world ended with this give unanswered, as for a Waiting pack.
        public (OwedPack Owed, List<OwedPack> List)? OwedAtEnd { get; set; }
    }

    // How many Lost calls in a row each piece has read gone.
    readonly Dictionary<CampPiece, int> goneReads = new(ReferenceEqualityComparer.Instance);

    // A pack taken up whose room Kiln couldn't tell yet: Retry asks again. Owed: it is going back to the player, and
    // stays listed until the give is confirmed.
    sealed record Waiting(string ModId, string Pack, string PlayerKey, double X, double Y, double Z, double Facing, bool InBase)
    {
        public int Tries { get; set; }
        public bool Owed { get; set; }
        // A lost camp's pack while the trial give is open: listed so the world's end still owes it, not yet to be given.
        public bool Asking { get; set; }
        public bool Giving { get; set; }
        public bool ToldNotGiven { get; set; }
        // Ends the "given back" log line; null writes no line unless a give failed first.
        public string? GivenBackBecause { get; set; }
        // Set when the world ended with this give unanswered: the pack it became on the saved list, and that list.
        public (OwedPack Owed, List<OwedPack> List)? OwedAtEnd { get; set; }
        public string Name => $"{ModId}:{Pack}";

        // By reference: two packs put down on the same spot are still two packs to give back.
        public bool Equals(Waiting? other) => ReferenceEquals(this, other);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }

    readonly List<Waiting> waiting = [];

    // Whether a camp's piece still stands where core put it: true, false when it is gone, null when Kiln can't tell.
    // Null (offline): `legends camps` lists the pieces without a mark.
    public Func<string, CampPiece, bool?>? Stands { get; set; }

    // Camps unpacked in this process, with how many Watch calls they have had and the pieces already told gone. A camp
    // read from a save isn't here.
    readonly Dictionary<Camp, (int Calls, HashSet<CampPiece> Told)> watched = new(ReferenceEqualityComparer.Instance);

    // A world's save was read, or the world ended: its camps from now on. A pack still waiting for Kiln goes back first,
    // and stays owed if it can't be given now.
    internal void Use(List<Camp> saved)
    {
        // A give the closing world never answered would otherwise hold its pack back for good. Taken before the loop,
        // so the gives it starts aren't started twice.
        var unanswered = waiting.Where(w => w.Giving).ToList();
        foreach (var w in waiting.ToList())
        {
            w.GivenBackBecause ??= ": the world's camps were read again";
            _ = GiveOwed(w);
        }
        foreach (var w in unanswered) w.Giving = false;
        camps = saved;
        watched.Clear();
        giving.Clear();
        goneReads.Clear();
    }

    // The world is ending: every pack still waiting for Kiln or on its way to a bag goes on the saved Owed list instead, so
    // the next join gives it. A camp that was packing up leaves the saved camps, or the next start would owe it again.
    // No give starts here. The answer is how many it owed.
    internal int WorldEnded()
    {
        var ended = waiting.ToList();
        var packing = packingUp.ToList();
        waiting.Clear();
        packingUp.Clear();
        const string why = "the world ended before it reached their bag";
        foreach (var w in ended)
        {
            var owed = Owe(w.PlayerKey, w.ModId, w.Pack, why);
            // The game may still carry out a give it hasn't answered; if it says yes, the pack isn't owed after all.
            if (w.Giving) w.OwedAtEnd = (owed, Owed);
        }
        foreach (var p in packing)
        {
            camps.Remove(p.Camp);
            p.OwedAtEnd = (Owe(p.Camp.PlayerKey, p.Camp.ModId, p.Camp.Pack, why), Owed);
        }
        return ended.Count + packing.Count;
    }

    OwedPack Owe(string playerKey, string modId, string pack, string why)
    {
        var owed = new OwedPack { PlayerKey = playerKey, ModId = modId, Pack = pack };
        Owed.Add(owed);
        Log?.Invoke($"packs: {modId}:{pack} owed to {playerKey}: {why}");
        return owed;
    }

    // A player placed the pack at x, y, z facing that way. The answer's message is the chat line when the swap fails
    // and the log line when it went through. (false, "") is a pack waiting for Kiln: the player is told nothing yet, and
    // Retry has the answer.
    public (bool Ok, string Message) Unpack(string modId, string pack, string playerKey, double x, double y, double z, double facing, bool inBase)
    {
        var name = $"{modId}:{pack}";
        if (items.Registered(modId, "pack", pack) is not { Spec: PackSpec spec }) return NotUnpacked(name, playerKey, CantNow, "it is not a registered pack");

        string? refusal;
        try { refusal = spec.Check?.Invoke(new PackPlace { PlayerKey = playerKey, X = x, Y = y, Z = z, Facing = facing }); }
        catch (Exception ex)
        {
            // The mod's callback: whatever it throws, the pack stays a pack.
            Log?.Invoke($"packs: {name} Check threw: {ex.Message}");
            refusal = CantNow;
        }
        if (!removeAt(modId, pack, x, y, z)) return NotUnpacked(name, playerKey, CantNow, "the pack could not be taken up");
        var asked = new Waiting(modId, pack, playerKey, x, y, z, facing, inBase);
        if (refusal is not null)
        {
            _ = GiveOwed(asked);
            return NotUnpacked(name, playerKey, refusal, $"the mod said: {refusal}");
        }
        // A waiting pack is no camp yet, so the mod's Check can't count it: a second one now could end as a second camp.
        if (waiting.Any(w => w.ModId == modId && w.PlayerKey == playerKey))
        {
            _ = GiveOwed(asked);
            return NotUnpacked(name, playerKey, LastPackUnsettled, "an earlier pack of theirs is still waiting or owed");
        }

        var (pieces, chat, why) = Survey(spec, asked);
        if (chat is not null)
        {
            _ = GiveOwed(asked);
            return NotUnpacked(name, playerKey, chat, why);
        }
        if (pieces is null)
        {
            waiting.Add(asked);
            Log?.Invoke($"packs: {name} for {playerKey} waits for Kiln: {why}");
            return (false, "");
        }
        return PutDown(spec, asked, pieces);
    }

    // Once a second while a world runs: each waiting pack's whole check again. An entry for each pack settled, its
    // message the chat line when it failed and the log line when it unpacked.
    public IReadOnlyList<(string PlayerKey, bool Ok, string Message)> Retry()
    {
        var settled = new List<(string, bool, string)>();
        foreach (var w in waiting.ToList())
        {
            if (w.Asking) continue;
            if (w.Owed)
            {
                _ = GiveOwed(w);
                continue;
            }
            w.Tries++;
            if (items.Registered(w.ModId, "pack", w.Pack) is not { Spec: PackSpec spec })
            {
                _ = GiveOwed(w);
                settled.Add((w.PlayerKey, false, NotUnpacked(w.Name, w.PlayerKey, CantNow, "it is not a registered pack").Message));
                continue;
            }
            var (pieces, chat, why) = Survey(spec, w);
            if (pieces is null && chat is null && w.Tries < Tries) continue;
            if (pieces is not null)
            {
                waiting.Remove(w);
                var (ok, message) = PutDown(spec, w, pieces);
                settled.Add((w.PlayerKey, ok, message));
                continue;
            }
            _ = GiveOwed(w);
            settled.Add(chat is not null
                ? (w.PlayerKey, false, NotUnpacked(w.Name, w.PlayerKey, chat, why).Message)
                : (w.PlayerKey, false, NotUnpacked(w.Name, w.PlayerKey, CantCheck, $"still can't tell after {Tries} s: {why}").Message));
        }
        return settled;
    }

    // Every piece where it would go, each on its own ground, with room there. A piece with no room or on ground too steep
    // refuses (chat and why), the first in order, even when Kiln couldn't tell about another; otherwise the first piece
    // Kiln couldn't tell about makes it wait (no pieces, only why).
    (List<CampPiece>? Pieces, string? Chat, string Why) Survey(PackSpec spec, Waiting at)
    {
        var pieces = new List<CampPiece>();
        string? unknown = null;
        for (var i = 0; i < spec.Pieces.Count; i++)
        {
            var piece = At(spec.Pieces[i], at.X, at.Y, at.Z, at.Facing);
            piece.Ground = at.Y;
            var which = $"piece {i + 1} ({piece.Prop})";
            pieces.Add(piece);
            if (Ground is { } ground)
            {
                // The piece's own Y goes on top of the ground, so it must not move where the ground is looked for.
                piece.Y = at.Y;
                double? height;
                try { height = ground(at.ModId, piece); }
                catch (Exception) { height = null; }
                if (height is not { } h)
                {
                    unknown ??= $"Kiln can't tell where the ground is under {which}";
                    continue;
                }
                // Rounded so a pack's own height in floats doesn't turn 1 exactly into a little more.
                var rise = Math.Round(h - at.Y, 3);
                if (Math.Abs(rise) > Steepest)
                    return (null, TooSteep, $"{which} would stand on ground {N(Math.Abs(rise))} m {(rise > 0 ? "above" : "below")} the pack");
                piece.Ground = h;
                piece.Y = h + spec.Pieces[i].Y;
            }
            if (Room is not { } room) continue;
            (bool? Room, string Why) answer;
            try { answer = room(at.ModId, piece); }
            catch (Exception ex) { answer = (null, ex.Message); }
            if (answer.Room == false) return (null, NoRoom, $"no room for {which}: {answer.Why}");
            if (answer.Room is null) unknown ??= $"Kiln can't tell whether {which} has room: {answer.Why}";
        }
        return unknown is null ? (pieces, null, "") : (null, null, unknown);
    }

    // All or nothing: a piece that won't go down takes up those before it, and the pack goes back.
    (bool Ok, string Message) PutDown(PackSpec spec, Waiting at, List<CampPiece> pieces)
    {
        var (modId, pack, playerKey, name) = (at.ModId, at.Pack, at.PlayerKey, at.Name);
        var placed = new List<CampPiece>();
        for (var i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            if (FailPiece != i + 1 && place(modId, piece.Prop, pack, piece.X, piece.Y, piece.Z, piece.Facing))
            {
                placed.Add(piece);
                continue;
            }
            foreach (var down in placed) removeAt(modId, down.Prop, down.X, down.Y, down.Z);
            _ = GiveOwed(at);
            return NotUnpacked(name, playerKey, NoRoom, $"piece {i + 1} ({piece.Prop}) would not go down");
        }

        var camp = new Camp { ModId = modId, Pack = pack, PlayerKey = playerKey, X = at.X, Y = at.Y, Z = at.Z, Facing = at.Facing, InBase = at.InBase, Pieces = placed };
        camps.Add(camp);
        watched[camp] = (0, new HashSet<CampPiece>(ReferenceEqualityComparer.Instance));
        var line = $"packs: {name} unpacked for {playerKey}: {string.Join(", ", placed.Select(p => p.Prop))}";
        Log?.Invoke(line);
        Tell(spec.Unpacked, camp, "Unpacked");
        return (true, line);
    }

    // Puts a taken-up pack back in its player's bag. A give the game hasn't answered isn't started a second time.
    async Task GiveOwed(Waiting w)
    {
        if (!waiting.Contains(w)) waiting.Add(w);
        w.Owed = true;
        w.Asking = false;
        if (w.Giving) return;
        w.Giving = true;
        var given = await Give(w.PlayerKey, w.ModId, w.Pack);
        w.Giving = false;
        if (w.OwedAtEnd is { } end)
        {
            if (!given) return;
            end.List.Remove(end.Owed);
            Log?.Invoke($"packs: {w.Name} given back to {w.PlayerKey} as the world ended, so it is no longer owed");
            return;
        }
        if (!given)
        {
            if (!w.ToldNotGiven) Log?.Invoke($"packs: {w.Name} for {w.PlayerKey} still owed: the pack couldn't be put in their bag, tried again every second");
            w.ToldNotGiven = true;
            return;
        }
        waiting.Remove(w);
        if (w.ToldNotGiven || w.GivenBackBecause is not null) Log?.Invoke($"packs: {w.Name} for {w.PlayerKey} given back{w.GivenBackBecause}");
    }

    Task<bool> Give(string playerKey, string modId, string pack) =>
        GiveConfirmed?.Invoke(playerKey, modId, pack) ?? Task.FromResult(giveBack(playerKey, modId, pack));

    async Task<(bool? Fits, string Why)> AskFits(string playerKey, string modId, string pack)
    {
        if (Fits is not { } fits) return (true, "");
        // Core's own Kiln call: whatever it throws, Kiln couldn't tell, and the pack stays where it is.
        try { return await fits(playerKey, modId, pack); }
        catch (Exception ex) { return (null, ex.Message); }
    }

    // What players call a mod's prop or bed ("Proof Camp Pack"), or its name when it has none here.
    string Shown(string modId, string name) =>
        (items.Registered(modId, "prop", name) ?? items.Registered(modId, "bed", name))?.Spec switch
        {
            PropSpec { DisplayName.Length: > 0 } prop => prop.DisplayName,
            BedSpec { DisplayName.Length: > 0 } bed => bed.DisplayName,
            _ => name,
        };

    (bool Ok, string Message) NotUnpacked(string name, string playerKey, string chat, string why)
    {
        Log?.Invoke($"packs: {name} not unpacked for {playerKey}: {why}");
        return (false, chat);
    }

    // The pack's spot plus the piece's offset turned by the pack's facing about +y, facing added.
    static CampPiece At(PieceSpec piece, double x, double y, double z, double facing)
    {
        var f = facing * Math.PI / 180;
        var (sin, cos) = Math.SinCos(f);
        return new CampPiece
        {
            Prop = piece.Prop,
            X = x + piece.X * cos + piece.Z * sin,
            Y = y + piece.Y,
            Z = z - piece.X * sin + piece.Z * cos,
            Facing = ((facing + piece.Facing) % 360 + 360) % 360,
        };
    }

    // A player picked up a prop at x, y, z. When it was a piece of a camp the game gave them the pack, so core takes up
    // the other pieces and forgets the camp. (false, "") when no camp's piece stood there.
    public (bool Ok, string Message) PickedUp(string playerKey, double x, double y, double z) =>
        PickedUp(playerKey, x, y, z, (_, _) => true);

    // As above, where wasTaken(modId, piece) says whether a piece near the spot is the prop that was picked up.
    internal (bool Ok, string Message) PickedUp(string playerKey, double x, double y, double z, Func<string, CampPiece, bool> wasTaken)
    {
        var hit = camps.SelectMany(c => c.Pieces.Select(p => (Camp: c, Piece: p, Away: Distance(p, x, y, z))))
            .Where(h => h.Away <= Near).OrderBy(h => h.Away).FirstOrDefault(h => wasTaken(h.Camp.ModId, h.Piece));
        if (hit.Camp is not { } camp) return (false, "");
        var taken = camp.Pieces.Where(p => p != hit.Piece).Count(p => removeAt(camp.ModId, p.Prop, p.X, p.Y, p.Z));
        camps.Remove(camp);
        var line = $"packs: {camp.ModId}:{camp.Pack} packed up by {playerKey}: {taken} more pieces taken up";
        Log?.Invoke(line);
        if (items.Registered(camp.ModId, "pack", camp.Pack) is { Spec: PackSpec spec }) Tell(spec.PackedUp, camp, "PackedUp");
        return (true, line);
    }

    // The player's newest camp, packed up from its "Pack up" prompt or `legends camps pack`. While the game hasn't
    // answered the give yet, the answer here is that the pack is on its way.
    public (bool Ok, string Message) PackUp(string playerKey)
    {
        var answer = (Ok: false, Message: OnItsWay);
        PackUp(playerKey, (ok, message) => answer = (ok, message));
        return answer;
    }

    internal (bool Ok, string Message) PackUp(Camp camp, string playerKey)
    {
        var answer = (Ok: false, Message: OnItsWay);
        PackUp(camp, playerKey, (ok, message) => answer = (ok, message));
        return answer;
    }

    internal void PackUp(string playerKey, Action<bool, string> answered)
    {
        if (camps.LastOrDefault(c => c.PlayerKey == playerKey) is { } camp) PackUp(camp, playerKey, answered);
        else answered(false, "You have no camp to pack up.");
    }

    // Asks whether the pack fits the bag first: a full one leaves the whole camp standing. Then every piece still
    // standing comes up and the pack goes back. What won't come up, or a pack that can't be given, keeps the camp listed
    // with what is left, and the next PackUp tries again from there.
    internal void PackUp(Camp camp, string playerKey, Action<bool, string> answered)
    {
        if (!camps.Contains(camp))
        {
            answered(false, "You have no camp to pack up.");
            return;
        }
        if (camp.PlayerKey != playerKey)
        {
            answered(false, "This camp isn't yours to pack up.");
            return;
        }
        if (giving.Contains(camp))
        {
            answered(false, OnItsWay);
            return;
        }
        _ = PackUpIfItFits(camp, playerKey, answered);
    }

    async Task PackUpIfItFits(Camp camp, string playerKey, Action<bool, string> answered)
    {
        var name = $"{camp.ModId}:{camp.Pack}";
        // Kiln's trial give answers a step later; meanwhile a second try is told the pack is on its way.
        giving.Add(camp);
        var (fits, why) = await AskFits(playerKey, camp.ModId, camp.Pack);
        giving.Remove(camp);
        if (fits == false)
        {
            Log?.Invoke($"packs: {name} not packed up for {playerKey}: their bag is full");
            answered(false, MakeRoom);
            return;
        }
        if (fits is null)
        {
            Log?.Invoke($"packs: {name} not packed up for {playerKey}: Kiln can't tell whether the pack fits their bag: {why}");
            answered(false, CantCheckBag);
            return;
        }
        // The world's camps may have been read again while Kiln answered.
        if (!camps.Contains(camp))
        {
            answered(false, "You have no camp to pack up.");
            return;
        }

        var taken = 0;
        foreach (var piece in camp.Pieces.ToList())
        {
            if (removeAt(camp.ModId, piece.Prop, piece.X, piece.Y, piece.Z)) taken++;
            // removeAt also says no for a piece that is no longer there, which must not keep the pack from its owner.
            else if (Stands?.Invoke(camp.ModId, piece) == false) Log?.Invoke($"packs: {name}'s {piece.Prop} was already gone");
            else
            {
                Log?.Invoke($"packs: {name} not packed up for {playerKey}: {piece.Prop} would not come up");
                continue;
            }
            camp.Pieces.Remove(piece);
        }
        if (camp.Pieces.Count > 0) answered(false, "Part of this camp won't pack up yet.");
        else _ = GivePackThenForget(camp, taken, answered);
    }

    // The camp is forgotten only once its pack is known to be in the bag.
    async Task GivePackThenForget(Camp camp, int taken, Action<bool, string> answered)
    {
        var name = $"{camp.ModId}:{camp.Pack}";
        giving.Add(camp);
        var packing = new PackingUp(camp);
        packingUp.Add(packing);
        var given = await Give(camp.PlayerKey, camp.ModId, camp.Pack);
        packingUp.Remove(packing);
        giving.Remove(camp);
        if (!given)
        {
            Log?.Invoke($"packs: {name} not packed up for {camp.PlayerKey}: the pack couldn't be put in their bag");
            answered(false, "The pack couldn't be put in your bag.");
            return;
        }
        if (packing.OwedAtEnd is { } end)
        {
            end.List.Remove(end.Owed);
            Log?.Invoke($"packs: {name} given back to {camp.PlayerKey} as the world ended, so it is no longer owed");
        }
        else
        {
            camps.Remove(camp);
            watched.Remove(camp);
        }
        var line = $"packs: {name} packed up by {camp.PlayerKey}: {taken} pieces taken up";
        Log?.Invoke(line);
        if (items.Registered(camp.ModId, "pack", camp.Pack) is { Spec: PackSpec spec }) Tell(spec.PackedUp, camp, "PackedUp");
        answered(true, line);
    }

    // Once a second while a world runs: a log line the first time a piece of a camp unpacked here is found gone within
    // its first 60 calls (a minute), so a piece the game takes away again shows up in the log.
    public IReadOnlyList<string> Watch()
    {
        const int Calls = 60;
        var lines = new List<string>();
        foreach (var camp in watched.Keys.ToList())
        {
            var (calls, told) = watched[camp];
            calls++;
            if (calls > Calls || !camps.Contains(camp))
            {
                watched.Remove(camp);
                continue;
            }
            watched[camp] = (calls, told);
            if (Stands is not { } stands) continue;
            foreach (var piece in camp.Pieces)
            {
                if (told.Contains(piece) || stands(camp.ModId, piece) != false) continue;
                told.Add(piece);
                lines.Add($"packs: {camp.ModId}:{camp.Pack}'s {piece.Prop} for {camp.PlayerKey} at {N(piece.X)},{N(piece.Y)},{N(piece.Z)} is gone {calls} s after unpacking");
            }
        }
        return lines;
    }

    static double Distance(CampPiece p, double x, double y, double z) =>
        Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) + (p.Z - z) * (p.Z - z));

    // Whether a camp's piece stands within 0.5 m of the spot: core's own placing must never unpack again.
    internal bool PieceNear(double x, double y, double z) => camps.Any(c => c.Pieces.Any(p => Distance(p, x, y, z) <= Near));

    void Tell(Action<Camp>? told, Camp camp, string what)
    {
        if (told is null) return;
        try { told(camp); }
        catch (Exception ex) { Log?.Invoke($"packs: {camp.ModId}:{camp.Pack} {what} threw: {ex.Message}"); }
    }

    // That mod's camps: one player's, or everyone's.
    public IReadOnlyList<Camp> Of(string modId, string? playerKey = null) =>
        camps.Where(c => c.ModId == modId && (playerKey is null || c.PlayerKey == playerKey)).ToList();

    // At each world start: the game doesn't keep props placed outside a base, so neither does core, and each of those
    // camps' packs is owed back to its player, also one whose mod isn't here now. The answer is how many camps it forgot.
    public int WorldStarted()
    {
        var gone = camps.Where(c => !c.InBase).ToList();
        foreach (var c in gone) Owe(c.PlayerKey, c.ModId, c.Pack, "its camp outside a base is gone after the restart");
        camps.RemoveAll(c => !c.InBase);
        return gone.Count;
    }

    // A player is in the game after not being in it: each pack owed to them goes in their bag if it fits. The answer is
    // the lines for that player.
    public async Task<IReadOnlyList<string>> Joined(string playerKey)
    {
        var lines = new List<string>();
        var full = false;
        // The list this world's save holds now, even if the world ends while Kiln answers.
        var owedList = Owed;
        foreach (var owed in owedList.Where(o => o.PlayerKey == playerKey && !givingOwed.Contains(o)).ToList())
        {
            var waits = $"packs: {owed.ModId}:{owed.Pack} owed to {playerKey} waits";
            if (items.Registered(owed.ModId, "pack", owed.Pack) is null)
            {
                Log?.Invoke($"{waits}: {owed.ModId} has no pack {owed.Pack} here");
                continue;
            }
            givingOwed.Add(owed);
            try
            {
                var (fits, why) = await AskFits(playerKey, owed.ModId, owed.Pack);
                if (fits == false)
                {
                    full = true;
                    Log?.Invoke($"{waits}: their bag is full");
                    continue;
                }
                if (fits is null)
                {
                    Log?.Invoke($"{waits}: Kiln can't tell whether it fits their bag: {why}");
                    continue;
                }
                if (!await Give(playerKey, owed.ModId, owed.Pack))
                {
                    Log?.Invoke($"{waits}: the pack couldn't be put in their bag");
                    continue;
                }
            }
            finally { givingOwed.Remove(owed); }
            owedList.Remove(owed);
            Log?.Invoke($"packs: {owed.ModId}:{owed.Pack} given back to {playerKey}: owed since a restart");
            lines.Add($"Your {Shown(owed.ModId, owed.Pack)} is back in your bag.");
        }
        if (full) lines.Add(MakeRoom);
        return lines;
    }

    // Once a second while a world runs: a camp whose piece read gone on 3 calls in a row lost it some way core didn't
    // see (a hit, the game), so core packs it up and gives or owes the pack. The answer is the lines for its player.
    public async Task<IReadOnlyList<(string PlayerKey, string Line)>> Lost()
    {
        var lines = new List<(string, string)>();
        if (Stands is not { } stands) return lines;
        var packedUp = new List<(Camp Camp, CampPiece Piece)>();
        // Taken off the list before any await, so the next second's call can't find the same camp again.
        foreach (var camp in camps.ToList())
        {
            if (camp.Pieces.Count == 0 || giving.Contains(camp)) continue;
            var reads = camp.Pieces.Select(p => (Piece: p, Stands: stands(camp.ModId, p))).ToList();
            CampPiece? lost = null;
            foreach (var (piece, standing) in reads)
            {
                // Null is nobody near or offline, never a loss.
                var gone = standing == false ? goneReads.GetValueOrDefault(piece) + 1 : 0;
                goneReads[piece] = gone;
                if (gone >= GoneReads) lost ??= piece;
            }
            if (lost is null) continue;
            if (TakeUpTheRest(camp, lost, reads)) packedUp.Add((camp, lost));
        }
        // Every GiveLost lists its pack before its first await, so no camp's pack waits unlisted behind another's answer.
        var gives = packedUp.Select(p => GiveLost(p.Camp, p.Piece)).ToList();
        foreach (var told in await Task.WhenAll(gives)) lines.AddRange(told);
        return lines;
    }

    bool TakeUpTheRest(Camp camp, CampPiece lost, List<(CampPiece Piece, bool? Stands)> reads)
    {
        var name = $"{camp.ModId}:{camp.Pack}";
        var stuck = new List<CampPiece>();
        var taken = 0;
        foreach (var (piece, standing) in reads)
        {
            if (standing == false) continue;
            if (removeAt(camp.ModId, piece.Prop, piece.X, piece.Y, piece.Z)) taken++;
            else stuck.Add(piece);
        }
        foreach (var piece in camp.Pieces) goneReads.Remove(piece);
        if (stuck.Count > 0)
        {
            camp.Pieces = stuck;
            Log?.Invoke($"packs: {name} for {camp.PlayerKey} lost its {lost.Prop}; {string.Join(", ", stuck.Select(p => p.Prop))} would not come up, "
                        + "so the camp stays listed with what is left");
            return false;
        }
        camps.Remove(camp);
        watched.Remove(camp);
        Log?.Invoke($"packs: {name} for {camp.PlayerKey} lost its {lost.Prop}, so it was packed up: {taken} pieces taken up");
        if (items.Registered(camp.ModId, "pack", camp.Pack) is { Spec: PackSpec spec }) Tell(spec.PackedUp, camp, "PackedUp");
        return true;
    }

    async Task<List<(string, string)>> GiveLost(Camp camp, CampPiece lost)
    {
        var key = camp.PlayerKey;
        var lostLine = $"Your camp lost its {Shown(camp.ModId, lost.Prop)}, so it was packed up for you.";
        var comesBack = $"Your {Shown(camp.ModId, camp.Pack)} comes back the next time you join.";
        var because = $"its camp lost its {lost.Prop}";
        var w = new Waiting(camp.ModId, camp.Pack, key, camp.X, camp.Y, camp.Z, camp.Facing, camp.InBase)
        {
            Asking = true,
            GivenBackBecause = $": {because}",
        };
        waiting.Add(w);
        var (fits, why) = await AskFits(key, camp.ModId, camp.Pack);
        // The world ended (the pack is on its saved list) or its camps were read again (the pack is being given): a late
        // answer has nothing left to do.
        if (!w.Asking || !waiting.Contains(w)) return [(key, lostLine)];
        if (fits == true)
        {
            // A failed give is tried again each second, and one still open at the world's end is owed.
            _ = GiveOwed(w);
            return [(key, lostLine)];
        }
        waiting.Remove(w);
        if (fits == false)
        {
            Owe(key, camp.ModId, camp.Pack, $"{because} and their bag is full");
            return [(key, lostLine), (key, MakeRoom), (key, comesBack)];
        }
        Owe(key, camp.ModId, camp.Pack, $"{because} and Kiln can't tell whether it fits their bag: {why}");
        return [(key, lostLine), (key, comesBack)];
    }

    // Test: takes up one piece (from 1) of the player's newest camp and leaves the camp listed whole, so Lost finds it gone.
    internal (bool Ok, string Message) Lose(string playerKey, int piece)
    {
        if (camps.LastOrDefault(c => c.PlayerKey == playerKey) is not { } camp) return (false, $"test: {playerKey} has no camp");
        if (piece < 1 || piece > camp.Pieces.Count) return (false, $"test: {playerKey}'s camp has no piece {piece}");
        var p = camp.Pieces[piece - 1];
        if (!removeAt(camp.ModId, p.Prop, p.X, p.Y, p.Z)) return (false, $"test: piece {piece} ({p.Prop}) of {playerKey}'s camp didn't come up");
        return (true, $"test: took up piece {piece} ({p.Prop}) of {playerKey}'s camp without packing up");
    }

    // The `legends camps` answer, lines joined by \n. With Stands, each piece is marked (stands), (gone) or (can't tell).
    // Packs owed come after the camps.
    public string List()
    {
        var lines = new List<string> { $"camps: {camps.Count}" };
        foreach (var c in camps)
            lines.Add($"{c.ModId}:{c.Pack} for {c.PlayerKey} at {N(c.X)},{N(c.Y)},{N(c.Z)} facing {N(c.Facing)}, "
                      + $"{(c.InBase ? "in a base" : "outside a base")}: {string.Join(", ", c.Pieces.Select(p => Marked(c, p)))}");
        foreach (var o in Owed) lines.Add($"owed: {o.ModId}:{o.Pack} to {o.PlayerKey}");
        return string.Join("\n", lines);
    }

    string Marked(Camp camp, CampPiece piece)
    {
        if (Stands is not { } stands) return piece.Prop;
        return stands(camp.ModId, piece) switch
        {
            true => $"{piece.Prop} (stands)",
            false => $"{piece.Prop} (gone)",
            null => $"{piece.Prop} (can't tell)",
        };
    }

    // Every camp still listed, for the "Pack up" prompts core puts back at a world's start.
    internal IReadOnlyList<Camp> All => camps.ToList();

    static string N(double n) => Math.Round(n, 2).ToString(CultureInfo.InvariantCulture);
}

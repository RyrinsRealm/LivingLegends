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
    // Asked before the pack unpacks: a text back refuses, and the player reads it in chat. Null: always fine.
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
}

public sealed partial class ItemPipeline
{
    const int MaxPieces = 8;
    const double MaxOffset = 8;

    // Recorded as kind "pack" under the pack's name, with its prop's id; Kiln is never asked.
    public (bool Ok, string Message) Register(string modId, PackSpec spec)
    {
        var why = CheckMod(modId) ?? CheckPack(modId, spec);
        return Register(modId, "pack", spec.Pack, Guid.Empty, spec, why);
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
    const string CantNow = "This pack can't be unpacked right now.";
    const string OnItsWay = "The pack is on its way to your bag.";
    // How near a picked-up prop must be to where core put a piece down for it to be that piece.
    const double Near = 0.5;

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

    // Whether a camp's piece still stands where core put it: true, false when it is gone, null when Kiln can't tell.
    // Null (offline): `legends camps` lists the pieces without a mark.
    public Func<string, CampPiece, bool?>? Stands { get; set; }

    // Camps unpacked in this process, with how many Watch calls they have had and the pieces already told gone. A camp
    // read from a save isn't here.
    readonly Dictionary<Camp, (int Calls, HashSet<CampPiece> Told)> watched = new(ReferenceEqualityComparer.Instance);

    // A world's save was read: its camps from now on.
    internal void Use(List<Camp> saved)
    {
        camps = saved;
        watched.Clear();
        giving.Clear();
    }

    // A player placed the pack at x, y, z facing that way. The answer's message is the chat line when the swap fails
    // and the log line when it went through.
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
        if (refusal is not null)
        {
            giveBack(playerKey, modId, pack);
            return NotUnpacked(name, playerKey, refusal, $"the mod said: {refusal}");
        }

        var pieces = spec.Pieces.Select(p => At(p, x, y, z, facing)).ToList();
        if (Room is { } room)
        {
            for (var i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                (bool? Room, string Why) answer;
                try { answer = room(modId, piece); }
                catch (Exception ex) { answer = (null, ex.Message); }
                if (answer.Room == true) continue;
                giveBack(playerKey, modId, pack);
                return NotUnpacked(name, playerKey, NoRoom, answer.Room is null
                    ? $"Kiln can't tell whether piece {i + 1} ({piece.Prop}) has room: {answer.Why}"
                    : $"no room for piece {i + 1} ({piece.Prop}): {answer.Why}");
            }
        }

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
            giveBack(playerKey, modId, pack);
            return NotUnpacked(name, playerKey, NoRoom, $"piece {i + 1} ({piece.Prop}) would not go down");
        }

        var camp = new Camp { ModId = modId, Pack = pack, PlayerKey = playerKey, X = x, Y = y, Z = z, Facing = facing, InBase = inBase, Pieces = placed };
        camps.Add(camp);
        watched[camp] = (0, new HashSet<CampPiece>(ReferenceEqualityComparer.Instance));
        var line = $"packs: {name} unpacked for {playerKey}: {string.Join(", ", placed.Select(p => p.Prop))}";
        Log?.Invoke(line);
        Tell(spec.Unpacked, camp, "Unpacked");
        return (true, line);
    }

    (bool, string) NotUnpacked(string name, string playerKey, string chat, string why)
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

    // Every piece still standing comes up, then the pack goes back. What won't come up, or a pack that can't be given,
    // keeps the camp listed with what is left, and the next PackUp tries again from there.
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
        var name = $"{camp.ModId}:{camp.Pack}";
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
        var given = await (GiveConfirmed?.Invoke(camp.PlayerKey, camp.ModId, camp.Pack)
                           ?? Task.FromResult(giveBack(camp.PlayerKey, camp.ModId, camp.Pack)));
        giving.Remove(camp);
        if (!given)
        {
            Log?.Invoke($"packs: {name} not packed up for {camp.PlayerKey}: the pack couldn't be put in their bag");
            answered(false, "The pack couldn't be put in your bag.");
            return;
        }
        camps.Remove(camp);
        watched.Remove(camp);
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

    // At each world start: the game doesn't keep props placed outside a base, so neither does core. The answer is how
    // many camps it forgot.
    public int WorldStarted() => camps.RemoveAll(c => !c.InBase);

    // The `legends camps` answer, lines joined by \n. With Stands, each piece is marked (stands), (gone) or (can't tell).
    public string List()
    {
        var lines = new List<string> { $"camps: {camps.Count}" };
        foreach (var c in camps)
            lines.Add($"{c.ModId}:{c.Pack} for {c.PlayerKey} at {N(c.X)},{N(c.Y)},{N(c.Z)} facing {N(c.Facing)}, "
                      + $"{(c.InBase ? "in a base" : "outside a base")}: {string.Join(", ", c.Pieces.Select(p => Marked(c, p)))}");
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

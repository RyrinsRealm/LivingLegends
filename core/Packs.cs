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

    // Test: the piece with this number (from 1) is treated as refused, so all or nothing is tried on purpose.
    public int? FailPiece { get; set; }

    public Action<string>? Log { get; set; }

    // A world's save was read: its camps from now on.
    internal void Use(List<Camp> saved) => camps = saved;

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

        var placed = new List<CampPiece>();
        for (var i = 0; i < spec.Pieces.Count; i++)
        {
            var piece = At(spec.Pieces[i], x, y, z, facing);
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

    // The `legends camps` answer, lines joined by \n.
    public string List()
    {
        var lines = new List<string> { $"camps: {camps.Count}" };
        foreach (var c in camps)
            lines.Add($"{c.ModId}:{c.Pack} for {c.PlayerKey} at {N(c.X)},{N(c.Y)},{N(c.Z)} facing {N(c.Facing)}, "
                      + $"{(c.InBase ? "in a base" : "outside a base")}: {string.Join(", ", c.Pieces.Select(p => p.Prop))}");
        return string.Join("\n", lines);
    }

    static string N(double n) => Math.Round(n, 2).ToString(CultureInfo.InvariantCulture);
}

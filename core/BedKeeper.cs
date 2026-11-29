using Kiln;

namespace LivingLegends;

// Kiln's Follow catches up with the game's Reset, which moves the villager's home to wherever he lands. Once his bed is
// more than 50 m from that home the game takes it away, he wears a house icon and refuses to craft. Until Kiln's fix
// ships (issue #6): remember his bed and home when he starts following, and when he stops, put him back home and give
// the bed back.
sealed class BedKeeper(Action<string> log)
{
    sealed record Kept(SurvivorId Survivor, EntityId Bed, WorldPosition Home, string Name);

    readonly Dictionary<SurvivorId, Kept> kept = new();
    // Bed assignments waiting a second after the teleport home, so the game has the new home before AssignBed checks
    // the bed is in range.
    readonly List<(Kept Owner, ulong At)> due = new();

    public int Count => kept.Count;

    public IEnumerable<string> Describe() => kept.Values.Select(k => $"{k.Name}: bed {k.Bed}, home {k.Home}");

    // When he starts following. A villager with no bed or no home has nothing to keep.
    public void Remember(Villager v, string name)
    {
        var s = SurvivorOf(v);
        if (s is null || s.Bed == default || s.Home is not { } home)
        {
            log($"beds: {name} has no bed to keep");
            return;
        }
        // Following again before he went home: the first bed and home are the real ones.
        if (kept.ContainsKey(s.Id)) return;
        kept[s.Id] = new Kept(s.Id, s.Bed, home, name);
        log($"beds: kept {name}'s bed {s.Bed} and home {home}");
    }

    // When he stops following: home first, the bed a second later. Home even when he still has the bed, because his
    // home has moved with him and the game would take the bed on its next look.
    public void SendHome(Villager v, ulong step)
    {
        if (SurvivorOf(v) is not { } s || !kept.Remove(s.Id, out var k)) return;
        v.Teleport(k.Home, 0);
        due.Add((k, step + 60));
        log($"beds: {k.Name} sent home to {k.Home}");
    }

    SurvivorInfo? SurvivorOf(Villager v)
    {
        try { return Survivors.Of(v.Entity); }
        catch (KilnUnavailableException)
        {
            log("beds: survivors are not readable on this build; no bed kept");
            return null;
        }
    }

    public void Tick(ulong step)
    {
        foreach (var d in due.Where(d => step >= d.At).ToList())
        {
            due.Remove(d);
            _ = GiveBack(d.Owner);
        }
    }

    // The game moved a bed. A player who gave him another bed (or took this one away by hand) wins over us.
    public void Changed(SurvivorAssignmentChangedEvent e)
    {
        if (!kept.TryGetValue(e.Survivor, out var k)) return;
        if (e.NewBed == default)
        {
            log($"beds: the game took {k.Name}'s bed; it comes back when he stops following");
            return;
        }
        if (e.NewBed != k.Bed)
        {
            kept.Remove(e.Survivor);
            log($"beds: {k.Name} was given another bed, so his old one is forgotten");
        }
    }

    // Nothing awaits this, so whatever goes wrong has to be logged here or it is never seen.
    async Task GiveBack(Kept k)
    {
        try
        {
            if (Survivors.Find(k.Survivor)?.Bed == k.Bed)
            {
                log($"beds: {k.Name} kept his bed all along");
                return;
            }
            // Someone moved into the bed while he was away: leave them be rather than throw them out.
            if (Survivors.BedOccupant(k.Bed) is { } other && other != k.Survivor)
            {
                log($"beds: {k.Name}'s bed now belongs to {other}; not taken back");
                return;
            }
            var r = await Survivors.AssignBed(k.Survivor, k.Bed, SurvivorAssignmentOptions.Trusted);
            log(r.Ok ? $"beds: {k.Name} has his bed back" : $"beds: {k.Name}'s bed refused: {r.Reason} ({r.Completion})");
        }
        // ArgumentException: the bed is gone (broken while he was away).
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException)
        {
            log($"beds: could not give {k.Name} his bed back: {ex.Message}");
        }
    }
}

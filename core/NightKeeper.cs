using System.Globalization;

namespace LivingLegends;

enum ClockAction { None, Hold, Release, LeaveAlone }

// Keeps the night going at its normal speed while someone sleeps on a Living mod's bed that doesn't skip the night.
// Kiln's SkipsNight = false only stops Kiln's own jump to 06:00; the game's sleep still speeds the clock up, so core
// holds the clock at speed 1 (Time.SetSpeed) while anyone lies on such a bed, and lets go when nobody does. Kiln holds
// one speed for the whole world, so one such sleeper keeps the night for everyone. A hold another mod (or Kiln's
// /creative cycle) made is left alone.
//
// No Kiln calls here: core's world tick reads the sleepers, the props around them and the held speed, and does what
// Step answers (LivingLegendsMod.HoldTheNight).
internal sealed class NightKeeper
{
    const string Core = LivingLegendsMod.Id;
    // How far a prop may be from a sleeper on each axis and still be the bed they lie on.
    const double Reach = 2;

    // Core asked Kiln to hold the clock and nothing has taken the hold away since.
    bool holding;
    // The last mod an event named as holding the clock; null when it let go or no event named one.
    string? holder;
    // The "left the clock alone" line was logged for the hold that runs now.
    bool toldLeftAlone;

    public (ClockAction Action, string? Line) Step(
        IReadOnlyList<(string Player, double X, double Y, double Z)> sleepers,
        IReadOnlyList<(uint ItemId, string Template, double X, double Y, double Z)> props,
        IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)> beds,
        double? heldSpeed)
    {
        // Core's hold is speed 1. Anything else, or no hold at all, means someone took it or let it go under core.
        if (holding && heldSpeed != 1) holding = false;
        if (heldSpeed is null) toldLeftAlone = false;

        var keeper = sleepers.Select(s => (s.Player, Bed: BedUnder(s, props, beds)))
            .FirstOrDefault(s => s.Bed is { Living: true, SkipsNight: false });
        var wanted = keeper.Player is not null;

        if (holding)
        {
            if (wanted) return (ClockAction.None, null);
            holding = false;
            return (ClockAction.Release, "time: released the clock (nobody asleep on a no-skip bed)");
        }
        if (!wanted) return (ClockAction.None, null);
        if (heldSpeed is null)
        {
            holding = true;
            return (ClockAction.Hold, $"time: holding the clock at normal speed ({keeper.Player} asleep on {keeper.Bed!.Value.Name})");
        }
        if (toldLeftAlone) return (ClockAction.None, null);
        toldLeftAlone = true;
        return (ClockAction.LeaveAlone, $"time: left the clock alone, {holder ?? "another mod"} holds it at {Number(heldSpeed.Value)}");
    }

    // What Kiln's TimeSpeedChangedEvent said. Core's own changes tell it nothing new.
    public void SpeedChanged(string by, double? after)
    {
        if (by == Core) return;
        holding = false;
        holder = after is null ? null : by;
        if (after is null) toldLeftAlone = false;
    }

    // Kiln refused the hold Step asked for: core holds nothing, and the next second tries again.
    public void HoldFailed() => holding = false;

    // `legends test clock`: "clock: 22:05 speed 1 held 1 by living-legends; Marshall asleep on <mod>:<bed>".
    public string ClockLine(double hours, double speed, double? heldSpeed,
        IReadOnlyList<(string Player, double X, double Y, double Z)> sleepers,
        IReadOnlyList<(uint ItemId, string Template, double X, double Y, double Z)> props,
        IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)> beds)
    {
        var by = heldSpeed is null ? "game" : holding && heldSpeed == 1 ? Core : holder ?? "another mod";
        var held = heldSpeed is { } h ? Number(h) : "none";
        var line = $"clock: {Clock(hours)} speed {Number(speed)} held {held} by {by}";
        if (sleepers.Count == 0) return line + "; nobody asleep";
        foreach (var s in sleepers)
        {
            var bed = BedUnder(s, props, beds);
            var on = bed is null ? "no bed" : bed.Value.Living ? bed.Value.Name : "a game bed";
            line += $"; {s.Player} asleep on {on}";
        }
        return line;
    }

    // The nearest bed among the props in the box 2 m each way around the sleeper: a Living mod's bed (by its Kiln id)
    // or a game bed (its template name holds "_Bed_"). Null when there is none.
    static (bool Living, string Name, bool SkipsNight)? BedUnder((string Player, double X, double Y, double Z) sleeper,
        IReadOnlyList<(uint ItemId, string Template, double X, double Y, double Z)> props,
        IReadOnlyDictionary<uint, (string Bed, bool SkipsNight)> beds)
    {
        (bool Living, string Name, bool SkipsNight)? nearest = null;
        var best = double.MaxValue;
        foreach (var p in props)
        {
            var (dx, dy, dz) = (p.X - sleeper.X, p.Y - sleeper.Y, p.Z - sleeper.Z);
            if (Math.Abs(dx) > Reach || Math.Abs(dy) > Reach || Math.Abs(dz) > Reach) continue;
            (bool, string, bool)? bed = beds.TryGetValue(p.ItemId, out var mine) ? (true, mine.Bed, mine.SkipsNight)
                : p.Template.Contains("_Bed_", StringComparison.Ordinal) ? (false, p.Template, true)
                : null;
            if (bed is null) continue;
            var distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (distance >= best) continue;
            best = distance;
            nearest = bed;
        }
        return nearest;
    }

    // "HH:mm" with the minutes cut, not rounded: 6.87 h is 06:52.
    internal static string Clock(double hours)
    {
        // The small nudge keeps 22 h 5 min from reading 22:04 when hours * 60 lands a hair under 1325.
        var minutes = (int)Math.Floor(hours * 60 + 1e-9) % (24 * 60);
        if (minutes < 0) minutes += 24 * 60;
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }

    // At most two decimals, no trailing zeros: 1, 4, 2.5, 12.5.
    internal static string Number(double n) => Math.Round(n, 2).ToString("0.##", CultureInfo.InvariantCulture);
}

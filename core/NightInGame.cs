using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// The night keeper in the game (NightKeeper.cs): once a second, where the world runs, core holds the clock at normal
// speed while someone sleeps on a Living mod's bed that doesn't skip the night, and lets go when nobody does.
public sealed partial class LivingLegendsMod
{
    // Made new when a world starts: Kiln's hold ends with the world.
    NightKeeper keeper = new();
    bool toldNoClock;
    bool toldHoldFailed;

    // From OnPre, once a second while Ready. Nothing here throws out of the tick.
    void HoldTheNight()
    {
        try
        {
            if (!Time.CanSetSpeed || !Time.Ready)
            {
                if (!toldNoClock)
                    Log.Warn("time: can't hold the clock on this build (time.speed); a bed that doesn't skip the night still speeds up while you sleep");
                toldNoClock = true;
                return;
            }
            var sleepers = new List<(string Player, double X, double Y, double Z)>();
            var props = new List<(uint ItemId, string Template, double X, double Y, double Z)>();
            foreach (var p in Players.All)
            {
                if (!p.InGame || !p.IsSleeping || PosOf(p) is not { } at) continue;
                sleepers.Add((p.Name ?? "Flameborn", at.X, at.Y, at.Z));
                props.AddRange(PropsAround(Build.Props(BoxMin(at), BoxMax(at))));
            }
            var (action, line) = keeper.Step(sleepers, props, Legends.Items.BedsById(), Time.HeldSpeed);
            if (action == ClockAction.LeaveAlone && line is not null) Log.Info(line);
            if (action is not (ClockAction.Hold or ClockAction.Release)) return;
            try
            {
                if (action == ClockAction.Hold) Time.SetSpeed(1);
                else Time.SetSpeed(null);
                if (line is not null) Log.Info(line);
            }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
            {
                if (action == ClockAction.Hold) keeper.HoldFailed();
                if (!toldHoldFailed) Log.Warn($"time: could not hold the clock: {ex.Message}");
                toldHoldFailed = true;
            }
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException)
        {
            // The world or its clock went away mid-read; the next second looks again.
        }
    }

    [Subscribe]
    void OnTimeSpeedChanged(TimeSpeedChangedEvent e) => keeper.SpeedChanged(e.By, e.After);

    // A new world: nobody holds its clock yet.
    void StartNightKeeper()
    {
        keeper = new();
        toldHoldFailed = false;
    }

    // Read only: it never sets the time or the speed. `legends test time 22:00` sets the hour.
    [Command("legends test clock", Description = "Reads the clock: its time, speed, who holds it, and who sleeps on which bed", Permission = CommandPermission.Admin)]
    string TestClock(CommandContext c)
    {
        if (!Ready) return Idle;
        try
        {
            var state = Time.State;
            var sleepers = new List<(string Player, double X, double Y, double Z)>();
            var props = new List<(uint ItemId, string Template, double X, double Y, double Z)>();
            foreach (var p in Players.All)
            {
                if (!p.InGame || !p.IsSleeping || PosOf(p) is not { } at) continue;
                sleepers.Add((p.Name ?? "Flameborn", at.X, at.Y, at.Z));
                props.AddRange(PropsAround(Build.Props(BoxMin(at), BoxMax(at))));
            }
            var line = keeper.ClockLine(state.Hours, state.TimeScale, Time.HeldSpeed, sleepers, props, Legends.Items.BedsById());
            Log.Info(line);
            return line;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException)
        {
            return $"Clock not read: {ex.Message}";
        }
    }

    // The box a sleeper's bed is looked for in: 2 m each way (NightKeeper's rule).
    static WorldPosition BoxMin(WorldPosition at) => new(at.X - 2, at.Y - 2, at.Z - 2);

    static WorldPosition BoxMax(WorldPosition at) => new(at.X + 2, at.Y + 2, at.Z + 2);

    static IEnumerable<(uint ItemId, string Template, double X, double Y, double Z)> PropsAround(IEnumerable<PlacedProp> found) =>
        found.Select(p => (p.ItemId, p.TemplateName ?? "", p.Position.X, p.Position.Y, p.Position.Z));
}

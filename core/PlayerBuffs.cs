using System.Globalization;
using Kiln;

namespace LivingLegends;

// The game buffs the core keeps on players: a Vanguard's base aura, a Sidekick's role buff. Kept by player and buff id,
// with who wants it ("vanguard", "sidekick"): the buff goes on with the first who wants it and comes off with the last,
// so a Sidekick's buff never takes off a Vanguard's aura of the same id, or the other way round.
//
// The game keeps a buff's first time when it is applied again (kiln-ask #31), so shortly before it runs out the keeper
// takes it off and puts it on again (after the removal's answer and the game's clear a step later). Short enough that a
// player who drops out of the world with a buff on, where the core can no longer take it off, keeps it a few minutes at
// most.
internal sealed class PlayerBuffs
{
    const ulong Second = 60;
    static readonly TimeSpan BuffTime = TimeSpan.FromMinutes(10);
    // Renew half a minute before expiry. Leave a gap after the game answers removal.
    const ulong Renew = 570 * Second, Gap = 2 * Second;

    sealed class Held
    {
        public readonly HashSet<string> By = [];
        public required PlayerRef Session;
        public ulong Due;
        public bool Applied, Busy;
        public ulong SafeToRemove;
    }

    readonly LivingLegendsMod core;
    readonly Dictionary<(EntityId Player, uint Buff), Held> held = new();
    Logger Log => core.ModLog;

    public PlayerBuffs(LivingLegendsMod core) => this.core = core;

    // A buff id as chapters write it: "0xefc72030" (or plain hex digits after 0x, or a decimal number).
    public static bool TryParseId(string? text, out uint id)
    {
        id = 0;
        if (text is null) return false;
        var t = text.Trim();
        var hex = t.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        return uint.TryParse(hex ? t[2..] : t, hex ? NumberStyles.HexNumber : NumberStyles.None, CultureInfo.InvariantCulture, out id) && id != 0;
    }

    public void On(EntityId player, uint buff, string by)
    {
        var k = (player, buff);
        if (Players.Find(player) is not { InGame: true } p) return;
        var session = (PlayerRef)p;
        if (held.TryGetValue(k, out var h) && h.Session.Entity == session.Entity)
        {
            h.By.Add(by);
            return;
        }
        held[k] = h = new Held { Session = session };
        h.By.Add(by);
        // An earlier instance may already have requested removal at unload. Reclaim a lingering
        // buff through a completed removal before relying on its duration.
        if (Active(player, buff) == true) _ = Remove(player, buff, h);
        else _ = Apply(player, buff, h);
    }

    public void Off(EntityId player, uint buff, string by)
    {
        if (!held.TryGetValue((player, buff), out var h) || !h.By.Remove(by) || h.By.Count > 0) return;
        if (!h.Busy && h.Applied && h.Session.IsOnline && core.Step >= h.SafeToRemove) _ = Remove(player, buff, h);
    }

    public void Respawned(EntityId player)
    {
        foreach (var (k, h) in held)
        {
            if (k.Player != player || !h.Session.IsOnline || !h.Applied || h.Busy || h.By.Count == 0) continue;
            if (Active(player, k.Buff) != false) continue;
            h.Applied = false;
            h.Due = core.Step + Gap; // let proximity update after an altar respawn
        }
    }

    public void Reset() => held.Clear();

    public void Unload()
    {
        foreach (var ((player, buff), h) in held.ToList())
        {
            h.By.Clear();
            if (!h.Busy && h.Applied && h.Session.IsOnline) _ = Remove(player, buff, h);
        }
        Reset();
    }

    public void Tick()
    {
        foreach (var (k, h) in held.ToList())
        {
            if (!h.Session.IsOnline) { held.Remove(k); continue; }
            if (h.Busy) continue;
            if (h.Applied)
            {
                if (core.Step >= h.SafeToRemove && (h.By.Count == 0 || core.Step >= h.Due)) _ = Remove(k.Player, k.Buff, h);
            }
            else if (core.Step >= h.Due)
            {
                if (h.By.Count == 0) held.Remove(k);
                else _ = Apply(k.Player, k.Buff, h);
            }
        }
    }

    bool warnedAboutBuffList;

    public bool? Active(EntityId player, uint buff)
    {
        try { return Abilities.BuffsOf(player).Any(b => b.Is(buff)); }
        catch (KilnUnavailableException ex)
        {
            if (!warnedAboutBuffList) Log.Warn($"buffs: could not read player buffs: {ex.Message}");
            warnedAboutBuffList = true;
            return null;
        }
    }

    // ApplyBuffById answers with a Task (the short-lived impact entity); nothing here waits on the tick thread. The task
    // faults with SpawnException when the game refuses that impact entity.
    async Task Apply(EntityId player, uint buff, Held h)
    {
        h.Busy = true;
        try
        {
            await Abilities.ApplyBuffById(player, buff, BuffTime, player);
            h.Applied = true;
            h.Due = core.Step + Renew;
            h.SafeToRemove = core.Step + 1; // the impact runs in the game after submission
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException or SpawnException)
        {
            h.Due = core.Step + 10 * Second;
            Log.Warn($"buffs: 0x{buff:x8} not applied to player {player}: {ex.Message}");
        }
        finally { h.Busy = false; }
    }

    async Task Remove(EntityId player, uint buff, Held h)
    {
        h.Busy = true;
        try
        {
            var r = await Abilities.RemoveBuff(player, buff);
            if (!held.TryGetValue((player, buff), out var current) || current != h || !h.Session.IsOnline) return;
            h.Applied = !r.Ok && Active(player, buff) == true;
            h.Due = h.SafeToRemove = core.Step + (h.Applied ? 10 * Second : Gap);
            // Not there any more (it ran out, or the player died) is fine.
            if (!r.Ok) Log.Info($"buffs: 0x{buff:x8} not removed from player {player}: {r.Reason}");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException)
        {
            h.Applied = true;
            h.Due = h.SafeToRemove = core.Step + 10 * Second;
            Log.Warn($"buffs: 0x{buff:x8} not removed from player {player}: {ex.Message}");
        }
        finally { h.Busy = false; }
    }
}

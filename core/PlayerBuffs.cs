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
    // Renewed Lead before it runs out; on again Gap after the removal.
    const ulong Renew = 570 * Second, Lead = 30 * Second, Gap = 2 * Second;

    sealed class Held
    {
        public readonly HashSet<string> By = [];
        // On again at this step (0: it is on); renewed at RenewAt.
        public ulong ApplyAt, RenewAt;
    }

    readonly LivingLegendsMod core;
    readonly Dictionary<(EntityId Player, uint Buff), Held> held = new();
    // When each buff last came off each player: on again only after Gap.
    readonly Dictionary<(EntityId Player, uint Buff), ulong> offAt = new();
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

    public bool Has(EntityId player, uint buff, string by) => held.TryGetValue((player, buff), out var h) && h.By.Contains(by);

    public void On(EntityId player, uint buff, string by)
    {
        var k = (player, buff);
        if (held.TryGetValue(k, out var h)) { h.By.Add(by); return; }
        h = held[k] = new Held();
        h.By.Add(by);
        // Taken off this player a moment ago (they crossed straight into another guarded base, a Sidekick came back into
        // range): the game clears a removed buff a step after the removal's answer, so an application now would only renew
        // the buff on its way out. On after the gap, as at a renewal.
        if (offAt.TryGetValue(k, out var off) && core.Step < off + Gap)
        {
            h.ApplyAt = off + Gap;
            return;
        }
        // Still on from before (back in the world within its time, a hot reload): an application keeps the time it has
        // left, so the renewal goes by that.
        if (TimeLeft(player, buff) is { } left)
        {
            h.RenewAt = core.Step + (left > Lead ? left - Lead : 0);
            return;
        }
        h.RenewAt = core.Step + Renew;
        _ = Apply(player, buff);
    }

    public void Off(EntityId player, uint buff, string by)
    {
        var k = (player, buff);
        if (!held.TryGetValue(k, out var h) || !h.By.Remove(by) || h.By.Count > 0) return;
        held.Remove(k);
        // Between a renewal's removal and its new application it is off already.
        if (h.ApplyAt != 0) return;
        offAt[k] = core.Step;
        _ = Remove(player, buff);
    }

    // The player left the world: their entity is gone with them, so nothing can be taken off now (BuffTime bounds it).
    public void Gone(EntityId player)
    {
        foreach (var k in held.Keys.Where(k => k.Player == player).ToList()) held.Remove(k);
        foreach (var k in offAt.Keys.Where(k => k.Player == player).ToList()) offAt.Remove(k);
    }

    public void Reset()
    {
        held.Clear();
        offAt.Clear();
    }

    // Every second.
    public void Tick()
    {
        foreach (var ((player, buff), h) in held)
        {
            if (h.ApplyAt != 0)
            {
                if (core.Step < h.ApplyAt) continue;
                h.ApplyAt = 0;
                h.RenewAt = core.Step + Renew;
                _ = Apply(player, buff);
            }
            else if (core.Step >= h.RenewAt)
            {
                h.ApplyAt = core.Step + Gap;
                offAt[(player, buff)] = core.Step;
                _ = Remove(player, buff);
            }
        }
        foreach (var (k, at) in offAt.ToList())
            if (core.Step >= at + Gap && !held.ContainsKey(k)) offAt.Remove(k);
    }

    // Steps of this buff the player has left: null when they don't have it, 0 when the game doesn't say.
    static ulong? TimeLeft(EntityId player, uint buff)
    {
        try
        {
            foreach (var b in Abilities.BuffsOf(player))
                if (b.Is(buff)) return b.Remaining is { } r && r > TimeSpan.Zero ? (ulong)(r.TotalSeconds * Second) : 0;
        }
        catch (KilnUnavailableException) { }
        return null;
    }

    // ApplyBuffById answers with a Task (the short-lived impact entity); nothing here waits on the tick thread. The task
    // faults with SpawnException when the game refuses that impact entity.
    async Task Apply(EntityId player, uint buff)
    {
        try { await Abilities.ApplyBuffById(player, buff, BuffTime, player); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException or SpawnException)
        {
            Log.Warn($"buffs: 0x{buff:x8} not applied to player {player}: {ex.Message}");
        }
    }

    async Task Remove(EntityId player, uint buff)
    {
        try
        {
            var r = await Abilities.RemoveBuff(player, buff);
            // Not there any more (it ran out, or the player died) is fine.
            if (!r.Ok) Log.Info($"buffs: 0x{buff:x8} not removed from player {player}: {r.Reason}");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException)
        {
            Log.Warn($"buffs: 0x{buff:x8} not removed from player {player}: {ex.Message}");
        }
    }
}

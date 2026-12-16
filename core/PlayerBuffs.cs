using System.Globalization;
using Kiln;

namespace LivingLegends;

// The game buffs the core keeps on players: a Vanguard's base aura, a Sidekick's role buff. Each holder ("vanguard",
// "sidekick") has its own Kiln grant per player and buff id (Abilities.GrantBuff, #31). Kiln counts the shares of a
// buff, so ending one grant never takes off a Vanguard's aura and a Sidekick's buff of the same id, another mod's, or
// the game's own: the buff comes off only with the last share.
//
// A grant is short and renewed before it runs out, with no gap. Kiln ends grants by itself with the player's session,
// the world and the mod, and a buff type the game saves with the character comes back at the next join with the time it
// had left; a short grant keeps that to seconds.
internal sealed class PlayerBuffs
{
    const ulong Second = 60;
    // Kiln's advice for a buff type the game saves with the character (abilities.md, "Limits"): 30 s, renewed at 10 s.
    static readonly TimeSpan GrantTime = TimeSpan.FromSeconds(30);
    // Renew this long after a grant or a renewal. Try a refused grant again this long after.
    const ulong RenewAfter = 10 * Second, Retry = 10 * Second;
    // A grant Kiln ends this soon after it was made never held: Kiln reads the buff missing 3 s after its write, at its
    // once-a-second look. GrantBuff takes an id the game has no buff for (a chapter's typo) and the game applies nothing.
    // After ShortLimit such grants in a row the buff is tried again only after Retry, not at every look (a player dead
    // that long who can't hold it gets it back within Retry of the respawn).
    const ulong HeldFor = 6 * Second;
    const int ShortLimit = 3;

    sealed class Held
    {
        // The player's session when it was wanted: a slot's next occupant is someone else.
        public required PlayerRef Session;
        public bool Wanted = true;
        public BuffGrant? Grant;
        // A grant, renewal or removal of ours is on its way.
        public bool Busy;
        // When to renew the grant, or to try again after a refusal.
        public ulong Due;
        // A refused grant or renewal is logged once per entry.
        public bool Warned;
        // When the grant was made, and how many grants in a row ended before HeldFor.
        public ulong GrantedAt;
        public int ShortLived;
    }

    readonly LivingLegendsMod core;
    readonly Dictionary<(EntityId Player, uint Buff, string By), Held> held = new();
    // Buff ids that did not stay on a player, logged once each.
    readonly HashSet<uint> warnedShort = new();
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
        var k = (player, buff, by);
        if (!Capabilities.Is("kiln.players") || Players.Find(player) is not { InGame: true } p) return;
        var session = (PlayerRef)p;
        if (held.TryGetValue(k, out var h) && h.Session.Entity == session.Entity)
        {
            // Held already, or let go of a moment ago: a removal on its way grants it again when it is done (Tick).
            h.Wanted = true;
            return;
        }
        // An earlier session's: its grant ends now (Kiln also ends it with that session).
        if (h is not null) Let(k, h);
        held[k] = h = new Held { Session = session };
        _ = Grant(k, h);
    }

    public void Off(EntityId player, uint buff, string by)
    {
        if (held.TryGetValue((player, buff, by), out var h)) Let((player, buff, by), h);
    }

    // Whether this holder's grant is on this player now.
    public bool Holds(EntityId player, uint buff, string by) =>
        held.TryGetValue((player, buff, by), out var h) && h.Grant is { Active: true };

    // A world ended: its grants ended with it.
    public void Reset() => held.Clear();

    public void Tick()
    {
        foreach (var (k, h) in held.ToList())
        {
            if (h.Busy) continue;
            // Let go while a call was on its way, the player gone, or another connection in the slot: the grant ends.
            if (!h.Wanted || !h.Session.IsOnline) { Let(k, h); continue; }
            // Taken off by the game (a death, a cleanse) or a plain RemoveBuff: Kiln ended the grant. Grant it again.
            if (h.Grant is { Active: false })
            {
                h.Grant = null;
                h.Due = core.Step;
                h.ShortLived = core.Step - h.GrantedAt < HeldFor ? h.ShortLived + 1 : 0;
                if (h.ShortLived >= ShortLimit)
                {
                    if (warnedShort.Add(k.Buff))
                        Log.Warn($"buffs: 0x{k.Buff:x8} ({k.By}) does not stay on player {k.Player}: the game takes nothing or takes it off at once (an id it has no buff for, or a player who can't have it now); tried again every {Retry / Second} s");
                    h.Due = core.Step + Retry;
                }
            }
            if (core.Step < h.Due) continue;
            _ = h.Grant is { } g ? Renew(k, h, g) : Grant(k, h);
        }
    }

    // This holder lets go: the grant ends (the buff stays while another share holds it), then the entry goes, unless it
    // is wanted again by then.
    void Let((EntityId Player, uint Buff, string By) k, Held h)
    {
        h.Wanted = false;
        if (h.Busy) return; // the grant, renewal or removal on its way comes back here (Tick)
        if (h.Grant is { } g) _ = Remove(k, h, g);
        else if (held.TryGetValue(k, out var current) && current == h) held.Remove(k);
    }

    // GrantBuff answers with a Task; nothing here waits on the tick thread. It faults for a player not in the world,
    // with InvalidOperationException while the last share's removal is still running, and as RenewBuff and
    // ApplyBuffById do. A refused grant leaves the role or aura without its buff: logged once, tried again after Retry.
    async Task Grant((EntityId Player, uint Buff, string By) k, Held h)
    {
        h.Busy = true;
        BuffGrant g;
        try { g = await Abilities.GrantBuff(k.Player, k.Buff, GrantTime, k.Player); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException or SpawnException)
        {
            h.Busy = false;
            // A removal still running is over a step or two later.
            h.Due = core.Step + (ex is InvalidOperationException ? Second : Retry);
            if (!h.Warned) Log.Warn($"buffs: 0x{k.Buff:x8} ({k.By}) not granted to player {k.Player}: {ex.Message}; without it for now");
            h.Warned = true;
            return;
        }
        h.Busy = false;
        h.Grant = g;
        h.GrantedAt = core.Step;
        h.Due = core.Step + RenewAfter;
        // A late answer (let go meanwhile, the player gone, a newer entry for the slot's next occupant): ours ends.
        if (!h.Wanted || !h.Session.IsOnline || !held.TryGetValue(k, out var current) || current != h) Let(k, h);
    }

    async Task Renew((EntityId Player, uint Buff, string By) k, Held h, BuffGrant g)
    {
        // Still on at its renewal: it held.
        h.ShortLived = 0;
        h.Busy = true;
        try
        {
            await g.Renew(GrantTime);
            h.Due = core.Step + RenewAfter;
        }
        // The grant ended between the look and the renewal (InvalidOperationException): granted again next second.
        catch (InvalidOperationException) when (!g.Active)
        {
            h.Grant = null;
            h.Due = core.Step + Second;
        }
        // Still on for the rest of its time: tried again at the next second.
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException or SpawnException)
        {
            h.Due = core.Step + Second;
            if (!h.Warned) Log.Warn($"buffs: 0x{k.Buff:x8} ({k.By}) not renewed on player {k.Player}: {ex.Message}");
            h.Warned = true;
        }
        finally { h.Busy = false; }
        // Let go (or the player gone) while it was on its way: ours ends now, not at the next second.
        if (!h.Wanted || !h.Session.IsOnline) Let(k, h);
    }

    // Remove answers Ok when nothing of this grant is left on the player (also when it had ended already); not Ok only
    // when the game's removal did not run. Off the tick thread it faults with InvalidOperationException.
    async Task Remove((EntityId Player, uint Buff, string By) k, Held h, BuffGrant g)
    {
        h.Busy = true;
        h.Grant = null;
        try
        {
            var r = await g.Remove();
            if (!r.Ok) Log.Info($"buffs: 0x{k.Buff:x8} ({k.By}) not removed from player {k.Player}: {r.Reason}");
        }
        catch (InvalidOperationException ex) { Log.Warn($"buffs: 0x{k.Buff:x8} ({k.By}) not removed from player {k.Player}: {ex.Message}"); }
        finally { h.Busy = false; }
        if (!held.TryGetValue(k, out var current) || current != h) return;
        // Wanted again meanwhile (and the same session): granted again at the next second.
        if (h.Wanted && h.Session.IsOnline) h.Due = core.Step;
        else held.Remove(k);
    }
}

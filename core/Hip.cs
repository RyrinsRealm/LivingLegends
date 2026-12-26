using System.Globalization;
using Kiln;

namespace LivingLegends.Api;

// A Living mod's own prop, with a Model of its own, hung at a player's hip through Kiln's attachments. The mod calls Show
// while its item sits in its slot and Hide when it leaves: core never reads the mod's slot. One model per mod per
// player; two mods may each hang one. Tick thread.
public sealed class HipModels
{
    readonly ItemPipeline items;
    readonly Func<string, EntityId, uint, bool> attach;
    readonly Func<string, EntityId, bool> detach;
    readonly List<Shown> shown = [];
    readonly Lock gate = new();

    // On is whether Kiln holds it now: a death, a reconnect or a world change ends the relation, and Keep hangs it again.
    sealed class Shown(string modId, EntityId player, string prop, uint id)
    {
        public string ModId { get; } = modId;
        public EntityId Player { get; set; } = player;
        public string Prop { get; } = prop;
        public uint Id { get; } = id;
        public bool On { get; set; } = true;
    }

    // attach(modId, player, propId) is Kiln's attach and answers whether Kiln took it; detach(modId, player) takes that
    // mod's model off the player.
    public HipModels(ItemPipeline items, Func<string, EntityId, uint, bool> attach, Func<string, EntityId, bool> detach)
    {
        this.items = items;
        this.attach = attach;
        this.detach = detach;
    }

    // A player's body now: the same id, a new one after a reconnect, or null while they are away.
    internal Func<EntityId, EntityId?> Current { get; set; } = player => player;

    // Why Kiln ended that mod's hold on the player, in Kiln's words, for the log.
    internal Func<string, EntityId, string>? EndedWhy { get; set; }

    // The answer's message is the log line.
    public (bool Ok, string Message) Show(string modId, EntityId player, string prop)
    {
        var line = $"hip: {modId}:{prop}";
        if (string.IsNullOrWhiteSpace(modId) || items.Registered(modId, "prop", prop) is not { } found)
            return (false, $"{line} refused: {prop} is not a registered prop of {modId}");
        if (((PropSpec)found.Spec).Model is null) return (false, $"{line} refused: {prop} has no Model of its own");
        lock (gate)
        {
            Follow();
            var mine = shown.Find(s => s.ModId == modId && s.Player == player);
            if (mine is not null && mine.Prop == prop) return (true, $"{line} already on {player}");
            if (mine is not null)
            {
                if (mine.On) detach(modId, player);
                shown.Remove(mine);
            }
            if (!attach(modId, player, found.Record.Id)) return (false, $"{line} refused: Kiln did not attach it");
            shown.Add(new Shown(modId, player, prop, found.Record.Id));
            return (true, $"{line} on {player}");
        }
    }

    public (bool Ok, string Message) Hide(string modId, EntityId player)
    {
        lock (gate)
        {
            Follow();
            var mine = shown.Find(s => s.ModId == modId && s.Player == player);
            if (mine is null) return (false, $"hip: {modId} has nothing at the hip of {player}");
            if (mine.On) detach(modId, player);
            shown.Remove(mine);
            return (true, $"hip: {modId} off {player}");
        }
    }

    public IReadOnlyList<(string ModId, EntityId Player, string Prop)> All
    {
        get
        {
            lock (gate) return shown.Select(s => (s.ModId, s.Player, s.Prop)).ToList();
        }
    }

    // Moves what a reconnected player had to their new body, so there is only ever one entry per mod and player. Newest
    // first: where a mod already showed something on the new body, the older entry goes.
    void Follow()
    {
        for (var i = shown.Count - 1; i >= 0; i--)
        {
            var s = shown[i];
            if (Current(s.Player) is not { } now || now == s.Player) continue;
            if (s.On) detach(s.ModId, s.Player);
            s.On = false;
            if (shown.Exists(other => other.ModId == s.ModId && other.Player == now)) shown.RemoveAt(i);
            else s.Player = now;
        }
    }

    // Each second while the world runs. A player who is away has the model taken off, and it goes back on when they
    // return. isOn says whether Kiln still holds that mod's model on the player. The answer is the log lines: why Kiln
    // ended a hold, and each model hung again.
    internal IReadOnlyList<string> Keep(Func<string, EntityId, bool> isOn)
    {
        var lines = new List<string>();
        lock (gate)
        {
            Follow();
            foreach (var s in shown)
            {
                if (Current(s.Player) is null)
                {
                    if (s.On) detach(s.ModId, s.Player);
                    s.On = false;
                    continue;
                }
                if (s.On && isOn(s.ModId, s.Player)) continue;
                if (s.On) lines.Add($"hip: Kiln ended {s.ModId}:{s.Prop} on {s.Player}: {EndedWhy?.Invoke(s.ModId, s.Player) ?? "no reason given"}");
                s.On = attach(s.ModId, s.Player, s.Id);
                if (s.On) lines.Add($"hip: {s.ModId}:{s.Prop} on {s.Player} again");
            }
        }
        return lines;
    }

    // One `legends hip` line. Kiln has no call for a joint's position, so playerAt is where the player stands, not the
    // pelvis. Numbers rounded to 2 places.
    public static string Report(string modId, string prop, EntityId player, string status, (double X, double Y, double Z)? propAt,
        (double X, double Y, double Z)? playerAt)
    {
        var line = $"hip: {modId}:{prop} on {player}: {status}; prop at {Where(propAt)}; you at {Where(playerAt)}";
        if (propAt is not { } a || playerAt is not { } b) return line;
        var apart = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));
        return $"{line}; {N(apart)} m apart";
    }

    static string Where((double X, double Y, double Z)? at) => at is { } p ? $"{N(p.X)},{N(p.Y)},{N(p.Z)}" : "unknown";

    static string N(double n) => Math.Round(n, 2).ToString(CultureInfo.InvariantCulture);

    // The world ended: every relation ended with it.
    internal void Clear()
    {
        lock (gate) shown.Clear();
    }
}

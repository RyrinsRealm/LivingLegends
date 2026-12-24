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

    // The answer's message is the log line.
    public (bool Ok, string Message) Show(string modId, EntityId player, string prop)
    {
        var line = $"hip: {modId}:{prop}";
        if (string.IsNullOrWhiteSpace(modId) || items.Registered(modId, "prop", prop) is not { } found)
            return (false, $"{line} refused: {prop} is not a registered prop of {modId}");
        if (((PropSpec)found.Spec).Model is null) return (false, $"{line} refused: {prop} has no Model of its own");
        lock (gate)
        {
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

    // Each second while the world runs. current(player) is the player's body now: the same id, a new one after a
    // reconnect, or null while they are away (the model comes off then, and goes back on when they return). isOn says
    // whether Kiln still holds that mod's model on the player. The answer is a log line for each model hung again.
    internal IReadOnlyList<string> Keep(Func<EntityId, EntityId?> current, Func<string, EntityId, bool> isOn)
    {
        var lines = new List<string>();
        lock (gate)
        {
            foreach (var s in shown)
            {
                if (current(s.Player) is not { } now)
                {
                    if (s.On) detach(s.ModId, s.Player);
                    s.On = false;
                    continue;
                }
                if (now != s.Player)
                {
                    if (s.On) detach(s.ModId, s.Player);
                    s.Player = now;
                    s.On = false;
                }
                if (s.On && isOn(s.ModId, s.Player)) continue;
                s.On = attach(s.ModId, s.Player, s.Id);
                if (s.On) lines.Add($"hip: {s.ModId}:{s.Prop} on {s.Player} again");
            }
        }
        return lines;
    }

    // The world ended: every relation ended with it.
    internal void Clear()
    {
        lock (gate) shown.Clear();
    }
}

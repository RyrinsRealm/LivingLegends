using System.Text.RegularExpressions;
using Kiln;

namespace LivingLegends.Api;

// Core's place at a player's hip, living-legends:hip, which holds one body part of a Living mod at a time. Each mod's
// own data file has its part (a bodyParts entry with "place": "living-legends:hip"); the mod calls Show while its item
// sits in its slot and Hide when it leaves, and core never reads the mod's slot. The part is saved with the character,
// so it comes back after a rejoin or a death by itself. Tick thread.
public sealed partial class HipModels
{
    readonly Func<EntityId, string, (bool Ok, string Why)> set;
    readonly Func<EntityId, (bool Ok, string Why)> clear;
    readonly Func<EntityId, string?> wearing;
    // What core put on in this process, by player.
    readonly Dictionary<EntityId, (string ModId, string Part)> shown = [];
    readonly Lock gate = new();

    // set(player, "<mod>:<part>") puts the part in core's place, clear(player) empties it, and wearing(player) is the full
    // name of the part in it now (one core set, or one the character's save holds), null when it is empty.
    public HipModels(Func<EntityId, string, (bool Ok, string Why)> set, Func<EntityId, (bool Ok, string Why)> clear, Func<EntityId, string?> wearing)
    {
        this.set = set;
        this.clear = clear;
        this.wearing = wearing;
    }

    // Every refusal, as the answer's message.
    public Action<string>? Log { get; set; }

    // part is the short name of a body part in the mod's own data files. The answer's message is the log line.
    public (bool Ok, string Message) Show(string modId, EntityId player, string part)
    {
        var line = $"hip: {modId}:{part}";
        if (string.IsNullOrWhiteSpace(modId) || !PartName().IsMatch(part))
            return Refused($"{line} refused: '{part}' is not a body part name of {modId}");
        lock (gate)
        {
            var worn = wearing(player);
            if (worn == $"{modId}:{part}") return (true, $"{line} already on {player}");
            // One hip, one thing: another mod's part stays until that mod takes it off.
            if (worn is not null && !worn.StartsWith($"{modId}:", StringComparison.Ordinal))
                return Refused($"{line} refused: {player}'s hip holds {worn}");
            var (ok, why) = set(player, $"{modId}:{part}");
            if (!ok) return Refused($"{line} refused: {why}");
            shown[player] = (modId, part);
            return (true, $"{line} on {player}");
        }
    }

    public (bool Ok, string Message) Hide(string modId, EntityId player)
    {
        lock (gate)
        {
            if (wearing(player) is not { } worn || !worn.StartsWith($"{modId}:", StringComparison.Ordinal))
                return Refused($"hip: {modId} has nothing at the hip of {player}");
            var (ok, why) = clear(player);
            if (!ok) return Refused($"hip: {modId} not off {player}: {why}");
            shown.Remove(player);
            return (true, $"hip: {modId} off {player}");
        }
    }

    (bool, string) Refused(string message)
    {
        Log?.Invoke(message);
        return (false, message);
    }

    // What core set in this process and hasn't taken off; Prop is the part's short name.
    public IReadOnlyList<(string ModId, EntityId Player, string Prop)> All
    {
        get
        {
            lock (gate) return shown.Select(s => (s.Value.ModId, s.Key, s.Value.Part)).ToList();
        }
    }

    // Whether core set this part on the player in this process, for `legends hip`.
    internal bool SetHere(EntityId player, string part)
    {
        lock (gate) return shown.TryGetValue(player, out var s) && $"{s.ModId}:{s.Part}" == part;
    }

    // One `legends hip` line: setBy is "set by <mod>" or "from the character's save", state whether this PC draws it.
    public static string Report(string part, EntityId player, string setBy, string state) => $"hip: {part} on {player} ({setBy}): {state}";

    // The world ended. What players wear stays in their saves.
    internal void Clear()
    {
        lock (gate) shown.Clear();
    }

    // A block name: no "other-mod:" in front, nothing Kiln would read as a path.
    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_.-]*$")]
    private static partial Regex PartName();
}

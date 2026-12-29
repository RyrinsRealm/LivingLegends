using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Each player's story in the world's save: the one-time copy of what core 1.3.0 kept, and the commands that read and
// set a player's side and flags. Every command about a player takes them by name, so it can be fired from a server's
// console.
public sealed partial class LivingLegendsMod
{
    // Core 1.3.0's ModValue id of a story flag: "flag.<name>".
    const string OldFlagPrefix = "flag.";

    // Core 1.3.0's flags can be read this load (Kiln's stats.own row is on). While they can't, no copy runs: a copy that
    // read them all as 0 would be marked done and never bring them over.
    bool oldFlagsReadable;

    // When the world's data opens, or core is reloaded into a running world, for the players already in it.
    void CopyStoriesInGame()
    {
        List<Player> players;
        try { players = Players.All.Where(p => p.InGame).ToList(); }
        catch (KilnUnavailableException) { return; }
        foreach (var p in players) CopyStory(p);
    }

    void CopyStory(Player p)
    {
        if (!Ready || !oldFlagsReadable) return;
        var key = Legends.PlayerKey(p.Entity);
        var old = new Dictionary<string, long>();
        foreach (var id in State.Counters.Where(id => id.StartsWith(OldFlagPrefix, StringComparison.Ordinal)))
        {
            // The copy runs once, so a flag it can't read now would be lost for good. The next join or load tries again.
            if (Legends.Counters.Read(key, id) is not { } flag)
            {
                Log.Warn($"story: {p.Name}'s old flags not copied yet, {id} couldn't be read");
                return;
            }
            old[id[OldFlagPrefix.Length..]] = flag;
        }
        var fresh = old.Count(o => o.Value != 0 && Legends.Flags.Get(key, o.Key) == 0);
        if (!Legends.Flags.CopyOnce(key, old)) return;
        Log.Info($"story: {p.Name} copied {fresh} flags and side {Legends.Flags.SideOf(key)}");
        StoryChanged();
    }

    [Command("legends story", Description = "Test: a player's own side and story flags, and whether core 1.3.0's were copied: legends story [player name]", Permission = CommandPermission.Admin)]
    string StoryCommand(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (PlayerNamed(c, text) is not { } p) return NoSuchPlayer(text);
        var key = Legends.PlayerKey(p.Entity);
        var story = State.Story.GetValueOrDefault(key) ?? new PlayerStory();
        var flags = story.Flags.Count == 0 ? "none" : string.Join(", ", story.Flags.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}={f.Value}"));
        var line = $"{p.Name} ({key}): side {story.Side}; flags {flags}; copied {(story.Copied ? "yes" : "no")}";
        Log.Info($"story: {line}");
        return line;
    }

    [Command("legends side", Description = "Test: sets a player's own side: legends side light|shadow|none [player name]; or the old world side: legends side world light|shadow|none", Permission = CommandPermission.Admin)]
    string SetSide(CommandContext c, [Greedy] string text = "")
    {
        const string Usage = "legends side light|shadow|none [player name], or legends side world light|shadow|none";
        if (!Ready) return Idle;
        var parts = text.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return Usage;
        if (parts[0].Equals("world", StringComparison.OrdinalIgnoreCase))
        {
            var worldSide = parts.Length > 1 ? parts[1].ToLowerInvariant() : "";
            if (!PlayerStory.IsSide(worldSide)) return Usage;
            State.Side = worldSide;
            ClearGreetings();
            Log.Info($"story: world side {worldSide}");
            return $"The world's side is now {worldSide}.";
        }
        var side = parts[0].ToLowerInvariant();
        if (!PlayerStory.IsSide(side)) return Usage;
        var name = parts.Length > 1 ? parts[1] : "";
        if (PlayerNamed(c, name) is not { } p) return NoSuchPlayer(name);
        if (!Legends.SetSide(Legends.PlayerKey(p.Entity), side)) return $"{p.Name}'s side not set; kiln.log says why.";
        Log.Info($"story: {p.Name} side {side}");
        return $"{p.Name}'s side is now {side}.";
    }

    [Command("legends flags check", Description = "Test: each player in the world with their side and story flags: legends flags check [flag]", Permission = CommandPermission.Admin)]
    string FlagsCheck(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        var only = text.Trim();
        var names = only.Length > 0 ? [only] : Legends.Flags.Names;
        List<Player> players;
        try { players = Players.All.Where(p => p.InGame).ToList(); }
        catch (KilnUnavailableException) { return "Kiln can't list players here."; }
        if (players.Count == 0) return "Nobody is in the world.";
        return string.Join("\n", players.Select(p =>
        {
            var key = Legends.PlayerKey(p.Entity);
            var flags = names.Count == 0 ? "no flags" : string.Join(", ", names.Select(n => $"{n}={Legends.Flags.Get(key, n)}"));
            return $"{p.Name} ({key}): side {Legends.SideOf(key)}; {flags}";
        }));
    }

    [Command("legends flags set", Description = "Test: sets a story flag through the add-ons' door, for you or another player, in the game or away: legends flags set <flag> <value> [player name or key]", Permission = CommandPermission.Admin)]
    string FlagsSet(CommandContext c, [Greedy] string text = "")
    {
        const string Usage = "legends flags set <flag> <value> [player name or key]";
        if (!Ready) return Idle;
        var parts = text.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2 || !long.TryParse(parts[1], out var value)) return Usage;
        if (!StoryFlags.IsValidName(parts[0])) return "A flag name is lower-case letters, digits, '.', '_' and '-', starting with a letter.";
        var who = parts.Length > 2 ? parts[2] : "";
        string key, name;
        // A key reaches a player who is away: their story is in the world's save, not their character.
        if (CharacterKey.TryParse(who, out _)) (key, name) = (who, who);
        else if (PlayerNamed(c, who) is { } p) (key, name) = (Legends.PlayerKey(p.Entity), p.Name ?? who);
        else return NoSuchPlayer(who);
        return Legends.SetFlag(key, parts[0], value) ? $"{parts[0]} = {value} for {name}." : $"{parts[0]} not set; kiln.log says why.";
    }

    [Command("legends test say", Description = "Test: a line over a villager at a priority from 1 to 10, through Legends.Say: legends test say <villager key> <priority> <line>", Permission = CommandPermission.Admin)]
    string TestSay(CommandContext c, [Greedy] string text = "")
    {
        var parts = text.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 3 || !int.TryParse(parts[1], out var priority)) return "legends test say <villager key> <priority> <line>";
        return SaidAnswer(Legends.SayWithReason(parts[0], parts[2], priority, null));
    }

    [Command("legends test say-if", Description = "Test: a line over a villager only when the condition holds for everyone near, through Legends.Say: legends test say-if <villager key> <condition> <line>", Permission = CommandPermission.Admin)]
    string TestSayIf(CommandContext c, [Greedy] string text = "")
    {
        var parts = text.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 3) return "legends test say-if <villager key> <condition> <line>";
        return SaidAnswer(Legends.SayWithReason(parts[0], parts[2], Legends.DefaultSpeechPriority, parts[1]));
    }

    static string SaidAnswer((bool Said, string Why) answer) => answer.Said ? "said" : $"not said: {answer.Why}";
}

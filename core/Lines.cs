namespace LivingLegends;

// A `when` block's condition (docs/legends-format.md). side: and story: read one player's own story; flag: reads the
// world's flags. Anything else never holds.
static class LineCondition
{
    // Within this of a villager, a player's story counts for what he says to everyone near.
    internal const double NearRange = 40;

    public static bool IsPerPlayer(string condition)
    {
        var c = condition.Trim();
        return c.StartsWith("side:", StringComparison.Ordinal) || c.StartsWith("story:", StringComparison.Ordinal)
            || c.StartsWith("!story:", StringComparison.Ordinal);
    }

    // One of the forms Holds reads, whether or not it holds now.
    public static bool IsKnown(string condition)
    {
        var c = condition.Trim();
        return IsPerPlayer(c) || c.StartsWith("flag:", StringComparison.Ordinal) || c.StartsWith("!flag:", StringComparison.Ordinal);
    }

    public static bool Holds(string condition, LegendState world, PlayerStory player)
    {
        var c = condition.Trim();
        if (c.StartsWith("side:", StringComparison.Ordinal)) return player.Side == c[5..];
        if (c.StartsWith("!flag:", StringComparison.Ordinal)) return !world.Flags.Contains(c[6..]);
        if (c.StartsWith("flag:", StringComparison.Ordinal)) return world.Flags.Contains(c[5..]);
        if (c.StartsWith("!story:", StringComparison.Ordinal)) return player.Flags.GetValueOrDefault(c[7..]) == 0;
        if (!c.StartsWith("story:", StringComparison.Ordinal)) return false;

        // story:<name>, story:<name>=<n> or story:<name>>=<n>. ">=" is looked for first: its "=" would cut the name short.
        var rest = c[6..];
        var atLeast = rest.IndexOf(">=", StringComparison.Ordinal);
        if (atLeast > 0) return long.TryParse(rest[(atLeast + 2)..], out var least) && player.Flags.GetValueOrDefault(rest[..atLeast]) >= least;
        var equals = rest.IndexOf('=');
        if (equals > 0) return long.TryParse(rest[(equals + 1)..], out var exactly) && player.Flags.GetValueOrDefault(rest[..equals]) == exactly;
        return player.Flags.GetValueOrDefault(rest) != 0;
    }

    // A bubble is one per villager and everyone near sees it, so a per-player condition must hold for each of them, and
    // with nobody near there is nobody it holds for.
    public static bool HoldsForAll(string condition, LegendState world, IReadOnlyList<PlayerStory> near)
    {
        if (!IsPerPlayer(condition)) return Holds(condition, world, new PlayerStory());
        return near.Count > 0 && near.All(p => Holds(condition, world, p));
    }
}

// A line Kiln can be handed for every player at once, with the condition that picks it for one of them (null for a
// villager's base line).
sealed record LineChoice(string Text, string? If, int Priority);

static class LinePicker
{
    // The lines that apply to everyone near: the base lines and every `when` block that holds for all of them, at the
    // top priority among those only.
    public static IReadOnlyList<string> PoolFor(VillagerLines lines, string kind, LegendState world, IReadOnlyList<PlayerStory> near) =>
        RankedPool(lines, kind, world, near).Lines;

    public static (IReadOnlyList<string> Lines, int Priority) RankedPool(VillagerLines lines, string kind, LegendState world,
        IReadOnlyList<PlayerStory> near)
    {
        var all = LinesOf(lines, kind).Select(l => (Text: l, lines.Priority))
            .Concat(lines.When.Where(w => LineCondition.HoldsForAll(w.If, world, near))
                .SelectMany(w => LinesOf(w, kind).Select(l => (Text: l, Priority: w.Priority ?? lines.Priority))))
            .ToList();
        if (all.Count == 0) return ([], lines.Priority);
        var top = all.Max(x => x.Priority);
        return (all.Where(x => x.Priority == top).Select(x => x.Text).ToList(), top);
    }

    // Kiln's Replace throws on more lines than this, or on an empty or longer one.
    const int MostChoices = 32;
    const int LongestLine = 200;

    // Every line of that kind, each with its condition, for Kiln to show one of to each player. A line that names a
    // player is left out: Kiln shows the same text in every player's game. Past the cap, each condition's first line goes
    // in before any condition's second, so a long list doesn't push a whole side out.
    public static IReadOnlyList<LineChoice> Choices(VillagerLines lines, string kind) =>
        LinesOf(lines, kind).Select(l => new LineChoice(l, null, lines.Priority))
            .Concat(lines.When.SelectMany(w => LinesOf(w, kind).Select(l => new LineChoice(l, w.If, w.Priority ?? lines.Priority))))
            .Where(c => c.Text.Length is > 0 and <= LongestLine && !LivingLegendsMod.Names(c.Text))
            .GroupBy(c => c.If)
            .SelectMany(g => g.Select((c, nth) => (Choice: c, Nth: nth)))
            .OrderBy(x => x.Nth)
            .Select(x => x.Choice)
            .Take(MostChoices)
            .ToList();

    // One player's line: one of the top-priority choices that hold for them, not the one they saw last when there are
    // two or more. -1 is the game's own line.
    public static int IndexFor(IReadOnlyList<LineChoice> choices, LegendState world, PlayerStory player, int last)
    {
        var holding = Enumerable.Range(0, choices.Count)
            .Where(i => choices[i].If is not { } condition || LineCondition.Holds(condition, world, player))
            .ToList();
        if (holding.Count == 0) return -1;
        var top = holding.Max(i => choices[i].Priority);
        var pool = holding.Where(i => choices[i].Priority == top).ToList();
        if (pool.Count > 1) pool.Remove(last);
        return pool[Random.Shared.Next(pool.Count)];
    }

    // Whether any `when` block reads a player's own story, so Kiln can be asked to pick for each player.
    public static bool HasPerPlayer(VillagerLines lines) => lines.When.Any(w => LineCondition.IsPerPlayer(w.If));

    static List<string> LinesOf(VillagerLines lines, string kind) => kind switch
    {
        "greetings" => lines.Greetings,
        "farewells" => lines.Farewells,
        "idle" => lines.Idle,
        _ => [],
    };

    static List<string> LinesOf(WhenLines lines, string kind) => kind switch
    {
        "greetings" => lines.Greetings,
        "farewells" => lines.Farewells,
        "idle" => lines.Idle,
        _ => [],
    };
}

// The bubble core last put over each villager, by NpcId, and its priority until it ends. Only core's own lines are
// ranked: a newer Npcs.Say from any other mod ends ours whatever its priority, and Kiln doesn't say when.
sealed class BubbleRanks
{
    readonly Dictionary<ulong, (int Priority, ulong Until)> showing = new();

    // Whether the villager shows nothing of ours, or a line of the same or a lower priority.
    public bool Allows(ulong npc, int priority, ulong now) =>
        priority is >= 1 and <= 10 && !(showing.TryGetValue(npc, out var shown) && now < shown.Until && shown.Priority > priority);

    // Keeps the line when it is allowed. Call it only for a line Kiln has taken: a refused one leaves the old bubble up.
    public bool Take(ulong npc, int priority, ulong now, ulong until)
    {
        if (!Allows(npc, priority, now)) return false;
        showing[npc] = (priority, until);
        return true;
    }

    public void Clear() => showing.Clear();
}

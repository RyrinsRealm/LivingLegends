namespace LivingLegends.Api;

// Per-player story flags and sides, in the world's save (LegendState.Story) by player key. A flag is a 64-bit number by
// name ("feud.accepted"), 0 when never set; a side is "none", "light" or "shadow". Add-ons read them here and change
// them through Legends.SetFlag and Legends.SetSide, so core stays the only writer. Tick thread.
public sealed class StoryFlags
{
    // Core 1.3.0 kept each flag as the ModValue "living-legends:flag.<name>"; the name rule still comes from there.
    const string Prefix = "flag.";

    readonly Func<LegendState?> world;
    // While no world's data is open (unit tests, a client in its menu).
    readonly Dictionary<string, PlayerStory> memory = new();

    internal StoryFlags() : this(() => null) { }

    internal StoryFlags(Func<LegendState?> world) => this.world = world;

    Dictionary<string, PlayerStory> Stories => world()?.Story ?? memory;

    PlayerStory? Find(string playerKey) => Stories.GetValueOrDefault(playerKey);

    PlayerStory StoryOf(string playerKey)
    {
        var stories = Stories;
        if (!stories.TryGetValue(playerKey, out var story)) stories[playerKey] = story = new PlayerStory();
        return story;
    }

    public long Get(string playerKey, string flag) => Find(playerKey)?.Flags.GetValueOrDefault(flag) ?? 0;

    // Flag names: lower-case letters, digits, '.', '_' and '-', starting with a letter, at most 59 characters.
    public static bool IsValidName(string flag) => PlayerCounters.IsValidId(Prefix + flag);

    // Every flag name a player has in this world.
    public IReadOnlyList<string> Names => Stories.Values.SelectMany(s => s.Flags.Keys).Distinct().Order(StringComparer.Ordinal).ToList();

    // "none" for a player whose story has no side yet, or whose copy from 1.3.0 hasn't run.
    public string SideOf(string playerKey) => Find(playerKey)?.Side ?? PlayerStory.NoSide;

    internal (bool Ok, string? Why) Set(string playerKey, string flag, long value)
    {
        if (!IsValidName(flag)) return (false, $"'{flag}' is not a flag name");
        // 0 is "not set", so it leaves the save.
        if (value == 0) Find(playerKey)?.Flags.Remove(flag);
        else StoryOf(playerKey).Flags[flag] = value;
        return (true, null);
    }

    internal (bool Ok, string? Why) SetSide(string playerKey, string side)
    {
        if (!PlayerStory.IsSide(side)) return (false, $"{side} is not none, light or shadow");
        StoryOf(playerKey).Side = side;
        return (true, null);
    }

    // Once per player per world: the flags core 1.3.0 kept as ModValues, by name without "flag.", and the world's old
    // side when the player has none of their own. What the story already holds wins. False once it has run, so a flag
    // cleared later never comes back.
    internal bool CopyOnce(string playerKey, IReadOnlyDictionary<string, long> oldFlags)
    {
        var story = StoryOf(playerKey);
        if (story.Copied) return false;
        foreach (var (flag, value) in oldFlags)
            if (value != 0) story.Flags.TryAdd(flag, value);
        if (story.Side == PlayerStory.NoSide && world()?.Side is { } side && PlayerStory.IsSide(side)) story.Side = side;
        story.Copied = true;
        return true;
    }
}

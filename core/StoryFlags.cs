namespace LivingLegends.Api;

// Per-player story flags: 64-bit numbers by name ("feud.accepted"), 0 when never set. Add-ons read them here and change
// them through Legends.SetFlag: Kiln lets only the defining mod write a ModValue, so the writer stays inside core.
public sealed class StoryFlags
{
    const string Prefix = "flag.";

    readonly PlayerCounters counters;

    internal StoryFlags() : this(new PlayerCounters()) { }

    internal StoryFlags(PlayerCounters counters) => this.counters = counters;

    // Also readable from Kiln directly as the ModValue "living-legends:flag.<name>".
    public long Get(string playerKey, string flag) => counters.Get(playerKey, Prefix + flag);

    // Flag names: lower-case letters, digits, '.', '_' and '-', starting with a letter, at most 59 characters.
    public static bool IsValidName(string flag) => PlayerCounters.IsValidId(Prefix + flag);

    // Every flag name set in this world so far.
    public IReadOnlyList<string> Names =>
        counters.Ids.Where(id => id.StartsWith(Prefix, StringComparison.Ordinal)).Select(id => id[Prefix.Length..]).ToList();

    internal (bool Ok, string? Why) Set(string playerKey, string flag, long value) => counters.Set(playerKey, Prefix + flag, value);
}

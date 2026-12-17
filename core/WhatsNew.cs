namespace LivingLegends.Api;

// Which core version each player last saw What's new for, by character key. Kept as major * 1,000,000 + minor * 1,000
// + patch in one counter, so 1.0.2-rc.1 and 1.0.2 are the same version and a test build doesn't show it twice.
sealed class WhatsNewBook
{
    const string Seen = "whatsnew.seen";

    readonly PlayerCounters counters;
    readonly WelcomeBook welcome;

    internal WhatsNewBook(PlayerCounters counters)
    {
        this.counters = counters;
        welcome = new WelcomeBook(counters);
    }

    // Reads, never writes. A player whose welcome is still unseen gets the welcome first and this after it.
    public bool ShouldShow(string playerKey, string coreVersion, bool switchOn) =>
        switchOn && welcome.HasSeen(playerKey) && counters.Get(playerKey, Seen) != Number(coreVersion);

    public (bool Ok, string? Why) MarkSeen(string playerKey, string version) => counters.Set(playerKey, Seen, Number(version));

    public (bool Ok, string? Why) Forget(string playerKey) => counters.Set(playerKey, Seen, 0);

    // "1.0.2-rc.1" is 1000002.
    static long Number(string version)
    {
        var v = Version.Parse(version.Split('-', '+')[0]);
        return v.Major * 1_000_000L + v.Minor * 1_000L + Math.Max(v.Build, 0);
    }
}

namespace LivingLegends.Api;

// The one intensity setting every Living mod reads. Each mod turns the step into its own numbers.
public enum Intensity
{
    Off,
    Gentle,
    Normal,
    Harsh,
}

// The add-ons' pages on core's Options window: a title and named on/off switches per mod. The Options window shows only
// mods that are loaded, in the order they registered. With read and write callbacks the switches can be flipped from
// core's window and its `legends switch` command; core calls them on the tick thread. Without them the page lists the
// switches and points to the mod's own settings.
public sealed class SettingsRegistry
{
    internal sealed record Page(string ModId, string Title, IReadOnlyList<string> Switches, Func<string, bool>? Read,
        Action<string, bool>? Write);

    readonly List<Page> pages = [];
    readonly Lock gate = new();

    public void Register(string modId, string title, IReadOnlyList<string> switchNames) =>
        Register(modId, title, switchNames, null, null);

    // Registering a mod again replaces its page (a reloaded add-on registers again).
    public void Register(string modId, string title, IReadOnlyList<string> switchNames, Func<string, bool>? read,
        Action<string, bool>? write)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        var page = new Page(modId, title, switchNames.ToList(), read, write);
        lock (gate)
        {
            var at = pages.FindIndex(p => p.ModId == modId);
            if (at >= 0) pages[at] = page;
            else pages.Add(page);
        }
    }

    // The mod ids whose pages show.
    public IReadOnlyList<string> PagesFor(Func<string, bool> isLoaded) => Loaded(isLoaded).Select(p => p.ModId).ToList();

    internal IReadOnlyList<Page> Loaded(Func<string, bool> isLoaded)
    {
        lock (gate) return pages.Where(p => isLoaded(p.ModId)).ToList();
    }
}

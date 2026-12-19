namespace LivingLegends.Api;

// Steps of the first-join welcome, each from the mod that registered it ("living-larder:foods"). A step shows only
// while its mod is loaded. One with a "comes after" mod shows after every step of that mod when it is loaded, and in
// its own place when it is not: a missing mod never holds a step back.
public sealed class Walkthrough
{
    sealed record Step(string ModId, string StepId, string Text, string? ComesAfter, IReadOnlyList<string> Settings);

    readonly List<Step> steps = [];
    readonly Lock gate = new();

    // Adding a step id again replaces its text and gate (a reloaded add-on registers again).
    public void Add(string modId, string stepId, string text, string? comesAfter) => Add(modId, stepId, text, comesAfter, []);

    // As Add, with the names of the mod's own settings (Legends.Settings) the welcome draws under the step's text, with
    // the same controls as the page.
    public void Add(string modId, string stepId, string text, string? comesAfter, IReadOnlyList<string> settingNames)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(stepId);
        lock (gate)
        {
            var step = new Step(modId, stepId, text, comesAfter, settingNames.ToList());
            var at = steps.FindIndex(s => s.ModId == modId && s.StepId == stepId);
            if (at >= 0) steps[at] = step;
            else steps.Add(step);
        }
    }

    internal void Remove(string modId, string stepId)
    {
        lock (gate) steps.RemoveAll(s => s.ModId == modId && s.StepId == stepId);
    }

    // "modId:stepId" of each step to show, in order.
    public IReadOnlyList<string> StepsFor(Func<string, bool> isLoaded) =>
        Ordered(isLoaded).Select(s => $"{s.ModId}:{s.StepId}").ToList();

    // The setting names a step shows; empty when it names none, or its mod isn't loaded.
    public IReadOnlyList<string> SettingsOf(string modId, string stepId, Func<string, bool> isLoaded)
    {
        if (!isLoaded(modId)) return [];
        lock (gate) return steps.FirstOrDefault(s => s.ModId == modId && s.StepId == stepId)?.Settings ?? [];
    }

    internal IReadOnlyList<(string ModId, string Text, IReadOnlyList<string> Settings)> TextsFor(Func<string, bool> isLoaded) =>
        Ordered(isLoaded).Select(s => (s.ModId, s.Text, s.Settings)).ToList();

    // In the order they were added, except that a step waits for the steps of its loaded "comes after" mod. Steps that
    // wait on each other in a ring go last, in the order they were added.
    List<Step> Ordered(Func<string, bool> isLoaded)
    {
        List<Step> waiting;
        lock (gate) waiting = steps.Where(s => isLoaded(s.ModId)).ToList();
        var placed = new List<Step>();
        while (waiting.Count > 0)
        {
            var next = waiting.FirstOrDefault(s => s.ComesAfter is not { } after || after == s.ModId || !isLoaded(after)
                                                   || waiting.All(w => w.ModId != after));
            next ??= waiting[0];
            placed.Add(next);
            waiting.Remove(next);
        }
        return placed;
    }
}

// Whether each player has seen the welcome, by character key. Saved with the character on this world, so a player new to
// a world gets it there once.
public sealed class WelcomeBook
{
    const string Seen = "welcome.seen";

    readonly PlayerCounters counters;

    internal WelcomeBook() : this(new PlayerCounters()) { }

    internal WelcomeBook(PlayerCounters counters) => this.counters = counters;

    public bool HasSeen(string playerKey) => counters.Get(playerKey, Seen) > 0;

    // The host's answer when a player joins: true tells that player's game to open the welcome. Reads the seen mark,
    // writes nothing.
    public bool OnJoin(string playerKey) => !HasSeen(playerKey);

    // Marked when the player closes the welcome, never on join: core writes nothing into a character by joining.
    internal (bool Ok, string? Why) MarkSeen(string playerKey) => counters.Set(playerKey, Seen, 1);

    internal (bool Ok, string? Why) Forget(string playerKey) => counters.Set(playerKey, Seen, 0);
}

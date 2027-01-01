using System.Globalization;
using System.Text.RegularExpressions;

namespace LivingLegends.Api;

// The intensity steps. Each mod turns a step into its own numbers. Off is no step since core 1.0.4 (each mod has its own
// switch); it stays here, still 0, so mods built for contract 1.0 and 1.1 still load, and a saved Off reads as Normal.
public enum Intensity
{
    Off,
    Gentle,
    Normal,
    Harsh,
}

// One setting on a mod's block of the Living Legends page: a switch, a choice of named states, a number, a text list or
// the mod's own intensity.
// Core reads and writes it only through the mod's callbacks, on the tick thread. A value that doesn't fit is refused,
// never clamped, and the write callback isn't called.
public sealed partial class Setting
{
    // A text-list name: "flat white", "Sadie's brew", "cold-brew_2". Commas separate names, so a name has none.
    [GeneratedRegex(@"^[\p{L}\p{Nd} _'-]+$")]
    private static partial Regex ListName();

    // A group name: "Meat", "Fish & seafood", "Cade's tools". Trimmed first.
    [GeneratedRegex(@"^[\p{L}\p{Nd} '&-]{1,40}$")]
    private static partial Regex GroupName();

    // A readable name: "Beef: days kept", "50% (max)". Trimmed first. No # (ImGui's id marker).
    [GeneratedRegex(@"^[\p{L}\p{Nd} '&\-,.():/%]{1,60}$")]
    private static partial Regex ReadableName();

    // The key: legends set, saves and the page's ids use it.
    public string Name { get; }

    // The name players read on the page (contract 1.6): the one the mod gave with Shown, or the key in readable form.
    public string Label => label ?? (Kind == "intensity" ? "Intensity" : AutoLabel(Name));

    // "switch", "choice", "number", "textlist" or "intensity".
    public string Kind { get; }

    // A choice's states, or an intensity's choices, in the order the dropdown shows them; empty for the other kinds.
    public IReadOnlyList<string> States { get; private init; } = [];

    public double Min { get; }
    public double Max { get; }
    public double Step { get; }

    // The heading it shows under on the page (contract 1.6); null for none, which shows above every group.
    public string? Group { get; private set; }

    // Null for a switch a mod registered without callbacks: the page names it and points to the mod's own settings.
    readonly Func<string>? read;
    readonly Func<string, (Action? Write, string? Why)>? parse;

    // Null until the mod gives one with Shown.
    string? label;

    Setting(string name, string kind, Func<string>? read, Func<string, (Action?, string?)>? parse)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        Kind = kind;
        this.read = read;
        this.parse = parse;
    }

    Setting(string name, IReadOnlyList<string> states, Func<string> read, Func<string, (Action?, string?)> parse)
        : this(name, "choice", read, parse) => States = states;

    Setting(string name, double min, double max, double step, Func<double> read, Func<string, (Action?, string?)> parse)
        : this(name, "number", () => Format(read()), parse) => (Min, Max, Step) = (min, max, step);

    public static Setting Switch(string name, Func<bool> read, Action<bool> write)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        return new(name, "switch", () => read() ? "on" : "off", text => text.Trim().ToLowerInvariant() switch
        {
            "on" => (() => write(true), null),
            "off" => (() => write(false), null),
            _ => (null, $"'{text}' is not on or off"),
        });
    }

    // The old Register without a write callback: the page shows the switch (or only its name, with no read either) and
    // points to the mod's own settings.
    internal static Setting KeptByMod(string name, Func<bool>? read) =>
        new(name, "switch", read is null ? null : () => read() ? "on" : "off", null);

    public static Setting Choice(string name, IReadOnlyList<string> states, Func<string> read, Action<string> write)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        if (states is null || states.Count == 0) throw new ArgumentException("a choice needs at least one state", nameof(states));
        var copy = states.ToList();
        return new(name, copy, read, text =>
        {
            // The console is forgiving about case; the mod is always handed the state as it registered it.
            var state = copy.FirstOrDefault(s => string.Equals(s, text.Trim(), StringComparison.OrdinalIgnoreCase));
            return state is null ? (null, $"'{text}' is not one of {string.Join(", ", copy)}") : (() => write(state), null);
        });
    }

    // The mod's own intensity, kept in its own per-world settings (contract 1.2): Linked follows the shared step, or the
    // mod's own Gentle, Normal or Harsh. Its name and kind are both "intensity", and its block on the page starts with it.
    // Off is refused: a mod turns off with its own switch.
    public static Setting Intensity(Func<IntensityChoice> read, Action<IntensityChoice> write)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        return new("intensity", "intensity", () => read().ToString(), text =>
            IntensityLinks.ParseChoice(text) is { } choice ? (() => write(choice), null) : (null, IntensityLinks.ChoiceRefusal(text)))
        {
            States = Enum.GetNames<IntensityChoice>(),
        };
    }

    public static Setting Number(string name, double min, double max, double step, Func<double> read, Action<double> write)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        if (!double.IsFinite(min) || !double.IsFinite(max) || min > max) throw new ArgumentException($"{min} to {max} is not a range", nameof(max));
        if (!double.IsFinite(step) || step <= 0) throw new ArgumentException($"step {step} is not above 0", nameof(step));
        return new(name, min, max, step, read, text =>
        {
            if (!double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
                return (null, $"'{text}' is not a number");
            if (number < min || number > max) return (null, $"{text.Trim()} is outside {Format(min)} to {Format(max)}");
            // 0.1 steps don't add up exactly in binary, so "on a step" allows a millionth of a step either way.
            var steps = (number - min) / step;
            if (Math.Abs(steps - Math.Round(steps)) > 1e-6) return (null, $"{text.Trim()} is not on a step of {Format(step)} from {Format(min)}");
            return (() => write(number), null);
        });
    }

    public static Setting TextList(string name, Func<IReadOnlyList<string>> read, Action<IReadOnlyList<string>> write)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        return new(name, "textlist", () => string.Join(", ", read()), text =>
        {
            if (string.IsNullOrWhiteSpace(text)) return (() => write([]), null);
            var names = text.Split(',').Select(n => n.Trim()).ToList();
            if (names.FirstOrDefault(n => !ListName().IsMatch(n)) is { } bad)
                return (null, bad.Length == 0
                    ? $"'{text}' has an empty name between commas"
                    : $"'{bad}' is not a name (letters, digits, spaces, '-', '_' and ')");
            return (() => write(names), null);
        });
    }

    // Puts the setting under a heading on the page, closed at first. Nothing else changes: legends set and every call
    // still reach it by its name. The mod's own intensity always goes first, in no group.
    public Setting In(string group)
    {
        if (Kind == "intensity") throw new ArgumentException("a mod's own intensity goes first, in no group", nameof(group));
        var name = group?.Trim() ?? "";
        if (!GroupName().IsMatch(name))
            throw new ArgumentException($"'{group}' is not a group name (letters, digits, spaces, ', & and -, 1 to 40 characters)", nameof(group));
        Group = name;
        return this;
    }

    // Gives the setting the name players read on the page. Nothing else changes: legends set, saves and every call
    // still reach it by its key. The mod's own intensity always shows as Intensity.
    public Setting Shown(string label)
    {
        if (Kind == "intensity") throw new ArgumentException("a mod's own intensity is always shown as Intensity", nameof(label));
        var name = label?.Trim() ?? "";
        if (!ReadableName().IsMatch(name))
            throw new ArgumentException(
                $"'{label}' is not a readable name (1 to 60 characters: letters, digits, spaces and ' & - , . ( ) : / %; no #)", nameof(label));
        this.label = name;
        return this;
    }

    // A key in readable form, for a setting with no given name: "villagers-eat" reads "Villagers eat". It is shown
    // whatever it holds, since the mod already registered the key.
    internal static string AutoLabel(string name)
    {
        var words = name.Replace('-', ' ').Replace('_', ' ');
        return words.Length == 0 ? words : char.ToUpperInvariant(words[0]) + words[1..];
    }

    internal bool Readable => read is not null;

    // False for a switch the mod changes only in its own settings.
    internal bool Writable => parse is not null;

    // The value as the page and the console show it; null when the mod keeps it to itself.
    internal string? Read() => read?.Invoke();

    // Checks the text and, when it fits, hands it to the mod. Why says what was wrong with a refusal.
    internal (bool Ok, string? Why) TrySet(string text, string title)
    {
        if (parse is null) return (false, $"{title} sets {Name} in its own settings");
        var (write, why) = parse(text);
        if (write is null) return (false, why);
        write();
        return (true, null);
    }

    internal static string Format(double number) => number.ToString(CultureInfo.InvariantCulture);
}

// The add-ons' blocks on core's Living Legends page: a title and named settings per mod. The page shows only mods that
// are loaded, in the order they registered. Core reads and writes the settings through the mod's callbacks, from the
// page, the welcome and `legends set`, on the tick thread.
public sealed class SettingsRegistry
{
    internal sealed record Page(string ModId, string Title, IReadOnlyList<Setting> Settings)
    {
        public Setting? Find(string name) => Settings.FirstOrDefault(s => s.Name == name);
    }

    readonly List<Page> pages = [];
    readonly Lock gate = new();

    public void Register(string modId, string title, IReadOnlyList<string> switchNames) =>
        Register(modId, title, switchNames, null, null);

    // Switches only, as before contract 1.1. Without read and write the page lists the switches and points to the
    // mod's own settings.
    public void Register(string modId, string title, IReadOnlyList<string> switchNames, Func<string, bool>? read,
        Action<string, bool>? write)
    {
        var settings = switchNames.Select(name => read is null || write is null
            ? Setting.KeptByMod(name, read is null ? null : () => read(name))
            : Setting.Switch(name, () => read(name), on => write(name, on))).ToList();
        Register(modId, title, settings);
    }

    // Registering a mod again replaces its page (a reloaded add-on registers again). A mod's own intensity goes first,
    // wherever it is in the list.
    public void Register(string modId, string title, IReadOnlyList<Setting> settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        var twice = settings.GroupBy(s => s.Name).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null) throw new ArgumentException($"{modId} has two settings called {twice.Key}", nameof(settings));
        var page = new Page(modId, title, settings.OrderBy(s => s.Kind == "intensity" ? 0 : 1).ToList());
        lock (gate)
        {
            var at = pages.FindIndex(p => p.ModId == modId);
            if (at >= 0) pages[at] = page;
            else pages.Add(page);
        }
    }

    // The mod ids whose pages show.
    public IReadOnlyList<string> PagesFor(Func<string, bool> isLoaded) => Loaded(isLoaded).Select(p => p.ModId).ToList();

    // A mod's setting names in page order; empty for a mod that registered none.
    public IReadOnlyList<string> NamesOf(string modId) => PageOf(modId)?.Settings.Select(s => s.Name).ToList() ?? [];

    // A mod's group names in the order its settings first use them.
    public IReadOnlyList<string> GroupsOf(string modId) =>
        PageOf(modId)?.Settings.Select(s => s.Group).OfType<string>().Distinct().ToList() ?? [];

    // The names in one of a mod's groups, in page order.
    public IReadOnlyList<string> NamesIn(string modId, string group) =>
        PageOf(modId)?.Settings.Where(s => s.Group == group).Select(s => s.Name).ToList() ?? [];

    // The page's search box: the keys of the settings whose readable name or key holds the text, any case, in page
    // order. Empty text finds them all.
    public IReadOnlyList<string> Find(string modId, string text) =>
        PageOf(modId)?.Settings.Where(s => Matches(s.Name, s.Label, text)).Select(s => s.Name).ToList() ?? [];

    internal static bool Matches(string name, string label, string text)
    {
        var term = text.Trim();
        return label.Contains(term, StringComparison.OrdinalIgnoreCase) || name.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    // One row of `legends set`'s list: "larder:villagers-eat (Villagers eat): on (switch)". A null value is a setting
    // its mod keeps in its own settings.
    internal static string ListRow(string modId, Setting setting, string? value) =>
        $"{modId}:{setting.Name} ({setting.Label}): {value ?? "(its own settings)"} ({Describe(setting)})";

    static string Describe(Setting setting) => setting.Kind switch
    {
        "choice" => $"choice: {string.Join(", ", setting.States)}",
        "number" => $"number {Setting.Format(setting.Min)} to {Setting.Format(setting.Max)}, step {Setting.Format(setting.Step)}",
        "textlist" => "text list, names separated by commas",
        "intensity" => $"intensity: {string.Join(", ", setting.States)}",
        _ => "switch",
    };

    // "switch", "choice", "number", "textlist" or "intensity"; null when the mod has no such setting.
    public string? KindOf(string modId, string name) => PageOf(modId)?.Find(name)?.Kind;

    // The value as text: a switch is "on" or "off", a number "2.5", a text list "a, b, c". Null when there is no such
    // setting or its mod keeps it in its own settings. Calls the mod's read callback.
    public string? Get(string modId, string name) => PageOf(modId)?.Find(name)?.Read();

    // Checks the text against the setting and writes it through the mod's callback. A refusal writes nothing and Why
    // says what was wrong.
    public (bool Ok, string? Why) TrySet(string modId, string name, string text)
    {
        if (PageOf(modId) is not { } page) return (false, $"no mod {modId} has settings here");
        if (page.Find(name) is not { } setting) return (false, $"{page.Title} has no setting {name}");
        return setting.TrySet(text, page.Title);
    }

    // What `legends set <mod>:<name> <value>` does, with the same checks as TrySet. Message is the console's answer.
    public (bool Ok, string Message) SetFromCommand(string target, string text)
    {
        var cut = target.IndexOf(':');
        if (cut < 1 || cut == target.Length - 1) return (false, $"'{target}' is not <mod>:<name>. legends set lists them.");
        var (modId, name) = (target[..cut], target[(cut + 1)..]);
        var (ok, why) = TrySet(modId, name, text);
        return ok ? (true, $"{target} is now {Get(modId, name) ?? text}") : (false, $"{target} not set: {why}");
    }

    // Core's stand-in mod leaves the page again (`legends test intensity off`). Mods themselves never leave it.
    internal void Remove(string modId)
    {
        lock (gate) pages.RemoveAll(p => p.ModId == modId);
    }

    internal IReadOnlyList<Page> Loaded(Func<string, bool> isLoaded)
    {
        lock (gate) return pages.Where(p => isLoaded(p.ModId)).ToList();
    }

    Page? PageOf(string modId)
    {
        lock (gate) return pages.FirstOrDefault(p => p.ModId == modId);
    }
}

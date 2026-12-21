using Kiln;

namespace LivingLegends.Api;

// What a mod saves as its own intensity, in its own per-world settings (Setting.Intensity). Linked follows the shared step.
public enum IntensityChoice
{
    Linked,
    Gentle,
    Normal,
    Harsh,
}

// The shared intensity and each mod's own (contract 1.2). Core keeps the shared step in the world's settings and hands
// read and write in here; each mod keeps its own choice and hands core its Setting.Intensity. Reading, describing and
// listing never write. Tick thread, as the settings' callbacks are.
public sealed class IntensityLinks
{
    const string Name = "intensity";
    const string Steps = "gentle, normal or harsh";

    readonly SettingsRegistry settings;
    readonly Func<Intensity> readShared;
    readonly Action<Intensity> writeShared;

    public IntensityLinks(SettingsRegistry settings, Func<Intensity> readShared, Action<Intensity> writeShared)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(readShared);
        ArgumentNullException.ThrowIfNull(writeShared);
        this.settings = settings;
        this.readShared = readShared;
        this.writeShared = writeShared;
    }

    // Core lists and links only mods that are loaded; left alone, every mod that registered counts.
    internal Func<string, bool> IsLoaded { get; init; } = _ => true;

    // One line per change, for core's kiln.log.
    internal Action<string> Log { get; init; } = _ => { };

    // The new shared step, once per change. Not raised for the step it already has, or for a refused one.
    public event Action<Intensity>? SharedChanged;

    // A saved Off (core 1.0.3 or older) reads as Normal, and stays Off in the file until the player picks a step.
    public Intensity Shared => AsStep(readShared());

    public (bool Ok, string Message) SetShared(string text)
    {
        if (ParseStep(text) is not { } step) return (false, StepRefusal(text));
        var saved = readShared();
        if (saved == step) return (true, $"Shared intensity is already {step}.");
        var before = AsStep(saved);
        writeShared(step);
        Log($"intensity: shared is now {step}");
        // A saved Off picked as Normal is written, but every mod already read it as Normal.
        if (step != before) SharedChanged?.Invoke(step);
        return (true, $"Shared intensity is now {step}.");
    }

    // The world's file changed outside core: on Kiln's Settings screen (Api) or by an edit of the file (File). Every
    // linked mod hears a new step as it would from the page. before is the step core last knew; a saved Off counts as
    // Normal. A world switch (World) or a server's values (Server) are not an edit. True when it told the mods.
    internal bool SharedEdited(Intensity before, ConfigChangeSource source)
    {
        var from = source switch
        {
            ConfigChangeSource.Api => "Kiln's Settings",
            ConfigChangeSource.File => "the settings file",
            _ => null,
        };
        var now = Shared;
        if (from is null || now == AsStep(before)) return false;
        Log($"intensity: shared is now {now} (from {from})");
        SharedChanged?.Invoke(now);
        return true;
    }

    // The mod's own step, or the shared one when it is linked or has no intensity of its own (built for 1.0 or 1.1).
    public Intensity StepOf(string modId) => ChoiceOf(modId) switch
    {
        IntensityChoice.Gentle => Intensity.Gentle,
        IntensityChoice.Normal => Intensity.Normal,
        IntensityChoice.Harsh => Intensity.Harsh,
        _ => Shared,
    };

    // "Linked (Normal)" while the mod follows the shared step, its own step ("Harsh") otherwise.
    public string Describe(string modId) =>
        ChoiceOf(modId) is { } choice && choice != IntensityChoice.Linked ? choice.ToString() : $"Linked ({Shared})";

    // The page's "Link every mod" and `legends intensity link-all`. A mod already linked is not written again. The
    // answer is how many mods it changed.
    public int LinkAll()
    {
        var linked = 0;
        foreach (var modId in settings.PagesFor(IsLoaded))
        {
            if (!HasOwn(modId) || ChoiceOf(modId) == IntensityChoice.Linked) continue;
            try
            {
                if (settings.TrySet(modId, Name, nameof(IntensityChoice.Linked)).Ok) linked++;
            }
            catch (Exception ex)
            {
                // One mod's write callback must not leave the rest unlinked.
                Log($"intensity: linking {modId} threw: {ex.Message}");
            }
        }
        Log($"intensity: linked {linked} mods");
        return linked;
    }

    // What `legends intensity` runs: nothing lists every step; "gentle|normal|harsh" sets the shared one;
    // "<mod> linked|gentle|normal|harsh" sets one mod; "link-all" links them all. A refusal writes nothing.
    public (bool Ok, string Message) Command(string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return words switch
        {
            [] => (true, List()),
            [var word] when word.Equals("link-all", StringComparison.OrdinalIgnoreCase) => (true, $"Linked {LinkAll()} mods."),
            [var word] => SetShared(word),
            [var modId, var word] => SetMod(modId, word),
            _ => (false, "legends intensity [gentle|normal|harsh | <mod> linked|gentle|normal|harsh | link-all]"),
        };
    }

    string List()
    {
        var lines = new List<string> { $"Shared intensity: {Shared}" };
        foreach (var modId in settings.PagesFor(IsLoaded)) lines.Add($"{modId} {Describe(modId)}");
        return string.Join("\n", lines);
    }

    (bool Ok, string Message) SetMod(string modId, string text)
    {
        if (!IsLoaded(modId) || !settings.PagesFor(IsLoaded).Contains(modId))
            return (false, $"No mod {modId} has settings here. legends intensity lists them.");
        if (!HasOwn(modId)) return (false, $"{modId} has no intensity of its own: it always follows the shared step.");
        if (ParseChoice(text) is not { } choice) return (false, $"{modId} not set: {ChoiceRefusal(text)}");
        if (ChoiceOf(modId) == choice) return (true, $"{modId} is already {Describe(modId)}.");
        var (ok, why) = settings.TrySet(modId, Name, choice.ToString());
        if (!ok) return (false, $"{modId} not set: {why}");
        Log($"intensity: {modId} is now {choice}");
        return (true, $"{modId} is now {Describe(modId)}.");
    }

    bool HasOwn(string modId) => settings.KindOf(modId, Name) == Name;

    // Null when the mod has no intensity of its own, or its value isn't one of the choices: it follows the shared step.
    IntensityChoice? ChoiceOf(string modId) => HasOwn(modId) ? ParseChoice(settings.Get(modId, Name)) : null;

    static Intensity AsStep(Intensity saved) => IsStep(saved) ? saved : Intensity.Normal;

    internal static bool IsStep(Intensity step) => step is Intensity.Gentle or Intensity.Normal or Intensity.Harsh;

    // By name only, in any case: "2" or "Gentle, Harsh" would get past Enum.TryParse.
    // No allocation: StepOf runs this on every Legends.IntensityOf call.
    internal static Intensity? ParseStep(string? text)
    {
        var word = text.AsSpan().Trim();
        if (word.Equals(nameof(Intensity.Gentle), StringComparison.OrdinalIgnoreCase)) return Intensity.Gentle;
        if (word.Equals(nameof(Intensity.Normal), StringComparison.OrdinalIgnoreCase)) return Intensity.Normal;
        if (word.Equals(nameof(Intensity.Harsh), StringComparison.OrdinalIgnoreCase)) return Intensity.Harsh;
        return null;
    }

    internal static IntensityChoice? ParseChoice(string? text)
    {
        var word = text.AsSpan().Trim();
        if (word.Equals(nameof(IntensityChoice.Linked), StringComparison.OrdinalIgnoreCase)) return IntensityChoice.Linked;
        if (word.Equals(nameof(IntensityChoice.Gentle), StringComparison.OrdinalIgnoreCase)) return IntensityChoice.Gentle;
        if (word.Equals(nameof(IntensityChoice.Normal), StringComparison.OrdinalIgnoreCase)) return IntensityChoice.Normal;
        if (word.Equals(nameof(IntensityChoice.Harsh), StringComparison.OrdinalIgnoreCase)) return IntensityChoice.Harsh;
        return null;
    }

    internal static string StepRefusal(string? text) => $"'{text}' is not {Steps}{OffNote(text)}";

    internal static string ChoiceRefusal(string? text) => $"'{text}' is not linked, {Steps}{OffNote(text)}";

    static string OffNote(string? text) =>
        string.Equals(text?.Trim(), "off", StringComparison.OrdinalIgnoreCase)
            ? " (off is no step any more: each mod has its own switch to turn it off)"
            : "";
}

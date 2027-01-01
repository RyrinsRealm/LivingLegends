using LivingLegends.Api;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape140;

namespace LivingLegends.Tests;

// What the readable-name tests need (spec: .modkit/specs/core-1.4-labels/SPEC.md). The new members are reached by name,
// so one the build hasn't made yet reads "missing: <what>", never a crash or a compile error.
static class CoreShape140Labels
{
    // Setting.Shown(label), rule 1.
    public static Setting Shown(Setting setting, string? label) =>
        (Setting)Run(setting, "Shown", [typeof(string)], label)!;

    // Setting.Label: the given name, or the automatic form.
    public static string LabelOf(Setting setting)
    {
        var label = Member(setting, "Label") as string;
        if (label is null) Missing("Setting.Label as a string that is never null");
        return label;
    }

    // Setting.AutoLabel(name), rule 4.
    public static string AutoLabel(string name) =>
        (string)RunStatic(typeof(Setting), "AutoLabel", [typeof(string)], name)!;

    // SettingsRegistry.Matches(name, label, text), rule 7.
    public static bool Matches(string name, string label, string text) =>
        (bool)RunStatic(typeof(SettingsRegistry), "Matches", [typeof(string), typeof(string), typeof(string)], name, label, text)!;

    // SettingsRegistry.ListRow(modId, setting, value), rule 8.
    public static string ListRow(string modId, Setting setting, string? value) =>
        (string)RunStatic(typeof(SettingsRegistry), "ListRow", [typeof(string), typeof(Setting), typeof(string)], modId, setting, value)!;

    // GroupsTestFoods.Settings(read, write), rule 11: the stand-in's 100 settings, for the host and a joined game alike.
    public static IReadOnlyList<Setting> GroupsTestSettings(Func<string, double> read, Action<string, double> write)
    {
        var type = TypeNamed("LivingLegends.GroupsTestFoods");
        var settings = RunStatic(type, "Settings", [typeof(Func<string, double>), typeof(Action<string, double>)], read, write) as IEnumerable<Setting>;
        if (settings is null) Missing("GroupsTestFoods.Settings returning the stand-in's settings");
        return settings.ToList();
    }

    // "beef" as "Beef": the first letter upper-cased.
    public static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}

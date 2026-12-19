namespace LivingLegends;

// The "What's new in Living Legends" window's text. Rewrite both with each core version: players see it once per version.
public static class WhatsNewNotes
{
    public const string Version = "1.0.3";

    public static IReadOnlyList<string> Lines { get; } =
    [
        "The Living Legends page (F8) can now show a Living mod's dropdowns, numbers and lists, not only tick boxes.",
        "The welcome can show a mod's settings right under its step; changing one there changes it on the page too.",
        "A value that doesn't fit is turned away and the old one stays. kiln.log says why.",
        "For mod makers: integration contract 1.1 adds choice, number and text-list settings, and `legends set`.",
    ];
}

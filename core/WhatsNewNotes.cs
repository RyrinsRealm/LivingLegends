namespace LivingLegends;

// The "What's new in Living Legends" window's text. Rewrite both with each core version: players see it once per version.
public static class WhatsNewNotes
{
    public const string Version = "1.0.2";

    public static IReadOnlyList<string> Lines { get; } =
    [
        "F8 now opens the Living Legends page in Kiln's menu, and F8 again closes it.",
        "Living Legends in the pause menu, and its gold button on Kiln's Mods list, open the same page.",
        "The floating Living Legends window is gone: every setting lives on that page.",
        "This window has its own switch, \"Show What's new after core updates\", on the page. It starts off.",
        "For mod makers: Living mods now build against integration contract 1.0 (Legends.Supports).",
    ];
}

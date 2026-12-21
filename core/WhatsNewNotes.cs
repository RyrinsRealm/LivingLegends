namespace LivingLegends;

// The "What's new in Living Legends" window's text. Rewrite both with each core version: players see it once per version.
public static class WhatsNewNotes
{
    public const string Version = "1.1.0";

    public static IReadOnlyList<string> Lines { get; } =
    [
        "Living mods can now bring their own items and recipes through Living Legends. An item is there whenever its mod is installed.",
        "Take a mod out and its stacks wait as [Missing: ...] until you put it back.",
        "On a world you host yourself, a mod you turn off loses its stacks in chests and its placed things for good. Keep it installed while they're there (a Kiln limit, reported).",
        "A mod's recipes show while that mod's own switch is on. Turning the switch off takes them away the next time you start the game.",
        "The Living Legends page (F8) shows how many items the Living mods added. legends items lists them.",
        "For mod makers: integration contract 1.3 adds Legends.Items.Register with ItemSpec and RecipeSpec, and Legends.Has(\"items\").",
    ];
}

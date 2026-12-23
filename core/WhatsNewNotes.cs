namespace LivingLegends;

// The "What's new in Living Legends" window's text. Rewrite both with each core version: players see it once per version.
public static class WhatsNewNotes
{
    public const string Version = "1.2.1";

    public static IReadOnlyList<string> Lines { get; } =
    [
        "Living Legends keeps running if one of its jobs keeps failing: that job is skipped and kiln.log says so once.",
        "A bed that doesn't skip the night keeps the night at normal speed for everyone while anyone sleeps on it.",
        // 1.2.0 came out a day earlier, so most players see its notes here for the first time.
        "Living mods can now bring beds and things to place, like a tent or a campfire, with their own comfort and warmth, their own recipe and their own look.",
        "Their recipes are listed whenever the mod is installed, even while the mod's switch is off.",
        "The Living Legends page (F8) counts beds and props with the items: \"Items: 5 from 1 mods\".",
        "The game takes away anything placed outside a base when you next start it, so a camp outside a base won't still be there.",
        "If you host a world and turn off the mod a placed thing came from, the placed thing is lost.",
        // 1.1.0 came out the same week, so most players jump straight here from 1.0.x and never saw its notes.
        "Living mods can now bring their own items and recipes through Living Legends. An item is there whenever its mod is installed.",
        "Take a mod out and its stacks wait as [Missing: ...] until you put it back.",
        "On a world you host yourself, a mod you turn off loses its stacks in chests and its placed things for good. Keep it installed while they're there (a Kiln limit, reported).",
        "A mod's item recipes show while that mod's own switch is on. Turning the switch off takes them away the next time you start the game.",
        "For mod makers: integration contract 1.4 adds PropSpec, ComfortSpec, SpotSpec and BlockRecipeSpec, new BedSpec fields, and Legends.Has(\"props\").",
    ];
}

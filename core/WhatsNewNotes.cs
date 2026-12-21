namespace LivingLegends;

// The "What's new in Living Legends" window's text. Rewrite both with each core version: players see it once per version.
public static class WhatsNewNotes
{
    public const string Version = "1.2.0";

    public static IReadOnlyList<string> Lines { get; } =
    [
        "Living mods can now bring beds and things to place, like a tent or a campfire, with their own comfort and warmth, their own recipe and their own look.",
        "Their recipes are listed whenever the mod is installed, even while the mod's switch is off.",
        "The Living Legends page (F8) counts beds and props with the items: \"Items: 5 from 1 mods\".",
        "The game takes away anything placed outside a base when you next start it, so a camp outside a base won't still be there.",
        "If you host a world and turn off the mod a placed thing came from, the placed thing is lost.",
        "For mod makers: integration contract 1.4 adds PropSpec, ComfortSpec, SpotSpec and BlockRecipeSpec, new BedSpec fields, and Legends.Has(\"props\").",
    ];
}

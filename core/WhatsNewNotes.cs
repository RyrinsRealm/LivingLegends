namespace LivingLegends;

// The "What's new in Living Legends" window's text. Rewrite both with each core version: players see it once per version.
public static class WhatsNewNotes
{
    public const string Version = "1.3.0";

    public static IReadOnlyList<string> Lines { get; } =
    [
        "Living mods can now bring things with models of their own, like a tent or a lantern at your hip. A light you hold shows its model in your hand and on the ground; other items you carry look like the game item they're copied from.",
        "A Living mod's tent can be solid only where its walls are, so you walk in through the front and lie down inside.",
        "A camp pack unpacks where you place it into a tent with a bedroll inside. To pack up your camp, press E on the tent (\"Pack up\") and you get the pack back. An admin can also use legends camps pack. Don't count on picking the pieces up by hand, as the game can refuse it.",
        "If your bag is full when you pack up, nothing comes up and you read \"Make room in your bag to pack up this camp.\" A camp's messages show on the line under your XP, not in chat.",
        "Before anything goes down, each piece's spot is checked for rock, walls, trees, furniture and other things, on a dedicated server too. If one has no room, or it can't be checked, nothing is placed and the pack goes back in your bag: \"There's no room to unpack here.\" Ferns, grass and bushes don't count.",
        "Hits can't break a camp's tent or bedroll.",
        "The game takes away anything placed outside a base when the world next starts. A camp out there goes too, but its pack is back in your bag the next time you join. If your bag is full then, it waits for a later join. A camp inside a base stays and still packs up as one.",
        "If you host a world and turn off the mod a camp came from, the camp is lost, as every placed thing is.",
        "Type legends camps to list the camps in your world, and legends links to see what the Living mods tell each other. The Living Legends page is still on F8.",
        "For mod makers: integration contract 1.5 adds ItemSpec.Model, PropSpec.Colliders, Legends.Hip, Legends.Links, PackSpec and Legends.Packs, the shares list in legends.module.json, and Legends.Has for each part.",
        // 1.2.x and 1.1.0 came out within days of each other, so many players jump straight here and never saw those notes.
        "Living mods can now bring beds and things to place, like a tent or a campfire, with their own comfort and warmth, their own recipe and their own look.",
        "A bed that doesn't skip the night keeps the night at normal speed for everyone while anyone sleeps on it.",
        "Their recipes are listed whenever the mod is installed, even while the mod's switch is off.",
        "Living mods can now bring their own items and recipes through Living Legends. An item is there whenever its mod is installed.",
        "Take a mod out and its stacks wait as [Missing: ...] until you put it back.",
        "On a world you host yourself, a mod you turn off loses its stacks in chests and its placed things for good. Keep it installed while they're there (a Kiln limit, reported).",
        "A mod's item recipes show while that mod's own switch is on. Turning the switch off takes them away the next time you start the game.",
    ];
}

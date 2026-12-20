namespace LivingLegends;

// The "What's new in Living Legends" window's text. Rewrite both with each core version: players see it once per version.
public static class WhatsNewNotes
{
    public const string Version = "1.0.4";

    public static IReadOnlyList<string> Lines { get; } =
    [
        "Each Living mod can now have its own Intensity on the Living Legends page (F8): Linked, Gentle, Normal or Harsh.",
        "A mod set to Linked follows the shared intensity at the top of the page. Link every mod links them all at once.",
        "The shared intensity is kept per world now. Each world takes your old setting the first time it opens.",
        "Off is gone from the intensity: each mod has its own switch for that. A saved Off reads as Normal.",
        "For mod makers: integration contract 1.2 adds Setting.Intensity, Legends.IntensityOf and Legends.IntensityChanged.",
    ];
}

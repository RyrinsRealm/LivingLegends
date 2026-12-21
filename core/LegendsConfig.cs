using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// One switch per system, every one off until the player turns it on (a settings file from before 1.0 has no keys for
// them and reads the defaults). Kept in the mod's settings file; a dedicated server's file is the one that counts.
public sealed class LegendsConfig
{
    // Core 1.0.3 and older kept the shared intensity here. Since 1.0.4 each world keeps its own (LegendsWorldConfig), and
    // this is only read to give a world its first value.
    [Synced]
    [Comment("The intensity from before core 1.0.4. Each world copies it once, the first time it opens on 1.0.4, and keeps its own after that. Off becomes Normal.")]
    public Intensity Intensity { get; set; } = Intensity.Off;

    [Synced]
    [Comment("Villagers greet you, chat now and then, and say goodbye with lines from the chapters.")]
    public bool Lines { get; set; }

    [Synced]
    [Comment("After a core update, each player sees a short What's new window once.")]
    public bool WhatsNew { get; set; }

    // Not synced: a joined game builds its item registry at load, before anything from the server could reach it, so
    // each PC keeps its own.
    [Comment("Test only: registers the stand-in mod items-test at the next start of this game or server.")]
    public bool TestItems { get; set; }
}

// The shared intensity, kept per world (Config.RegisterWorld): kiln/data/worlds/<world id>/config/living-legends-world.json.
// Mods set to Linked follow it; each mod keeps its own choice in its own per-world settings.
public sealed class LegendsWorldConfig
{
    [Synced]
    [Comment("Gentle, Normal or Harsh: the step every Living mod set to Linked follows in this world.")]
    public Intensity Intensity { get; set; } = Intensity.Normal;

    [Comment("True once this world has taken the intensity this PC (or server) had before core 1.0.4.")]
    public bool PcValueCopied { get; set; }

    // The first open on 1.0.4 takes the old PC value, once; a world that already has it keeps its own. Off was the old
    // default and is no step now, so it comes across as Normal. True when it copied.
    public bool CopyFromPc(Intensity pcValue)
    {
        if (PcValueCopied) return false;
        Intensity = IntensityLinks.IsStep(pcValue) ? pcValue : Intensity.Normal;
        PcValueCopied = true;
        return true;
    }
}

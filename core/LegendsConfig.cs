using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// What a world's file saves as its shared intensity, and all Kiln's Settings screen offers: the public Intensity keeps
// Off for contract 1.0, and Kiln's drop-down lists every name of an enum.
public enum SharedStep
{
    Gentle,
    Normal,
    Harsh,
}

// One switch per system, every one off until the player turns it on (a settings file from before 1.0 has no keys for
// them and reads the defaults). Kept in the mod's settings file; a dedicated server's file is the one that counts.
// Kiln's Settings screen draws every entry of this file, so only what players should change is in it.
public sealed class LegendsConfig
{
    // Core 1.0.3 and older kept the shared intensity here. Since 1.0.4 each world keeps its own (LegendsWorldConfig);
    // since 1.2 nothing reads this. An old file keeps its line, which Kiln marks "Unknown key".
    [ConfigIgnore]
    public Intensity Intensity { get; set; } = Intensity.Off;

    [Synced]
    [Comment("Villagers greet you, chat now and then and say goodbye, with lines from the Living Legends chapters.")]
    public bool Lines { get; set; }

    // Kiln asks the host for each player's greeting and goodbye of a villager whose lines follow a player's own story.
    // Off: those go by what holds for everyone near, as chatter does.
    [Synced]
    [Comment("Greetings and goodbyes picked for each player")]
    public bool PlayerLines { get; set; }

    [Synced]
    [Comment("After a Living Legends update, each player sees a short What's new window once.")]
    public bool WhatsNew { get; set; }

    // Since 1.2 the switch lives in core's data folder (TestSwitches), off Kiln's screen. Kept for mods' old code.
    [ConfigIgnore]
    [Comment("Test only: registers the stand-in mod items-test at the next start of this game or server.")]
    public bool TestItems { get; set; }
}

// The shared intensity, kept per world (Config.RegisterWorld): kiln/data/worlds/<world id>/config/living-legends-world.json.
// Mods set to Linked follow it; each mod keeps its own choice in its own per-world settings.
public sealed class LegendsWorldConfig
{
    // Saved under the key "intensity" that core 1.0.4 to 1.1 wrote, so every world file reads unchanged. An "Off" left
    // in one is not a SharedStep, and Kiln reads it as the default, Normal.
    [Synced]
    [Comment("How hard the Living mods push in this world when set to Linked: Gentle, Normal or Harsh.")]
    [ConfigKey("intensity")]
    public SharedStep Step { get; set; } = SharedStep.Normal;

    // The same step as code sees it. Off is no step, so it is kept as Normal.
    [ConfigIgnore]
    public Intensity Intensity
    {
        get => Step switch
        {
            SharedStep.Gentle => Intensity.Gentle,
            SharedStep.Harsh => Intensity.Harsh,
            _ => Intensity.Normal,
        };
        set => Step = value switch
        {
            Intensity.Gentle => SharedStep.Gentle,
            Intensity.Harsh => SharedStep.Harsh,
            _ => SharedStep.Normal,
        };
    }

    // Retired in 1.2 with the copy below: an old file keeps its line, which Kiln marks "Unknown key".
    [ConfigIgnore]
    public bool PcValueCopied { get; set; }

    // Core 1.0.4 to 1.1 called this the first time a world opened, to take the PC's old value once. Core no longer
    // does; it stays for mods' old code. Off becomes Normal. True when it copied.
    public bool CopyFromPc(Intensity pcValue)
    {
        if (PcValueCopied) return false;
        Intensity = IntensityLinks.IsStep(pcValue) ? pcValue : Intensity.Normal;
        PcValueCopied = true;
        return true;
    }
}

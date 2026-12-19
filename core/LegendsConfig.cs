using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// One switch per system, every one off until the player turns it on (a settings file from before 1.0 has no keys for
// them and reads the defaults). Kept in the mod's settings file; a dedicated server's file is the one that counts.
public sealed class LegendsConfig
{
    [Synced]
    [Comment("Off, Gentle, Normal or Harsh. Each Living mod turns this into its own numbers. Off: they do nothing.")]
    public Intensity Intensity { get; set; } = Intensity.Off;

    [Synced]
    [Comment("Villagers greet you, chat now and then, and say goodbye with lines from the chapters.")]
    public bool Lines { get; set; }

    [Synced]
    [Comment("After a core update, each player sees a short What's new window once.")]
    public bool WhatsNew { get; set; }

    [Synced]
    [Comment("For testing only (legends demo on|off): a sample settings page. Leave it off.")]
    public DemoConfig Demo { get; set; } = new();
}

// The test demo's on flag and its four values (SettingsDemo.cs).
public sealed class DemoConfig
{
    public bool On { get; set; }
    public bool Switch { get; set; }
    public string Mood { get; set; } = "calm";
    public double Strength { get; set; } = 2;
    public List<string> Coffees { get; set; } = [];
}

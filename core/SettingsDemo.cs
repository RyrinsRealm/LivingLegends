using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Test only: `legends demo on` puts one setting of each kind on a page of core's own, and a welcome step that names two
// of them, through the same public calls a Living mod makes. Off by default, and then none of it is registered.
public sealed partial class LivingLegendsMod
{
    const string DemoStep = "demo";

    // The instance whose callbacks the demo page is bound to.
    static LivingLegendsMod? demoOwner;

    void SyncDemo()
    {
        var on = config.Value.Demo.On;
        var present = Legends.Settings.NamesOf(Id).Count > 0;
        if (!on)
        {
            if (present) RemoveDemo();
            demoOwner = null;
            return;
        }
        // The page's callbacks capture the instance that registered it, so after a hot reload where the old instance
        // never removed its page, register again for this one.
        if (present && ReferenceEquals(demoOwner, this)) return;
        demoOwner = this;
        Legends.Settings.Register(Id, "Settings demo (test)",
        [
            Setting.Switch("demo-switch", () => config.Value.Demo.Switch, v => SaveDemo(d => d.Switch = v)),
            Setting.Choice("demo-mood", ["calm", "brisk", "wild"], () => config.Value.Demo.Mood, v => SaveDemo(d => d.Mood = v)),
            Setting.Number("demo-strength", 1, 5, 0.5, () => config.Value.Demo.Strength, v => SaveDemo(d => d.Strength = v)),
            Setting.TextList("demo-coffees", () => config.Value.Demo.Coffees, v => SaveDemo(d => d.Coffees = [.. v])),
        ]);
        Legends.Walkthrough.Add(Id, DemoStep, "Settings demo: pick a mood and a strength.", null, ["demo-mood", "demo-strength"]);
    }

    static void RemoveDemo()
    {
        Legends.Settings.Remove(Id);
        Legends.Walkthrough.Remove(Id, DemoStep);
    }

    void SaveDemo(Action<DemoConfig> change)
    {
        change(config.Value.Demo);
        config.Save();
    }

    [Command("legends demo", Description = "Test: a sample page with one setting of each kind: legends demo on|off", Permission = CommandPermission.Admin)]
    string DemoCommand(CommandContext c, [Greedy] string text = "")
    {
        var word = text.Trim().ToLowerInvariant();
        if (word is not ("on" or "off")) return $"The settings demo is {OnOff(config.Value.Demo.On)}. legends demo on|off";
        SaveDemo(d => d.On = word == "on");
        SyncDemo();
        ShowOptions(SavedNote());
        Log.Info($"options: demo {word}");
        return $"Settings demo is {word}.";
    }
}

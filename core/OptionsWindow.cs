using System.Collections.Concurrent;
using Kiln;

namespace LivingLegends;

// What the window shows, built on the tick thread and only read by the render thread.
sealed record OptionsView(bool Lines, bool Jobs, bool FollowerBeds, string Saved);

// The Options window: a switch per system. Draws on the render thread; a change goes back to the tick thread through
// the queue, which is where the settings are changed and saved.
sealed class OptionsWindow
{
    static readonly UiThemeSpec Look = new()
    {
        Base = UiStyle.Kiln,
        Background = 0.97f,
        Rounding = 4,
        Roles = new()
        {
            [UiThemeRole.Text] = Hex(0xece4d4),
            [UiThemeRole.TextMuted] = Hex(0xa9a090),
            [UiThemeRole.WindowBackground] = Hex(0x1a1f25),
            [UiThemeRole.PanelBackground] = Hex(0x222830),
            // Lighter than the window, or an empty tick box can't be seen (Living Larder's first test).
            [UiThemeRole.FrameBackground] = Hex(0x2a323c),
            [UiThemeRole.Border] = Hex(0x3b444e),
            [UiThemeRole.Accent] = Hex(0xe3ae5f),
            [UiThemeRole.Button] = Hex(0x222830),
            [UiThemeRole.Header] = Hex(0x8a6a3a),
        },
    };

    readonly ConcurrentQueue<Action> changes;
    readonly LivingLegendsMod mod;
    readonly UiScreen screen;
    volatile OptionsView? view;

    public OptionsWindow(LivingLegendsMod mod, ConcurrentQueue<Action> changes)
    {
        this.mod = mod;
        this.changes = changes;
        screen = Ui.Screen("Living Legends", Draw, new UiScreenOptions
        {
            Theme = Ui.Themes.Define("legends", Look),
            TitleBar = true,
            CloseButton = true,
            CloseOnEscape = true,
            Width = 520,
            Height = 330,
        });
    }

    public void Show(OptionsView v) => view = v;
    public void Toggle() => screen.Toggle();
    public void Open() => screen.Open();

    void Draw(UiDraw ui)
    {
        var v = view;
        if (v is null)
        {
            ui.TextDisabled("Loading...");
            return;
        }

        ui.Spacing();
        ui.Separator("Systems");
        ui.TextDisabled("Each system can be switched off on its own. Changes apply at once.");
        ui.Spacing();

        var lines = v.Lines;
        if (ui.Checkbox("Villager lines", ref lines)) Post(v with { Lines = lines }, () => mod.SetSystem(lines: lines));
        ui.TextDisabled("Greetings, chatter and goodbyes from the chapters, in the villager's own bubble.");
        ui.Spacing();

        var jobs = v.Jobs;
        if (ui.Checkbox("Jobs", ref jobs)) Post(v with { Jobs = jobs }, () => mod.SetSystem(jobs: jobs));
        ui.TextDisabled("Use a station and the villager of that trade walks over and works beside you.");
        ui.Spacing();

        var beds = v.FollowerBeds;
        if (ui.Checkbox("Keep a follower's bed", ref beds)) Post(v with { FollowerBeds = beds }, () => mod.SetSystem(followerBeds: beds));
        ui.TextDisabled("The game takes a bed from a villager who wanders far from it. This gives it back.");

        ui.Spacing();
        ui.Separator();
        ui.TextDisabled(v.Saved);
    }

    // Shown at once; the tick thread's next view confirms it.
    void Post(OptionsView shown, Action change)
    {
        view = shown;
        changes.Enqueue(change);
    }

    static Color Hex(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
}

using System.Collections.Concurrent;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// What the windows show, built on the tick thread and only read by the render thread. A switch whose mod gave core no
// way to read it has On = null.
sealed record OptionsView(Intensity Intensity, bool Lines, IReadOnlyList<PageView> Pages, string Saved);
sealed record PageView(string ModId, string Title, IReadOnlyList<(string Name, bool? On)> Switches);
sealed record WelcomeView(string PlayerKey, IReadOnlyList<(string ModId, string Text)> Steps);

// The one Options window: core's intensity and switches, then a block per loaded add-on that registered with core. Draws
// on the render thread; a change goes back to the tick thread through the queue, which is where settings are changed
// and saved. Kiln's own menu (Insert) takes a page of a mod's from Kiln 32.3 on, behind the KILNX033 opt-in; until the
// core takes that opt-in this window opens with F8 and from the pause menu.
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

    static readonly string[] Steps = Enum.GetNames<Intensity>();

    readonly ConcurrentQueue<Action> changes;
    readonly LivingLegendsMod mod;
    readonly UiScreen screen;
    readonly UiScreen welcome;
    volatile OptionsView? view;
    volatile WelcomeView? welcomeView;

    public OptionsWindow(LivingLegendsMod mod, ConcurrentQueue<Action> changes)
    {
        this.mod = mod;
        this.changes = changes;
        var theme = Ui.Themes.Define("legends", Look);
        screen = Ui.Screen("Living Legends", Draw, new UiScreenOptions
        {
            Theme = theme,
            TitleBar = true,
            CloseButton = true,
            CloseOnEscape = true,
            Width = 540,
            Height = 580,
        });
        welcome = Ui.Screen("Welcome to Living Legends", DrawWelcome, new UiScreenOptions
        {
            Theme = theme,
            TitleBar = true,
            CloseButton = false,
            CloseOnEscape = false,
            Width = 560,
            Height = 520,
        });
    }

    public void Show(OptionsView v) => view = v;
    public bool IsOpen => screen.IsOpen;

    // Opening asks the tick thread for a fresh view first: the core stops rebuilding it while the window is closed.
    public void Toggle()
    {
        if (!screen.IsOpen) changes.Enqueue(mod.RefreshOptions);
        screen.Toggle();
    }

    public void Open()
    {
        changes.Enqueue(mod.RefreshOptions);
        screen.Open();
    }

    public void OpenWelcome(WelcomeView v)
    {
        welcomeView = v;
        welcome.Open();
    }

    void Draw(UiDraw ui)
    {
        var v = view;
        if (v is null)
        {
            ui.TextDisabled("Loading...");
            return;
        }

        ui.Spacing();
        ui.Separator("Living Legends");
        ui.TextDisabled("Everything starts off. Turn on what you want; changes apply at once.");
        ui.Spacing();

        var step = (int)v.Intensity;
        if (ui.Combo("Intensity", ref step, Steps))
        {
            var picked = (Intensity)step;
            Post(v with { Intensity = picked }, () => mod.SetIntensity(picked));
        }
        ui.TextDisabled("One setting for every Living mod. Each mod decides what Gentle, Normal and Harsh mean for it.");
        ui.Spacing();

        var lines = v.Lines;
        if (ui.Checkbox("Villager lines", ref lines)) Post(v with { Lines = lines }, () => mod.SetLines(lines));
        ui.TextDisabled("Greetings, chatter and goodbyes from the chapters, in the villager's own bubble.");

        foreach (var page in v.Pages)
        {
            ui.Spacing();
            ui.Separator(page.Title);
            if (page.Switches.Count == 0) ui.TextDisabled("No switches.");
            foreach (var (name, on) in page.Switches)
            {
                if (on is not { } now)
                {
                    ui.TextDisabled($"{name}: set in {page.Title}'s own settings.");
                    continue;
                }
                var flip = now;
                var (modId, switchName) = (page.ModId, name);
                if (ui.Checkbox($"{name}##{modId}", ref flip))
                    changes.Enqueue(() => mod.SetSwitch($"{modId}:{switchName}", flip));
            }
        }

        ui.Spacing();
        ui.Separator();
        if (ui.Button("Show the welcome again")) changes.Enqueue(mod.ShowWelcomeToLocalPlayer);
        ui.TextDisabled(v.Saved);
    }

    void DrawWelcome(UiDraw ui)
    {
        if (welcomeView is not { } v) return;
        ui.Spacing();
        ui.TextWrapped("Thank you for playing with Living Legends.");
        ui.Spacing();
        ui.TextWrapped("Living Legends is a family of mods. This core holds the shared settings; each Living mod you "
                       + "installed adds its own villagers, jobs or stories on top.");
        ui.Spacing();
        ui.TextWrapped("Everything starts off, on new worlds and old ones. Nothing changes in your world until you turn it on.");
        if (v.Steps.Count > 0)
        {
            ui.Spacing();
            ui.Separator("Turn on what you want");
            foreach (var (_, text) in v.Steps) ui.TextWrapped(text);
        }
        ui.Spacing();
        ui.Separator();
        if (ui.Button("Open Options"))
        {
            CloseWelcome(v);
            screen.Open();
        }
        ui.SameLine();
        if (ui.Button("Got it")) CloseWelcome(v);
    }

    void CloseWelcome(WelcomeView v)
    {
        welcome.Close();
        changes.Enqueue(() => mod.WelcomeSeen(v.PlayerKey));
    }

    // Shown at once; the tick thread's next view confirms it.
    void Post(OptionsView shown, Action change)
    {
        view = shown;
        changes.Enqueue(change);
    }

    static Color Hex(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
}

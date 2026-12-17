using System.Collections.Concurrent;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// What the page shows, built on the tick thread and only read by the render thread. A switch whose mod gave core no
// way to read it has On = null. ReadOnly is the line a joined player sees instead of controls (OptionsAccess).
sealed record OptionsView(Intensity Intensity, bool Lines, bool WhatsNew, IReadOnlyList<PageView> Pages, string Saved, string? ReadOnly);
sealed record PageView(string ModId, string Title, IReadOnlyList<(string Name, bool? On)> Switches);
// PlayerKey is null in a joined game: closing the window there tells the host, which marks the sender.
sealed record WelcomeView(string? PlayerKey, IReadOnlyList<(string ModId, string Text)> Steps);
sealed record WhatsNewView(string? PlayerKey);

// Who may change the settings from the page. Core's settings are [Synced]: the game that runs the world owns them, and a
// joined player's page shows the host's values read-only.
static class OptionsAccess
{
    public static string? ReadOnlyNote(bool hostsTheWorld) => hostsTheWorld ? null : "The host sets these.";
}

// Core's settings page in Kiln's menu (MenuPage calls DrawPage), the welcome window and the What's new window. Draws on
// the render thread; a change goes back to the tick thread through the queue, which is where settings are changed and
// saved. The class keeps its name from when it was a floating Options window.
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
    readonly UiScreen welcome;
    readonly UiScreen whatsNew;
    volatile OptionsView? view;
    volatile WelcomeView? welcomeView;
    volatile WhatsNewView? whatsNewView;

    public OptionsWindow(LivingLegendsMod mod, ConcurrentQueue<Action> changes)
    {
        this.mod = mod;
        this.changes = changes;
        var theme = Ui.Themes.Define("legends", Look);
        welcome = Ui.Screen("Welcome to Living Legends", DrawWelcome, new UiScreenOptions
        {
            Theme = theme,
            TitleBar = true,
            CloseButton = false,
            CloseOnEscape = false,
            Width = 560,
            Height = 520,
        });
        whatsNew = Ui.Screen("What's new in Living Legends", DrawWhatsNew, new UiScreenOptions
        {
            Theme = theme,
            TitleBar = true,
            CloseButton = false,
            CloseOnEscape = false,
            Width = 520,
            Height = 420,
        });
    }

    public void Show(OptionsView v) => view = v;

    // The page stays "open" for two seconds after its last frame, so the view is kept fresh while it shows.
    public bool IsOpen => MenuPage.ShownWithin(2000);

    public void OpenWelcome(WelcomeView v)
    {
        welcomeView = v;
        welcome.Open();
    }

    public void OpenWhatsNew(WhatsNewView v)
    {
        whatsNewView = v;
        whatsNew.Open();
    }

    // Its first frame asks the tick thread for a fresh view: the core stops rebuilding it while the page is closed.
    public void DrawPage(UiDraw ui, bool firstShown)
    {
        if (firstShown) changes.Enqueue(mod.RefreshOptions);
        var v = view;
        if (v is null)
        {
            ui.TextDisabled("Loading...");
            return;
        }

        ui.Spacing();
        ui.Separator("Living Legends");
        if (v.ReadOnly is { } note)
        {
            DrawReadOnly(ui, v, note);
            DrawFooter(ui);
            return;
        }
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
        ui.Spacing();

        var news = v.WhatsNew;
        if (ui.Checkbox("Show What's new after core updates", ref news)) Post(v with { WhatsNew = news }, () => mod.SetWhatsNew(news));
        ui.TextDisabled("Once per player, after Living Legends updates.");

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

        DrawFooter(ui);
        ui.TextDisabled(v.Saved);
    }

    // A joined player: the host's values as text, no controls.
    static void DrawReadOnly(UiDraw ui, OptionsView v, string note)
    {
        ui.TextDisabled(note);
        ui.Spacing();
        ui.Text($"Intensity: {v.Intensity}");
        ui.Text($"Villager lines: {OnOff(v.Lines)}");
        ui.Text($"Show What's new after core updates: {OnOff(v.WhatsNew)}");
        foreach (var page in v.Pages)
        {
            ui.Spacing();
            ui.Separator(page.Title);
            if (page.Switches.Count == 0) ui.TextDisabled("No switches.");
            foreach (var (name, on) in page.Switches)
                ui.Text(on is { } now ? $"{name}: {OnOff(now)}" : $"{name}: set in {page.Title}'s own settings.");
        }
    }

    static string OnOff(bool on) => on ? "on" : "off";

    void DrawFooter(UiDraw ui)
    {
        ui.Spacing();
        ui.Separator();
        if (ui.Button("Show the welcome again")) changes.Enqueue(mod.ShowWelcomeToLocalPlayer);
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
            MenuPage.OpenOrExplain();
        }
        ui.SameLine();
        if (ui.Button("Got it")) CloseWelcome(v);
    }

    void CloseWelcome(WelcomeView v)
    {
        welcome.Close();
        changes.Enqueue(() => mod.WelcomeSeen(v.PlayerKey));
    }

    void DrawWhatsNew(UiDraw ui)
    {
        if (whatsNewView is not { } v) return;
        ui.Spacing();
        ui.TextWrapped($"Living Legends {WhatsNewNotes.Version}");
        ui.Spacing();
        foreach (var line in WhatsNewNotes.Lines) ui.TextWrapped(line);
        ui.Spacing();
        ui.Separator();
        if (ui.Button("Got it"))
        {
            whatsNew.Close();
            changes.Enqueue(() => mod.WhatsNewSeen(v.PlayerKey));
        }
    }

    // Shown at once; the tick thread's next view confirms it.
    void Post(OptionsView shown, Action change)
    {
        view = shown;
        changes.Enqueue(change);
    }

    static Color Hex(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
}

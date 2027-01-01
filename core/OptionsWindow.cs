using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// What the page shows, built on the tick thread and only read by the render thread. Intensity is the shared step, never
// Off. ReadOnly is the line a joined player sees instead of controls (OptionsAccess). Items is "Items: N from M mods",
// the host's count in a joined game.
sealed record OptionsView(Intensity Intensity, bool Lines, bool PlayerLines, bool WhatsNew, IReadOnlyList<PageView> Pages, string Saved,
    string? ReadOnly, string Items);
sealed record PageView(string ModId, string Title, IReadOnlyList<SettingView> Settings);
// One add-on setting as text ("on", "harsh", "2.5", "latte, mocha", "Linked"). Text is null when its mod gave core no way to read
// it or the read failed; Writable is false when the mod changes it only in its own settings. Group is its heading, or null.
// Name is the key, in ids and changes; Label is the name the page shows.
sealed record SettingView(string Name, string Label, string Kind, string? Text, bool Writable, IReadOnlyList<string> States, double Min,
    double Max, double Step, string? Group);
// PlayerKey is null in a joined game: closing the window there tells the host, which marks the sender. Each step names
// the settings of its own mod it shows.
sealed record WelcomeView(string? PlayerKey, IReadOnlyList<(string ModId, string Text, IReadOnlyList<string> Settings)> Steps);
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

    // Off is no step since 1.0.4: each mod turns off with its own switch.
    static readonly string[] Steps = [nameof(Intensity.Gentle), nameof(Intensity.Normal), nameof(Intensity.Harsh)];

    // Kiln's text field holds about this much UTF-8; a coffee list is far shorter.
    const int ListBytes = 1024;

    readonly ConcurrentQueue<Action> changes;
    readonly LivingLegendsMod mod;
    readonly UiScreen welcome;
    readonly UiScreen whatsNew;
    volatile OptionsView? view;
    volatile WelcomeView? welcomeView;
    volatile WhatsNewView? whatsNewView;
    volatile bool welcomeOpen;
    // What the player is typing in each text list ("<mod>:<name>"), kept between frames until it is sent. Render thread only.
    readonly Dictionary<string, string> typing = [];
    // What each mod block's search box holds, by mod id. Render thread only.
    readonly Dictionary<string, string> searching = [];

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

    // The page stays "open" for two seconds after its last frame, so the view is kept fresh while it shows. The welcome
    // draws the same settings, so it keeps the view fresh too.
    public bool IsOpen => welcomeOpen || MenuPage.ShownWithin(2000);

    public void OpenWelcome(WelcomeView v)
    {
        welcomeView = v;
        welcomeOpen = true;
        changes.Enqueue(mod.RefreshOptions);
        welcome.Open();
    }

    // The world ended under an open welcome. It isn't marked seen: the player never closed it.
    public void WorldEnded()
    {
        welcomeOpen = false;
        welcome.Close();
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

        DrawSharedIntensity(ui, v);
        ui.TextDisabled("Mods set to Linked follow this. Each mod decides what Gentle, Normal and Harsh mean for it.");
        if (ui.Button("Link every mod")) changes.Enqueue(mod.LinkEveryMod);
        ui.Spacing();

        var lines = v.Lines;
        if (ui.Checkbox("Villager lines", ref lines)) Post(v with { Lines = lines }, () => mod.SetLines(lines));
        ui.TextDisabled("Greetings, chatter and goodbyes from the chapters, in the villager's own bubble.");
        ui.Spacing();

        var picked = v.PlayerLines;
        if (ui.Checkbox("Greetings and goodbyes picked for each player", ref picked))
            Post(v with { PlayerLines = picked }, () => mod.SetPlayerLines(picked));
        ui.TextDisabled("A villager whose lines follow your own story greets you by yours, even with others near. Needs Kiln on every PC.");
        ui.Spacing();

        var news = v.WhatsNew;
        if (ui.Checkbox("Show What's new after core updates", ref news)) Post(v with { WhatsNew = news }, () => mod.SetWhatsNew(news));
        ui.TextDisabled("Once per player, after Living Legends updates.");
        ui.Spacing();
        ui.Text(v.Items);
        ui.TextDisabled("Items the Living mods added. legends items lists them.");

        foreach (var page in v.Pages) DrawModBlock(ui, v, page);

        DrawFooter(ui);
        ui.TextDisabled(v.Saved);
    }

    // Kiln's search box is experimental (KILNX033), as its menu sections are (MenuPage). The call is in a lambda marked
    // so, C#'s own opt-in for that code alone. True and the new term on a frame the term changes.
    static readonly Func<UiDraw, string, string, (bool Changed, string Term)> SearchBox = [Experimental("KILNX033")] (UiDraw ui, string id, string term) =>
        (ui.SearchField(id, ref term, "Search settings"), term);

    // A mod's intensity first, then its settings with no group, then a closed heading per group. A block with a group,
    // or with 10 or more settings, has a search box: while it holds text, only the settings whose readable names or keys
    // hold it show, with their groups open.
    void DrawModBlock(UiDraw ui, OptionsView v, PageView page)
    {
        ui.Spacing();
        ui.Separator(page.Title);
        if (page.Settings.Count == 0)
        {
            ui.TextDisabled("No settings.");
            return;
        }
        var term = "";
        if (page.Settings.Count >= 10 || page.Settings.Any(s => s.Group is not null))
        {
            var (changed, typed) = SearchBox(ui, $"##search:{page.ModId}", searching.GetValueOrDefault(page.ModId, ""));
            if (changed) searching[page.ModId] = typed;
            term = typed;
        }
        var shown = page.Settings.Where(s => SettingsRegistry.Matches(s.Name, s.Label, term)).ToList();
        if (shown.Count == 0)
        {
            ui.TextDisabled("No setting matches.");
            return;
        }
        foreach (var setting in shown.Where(s => s.Group is null)) DrawSetting(ui, v, page, setting);
        var found = term.Trim().Length > 0;
        foreach (var group in shown.Select(s => s.Group).OfType<string>().Distinct())
        {
            // A heading of its own while a search shows, so it opens for the search and is closed again after.
            if (!ui.CollapsingHeader(found ? $"{group}##{page.ModId}:found" : $"{group}##{page.ModId}", found)) continue;
            foreach (var setting in shown.Where(s => s.Group == group)) DrawSetting(ui, v, page, setting);
        }
    }

    // The page's and the welcome's dropdown for the shared step.
    void DrawSharedIntensity(UiDraw ui, OptionsView v)
    {
        var step = Math.Max(0, Array.IndexOf(Steps, v.Intensity.ToString()));
        if (!ui.Combo("Shared intensity", ref step, Steps)) return;
        var picked = Steps[step];
        Post(v with { Intensity = Enum.Parse<Intensity>(picked) }, () => mod.SetSharedIntensity(picked));
    }

    // A mod's own intensity as the page shows it: "Linked (Normal)", with the shared step in brackets, or its own step.
    static string IntensityText(string choice, Intensity shared) =>
        choice == nameof(IntensityChoice.Linked) ? $"{choice} ({shared})" : choice;

    // A switch as a tick box, a choice or a mod's own intensity as a dropdown, a number as - and + buttons around its
    // value, a text list as one text box of names separated by commas. A joined player gets the host's values as text.
    // Every change goes to the tick thread, which checks it (SetSetting).
    void DrawSetting(UiDraw ui, OptionsView v, PageView page, SettingView setting)
    {
        if (setting.Text is not { } text)
        {
            ui.TextDisabled($"{setting.Label}: set in {page.Title}'s own settings.");
            return;
        }
        if (v.ReadOnly is not null || !setting.Writable)
        {
            var shown = setting.Kind == "intensity" ? IntensityText(text, v.Intensity) : text;
            ui.Text($"{setting.Label}: {(shown.Length == 0 ? "(none)" : shown)}");
            return;
        }
        var id = $"{page.ModId}:{setting.Name}";
        switch (setting.Kind)
        {
            case "switch":
                var on = text == "on";
                if (ui.Checkbox($"{setting.Label}##{id}", ref on)) PostSetting(v, page, setting, on ? "on" : "off");
                break;
            case "choice":
                var picked = Math.Max(0, setting.States.ToList().IndexOf(text));
                if (ui.Combo($"{setting.Label}##{id}", ref picked, setting.States)) PostSetting(v, page, setting, setting.States[picked]);
                break;
            case "intensity":
                var choices = setting.States.Select(s => IntensityText(s, v.Intensity)).ToList();
                var chosen = Math.Max(0, setting.States.ToList().IndexOf(text));
                if (ui.Combo($"{setting.Label}##{id}", ref chosen, choices)) PostSetting(v, page, setting, setting.States[chosen]);
                break;
            case "number":
                DrawNumber(ui, v, page, setting, id, text);
                break;
            case "textlist":
                DrawTextList(ui, v, page, setting, id, text);
                break;
        }
    }

    void DrawNumber(UiDraw ui, OptionsView v, PageView page, SettingView setting, string id, string text)
    {
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var now))
        {
            ui.Text($"{setting.Label}: {text}");
            return;
        }
        var go = 0;
        if (ui.SmallButton($"-##{id}")) go = -1;
        ui.SameLine();
        ui.Text(text);
        ui.SameLine();
        if (ui.SmallButton($"+##{id}")) go = 1;
        ui.SameLine();
        ui.Text(setting.Label);
        if (go == 0) return;
        // Counted in whole steps from the bottom, so 0.1 steps don't drift into 0.30000000000000004.
        var next = Math.Round(setting.Min + (Math.Round((now - setting.Min) / setting.Step) + go) * setting.Step, 10);
        if (next >= setting.Min && next <= setting.Max) PostSetting(v, page, setting, next.ToString(CultureInfo.InvariantCulture));
    }

    // Sent on Enter or when the box loses focus; while the player types, the box keeps their text, not the mod's.
    void DrawTextList(UiDraw ui, OptionsView v, PageView page, SettingView setting, string id, string text)
    {
        var buffer = typing.TryGetValue(id, out var typed) ? typed : text;
        var entered = ui.TextField($"{setting.Label}##{id}", ref buffer, ListBytes, UiTextFieldFlags.EnterReturns);
        var state = ui.LastItemState;
        if (entered || state == UiItemState.DeactivatedAfterEdit)
        {
            typing.Remove(id);
            if (buffer != text) PostSetting(v, page, setting, buffer);
        }
        else if (state is UiItemState.Active or UiItemState.Edited) typing[id] = buffer;
        else typing.Remove(id);
        ui.TextDisabled("Names separated by commas: letters, digits, spaces, - _ and '. Enter to save.");
    }

    // Shown at once; a refusal comes back as the old value with the tick thread's next view.
    void PostSetting(OptionsView v, PageView page, SettingView setting, string text)
    {
        var shown = v with
        {
            Pages = v.Pages.Select(p => p.ModId != page.ModId ? p : p with
            {
                Settings = p.Settings.Select(s => s.Name != setting.Name ? s : s with { Text = text }).ToList(),
            }).ToList(),
        };
        var target = $"{page.ModId}:{setting.Name}";
        Post(shown, () => mod.SetSetting(target, text));
    }

    // A joined player: the host's values as text, no controls.
    void DrawReadOnly(UiDraw ui, OptionsView v, string note)
    {
        ui.TextDisabled(note);
        ui.Spacing();
        ui.Text($"Shared intensity: {v.Intensity}");
        ui.TextDisabled("Mods set to Linked follow this. The host has the Link every mod button.");
        ui.Text($"Villager lines: {OnOff(v.Lines)}");
        ui.Text($"Greetings and goodbyes picked for each player: {OnOff(v.PlayerLines)}");
        ui.Text($"Show What's new after core updates: {OnOff(v.WhatsNew)}");
        ui.Text(v.Items);
        foreach (var page in v.Pages) DrawModBlock(ui, v, page);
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
            foreach (var (modId, text, settings) in v.Steps)
            {
                ui.TextWrapped(text);
                DrawStepSettings(ui, modId, settings);
            }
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

    // The same controls and the same view as the page, so a change here shows there at once. Core's own step shows the
    // shared intensity only; each mod's own is on the page.
    void DrawStepSettings(UiDraw ui, string modId, IReadOnlyList<string> names)
    {
        if (names.Count == 0 || view is not { } v) return;
        if (modId == LivingLegendsMod.Id)
        {
            if (!names.Contains("intensity")) return;
            if (v.ReadOnly is null) DrawSharedIntensity(ui, v);
            else ui.Text($"Shared intensity: {v.Intensity}");
            ui.Spacing();
            return;
        }
        if (v.Pages.FirstOrDefault(p => p.ModId == modId) is not { } page) return;
        foreach (var name in names)
            if (page.Settings.FirstOrDefault(s => s.Name == name) is { } setting) DrawSetting(ui, v, page, setting);
        ui.Spacing();
    }

    void CloseWelcome(WelcomeView v)
    {
        welcomeOpen = false;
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

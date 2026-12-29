using Kiln;

namespace LivingLegends;

enum F8Action
{
    OpenPage,
    ClosePage,
}

// Core's page in Kiln's own menu (Insert, under Mods on the rail), drawn by OptionsWindow: the only place the settings
// show. F8, Living Legends in the pause menu and the button Kiln makes from that entry on the Mods list all open it,
// and F8 closes it again. Kiln's menu sections are experimental (KILNX033); the owner opted in for this file, and
// OptionsWindow's search box uses the same opt-in.
static class MenuPage
{
    public const string Title = "Living Legends";
    public const string SectionId = "main";
    public const string NotInMenu = "The Living Legends page is not in Kiln's menu; kiln.log says why.";

    // Kiln removes the section when the mod unloads; the handle is kept so it is added once per game.
    static IDisposable? handle;
    // When the page last drew (Environment.TickCount64). Kiln draws it every frame while it shows.
    static long drawnAt = long.MinValue / 2;
    // F8 runs on the game's main thread and the page draws on the render thread; the next frame does the closing.
    static volatile bool closeAsked;

    // A refusal never throws: Kiln says why on the handle, and core loads on with the commands.
    public static void Add(OptionsWindow window, Logger log)
    {
        if (handle is not null) return;
#pragma warning disable KILNX033
        var added = Ui.AddMenuSection(LivingLegendsMod.Id, new UiMenuSection
        {
            Id = SectionId,
            Title = Title,
            Panel = true,
            Draw = (ui, page) =>
            {
                Volatile.Write(ref drawnAt, Environment.TickCount64);
                // An F8 from before the menu last closed is stale.
                if (page.FirstShown) closeAsked = false;
                if (closeAsked)
                {
                    closeAsked = false;
                    page.Close();
                    return;
                }
                window.DrawPage(ui, page.FirstShown);
            },
        });
        if (!added.Added)
        {
            log.Warn($"menu page refused: {added.RefusedReason}");
            return;
        }
        handle = added;
#pragma warning restore KILNX033
        log.Info($"menu page ready (Insert, {Title})");
    }

    public static bool ShownWithin(long milliseconds) => Environment.TickCount64 - Volatile.Read(ref drawnAt) < milliseconds;

    // A quarter second covers a slow frame or two.
    static bool Showing => ShownWithin(250);

    public static F8Action F8Does(bool pageShowing) => pageShowing ? F8Action.ClosePage : F8Action.OpenPage;

    public static void OnF8()
    {
        if (F8Does(Showing) == F8Action.ClosePage) closeAsked = true;
        else OpenOrExplain();
    }

    // False when the page was never added (refused, or no game window here).
    public static bool Open() =>
#pragma warning disable KILNX033
        handle is not null && Ui.OpenMenuSection(LivingLegendsMod.Id, SectionId);
#pragma warning restore KILNX033

    // The pause-menu entry, F8 and the welcome's Open Options button.
    public static void OpenOrExplain()
    {
        if (!Open()) Hud.Toast(NotInMenu, ToastKind.Warning, 6);
    }
}

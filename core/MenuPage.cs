using Kiln;

namespace LivingLegends;

// Core's page in Kiln's own menu (Insert, under Mods on the rail): the same settings the F8 window shows, drawn by that
// window. 1.0.1 is the proof build, so F8 stays beside the page; once the page has been seen in a game, F8 opens it
// instead (spec rule 4, 1.0.2). Kiln's menu sections are experimental (KILNX033); the owner opted in for this file only.
static class MenuPage
{
    public const string Title = "Living Legends";
    public const string SectionId = "main";

    // Kiln removes the section when the mod unloads; the handle is kept so it is added once per game.
    static IDisposable? handle;

    // A refusal never throws: Kiln says why on the handle, and core loads on with F8 and the commands.
    public static void Add(OptionsWindow window, Logger log)
    {
        if (handle is not null) return;
#pragma warning disable KILNX033
        var added = Ui.AddMenuSection(LivingLegendsMod.Id, new UiMenuSection
        {
            Id = SectionId,
            Title = Title,
            Panel = true,
            Draw = (ui, page) => window.DrawPage(ui, page.FirstShown),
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

    // False when the page was never added (refused, or no game window here).
    public static bool Open() =>
#pragma warning disable KILNX033
        handle is not null && Ui.OpenMenuSection(LivingLegendsMod.Id, SectionId);
#pragma warning restore KILNX033
}

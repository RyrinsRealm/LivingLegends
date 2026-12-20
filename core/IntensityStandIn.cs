using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Host to a joined player's game: the stand-in mod is on the host's page with this intensity, or gone (On false).
sealed class StandInMessage
{
    public bool On { get; set; }
    public string Choice { get; set; } = nameof(IntensityChoice.Normal);
}

// The stand-in mod core's own intensity steps use until Living Lethargy moves to Linked (spec core-1.0.4 rule 9): a block
// called intensity-test with one Intensity setting, kept in memory, on the page only while `legends test intensity on`
// has it there. A joined player's page gets a copy from the host, shown read-only like every other setting there.
public sealed partial class LivingLegendsMod
{
    const string StandIn = "intensity-test";

    volatile bool standInOn;
    // The copy a joined game got from its host, as opposed to one this game's own world made.
    volatile bool standInMirrored;
    volatile IntensityChoice standInChoice = IntensityChoice.Normal;
    readonly Dictionary<EntityId, ulong> standInOwed = new();

    [Command("legends test intensity", Description = "Test: adds the stand-in mod intensity-test, with its own Intensity kept in memory, or takes it away: legends test intensity on|off", Permission = CommandPermission.Admin)]
    string TestIntensity(CommandContext c, [Greedy] string text = "")
    {
        if (!Started) return Idle;
        switch (text.Trim().ToLowerInvariant())
        {
            case "on":
                AddStandIn(IntensityChoice.Normal, mirrored: false);
                Log.Info($"intensity: stand-in {StandIn} added");
                TellPlayersAboutStandIn();
                return $"{StandIn} is on the page, at {Links.Describe(StandIn)}.";
            case "off":
                if (!standInOn) return $"{StandIn} isn't on the page.";
                RemoveStandIn();
                Log.Info($"intensity: stand-in {StandIn} removed");
                TellPlayersAboutStandIn();
                return $"{StandIn} is gone from the page.";
            default:
                return "legends test intensity on|off";
        }
    }

    // Starts on its own Normal, as a real mod does in a world that never picked a step.
    void AddStandIn(IntensityChoice choice, bool mirrored)
    {
        standInChoice = choice;
        standInMirrored = mirrored;
        Legends.Settings.Register(StandIn, StandIn, [Setting.Intensity(() => standInChoice, picked =>
        {
            // A joined game's page is read-only, so a copy's write never comes; the host's choice arrives by message.
            if (standInMirrored) return;
            standInChoice = picked;
            TellPlayersAboutStandIn();
        })]);
        standInOn = true;
        ShowOptions(SavedNote());
    }

    void RemoveStandIn()
    {
        standInOn = standInMirrored = false;
        Legends.Settings.Remove(StandIn);
        ShowOptions(SavedNote());
    }

    // A host's copy doesn't follow its player into their own world.
    void DropMirroredStandIn()
    {
        if (standInOn && standInMirrored) RemoveStandIn();
    }

    StandInMessage StandInNow() => new() { On = standInOn, Choice = standInChoice.ToString() };

    void TellPlayersAboutStandIn()
    {
        if (welcomeChannel is null) return;
        List<Player> players;
        try { players = Players.All.Where(p => p.InGame && p.Entity != Client.LocalPlayer).ToList(); }
        catch (KilnUnavailableException) { return; }
        foreach (var p in players) SendTo(p.Entity, StandInNow(), "intensity");
    }

    bool SendStandIn(EntityId player) => SendTo(player, StandInNow(), "intensity");

    // A joined game, main thread.
    void OnStandInMessage(StandInMessage message, NetContext context)
    {
        if (started) return;
        if (!message.On)
        {
            if (standInOn) RemoveStandIn();
            return;
        }
        AddStandIn(IntensityLinks.ParseChoice(message.Choice) ?? IntensityChoice.Normal, mirrored: true);
    }
}

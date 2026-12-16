using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Host to a joined player's game: open the welcome window.
sealed class OpenWelcomeMessage;

// A joined player's game to the host: the player closed the welcome. It names nobody: the host marks the sender.
sealed class WelcomeSeenMessage;

// The welcome for players who join a world. The host decides on join (WelcomeBook.OnJoin) and tells that player's game,
// which opens the same window the host gets. Closing it there sends "seen", and the host marks the sender's character.
public sealed partial class LivingLegendsMod
{
    const string WelcomeChannelName = "living-legends.welcome";

    NetChannel? welcomeChannel;
    // Players who joined unseen, until their game's end of the channel is ready (or a minute has passed).
    readonly Dictionary<EntityId, ulong> welcomeOwed = new();

    // Both sides open the channel in OnLoad: a joined game's core never starts a world of its own.
    void OpenWelcomeChannel()
    {
        try
        {
            if (!Network.Available) return;
            welcomeChannel = Network.Channel(WelcomeChannelName)
                .RegisterJson<OpenWelcomeMessage>(OnOpenWelcome, NetDirection.ToClient)
                .RegisterJson<WelcomeSeenMessage>(OnWelcomeSeenMessage, NetDirection.ToServer);
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"no welcome channel: {ex.Message}; joined players get no welcome window");
        }
    }

    [Subscribe]
    void OnPlayerJoined(PlayerJoinedEvent e)
    {
        if (!Ready || e.Player.Entity == Client.LocalPlayer) return;
        if (Legends.Welcome.OnJoin(Legends.PlayerKey(e.Player.Entity))) welcomeOwed[e.Player.Entity] = Step + 60 * StepsPerSecond;
    }

    // Each second on the tick thread: a joined game takes messages once its handshake is done, a moment after the join.
    void SendOwedWelcomes()
    {
        foreach (var (player, until) in welcomeOwed.ToList())
        {
            if (Network.PeerOf(player) is { } peer && peer.HasChannel(WelcomeChannelName))
            {
                welcomeOwed.Remove(player);
                if (SendWelcome(player)) Log.Info($"welcome: {NameOf(player)} joined unseen, window sent");
            }
            else if (Step > until)
            {
                welcomeOwed.Remove(player);
                Log.Info($"welcome: {NameOf(player)} joined unseen, but their game has no Living Legends channel; no window");
            }
        }
    }

    bool SendWelcome(EntityId player)
    {
        try
        {
            if (welcomeChannel?.SendTo(player, new OpenWelcomeMessage()) == true) return true;
            Log.Warn($"welcome: not sent to {NameOf(player)} (their game has no Living Legends channel)");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"welcome: not sent to {NameOf(player)}: {ex.Message}");
        }
        return false;
    }

    // A joined game, main thread.
    void OnOpenWelcome(OpenWelcomeMessage message, NetContext context) => options?.OpenWelcome(WelcomeFor(null));

    // The host, tick thread. Only the sender is marked, whatever a message could say.
    void OnWelcomeSeenMessage(WelcomeSeenMessage message, NetContext context)
    {
        if (!Ready || context.Player == EntityId.None) return;
        var (ok, why) = Legends.Welcome.MarkSeen(Legends.PlayerKey(context.Player));
        if (ok) Log.Info($"welcome: seen by {NameOf(context.Player)}");
        else Log.Warn($"welcome: seen by {NameOf(context.Player)}, but not marked: {why}");
    }

    // A joined game: closing the welcome tells the host.
    void SendWelcomeSeen()
    {
        try
        {
            if (welcomeChannel?.SendToServer(new WelcomeSeenMessage()) != true)
                Log.Warn("welcome: closed, but the host could not be told (no Living Legends channel there)");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException)
        {
            Log.Warn($"welcome: closed, but the host could not be told: {ex.Message}");
        }
    }

    static string NameOf(EntityId player)
    {
        try { return Players.Find(player)?.Name ?? $"player {player}"; }
        catch (KilnUnavailableException) { return $"player {player}"; }
    }
}

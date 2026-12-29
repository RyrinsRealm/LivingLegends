using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Host to a joined player's game: open the welcome window.
sealed class OpenWelcomeMessage;

// A joined player's game to the host: the player closed the welcome. It names nobody: the host marks the sender.
sealed class WelcomeSeenMessage;

// Host to a joined player's game: open What's new.
sealed class OpenWhatsNewMessage;

// A joined player's game to the host: the player closed What's new. As with the welcome, the host marks the sender.
sealed class WhatsNewSeenMessage;

// The welcome and What's new for players who join a world. The host decides on join (WelcomeBook.OnJoin, then
// WhatsNewBook.ShouldShow) and tells that player's game, which opens the same window the host gets. Closing it there
// sends "seen", and the host marks the sender's character.
public sealed partial class LivingLegendsMod
{
    const string WelcomeChannelName = "living-legends.welcome";

    NetChannel? welcomeChannel;
    // Players who joined unseen, until their game's end of the channel is ready (or a minute has passed).
    readonly Dictionary<EntityId, ulong> welcomeOwed = new();
    readonly Dictionary<EntityId, ulong> whatsNewOwed = new();

    // Both sides open the channel in OnLoad: a joined game's core never starts a world of its own.
    void OpenWelcomeChannel()
    {
        try
        {
            if (!Network.Available) return;
            welcomeChannel = Network.Channel(WelcomeChannelName)
                .RegisterJson<OpenWelcomeMessage>(OnOpenWelcome, NetDirection.ToClient)
                .RegisterJson<WelcomeSeenMessage>(OnWelcomeSeenMessage, NetDirection.ToServer)
                .RegisterJson<OpenWhatsNewMessage>(OnOpenWhatsNew, NetDirection.ToClient)
                .RegisterJson<WhatsNewSeenMessage>(OnWhatsNewSeenMessage, NetDirection.ToServer)
                .RegisterJson<StandInMessage>(OnStandInMessage, NetDirection.ToClient)
                .RegisterJson<GroupsTestMessage>(OnGroupsTestMessage, NetDirection.ToClient)
                .RegisterJson<ItemsMessage>(OnItemsMessage, NetDirection.ToClient);
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"no welcome channel: {ex.Message}; joined players get no welcome window");
        }
    }

    [Subscribe]
    void OnPlayerJoined(PlayerJoinedEvent e)
    {
        if (!Ready) return;
        CopyStory(e.Player);
        if (e.Player.Entity == Client.LocalPlayer) return;
        var key = Legends.PlayerKey(e.Player.Entity);
        var until = Step + 60 * StepsPerSecond;
        if (Legends.Welcome.OnJoin(key)) welcomeOwed[e.Player.Entity] = until;
        else if (Legends.WhatsNew.ShouldShow(key, Version, config.Value.WhatsNew)) whatsNewOwed[e.Player.Entity] = until;
        if (standInOn) standInOwed[e.Player.Entity] = until;
        if (groupsTestOn) groupsTestOwed[e.Player.Entity] = until;
        itemsOwed[e.Player.Entity] = until;
    }

    // Each second on the tick thread: a joined game takes messages once its handshake is done, a moment after the join.
    void SendOwedWelcomes()
    {
        SendOwed(welcomeOwed, "welcome", SendWelcome, p => $"welcome: {NameOf(p)} joined unseen, window sent");
        SendOwed(whatsNewOwed, "whatsnew", SendWhatsNew, p => $"whatsnew: {NameOf(p)} joined, {Version} is new to them, window sent");
        SendOwed(standInOwed, "intensity", SendStandIn, p => $"intensity: stand-in {StandIn} sent to {NameOf(p)}");
        SendOwed(groupsTestOwed, "groups", SendGroupsTest, p => $"groups: stand-in {GroupsTest} sent to {NameOf(p)}");
        SendOwed(itemsOwed, "items", SendItemsTo, p => $"items: {Legends.Items.Summary} sent to {NameOf(p)}");
    }

    void SendOwed(Dictionary<EntityId, ulong> owed, string what, Func<EntityId, bool> send, Func<EntityId, string> sentLine)
    {
        foreach (var (player, until) in owed.ToList())
        {
            if (Network.PeerOf(player) is { } peer && peer.HasChannel(WelcomeChannelName))
            {
                owed.Remove(player);
                if (send(player)) Log.Info(sentLine(player));
            }
            else if (Step > until)
            {
                owed.Remove(player);
                Log.Info($"{what}: {NameOf(player)} joined, but their game has no Living Legends channel; no window");
            }
        }
    }

    bool SendWelcome(EntityId player) => SendTo(player, new OpenWelcomeMessage(), "welcome");

    bool SendWhatsNew(EntityId player) => SendTo(player, new OpenWhatsNewMessage(), "whatsnew");

    bool SendTo<T>(EntityId player, T message, string what) where T : class
    {
        try
        {
            if (welcomeChannel?.SendTo(player, message) == true) return true;
            Log.Warn($"{what}: not sent to {NameOf(player)} (their game has no Living Legends channel)");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"{what}: not sent to {NameOf(player)}: {ex.Message}");
        }
        return false;
    }

    // A joined game, main thread.
    void OnOpenWelcome(OpenWelcomeMessage message, NetContext context) => options?.OpenWelcome(WelcomeFor(null));

    void OnOpenWhatsNew(OpenWhatsNewMessage message, NetContext context) => options?.OpenWhatsNew(new WhatsNewView(null));

    // The host, tick thread. Only the sender is marked, whatever a message could say.
    void OnWelcomeSeenMessage(WelcomeSeenMessage message, NetContext context)
    {
        if (!Ready || context.Player == EntityId.None) return;
        var key = Legends.PlayerKey(context.Player);
        // Nothing to write, and no log line: a game can send this as often as it likes, and nothing limits it.
        if (Legends.Welcome.HasSeen(key) && !Legends.WhatsNew.ShouldShow(key, Version, true)) return;
        var (ok, why) = Legends.Welcome.MarkSeen(key);
        if (ok) Log.Info($"welcome: seen by {NameOf(context.Player)}");
        else Log.Warn($"welcome: seen by {NameOf(context.Player)}, but not marked: {why}");
        // The welcome covers this version's news.
        Legends.WhatsNew.MarkSeen(key, Version);
    }

    void OnWhatsNewSeenMessage(WhatsNewSeenMessage message, NetContext context)
    {
        if (!Ready || context.Player == EntityId.None) return;
        var key = Legends.PlayerKey(context.Player);
        if (!Legends.WhatsNew.ShouldShow(key, Version, true)) return;
        var (ok, why) = Legends.WhatsNew.MarkSeen(key, Version);
        if (ok) Log.Info($"whatsnew: seen by {NameOf(context.Player)} ({Version})");
        else Log.Warn($"whatsnew: seen by {NameOf(context.Player)}, but not marked: {why}");
    }

    // A joined game: closing the window tells the host.
    void SendWelcomeSeen() => TellHost(new WelcomeSeenMessage(), "welcome");

    void SendWhatsNewSeen() => TellHost(new WhatsNewSeenMessage(), "whatsnew");

    void TellHost<T>(T message, string what) where T : class
    {
        try
        {
            if (welcomeChannel?.SendToServer(message) != true)
                Log.Warn($"{what}: closed, but the host could not be told (no Living Legends channel there)");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException)
        {
            Log.Warn($"{what}: closed, but the host could not be told: {ex.Message}");
        }
    }

    static string NameOf(EntityId player)
    {
        try { return Players.Find(player)?.Name ?? $"player {player}"; }
        catch (KilnUnavailableException) { return $"player {player}"; }
    }
}

using Kiln;

namespace LivingLegends;

// Sidekick commands and events (the system is core/Sidekicks.cs). The talk menu is the player's way; these commands
// do the same for whoever runs them, as a fallback and for tests (docs/TEST-SIDEKICKS.md). Replies go to the console
// or chat that ran the command: nothing a player needs in play goes to chat.
public sealed partial class LivingLegendsMod
{
    internal string CompanionPlayerKey(Player player) => sidekicks.PlayerKey(player);

    internal void UnlockSidekick(string key) => sidekicks.Unlock(key);

    internal string? SidekickOf(EntityId player) => Ready && Players.Available && Players.Find(player) is { InGame: true } p ? sidekicks.Of(p) : null;

    [Subscribe]
    void OnSurvivorBed(SurvivorAssignmentChangedEvent e)
    {
        if (Ready) sidekicks.BedChanged(e);
    }

    // A hit on or by a player with a following Sidekick: he fights beside them. Observe only, so subscribing holds no hit.
    [Subscribe]
    void OnDamaged(EntityDamagedEvent e)
    {
        if (Ready) sidekicks.Damaged(e);
    }

    // The player who ran the command (a player in chat, or the host's own console); never the first player found.
    static Player? Caller(CommandContext c) =>
        c.Source.Player != EntityId.None && Players.Available && Players.Find(c.Source.Player) is { InGame: true } p ? p : null;

    const string NotAPlayer = "Run this as a player in the world (chat, or the Kiln console of the game that hosts it).";

    static string? KeyFrom(string text, out string error)
    {
        var key = text.Trim();
        error = "";
        if (key.Length == 0) { error = "Name a villager key (legends villagers lists them)."; return null; }
        if (!VillagerKeys.Names.ContainsKey(key)) { error = $"Unknown villager key '{key}'. Try legends villagers."; return null; }
        return key;
    }

    [Command("legends sidekicks", Description = "Sidekicks: who follows whom, who is unlocked, who has the role")]
    string SidekickStatus(CommandContext c) => !Ready ? Idle : sidekicks.Status();

    [Command("legends sidekick come", Description = "Your Sidekick: this villager comes with you: legends sidekick come [key] (default: the nearest Sidekick within 12 m)")]
    string SidekickCome(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        string key;
        if (text.Trim().Length > 0)
        {
            if (KeyFrom(text, out var error) is not { } k) return error;
            key = k;
        }
        else
        {
            if (PosOf(p) is not { } at) return "Kiln has no position for you yet.";
            var near = Villagers.List()
                .Where(v => v.Position is { } vp && vp.DistanceTo(at) <= TalkRange && VillagerKeys.KeyOf(v.NpcId) is { } vk && sidekicks.HasRole(vk))
                .OrderBy(v => v.Position!.Value.DistanceTo(at)).FirstOrDefault();
            if (near is null) return "No Sidekick within 12 m. Name one: legends sidekick come <key>.";
            key = VillagerKeys.KeyOf(near.NpcId)!;
        }
        // Logged as the talk menu's "Come with me." is (#53).
        return sidekicks.Logged(p, key, sidekicks.Come(p, key));
    }

    [Command("legends sidekick wait", Description = "Your Sidekick waits where they stand")]
    string SidekickWait(CommandContext c) =>
        !Ready ? Idle : Caller(c) is { } p ? sidekicks.Logged(p, sidekicks.Of(p), sidekicks.Wait(p)) : NotAPlayer;

    [Command("legends sidekick home", Description = "Your Sidekick goes home and gets their bed back")]
    // Who it is about is read before GoHome ends the record (arguments run left to right).
    string SidekickHome(CommandContext c) =>
        !Ready ? Idle : Caller(c) is { } p ? sidekicks.Logged(p, sidekicks.Of(p), sidekicks.GoHome(p)) : NotAPlayer;

    [Command("legends sidekick unlock", Description = "Unlock a villager as a Sidekick in this world, as a quest does: legends sidekick unlock <key>", Permission = CommandPermission.Admin)]
    string SidekickUnlock(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (KeyFrom(text, out var error) is not { } key) return error;
        sidekicks.Unlock(key);
        return sidekicks.HasRole(key)
            ? $"{VillagerKeys.NameOf(key)} is unlocked as a Sidekick."
            : $"{VillagerKeys.NameOf(key)} is unlocked, but no chapter gives them \"role\": \"sidekick\". For a test: legends test sidekick {key}.";
    }

    [Command("legends sidekick release", Description = "End any player's Sidekick and send them home, or drop a stuck trip home: legends sidekick release <key>", Permission = CommandPermission.Admin)]
    string SidekickRelease(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        return KeyFrom(text, out var error) is { } key ? sidekicks.Release(key) : error;
    }

    [Command("legends test escort", Description = "Test: your following Sidekick fights beside you now as in a fight, for some seconds: legends test escort [seconds] (default 60)", Permission = CommandPermission.Admin)]
    string TestEscort(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        var seconds = 60;
        if (text.Trim().Length > 0 && (!int.TryParse(text.Trim(), out seconds) || seconds < 1 || seconds > 3600)) return "legends test escort [seconds, 1 to 3600]";
        return sidekicks.ForceEscort(p, seconds);
    }

    [Command("legends test song", Description = "Test: your Sidekick's next role buff now, when the chapter gives them more than one", Permission = CommandPermission.Admin)]
    string TestSong(CommandContext c) =>
        !Ready ? Idle : Caller(c) is { } p ? sidekicks.NextSong(p) : NotAPlayer;

    [Command("legends test biomeline", Description = "Test: your following Sidekick says a biome line now (a new biome's, else an idle one), whatever the rates", Permission = CommandPermission.Admin)]
    string TestBiomeLine(CommandContext c) =>
        !Ready ? Idle : Caller(c) is { } p ? sidekicks.ForceBiomeLine(p) : NotAPlayer;

    [Command("legends test placeline", Description = "Test: your following Sidekick says a line for the named place he stands in now, whatever the rates", Permission = CommandPermission.Admin)]
    string TestPlaceLine(CommandContext c) =>
        !Ready ? Idle : Caller(c) is { } p ? sidekicks.ForcePlaceLine(p) : NotAPlayer;

    [Command("legends place", Description = "The game's named place where you stand, and its kind, as Sidekicks' place lines name it (\"places\": { \"<kind>\": [...] })")]
    string PlaceHere(CommandContext c)
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        if (PosOf(p) is not { } at) return "Kiln has no position for you yet.";
        try { return Places.At(at) is { } here ? $"{here.DisplayName}: {Sidekicks.KindOf(here)}" : "in no named place"; }
        catch (KilnUnavailableException ex) { return $"No place map: {ex.Message}"; }
    }

    [Command("legends test sidekick", Description = "Test: give a villager the Sidekick role for this session and unlock them: legends test sidekick <key>", Permission = CommandPermission.Admin)]
    string TestSidekick(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        return KeyFrom(text, out var error) is { } key ? sidekicks.TestRole(key) : error;
    }
}

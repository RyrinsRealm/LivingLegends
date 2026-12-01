using Kiln;

namespace LivingLegends;

// Vanguard commands and events (the system is core/Vanguards.cs). The talk menu is the player's way; these commands do the
// same for whoever runs them, as a fallback and for tests (docs/TEST-VANGUARDS.md).
public sealed partial class LivingLegendsMod
{
    // The fighting Vanguards' and Sidekicks' combat bodies: staged before the game starts, on a throwaway instance of the mod.
    public override void OnBoot(BootContext boot) => Fighters.DefineBodies(boot, Log);

    internal void UnlockVanguard(string key) => vanguards.Unlock(key);

    internal string? VanguardAt(WorldPosition at) => Ready ? vanguards.VanguardAt(at) : null;

    // Out with a player as a Sidekick, or posted as a Vanguard: no station job, and not one of the base's speakers.
    internal bool OnDuty(uint npcId) => sidekicks.IsOut(npcId) || vanguards.IsPosted(npcId);

    // One villager is a Sidekick or a Vanguard, never both at once.
    internal bool IsSidekick(string key) => sidekicks.IsSidekick(key);
    internal bool IsVanguard(string key) => vanguards.IsVanguard(key);

    bool watchingBaseChanges;

    void WatchBaseChanges()
    {
        if (watchingBaseChanges || !Capabilities.Is("stations.events")) return;
        // Kiln also refuses it when kiln.stations itself cannot send the event here. A throw in OnLoad would stop the
        // whole mod, so the posts are only sorted out at the next load and the capability event tries again.
        try { Events.On<BasesChangedEvent>(OnBasesChanged); }
        catch (KilnUnavailableException ex)
        {
            Log.Warn($"vanguard: base changes are not watched ({ex.Message}); a merged or split base is sorted out at the next load");
            return;
        }
        watchingBaseChanges = true;
    }

    [Subscribe]
    void OnCapabilityChanged(CapabilityChangedEvent e)
    {
        if (e.Name == "stations.events" && e.Current.State == CapabilityState.Available)
        {
            WatchBaseChanges();
            if (Ready) { vanguards.RefreshPosts(); vanguards.RefreshBases(); }
        }
        if (Ready && e.Name == Fighters.CombatCapability) CombatCapabilityChanged(e.Previous, e.Current);
    }

    // Villager combat going on or off is logged as it happens, with Kiln's reason (#52): the fight warnings come once per
    // reason, so a fight after a change would otherwise say nothing. Pending (the session not decided yet) is not logged.
    void CombatCapabilityChanged(Capability was, Capability now)
    {
        if (now.State == was.State && now.Reason == was.Reason && now.ReasonText == was.ReasonText) return;
        if (now.IsAvailable)
        {
            if (!was.IsAvailable) Log.Info("villager combat is available on this Kiln now: Sidekicks and Vanguards fight");
            vanguards.ChaptersChanged();
            // Sidekicks refused for it are asked again at the next hit.
            sidekicks.ChaptersChanged();
        }
        else if (now.State == CapabilityState.Unavailable)
            Log.Warn($"villager combat is off on this Kiln: {Fighters.WhyOff(now)}; Sidekicks and Vanguards don't fight");
    }

    void OnBasesChanged(BasesChangedEvent e)
    {
        if (!Ready) return;
        vanguards.RefreshPosts();
        vanguards.RefreshBases();
    }

    [Subscribe]
    void OnBaseEntered(BaseEnteredEvent e)
    {
        if (Ready) vanguards.Entered(e);
    }

    [Subscribe]
    void OnBaseLeft(BaseLeftEvent e)
    {
        if (Ready) vanguards.Left(e);
    }

    [Subscribe]
    void OnVillagerCombat(VillagerCombatChangedEvent e)
    {
        if (!Ready) return;
        vanguards.CombatChanged(e);
        sidekicks.CombatChanged(e);
    }

    // The end of a talk with a Vanguard whose watch order it refused, or with a Sidekick whose escort or stand it refused.
    [Subscribe]
    void OnVillagerState(VillagerStateEvent e)
    {
        if (!Ready) return;
        vanguards.StateChanged(e);
        sidekicks.StateChanged(e);
    }

    [Command("legends vanguards", Description = "Vanguards: who guards which base, who is unlocked, who has the role")]
    string VanguardStatus(CommandContext c) => !Ready ? Idle : vanguards.Status();

    [Command("legends vanguard post", Description = "This villager guards the base they stand in: legends vanguard post [key] (default: the nearest Vanguard within 12 m)")]
    string VanguardPost(CommandContext c, [Greedy] string text = "")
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
                .Where(v => v.Position is { } vp && vp.DistanceTo(at) <= TalkRange && VillagerKeys.KeyOf(v.NpcId) is { } vk && vanguards.HasRole(vk))
                .OrderBy(v => v.Position!.Value.DistanceTo(at)).FirstOrDefault();
            if (near is null) return "No Vanguard within 12 m. Name one: legends vanguard post <key>.";
            key = VillagerKeys.KeyOf(near.NpcId)!;
        }
        return vanguards.Post(p, key);
    }

    [Command("legends vanguard standdown", Description = "A Vanguard stands down: legends vanguard standdown [key] (default: the Vanguard of the base you stand in)")]
    string VanguardStandDown(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (text.Trim().Length > 0) return KeyFrom(text, out var error) is { } key ? vanguards.StandDown(key) : error;
        if (Caller(c) is not { } p) return NotAPlayer;
        return vanguards.PostHere(p) is { } here ? vanguards.StandDown(here.Villager, here.NpcId) : "You are not in a base with a Vanguard. Name one: legends vanguard standdown <key>.";
    }

    [Command("legends vanguard unlock", Description = "Unlock a villager as a Vanguard in this world, as a quest does: legends vanguard unlock <key>", Permission = CommandPermission.Admin)]
    string VanguardUnlock(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (KeyFrom(text, out var error) is not { } key) return error;
        vanguards.Unlock(key);
        return vanguards.HasRole(key)
            ? $"{VillagerKeys.NameOf(key)} is unlocked as a Vanguard."
            : $"{VillagerKeys.NameOf(key)} is unlocked, but no chapter gives them \"role\": \"vanguard\". For a test: legends test vanguard {key}.";
    }

    [Command("legends test vanguard", Description = "Test: give a villager the Vanguard role for this session and unlock them: legends test vanguard <key>", Permission = CommandPermission.Admin)]
    string TestVanguard(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        return KeyFrom(text, out var error) is { } key ? vanguards.TestRole(key) : error;
    }

    [Command("legends test tale", Description = "Test: the Vanguard of the base you stand in tells you a tale now (no time away, cooldown or chance)", Permission = CommandPermission.Admin)]
    string TestTale(CommandContext c)
    {
        if (!Ready) return Idle;
        return Caller(c) is { } p ? vanguards.ForceTale(p) : NotAPlayer;
    }

    [Command("legends biome", Description = "The game's biome where you stand, as tales name it (\"tales\": { \"<biome>\": [...] })")]
    string Biome(CommandContext c)
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        if (PosOf(p) is not { } at) return "Kiln has no position for you yet.";
        try { return BiomeAt(at) ?? "off the biome map"; }
        catch (KilnUnavailableException ex) { return $"No biome map: {ex.Message}"; }
    }

    // The game's biome at a place as chapters name it (lower case: "grassland", "deepforest", ...), or null off the map.
    // Vanguards' tales and Sidekicks' biome lines are keyed by it. Throws KilnUnavailableException without the biome map.
    internal static string? BiomeAt(WorldPosition at) => Biomes.At(at)?.ToString().ToLowerInvariant();
}

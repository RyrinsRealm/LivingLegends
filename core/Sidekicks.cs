using Kiln;

namespace LivingLegends;

// Sidekicks, stage 1 (issue #19). A villager whose legends entry has "role": "sidekick" and who is unlocked in this
// world (flag "sidekick.<key>") walks with a player, waits where they say, or goes home. The player tells them through
// the villager's own talk menu (quests/sidekicks.json: topics shown by the predicates below) or a command.
//
// - One Sidekick per player, kept in the world's data (LegendState.Sidekicks) under the player's key, so it works with
//   several players and comes back after a reload or a reconnect. Commands act for the player who gave them.
// - Bed keeping (#6): Follow, Stay and Teleport all move the villager's home, and the game drops a bed more than 50 m
//   from home. Home and bed are saved when the villager leaves home and given back when they go home.
// - When the player leaves the world, the Sidekick goes home (bed back, base working) and stays theirs: a following
//   one comes back to them when they return.
//
// Role buffs (#4), biome lines (#11) and fighting (#1) are not here. The role and state parts (who is whose, home and
// bed keeping) do not depend on following, so Vanguards can reuse them.
internal sealed class Sidekicks
{
    public const string Role = "sidekick";
    const double FollowDistance = 4, CatchUp = 40;
    // A bed is found again by where it stood: its entity id changes at every load.
    const double BedMatch = 0.3;
    const ulong Second = 60;
    // How long a player may be gone before their Sidekick goes home: a reconnect, or a hosted world that starts a few
    // seconds before its player arrives, should not send them off.
    const ulong OwnerGrace = 60 * Second;
    // Time for the line over their head before they vanish home, and for the game to take the new home before the bed.
    const ulong LineTime = 3 * Second, HomeSettle = 3 * Second;
    // At most this often, a Follow that ended (the player reconnected, another mod sent them somewhere) starts again.
    const ulong FollowRetry = 10 * Second;

    readonly LivingLegendsMod core;
    LegendState State => core.State;
    Logger Log => core.ModLog;

    // Villagers given the role for this session by `legends test sidekick` (a test needs one before any chapter has).
    readonly HashSet<string> testRoles = new();
    // The bed entity seen when each villager left home, this session only (entity ids change at every load).
    readonly Dictionary<string, EntityId> bedThisSession = new();
    // Since when each Sidekick's player has been out of the world (villager key -> step).
    readonly Dictionary<string, ulong> ownerGone = new();
    readonly Dictionary<string, ulong> followAgainAt = new();
    readonly List<HomeTrip> trips = [];

    // A villager on the way home: a line first, then the teleport home, then the bed.
    sealed class HomeTrip
    {
        public string Key = "";
        public uint NpcId;
        public Spot? Home, Bed;
        public ulong Due;
        public bool Moved;
    }

    public Sidekicks(LivingLegendsMod core) => this.core = core;

    public static string FlagOf(string key) => $"sidekick.{key}";

    // The player's key in the world's data: their character on this world (the quest engine's holder, the same in the
    // talk menu's conditions), so it survives reconnects and reloads.
    public static string PlayerKey(Player p) => QuestHolder.Of(p).Key;

    static string Name(string key) => VillagerKeys.NameOf(key);

    public bool HasRole(string key) =>
        testRoles.Contains(key)
        || core.Chapters.Villagers.TryGetValue(key, out var l) && string.Equals(l.Role, Role, StringComparison.OrdinalIgnoreCase);

    public bool Unlocked(string key) => State.Flags.Contains(FlagOf(key));

    (string Player, SidekickRecord Rec)? OwnerOf(string key)
    {
        foreach (var (who, rec) in State.Sidekicks)
            if (rec.Villager == key) return (who, rec);
        return null;
    }

    // Out with a player (following or waiting): no station job for them, since a job's GoTo ends Follow.
    public bool IsOut(string key) => OwnerOf(key) is { } o && o.Rec.Mode != SidekickMode.Home;

    public string? Of(Player p) => State.Sidekicks.TryGetValue(PlayerKey(p), out var r) ? r.Villager : null;

    // ---- The talk menu: quests/sidekicks.json shows each topic while its predicate holds and calls its action.

    public void Register()
    {
        foreach (var key in VillagerKeys.Names.Keys)
        {
            var k = key;
            Quests.RegisterAction($"legends.unlock_sidekick.{k}", _ => { Unlock(k); return Task.CompletedTask; });
            Quests.RegisterPredicate($"legends.sidekick.come.{k}", c => CanCome(c.Holder.Key, k));
            Quests.RegisterPredicate($"legends.sidekick.wait.{k}", c => CanWait(c.Holder.Key, k));
            Quests.RegisterPredicate($"legends.sidekick.home.{k}", c => CanGoHome(c.Holder.Key, k));
            Quests.RegisterAction($"legends.sidekick.come.{k}", c => FromMenu(c, k, p => Come(p, k)));
            Quests.RegisterAction($"legends.sidekick.wait.{k}", c => FromMenu(c, k, Wait));
            Quests.RegisterAction($"legends.sidekick.home.{k}", c => FromMenu(c, k, GoHome));
        }
    }

    bool CanCome(string who, string key)
    {
        if (!core.Ready || !HasRole(key) || !Unlocked(key)) return false;
        return OwnerOf(key) is not { } o || o.Player == who && o.Rec.Mode != SidekickMode.Follow;
    }

    bool CanWait(string who, string key) =>
        core.Ready && State.Sidekicks.TryGetValue(who, out var r) && r.Villager == key && r.Mode == SidekickMode.Follow;

    bool CanGoHome(string who, string key) =>
        core.Ready && State.Sidekicks.TryGetValue(who, out var r) && r.Villager == key;

    // The menu picked the topic, so the engine checked its condition again; the result goes to the log, since a menu
    // reply has already been shown.
    Task FromMenu(QuestActionContext c, string key, Func<Player, string> run)
    {
        if (c.Player is not { } p) { Log.Warn($"sidekick: {Name(key)}: a topic was picked with no player in game"); return Task.CompletedTask; }
        Log.Info($"sidekick: {p.Name} to {Name(key)}: {run(p)}");
        return Task.CompletedTask;
    }

    // ---- Unlock

    public void Unlock(string key)
    {
        if (!State.Flags.Add(FlagOf(key))) return;
        Log.Info($"sidekick: {Name(key)} unlocked in this world{(HasRole(key) ? "" : " (no chapter gives them the sidekick role yet)")}");
    }

    public string TestRole(string key)
    {
        testRoles.Add(key);
        Unlock(key);
        return $"{Name(key)} is a Sidekick for this session and unlocked. Talk to them: \"Come with me.\" (or legends sidekick come {key}).";
    }

    // ---- Commands for one player

    public string Come(Player p, string key)
    {
        if (!core.Ready) return "Living Legends is idle; kiln.log says why.";
        if (!HasRole(key)) return $"{Name(key)} is not a Sidekick: no chapter gives them \"role\": \"sidekick\".";
        if (!Unlocked(key)) return $"{Name(key)} is not unlocked as a Sidekick in this world yet.";
        var who = PlayerKey(p);
        if (OwnerOf(key) is { } o && o.Player != who) return $"{Name(key)} is already {o.Rec.PlayerName}'s Sidekick.";
        if (FindVillager(key, 0, p) is not { } v) return $"{Name(key)} is not in this world.";

        // One Sidekick per player: a new one sends the old one home.
        if (State.Sidekicks.TryGetValue(who, out var old) && old.Villager != key)
        {
            State.Sidekicks.Remove(who);
            StartTrip(old, LineTime);
            Log.Info($"sidekick: {Name(old.Villager)} goes home: {p.Name} took {Name(key)} along");
        }
        trips.RemoveAll(t => t.Key == key);
        var fresh = !State.Sidekicks.TryGetValue(who, out var rec);
        if (fresh || rec!.Mode == SidekickMode.Home)
        {
            // Leaving home now (or again after the player was away, when home and bed were given back).
            rec ??= new SidekickRecord { Villager = key };
            rec.NpcId = v.NpcId;
            SaveHome(rec, v);
            State.Sidekicks[who] = rec;
        }
        rec.PlayerName = p.Name ?? "";
        // Follow ends a hold by itself; the Release says so where a Wait ends.
        if (rec.Mode == SidekickMode.Wait) v.Release();
        try { v.Follow(p.Entity, FollowDistance, CatchUp); }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            if (fresh) State.Sidekicks.Remove(who);
            // Still waiting: back on his spot.
            else if (rec.Mode == SidekickMode.Wait && rec.WaitAt is { } spot) Hold(v, spot.ToPosition());
            return $"Follow refused: {ex.Message}";
        }
        rec.Mode = SidekickMode.Follow;
        rec.WaitAt = null;
        rec.Resume = false;
        ownerGone.Remove(key);
        followAgainAt[key] = core.Step + FollowRetry;
        core.ClaimVillager(v.Entity);
        Ack(v, key, l => l.Follow, p);
        return $"{Name(key)} comes with you.";
    }

    public string Wait(Player p)
    {
        if (!State.Sidekicks.TryGetValue(PlayerKey(p), out var rec) || rec.Mode != SidekickMode.Follow)
            return "No Sidekick is following you.";
        if (FindVillager(rec.Villager, rec.NpcId, p) is not { } v) return $"{Name(rec.Villager)} is not in this world.";
        if (v.Position is not { } here) return $"Kiln has no position for {Name(rec.Villager)} yet.";
        // A hold keeps him at the spot with his routine off (no roaming, no bed, awake) and leaves home and bed alone.
        if (Hold(v, here) is { } refused) return refused;
        rec.Mode = SidekickMode.Wait;
        rec.WaitAt = Spot.Of(here);
        Ack(v, rec.Villager, l => l.Wait, p);
        return $"{Name(rec.Villager)} waits here.";
    }

    public string GoHome(Player p)
    {
        var who = PlayerKey(p);
        if (!State.Sidekicks.TryGetValue(who, out var rec)) return "You have no Sidekick.";
        State.Sidekicks.Remove(who);
        var v = FindVillager(rec.Villager, rec.NpcId, p);
        if (v is not null)
        {
            try { if (v.IsFollowing) v.StopFollowing(); }
            catch (KilnUnavailableException) { }
            Ack(v, rec.Villager, l => l.Home, p);
        }
        // Already home while the player was away: no move, the bed check still runs.
        StartTrip(rec, rec.Mode == SidekickMode.Home ? 0 : LineTime, move: rec.Mode != SidekickMode.Home);
        return $"{Name(rec.Villager)} goes home.";
    }

    // An admin's way out: ends any player's Sidekick and sends them home.
    public string Release(string key)
    {
        if (OwnerOf(key) is not { } o) return $"{Name(key)} is nobody's Sidekick.";
        State.Sidekicks.Remove(o.Player);
        StartTrip(o.Rec, 0, move: o.Rec.Mode != SidekickMode.Home);
        return $"{Name(key)} is no longer {o.Rec.PlayerName}'s Sidekick and goes home.";
    }

    public string Status()
    {
        var rows = State.Sidekicks.Select(kv =>
            $"{Name(kv.Value.Villager)}: {kv.Value.Mode switch { SidekickMode.Follow => "follows", SidekickMode.Wait => "waits for", _ => "is home, waiting for" }} "
            + $"{kv.Value.PlayerName}{(kv.Value.Resume ? " (comes back to them)" : "")}; home {kv.Value.Home?.ToString() ?? "unknown"}, bed {kv.Value.Bed?.ToString() ?? "none"}").ToList();
        var unlocked = State.Flags.Where(f => f.StartsWith("sidekick.", StringComparison.Ordinal)).Select(f => f[9..]).ToList();
        var roles = VillagerKeys.Names.Keys.Where(HasRole).ToList();
        return (rows.Count == 0 ? "No Sidekicks out." : string.Join("\n", rows))
               + $"\nunlocked: {(unlocked.Count == 0 ? "none" : string.Join(", ", unlocked.Select(Name)))}"
               + $"\nsidekick role: {(roles.Count == 0 ? "none" : string.Join(", ", roles.Select(Name)))}";
    }

    // ---- Home and bed

    void SaveHome(SidekickRecord rec, Villager v)
    {
        SurvivorInfo? s = null;
        try { s = Survivors.Of(v.Entity); }
        catch (KilnUnavailableException) { }
        var home = s?.Home ?? v.Position;
        rec.Home = home is { } h ? Spot.Of(h) : null;
        rec.Bed = null;
        bedThisSession.Remove(rec.Villager);
        if (s is { } info && info.Bed != EntityId.None && World.TryGetPosition(info.Bed, out var at))
        {
            rec.Bed = Spot.Of(at);
            bedThisSession[rec.Villager] = info.Bed;
        }
        Log.Info($"sidekick: {Name(rec.Villager)} leaves home {rec.Home?.ToString() ?? "(unknown)"}, bed {rec.Bed?.ToString() ?? "none"}");
    }

    void StartTrip(SidekickRecord rec, ulong delay, bool move = true)
    {
        trips.RemoveAll(t => t.Key == rec.Villager);
        trips.Add(new HomeTrip { Key = rec.Villager, NpcId = rec.NpcId, Home = rec.Home, Bed = rec.Bed, Due = core.Step + delay, Moved = !move });
    }

    void Trips()
    {
        foreach (var t in trips.ToList())
        {
            if (core.Step < t.Due) continue;
            if (t.Moved) { trips.Remove(t); RestoreBed(t); continue; }
            t.Moved = true;
            t.Due = core.Step + HomeSettle;
            // Home is where they lived, inside the bed's range; without it, next to the bed.
            var to = t.Home?.ToPosition() ?? (t.Bed is { } b ? new WorldPosition(b.X + 1.5, b.Y, b.Z + 1.5) : (WorldPosition?)null);
            if (to is null) { Log.Warn($"sidekick: {Name(t.Key)} has no saved home or bed; they stay where they are"); continue; }
            if (FindVillager(t.Key, t.NpcId, null) is not { } v) { Log.Warn($"sidekick: {Name(t.Key)} is not in this world; not sent home"); trips.Remove(t); continue; }
            try
            {
                if (v.IsFollowing) v.StopFollowing();
                v.Teleport(to.Value);
                Log.Info($"sidekick: {Name(t.Key)} is home at {to.Value}");
            }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
            {
                Log.Warn($"sidekick: {Name(t.Key)}: Teleport home refused: {ex.Message}");
                trips.Remove(t);
            }
        }
    }

    // Back home: give the old bed back if the game dropped it. Never another villager's bed, and never a new one: a
    // bed they have now (the game's or the player's pick while they were away) stays.
    void RestoreBed(HomeTrip t)
    {
        if (t.Bed is not { } saved) { Log.Info($"sidekick: {Name(t.Key)} had no bed when they left"); return; }
        var id = new SurvivorId(t.NpcId);
        try
        {
            if (Survivors.Find(id) is not { } s) return;
            if (s.Bed != EntityId.None) { Log.Info($"sidekick: {Name(t.Key)} still has a bed"); return; }
            if (FindBed(t.Key, saved.ToPosition(), id, out var why) is not { } bed)
            {
                Log.Warn($"sidekick: {Name(t.Key)}'s bed at {saved} {why}; they stay homeless in their base");
                return;
            }
            _ = GiveBed(id, bed, t.Key);
        }
        catch (KilnUnavailableException ex) { Log.Warn($"sidekick: beds unavailable ({ex.Message}); {Name(t.Key)}'s bed not checked"); }
    }

    EntityId? FindBed(string key, WorldPosition at, SurvivorId id, out string why)
    {
        var candidates = new List<EntityId>();
        if (bedThisSession.TryGetValue(key, out var known) && World.TryGetPosition(known, out var kp) && kp.DistanceTo(at) <= BedMatch)
            candidates.Add(known);
        try
        {
            var near = Queries.EntitiesInSphere(at, BedMatch, max: 16);
            if (near.Ok) candidates.AddRange(near.Entities);
        }
        catch (KilnUnavailableException) { }
        foreach (var e in candidates.Distinct())
        {
            SurvivorId? occupant;
            try { occupant = Survivors.BedOccupant(e); }
            catch (ArgumentException) { continue; }   // not a bed: something else stands there
            if (occupant is null || occupant == id) { why = ""; return e; }
            why = $"now belongs to {(VillagerKeys.KeyOf(occupant.Value.Value) is { } k ? Name(k) : "another survivor")}";
            return null;
        }
        why = "is gone (destroyed or moved)";
        return null;
    }

    async Task GiveBed(SurvivorId id, EntityId bed, string key)
    {
        try
        {
            // The server's own repair: the bed was this villager's, is free, and Follow is what lost it.
            var r = await Survivors.AssignBed(id, bed, SurvivorAssignmentOptions.Trusted);
            if (r.Ok) Log.Info($"sidekick: {Name(key)} has their bed back ({r.Completion})");
            else Log.Warn($"sidekick: {Name(key)}'s bed not given back: {r.Reason}");
        }
        catch (Exception ex) when (ex is ArgumentException or KilnUnavailableException)
        {
            Log.Warn($"sidekick: {Name(key)}'s bed not given back: {ex.Message}");
        }
    }

    public void BedChanged(SurvivorAssignmentChangedEvent e)
    {
        var rec = State.Sidekicks.Values.FirstOrDefault(r => r.NpcId == e.Survivor.Value);
        if (rec is null && !trips.Any(t => t.NpcId == e.Survivor.Value)) return;
        var key = VillagerKeys.KeyOf(e.Survivor.Value) ?? $"0x{e.Survivor.Value:x8}";
        var lost = e.NewBed == EntityId.None && rec is { Mode: not SidekickMode.Home };
        Log.Info($"sidekick: {Name(key)}: bed {e.OldBed} -> {e.NewBed} by {(e.ByKiln ? "Kiln" : "the game")}{(lost ? "; it comes back when they go home" : "")}");
    }

    // ---- Every second

    public void Tick()
    {
        if (trips.Count > 0) Trips();
        if (State.Sidekicks.Count == 0 || core.Step % (2 * Second) != 0) return;
        List<Villager> all;
        try { all = Villagers.List().ToList(); }
        catch (KilnUnavailableException) { return; }
        var online = new Dictionary<string, Player>();
        foreach (var p in Players.All) online[PlayerKey(p)] = p;

        foreach (var (who, rec) in State.Sidekicks.ToList())
        {
            if (trips.Any(t => t.Key == rec.Villager)) continue;
            // Not in the world now: a hosted world gets its villagers when its player arrives.
            if (Pick(all, rec.Villager, rec.NpcId, null) is not { } v) continue;
            if (online.TryGetValue(who, out var p))
            {
                ownerGone.Remove(rec.Villager);
                if (rec.Mode == SidekickMode.Home && rec.Resume)
                {
                    // Once: if Come refuses (the chapter or the unlock went), they stay home, still theirs.
                    rec.Resume = false;
                    Log.Info($"sidekick: {Name(rec.Villager)} comes back to {p.Name}: {Come(p, rec.Villager)}");
                    continue;
                }
                // A Follow ends when the player's entity goes (a reconnect, a reload) or another command moves them.
                if (rec.Mode == SidekickMode.Follow && !v.IsFollowing && core.Step >= followAgainAt.GetValueOrDefault(rec.Villager))
                {
                    followAgainAt[rec.Villager] = core.Step + FollowRetry;
                    try
                    {
                        v.Follow(p.Entity, FollowDistance, CatchUp);
                        core.ClaimVillager(v.Entity);
                        Log.Info($"sidekick: {Name(rec.Villager)} follows {p.Name} again");
                    }
                    catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
                    {
                        Log.Warn($"sidekick: {Name(rec.Villager)}: Follow refused: {ex.Message}");
                    }
                }
                continue;
            }
            if (rec.Mode == SidekickMode.Home) continue;
            if (!ownerGone.TryGetValue(rec.Villager, out var since)) { ownerGone[rec.Villager] = core.Step; continue; }
            if (core.Step - since < OwnerGrace) continue;
            // Their player left: home, with the bed, so the base keeps working; still theirs.
            ownerGone.Remove(rec.Villager);
            rec.Resume = rec.Mode == SidekickMode.Follow;
            rec.Mode = SidekickMode.Home;
            StartTrip(rec, 0);
            Log.Info($"sidekick: {rec.PlayerName} left the world; {Name(rec.Villager)} goes home{(rec.Resume ? " and comes back to them when they return" : "")}");
        }
    }

    // ---- Helpers

    // Holds him at a spot until Release; null when it worked, else why not.
    string? Hold(Villager v, WorldPosition spot)
    {
        try { v.HoldAt(spot, Timeout.InfiniteTimeSpan); return null; }
        catch (Exception ex) when (ex is KilnUnavailableException or ArgumentOutOfRangeException)
        {
            Log.Warn($"sidekick: {Name(VillagerKeys.KeyOf(v.NpcId) ?? "?")}: HoldAt refused: {ex.Message}");
            return $"Wait refused: {ex.Message}";
        }
    }

    // A Sidekick taking or leaving the role says so in the game's bubble, when the chapter has lines for it.
    void Ack(Villager v, string key, Func<SidekickLines, List<string>> pick, Player p)
    {
        if (!core.Chapters.Villagers.TryGetValue(key, out var l) || l.Sidekick is not { } sk) return;
        var pool = pick(sk);
        if (pool.Count == 0) return;
        core.Say(v, LivingLegendsMod.Fill(pool[Random.Shared.Next(pool.Count)], p), p);
    }

    Villager? FindVillager(string key, uint npcId, Player? near)
    {
        try { return Pick(Villagers.List(), key, npcId, near); }
        catch (KilnUnavailableException) { return null; }
    }

    // The world has one entity per NpcId; a crafter's base copies are other NpcIds with the same key.
    static Villager? Pick(IEnumerable<Villager> all, string key, uint npcId, Player? near)
    {
        var matches = all.Where(v => v.Position is not null && (npcId != 0 ? v.NpcId == npcId : VillagerKeys.KeyOf(v.NpcId) == key)).ToList();
        if (near is null || matches.Count < 2 || LivingLegendsMod.PosOf(near) is not { } at) return matches.FirstOrDefault();
        return matches.OrderBy(v => v.Position!.Value.DistanceTo(at)).First();
    }
}

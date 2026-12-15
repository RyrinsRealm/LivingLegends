using Kiln;

namespace LivingLegends;

// Sidekicks, stage 1 (issue #19). A villager whose legends entry has "role": "sidekick" and who is unlocked in this
// world (flag "sidekick.<key>") walks with a player, waits where they say, or goes home. The player tells them through
// the villager's own talk menu (quests/sidekicks.json: topics shown by the predicates below) or a command.
//
// - One Sidekick per player, kept in the world's data (LegendState.Sidekicks) under the player's key, so it works with
//   several players and comes back after a reload or a reconnect. Commands act for the player who gave them.
// - Home and bed (#6): since Kiln 0.2.0-dev.31.32 Follow and holds keep both. They are still saved when the villager
//   leaves home and checked when they come back; a change then is a Kiln regression, put back and logged as a warning.
// - When the player leaves the world, the Sidekick goes home (bed back, base working) and stays theirs: a following
//   one comes back to them when they return.
//
// Stage 2 (issue #32): a following Sidekick with a combat body fights beside his player (Sidekicks.Escort.cs), and his
// role's buff and biome lines come while he is with them (Sidekicks.Roles.cs). A villager posted as a Vanguard
// (core/Vanguards.cs) is not taken along.
internal sealed partial class Sidekicks
{
    public const string Role = "sidekick";
    const double FollowDistance = 4, CatchUp = 40;
    // Go home: within the game's leash for its villagers (the 50 m bed radius + 1 m) his routine walks him home once he
    // is let go. Farther out the game teleports him home itself, but only while a player is near him; a Sidekick sent
    // home from far away (another region, a command from across the map, his player gone) would stand out there until
    // someone came by. So beyond it he is teleported to the home saved when he left, which leaves that home as it was.
    const double FarFromHome = 51;
    // How far his home may read from the saved one before the check calls it moved (a Teleport lands on the ground).
    const double HomeMatch = 2;
    const ulong Second = 60;
    // How long a player may be gone before their Sidekick goes home: a reconnect, or a hosted world that starts a few
    // seconds before its player arrives, should not send them off.
    const ulong OwnerGrace = 60 * Second;
    // Time for the line over their head before they vanish home, and for the game's bed upkeep to run before the
    // home and bed check.
    const ulong LineTime = 3 * Second, HomeSettle = 3 * Second;
    // He stands this long for his line before the teleport home (the teleport ends it sooner).
    static readonly TimeSpan LinePause = TimeSpan.FromSeconds(10);
    // #49: the game's talk stays open after a Sidekick topic (Kiln's "close" plays the outro but does not end the talk
    // here), and a Follow start or a teleport while it is open drags the player's talk camera with him. Both wait for
    // the talk to end (his state leaves WaitingCloseToPlayer, which the game sets only for a player talking to him), at
    // most this long: past it they go ahead, so a state that never clears cannot keep him.
    const ulong TalkWait = 30 * Second;
    // #51: how long the bed give-back waits for a put-back home to read back on both sides, and how long after it the
    // home must still read so.
    const ulong HomeLandLimit = 5 * Second, HomeHoldCheck = 3 * Second;
    readonly LivingLegendsMod core;
    LegendState State => core.State;
    Logger Log => core.ModLog;

    // Villagers given the role for this session by `legends test sidekick` (a test needs one before any chapter has).
    readonly HashSet<string> testRoles = new();
    // Since when each Sidekick's player has been out of the world (villager key -> step).
    readonly Dictionary<string, ulong> ownerGone = new();
    // Players in game (entity -> player key and player), kept by Players.JoinedOrPresent and Players.Left.
    readonly Dictionary<EntityId, (string Key, Player Player)> present = new();
    // Players whose Sidekick follows or waits again, looked at once at the next pass: they just arrived, or he just
    // came into the world (Appeared).
    readonly Dictionary<string, Player> arrived = new();
    // "Come with me." given while a talk with him is open (#49), by NpcId: he sets out when it ends.
    readonly Dictionary<uint, ComeAfterTalk> comeAfterTalk = new();
    // Trips home whose teleport waits for a talk to end (#49), by NpcId: until when at the latest.
    readonly Dictionary<uint, ulong> teleportAfterTalk = new();
    bool hooked;

    sealed record ComeAfterTalk(Player Player, string Who, string Key, uint NpcId, EntityId Villager, ulong Until);
    List<HomeTrip> trips => State.HomeTrips;

    public Sidekicks(LivingLegendsMod core) => this.core = core;

    // A client's hosted world ended: what is kept here belongs to it (the next world has its own data and entity ids).
    public void Reset()
    {
        if (hooked)
        {
            Players.JoinedOrPresent -= Arrived;
            Players.Left -= Gone;
            Villagers.AppearedOrPresent -= Appeared;
            hooked = false;
        }
        testRoles.Clear();
        ownerGone.Clear();
        // Its players are gone with it; the next world's come through JoinedOrPresent again.
        present.Clear();
        arrived.Clear();
        comeAfterTalk.Clear();
        teleportAfterTalk.Clear();
        ResetEscorts();
        ResetRoles();
    }

    public static string FlagOf(string key) => $"sidekick.{key}";

    // The player's key in the world's data: their character on this world (the quest engine's holder, the same in the
    // talk menu's conditions), so it survives reconnects and reloads.
    internal static bool StableKey(string key) =>
        key.StartsWith("character:", StringComparison.Ordinal) || key.StartsWith("player:", StringComparison.Ordinal);

    public string PlayerKey(Player p)
    {
        if (present.TryGetValue(p.Entity, out var session) && session.Player.JoinedStep == p.JoinedStep && session.Key.Length > 0) return session.Key;
        var holder = QuestHolder.Of(p);
        if (!StableKey(holder.Key)) return "";
        State.AdoptAccount(holder);
        present[p.Entity] = (holder.Key, p);
        if (State.Sidekicks.TryGetValue(holder.Key, out var rec))
        {
            ownerGone.Remove(rec.Villager);
            arrived[holder.Key] = p;
        }
        return holder.Key;
    }

    string MenuKey(QuestHolder holder) =>
        present.TryGetValue(holder.Entity, out var session) && session.Key.Length > 0 && ((PlayerRef)session.Player).IsOnline
            ? session.Key : holder.Key;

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

    // Out with a player (following or waiting) or on the way home: no station job for them, since a job's GoTo ends a
    // Follow or a hold. By NpcId: a crafter's other base copies are free to work.
    public bool IsOut(uint npcId) =>
        State.Sidekicks.Values.Any(r => r.NpcId == npcId && r.Mode != SidekickMode.Home) || trips.Any(t => t.NpcId == npcId);

    public string? Of(Player p) => State.Sidekicks.TryGetValue(PlayerKey(p), out var r) ? r.Villager : null;

    // Some player's Sidekick (out or home while that player is away): then not a Vanguard.
    public bool IsSidekick(string key) => OwnerOf(key) is not null || trips.Any(t => t.Key == key);

    // ---- The talk menu: quests/sidekicks.json gives every Sidekick one shared dialogue. Each topic shows while its
    // predicate holds and calls the action of the same name; the context's NpcId says which villager it is about (in
    // the menu the topics are worked out ahead for each villager of the dialogue, and the pick checks again).

    public void Register()
    {
        // A chapter quest unlocks a Sidekick by name, maybe while the player talks to someone else: one action per key.
        foreach (var key in VillagerKeys.Names.Keys)
        {
            var k = key;
            Quests.RegisterAction($"legends.unlock_sidekick.{k}", _ => { Unlock(k); return Task.CompletedTask; });
        }
        Quests.RegisterPredicate("legends.sidekick.come", c => core.SidekicksOn && VillagerKeys.KeyOf(c.NpcId) is { } k && CanCome(MenuKey(c.Holder), k, c.NpcId));
        Quests.RegisterPredicate("legends.sidekick.wait", c => VillagerKeys.KeyOf(c.NpcId) is { } k && CanWait(MenuKey(c.Holder), k, c.NpcId));
        Quests.RegisterPredicate("legends.sidekick.home", c => VillagerKeys.KeyOf(c.NpcId) is { } k && CanGoHome(MenuKey(c.Holder), k, c.NpcId));
        Quests.RegisterAction("legends.sidekick.come", c => FromMenu(c, (p, k) => Come(p, k, c.NpcId)));
        Quests.RegisterAction("legends.sidekick.wait", c => FromMenu(c, (p, _) => Wait(p)));
        Quests.RegisterAction("legends.sidekick.home", c => FromMenu(c, (p, _) => GoHome(p)));
    }

    bool CanCome(string who, string key, uint npcId)
    {
        if (!core.Ready || !StableKey(who) || !HasRole(key) || !Unlocked(key) || core.IsVanguard(key)) return false;
        if (trips.Any(t => t.NpcId == npcId)) return false;
        return OwnerOf(key) is not { } o || o.Player == who && o.Rec.Mode != SidekickMode.Follow && Is(o.Rec, npcId);
    }

    bool CanWait(string who, string key, uint npcId) =>
        core.Ready && StableKey(who) && State.Sidekicks.TryGetValue(who, out var r) && r.Villager == key && Is(r, npcId) && r.Mode == SidekickMode.Follow;

    bool CanGoHome(string who, string key, uint npcId) =>
        core.Ready && StableKey(who) && State.Sidekicks.TryGetValue(who, out var r) && r.Villager == key && Is(r, npcId);

    // The very villager of the record: a crafter's base copies share his key, and only one of them is out.
    static bool Is(SidekickRecord r, uint npcId) => r.NpcId == 0 || r.NpcId == npcId;

    // The menu picked the topic, so the engine checked its condition again; the result goes to the log, since a menu
    // reply has already been shown.
    Task FromMenu(QuestActionContext c, Func<Player, string, string> run)
    {
        if (VillagerKeys.KeyOf(c.NpcId) is not { } key) { Log.Warn($"sidekick: a topic was picked at an unknown villager (NpcId 0x{c.NpcId:x8})"); return Task.CompletedTask; }
        if (c.Player is not { } p) { Log.Warn($"sidekick: {Name(key)}: a topic was picked with no player in game"); return Task.CompletedTask; }
        Log.Info($"sidekick: {p.Name} to {Name(key)}: {run(p, key)}");
        return Task.CompletedTask;
    }

    // A command's answer goes to kiln.log as a topic's does (FromMenu), so an order reads the same either way (#53).
    public string Logged(Player p, string? key, string reply)
    {
        if (key is not null) Log.Info($"sidekick: {p.Name} to {Name(key)}: {reply}");
        return reply;
    }

    // ---- After a talk (#49)

    // The game sets WaitingCloseToPlayer only while a player talks to him (docs/re/creatures.md, the interrupt pass).
    // Tick thread.
    static bool Talking(Villager v) => v.State == VillagerState.WaitingCloseToPlayer;

    void DropComeAfterTalk(Func<ComeAfterTalk, bool> which)
    {
        foreach (var (npcId, c) in comeAfterTalk.ToList())
            if (which(c)) comeAfterTalk.Remove(npcId);
    }

    // The talk that held up a "Come with me." ended (or TalkWait passed): the order is given now, checked again in full
    // (the menu's answer, "Lead the way.", was shown at the pick), and logged as a topic is.
    void ComeAfterTalkEnds(uint npcId)
    {
        if (!comeAfterTalk.Remove(npcId, out var c) || !((PlayerRef)c.Player).IsOnline) return;
        Log.Info($"sidekick: {c.Player.Name} to {Name(c.Key)}: {Come(c.Player, c.Key, c.NpcId, afterTalk: true)}");
    }

    // Every second: talks that ended without a state event seen for them, and those past TalkWait.
    void ComesAfterTalk()
    {
        foreach (var (npcId, c) in comeAfterTalk.ToList())
        {
            var v = Villagers.Of(c.Villager);
            if (core.Step >= c.Until || v is null || v.NpcId != npcId || !Talking(v)) ComeAfterTalkEnds(npcId);
        }
    }

    // ---- Unlock

    public void Unlock(string key)
    {
        if (!core.Ready) { Log.Warn($"sidekick: cannot unlock {Name(key)} before world data is ready"); return; }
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

    // npcId: the villager talked to (a crafter's base copies share his key); 0 for the one nearest the player.
    // afterTalk: the talk that held this order up has ended, or TalkWait has passed (#49).
    public string Come(Player p, string key, uint npcId = 0, bool afterTalk = false)
    {
        if (!core.Ready) return "Living Legends is idle; kiln.log says why.";
        if (!HasRole(key)) return $"{Name(key)} is not a Sidekick: no chapter gives them \"role\": \"sidekick\".";
        if (!Unlocked(key)) return $"{Name(key)} is not unlocked as a Sidekick in this world yet.";
        if (core.IsVanguard(key)) return $"{Name(key)} guards a base as a Vanguard; stand them down first.";
        var who = PlayerKey(p);
        if (who.Length == 0) return "Kiln has no persistent character or account id for you yet.";
        present[p.Entity] = (who, p);
        // A newer order of theirs replaces one a talk still holds up.
        DropComeAfterTalk(c => c.Who == who);
        if (OwnerOf(key) is { } o && o.Player != who) return $"{Name(key)} is already {o.Rec.PlayerName}'s Sidekick.";
        // Already theirs: the same copy of him as before.
        if (State.Sidekicks.TryGetValue(who, out var mine) && mine.Villager == key && mine.NpcId != 0) npcId = mine.NpcId;
        if (FindVillager(key, npcId, p) is not { } v) return $"{Name(key)} is not in this world.";
        if (trips.Any(t => t.NpcId == v.NpcId)) return $"{Name(key)} is still going home.";
        // Fighting beside them: he is with them already (a Follow now would not be taken).
        if (escorts.ContainsKey(v.NpcId)) return $"{Name(key)} is fighting beside you.";

        if (VillagerCombat.Get(v) is not null) return $"{Name(key)} is under another combat order.";
        // #49: in a talk (this player's or another's), he sets out once it has ended: nothing changes before then.
        if (!afterTalk && Talking(v))
        {
            comeAfterTalk[v.NpcId] = new ComeAfterTalk(p, who, key, v.NpcId, v.Entity, core.Step + TalkWait);
            // State events for him four times a second, so the talk's end is seen at once (StateChanged).
            Villagers.Watch(v.Entity);
            return $"{Name(key)} comes with you once the talk ends.";
        }
        var old = State.Sidekicks.GetValueOrDefault(who);
        var rec = old?.Villager == key ? old : null;
        var fresh = rec is null;
        if (fresh || rec!.Mode == SidekickMode.Home)
        {
            // Leaving home now (or again after the player was away, when home and bed were given back).
            rec ??= new SidekickRecord { Villager = key };
            rec.NpcId = v.NpcId;
            SaveHome(rec, v);
        }
        rec.PlayerName = p.Name ?? "";
        // Follow ends a hold by itself; the Release says so where a Wait ends.
        if (rec.Mode == SidekickMode.Wait) v.Release();
        try { v.Follow(p.Entity, FollowDistance, CatchUp); }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            // Still waiting: back on his spot.
            if (rec.Mode == SidekickMode.Wait && rec.WaitAt is { } spot) Hold(v, spot.ToPosition());
            return $"Follow refused: {ex.Message}";
        }
        State.Sidekicks[who] = rec;
        // One Sidekick per player: a new one sends the old one home.
        if (old is not null && old != rec)
        {
            EndRole(who);
            var oldV = FindVillager(old.Villager, old.NpcId, p);
            if (oldV is not null) StandDown(oldV);
            SendHome(old, oldV, old.Mode != SidekickMode.Home, LineTime);
            Log.Info($"sidekick: {Name(old.Villager)} goes home: {p.Name} took {Name(key)} along");
        }
        rec.Mode = SidekickMode.Follow;
        rec.WaitAt = null;
        rec.Resume = false;
        ownerGone.Remove(key);
        core.ClaimVillager(v.Entity);
        Ack(v, key, l => l.Follow, p);
        return $"{Name(key)} comes with you.";
    }

    public string Wait(Player p)
    {
        var who = PlayerKey(p);
        if (!State.Sidekicks.TryGetValue(who, out var rec) || rec.Mode != SidekickMode.Follow)
            return "No Sidekick is following you.";
        // A newer order of theirs: a "Come with me." a talk still holds up would undo it when the talk ends (#49).
        DropComeAfterTalk(c => c.Who == who);
        if (FindVillager(rec.Villager, rec.NpcId, p) is not { } v) return $"{Name(rec.Villager)} is not in this world.";
        if (v.Position is not { } here) return $"Kiln has no position for {Name(rec.Villager)} yet.";
        if (!StandDown(v)) return $"{Name(rec.Villager)} is under another combat order.";
        // A hold keeps him at the spot with his routine off (no roaming, no bed, awake) and leaves home and bed alone.
        if (Hold(v, here) is { } refused)
        {
            if (!v.IsFollowing) Settle(v);
            return refused;
        }
        rec.Mode = SidekickMode.Wait;
        rec.WaitAt = Spot.Of(here);
        RoleBuffOff(PlayerKey(p));
        Ack(v, rec.Villager, l => l.Wait, p);
        return $"{Name(rec.Villager)} waits here.";
    }

    public string GoHome(Player p)
    {
        var who = PlayerKey(p);
        DropComeAfterTalk(c => c.Who == who);
        if (!State.Sidekicks.TryGetValue(who, out var rec)) return "You have no Sidekick.";
        State.Sidekicks.Remove(who);
        EndRole(who);
        var v = FindVillager(rec.Villager, rec.NpcId, p);
        if (v is not null)
        {
            // Out of his fight first: the way home is the game's commands, which are not taken while he fights.
            StandDown(v);
            Ack(v, rec.Villager, l => l.Home, p);
        }
        // Already home while the player was away: nothing to do, his trip home then checked his home and bed.
        SendHome(rec, v, rec.Mode != SidekickMode.Home, LineTime);
        return $"{Name(rec.Villager)} goes home.";
    }

    // An admin's way out: ends any player's Sidekick and sends them home.
    public string Release(string key)
    {
        DropComeAfterTalk(c => c.Key == key);
        if (OwnerOf(key) is not { } o) return DropStuckTrip(key) ?? $"{Name(key)} is nobody's Sidekick.";
        State.Sidekicks.Remove(o.Player);
        EndRole(o.Player);
        var v = FindVillager(key, o.Rec.NpcId, null);
        if (v is not null) StandDown(v);
        SendHome(o.Rec, v, o.Rec.Mode != SidekickMode.Home, 0);
        return $"{Name(key)} is no longer {o.Rec.PlayerName}'s Sidekick and goes home.";
    }

    // A saved trip home whose villager never comes back into the world would keep him from being taken along or posted
    // again for good. Dropping it is safe only while he is missing: a villager who is here finishes his trip himself.
    string? DropStuckTrip(string key)
    {
        if (trips.Find(t => t.Key == key) is not { } trip) return null;
        if (trip.Checking || FindVillager(key, trip.NpcId, null) is not null) return $"{Name(key)} is on the way home; that finishes by itself.";
        trips.Remove(trip);
        // Its talk wait goes with it: a later trip of his must not find it run out and teleport him mid-talk (#49).
        teleportAfterTalk.Remove(trip.NpcId);
        Log.Info($"sidekick: dropped {Name(key)}'s trip home (not in the world); home and bed are left as the game has them");
        return $"{Name(key)}'s trip home is dropped; free to be taken along or posted again.";
    }

    public string Status()
    {
        var rows = State.Sidekicks.Select(kv =>
            $"{Name(kv.Value.Villager)}: {kv.Value.Mode switch { SidekickMode.Follow => "follows", SidekickMode.Wait => "waits for", _ => "is home, waiting for" }} "
            + $"{kv.Value.PlayerName}{(kv.Value.Resume ? " (comes back to them)" : "")}; home {kv.Value.Home?.ToString() ?? "unknown"}, bed {kv.Value.Bed?.ToString() ?? "none"}"
            + $"; {FightStatus(kv.Value)}; {BuffStatus(kv.Key)}").ToList();
        var unlocked = State.Flags.Where(f => f.StartsWith("sidekick.", StringComparison.Ordinal)).Select(f => f[9..]).ToList();
        var roles = VillagerKeys.Names.Keys.Where(HasRole).ToList();
        return (rows.Count == 0 ? "No Sidekicks out." : string.Join("\n", rows))
               + $"\nunlocked: {(unlocked.Count == 0 ? "none" : string.Join(", ", unlocked.Select(Name)))}"
               + $"\nsidekick role: {(roles.Count == 0 ? "none" : string.Join(", ", roles.Select(Name)))}";
    }

    // ---- Home and bed

    // Since Kiln 0.2.0-dev.31.32 Follow and holds keep his home and bed; saving both as he leaves is cheap, and it is
    // what the check on his return compares against.
    void SaveHome(SidekickRecord rec, Villager v)
    {
        SurvivorInfo? s = null;
        try { s = Survivors.Of(v.Entity); }
        catch (KilnUnavailableException ex) { WarnOnce("survivors", $"sidekick: could not read survivor home and bed: {ex.Message}"); }
        var home = v.Home ?? s?.Home;
        rec.Home = home is { } h ? Spot.Of(h) : null;
        rec.Bed = null;
        if (s is { } info && info.Bed != EntityId.None && World.TryGetPosition(info.Bed, out var at)) rec.Bed = Spot.Of(at);
        Log.Info($"sidekick: {Name(rec.Villager)} leaves home {rec.Home?.ToString() ?? "(unknown)"}, bed {rec.Bed?.ToString() ?? "none"}");
    }

    // Ends his time out. Near home he is let go and walks there himself; far from it (FarFromHome) he stands for his
    // line, then is teleported to his saved home. Only a new return needs a home and bed check.
    void SendHome(SidekickRecord rec, Villager? v, bool wasOut, ulong lineTime)
    {
        // A second release of a home record must not cancel a return already in progress.
        if (!wasOut || trips.Any(t => t.NpcId == rec.NpcId)) return;
        var trip = new HomeTrip { Key = rec.Villager, NpcId = rec.NpcId, Home = rec.Home, Bed = rec.Bed, Move = true };
        trips.Add(trip);
        if (v is null || VillagerCombat.Get(v) is not null) return;
        if (Far(v, trip) && lineTime > 0 && v.Position is { } here)
        {
            Pause(v, trip.Key, here, LinePause);
            trip.Due = core.Step + lineTime;
        }
        else MoveHome(v, trip);
    }

    // He stands where he is for a while (his line before the teleport home).
    void Pause(Villager v, string key, WorldPosition here, TimeSpan time)
    {
        try { v.HoldAt(here, time); }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or KeyNotFoundException or InvalidOperationException)
        {
            v.Release();
            Log.Warn($"sidekick: {Name(key)} could not pause for the line: {ex.Message}");
        }
    }

    static bool Far(Villager v, HomeTrip t) => t.Home is { } h && v.Position is { } at && at.DistanceTo(h.ToPosition()) > FarFromHome;

    void MoveHome(Villager v, HomeTrip t)
    {
        // #49: never teleported while a talk with him is open. He stays (his line's pause, or his Follow) and Trips looks
        // again each second; past TalkWait he goes anyway.
        if (Far(v, t) && Talking(v))
        {
            if (!teleportAfterTalk.TryGetValue(t.NpcId, out var until))
            {
                teleportAfterTalk[t.NpcId] = until = core.Step + TalkWait;
                Log.Info($"sidekick: {Name(t.Key)} goes home once the talk ends");
                // The line's pause would end first: his hold lasts until the teleport (which ends it), so neither the
                // game's own way home nor his routine moves him meanwhile.
                if (v.IsHeld && v.Position is { } here) Pause(v, t.Key, here, TimeSpan.FromSeconds((double)(TalkWait / Second) + 5));
            }
            if (core.Step < until) return;
            Log.Info($"sidekick: {Name(t.Key)}'s talk still reads open after {TalkWait / Second} s; teleported home anyway");
        }
        teleportAfterTalk.Remove(t.NpcId);
        v.Release();
        if (Far(v, t))
        {
            try
            {
                v.Teleport(t.Home!.ToPosition());
                Log.Info($"sidekick: {Name(t.Key)} is home at {t.Home}");
            }
            catch (Exception ex) when (ex is NotSupportedException or ArgumentException or KeyNotFoundException or InvalidOperationException)
            {
                Log.Warn($"sidekick: {Name(t.Key)}: Teleport home refused, released to the game's home routine: {ex.Message}");
            }
        }
        else Log.Info($"sidekick: {Name(t.Key)} walks home");
        t.Move = false;
        t.Due = core.Step + HomeSettle;
    }

    void Trips()
    {
        foreach (var t in trips.ToList())
        {
            if (t.Checking || t.WaitingForStand || t.Away || core.Step < t.Due) continue;
            // Not in the world now: Appeared takes the trip on once he is.
            if (FindVillager(t.Key, t.NpcId, null) is not { } v)
            {
                t.Away = true;
                // A talk that held up his teleport is over; one when he is back waits its own TalkWait (#49).
                teleportAfterTalk.Remove(t.NpcId);
                continue;
            }
            if (VillagerCombat.Get(v) is not null) { t.WaitingForStand = true; continue; }
            if (t.Move) MoveHome(v, t);
            else
            {
                t.Checking = true;
                _ = FinishHomeTrip(t);
            }
        }
    }

    async Task FinishHomeTrip(HomeTrip trip)
    {
        try { await CheckHomeAndBed(trip); }
        finally { trips.Remove(trip); }
    }

    // Back home: his home and bed should be as he left them. Either one changed is a Kiln regression (Follow and holds
    // keep both since 0.2.0-dev.31.32), so it is put back and logged as a warning. A destroyed bed leaves him homeless,
    // and another villager's bed is never taken (AssignBedIfFree, #38); a bed he has now (the game's or a player's
    // pick) stays.
    async Task CheckHomeAndBed(HomeTrip t)
    {
        var id = new SurvivorId(t.NpcId);
        // The villager whose home was put back, to look at it again after the bed (#51).
        Villager? putBack = null;
        if (t.Home is { } saved && FindVillager(t.Key, t.NpcId, null) is { } v && v.Home is { } now
            && now.DistanceTo(saved.ToPosition()) > HomeMatch)
        {
            Log.Warn($"sidekick: {Name(t.Key)}'s home moved to {Spot.Of(now)} while out (left from {saved}); a Kiln regression: putting it back");
            try
            {
                // He stays where he stands; only the home field goes back (before the bed: the bed must be near it).
                var r = await v.SetHome(saved.ToPosition());
                if (!r.Ok) Log.Warn($"sidekick: {Name(t.Key)}'s home not put back: {r.Reason}");
                else putBack = v;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException)
            {
                Log.Warn($"sidekick: {Name(t.Key)}'s home not put back: {ex.Message}");
            }
            // #51: SetHome answers once the game took the write, yet a bed asked for right after it was still measured
            // from the moved home (BedOutOfHomeRange, 3 km). The bed waits until the home reads back on the villager's
            // side and the survivor roster's, for HomeLandLimit at most; then it is asked for anyway.
            if (putBack is not null && !await HomeReads(t, putBack, id, saved, HomeLandLimit, untilTrue: true))
                Log.Warn($"sidekick: {Name(t.Key)}'s home put-back has not landed: {HomeLandLimit / Second} s after Kiln took it {HomesOf(putBack, id)}; asking for the bed anyway");
        }
        if (!core.Ready || !trips.Contains(t)) return;
        try
        {
            if (t.Bed is not { } bedAt) return;
            if (Survivors.Find(id) is not { } s) return;
            if (s.Bed != EntityId.None) { Log.Info($"sidekick: {Name(t.Key)} still has a bed"); return; }
            if (Survivors.FindBedAt(bedAt.ToPosition()) is not { } bed)
            {
                Log.Warn($"sidekick: {Name(t.Key)}'s bed at {bedAt} is gone (destroyed or moved); they stay homeless in their base");
                return;
            }
            if (Survivors.BedOccupant(bed) is { } other && other != id)
            {
                Log.Warn($"sidekick: {Name(t.Key)}'s bed at {bedAt} now belongs to {(VillagerKeys.KeyOf(other.Value) is { } k ? Name(k) : "another survivor")}; they stay homeless in their base");
                return;
            }
            Log.Warn($"sidekick: {Name(t.Key)} lost the bed at {bedAt} while out though it still stands; a Kiln regression: giving it back");
            // The server's own repair: the bed was this villager's and is free. Kiln checks it is still free when it
            // writes, so a survivor who took it meanwhile keeps it.
            var r = await Survivors.AssignBedIfFree(id, bed, SurvivorAssignmentOptions.Trusted);
            if (r.Ok) Log.Info($"sidekick: {Name(t.Key)} has their bed back ({r.Completion})");
            // Taken meanwhile: nothing was written, and he stays homeless in his base, as with a bed another villager
            // holds above. The player gives him a bed as in the game.
            else if (r.Completion == SurvivorCompletion.Refused && r.Reason?.StartsWith("BedTaken", StringComparison.Ordinal) == true)
                Log.Warn($"sidekick: {Name(t.Key)}'s bed at {bedAt} was taken meanwhile ({r.Reason}); they stay homeless in their base");
            else Log.Warn($"sidekick: {Name(t.Key)}'s bed not given back: {r.Reason}");
        }
        catch (Exception ex) when (ex is ArgumentException or KilnUnavailableException or InvalidOperationException)
        {
            Log.Warn($"sidekick: {Name(t.Key)}'s bed not checked: {ex.Message}");
        }
        // Whichever way the bed went, a home put back is looked at once more.
        finally { await HomeStillPutBack(t, putBack, id); }
    }

    // #51: a put-back home that reads back can still be moved again by the game; looked at once more HomeHoldCheck
    // later, so kiln.log says when the put-back did not hold (the game then drops a bed far from the new home).
    async Task HomeStillPutBack(HomeTrip t, Villager? v, SurvivorId id)
    {
        if (v is null || t.Home is not { } saved || !InThisWorld(t)) return;
        if (await HomeReads(t, v, id, saved, HomeHoldCheck, untilTrue: false)) return;
        if (InThisWorld(t))
            Log.Warn($"sidekick: {Name(t.Key)}'s home put-back did not hold: {HomeHoldCheck / Second} s later {HomesOf(v, id)} (left from {saved}); a Kiln regression");
    }

    // Whether his home reads `saved` on both sides, looked at each step: untilTrue, until it does (false: not within
    // `limit`); else, whether it still does once `limit` has passed (false as soon as it does not). True as well once
    // trip t is not this world's any more (the world ended): nothing to report then, and nothing of his is read. Tick
    // thread: SetHome and AssignBedIfFree answer there, and Scheduler.NextTick continues there.
    async Task<bool> HomeReads(HomeTrip t, Villager v, SurvivorId id, Spot saved, ulong limit, bool untilTrue)
    {
        var until = core.Step + limit;
        // A bound on the steps too, should the clock not move (a paused game).
        for (var steps = 0UL; steps <= 2 * limit; steps++)
        {
            if (!InThisWorld(t)) return true;
            var reads = HomeIs(v, id, saved);
            if (reads == untilTrue || core.Step >= until) return reads;
            await core.Context.Scheduler.NextTick();
        }
        return !InThisWorld(t) || HomeIs(v, id, saved);
    }

    // The trip belongs to the running world (a world's end replaces State, and with it the trips).
    bool InThisWorld(HomeTrip t) => core.Ready && trips.Contains(t);

    // The villager's home (Villager.Home, the game's spawnPosition) and the survivor roster's (SurvivorInfo.Home, what
    // a bed is measured from) both at the saved one. A side that has no answer now (he left the world, survivors.read
    // off) does not hold the bed up.
    static bool HomeIs(Villager v, SurvivorId id, Spot saved)
    {
        var at = saved.ToPosition();
        if (v.Home is { } home && home.DistanceTo(at) > HomeMatch) return false;
        try { return Survivors.Find(id)?.Home is not { } roster || roster.DistanceTo(at) <= HomeMatch; }
        // Find also throws InvalidOperationException for a roster answer it does not know.
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException) { return true; }
    }

    static string HomesOf(Villager v, SurvivorId id)
    {
        string roster;
        try { roster = Survivors.Find(id)?.Home is { } h ? Spot.Of(h).ToString() : "none"; }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException) { roster = $"unread ({ex.Message})"; }
        return $"his home reads {(v.Home is { } home ? Spot.Of(home).ToString() : "none")}, the survivor roster's {roster}";
    }

    public void BedChanged(SurvivorAssignmentChangedEvent e)
    {
        var rec = State.Sidekicks.Values.FirstOrDefault(r => r.NpcId == e.Survivor.Value);
        if (rec is null && !trips.Any(t => t.NpcId == e.Survivor.Value)) return;
        var key = VillagerKeys.KeyOf(e.Survivor.Value) ?? $"0x{e.Survivor.Value:x8}";
        var lost = e.NewBed == EntityId.None && rec is { Mode: not SidekickMode.Home };
        Log.Info($"sidekick: {Name(key)}: bed {e.OldBed} -> {e.NewBed} by {(e.ByKiln ? "Kiln" : "the game")}{(lost ? "; it comes back when they go home" : "")}");
    }

    // ---- Players coming and going

    // The world is live. Joins come from Players.JoinedOrPresent: first everyone already in game (a late start, a hot
    // reload), then each join, so nothing polls Players.All for them.
    public void Start()
    {
        if (!hooked)
        {
            try
            {
                Players.JoinedOrPresent += Arrived;
                Players.Left += Gone;
                Villagers.AppearedOrPresent += Appeared;
                hooked = true;
            }
            catch (Exception ex) when (ex is NotSupportedException)
            {
                Log.Warn($"sidekick: no player events ({ex.Message}); Sidekicks don't come back after a reconnect or a reload");
                return;
            }
        }
        // A player who arrived before the world's data was loaded counts as arriving now. Each other Sidekick out waits
        // for their player from now: the join pass at the next step clears those in game, and the rest go home after
        // the grace.
        foreach (var (who, rec) in State.Sidekicks)
        {
            if (present.Values.FirstOrDefault(x => x.Key == who) is { Player: not null } here) arrived[who] = here.Player;
            else if (rec.Mode != SidekickMode.Home) ownerGone.TryAdd(rec.Villager, core.Step);
        }
    }

    // Only the server running this world keeps companion ownership.
    void Arrived(Player p)
    {
        if (!core.Started) return;
        var who = PlayerKey(p);
        present[p.Entity] = (who, p);
        if (!State.Sidekicks.TryGetValue(who, out var rec)) return;
        ownerGone.Remove(rec.Villager);
        arrived[who] = p;
    }

    void Gone(Player p)
    {
        if (!core.Started) return;
        if (!present.TryGetValue(p.Entity, out var gone) || gone.Player.JoinedStep != p.JoinedStep) return;
        present.Remove(p.Entity);
        var who = gone.Key;
        arrived.Remove(who);
        DropComeAfterTalk(c => c.Who == who);
        if (State.Sidekicks.TryGetValue(who, out var outWith) && outWith.Mode == SidekickMode.Follow)
        {
            // The numeric player slot may already name a newcomer before Kiln checks its follow target.
            escorts.Remove(outWith.NpcId);
            if (FindVillager(outWith.Villager, outWith.NpcId, null) is { } v && StandDown(v)) v.Release();
        }
        // Their session is gone: Kiln ended their role buff's grant with it; the keeper lets go of it (PlayerBuffs).
        roleBuffs.Remove(who);
        if (State.Sidekicks.TryGetValue(who, out var rec) && rec.Mode != SidekickMode.Home) ownerGone.TryAdd(rec.Villager, core.Step);
    }

    // Their player is back (a reconnect, a reload, or here when the core started). Neither a Follow nor a hold is
    // saved with the world, and a Follow ends when its player's entity goes, so both are set again.
    void Back(Player p, SidekickRecord rec, Villager v)
    {
        if (!((PlayerRef)p).IsOnline || VillagerCombat.Get(v) is not null) return;
        switch (rec.Mode)
        {
            case SidekickMode.Home when rec.Resume:
                // Once: if Come refuses (the chapter or the unlock went), they stay home, still theirs.
                rec.Resume = false;
                Log.Info($"sidekick: {Name(rec.Villager)} comes back to {p.Name}: {Come(p, rec.Villager)}");
                break;
            // Fighting beside them already (a hit came first): a Follow now is not taken, but its catch-up still moves him.
            case SidekickMode.Follow when !v.IsFollowing && !escorts.ContainsKey(v.NpcId):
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
                break;
            case SidekickMode.Wait when !v.IsHeld && rec.WaitAt is { } spot:
                if (Hold(v, spot.ToPosition()) is null) Log.Info($"sidekick: {Name(rec.Villager)} waits for {p.Name} again at {spot}");
                break;
        }
    }

    // A villager came into the world, or was there when the core subscribed (Villagers.AppearedOrPresent, #30: those
    // already there first, then each one that appears, and again after he went and came back). A trip home that waited
    // for him goes on, and his player, if here, has him follow or wait again.
    void Appeared(Villager v)
    {
        if (!core.Ready || VillagerKeys.KeyOf(v.NpcId) is not { } key) return;
        foreach (var t in trips)
            if (t.Away && t.Key == key && (t.NpcId == 0 || t.NpcId == v.NpcId)) t.Away = false;
        foreach (var (who, rec) in State.Sidekicks)
            if (rec.Villager == key && Is(rec, v.NpcId) && (rec.Mode != SidekickMode.Home || rec.Resume)
                && present.Values.FirstOrDefault(x => x.Key == who) is { Player: not null } here)
                arrived[who] = here.Player;
    }

    // ---- Every second: the trips home, one look for each player in arrived, the grace. Nothing looks again for a
    // Sidekick who is not in the world: Appeared says when he is.

    public void Tick()
    {
        if (trips.Count > 0) Trips();
        if (comeAfterTalk.Count > 0) ComesAfterTalk();
        Escorts();
        if (core.Crossed(2 * Second)) Roles();
        if (arrived.Count == 0 && ownerGone.Count == 0 || !core.Crossed(2 * Second)) return;
        // Read once for this pass, and only when one needs a look (a trip home and the grace are timers).
        List<Villager>? all = null;

        foreach (var (who, p) in arrived.ToList())
        {
            if (!State.Sidekicks.TryGetValue(who, out var rec)) { arrived.Remove(who); continue; }
            if (trips.Any(t => t.NpcId == rec.NpcId)) continue;
            if ((all ??= AllVillagers()) is not { } now) return;
            arrived.Remove(who);
            // Not in the world yet (a hosted world gets its villagers when its player arrives): Appeared puts his
            // player back in arrived once he is.
            if (Pick(now, rec.Villager, rec.NpcId, null) is { } v) Back(p, rec, v);
        }

        foreach (var (key, since) in ownerGone.ToList())
        {
            if (core.Step - since < OwnerGrace) continue;
            if (OwnerOf(key) is not { } o || o.Rec.Mode == SidekickMode.Home) { ownerGone.Remove(key); continue; }
            if ((all ??= AllVillagers()) is not { } now) return;
            // Their player left: home, with the bed, so the base keeps working; still theirs. Kiln ended an escort when
            // they left; any fight of ours that is left ends too. Not in the world now: his trip home waits for him.
            ownerGone.Remove(key);
            var v = Pick(now, key, o.Rec.NpcId, null);
            if (v is not null) StandDown(v);
            var rec = o.Rec;
            rec.Resume = rec.Mode == SidekickMode.Follow;
            SendHome(rec, v, wasOut: true, 0);
            rec.Mode = SidekickMode.Home;
            rec.WaitAt = null;
            Log.Info($"sidekick: {rec.PlayerName} left the world; {Name(key)} goes home{(rec.Resume ? " and comes back to them when they return" : "")}");
        }
    }

    // ---- Helpers

    // Holds him at a spot until Release; null when it worked, else why not.
    string? Hold(Villager v, WorldPosition spot)
    {
        try { v.HoldAt(spot, Timeout.InfiniteTimeSpan); return null; }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or KeyNotFoundException or InvalidOperationException)
        {
            v.Release(); // HoldAt can install the hold before its first GoTo fails.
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

    // Every villager now; null when Kiln can't list them (the next pass looks again).
    static List<Villager>? AllVillagers()
    {
        try { return Villagers.List().ToList(); }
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

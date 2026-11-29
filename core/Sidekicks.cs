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
    // How long after their player arrives a Sidekick may take to turn up (a hosted world gets its villagers when its
    // player arrives) before the core stops looking for him to follow or wait again.
    const ulong ArriveWindow = 60 * Second;

    readonly LivingLegendsMod core;
    LegendState State => core.State;
    Logger Log => core.ModLog;

    // Villagers given the role for this session by `legends test sidekick` (a test needs one before any chapter has).
    readonly HashSet<string> testRoles = new();
    // Since when each Sidekick's player has been out of the world (villager key -> step).
    readonly Dictionary<string, ulong> ownerGone = new();
    // Players in game (entity -> player key and player), kept by Players.JoinedOrPresent and Players.Left.
    readonly Dictionary<EntityId, (string Key, Player Player)> present = new();
    // Players who just arrived, whose Sidekick follows or waits again once he is in the world (key -> until step).
    readonly Dictionary<string, (Player Player, ulong Until)> arrived = new();
    bool hooked;
    readonly List<HomeTrip> trips = [];

    // A villager on the way home: from far away a line first, then the teleport home; then the home and bed check.
    sealed class HomeTrip
    {
        public string Key = "";
        public uint NpcId;
        public Spot? Home, Bed;
        public ulong Due;
        public bool Teleport;
    }

    public Sidekicks(LivingLegendsMod core) => this.core = core;

    // A client's hosted world ended: what is kept here belongs to it (the next world has its own data and entity ids).
    public void Reset()
    {
        testRoles.Clear();
        ownerGone.Clear();
        // Its players are gone with it; the next world's come through JoinedOrPresent again.
        present.Clear();
        arrived.Clear();
        trips.Clear();
        ResetEscorts();
        ResetRoles();
    }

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

    // Out with a player (following or waiting) or on the way home: no station job for them, since a job's GoTo ends a
    // Follow or a hold. By NpcId: a crafter's other base copies are free to work.
    public bool IsOut(uint npcId) =>
        State.Sidekicks.Values.Any(r => r.NpcId == npcId && r.Mode != SidekickMode.Home) || trips.Any(t => t.NpcId == npcId);

    public string? Of(Player p) => State.Sidekicks.TryGetValue(PlayerKey(p), out var r) ? r.Villager : null;

    // Some player's Sidekick (out or home while that player is away): then not a Vanguard.
    public bool IsSidekick(string key) => OwnerOf(key) is not null;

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
        Quests.RegisterPredicate("legends.sidekick.come", c => VillagerKeys.KeyOf(c.NpcId) is { } k && CanCome(c.Holder.Key, k, c.NpcId));
        Quests.RegisterPredicate("legends.sidekick.wait", c => VillagerKeys.KeyOf(c.NpcId) is { } k && CanWait(c.Holder.Key, k, c.NpcId));
        Quests.RegisterPredicate("legends.sidekick.home", c => VillagerKeys.KeyOf(c.NpcId) is { } k && CanGoHome(c.Holder.Key, k, c.NpcId));
        Quests.RegisterAction("legends.sidekick.come", c => FromMenu(c, (p, k) => Come(p, k, c.NpcId)));
        Quests.RegisterAction("legends.sidekick.wait", c => FromMenu(c, (p, _) => Wait(p)));
        Quests.RegisterAction("legends.sidekick.home", c => FromMenu(c, (p, _) => GoHome(p)));
    }

    bool CanCome(string who, string key, uint npcId)
    {
        if (!core.Ready || !HasRole(key) || !Unlocked(key) || core.IsVanguard(key)) return false;
        return OwnerOf(key) is not { } o || o.Player == who && o.Rec.Mode != SidekickMode.Follow && Is(o.Rec, npcId);
    }

    bool CanWait(string who, string key, uint npcId) =>
        core.Ready && State.Sidekicks.TryGetValue(who, out var r) && r.Villager == key && Is(r, npcId) && r.Mode == SidekickMode.Follow;

    bool CanGoHome(string who, string key, uint npcId) =>
        core.Ready && State.Sidekicks.TryGetValue(who, out var r) && r.Villager == key && Is(r, npcId);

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

    // npcId: the villager talked to (a crafter's base copies share his key); 0 for the one nearest the player.
    public string Come(Player p, string key, uint npcId = 0)
    {
        if (!core.Ready) return "Living Legends is idle; kiln.log says why.";
        if (!HasRole(key)) return $"{Name(key)} is not a Sidekick: no chapter gives them \"role\": \"sidekick\".";
        if (!Unlocked(key)) return $"{Name(key)} is not unlocked as a Sidekick in this world yet.";
        if (core.IsVanguard(key)) return $"{Name(key)} guards a base as a Vanguard; stand them down first.";
        var who = PlayerKey(p);
        if (OwnerOf(key) is { } o && o.Player != who) return $"{Name(key)} is already {o.Rec.PlayerName}'s Sidekick.";
        // Already theirs: the same copy of him as before.
        if (State.Sidekicks.TryGetValue(who, out var mine) && mine.Villager == key && mine.NpcId != 0) npcId = mine.NpcId;
        if (FindVillager(key, npcId, p) is not { } v) return $"{Name(key)} is not in this world.";
        // Fighting beside them: he is with them already (a Follow now would not be taken).
        if (escorts.ContainsKey(v.NpcId)) return $"{Name(key)} is fighting beside you.";

        // One Sidekick per player: a new one sends the old one home.
        if (State.Sidekicks.TryGetValue(who, out var old) && old.Villager != key)
        {
            State.Sidekicks.Remove(who);
            RoleBuffOff(who);
            var oldV = FindVillager(old.Villager, old.NpcId, p);
            if (oldV is not null) StandDown(oldV);
            SendHome(old, oldV, old.Mode != SidekickMode.Home, LineTime);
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
        // Out of his fight first: a hold given while he fights is not taken. A talk refuses the stand until it is over;
        // then the hold is given again (Settle).
        StandDown(v);
        // A hold keeps him at the spot with his routine off (no roaming, no bed, awake) and leaves home and bed alone.
        if (Hold(v, here) is { } refused) return refused;
        rec.Mode = SidekickMode.Wait;
        rec.WaitAt = Spot.Of(here);
        RoleBuffOff(PlayerKey(p));
        Ack(v, rec.Villager, l => l.Wait, p);
        return $"{Name(rec.Villager)} waits here.";
    }

    public string GoHome(Player p)
    {
        var who = PlayerKey(p);
        if (!State.Sidekicks.TryGetValue(who, out var rec)) return "You have no Sidekick.";
        State.Sidekicks.Remove(who);
        RoleBuffOff(who);
        var v = FindVillager(rec.Villager, rec.NpcId, p);
        if (v is not null)
        {
            // Out of his fight first: the way home is the game's commands, which are not taken while he fights.
            StandDown(v);
            Ack(v, rec.Villager, l => l.Home, p);
        }
        // Already home while the player was away: no move, the home and bed check still runs.
        SendHome(rec, v, rec.Mode != SidekickMode.Home, LineTime);
        return $"{Name(rec.Villager)} goes home.";
    }

    // An admin's way out: ends any player's Sidekick and sends them home.
    public string Release(string key)
    {
        if (OwnerOf(key) is not { } o) return $"{Name(key)} is nobody's Sidekick.";
        State.Sidekicks.Remove(o.Player);
        RoleBuffOff(o.Player);
        var v = FindVillager(key, o.Rec.NpcId, null);
        if (v is not null) StandDown(v);
        SendHome(o.Rec, v, o.Rec.Mode != SidekickMode.Home, 0);
        return $"{Name(key)} is no longer {o.Rec.PlayerName}'s Sidekick and goes home.";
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
        catch (KilnUnavailableException) { }
        var home = v.Home ?? s?.Home ?? v.Position;
        rec.Home = home is { } h ? Spot.Of(h) : null;
        rec.Bed = null;
        if (s is { } info && info.Bed != EntityId.None && World.TryGetPosition(info.Bed, out var at)) rec.Bed = Spot.Of(at);
        Log.Info($"sidekick: {Name(rec.Villager)} leaves home {rec.Home?.ToString() ?? "(unknown)"}, bed {rec.Bed?.ToString() ?? "none"}");
    }

    // Ends his time out. Near home he is let go and walks there himself; far from it (FarFromHome) he stands for his
    // line, then is teleported to his saved home. Then his home and bed are checked. wasOut false: he is home already
    // (his player was away), only the check runs.
    void SendHome(SidekickRecord rec, Villager? v, bool wasOut, ulong lineTime)
    {
        var teleport = false;
        if (v is not null && wasOut)
        {
            if (rec.Home is { } h && (v.Position is not { } at || at.DistanceTo(h.ToPosition()) > FarFromHome))
            {
                teleport = true;
                if (lineTime > 0 && v.Position is { } here)
                {
                    // Standing still for the line; without holds he keeps following until the teleport.
                    try { v.HoldAt(here, LinePause); }
                    catch (Exception ex) when (ex is KilnUnavailableException or ArgumentOutOfRangeException) { }
                }
            }
            else
            {
                v.Release();
                Log.Info($"sidekick: {Name(rec.Villager)} walks home");
            }
        }
        else if (wasOut) Log.Warn($"sidekick: {Name(rec.Villager)} is not in this world; not sent home");
        trips.RemoveAll(t => t.Key == rec.Villager);
        trips.Add(new HomeTrip
        {
            Key = rec.Villager, NpcId = rec.NpcId, Home = rec.Home, Bed = rec.Bed, Teleport = teleport,
            Due = core.Step + (teleport ? lineTime : HomeSettle),
        });
    }

    void Trips()
    {
        foreach (var t in trips.ToList())
        {
            if (core.Step < t.Due) continue;
            // Still in a fight a talk keeps going: the teleport home would not be taken yet.
            if (standing.Contains(t.NpcId)) { t.Due = core.Step + Second; continue; }
            if (!t.Teleport) { trips.Remove(t); _ = CheckHomeAndBed(t); continue; }
            t.Teleport = false;
            t.Due = core.Step + HomeSettle;
            if (FindVillager(t.Key, t.NpcId, null) is not { } v) { Log.Warn($"sidekick: {Name(t.Key)} is not in this world; not sent home"); continue; }
            // His own saved home: the game's Reset puts him there and sets home to where it already was.
            var to = t.Home!.ToPosition();
            try
            {
                v.Teleport(to);
                Log.Info($"sidekick: {Name(t.Key)} is home at {to}");
            }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
            {
                Log.Warn($"sidekick: {Name(t.Key)}: Teleport home refused: {ex.Message}");
            }
        }
    }

    // Back home: his home and bed should be as he left them. Either one changed is a Kiln regression (Follow and holds
    // keep both since 0.2.0-dev.31.32), so it is put back and logged as a warning. A destroyed bed leaves him homeless,
    // and another villager's bed is never taken; a bed he has now (the game's or a player's pick) stays.
    async Task CheckHomeAndBed(HomeTrip t)
    {
        if (t.Home is { } saved && FindVillager(t.Key, t.NpcId, null) is { } v && v.Home is { } now
            && now.DistanceTo(saved.ToPosition()) > HomeMatch)
        {
            Log.Warn($"sidekick: {Name(t.Key)}'s home moved to {Spot.Of(now)} while out (left from {saved}); a Kiln regression: putting it back");
            try
            {
                // He stays where he stands; only the home field goes back (before the bed: the bed must be near it).
                var r = await v.SetHome(saved.ToPosition());
                if (!r.Ok) Log.Warn($"sidekick: {Name(t.Key)}'s home not put back: {r.Reason}");
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException)
            {
                Log.Warn($"sidekick: {Name(t.Key)}'s home not put back: {ex.Message}");
            }
        }
        if (t.Bed is not { } bedAt) { Log.Info($"sidekick: {Name(t.Key)} had no bed when they left"); return; }
        var id = new SurvivorId(t.NpcId);
        try
        {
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
            // The server's own repair: the bed was this villager's and is free.
            var r = await Survivors.AssignBed(id, bed, SurvivorAssignmentOptions.Trusted);
            if (r.Ok) Log.Info($"sidekick: {Name(t.Key)} has their bed back ({r.Completion})");
            else Log.Warn($"sidekick: {Name(t.Key)}'s bed not given back: {r.Reason}");
        }
        catch (Exception ex) when (ex is ArgumentException or KilnUnavailableException)
        {
            Log.Warn($"sidekick: {Name(t.Key)}'s bed not checked: {ex.Message}");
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
                hooked = true;
            }
            catch (Exception ex) when (ex is KilnUnavailableException or NotSupportedException)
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
            if (present.Values.FirstOrDefault(x => x.Key == who) is { Player: not null } here) arrived[who] = (here.Player, core.Step + ArriveWindow);
            else if (rec.Mode != SidekickMode.Home) ownerGone.TryAdd(rec.Villager, core.Step);
        }
    }

    // The events stay subscribed across a client's worlds; only a world this instance runs has Sidekicks (a joined
    // world has no server side here).
    void Arrived(Player p)
    {
        if (!core.Started) return;
        var who = PlayerKey(p);
        present[p.Entity] = (who, p);
        if (!State.Sidekicks.TryGetValue(who, out var rec)) return;
        ownerGone.Remove(rec.Villager);
        arrived[who] = (p, core.Step + ArriveWindow);
    }

    void Gone(Player p)
    {
        if (!core.Started) return;
        if (!present.Remove(p.Entity, out var gone)) return;
        var who = gone.Key;
        arrived.Remove(who);
        // Their entity is gone: their role buff can't be taken off now (the keeper's buff time bounds it).
        roleBuffs.Remove(who);
        core.Buffs.Gone(p.Entity);
        if (State.Sidekicks.TryGetValue(who, out var rec) && rec.Mode != SidekickMode.Home) ownerGone.TryAdd(rec.Villager, core.Step);
    }

    // Their player is back (a reconnect, a reload, or here when the core started). Neither a Follow nor a hold is
    // saved with the world, and a Follow ends when its player's entity goes, so both are set again.
    void Back(Player p, SidekickRecord rec, Villager v)
    {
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

    // ---- Every second: timers only (the trips home, the wait for an arrived player's Sidekick, the grace).

    public void Tick()
    {
        if (trips.Count > 0) Trips();
        Escorts();
        if (core.Step % (2 * Second) == 0) Roles();
        if (arrived.Count == 0 && ownerGone.Count == 0 || core.Step % (2 * Second) != 0) return;
        List<Villager> all;
        try { all = Villagers.List().ToList(); }
        catch (KilnUnavailableException) { return; }

        foreach (var (who, (p, until)) in arrived.ToList())
        {
            if (!State.Sidekicks.TryGetValue(who, out var rec) || trips.Any(t => t.Key == rec.Villager)) { arrived.Remove(who); continue; }
            // Not in the world yet: a hosted world gets its villagers when its player arrives.
            if (Pick(all, rec.Villager, rec.NpcId, null) is not { } v)
            {
                if (core.Step >= until) { arrived.Remove(who); Log.Info($"sidekick: {Name(rec.Villager)} did not turn up for {p.Name}"); }
                continue;
            }
            arrived.Remove(who);
            Back(p, rec, v);
        }

        foreach (var (key, since) in ownerGone.ToList())
        {
            if (core.Step - since < OwnerGrace) continue;
            if (OwnerOf(key) is not { } o || o.Rec.Mode == SidekickMode.Home) { ownerGone.Remove(key); continue; }
            // Not in the world now: he goes home once he is.
            if (Pick(all, key, o.Rec.NpcId, null) is not { } v) continue;
            // Their player left: home, with the bed, so the base keeps working; still theirs. Kiln ended an escort when
            // they left; any fight of ours that is left ends too.
            ownerGone.Remove(key);
            StandDown(v);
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

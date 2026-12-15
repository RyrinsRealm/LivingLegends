using System.Collections.Concurrent;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Living Legends core: chapter loading, greetings/idle/farewell lines in the game's own bubble, a per-world state, the
// job hook (a villager works at a station of his trade while it runs), Sidekicks and Vanguards, an Options window with a
// switch per system, and the test commands from docs/TEST-M0.md and docs/TEST-M1.md.
public sealed partial class LivingLegendsMod : Mod
{
    public const string Id = "living-legends";
    const string OwnerKey = "living-legends.owner";
    // Living Larder's hunger greetings use priority 10; ours sit under them, so a hungry villager still says so.
    const int SpeechPriority = 5;
    const ulong StepsPerSecond = 60;
    internal const double TalkRange = 12;

    internal LegendState State { get; private set; } = new();
    // Running a world whose data is loaded. A hosted world starts about 10 s before the game loads its data, and what is
    // written to WorldData before then is lost (Saves.WorldDataReady).
    internal bool Ready => started && worldData;
    // Running a world, its data loaded or not yet.
    internal bool Started => started;
    internal Chapters Chapters => chapters;
    // The simulation clock advances 60 units per second even when the server steps at 24 Hz.
    internal ulong Step { get; private set; }
    ulong previousClock;
    internal bool Crossed(ulong interval) => previousClock / interval != Step / interval;
    internal Logger ModLog => Log;
    // The buffs the core keeps on players (Vanguards' auras, Sidekicks' role buffs).
    internal PlayerBuffs Buffs { get; private set; } = null!;

    const string Idle = "Living Legends is idle; kiln.log says why.";

    ModConfig<LegendsConfig> config = null!;
    // The Options window exists only where there is a game client to draw on. Its changes run on the tick thread.
    OptionsWindow? options;
    readonly ConcurrentQueue<Action> uiChanges = new();
    // The talk-menu topics that start a Sidekick or post a Vanguard read these.
    internal bool SidekicksOn => config.Value.Sidekicks;
    internal bool VanguardsOn => config.Value.Vanguards;

    Chapters chapters = new();
    Sidekicks sidekicks = null!;
    Vanguards vanguards = null!;
    // This instance runs the world: from ServerStarted to ServerStopping. A side "both" mod stays loaded across a
    // client's hosted worlds and into a joined one, where there is no server world and the server calls throw.
    bool started;
    bool worldData;
    bool speechOn;
    readonly string instanceId = Guid.NewGuid().ToString("n");

    // Greetings we replaced: when each villager next gets a new one, whether it names a player, and which player.
    readonly Dictionary<EntityId, (ulong Until, bool Named, EntityId For)> greetingUntil = new();
    // When each villager may say an idle line again.
    readonly Dictionary<EntityId, ulong> idleAt = new();
    // A player who talked to a villager: say a farewell when they walk away, until this time on the clock. One per villager and
    // player, so a second player talking to him doesn't take the first one's farewell.
    readonly Dictionary<(EntityId Npc, EntityId Player), ulong> farewellOwed = new();
    readonly Dictionary<EntityId, Job> working = new();

    // A villager at a station: where he stood before, the station, where it stands, the spot he walks to and the spots
    // tried (a bit each), when he goes back, the player whose station it is, his closest approach to the spot, where he
    // stood when he last made progress and when, whether he has stopped walking, and a taught route: its path points,
    // the one he is walking to (Route.Length once he is on the last leg) and his work spot at the end of it.
    readonly record struct Job(WorldPosition From, EntityId Station, WorldPosition At, WorldPosition Spot, int Tried,
        ulong Until, EntityId By, double Closest, WorldPosition Anchor, ulong GainedAt, bool Settled,
        WorldPosition[] Route, int Leg, WorldPosition Goal);

    public override void OnLoad()
    {
        Legends.Core = this;
        config = Config.Register<LegendsConfig>();
        Buffs = new PlayerBuffs(this);
        sidekicks = new Sidekicks(this);
        sidekicks.Register();
        vanguards = new Vanguards(this);
        vanguards.Register();
        WatchBaseChanges();
        Context.Tick.Pre += OnPre;
        // A hot reload loads this instance into a running world, after its ServerStarted.
        if (Lifecycle.IsServerRunning) Start();
    }

    // Kiln ends the mod's buff grants with it (core/PlayerBuffs.cs). The player and villager handlers of a running
    // world go here as at its stop.
    public override void OnUnload()
    {
        if (started)
        {
            sidekicks.Reset();
            vanguards.Reset();
        }
        ClearGreetings();
        ReleaseWorld();
        if (Legends.Core == this) Legends.Core = null;
    }

    [Subscribe]
    void OnWorldLoaded(WorldLoadedEvent e)
    {
        if (started) LoadState();
        else if (Lifecycle.IsServerRunning) Start();
    }

    void LoadState()
    {
        State = WorldData.Get<LegendState>("legends");
        worldData = true;
        Log.Info($"world data: side {State.Side}, {State.Flags.Count} flags, {State.Sidekicks.Count} Sidekick(s), {State.VanguardPosts.Count} Vanguard(s)");
        // Sidekicks and Vanguards start with the world's data: who is out or posted, and whose player is here.
        if (started)
        {
            sidekicks.Start();
            vanguards.Start();
        }
    }

    void ReleaseWorld()
    {
        if (AppDomain.CurrentDomain.GetData(OwnerKey) as string == instanceId) AppDomain.CurrentDomain.SetData(OwnerKey, null);
    }

    [Subscribe]
    void OnServerStarted(ServerStartedEvent e) => Start();

    // A client's hosted world ends (to the menu, or to join another world): the next world is another one, with its own
    // data, and entity ids repeat between worlds.
    [Subscribe]
    void OnServerStopping(ServerStoppingEvent e)
    {
        ClearGreetings();
        if (Ready) vanguards.WorldStopping();
        started = worldData = false;
        State = new();
        idleAt.Clear();
        farewellOwed.Clear();
        working.Clear();
        stationTest = null;
        testFollowers.Clear();
        routeDraft.Clear();
        sidekicks.Reset();
        vanguards.Reset();
        Buffs.Reset();
        ReleaseWorld();
    }

    void Start()
    {
        if (started) return;
        // Kiln loads a mod once per process, so a second owner means a second copy of the core in another folder.
        if (AppDomain.CurrentDomain.GetData(OwnerKey) is string other && other != instanceId)
        {
            Log.Warn("idle: another Living Legends instance already runs this world");
            return;
        }
        if (!Villagers.Available || !Players.Available || !Saves.Available)
        {
            Log.Warn($"idle: required server services available: villagers={Villagers.Available}, players={Players.Available}, saves={Saves.Available}");
            return;
        }
        AppDomain.CurrentDomain.SetData(OwnerKey, instanceId);
        started = true;
        // A dedicated server's data is open from the start; a hosted world's comes with WorldLoadedEvent.
        if (Saves.WorldDataReady) LoadState();
        else Log.Info("waiting for the game to load the world's data");
        // Not Npcs.Available: it is false on a dedicated server, which has no bubbles of its own but still sends every Say
        // and Replace to its Kiln clients (Kiln's npc-speech.md, "Where it shows"). A refused call turns speech off below.
        speechOn = true;
        LoadChapters();
        if (Ui.Available) OpenUi();
        var c = config.Value;
        Log.Info($"started; speech in the game's bubble, lines {OnOff(c.Lines)}, jobs {OnOff(c.Jobs)}, "
                 + $"sidekicks {OnOff(c.Sidekicks)}, vanguards {OnOff(c.Vanguards)}, holds {OnOff(Villagers.CanHold)}");
    }

    static string OnOff(bool on) => on ? "on" : "off";

    // F8 (Living Larder has F6, Kiln's creative panel F7) and an entry in the pause menu. Once per game: the window
    // outlives a world.
    void OpenUi()
    {
        if (options is not null) return;
        try
        {
            options = new OptionsWindow(this, uiChanges);
            KeyBindings.Register("living-legends.options", "F8", options.Toggle, "Living Legends options", "Living Legends");
            Ui.Menus.Add(MenuLocation.PauseMenu, "Living Legends", options.Open);
            ShowOptions("Changes are saved at once.");
            Log.Info("options window ready (F8, or Living Legends in the pause menu)");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"no options window: {ex.Message}");
        }
    }

    void ShowOptions(string saved)
    {
        var c = config.Value;
        options?.Show(new OptionsView(c.Lines, c.Jobs, c.Sidekicks, c.Vanguards, saved));
    }

    // From the Options window, on the tick thread. Null leaves a switch as it is.
    internal void SetSystem(bool? lines = null, bool? jobs = null, bool? sidekicks = null, bool? vanguards = null)
    {
        var c = config.Value;
        if (lines is { } l)
        {
            c.Lines = l;
            if (!l) ClearGreetings();
        }
        if (jobs is { } j)
        {
            c.Jobs = j;
            if (!j) SendEveryoneBack();
        }
        if (sidekicks is { } s) c.Sidekicks = s;
        if (vanguards is { } v) c.Vanguards = v;
        config.Save();
        ShowOptions(config.LastWriteError is { } e ? $"Not saved: {e}" : "Changes are saved at once.");
        Log.Info($"options: lines {OnOff(c.Lines)}, jobs {OnOff(c.Jobs)}, sidekicks {OnOff(c.Sidekicks)}, vanguards {OnOff(c.Vanguards)}");
    }

    [Subscribe]
    void OnModReloaded(ModReloadedEvent e)
    {
        // A hot reload starts the core before its dependent chapters have loaded again.
        if (started && (e.Id == Id || e.Cascade.Contains(Id) ||
            Mods.All.Any(m => m.Id == e.Id && m.Dependencies.Any(d => d.Id == Id)))) LoadChapters();
    }

    void LoadChapters()
    {
        chapters = Chapters.Load(Id);
        foreach (var l in chapters.Loaded) Log.Info($"chapter: {l}");
        foreach (var p in chapters.Problems) Log.Warn($"chapter problem: {p}");
        ClearGreetings();
        if (!Ready) return;
        vanguards.ChaptersChanged();
        sidekicks.ChaptersChanged();
    }

    void OnPre(in TickInfo tick)
    {
        while (uiChanges.TryDequeue(out var change)) change();
        previousClock = Step;
        Step += tick.ClockDelta;
        if (Ready) Watch();
        if (Ready && Crossed(StepsPerSecond))
        {
            sidekicks.Tick();
            vanguards.Tick();
            Buffs.Tick();
        }
        if (!Ready || !Crossed(2 * StepsPerSecond)) return;
        List<Villager> all;
        try { all = Villagers.List().ToList(); }
        catch (KilnUnavailableException) { return; }
        var players = new List<(Player P, WorldPosition At)>();
        foreach (var p in Players.All)
            if (PosOf(p) is { } pp) players.Add((p, pp));
        // Jobs end on time with nobody in the world too (#40).
        BackFromWork(all);
        if (players.Count == 0) return;
        if (!config.Value.Lines) return;

        foreach (var v in all)
        {
            if (v.Position is not { } at || VillagerKeys.KeyOf(v.NpcId) is not { } key) continue;
            if (!chapters.Villagers.TryGetValue(key, out var lines)) continue;
            var near = players.Where(x => x.At.DistanceTo(at) <= TalkRange).OrderBy(x => x.At.DistanceTo(at)).ToList();
            if (near.Count == 0) continue;
            KeepGreeting(v, lines, near[0].P, near.Count > 1);
            MaybeIdle(v, lines, near[0].P, near.Count > 1);
        }
        Farewells(all, players);
    }

    // Player.Position is the step's snapshot and is null when Kiln doesn't know it. PositionOf reads it live on the
    // tick thread. The snapshot was null for the host of a solo world.
    internal static WorldPosition? PosOf(Player p)
    {
        try { return Players.PositionOf(p.Entity) ?? p.Position; }
        catch (KilnUnavailableException) { return p.Position; }
    }

    // ---- Lines

    // The lines that apply now: the base lists plus every `when` block whose condition holds.
    IEnumerable<string> Pool(VillagerLines v, Func<WhenLines, List<string>> pick, List<string> plain) =>
        plain.Concat(v.When.Where(w => Holds(w.If)).SelectMany(pick));

    bool Holds(string cond)
    {
        cond = cond.Trim();
        if (cond.StartsWith("side:")) return State.Side == cond[5..];
        if (cond.StartsWith("!flag:")) return !State.Flags.Contains(cond[6..]);
        if (cond.StartsWith("flag:")) return State.Flags.Contains(cond[5..]);
        return false;
    }

    internal static string Fill(string line, Player p) => line.Replace("{player}", p.Name ?? "Flameborn");

    // A bubble is one per villager, and every player near him sees it: with more than one player in talk range, a line
    // that names one of them is wrong for the others.
    internal static bool Names(string line) => line.Contains("{player}", StringComparison.Ordinal);

    static string? PickOne(IEnumerable<string> pool)
    {
        var list = pool as IList<string> ?? pool.ToList();
        return list.Count == 0 ? null : list[Random.Shared.Next(list.Count)];
    }

    // crowd: more than one player in talk range. Then only lines without {player}; with none, the game's own greeting
    // this round. A greeting that names a player is picked again as soon as a second player comes near.
    void KeepGreeting(Villager v, VillagerLines lines, Player p, bool crowd)
    {
        if (!speechOn) return;
        var have = greetingUntil.TryGetValue(v.Entity, out var g);
        // A greeting naming a player is picked again when a crowd gathers or another player is now the nearest (#40).
        var named = have && g.Named && (crowd || g.For != p.Entity);
        if (have && Step < g.Until && !named) return;
        try
        {
            if (PickOne(Pool(v: lines, w => w.Greetings, lines.Greetings).Where(l => !crowd || !Names(l))) is not { } line)
            {
                if (named) { Npcs.Speech(v.Entity).Clear(); greetingUntil.Remove(v.Entity); }
                return;
            }
            if (!Npcs.CanSpeak(v.Entity)) return;
            var s = Npcs.Speech(v.Entity);
            s.Priority = SpeechPriority;
            var r = s.Replace(Fill(line, p));
            if (!r.Ok)
            {
                // Tried again in 10 s rather than left unsaid for the whole 45 (#40).
                Log.Warn($"greeting refused for {VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId)!)}: {r.Reason}");
                greetingUntil[v.Entity] = (Step + 10 * StepsPerSecond, false, p.Entity);
                return;
            }
            greetingUntil[v.Entity] = (Step + 45 * StepsPerSecond, Names(line), p.Entity);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException)
        {
            Log.Warn($"greeting failed: {ex.Message}; greetings off this session");
            speechOn = false;
        }
    }

    void ClearGreetings()
    {
        foreach (var npc in greetingUntil.Keys)
        {
            try { Npcs.Speech(npc).Clear(); }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException) { }
        }
        greetingUntil.Clear();
    }

    void MaybeIdle(Villager v, VillagerLines lines, Player p, bool crowd)
    {
        if (idleAt.TryGetValue(v.Entity, out var at) && Step < at) return;
        idleAt[v.Entity] = Step + (ulong)Random.Shared.Next(60, 150) * StepsPerSecond;
        if (Random.Shared.NextDouble() > 0.4) return;
        // Now and then a line about a neighbour who is in the same base.
        IEnumerable<string> pool = Pool(lines, w => w.Idle, lines.Idle);
        if (lines.About.Count > 0 && Random.Shared.NextDouble() < 0.3)
        {
            // Same base only: two villagers 40 m apart can live in neighbouring bases (#40).
            var home = BaseOf(v.Entity);
            var here = Villagers.List().Where(o => o.Entity != v.Entity && o.Position is { } op && v.Position is { } vp && op.DistanceTo(vp) < 40
                                                   && BaseOf(o.Entity) == home)
                .Select(o => VillagerKeys.KeyOf(o.NpcId)).Where(k => k is not null && lines.About.ContainsKey(k)).ToList();
            if (here.Count > 0) pool = lines.About[here[Random.Shared.Next(here.Count)]!];
        }
        if (PickOne(pool.Where(l => !crowd || !Names(l))) is { } line) Say(v, Fill(line, p), p);
    }

    static BaseId? BaseOf(EntityId e)
    {
        try { return Bases.Of(e)?.Id; }
        catch (KilnUnavailableException) { return null; }
    }

    [Subscribe]
    void OnInteract(InteractEvent e)
    {
        if (!Ready || !e.ByPlayer) return;
        var v = Villagers.Of(e.Host);
        if (v is not null)
        {
            // Talking to a villager: a farewell is owed when the player walks off within a minute.
            farewellOwed[(v.Entity, e.Guest)] = Step + 60 * StepsPerSecond;
            return;
        }
        // Opening a station is only the `legends test station` trigger. A job starts when the station does.
        StationTest(e.Guest, e.Host, e.HostPosition);
    }

    void Farewells(List<Villager> all, List<(Player P, WorldPosition At)> players)
    {
        foreach (var (owed, until) in farewellOwed.ToList())
        {
            if (Step > until) { farewellOwed.Remove(owed); continue; }
            var v = all.FirstOrDefault(x => x.Entity == owed.Npc);
            var (p, pp) = players.FirstOrDefault(x => x.P.Entity == owed.Player);
            if (v?.Position is not { } vp || p is null) continue;
            if (pp.DistanceTo(vp) < 8) continue;
            farewellOwed.Remove(owed);
            if (VillagerKeys.KeyOf(v.NpcId) is { } key && chapters.Villagers.TryGetValue(key, out var lines)
                && PickOne(Pool(lines, w => w.Farewells, lines.Farewells)) is { } line)
                Say(v, Fill(line, p), p);
        }
    }

    // A Sidekick or Vanguard took this villager: no walk back from a job (a GoTo ends Follow), no farewell as they leave.
    // True when he was at a job: its hold at the station still holds him, so the caller releases it.
    internal bool ClaimVillager(EntityId npc)
    {
        foreach (var owed in farewellOwed.Keys.Where(k => k.Npc == npc).ToList()) farewellOwed.Remove(owed);
        return working.Remove(npc);
    }

    internal bool Say(Villager v, string line, Player listener)
    {
        var why = "speech is off";
        if (speechOn)
        {
            try
            {
                var r = Npcs.Say(v.Entity, line, TimeSpan.FromSeconds(6));
                if (r.Ok) return true;
                why = r.Reason ?? "refused";
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException) { why = ex.Message; }
        }
        // No chat fallback: nobody sees chat in a solo world (#9), and a notice per idle line would bury real ones.
        var key = VillagerKeys.KeyOf(v.NpcId);
        Log.Info($"unsaid ({(key is null ? "villager" : VillagerKeys.NameOf(key))} to {listener.Name}, {why}): {line}");
        return false;
    }

    // Legends.Say: the copy of that villager nearest to any player, within 40 m, speaks to that player.
    internal bool SayAs(string key, string line)
    {
        if (!Ready) return false;
        List<Villager> all;
        try { all = Villagers.List().Where(v => v.Position is not null && VillagerKeys.KeyOf(v.NpcId) == key).ToList(); }
        catch (KilnUnavailableException) { return false; }
        (Villager V, Player P, double D)? best = null;
        foreach (var p in Players.All)
        {
            if (PosOf(p) is not { } pp) continue;
            foreach (var v in all)
            {
                var d = v.Position!.Value.DistanceTo(pp);
                if (d < 40 && (best is null || d < best.Value.D)) best = (v, p, d);
            }
        }
        return best is { } b && Say(b.V, Fill(line, b.P), b.P);
    }

    // ---- Jobs: when a station of his trade starts near a player, the villager walks over and works there while it runs.

    // Villagers only find their way where the game keeps a path grid, which is near players, so a station far from
    // everyone starts and stops on its own.
    const double JobNoticeRange = 30;
    // A station that runs for longer than this lets him go back to his own day.
    static readonly TimeSpan LongestShift = TimeSpan.FromMinutes(10);

    readonly HashSet<string> seenStations = new();

    // A cycle a player starts, one the game starts when materials arrive, and one a mod starts all post this. Back-to-back
    // cycles stay Running and post nothing between them (Kiln's stations.md, "A villager at a station").
    [Subscribe]
    void OnStationState(StationStateChangedEvent e)
    {
        if (!Ready) return;
        if (e.After == StationState.Running && e.Before != StationState.Running) StationStarted(e.Station, e.Player);
        else if (e.Before == StationState.Running && e.After != StationState.Running) StationStopped(e.Station, e.After);
    }

    void StationStarted(EntityId station, EntityId? pressedBy)
    {
        if (ReadStation(station) is not { } s) return;
        var template = (s.Template ?? "").ToLowerInvariant();
        // Chapter authors match stations by this name; the log is where they find it.
        if (seenStations.Add(template)) Log.Info($"station started: template '{s.Template}'");
        var trade = chapters.Villagers.Where(kv => kv.Value.Job is { } j && j.Stations.Any(w => template.Contains(w.ToLowerInvariant())))
            .ToDictionary(kv => kv.Key, kv => kv.Value.Job!);
        if (trade.Count == 0) return;
        // Every start of a station somebody works at is logged with what came of it: "he didn't come" is otherwise
        // invisible.
        var what = $"job: {s.Template} at {s.Position} started";
        if (!config.Value.Jobs) { Log.Info($"{what}; jobs are off"); return; }
        // Still there from the cycle that just ended: he carries on where he stands, whether a player is near or not.
        // Once at work he sees the batch through (Marshall, 2026-11-29); only starting a job needs someone near.
        foreach (var (npc, w) in working.ToList())
        {
            if (w.Station != station) continue;
            working[npc] = w with { Until = Step + (ulong)LongestShift.TotalSeconds * StepsPerSecond };
            // His hold runs from when it was given, so it is given again for the new shift.
            try { Villagers.List().FirstOrDefault(x => x.Entity == npc)?.HoldAt(w.Spot, LongestShift); }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException) { }
            Log.Info($"{what}; the worker already there stays");
            return;
        }
        if ((pressedBy ?? NearestPlayer(s.Position)) is not { } by) { Log.Info($"{what}; nobody within {JobNoticeRange} m"); return; }
        Villager? worker = null;
        var skipped = new List<string>();
        foreach (var v in Villagers.List())
        {
            if (VillagerKeys.KeyOf(v.NpcId) is not { } k || !trade.TryGetValue(k, out var job)) continue;
            var name = VillagerKeys.NameOf(k);
            if (v.Position is not { } vp) { skipped.Add($"{name}: no position"); continue; }
            var d = vp.DistanceTo(s.Position);
            if (OnDuty(v.NpcId)) skipped.Add($"{name}: a Sidekick or Vanguard");
            else if (v.IsFollowing) skipped.Add($"{name}: following someone");
            // A hold doesn't wake a sleeper (m1.8 night test): he stayed in bed while it walked nobody to the station.
            // Asleep, he sleeps on and the station runs without him.
            else if (Asleep(v)) skipped.Add($"{name}: asleep");
            else if (AtWorkFor(v, by, station)) skipped.Add($"{name}: working for another player");
            else if (d > job.Range) skipped.Add($"{name}: {d:0} m away, range {job.Range}");
            else if (worker?.Position is not { } wp || d < wp.DistanceTo(s.Position)) worker = v;
        }
        if (worker is null)
        {
            Log.Info($"{what}; nobody sent ({(skipped.Count == 0 ? "no villager of that trade in the world" : string.Join("; ", skipped))})");
            return;
        }
        SendToWork(worker, station, s.Position, LongestShift, by);
    }

    // A few seconds' grace: the next cycle of a batch often starts right after, and he should stay put for it rather
    // than walk off and be sent back to a different side.
    void StationStopped(EntityId station, StationState now)
    {
        foreach (var (npc, w) in working.ToList())
        {
            if (w.Station != station) continue;
            working[npc] = w with { Until = Math.Min(w.Until, Step + 4 * StepsPerSecond) };
            Log.Info($"job: station at {w.At} stopped ({now}); its worker leaves in 4 s unless it starts again");
        }
    }

    static bool Asleep(Villager v)
    {
        try { return v.State == VillagerState.Sleep; }
        catch (KilnUnavailableException) { return false; }
    }

    static StationInfo? ReadStation(EntityId station)
    {
        try { return Stations.Available && Stations.IsStation(station) ? Stations.Read(station) : null; }
        catch (KilnUnavailableException) { return null; }
    }

    static EntityId? NearestPlayer(WorldPosition at)
    {
        (EntityId Who, double D)? best = null;
        foreach (var p in Players.All)
        {
            if (PosOf(p) is not { } pp) continue;
            var d = pp.DistanceTo(at);
            if (d <= JobNoticeRange && (best is null || d < best.Value.D)) best = (p.Entity, d);
        }
        return best?.Who;
    }

    // `legends test station`: the next station the player who armed it opens gets the chosen villager for 60 s.
    void StationTest(EntityId user, EntityId station, WorldPosition? where)
    {
        if (stationTest is not { } test || (test.By != EntityId.None && test.By != user)) return;
        if (Step > test.Until)
        {
            stationTest = null;
            return;
        }
        if (ReadStation(station) is not { } s) return;
        stationTest = null;
        var at = where ?? s.Position;
        var who = Villagers.List()
            .Where(v => v.Position is not null && !OnDuty(v.NpcId) && (test.Key.Length == 0 || VillagerKeys.KeyOf(v.NpcId) == test.Key))
            .OrderBy(v => v.Position!.Value.DistanceTo(at)).FirstOrDefault();
        if (who is not null && SendToWork(who, station, at, TimeSpan.FromSeconds(60), user))
            Notify(user, $"Test: {VillagerKeys.NameOf(VillagerKeys.KeyOf(who.NpcId) ?? "?")} walks to {s.Template} and stays 60 s.");
    }

    // Places to stand by a station, nearest to him first: its four corners 1.5 m out on each axis (where he stood at the
    // Alchemy Station on m1.3), then 2.4 m out from each side, square to its facing (World.Transform's yaw). Spots 1.6 m
    // from its middle (m1.4 to m1.10) were inside the cauldron's own footprint: he got within 7 m and no closer. A side
    // against a wall can't be walked to either, so he moves on to the next spot when he stops getting closer.
    static WorldPosition[] Spots(EntityId station, WorldPosition at)
    {
        double yaw = 0;
        try { yaw = (World.Transform(station)?.YawDegrees ?? 0) * Math.PI / 180; }
        catch (KilnUnavailableException) { }
        var spots = new WorldPosition[8];
        for (var i = 0; i < 4; i++)
        {
            spots[i] = new WorldPosition(at.X + (i % 2 == 0 ? 1.5 : -1.5), at.Y, at.Z + (i < 2 ? 1.5 : -1.5));
            var a = yaw + i * Math.PI / 2;
            spots[i + 4] = new WorldPosition(at.X + 2.4 * Math.Sin(a), at.Y, at.Z + 2.4 * Math.Cos(a));
        }
        return spots;
    }

    // The untried spot nearest to where he is now; tried is a bit per spot. -1 when every spot has been tried.
    static int NearestSpot(WorldPosition[] spots, int tried, WorldPosition from)
    {
        var best = -1;
        for (var i = 0; i < spots.Length; i++)
            if ((tried & (1 << i)) == 0 && (best < 0 || spots[i].DistanceTo(from) < spots[best].DistanceTo(from))) best = i;
        return best;
    }

    // Working at another player's station that still runs: a second player's station doesn't pull him away. The same
    // player's next station does, as in a solo world.
    bool AtWorkFor(Villager v, EntityId user, EntityId station) =>
        working.TryGetValue(v.Entity, out var w) && Step < w.Until && w.By != user && w.Station != station;

    bool SendToWork(Villager v, EntityId station, WorldPosition at, TimeSpan shift, EntityId by)
    {
        try
        {
            var from = working.TryGetValue(v.Entity, out var w) ? w.From : v.Position!.Value;
            var name = VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId) ?? "?");
            // A spot a player taught stands alone: every guessed spot counts as tried, so a stall there ends the job
            // rather than wandering off to a guess.
            int tried;
            WorldPosition spot;
            WorldPosition[] route = [];
            var leg = 0;
            var info = ReadStation(station);
            if (info is not null && State.WorkSpots.TryGetValue(StationKey(info), out var taught))
            {
                spot = taught.ToPosition();
                tried = 0xFF;
                if (State.WorkRoutes.TryGetValue(StationKey(info), out var points) && points.Count > 0)
                {
                    route = points.Select(x => x.ToPosition()).ToArray();
                    leg = FirstLeg(route, spot, v.Position!.Value);
                }
            }
            else
            {
                var spots = Spots(station, at);
                var first = NearestSpot(spots, 0, v.Position!.Value);
                spot = spots[first];
                tried = 1 << first;
                if (!State.WorkSpotHintShown && by != EntityId.None)
                {
                    State.WorkSpotHintShown = true;
                    Notify(by, $"{name} guesses where to stand at the {info?.DisplayName ?? "station"}.\nTeach him: stand there, press F8, Teach a work spot here.");
                }
            }
            // HoldAt leaves his home and bed alone (Stay used to make the spot his home, #6) and walks him back
            // whenever his routine pulls him more than 4 m off.
            var goal = spot;
            if (leg < route.Length) spot = route[leg];
            v.HoldAt(spot, shift);
            // GainedAt starts 15 s ahead: getting up from a bench or out of bed, or turning round, can take that long
            // before he gains a step (m1.16: given up on 10 s after a time jump woke him).
            working[v.Entity] = new Job(from, station, at, spot, tried, Step + (ulong)shift.TotalSeconds * StepsPerSecond, by,
                double.MaxValue, v.Position!.Value, Step + 15 * StepsPerSecond, false, route, leg, goal);
            Log.Info($"job: {name} works at the station at {at}, standing at {goal}{(tried == 0xFF ? " (taught)" : "")}"
                     + (leg < route.Length ? $", by way of path point {leg + 1} of {route.Length}" : ""));
            return true;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"job: HoldAt refused: {ex.Message}");
            return false;
        }
    }

    // Where a taught spot lies in the station's own frame: ahead along its facing, to its right, and up, in metres. One
    // line per teach; collected from kiln.log, they become the per-template "front centre" table that later stands in
    // when nobody has taught a station.
    void LogStationOffset(StationInfo s, WorldPosition here)
    {
        double yaw;
        try { yaw = World.Transform(s.Entity)?.YawDegrees ?? double.NaN; }
        catch (KilnUnavailableException) { yaw = double.NaN; }
        var dx = here.X - s.Position.X;
        var dz = here.Z - s.Position.Z;
        var up = here.Y - s.Position.Y;
        if (double.IsNaN(yaw))
        {
            Log.Info($"station offset: {s.Template} yaw unknown; world offset x {dx:0.00} z {dz:0.00} up {up:0.00}");
            return;
        }
        var a = yaw * Math.PI / 180;
        var ahead = dx * Math.Sin(a) + dz * Math.Cos(a);
        var right = dx * Math.Cos(a) - dz * Math.Sin(a);
        Log.Info($"station offset: {s.Template} ahead {ahead:0.00} right {right:0.00} up {up:0.00} (yaw {yaw:0})");
    }

    // Where on a taught route he starts: at point 1, unless he is already on the work spot's floor and near it (sent
    // again from beside the station, he shouldn't walk back up the stairs). Not the nearest point: from upstairs the
    // bottom of the stairs is nearer as the crow flies, and he stood on the floor above it trying to reach it (m1.21).
    static int FirstLeg(WorldPosition[] route, WorldPosition spot, WorldPosition from)
    {
        var across = Math.Sqrt(Math.Pow(from.X - spot.X, 2) + Math.Pow(from.Z - spot.Z, 2));
        return across <= 12 && Math.Abs(from.Y - spot.Y) <= 2 ? route.Length : 0;
    }

    // A station as the save knows it: its template and where it stands, to the metre. Entity ids change between loads.
    static string StationKey(StationInfo s) => $"{s.Template}@{s.Position.X:0},{s.Position.Y:0},{s.Position.Z:0}";

    // Path points added since the last work spot was taught, in order. Session only: they belong to the next spot taught.
    readonly List<Spot> routeDraft = new();

    // From the Options window, on the tick thread, for the host's player (as TeachWorkSpot).
    internal void AddPathPoint()
    {
        if (!Ready) return;
        if (Players.All.FirstOrDefault(p => PosOf(p) is not null) is not { } p || PosOf(p) is not { } here) return;
        if (routeDraft.Count == 8)
        {
            Notify(p.Entity, "Eight path points is the most. Teach the work spot at the station now.", ToastKind.Warning);
            return;
        }
        routeDraft.Add(Spot.Of(here));
        Notify(p.Entity, $"Path point {routeDraft.Count} saved. Add the next one, or teach the work spot at the station.");
        Log.Info($"work spot: path point {routeDraft.Count} at {Spot.Of(here)}");
    }

    // Unsaved points first. With none, standing near a station clears that station's saved route (on m1.23 the button
    // said "no path points" while the cauldron's route stood: once taught, points belong to the station).
    internal void ClearPathPoints()
    {
        if (!Ready) return;
        if (Players.All.FirstOrDefault(x => PosOf(x) is not null) is not { } p) return;
        if (routeDraft.Count > 0)
        {
            var n = routeDraft.Count;
            routeDraft.Clear();
            Notify(p.Entity, $"Cleared {n} unsaved path point{(n == 1 ? "" : "s")}.");
            return;
        }
        StationInfo? s;
        try { s = Stations.Nearest(p.Entity, null, 6) is { } id ? ReadStation(id) : null; }
        catch (KilnUnavailableException) { s = null; }
        if (s is not null && State.WorkRoutes.TryGetValue(StationKey(s), out var route) && route.Count > 0)
        {
            var n = route.Count;
            State.WorkRoutes.Remove(StationKey(s));
            Notify(p.Entity, $"Cleared the {s.DisplayName}'s route ({n} path point{(n == 1 ? "" : "s")}). Its worker now walks straight to his spot.");
            Log.Info($"work spot: route cleared for {StationKey(s)}");
            return;
        }
        Notify(p.Entity, s is null
            ? "No unsaved path points. To clear a station's route, stand beside the station and press it again."
            : $"The {s.DisplayName} has no route, and there are no unsaved path points.");
    }

    // From the Options window, on the tick thread. The window is drawn on the host's own game, so it acts for the
    // host's player (the first one Kiln has a position for, as in a solo world). A joined player's window would need a
    // message of its own to the server; that comes with the multiplayer pass.
    internal void TeachWorkSpot()
    {
        if (!Ready) return;
        if (Players.All.FirstOrDefault(p => PosOf(p) is not null) is not { } p || PosOf(p) is not { } here) return;
        StationInfo? s;
        try { s = Stations.Nearest(p.Entity, null, 6) is { } id ? ReadStation(id) : null; }
        catch (KilnUnavailableException) { s = null; }
        if (s is null)
        {
            Notify(p.Entity, "No station within 6 m. Stand beside one and press it again.", ToastKind.Warning);
            return;
        }
        State.WorkSpots[StationKey(s)] = Spot.Of(here);
        // Teaching a spot again without points clears the old route, so a station can go back to a straight walk.
        State.WorkRoutes[StationKey(s)] = routeDraft.ToList();
        var via = routeDraft.Count == 0 ? "" : $" by way of {routeDraft.Count} path point{(routeDraft.Count == 1 ? "" : "s")}";
        routeDraft.Clear();
        var template = (s.Template ?? "").ToLowerInvariant();
        var who = chapters.Villagers.Where(kv => kv.Value.Job is { } j && j.Stations.Any(x => template.Contains(x.ToLowerInvariant())))
            .Select(kv => VillagerKeys.NameOf(kv.Key)).ToList();
        Notify(p.Entity, who.Count == 0
            ? $"Saved for the {s.DisplayName}. Nobody's job uses it yet."
            : $"{string.Join(" and ", who)} will stand here to work the {s.DisplayName}{via}.", ToastKind.Success);
        Log.Info($"work spot: {StationKey(s)} taught at {Spot.Of(here)}{via}");
        LogStationOffset(s, here);
    }

    void BackFromWork(List<Villager> all)
    {
        foreach (var (npc, w) in working.ToList())
        {
            var v = all.FirstOrDefault(x => x.Entity == npc);
            if (v is null) { working.Remove(npc); continue; }
            if (Step < w.Until)
            {
                Settle(v, w);
                continue;
            }
            working.Remove(npc);
            Log.Info($"job: {VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId) ?? "?")} goes back to his day");
            // Released first and on its own, so a walk back the game refuses doesn't leave him held at the station (#40).
            try { v.Release(); }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
            {
                Log.Warn($"job: release refused: {ex.Message}");
            }
            try { v.GoTo(w.From); }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
            {
                Log.Warn($"job: walk back refused ({ex.Message}); his own routine takes him from here");
            }
        }
    }

    // He walks on until he is within 4 m or stops making progress: getting half a metre closer, or covering 4 m of new
    // ground. The second counts a detour (the only way down to the Alchemy Station went away from it first, and m1.18
    // gave up while he walked it); pacing back and forth on a few metres counts as neither. 8 s without progress (20 s
    // for a taught spot) means the game's walk can't get him there, so he tries the next spot. Timing it from the send
    // (m1.4) froze him 25 m short while he was still on his way.
    void Settle(Villager v, Job w)
    {
        if (w.Settled || v.Position is not { } here) return;
        var d = here.DistanceTo(w.Spot);
        // On a taught route: within 4 m of a path point (he stops about 3 m short of one, as of a work spot) (or stuck short of it) he heads for the next one, then his spot.
        if (w.Leg < w.Route.Length)
        {
            var stuck = d > 4 && !(d < w.Closest - 0.5 || here.DistanceTo(w.Anchor) > 4) && Step >= w.GainedAt + 20 * StepsPerSecond;
            if (d > 4 && !stuck)
            {
                if (d < w.Closest - 0.5 || here.DistanceTo(w.Anchor) > 4)
                    working[v.Entity] = w with { Closest = Math.Min(d, w.Closest), Anchor = here, GainedAt = Math.Max(w.GainedAt, Step) };
                return;
            }
            var nextLeg = w.Leg + 1;
            var target = nextLeg < w.Route.Length ? w.Route[nextLeg] : w.Goal;
            try { v.HoldAt(target, TimeSpan.FromSeconds((w.Until - Step) / (double)StepsPerSecond)); }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException) { return; }
            working[v.Entity] = w with { Leg = nextLeg, Spot = target, Closest = double.MaxValue, Anchor = here, GainedAt = Step + 5 * StepsPerSecond };
            Log.Info($"job: {VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId) ?? "?")} {(stuck ? $"stuck {d:0} m short of" : "reached")} path point {w.Leg + 1}; "
                     + (nextLeg < w.Route.Length ? $"on to point {nextLeg + 1}" : "on to his work spot"));
            return;
        }
        if (d <= 4)
        {
            working[v.Entity] = w with { Settled = true };
            return;
        }
        if (d < w.Closest - 0.5 || here.DistanceTo(w.Anchor) > 4)
        {
            working[v.Entity] = w with { Closest = Math.Min(d, w.Closest), Anchor = here, GainedAt = Math.Max(w.GainedAt, Step) };
            return;
        }
        // A taught spot is known to be walkable, so he gets longer before it is given up on.
        if (Step < w.GainedAt + (w.Tried == 0xFF ? 20u : 8u) * StepsPerSecond) return;
        var name = VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId) ?? "?");
        var left = TimeSpan.FromSeconds((w.Until - Step) / (double)StepsPerSecond);
        var spots = Spots(w.Station, w.At);
        var next = NearestSpot(spots, w.Tried, here);
        try
        {
            // Already beside it, on its floor: that's working at it, so he stays there. On m1.11 he came within 5 m,
            // was sent on to the next spot and wandered off to the stairs.
            if (Math.Sqrt(Math.Pow(here.X - w.At.X, 2) + Math.Pow(here.Z - w.At.Z, 2)) <= 6 && Math.Abs(here.Y - w.At.Y) <= 2)
            {
                v.HoldAt(here, left);
                working[v.Entity] = w with { Spot = here, Settled = true };
                Log.Info($"job: {name} stopped {d:0} m from his spot but beside the station; works from {here}");
                return;
            }
            if (next >= 0)
            {
                v.HoldAt(spots[next], left);
                working[v.Entity] = w with { Spot = spots[next], Tried = w.Tried | 1 << next, Closest = double.MaxValue, Anchor = here, GainedAt = Step };
                Log.Info($"job: {name} stopped getting closer {d:0} m out; tries {spots[next]}");
                return;
            }
            // Every spot tried and never beside it (on the stairs, m1.10): back to his day rather than stand somewhere odd.
            working.Remove(v.Entity);
            v.Release();
            v.GoTo(w.From);
            Log.Info($"job: {name} can't get beside the station (stuck {d:0} m from his spot, at {here}); goes back to his day");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            working[v.Entity] = w with { Settled = true };
        }
    }

    // Jobs switched off: everyone at a station walks back on the next pass.
    void SendEveryoneBack()
    {
        foreach (var (npc, w) in working.ToList())
            working[npc] = w with { Until = 0 };
    }

    // Something for one player to read now: a toast on the host's screen or a joined Kiln player's, nothing in chat.
    void Notify(EntityId player, string text, ToastKind kind = ToastKind.Info)
    {
        try
        {
            var r = Notices.Show(player, text, kind, 6, false);
            if (!r.Ok) Log.Info($"notice not shown ({r.Reason}): {text}");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Info($"notice not shown ({ex.Message}): {text}");
        }
    }

    // ---- Commands

    [Command("legends status", Description = "Living Legends: chapters, side, flags")]
    string Status(CommandContext c) =>
        !Ready ? Idle
        : $"side {State.Side}; flags: {(State.Flags.Count == 0 ? "none" : string.Join(", ", State.Flags))}\n"
          + $"chapters: {(chapters.Loaded.Count == 0 ? "none" : string.Join("; ", chapters.Loaded))}"
          + (chapters.Problems.Count == 0 ? "" : $"\nproblems: {string.Join("; ", chapters.Problems)}");

    [Command("legends villagers", Description = "Every villager key chapters can use, and whether lines are loaded")]
    string ListVillagers(CommandContext c) => string.Join("\n", VillagerKeys.Names.OrderBy(n => n.Value)
        .Select(n => $"{n.Key} = {n.Value}{(chapters.Villagers.TryGetValue(n.Key, out var l) ? $" ({l.Greetings.Count + l.Idle.Count + l.Farewells.Count} lines{(l.Job is null ? "" : ", job")})" : "")}"));

    [Command("legends lines", Description = "The lines loaded for one villager: legends lines <key>")]
    string ShowLines(CommandContext c, [Greedy] string text = "")
    {
        var key = text.Trim();
        if (!chapters.Villagers.TryGetValue(key, out var l)) return $"No lines for '{key}'. Try legends villagers.";
        return $"{VillagerKeys.NameOf(key)}: {l.Greetings.Count} greetings, {l.Idle.Count} idle, {l.Farewells.Count} farewells, "
               + $"{l.About.Values.Sum(a => a.Count)} about others, {l.When.Count} conditional sets{(l.Job is null ? "" : $", job at {string.Join("/", l.Job.Stations)}")}";
    }

    [Command("legends reload", Description = "Read every chapter's legends/*.json again", Permission = CommandPermission.Admin)]
    string Reload(CommandContext c) { LoadChapters(); return Status(c); }

    [Command("legends side", Description = "Test: set the feud side: legends side light|shadow|none", Permission = CommandPermission.Admin)]
    string SetSide(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        var side = text.Trim().ToLowerInvariant();
        if (side is not ("light" or "shadow" or "none")) return "Use light, shadow or none.";
        State.Side = side;
        ClearGreetings();
        return $"Side is now {side}.";
    }

    [Command("legends flag", Description = "Test: set or clear a story flag: legends flag <name> on|off", Permission = CommandPermission.Admin)]
    string Flag(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "legends flag <name> on|off";
        var on = parts.Length < 2 || parts[1] != "off";
        Legends.SetFlag(parts[0], on);
        ClearGreetings();
        return $"{parts[0]} {(on ? "on" : "off")}";
    }

    // ---- M0 experiments (docs/TEST-M0.md)

    // The villager (or the copy of one by key) nearest to this player.
    static Villager? Nearest(Player p, string key)
    {
        if (PosOf(p) is not { } at) return null;
        return Villagers.List()
            .Where(v => v.Position is not null && (key.Length == 0 || VillagerKeys.KeyOf(v.NpcId) == key))
            .OrderBy(v => v.Position!.Value.DistanceTo(at))
            .FirstOrDefault();
    }

    [Command("legends near", Description = "Villagers within 40 m of you: key, distance, and whether a chapter has lines for them")]
    string Near(CommandContext c)
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        if (PosOf(p) is not { } at) return "Kiln has no position for you yet.";
        var rows = Villagers.List()
            .Where(v => v.Position is { } vp && vp.DistanceTo(at) <= 40)
            .OrderBy(v => v.Position!.Value.DistanceTo(at))
            .Select(v =>
            {
                var key = VillagerKeys.KeyOf(v.NpcId);
                var lines = key is not null && chapters.Villagers.ContainsKey(key) ? "lines" : "no lines";
                return $"{(key is null ? $"unknown {v.NpcId:x8}" : $"{key} ({VillagerKeys.NameOf(key)})")} {v.Position!.Value.DistanceTo(at):0} m, {lines}";
            }).ToList();
        return rows.Count == 0 ? "No villagers within 40 m." : string.Join("\n", rows);
    }

    [Command("legends test follow", Description = "M0: the nearest villager (or one by key) follows you: legends test follow [key]", Permission = CommandPermission.Admin)]
    string TestFollow(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        if (Nearest(p, text.Trim()) is not { } v) return "No villager found.";
        try
        {
            // Off any station job first: its hold would keep him at the station and the follow would do nothing (m1.24).
            if (ClaimVillager(v.Entity)) v.Release();
            v.Follow(p.Entity, 4, 40);
            testFollowers.Add(v.Entity);
            return $"{VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId) ?? "?")} follows you. Walk 100 m, glide, use a waypoint. legends test stop ends it.";
        }
        catch (Exception ex) { return $"Follow refused: {ex.GetType().Name}: {ex.Message}"; }
    }

    // Who `legends test follow` set following. Only these stop: a Sidekick following his player is left alone (#40).
    readonly HashSet<EntityId> testFollowers = new();

    [Command("legends test stop", Description = "Every villager `legends test follow` set following stops", Permission = CommandPermission.Admin)]
    string TestStop(CommandContext c)
    {
        if (!Ready) return Idle;
        var n = 0;
        foreach (var v in Villagers.List().Where(v => testFollowers.Contains(v.Entity) && v.IsFollowing))
        {
            try { v.StopFollowing(); n++; }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException) { Log.Warn($"test stop: {ex.Message}"); }
        }
        testFollowers.Clear();
        return $"{n} villager(s) stopped following.";
    }

    // Armed by `legends test station`: the next station the player who armed it uses (any player's, when the server
    // console armed it) within a minute gets this villager ("" = the nearest one who isn't a Sidekick or Vanguard).
    (string Key, EntityId By, ulong Until)? stationTest;

    [Command("legends test station", Description = "M0: open any station next; the nearest villager (or one by key) walks to it and stays 60 s", Permission = CommandPermission.Admin)]
    string TestStation(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        stationTest = (text.Trim(), Caller(c)?.Entity ?? EntityId.None, Step + 60 * StepsPerSecond);
        return "Armed. Press E on any crafting station in this base within the next minute.";
    }


    // The work-spot hint shows once per world; this lets a test see it again.
    [Command("legends test hint", Description = "Shows the work-spot hint again the next time a worker has to guess", Permission = CommandPermission.Admin)]
    string TestHint(CommandContext c)
    {
        if (!Ready) return Idle;
        State.WorkSpotHintShown = false;
        return "The work-spot hint will show the next time a worker has to guess where to stand.";
    }

    // Whether the game's villagers take a speed factor at all (Kiln documents it for creatures). If they do, workers and
    // Sidekicks could keep up with a player.
    [Command("legends test speed", Description = "Sets a villager's movement speed factor: legends test speed <key> <factor> (1 = normal)", Permission = CommandPermission.Admin)]
    string TestSpeed(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !double.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out var factor) || factor <= 0 || factor > 5)
            return "legends test speed <key> <factor from 0.1 to 5>";
        if (Nearest(p, parts[0]) is not { } v) return $"No {parts[0]} found.";
        try
        {
            var creature = Creatures.Of(v.Entity);
            var before = creature.SpeedFactor;
            creature.SpeedFactor = (float)factor;
            return $"{VillagerKeys.NameOf(parts[0])}: speed factor {before} -> {creature.SpeedFactor}. Watch whether he walks faster.";
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException or NotSupportedException)
        {
            return $"Speed refused: {ex.GetType().Name}: {ex.Message}";
        }
    }

    // Why a follower pauses: his state, whether Kiln still has him following or held, and how far he is from the player,
    // twice a second into kiln.log for the given time. Only one watch at a time.
    (EntityId Npc, EntityId Player, string Name, ulong Until, ulong Next)? watch;

    [Command("legends test watch", Description = "Logs a villager's state and distance twice a second: legends test watch <key> [seconds, default 30]", Permission = CommandPermission.Admin)]
    string TestWatch(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "legends test watch <key> [seconds]";
        var seconds = parts.Length > 1 && int.TryParse(parts[1], out var s) ? Math.Clamp(s, 5, 300) : 30;
        if (Nearest(p, parts[0]) is not { } v) return $"No {parts[0]} found.";
        watch = (v.Entity, p.Entity, VillagerKeys.NameOf(parts[0]), Step + (ulong)seconds * StepsPerSecond, Step);
        return $"Watching {VillagerKeys.NameOf(parts[0])} for {seconds} s; lines go to kiln.log as \"watch:\".";
    }

    void Watch()
    {
        if (watch is not { } w || Step < w.Next) return;
        if (Step > w.Until)
        {
            watch = null;
            Log.Info($"watch: {w.Name} done");
            return;
        }
        watch = w with { Next = Step + StepsPerSecond / 2 };
        try
        {
            var v = Villagers.List().FirstOrDefault(x => x.Entity == w.Npc);
            var player = Players.All.FirstOrDefault(x => x.Entity == w.Player);
            if (v?.Position is not { } at) { Log.Info($"watch: {w.Name} not in the world"); return; }
            var gap = player is not null && PosOf(player) is { } pp ? $"{at.DistanceTo(pp):0.0} m from you" : "player unknown";
            Log.Info($"watch: {w.Name} {v.State}, {gap}, following {v.IsFollowing}, held {v.IsHeld}, at {at}");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException) { Log.Info($"watch: {ex.Message}"); }
    }

    // Tests that need a time of day (a sleeper, a morning routine) set it instead of waiting for it.
    [Command("legends test time", Description = "Sets the time of day: legends test time 22:00|noon|dusk|dawn|midnight", Permission = CommandPermission.Admin)]
    string TestTime(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        var when = text.Trim();
        if (when.Length == 0) return "legends test time 22:00 (or noon, dusk, dawn, midnight)";
        try
        {
            Time.Set(when, TimeSetMode.Forward);
            return $"Time set to {when}.";
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or KilnUnavailableException or InvalidOperationException)
        {
            return $"Time not set: {ex.Message}";
        }
    }

    // Rested by default (0xcdbe9c80): ApplyBuffById takes the game's buff id, so the test needs no GUID and no buff of
    // our own.
    [Command("legends test buff", Description = "Gives you Rested (or any game buff by its 0x id) for 60 s: legends test buff [0x id]", Permission = CommandPermission.Admin)]
    string TestBuff(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        var arg = text.Trim();
        var id = 0xcdbe9c80u;
        if (arg.Length > 0 && !uint.TryParse(arg.StartsWith("0x") ? arg[2..] : arg, System.Globalization.NumberStyles.HexNumber, null, out id))
            return "legends test buff [0x buff id]";
        _ = ApplyTestBuff(p.Entity, id);
        return $"ApplyBuffById 0x{id:x8} sent. Look for the buff icon for 60 s.";
    }

    // ApplyBuffById answers with a Task (the short-lived impact entity); a command must not wait on the tick thread.
    async Task ApplyTestBuff(EntityId player, uint id)
    {
        try
        {
            var r = await Abilities.ApplyBuffById(player, id, TimeSpan.FromSeconds(60), player);
            Log.Info($"test buff: 0x{id:x8} impact {r}");
            Notify(player, $"Test buff 0x{id:x8} applied for 60 s.", ToastKind.Success);
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"test buff: 0x{id:x8} refused: {ex.Message}");
            Notify(player, $"Test buff refused: {ex.Message}", ToastKind.Error);
        }
    }
}
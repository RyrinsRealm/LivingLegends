using System.Collections.Concurrent;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Living Legends core: chapter loading, greetings/idle/farewell lines in the game's own bubble, a per-world state, the
// job hook (a villager walks to a station you use and works there), a follower's bed kept for him, an Options window
// with a switch per system, and the test commands from docs/TEST-M0.md and docs/TEST-M1.md.
public sealed class LivingLegendsMod : Mod
{
    public const string Id = "living-legends";
    const string OwnerKey = "living-legends.owner";
    // Living Larder's hunger greetings use priority 10; ours sit under them, so a hungry villager still says so.
    const int SpeechPriority = 5;
    const ulong StepsPerSecond = 60;
    const double TalkRange = 12;

    internal LegendState State { get; private set; } = new();
    internal bool Ready => ready;

    ModConfig<LegendsConfig> config = null!;
    // The Options window exists only where there is a game client to draw on. Its changes run on the tick thread.
    OptionsWindow? options;
    readonly ConcurrentQueue<Action> uiChanges = new();
    BedKeeper beds = null!;

    Chapters chapters = new();
    bool ready;
    bool speechOn;
    ulong step;
    readonly string instanceId = Guid.NewGuid().ToString("n");

    // Greetings we replaced, and when each villager next gets a new one.
    readonly Dictionary<EntityId, ulong> greetingUntil = new();
    // When each villager may say an idle line again.
    readonly Dictionary<EntityId, ulong> idleAt = new();
    // A player who talked to a villager: say a farewell when they walk away (villager, player, until step).
    readonly Dictionary<EntityId, (EntityId Player, ulong Until)> farewellOwed = new();
    // Villagers at work: where they stood before, and when they go back.
    readonly Dictionary<EntityId, (WorldPosition From, WorldPosition Spot, ulong Until)> working = new();

    public override void OnLoad()
    {
        Legends.Core = this;
        config = Config.Register<LegendsConfig>();
        beds = new BedKeeper(line => Log.Info(line));
        Context.Tick.Pre += OnPre;
    }

    public override void OnUnload()
    {
        ClearGreetings();
        if (Legends.Core == this) Legends.Core = null;
    }

    [Subscribe]
    void OnWorldLoaded(WorldLoadedEvent e) => State = WorldData.Get<LegendState>("legends");

    [Subscribe]
    void OnServerStarted(ServerStartedEvent e)
    {
        // A side "both" mod also loads in the game client; in a hosted world one instance owns the world.
        if (AppDomain.CurrentDomain.GetData(OwnerKey) is string other && other != instanceId)
        {
            Log.Warn("idle: another Living Legends instance already runs this world");
            return;
        }
        AppDomain.CurrentDomain.SetData(OwnerKey, instanceId);

        ready = Villagers.Available;
        if (!ready) { Log.Warn("idle: villagers are not available on this build"); return; }
        try { speechOn = Npcs.Available; }
        catch (Exception ex) when (ex is KilnUnavailableException or MissingMethodException or TypeLoadException) { speechOn = false; }
        LoadChapters();
        DefineTestBuff();
        if (Ui.Available) OpenUi();
        var c = config.Value;
        Log.Info($"ready; side {State.Side}, {State.Flags.Count} flags, speech {(speechOn ? "in the game's bubble" : "off")}, "
                 + $"lines {OnOff(c.Lines)}, jobs {OnOff(c.Jobs)}, follower beds {OnOff(c.FollowerBeds)}");
    }

    static string OnOff(bool on) => on ? "on" : "off";

    // F8 (Living Larder has F6, Kiln's creative panel F7) and an entry in the pause menu.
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
        options?.Show(new OptionsView(c.Lines, c.Jobs, c.FollowerBeds, saved));
    }

    // From the Options window, on the tick thread. Null leaves a switch as it is.
    internal void SetSystem(bool? lines = null, bool? jobs = null, bool? followerBeds = null)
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
        if (followerBeds is { } b) c.FollowerBeds = b;
        config.Save();
        ShowOptions(config.LastWriteError is { } e ? $"Not saved: {e}" : "Changes are saved at once.");
        Log.Info($"options: lines {OnOff(c.Lines)}, jobs {OnOff(c.Jobs)}, follower beds {OnOff(c.FollowerBeds)}");
    }

    void LoadChapters()
    {
        chapters = Chapters.Load(Id);
        foreach (var l in chapters.Loaded) Log.Info($"chapter: {l}");
        foreach (var p in chapters.Problems) Log.Warn($"chapter problem: {p}");
        ClearGreetings();
    }

    void OnPre(in TickInfo tick)
    {
        step++;
        while (uiChanges.TryDequeue(out var change)) change();
        if (!ready) return;
        beds.Tick(step);
        if (step % (2 * StepsPerSecond) != 0) return;
        List<Villager> all;
        try { all = Villagers.List().ToList(); }
        catch (KilnUnavailableException) { return; }
        var players = Players.All.Where(p => PosOf(p) is not null).ToList();
        if (players.Count == 0) return;
        BackFromWork(all);
        if (!config.Value.Lines) return;

        foreach (var v in all)
        {
            if (v.Position is not { } at || VillagerKeys.KeyOf(v.NpcId) is not { } key) continue;
            if (!chapters.Villagers.TryGetValue(key, out var lines)) continue;
            var near = players.FirstOrDefault(p => PosOf(p) is { } pp && pp.DistanceTo(at) <= TalkRange);
            if (near is null) continue;
            KeepGreeting(v, lines, near);
            MaybeIdle(v, lines, near);
        }
        Farewells(all, players);
    }

    // Player.Position is the step's snapshot and is null when Kiln doesn't know it. PositionOf reads it live on the
    // tick thread. The snapshot was null for the host of a solo world.
    static WorldPosition? PosOf(Player p)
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

    static string Fill(string line, Player p) => line.Replace("{player}", p.Name ?? "Flameborn");

    static string? PickOne(IEnumerable<string> pool)
    {
        var list = pool as IList<string> ?? pool.ToList();
        return list.Count == 0 ? null : list[Random.Shared.Next(list.Count)];
    }

    void KeepGreeting(Villager v, VillagerLines lines, Player p)
    {
        if (!speechOn || greetingUntil.TryGetValue(v.Entity, out var until) && step < until) return;
        if (PickOne(Pool(v: lines, w => w.Greetings, lines.Greetings)) is not { } line) return;
        try
        {
            if (!Npcs.CanSpeak(v.Entity)) return;
            var s = Npcs.Speech(v.Entity);
            s.Priority = SpeechPriority;
            var r = s.Replace(Fill(line, p));
            if (!r.Ok) Log.Warn($"greeting refused for {VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId)!)}: {r.Reason}");
            greetingUntil[v.Entity] = step + 45 * StepsPerSecond;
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

    void MaybeIdle(Villager v, VillagerLines lines, Player p)
    {
        if (idleAt.TryGetValue(v.Entity, out var at) && step < at) return;
        idleAt[v.Entity] = step + (ulong)Random.Shared.Next(60, 150) * StepsPerSecond;
        if (Random.Shared.NextDouble() > 0.4) return;
        // Now and then a line about a neighbour who is in the same base.
        IEnumerable<string> pool = Pool(lines, w => w.Idle, lines.Idle);
        if (lines.About.Count > 0 && Random.Shared.NextDouble() < 0.3)
        {
            var here = Villagers.List().Where(o => o.Entity != v.Entity && o.Position is { } op && v.Position is { } vp && op.DistanceTo(vp) < 40)
                .Select(o => VillagerKeys.KeyOf(o.NpcId)).Where(k => k is not null && lines.About.ContainsKey(k)).ToList();
            if (here.Count > 0) pool = lines.About[here[Random.Shared.Next(here.Count)]!];
        }
        if (PickOne(pool) is { } line) Say(v, Fill(line, p));
    }

    [Subscribe]
    void OnInteract(InteractEvent e)
    {
        if (!ready || !e.ByPlayer) return;
        var v = Villagers.Of(e.Host);
        if (v is not null)
        {
            // Talking to a villager: a farewell is owed when the player walks off within a minute.
            farewellOwed[v.Entity] = (e.Guest, step + 60 * StepsPerSecond);
            return;
        }
        StationUsed(e.Host, e.HostPosition);
    }

    void Farewells(List<Villager> all, List<Player> players)
    {
        foreach (var (npc, owed) in farewellOwed.ToList())
        {
            if (step > owed.Until) { farewellOwed.Remove(npc); continue; }
            var v = all.FirstOrDefault(x => x.Entity == npc);
            var p = players.FirstOrDefault(x => x.Entity == owed.Player);
            if (v?.Position is not { } vp || p is null || PosOf(p) is not { } pp) continue;
            if (pp.DistanceTo(vp) < 8) continue;
            farewellOwed.Remove(npc);
            if (VillagerKeys.KeyOf(v.NpcId) is { } key && chapters.Villagers.TryGetValue(key, out var lines)
                && PickOne(Pool(lines, w => w.Farewells, lines.Farewells)) is { } line)
                Say(v, Fill(line, p));
        }
    }

    // Bubble or nothing: chat can't be seen in a solo world (M0 test), so a line that can't be shown is only logged.
    bool Say(Villager v, string line)
    {
        if (speechOn)
        {
            try
            {
                var r = Npcs.Say(v.Entity, line, TimeSpan.FromSeconds(6));
                if (r.Ok) return true;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException) { }
        }
        var key = VillagerKeys.KeyOf(v.NpcId);
        Log.Info($"unsaid ({(key is null ? "villager" : VillagerKeys.NameOf(key))}): {line}");
        return false;
    }

    internal bool SayAs(string key, string line)
    {
        var p = Host();
        if (p is null || PosOf(p) is not { } pp) return false;
        var v = Villagers.List().FirstOrDefault(x => VillagerKeys.KeyOf(x.NpcId) == key && x.Position is { } at && at.DistanceTo(pp) < 40);
        return v is not null && Say(v, Fill(line, p));
    }

    // ---- Jobs: a villager walks to a station you use, stays while it runs, then goes back.

    readonly HashSet<string> seenStations = new();

    [Subscribe]
    void OnCraft(CraftEvent e)
    {
        if (!ready || !e.ByPlayer || e.Station == e.Operator) return;
        StationUsed(e.Station, e.StationPosition);
    }

    void StationUsed(EntityId station, WorldPosition? where)
    {
        StationInfo? s;
        try { s = Stations.Available && Stations.IsStation(station) ? Stations.Read(station) : null; }
        catch (KilnUnavailableException) { return; }
        if (s is null) return;
        var at = where ?? s.Position;
        var template = (s.Template ?? "").ToLowerInvariant();
        // Chapter authors match stations by this name; the log is where they find it.
        if (seenStations.Add(template)) Log.Info($"station used: template '{s.Template}'");
        if (stationTestKey is { } testKey)
        {
            stationTestKey = null;
            var p = Host();
            var who = p is null ? null : Villagers.List()
                .Where(v => v.Position is not null && (testKey.Length == 0 || VillagerKeys.KeyOf(v.NpcId) == testKey))
                .OrderBy(v => v.Position!.Value.DistanceTo(at)).FirstOrDefault();
            if (who is not null && SendToWork(who, at, 60))
                Log.Info($"test: {VillagerKeys.NameOf(VillagerKeys.KeyOf(who.NpcId) ?? "?")} walks to {s.Template} and stays 60 s");
            return;
        }
        if (!config.Value.Jobs) return;
        var worker = Villagers.List()
            .Where(v => v.Position is not null && VillagerKeys.KeyOf(v.NpcId) is { } k && chapters.Villagers.TryGetValue(k, out var l)
                        && l.Job is { } job && job.Stations.Any(w => template.Contains(w.ToLowerInvariant()))
                        && v.Position.Value.DistanceTo(at) <= job.Range)
            .OrderBy(v => v.Position!.Value.DistanceTo(at))
            .FirstOrDefault();
        if (worker is null) return;
        SendToWork(worker, at, 90);
    }

    internal bool SendToWork(Villager v, WorldPosition station, int seconds)
    {
        try
        {
            var from = working.TryGetValue(v.Entity, out var w) ? w.From : v.Position!.Value;
            // Stand a step to the side of the station, not inside it.
            var spot = new WorldPosition(station.X + 1.5, station.Y, station.Z + 1.5);
            v.GoTo(spot);
            working[v.Entity] = (from, spot, step + (ulong)seconds * StepsPerSecond);
            Log.Info($"job: {VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId) ?? "?")} walks to the station at {station}");
            return true;
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"job: GoTo refused: {ex.Message}");
            return false;
        }
    }

    void BackFromWork(List<Villager> all)
    {
        foreach (var (npc, w) in working.ToList())
        {
            var v = all.FirstOrDefault(x => x.Entity == npc);
            if (v is null) { working.Remove(npc); continue; }
            // Until the time is up, anyone who drifted from the station is sent back, because the villager's own
            // routine can cancel a GoTo. No Stay(): it makes the spot his home, and a worker's home crept to his last
            // station until his bed was out of range (issue #6). He stops about 3 m short, so 4 m counts as there.
            if (step < w.Until)
            {
                if (v.Position is not { } p || p.DistanceTo(w.Spot) <= 4) continue;
                try { v.GoTo(w.Spot); }
                catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException) { }
                continue;
            }
            working.Remove(npc);
            try { v.GoTo(w.From); } catch (Exception) { }
        }
    }

    // Jobs switched off: everyone at a station walks back now.
    void SendEveryoneBack()
    {
        foreach (var (npc, w) in working.ToList())
            working[npc] = w with { Until = 0 };
    }

    // ---- Commands

    [Command("legends status", Description = "Living Legends: chapters, side, flags")]
    string Status(CommandContext c) =>
        !ready ? "Living Legends is idle; kiln.log says why."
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
        var side = text.Trim().ToLowerInvariant();
        if (side is not ("light" or "shadow" or "none")) return "Use light, shadow or none.";
        State.Side = side;
        ClearGreetings();
        return $"Side is now {side}.";
    }

    [Command("legends flag", Description = "Test: set or clear a story flag: legends flag <name> on|off", Permission = CommandPermission.Admin)]
    string Flag(CommandContext c, [Greedy] string text = "")
    {
        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "legends flag <name> on|off";
        var on = parts.Length < 2 || parts[1] != "off";
        Legends.SetFlag(parts[0], on);
        ClearGreetings();
        return $"{parts[0]} {(on ? "on" : "off")}";
    }

    // ---- M0 experiments (docs/TEST-M0.md)

    Player? Host() => Players.All.FirstOrDefault(p => PosOf(p) is not null);

    Villager? Nearest(string key)
    {
        if (Host() is not { } p || PosOf(p) is not { } at) return null;
        return Villagers.List()
            .Where(v => v.Position is not null && (key.Length == 0 || VillagerKeys.KeyOf(v.NpcId) == key))
            .OrderBy(v => v.Position!.Value.DistanceTo(at))
            .FirstOrDefault();
    }

    [Command("legends near", Description = "Villagers within 40 m of you: key, distance, and whether a chapter has lines for them")]
    string Near(CommandContext c)
    {
        var p = Host();
        if (p is null || PosOf(p) is not { } at) return "Kiln has no position for you yet.";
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


    [Command("legends test follow", Description = "The nearest villager (or one by key) follows you: legends test follow [key]", Permission = CommandPermission.Admin)]
    string TestFollow(CommandContext c, [Greedy] string text = "")
    {
        var p = Host();
        if (p is null || Nearest(text.Trim()) is not { } v) return "No player or villager found.";
        var name = VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId) ?? "?");
        // Before Follow: its first catch-up teleport already moves his home.
        if (config.Value.FollowerBeds) beds.Remember(v, name);
        try
        {
            v.Follow(p.Entity, 4, 40);
            return $"{name} follows you. Walk 100 m, glide, use a waypoint. legends test stop ends it.";
        }
        catch (Exception ex) { return $"Follow refused: {ex.GetType().Name}: {ex.Message}"; }
    }

    [Command("legends test stop", Description = "Every villager stops following; a kept bed is given back", Permission = CommandPermission.Admin)]
    string TestStop(CommandContext c)
    {
        var n = 0;
        foreach (var v in Villagers.List().Where(v => v.IsFollowing))
        {
            try { v.StopFollowing(); n++; }
            catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException) { continue; }
            if (config.Value.FollowerBeds) beds.SendHome(v, step);
        }
        return $"{n} villager(s) stopped following.";
    }

    [Subscribe]
    void OnBedChanged(SurvivorAssignmentChangedEvent e)
    {
        if (ready) beds.Changed(e);
    }

    [Command("legends beds", Description = "Beds the core is keeping for followers")]
    string KeptBeds(CommandContext c) => beds.Count == 0 ? "No beds kept." : string.Join("\n", beds.Describe());

    // Armed by `legends test station`: the next station a player uses gets this villager ("" = the nearest one).
    string? stationTestKey;

    [Command("legends test station", Description = "Open any station next; the nearest villager (or one by key) walks to it and stays 60 s", Permission = CommandPermission.Admin)]
    string TestStation(CommandContext c, [Greedy] string text = "")
    {
        stationTestKey = text.Trim();
        return "Armed. Press E on any crafting station in this base within the next minute.";
    }

    // The core's own buff: a copy of Rested (0xcdbe9c80) under a GUID we own, since the game's buffs have no GUID in
    // Kiln's catalog and ApplyBuff wants one. Its name says it is a test so nobody mistakes it for a feature.
    static readonly Guid TestBuffId = new("076fe4a2-e47f-4c9a-aacd-c12c63c75428");

    void DefineTestBuff()
    {
        try
        {
            Content.GameData(GameDataSection.Buffs).Define(new GameDataClone
            {
                Guid = TestBuffId,
                Name = "legends_test_buff",
                Base = "0xcdbe9c80",
                DisplayName = "Legends Test",
                Description = "Living Legends test buff. Does what Rested does.",
            });
            Log.Info($"test buff defined: {TestBuffId}");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"test buff not defined: {ex.Message}");
        }
    }

    [Command("legends test buff", Description = "Gives you the Legends test buff (or any buff by GUID) for 60 s: legends test buff [GUID]", Permission = CommandPermission.Admin)]
    string TestBuff(CommandContext c, [Greedy] string text = "")
    {
        var p = Host();
        if (p is null) return "No player.";
        var buff = TestBuffId;
        if (text.Trim().Length > 0 && !Guid.TryParse(text.Trim(), out buff)) return "legends test buff [buff GUID]";
        _ = ApplyTestBuff(p.Entity, buff);
        return "ApplyBuff sent; kiln.log has the answer. Look for the buff icon for 60 s.";
    }

    // ApplyBuff answers with a Task (the short-lived impact entity); a command must not wait on the tick thread.
    async Task ApplyTestBuff(EntityId player, Guid buff)
    {
        try
        {
            var r = await Abilities.ApplyBuff(player, buff, TimeSpan.FromSeconds(60), player);
            Log.Info($"test buff: ApplyBuff impact {r}");
        }
        catch (Exception ex) { Log.Warn($"test buff: ApplyBuff refused: {ex.GetType().Name}: {ex.Message}"); }
    }
}
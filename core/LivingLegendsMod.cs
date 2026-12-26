using System.Collections.Concurrent;
using System.Reflection;
using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Living Legends core: the shared API (Api/) and its integration contract, the shared intensity, per-player story
// flags, the Living Legends page in Kiln's menu with every loaded add-on's switches, the first-join welcome, What's new,
// chapter lines in the game's own bubble, a per-world state, and the fighting bodies and player buffs the add-ons share.
public sealed partial class LivingLegendsMod : Mod
{
    public const string Id = "living-legends";
    const string OwnerKey = "living-legends.owner";
    // Living Larder's hunger greetings use priority 10; ours sit under them, so a hungry villager still says so.
    const int SpeechPriority = 5;
    const ulong StepsPerSecond = 60;
    internal const double TalkRange = 12;
    // This build's <major>.<minor>.<patch>: What's new shows once per player per version, test builds included.
    internal static readonly string Version =
        typeof(LivingLegendsMod).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('-', '+')[0];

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
    // The buffs the core keeps on players for the add-ons (a Vanguard's aura, a Sidekick's role buff).
    internal PlayerBuffs Buffs { get; private set; } = null!;

    const string Idle = "Living Legends is idle; kiln.log says why.";

    ModConfig<LegendsConfig> config = null!;
    // The shared intensity is per world.
    WorldConfig<LegendsWorldConfig> world = null!;
    // What core last knew of the files, so a change from Kiln's Settings screen or the file is told once.
    Intensity knownShared;
    bool knownLines;
    bool knownWhatsNew;
    // Core's test switches, in its data folder: no Kiln screen lists them.
    TestSwitches switches = null!;
    internal IntensityLinks Links { get; private set; } = null!;
    internal Intensity Intensity => Links.Shared;
    // The local player's welcome and What's new were looked at in this world (a host's own player; joined players get
    // theirs from the host, JoinedWelcome.cs).
    bool welcomeChecked;
    // The page and the windows exist only where there is a game client to draw on. Their changes run on the tick thread,
    // or in a joined game, which runs no world, on the client's main thread.
    OptionsWindow? options;
    readonly ConcurrentQueue<Action> uiChanges = new();
    bool uiFailed;
    ulong clientSteps;
    // Contract notices this world's host has been told (Legends.Contracts keeps them; mods ask in their OnLoad, before
    // any world starts).
    readonly HashSet<string> noticesSent = [];

    Chapters chapters = new();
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

    // The villagers who fight for the add-ons get their combat bodies here; the block ids stay "vanguard.<key>" and
    // "sidekick.<key>" so worlds and add-ons keep finding them.
    public override void OnBoot(BootContext boot) => Fighters.DefineBodies(boot, Log);

    public override void OnLoad()
    {
        config = Config.Register<LegendsConfig>();
        world = Config.RegisterWorld<LegendsWorldConfig>();
        Links = new IntensityLinks(Legends.Settings, () => world.Value.Intensity, SaveSharedIntensity)
        {
            IsLoaded = IsLoaded,
            Log = Log.Info,
        };
        Links.SharedChanged += OnSharedIntensityChanged;
        knownShared = world.Value.Intensity;
        knownLines = config.Value.Lines;
        knownWhatsNew = config.Value.WhatsNew;
        world.Changed += OnWorldFileChanged;
        config.Changed += OnMainFileChanged;
        Legends.Core = this;
        ConnectItems();
        ConnectParts();
        // At load like a real add-on, so a joined game has the stand-in in its own registry. The pipeline logs each of
        // its lines itself (ConnectItems).
        switches = TestSwitches.Load(Context.DataDirectory);
        if (switches.TestItems)
        {
            Log.Info("items: stand-in items-test registered at load (test switch on)");
            RegisterStandIn(Legends.Items);
        }
        Legends.Walkthrough.Add(Id, "intensity", "Intensity sets how hard the Living mods push. Gentle is a good start. "
                                                 + "Each mod can also be set on its own on the Living Legends page.", null,
            ["intensity"]);
        Legends.Walkthrough.Add(Id, "switches", "Each system has its own switch in Options: press F8, or choose Living "
                                                + "Legends in the pause menu. Turn on the ones you want.", null);
        Buffs = new PlayerBuffs(this);
        Context.Tick.Pre += OnPre;
        OpenWelcomeChannel();
        try { Client.Tick += OnClientTick; }
        catch (KilnUnavailableException) { }
        // A hot reload loads this instance into a running world, after its ServerStarted.
        if (Lifecycle.IsServerRunning) Start();
    }

    // Kiln ends the mod's buff grants with it (core/PlayerBuffs.cs).
    public override void OnUnload()
    {
        try { Client.Tick -= OnClientTick; }
        catch (KilnUnavailableException) { }
        ClearGreetings();
        DisconnectParts();
        // A reload or unload keeps the world running, and the props at players' hips would stay in it.
        EndParts();
        ReleaseWorld();
        if (Legends.Core != this) return;
        Legends.Core = null;
        Legends.Counters.UseMemory();
    }

    [Subscribe]
    void OnWorldLoaded(WorldLoadedEvent e)
    {
        if (started) LoadState();
        else if (Lifecycle.IsServerRunning) Start();
    }

    void LoadState()
    {
        if (!Capabilities.Is("kiln.saves")) return;
        State = WorldData.Get<LegendState>("legends");
        worldData = true;
        LoadCamps();
        if (!Legends.Counters.UseModValues(State.Counters))
            Log.Warn("world data: Kiln's stats.own row is off, so story flags and welcome marks last only until the world closes");
        Log.Info($"world data: side {State.Side}, {State.Flags.Count} flags");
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
        started = worldData = welcomeChecked = false;
        State = new();
        Legends.Counters.UseMemory();
        idleAt.Clear();
        farewellOwed.Clear();
        welcomeOwed.Clear();
        whatsNewOwed.Clear();
        standInOwed.Clear();
        itemsOwed.Clear();
        itemsSent = "";
        // The stand-in is a test of one world; the next world starts without it.
        if (standInOn) RemoveStandIn();
        noticesSent.Clear();
        AppDomain.CurrentDomain.SetData(CampsWorldKey, null);
        EndParts();
        Buffs.Reset();
        options?.WorldEnded();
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
        DropMirroredStandIn();
        hostItems = null;
        StartNightKeeper();
        started = true;
        // A dedicated server's data is open from the start; a hosted world's comes with WorldLoadedEvent.
        if (Saves.WorldDataReady) LoadState();
        else Log.Info("waiting for the game to load the world's data");
        // Not Npcs.Available: it is false on a dedicated server, which has no bubbles of its own but still sends every Say
        // and Replace to its Kiln clients (Kiln's npc-speech.md, "Where it shows"). A refused call turns speech off below.
        speechOn = true;
        LoadChapters();
        if (Ui.Available) OpenUi();
        Log.Info($"started; intensity {Links.Shared}, lines {OnOff(config.Value.Lines)}");
    }

    static string OnOff(bool on) => on ? "on" : "off";

    // The page, F8 (Living Larder has F6, Kiln's creative panel F7) and an entry in the pause menu, which Kiln also shows
    // as the gold Living Legends button on its Mods list. Once per game: they outlive a world. A hosted world adds them at
    // its start, a joined game once it is in the world (OnClientTick).
    void OpenUi()
    {
        if (options is not null || uiFailed) return;
        OptionsWindow window;
        try { window = new OptionsWindow(this, uiChanges); }
        catch (Exception ex)
        {
            // Once: a joined game would otherwise try again, and warn, on every client tick.
            uiFailed = true;
            Log.Warn($"no options page: {ex.Message}; the legends commands still work");
            return;
        }
        options = window;
        // Each piece on its own, so one refusal doesn't take the others with it.
        UiPiece("menu page", () => MenuPage.Add(window, Log));
        // The binding id is the one F8 had when it opened a window of its own, so a player's own key is kept. It must
        // fire over Kiln's menu, or a second F8 never reaches us to close it.
        UiPiece("F8", () =>
        {
            var f8 = KeyBindings.Register("living-legends.options", "F8", MenuPage.OnF8, "Living Legends page", "Living Legends");
            f8.WhileCapturing = true;
        });
        UiPiece("pause menu entry", () => Ui.Menus.Add(MenuLocation.PauseMenu, "Living Legends", MenuPage.OpenOrExplain));
        UiPiece("first view", () => ShowOptions("Changes are saved at once."));
    }

    void UiPiece(string piece, Action add)
    {
        try { add(); }
        catch (Exception ex) { Log.Warn($"options: no {piece}: {ex.Message}"); }
    }

    // Core's stand-in mod counts as loaded while `legends test intensity on` has it on the page.
    internal bool IsLoaded(string modId) => (modId == StandIn && standInOn) || Mods.All.Any(m => m.Id == modId && m.IsLoaded);

    // Add-on settings are read here on the tick thread, where their mods expect to be called.
    void ShowOptions(string saved)
    {
        if (options is null) return;
        var pages = Legends.Settings.Loaded(IsLoaded)
            .Select(p => new PageView(p.ModId, p.Title, p.Settings.Select(s => ViewOf(p, s)).ToList()))
            .ToList();
        // A joined game runs no world: it shows the host's [Synced] values and cannot change them.
        options.Show(new OptionsView(Links.Shared, config.Value.Lines, config.Value.WhatsNew, pages, saved,
            OptionsAccess.ReadOnlyNote(started), ItemsLine()));
    }

    SettingView ViewOf(SettingsRegistry.Page page, Setting setting) =>
        new(setting.Name, setting.Kind, ReadSetting(page, setting), setting.Writable, setting.States, setting.Min, setting.Max, setting.Step);

    // An add-on's callback that throws, whatever it throws, is its fault, not the page's: the setting shows as unreadable.
    string? ReadSetting(SettingsRegistry.Page page, Setting setting)
    {
        if (!setting.Readable) return null;
        try { return setting.Read(); }
        catch (Exception ex)
        {
            WarnOnce(page.ModId, "read", $"options: {page.ModId} could not read its setting {setting.Name}: {ex.Message}");
            return null;
        }
    }

    // Add-ons are read every second, so a callback that keeps failing is logged the first time only, per add-on and kind of failure.
    readonly HashSet<(string ModId, string Kind)> warnedAddOns = [];

    void WarnOnce(string modId, string kind, string message)
    {
        if (warnedAddOns.Add((modId, kind))) Log.Warn($"{message} (logged once per add-on for {kind} failures: {modId})");
    }

    // Queued by the page when it opens, so it never shows the view from when it was last open.
    internal void RefreshOptions() => ShowOptions(SavedNote());

    string SavedNote() => (config.LastWriteError ?? world.LastWriteError) is { } e ? $"Not saved: {e}" : "Changes are saved at once.";

    void SaveSharedIntensity(Intensity step)
    {
        world.Value.Intensity = step;
        knownShared = world.Value.Intensity;
        world.Save();
    }

    // Kiln's Settings screen (Api) or an edit of the file (File) changed the world's step. A world switch (World) keeps
    // its own handling; the step core knows follows every change, so the next one is compared with it.
    void OnWorldFileChanged(ConfigChangedEvent e)
    {
        var before = knownShared;
        knownShared = world.Value.Intensity;
        Links.SharedEdited(before, e.Source);
    }

    // Lines or What's new switched on Kiln's Settings screen or in the file: what the page's switch does, but Kiln has
    // saved it already. Only keys whose value differs from what core knew count, so core's own saves are not told again.
    void OnMainFileChanged(ConfigChangedEvent e)
    {
        var changed = new List<string>();
        if (e.Has("lines") && config.Value.Lines != knownLines) changed.Add("lines");
        if (e.Has("whatsNew") && config.Value.WhatsNew != knownWhatsNew) changed.Add("whatsNew");
        var lines = ScreenChangeLines(changed, e.Source, config.Value.Lines, config.Value.WhatsNew);
        knownLines = config.Value.Lines;
        knownWhatsNew = config.Value.WhatsNew;
        if (lines.Count == 0) return;
        if (!config.Value.Lines) ClearGreetings();
        foreach (var line in lines) Log.Info(line);
        ShowOptions(SavedNote());
    }

    // The log lines for a change to Lines or What's new from Kiln's Settings (Api) or the file (File), lines first. Keys
    // are compared without regard to case; other keys, a world switch and a server's values give none.
    internal static IReadOnlyList<string> ScreenChangeLines(IReadOnlyList<string> changed, ConfigChangeSource source, bool lines, bool whatsNew)
    {
        var from = source switch
        {
            ConfigChangeSource.Api => "Kiln's Settings",
            ConfigChangeSource.File => "the settings file",
            _ => null,
        };
        if (from is null) return [];
        var said = new List<string>();
        if (changed.Contains("lines", StringComparer.OrdinalIgnoreCase)) said.Add($"options: lines {OnOff(lines)} (from {from})");
        if (changed.Contains("whatsNew", StringComparer.OrdinalIgnoreCase)) said.Add($"options: whatsnew {OnOff(whatsNew)} (from {from})");
        return said;
    }

    // Every mod hears the new shared step at once, through Legends.IntensityChanged.
    void OnSharedIntensityChanged(Intensity step)
    {
        Legends.TellIntensityChanged(step, Log.Warn);
        ShowOptions(SavedNote());
    }

    // From the page and `legends intensity`, on the tick thread. Text is "gentle", "normal" or "harsh".
    internal (bool Ok, string Message) SetSharedIntensity(string text)
    {
        var answer = Links.SetShared(text);
        if (!answer.Ok) Log.Info($"intensity: refused shared '{text}': {answer.Message}");
        ShowOptions(SavedNote());
        return answer;
    }

    // The page's "Link every mod". A mod's write that throws is its own fault; RunUiChange logs it.
    internal void LinkEveryMod()
    {
        Links.LinkAll();
        ShowOptions(SavedNote());
    }

    // From the page and `legends switch`, on the tick thread.
    internal void SetLines(bool on)
    {
        config.Value.Lines = on;
        knownLines = on;
        if (!on) ClearGreetings();
        config.Save();
        ShowOptions(SavedNote());
        Log.Info($"options: lines {OnOff(on)}");
    }

    // From the page and `legends switch whatsnew`, on the tick thread.
    internal void SetWhatsNew(bool on)
    {
        config.Value.WhatsNew = on;
        knownWhatsNew = on;
        config.Save();
        ShowOptions(SavedNote());
        Log.Info($"options: whatsnew {OnOff(on)}");
    }

    // "lines", "whatsnew", or "<mod id>:<switch>" for an add-on's. The answer is for the page's log line and the command.
    internal string SetSwitch(string name, bool on)
    {
        if (name == "lines")
        {
            SetLines(on);
            return $"lines {OnOff(on)}";
        }
        if (name == "whatsnew")
        {
            SetWhatsNew(on);
            return $"whatsnew {OnOff(on)}";
        }
        var cut = name.IndexOf(':');
        if (cut < 1 || !IsLoaded(name[..cut]) || Legends.Settings.KindOf(name[..cut], name[(cut + 1)..]) != "switch")
            return $"No switch '{name}'. legends switch lists them.";
        return SetSetting(name, OnOff(on)).Message;
    }

    // "<mod id>:<name>" of any setting, from the page, the welcome, `legends set` and `legends switch`, on the tick
    // thread. Core's own are living-legends:intensity, :lines and :whatsnew. A refusal keeps the old value and is one
    // log line.
    internal (bool Ok, string Message) SetSetting(string target, string text)
    {
        var cut = target.IndexOf(':');
        if (cut > 0 && target[..cut] == Id) return SetCoreSetting(target[(cut + 1)..], text.Trim());
        if (cut > 0 && !IsLoaded(target[..cut])) return Refused(target, text, $"{target} not set: no mod {target[..cut]} is loaded");
        (bool Ok, string Message) answer;
        try { answer = Legends.Settings.SetFromCommand(target, text); }
        catch (Exception ex)
        {
            WarnOnce(target[..Math.Max(cut, 0)], "write", $"options: {target} threw on {text}: {ex.Message}");
            return (false, $"{target} not set: its mod refused it ({ex.Message})");
        }
        if (!answer.Ok) return Refused(target, text, answer.Message);
        ShowOptions(SavedNote());
        Log.Info($"options: {answer.Message}");
        return answer;
    }

    (bool Ok, string Message) Refused(string target, string text, string message)
    {
        Log.Info($"options: refused {target} '{text}': {message}");
        return (false, message);
    }

    (bool Ok, string Message) SetCoreSetting(string name, string text)
    {
        var target = $"{Id}:{name}";
        switch (name)
        {
            case "intensity":
                var (set, message) = Links.SetShared(text);
                if (!set) return Refused(target, text, $"{target} not set: {message}");
                ShowOptions(SavedNote());
                return (true, $"{target} is now {Links.Shared}");
            case "lines" or "whatsnew":
                if (text.ToLowerInvariant() is not ("on" or "off")) return Refused(target, text, $"{target} not set: '{text}' is not on or off");
                var on = text.Equals("on", StringComparison.OrdinalIgnoreCase);
                if (name == "lines") SetLines(on);
                else SetWhatsNew(on);
                return (true, $"{target} is now {OnOff(on)}");
            default:
                return Refused(target, text, $"{target} not set: Living Legends has no setting {name}");
        }
    }

    WelcomeView WelcomeFor(string? playerKey) => new(playerKey, Legends.Walkthrough.TextsFor(IsLoaded));

    // The host's own player, once a world's data is open: the welcome if unseen, else What's new if this version is new to
    // them. Joined players are told by the host (OnPlayerJoined).
    void CheckWelcome()
    {
        if (welcomeChecked || options is null || !Client.HasLocalPlayer || Client.LocalPlayer == EntityId.None) return;
        welcomeChecked = true;
        var key = Legends.PlayerKey(Client.LocalPlayer);
        if (!Legends.Welcome.HasSeen(key)) options.OpenWelcome(WelcomeFor(key));
        else if (Legends.WhatsNew.ShouldShow(key, Version, config.Value.WhatsNew)) ShowWhatsNewToLocalPlayer();
    }

    // From the page and `legends welcome now`: shows it whether seen or not. In a joined game the key is the host's
    // business (WelcomeView.PlayerKey).
    internal void ShowWelcomeToLocalPlayer()
    {
        if (options is null || !Client.HasLocalPlayer || Client.LocalPlayer == EntityId.None) return;
        options.OpenWelcome(WelcomeFor(started ? Legends.PlayerKey(Client.LocalPlayer) : null));
    }

    // The player closed the welcome. Their own choice, so it may write into their character. The welcome covers this
    // version, so What's new is marked seen with it. No key: a joined game, which asks the host to mark it.
    internal void WelcomeSeen(string? playerKey)
    {
        if (playerKey is null) SendWelcomeSeen();
        else if (Ready)
        {
            Legends.Welcome.MarkSeen(playerKey);
            Legends.WhatsNew.MarkSeen(playerKey, Version);
        }
    }

    // Seen or not, switch or not: the check before it is the caller's.
    void ShowWhatsNewToLocalPlayer()
    {
        if (options is null || !Client.HasLocalPlayer || Client.LocalPlayer == EntityId.None) return;
        options.OpenWhatsNew(new WhatsNewView(Legends.PlayerKey(Client.LocalPlayer)));
        Log.Info($"whatsnew: shown to {NameOf(Client.LocalPlayer)} ({Version})");
    }

    // The player closed What's new. No key: a joined game, which asks the host to mark it.
    internal void WhatsNewSeen(string? playerKey)
    {
        if (playerKey is null)
        {
            SendWhatsNewSeen();
            return;
        }
        if (!Ready) return;
        var (ok, why) = Legends.WhatsNew.MarkSeen(playerKey, Version);
        if (ok) Log.Info($"whatsnew: seen by {NameOf(Client.LocalPlayer)} ({Version})");
        else Log.Warn($"whatsnew: seen by {NameOf(Client.LocalPlayer)}, but not marked: {why}");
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
    }

    // A queued page change runs add-on code (a switch's Write). One that throws must not stop the tick or the rest of the queue.
    void RunUiChange(Action change)
    {
        try { change(); }
        catch (Exception ex) { WarnOnce(Id, "queued change", $"options: a queued change failed: {ex.Message}"); }
    }

    // One step that throws, whatever it throws, is logged once and skipped this second. Kiln disables a mod after 5 faults
    // in 60 s (faults.md), and a step that keeps failing would take the whole core down with it.
    void Guard(string step, Action run)
    {
        try { run(); }
        catch (Exception ex) { WarnOnce(Id, step, $"{step}: skipped this second: {ex.Message}"); }
    }

    void OnPre(in TickInfo tick)
    {
        while (uiChanges.TryDequeue(out var change)) RunUiChange(change);
        previousClock = Step;
        Step += tick.ClockDelta;
        if (started && Crossed(StepsPerSecond)) Guard("contract notices", () => SendNewContractNotices());
        if (Ready) UnpackDue();
        if (Ready && Crossed(StepsPerSecond))
        {
            Guard("buffs", () => Buffs.Tick());
            Guard("welcome", () => CheckWelcome());
            Guard("joined windows", () => SendOwedWelcomes());
            Guard("recipes", () => SendSwitchedRecipes());
            Guard("worlds", () => LogWorldLines());
            Guard("items count", () => SendItemsCount());
            Guard("night", () => HoldTheNight());
            Guard("hip", () => KeepHip());
            Guard("camps", () => KeepCamps());
            // Add-ons change their switches on their own too (their settings file, a command): look again only while
            // someone is looking. Opening the page asks for a fresh view (RefreshOptions).
            if (options is { IsOpen: true }) Guard("page", () => ShowOptions(SavedNote()));
        }
        if (!Ready || !Crossed(2 * StepsPerSecond)) return;
        if (!config.Value.Lines) return;
        Guard("lines", () => VillagerLinesNow());
    }

    void VillagerLinesNow()
    {
        List<Villager> all;
        var players = new List<(Player P, WorldPosition At)>();
        try
        {
            all = Villagers.List().ToList();
            foreach (var p in Players.All)
                if (PosOf(p) is { } pp) players.Add((p, pp));
        }
        catch (KilnUnavailableException) { return; }
        if (players.Count == 0) return;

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

    // A joined game runs no world, so no world tick: its page opens, takes its changes and refreshes on the client's
    // own steps instead. A game that runs the world does all of that in OnPre.
    void OnClientTick(in TickInfo tick)
    {
        if (started || Client.IsHosting || !Client.InGame) return;
        if (options is null)
        {
            if (Ui.Available) OpenUi();
            return;
        }
        while (uiChanges.TryDequeue(out var change)) RunUiChange(change);
        if (++clientSteps % StepsPerSecond == 0 && options.IsOpen) ShowOptions(SavedNote());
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
        // Talking to a villager: a farewell is owed when the player walks off within a minute.
        Guard("farewells", () =>
        {
            if (Villagers.Of(e.Host) is { } v) farewellOwed[(v.Entity, e.Guest)] = Step + 60 * StepsPerSecond;
        });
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
        List<Player> players;
        try
        {
            all = Villagers.List().Where(v => v.Position is not null && VillagerKeys.KeyOf(v.NpcId) == key).ToList();
            players = Players.All.ToList();
        }
        catch (KilnUnavailableException) { return false; }
        (Villager V, Player P, double D)? best = null;
        foreach (var p in players)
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

    // A dedicated server has no host player, so its notices go to kiln.log only; a hosted world's wait until the host's
    // player is in it.
    void SendNewContractNotices()
    {
        var fresh = Legends.Contracts.Notices.Where(n => !noticesSent.Contains(n)).ToList();
        if (fresh.Count == 0) return;
        if (!Client.IsDedicatedServer && (!Client.HasLocalPlayer || Client.LocalPlayer == EntityId.None)) return;
        foreach (var notice in fresh) SendContractNotice(notice);
    }

    void SendContractNotice(string notice)
    {
        noticesSent.Add(notice);
        Log.Warn($"contract: {notice}");
        if (Client.IsDedicatedServer || !Client.HasLocalPlayer || Client.LocalPlayer == EntityId.None) return;
        try
        {
            if (!Chat.Tell(Client.LocalPlayer, notice)) Log.Info("contract: the notice was not shown in chat");
        }
        catch (KilnUnavailableException ex)
        {
            Log.Info($"contract: the notice was not shown in chat: {ex.Message}");
        }
    }

    // ---- Commands

    // The player who ran the command (a player in chat, or the host's own console); never the first player found.
    static Player? Caller(CommandContext c) =>
        c.Source.Player != EntityId.None && Players.Available && Players.Find(c.Source.Player) is { InGame: true } p ? p : null;

    const string NotAPlayer = "Run this as a player in the world (chat, or the Kiln console of the game that hosts it).";

    [Command("legends status", Description = "Living Legends: chapters, side, flags")]
    string Status(CommandContext c) =>
        !Ready ? Idle
        : $"side {State.Side}; flags: {(State.Flags.Count == 0 ? "none" : string.Join(", ", State.Flags))}\n"
          + $"chapters: {(chapters.Loaded.Count == 0 ? "none" : string.Join("; ", chapters.Loaded))}"
          + (chapters.Problems.Count == 0 ? "" : $"\nproblems: {string.Join("; ", chapters.Problems)}");

    [Command("legends villagers", Description = "Every villager key chapters can use, and whether lines are loaded")]
    string ListVillagers(CommandContext c) => string.Join("\n", VillagerKeys.Names.OrderBy(n => n.Value)
        .Select(n => $"{n.Key} = {n.Value}{(chapters.Villagers.TryGetValue(n.Key, out var l) ? $" ({l.Greetings.Count + l.Idle.Count + l.Farewells.Count} lines)" : "")}"));

    [Command("legends lines", Description = "The lines loaded for one villager: legends lines <key>")]
    string ShowLines(CommandContext c, [Greedy] string text = "")
    {
        var key = text.Trim();
        if (!chapters.Villagers.TryGetValue(key, out var l)) return $"No lines for '{key}'. Try legends villagers.";
        return $"{VillagerKeys.NameOf(key)}: {l.Greetings.Count} greetings, {l.Idle.Count} idle, {l.Farewells.Count} farewells, "
               + $"{l.About.Values.Sum(a => a.Count)} about others, {l.When.Count} conditional sets";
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

    [Command("legends intensity", Description = "Lists the shared intensity and each mod's, or sets one: legends intensity gentle|normal|harsh, legends intensity <mod> linked|gentle|normal|harsh, legends intensity link-all")]
    string IntensityCommand(CommandContext c, [Greedy] string text = "")
    {
        var line = text.Trim();
        if (line.Length > 0 && !c.Source.IsAdmin) return "Only an admin sets the intensity.";
        (bool Ok, string Message) answer;
        // A mod's read or write callback runs in here, and whatever it throws is its fault, not the command's.
        try { answer = Links.Command(line); }
        catch (Exception ex)
        {
            Log.Warn($"intensity: '{line}' failed in a mod's setting: {ex.Message}");
            return $"Not set: a mod's setting failed ({ex.Message}).";
        }
        if (line.Length == 0) return answer.Message;
        if (!answer.Ok) Log.Info($"intensity: refused '{line}': {answer.Message}");
        ShowOptions(SavedNote());
        return answer.Message;
    }

    [Command("legends set", Description = "Lists every setting with its value, or sets one with the page's checks: legends set <mod>:<name> <value>")]
    string SetCommand(CommandContext c, [Greedy] string text = "")
    {
        var line = text.Trim();
        if (line.Length == 0) return ListSettings();
        var space = line.IndexOf(' ');
        if (space < 0) return "legends set <mod>:<name> <value> (legends set lists them)";
        if (!c.Source.IsAdmin) return "Only an admin sets a setting.";
        return SetSetting(line[..space], line[(space + 1)..].Trim()).Message;
    }

    string ListSettings()
    {
        var rows = new List<string>
        {
            $"{Id}:intensity {Links.Shared} (choice: Gentle, Normal, Harsh)",
            $"{Id}:lines {OnOff(config.Value.Lines)} (switch)",
            $"{Id}:whatsnew {OnOff(config.Value.WhatsNew)} (switch)",
        };
        foreach (var page in Legends.Settings.Loaded(IsLoaded))
            foreach (var setting in page.Settings)
                rows.Add($"{page.ModId}:{setting.Name} {ReadSetting(page, setting) ?? "(its own settings)"} ({Describe(setting)})");
        return string.Join("\n", rows);
    }

    static string Describe(Setting setting) => setting.Kind switch
    {
        "choice" => $"choice: {string.Join(", ", setting.States)}",
        "number" => $"number {Setting.Format(setting.Min)} to {Setting.Format(setting.Max)}, step {Setting.Format(setting.Step)}",
        "textlist" => "text list, names separated by commas",
        "intensity" => $"intensity: {string.Join(", ", setting.States)}",
        _ => "switch",
    };

    [Command("legends switch", Description = "Lists every switch, or sets one: legends switch <name> on|off")]
    string SwitchCommand(CommandContext c, [Greedy] string text = "")
    {
        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return ListSwitches();
        if (parts.Length != 2 || parts[1] is not ("on" or "off")) return "legends switch <name> on|off (legends switch lists them)";
        if (!c.Source.IsAdmin) return "Only an admin sets a switch.";
        return SetSwitch(parts[0], parts[1] == "on");
    }

    string ListSwitches()
    {
        var rows = new List<string> { $"lines {OnOff(config.Value.Lines)}", $"whatsnew {OnOff(config.Value.WhatsNew)}" };
        foreach (var page in Legends.Settings.Loaded(IsLoaded))
            foreach (var setting in page.Settings.Where(s => s.Kind == "switch"))
                rows.Add($"{page.ModId}:{setting.Name} {(!setting.Readable ? "(its own settings)" : ReadSetting(page, setting) ?? "(unreadable)")}");
        return string.Join("\n", rows);
    }

    [Command("legends welcome now", Description = "Test: opens the welcome window now, seen or not", Permission = CommandPermission.Admin)]
    string WelcomeNow(CommandContext c)
    {
        if (!Ready) return Idle;
        if (options is null) return "No game window here (a dedicated server has no UI).";
        ShowWelcomeToLocalPlayer();
        return "Welcome window opened.";
    }

    // The same call F8 and the pause-menu entry make.
    [Command("legends page", Description = "Opens Kiln's menu on the Living Legends page (your own game only)")]
    string Page(CommandContext c)
    {
        if (options is null) return "No game window here (a dedicated server has no UI).";
        if (Caller(c) is not { } p) return NotAPlayer;
        if (p.Entity != Client.LocalPlayer) return "The page opens only on the game that hosts the world. Use F8 for your own Options.";
        return MenuPage.Open() ? "Living Legends page opened." : MenuPage.NotInMenu;
    }

    [Command("legends welcome show", Description = "Test: opens the welcome on a player's screen, seen or not: legends welcome show [player name]", Permission = CommandPermission.Admin)]
    string WelcomeShow(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (PlayerNamed(c, text) is not { } p) return NoSuchPlayer(text);
        if (p.Entity == Client.LocalPlayer)
        {
            if (options is null) return "No game window here.";
            ShowWelcomeToLocalPlayer();
            return "Welcome window opened.";
        }
        return SendWelcome(p.Entity) ? $"Welcome sent to {p.Name}." : $"Welcome not sent to {p.Name}; kiln.log says why.";
    }

    [Command("legends welcome check", Description = "Test: every player in the world, with their welcome seen or unseen", Permission = CommandPermission.Admin)]
    string WelcomeCheck(CommandContext c)
    {
        if (!Ready) return Idle;
        List<Player> players;
        try { players = Players.All.Where(p => p.InGame).ToList(); }
        catch (KilnUnavailableException) { return "Kiln can't list players here."; }
        if (players.Count == 0) return "Nobody is in the world.";
        var rows = players.Select(p => $"{p.Name} {(Legends.Welcome.HasSeen(Legends.PlayerKey(p.Entity)) ? "seen" : "unseen")}").ToList();
        foreach (var row in rows) Log.Info($"welcome check: {row}");
        return string.Join("\n", rows);
    }

    [Command("legends welcome reset", Description = "Test: makes a player's welcome unseen again; opens it at once for you, and a joined player named in it gets it at their next join", Permission = CommandPermission.Admin)]
    string WelcomeReset(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (PlayerNamed(c, text) is not { } p) return NoSuchPlayer(text);
        var key = Legends.PlayerKey(p.Entity);
        var (ok, why) = Legends.Welcome.Forget(key);
        if (!ok) return $"Not reset: {why}";
        if (p.Entity != Client.LocalPlayer) return $"{p.Name}'s welcome is unseen again; they get it at their next join.";
        if (options is null) return "Your welcome is unseen again, but there is no game window here to open it in.";
        welcomeChecked = true;
        options.OpenWelcome(WelcomeFor(key));
        Log.Info($"welcome: reset for {p.Name}, window opened");
        return "Your welcome is unseen again and open now.";
    }

    // The player a test command names, or with no name the one who ran it.
    static Player? PlayerNamed(CommandContext c, string text)
    {
        var name = text.Trim();
        if (name.Length == 0) return Caller(c);
        try { return Players.All.FirstOrDefault(p => p.InGame && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)); }
        catch (KilnUnavailableException) { return null; }
    }

    static string NoSuchPlayer(string text) =>
        text.Trim().Length == 0 ? NotAPlayer : $"No player called '{text.Trim()}' is in the world. legends welcome check lists them.";

    [Command("legends contract", Description = "The integration contract this core keeps, and its capabilities", Permission = CommandPermission.Everyone)]
    string ContractCommand(CommandContext c)
    {
        static string Has(string part) => Legends.Has(part) ? "yes" : "no";
        var line = $"contract: {Legends.Contract}; items: {Has("items")}; props: {Has("props")}; item-models: {Has("item-models")}; "
                   + $"hip-models: {Has("hip-models")}; colliders: {Has("colliders")}; links: {Has("links")}; packs: {Has("packs")}";
        Log.Info(line);
        return line;
    }

    [Command("legends contract needs", Description = "Test: asks as the mod contract-test for a contract and sends the notice it gets: legends contract needs <n>", Permission = CommandPermission.Admin)]
    string ContractNeeds(CommandContext c, [Greedy] string text = "")
    {
        const string TestMod = "contract-test";
        var needs = text.Trim();
        if (needs.Length == 0) return "legends contract needs <major>.<minor>";
        if (Legends.Supports(needs, TestMod)) return $"{TestMod}: contract {needs} is supported.";
        var notice = Legends.Contracts.NoticeFor(needs, TestMod);
        SendContractNotice(notice);
        return notice;
    }

    [Command("legends whatsnew show", Description = "Test: opens What's new on a player's screen, whatever the switch and their seen mark say: legends whatsnew show [player name]", Permission = CommandPermission.Admin)]
    string WhatsNewShow(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (PlayerNamed(c, text) is not { } p) return NoSuchPlayer(text);
        if (p.Entity == Client.LocalPlayer)
        {
            if (options is null) return "No game window here.";
            ShowWhatsNewToLocalPlayer();
            return "What's new opened.";
        }
        if (!SendWhatsNew(p.Entity)) return $"What's new not sent to {p.Name}; kiln.log says why.";
        Log.Info($"whatsnew: shown to {p.Name} ({Version})");
        return $"What's new sent to {p.Name}.";
    }

    [Command("legends whatsnew reset", Description = "Test: forgets which version a player saw What's new for; opens it at once for you when the switch is on, and a joined player named in it gets it at their next join", Permission = CommandPermission.Admin)]
    string WhatsNewReset(CommandContext c, [Greedy] string text = "")
    {
        const string SwitchOff = "The What's new switch is off: legends switch whatsnew on";
        if (!Ready) return Idle;
        if (PlayerNamed(c, text) is not { } p) return NoSuchPlayer(text);
        var key = Legends.PlayerKey(p.Entity);
        var (ok, why) = Legends.WhatsNew.Forget(key);
        if (!ok) return $"Not reset: {why}";
        if (!config.Value.WhatsNew) return SwitchOff;
        if (p.Entity != Client.LocalPlayer) return $"{p.Name}'s What's new is unseen again; they get it at their next join.";
        if (options is null) return "What's new is unseen again, but there is no game window here to open it in.";
        if (!Legends.WhatsNew.ShouldShow(key, Version, true)) return "What's new is unseen again; it opens after your welcome, which is still unseen.";
        ShowWhatsNewToLocalPlayer();
        return "What's new is unseen again and open now.";
    }

    [Command("legends welcome done", Description = "Marks the welcome seen for you")]
    string WelcomeDone(CommandContext c)
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        Legends.Welcome.MarkSeen(Legends.PlayerKey(p.Entity));
        return "Welcome marked seen.";
    }

    [Command("legends flags check", Description = "Test: every story flag of every player in the world: legends flags check [flag]", Permission = CommandPermission.Admin)]
    string FlagsCheck(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        var only = text.Trim();
        var names = only.Length > 0 ? [only] : Legends.Flags.Names;
        if (names.Count == 0) return "No story flags set in this world yet. legends flags set <flag> <value> sets one for you.";
        List<Player> players;
        try { players = Players.All.Where(p => p.InGame).ToList(); }
        catch (KilnUnavailableException) { return "Kiln can't list players here."; }
        if (players.Count == 0) return "Nobody is in the world.";
        return string.Join("\n", players.Select(p =>
        {
            var key = Legends.PlayerKey(p.Entity);
            return $"{p.Name} ({key}): {string.Join(", ", names.Select(n => $"{n}={Legends.Flags.Get(key, n)}"))}";
        }));
    }

    [Command("legends flags set", Description = "Test: sets one of your story flags through the add-ons' door: legends flags set <flag> <value>", Permission = CommandPermission.Admin)]
    string FlagsSet(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (Caller(c) is not { } p) return NotAPlayer;
        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !long.TryParse(parts[1], out var value)) return "legends flags set <flag> <value>";
        if (!StoryFlags.IsValidName(parts[0])) return "A flag name is lower-case letters, digits, '.', '_' and '-', starting with a letter.";
        return Legends.SetFlag(Legends.PlayerKey(p.Entity), parts[0], value)
            ? $"{parts[0]} = {value} for {p.Name}."
            : $"{parts[0]} not set; kiln.log says why.";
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

    // Comfort and warmth as the game holds them for the player, so a bed's or prop's Comfort has a log line. Core works
    // nothing out itself: a value the snapshot can't read is "?".
    [Command("legends test comfort", Description = "Test: a player's comfort, warm and cold states and body heat as the game holds them: legends test comfort [player name]", Permission = CommandPermission.Admin)]
    string TestComfort(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        if (PlayerNamed(c, text) is not { } p) return NoSuchPlayer(text);
        PlayerSnapshot? read;
        try { read = p.Snapshot(); }
        catch (KilnUnavailableException ex) { return $"Comfort not read: {ex.Message}"; }
        var line = $"comfort: {p.Name} comfort {Known(read?.Comfort)}, warm {YesNo(read?.Check(PlayerStateId.Warm))}, "
                   + $"cold {YesNo(read?.Check(PlayerStateId.Cold))}, body heat {Known(read?.BodyHeat)}/{Known(read?.BodyHeatMax)}";
        Log.Info(line);
        return line;
    }

    static string Known(int? n) => n?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "?";

    static string YesNo(bool? on) => on switch { true => "yes", false => "no", null => "?" };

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
using Kiln;

namespace LivingLegends;

// Vanguards, stage 1 (issue #20). A villager whose legends entry has "role": "vanguard" and who is unlocked in this world
// (flag "vanguard.<key>") can be posted to guard the base he stands in: one Vanguard per base. The player posts him and
// stands him down through his own talk menu (quests/vanguards.json: topics shown by the predicates below) or a command.
//
// - The post is kept in the world's data (LegendState.VanguardPosts) by the base's flame altars, whose ids last across
//   loads (a base's own id changes when an overlapping altar comes or goes), with his spot as a fallback.
// - Base aura: a player inside his base has a protection buff (a game buff by id), on at BaseEnteredEvent, off at
//   BaseLeftEvent. A base's first look only learns where everyone stands, so a player already inside when the world's
//   data loads, or when he is posted, gets it from a look of the core's own.
// - The base's other villagers sometimes say they feel safer ("safer" lines of the Vanguard's entry).
// - Tales of the raid: coming home after time away, a chance that he walks up and tells a tale written for the base's
//   biome, maybe with a gift at the end.
// - Fighting: a posted Vanguard with a combat body watches his base (VillagerCombat's Watch): a civilian until a hostile
//   comes near, then he fights. The bodies are staged in OnBoot (core/Fighters.cs); a chapter turns fighting off with
//   "fight": false.
//
// Every player is handled on their own: their own aura, their own time away, cooldown and tale count.
internal sealed class Vanguards
{
    public const string Role = "vanguard";
    // Protective Barrier ("Increases Physical Resistance."), a buff the player sees in the buff bar. A chapter picks another
    // with "aura"; the candidates are in docs/legends-format.md.
    public const uint DefaultAura = 0xefc72030;
    const ulong Second = 60;
    const string Idle = "Living Legends is idle; kiln.log says why.";

    // Tales of the raid. A homecoming counts after this long out of that base (or out of the world). The chance starts at
    // the design's 20% and grows by 10 points for each homecoming in a row without a tale, up to 60%, so a player who keeps
    // coming home is sure to hear one before long; it starts again at 20% after a tale. After a tale that player hears no
    // other for TaleCooldown, kept in the world's data so leaving and coming back doesn't skip it.
    static readonly TimeSpan TimeAway = TimeSpan.FromMinutes(10), TaleCooldown = TimeSpan.FromMinutes(20);
    const double TaleChance = 0.20, TaleChanceStep = 0.10, TaleChanceMax = 0.60;
    // He comes to stand this far from the player, starts once within TaleNear (or after TaleWalk anyway: the game's walk
    // can end short), and says one line per LineGap, the core's bubble time.
    const double TaleDistance = 2.5, TaleNear = 6;
    const ulong TaleWalk = 20 * Second, LineGap = 6 * Second;

    // "We feel safer": a look every SaferEvery with this chance, then none in that base for SaferCooldown. Roughly one line
    // every four minutes while a player is in the base.
    const ulong SaferEvery = 30 * Second, SaferCooldown = 180 * Second;
    const double SaferChance = 0.25;

    // How near his post a hostile comes before he fights (Kiln's default 25 m is a small base).
    const double AlertRadius = 40;

    readonly LivingLegendsMod core;
    LegendState State => core.State;
    Logger Log => core.ModLog;

    // Villagers given the role for this session by `legends test vanguard`.
    readonly HashSet<string> testRoles = new();
    // Players in game (entity -> player key), kept by Players.JoinedOrPresent and Players.Left: a player who left has no
    // Player to ask.
    readonly Dictionary<EntityId, (string Key, Player Player)> present = new();
    // The base each player stands in, from the base events and the core's own look at an arrival.
    readonly Dictionary<EntityId, BaseId> inBase = new();
    // The aura on each player in a Vanguard's base (core/PlayerBuffs.cs keeps the buff on and renews it).
    readonly Dictionary<EntityId, Aura> auras = new();
    // Posts whose watch order is to give or to check at the next second: after a load, a tale, a chapter reload, an
    // order that ended, or when he comes into the world (Appeared). One look each: a Vanguard not in the world is not
    // looked for again.
    readonly HashSet<string> toOrder = new();
    readonly HashSet<string> suspended = new();
    // Vanguards whose order a talk with them refused, by NpcId (to the post's key): it follows when the talk ends.
    readonly Dictionary<uint, string> inTalk = new();
    readonly List<TaleRun> tales = [];
    // When each post's base may hear its next "safer" line.
    readonly Dictionary<string, ulong> saferAt = new();
    readonly HashSet<string> warned = new();
    bool hooked;

    sealed class Aura
    {
        public uint Buff;
        public string Post = "";
    }

    // Who wants the aura's buff on a player, for core/PlayerBuffs.cs.
    const string BuffHolder = "vanguard";

    sealed class TaleRun
    {
        public string Post = "", Villager = "", PlayerKey = "";
        public uint NpcId, Id;
        public EntityId Player;
        public TaleSpec Tale = new();
        public int Next;
        public bool Talking, Held, Forced;
        public PlayerRef Session;
        public ulong Started, Due;
    }

    public Vanguards(LivingLegendsMod core) => this.core = core;

    // ---- World

    // A client's hosted world ended: what is kept here belongs to it.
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
        present.Clear();
        inBase.Clear();
        auras.Clear();
        toOrder.Clear();
        suspended.Clear();
        inTalk.Clear();
        tales.Clear();
        saferAt.Clear();
        // The next world warns about villager combat being off once again.
        warned.RemoveWhere(w => w.StartsWith("combat:", StringComparison.Ordinal));
    }

    // The world's data is loaded. A fight is not saved: every post gets its watch order again once he is in the world.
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
                Log.Warn($"vanguard: no player events ({ex.Message}); a player already in a Vanguard's base at a load gets no aura until they come in again");
            }
        }
        foreach (var key in State.VanguardPosts.Keys) toOrder.Add(key);
        RefreshPosts();
        // Players who arrived before the world's data: the base events' first look only learned where they stand.
        foreach (var e in present.Keys.ToList())
            if (Players.Find(e) is { } p) Look(p);
        if (State.VanguardPosts.Count > 0) Log.Info($"vanguard: {State.VanguardPosts.Count} post(s) in this world");
    }

    // A chapter reload can turn a Vanguard's fighting on or off.
    public void ChaptersChanged()
    {
        foreach (var key in State.VanguardPosts.Keys) toOrder.Add(key);
        RefreshBases();
    }

    // A merge can leave two saved posts in one base, and removing the last altar can leave none.
    // Only the post selected for a live base may watch it. Keep the others for a split or rebuild.
    public void RefreshPosts()
    {
        if (State.VanguardPosts.Count == 0 || !Bases.Available) return;
        // Bases.All also checks the stations.read row, which Available does not. Without a list, suspend nothing.
        IReadOnlyList<BaseInfo> bases;
        try { bases = Bases.All; }
        catch (KilnUnavailableException) { return; }
        var active = new HashSet<string>();
        foreach (var b in bases)
            if (PostFor(b) is { } found) active.Add(found.Key);
        foreach (var (key, post) in State.VanguardPosts)
        {
            if (active.Contains(key))
            {
                if (suspended.Remove(key)) toOrder.Add(key);
                continue;
            }
            if (!suspended.Add(key)) continue;
            inTalk.Remove(post.NpcId);
            foreach (var t in tales.Where(t => t.Post == key).ToList()) EndTale(t, told: false);
            if (FindVillager(post.Villager, post.NpcId, null) is { } v) EndWatch(v, post.Villager);
        }
    }

    public void RefreshBases()
    {
        foreach (var entity in present.Keys)
            if (Players.Find(entity) is { InGame: true } player) Look(player);
    }

    // ---- Role and unlock

    public static string FlagOf(string key) => $"vanguard.{key}";

    static string Name(string key) => VillagerKeys.NameOf(key);

    VillagerLines? Lines(string key) => core.Chapters.Villagers.TryGetValue(key, out var l) ? l : null;

    public bool HasRole(string key) =>
        testRoles.Contains(key) || string.Equals(Lines(key)?.Role, Role, StringComparison.OrdinalIgnoreCase);

    public bool Unlocked(string key) => State.Flags.Contains(FlagOf(key));

    public void Unlock(string key)
    {
        if (!core.Ready) { Log.Warn($"vanguard: cannot unlock {Name(key)} before world data is ready"); return; }
        if (!State.Flags.Add(FlagOf(key))) return;
        Log.Info($"vanguard: {Name(key)} unlocked in this world{(HasRole(key) ? "" : " (no chapter gives them the vanguard role yet)")}");
    }

    public string TestRole(string key)
    {
        testRoles.Add(key);
        Unlock(key);
        return $"{Name(key)} is a Vanguard for this session and unlocked. Stand them in a base and talk to them: \"Guard this base.\" (or legends vanguard post {key}).";
    }

    bool FightsOn(string key) => Lines(key)?.Vanguard?.Fight != false;

    // ---- Posts

    (string Key, VanguardPost Post)? PostOf(uint npcId)
    {
        foreach (var (k, p) in State.VanguardPosts)
            if (p.NpcId == npcId) return (k, p);
        return null;
    }

    (string Key, VanguardPost Post)? PostOfVillager(string villager)
    {
        foreach (var (k, p) in State.VanguardPosts)
            if (p.Villager == villager) return (k, p);
        return null;
    }

    public bool IsPosted(uint npcId) => PostOf(npcId) is not null;

    // Any copy of him guards a base: then he can't be a Sidekick.
    public bool IsVanguard(string key) => PostOfVillager(key) is not null;

    static BaseInfo? BaseAt(WorldPosition at)
    {
        try { return Bases.At(at); }
        catch (KilnUnavailableException) { return null; }
    }

    static BaseInfo? BaseById(BaseId id)
    {
        try { return Bases.Get(id); }
        catch (KilnUnavailableException) { return null; }
    }

    // The post of a base: one of its altars is the post's, or (every one of those altars gone) his spot lies in it. The
    // post follows the base's altars as they change.
    (string Key, VanguardPost Post)? PostFor(BaseInfo b)
    {
        foreach (var (k, p) in State.VanguardPosts)
            if (p.At is { } at && b.InBox(at.ToPosition()) && BaseAt(at.ToPosition())?.Id == b.Id) return Seen(k, p, b);
        foreach (var (k, p) in State.VanguardPosts)
            if (p.Altars.Any(a => b.Altars.Any(x => x.Id.Value == a)) &&
                (p.At is null || BaseAt(p.At.ToPosition()) is null)) return Seen(k, p, b);
        return null;
    }

    (string Key, VanguardPost Post)? PostFor(BaseId id) => id.IsNone ? null : BaseById(id) is { } b ? PostFor(b) : null;

    static (string, VanguardPost) Seen(string key, VanguardPost p, BaseInfo b)
    {
        var now = b.Altars.Select(a => a.Id.Value).ToList();
        if (!now.OrderBy(g => g).SequenceEqual(p.Altars.OrderBy(g => g))) p.Altars = now;
        return (key, p);
    }

    static string Label(BaseInfo b) =>
        string.IsNullOrWhiteSpace(b.Name)
            ? $"the base at {Spot.Of(new WorldPosition((b.Min.X + b.Max.X) / 2, (b.Min.Y + b.Max.Y) / 2, (b.Min.Z + b.Max.Z) / 2))}"
            : b.Name;

    // The Vanguard guarding the base at this place, or null.
    public string? VanguardAt(WorldPosition at) => BaseAt(at) is { } b ? PostFor(b)?.Post.Villager : null;

    // ---- The talk menu: quests/vanguards.json gives every Vanguard one shared dialogue, as Sidekicks have. The context's
    // NpcId and Npc say which villager it is about.

    public void Register()
    {
        foreach (var key in VillagerKeys.Names.Keys)
        {
            var k = key;
            Quests.RegisterAction($"legends.unlock_vanguard.{k}", _ => { Unlock(k); return Task.CompletedTask; });
        }
        Quests.RegisterPredicate("legends.vanguard.post", c => core.VanguardsOn && VillagerKeys.KeyOf(c.NpcId) is { } k && CanPost(k, c.Npc));
        Quests.RegisterPredicate("legends.vanguard.standdown", c => core.Ready && PostOf(c.NpcId) is not null);
        Quests.RegisterAction("legends.vanguard.post", c => FromMenu(c, (p, k) => Post(p, k, c.NpcId)));
        Quests.RegisterAction("legends.vanguard.standdown", c => FromMenu(c, (_, k) => StandDown(k, c.NpcId)));
    }

    // He has the role, is unlocked, guards nothing yet, is nobody's Sidekick, and stands in a base without a Vanguard.
    bool CanPost(string key, EntityId npc)
    {
        if (!core.Ready || !HasRole(key) || !Unlocked(key) || npc == EntityId.None) return false;
        if (core.IsSidekick(key) || Villagers.Of(npc) is not { } v || IsPosted(v.NpcId) || v.Position is not { } at) return false;
        return BaseAt(at) is { } b && PostFor(b) is null;
    }

    Task FromMenu(QuestActionContext c, Func<Player, string, string> run)
    {
        if (VillagerKeys.KeyOf(c.NpcId) is not { } key) { Log.Warn($"vanguard: a topic was picked at an unknown villager (NpcId 0x{c.NpcId:x8})"); return Task.CompletedTask; }
        if (c.Player is not { } p) { Log.Warn($"vanguard: {Name(key)}: a topic was picked with no player in game"); return Task.CompletedTask; }
        Log.Info($"vanguard: {p.Name} to {Name(key)}: {run(p, key)}");
        return Task.CompletedTask;
    }

    // npcId: the villager talked to (a crafter's base copies share his key); 0 for the one nearest the player.
    public string Post(Player p, string key, uint npcId = 0)
    {
        if (!core.Ready) return Idle;
        if (!HasRole(key)) return $"{Name(key)} is not a Vanguard: no chapter gives them \"role\": \"vanguard\".";
        if (!Unlocked(key)) return $"{Name(key)} is not unlocked as a Vanguard in this world yet.";
        if (core.IsSidekick(key)) return $"{Name(key)} is a Sidekick now; send them home first.";
        if (FindVillager(key, npcId, p) is not { } v || v.Position is not { } at) return $"{Name(key)} is not in this world.";
        if (PostOf(v.NpcId) is { } mine) return $"{Name(key)} already guards {mine.Post.BaseName}.";
        if (BaseAt(at) is not { } b) return $"{Name(key)} is not standing in a base.";
        if (PostFor(b) is { } other) return $"{Label(b)} already has a Vanguard: {Name(other.Post.Villager)}.";

        // He watches from his home when it is in this base (where his routine keeps him), else from where he stands.
        var from = v.Home is { } h && BaseAt(h)?.Id == b.Id ? h : at;
        var post = new VanguardPost
        {
            Villager = key, NpcId = v.NpcId, Altars = b.Altars.Select(a => a.Id.Value).ToList(), At = Spot.Of(from),
            BaseName = Label(b), PostedBy = p.Name ?? "", Level = LevelOf(p),
        };
        // The base's id is one of its altars'. An older post can hold that key while its own altars moved on (the base was
        // split): this post then gets a key of its own.
        var postKey = b.Id.Value.ToString();
        while (State.VanguardPosts.ContainsKey(postKey)) postKey = Guid.NewGuid().ToString();
        State.VanguardPosts[postKey] = post;
        // Posted at a station job: the job ends without its walk back, so its Stay would keep him at the station for
        // good (a watch order ends it, but not every Vanguard gets one).
        if (core.ClaimVillager(v.Entity)) v.Release();
        // Players already inside get no enter event.
        var aura = AuraOf(key);
        foreach (var (who, id) in inBase)
            if (id == b.Id) AuraOn(who, postKey, aura);
        Log.Info($"vanguard: {Name(key)} guards {post.BaseName} from {post.At}, posted by {post.PostedBy}");
        // From the talk menu the talk is still open, which refuses a fight order: then it follows when the talk ends.
        if (!GiveOrder(postKey, post)) toOrder.Add(postKey);
        return $"{Name(key)} guards {post.BaseName}.";
    }

    // Any player may stand a Vanguard down: he guards the base for everyone in the world.
    public string StandDown(string key, uint npcId = 0)
    {
        if (!core.Ready) return Idle;
        if ((npcId != 0 ? PostOf(npcId) : PostOfVillager(key)) is not { } found) return $"{Name(key)} guards no base.";
        var (postKey, post) = found;
        State.VanguardPosts.Remove(postKey);
        toOrder.Remove(postKey);
        inTalk.Remove(post.NpcId);
        saferAt.Remove(postKey);
        suspended.Remove(postKey);
        foreach (var listener in State.Listeners.Values) listener.LeftAt.Remove(postKey);
        foreach (var t in tales.Where(t => t.Post == postKey).ToList()) EndTale(t, told: false);
        foreach (var (who, a) in auras.ToList())
            if (a.Post == postKey) AuraOff(who);
        if (FindVillager(post.Villager, post.NpcId, null) is { } v) EndWatch(v, key);
        RefreshPosts();
        RefreshBases();
        Log.Info($"vanguard: {Name(post.Villager)} stands down from {post.BaseName}");
        return $"{Name(post.Villager)} stands down.";
    }

    int? LevelOf(Player p)
    {
        try { return p.Progression.Level is var level && level > 0 ? Math.Clamp(level, 1, 60) : null; }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException)
        {
            WarnOnce("level", $"vanguard: could not read the posting player's level: {ex.Message}; using the default");
            return null;
        }
    }

    public string Status()
    {
        var rows = State.VanguardPosts.Select(pair =>
        {
            var (key, p) = pair;
            if (suspended.Contains(key)) return $"{Name(p.Villager)}: post at {p.BaseName} suspended after the base changed";
            var v = FindVillager(p.Villager, p.NpcId, null);
            var fight = !FightsOn(p.Villager) ? "fighting off (chapter)"
                : !Fighters.Has(p.Villager) ? "no combat body (guards without fighting)"
                // Before "not in the world" (#52): with villager combat off he would not fight there either.
                : !VillagerCombat.Available ? $"can't fight: villager combat is off on this Kiln: {Fighters.WhyCombatOff()}"
                : v is null ? "not in the world now"
                : VillagerCombat.Get(v) is { } snap ? $"{snap.Mode}, {snap.Order}"
                : "no fight order yet";
            return $"{Name(p.Villager)} guards {p.BaseName} (posted by {p.PostedBy}, level {p.Level?.ToString() ?? "default"}); {fight}";
        }).ToList();
        var unlocked = State.Flags.Where(f => f.StartsWith("vanguard.", StringComparison.Ordinal)).Select(f => f[9..]).ToList();
        var roles = VillagerKeys.Names.Keys.Where(HasRole).ToList();
        return (rows.Count == 0 ? "No Vanguards posted." : string.Join("\n", rows))
               + $"\nunlocked: {(unlocked.Count == 0 ? "none" : string.Join(", ", unlocked.Select(Name)))}"
               + $"\nvanguard role: {(roles.Count == 0 ? "none" : string.Join(", ", roles.Select(Name)))}"
               + $"\nplayers in range of the aura: {auras.Count}";
    }

    // ---- Fighting

    // Gives a post's Vanguard his watch order, or ends it when the chapter turned fighting off. False: he is not in the
    // world now, and Appeared gives it when he comes. A tale's hold would end with a fight order: the tale's end gives
    // it. A talk with him refuses the order until it is over: then the talk's end gives it (StateChanged).
    bool GiveOrder(string key, VanguardPost post)
    {
        if (suspended.Contains(key)) return true;
        // Only the Fighters get a body in OnBoot: anyone else never had an order of ours.
        if (!Fighters.Has(post.Villager))
        {
            if (FightsOn(post.Villager)) WarnOnce($"body:{post.Villager}", $"vanguard: {Name(post.Villager)} has no combat body in this build (a crafter on his own skeleton waits for Kiln's phase 2); guards without fighting");
            return true;
        }
        if (FindVillager(post.Villager, post.NpcId, null) is not { } v) return !FightsOn(post.Villager);
        if (!VillagerCombat.Available)
        {
            // Once per reason (#52); the change itself is logged as it happens (LivingLegendsMod.OnCapabilityChanged).
            var why = Fighters.WhyCombatOff();
            if (FightsOn(post.Villager)) WarnOnce($"combat:{why}", $"vanguard: villager combat is off on this Kiln: {why}; Vanguards guard without fighting");
            return true;
        }
        var mine = VillagerCombat.Get(v) is { } snap && snap.Owner?.Id == LivingLegendsMod.Id ? snap : null;
        if (!FightsOn(post.Villager))
        {
            if (mine is null) return true;
            EndWatch(v, post.Villager);
            return true;
        }
        if (mine is { Order: VillagerFightOrder.Watch }) return true;
        if (tales.Any(t => t.NpcId == post.NpcId)) return true; // EndTale schedules the watch.
        if (!VillagerCombat.CanFight(v))
        {
            WarnOnce($"body:{post.NpcId}", $"vanguard: {Name(post.Villager)} has no combat body in this start (villagers.combat.body in kiln.log says why); guards without fighting");
            return true;
        }
        var style = Fighters.StyleOf(post.Villager);
        var at = post.At?.ToPosition() ?? v.Position!.Value;
        // Down at his base, he gets up and goes on watching.
        var r = VillagerCombat.Fight(v, new VillagerFightOrder.Watch(at, AlertRadius, TimeSpan.Zero),
            new VillagerFightOptions { Style = style, Level = post.Level, Downed = new VillagerDownedPolicy { Then = VillagerDownedOutcome.Recover } });
        if (r.Ok) { Log.Info($"vanguard: {Name(post.Villager)} watches {post.BaseName} ({style}, alert {AlertRadius:0} m)"); return true; }
        if (r.Refusal == VillagerCombatRefusal.Busy)
        {
            // His state leaves WaitingCloseToPlayer when the talk ends; Watch makes Kiln look at it four times a second.
            Villagers.Watch(v.Entity);
            inTalk[v.NpcId] = key;
            return true;
        }
        Log.Warn($"vanguard: {Name(post.Villager)}: watch order refused: {r.Refusal} ({r.Reason}); guards without fighting");
        return true;
    }

    // Each post once. One whose Vanguard is not in the world waits for Appeared.
    void Orders()
    {
        foreach (var key in toOrder.ToList())
        {
            toOrder.Remove(key);
            if (State.VanguardPosts.TryGetValue(key, out var post)) GiveOrder(key, post);
        }
    }

    // A villager came into the world, or was there when the core subscribed (Villagers.AppearedOrPresent, #30: those
    // already there first, then each one that appears, and again after he went and came back): a posted one gets his
    // watch at the next second.
    void Appeared(Villager v)
    {
        if (core.Ready && PostOf(v.NpcId) is { } found) toOrder.Add(found.Key);
    }

    // A talk with a Vanguard ended (the state a fight order's Busy refusal reads): the order it held up.
    public void StateChanged(VillagerStateEvent e)
    {
        if (e.From != VillagerState.WaitingCloseToPlayer || !inTalk.Remove(e.NpcId, out var key)) return;
        if (State.VanguardPosts.TryGetValue(key, out var post) && post.NpcId == e.NpcId && !GiveOrder(key, post)) toOrder.Add(key);
    }

    void EndWatch(Villager v, string key)
    {
        if (VillagerCombat.Get(v) is not { Order: VillagerFightOrder.Watch } snap || snap.Owner?.Id != LivingLegendsMod.Id) return;
        var r = VillagerCombat.Stand(v);
        if (!r.Ok) Log.Warn($"vanguard: {Name(key)}: stand down refused: {r.Refusal} ({r.Reason})");
    }

    public void CombatChanged(VillagerCombatChangedEvent e)
    {
        if (PostOf(e.Villager.NpcId) is not { } found) return;
        if (e.Owner?.Id != LivingLegendsMod.Id)
        {
            if (e.Order is null) toOrder.Add(found.Key);
            return;
        }
        Log.Info($"vanguard: {Name(found.Post.Villager)}: {e.From} -> {e.To} ({e.Reason}{(e.Reason == VillagerCombatChange.Refused ? $": {e.Refusal}, {e.RefusalReason}" : "")})");
        // His order ended though he is still posted (he left the world, say): order him again once he is back. Kiln
        // refusing his switch to a fighter later (#39: a Recover after a downing, an alarm) keeps the Watch his: he
        // is a civilian of his base again, his routine takes over, and he still watches from his post (Order is the
        // watch), so nothing is ordered twice. A Refused that drops the order gets the watch again.
        if (e.Order is null && e.Reason is not VillagerCombatChange.Stand and not VillagerCombatChange.ModUnloaded)
            toOrder.Add(found.Key);
    }

    // ---- Base aura and players

    uint AuraOf(string key)
    {
        if (Lines(key)?.Vanguard?.Aura is not { Length: > 0 } text) return DefaultAura;
        if (PlayerBuffs.TryParseId(text, out var id)) return id;
        WarnOnce($"aura:{key}", $"vanguard: {Name(key)}'s \"aura\" \"{text}\" is not a buff id (\"0x1234abcd\"); using 0x{DefaultAura:x8}");
        return DefaultAura;
    }

    void Arrived(Player p)
    {
        if (!core.Started) return;
        if (present.TryGetValue(p.Entity, out var old) && old.Player.JoinedStep != p.JoinedStep) Gone(old.Player);
        present[p.Entity] = (core.CompanionPlayerKey(p), p);
        if (core.Ready) Look(p, arriving: true);
    }

    void Gone(Player p)
    {
        if (!core.Started || !present.TryGetValue(p.Entity, out var old) || old.Player.JoinedStep != p.JoinedStep) return;
        LeftBase(p.Entity);
        inBase.Remove(p.Entity);
        present.Remove(p.Entity);
    }

    // Where a player stands now, for an arrival the base events' first look only learned.
    void Look(Player p, bool arriving = false)
    {
        BaseInfo? b;
        try { b = Bases.Of(p.Entity); }
        catch (KilnUnavailableException) { return; }
        var post = b is null ? null : PostFor(b);
        if (auras.TryGetValue(p.Entity, out var old) && old.Post != post?.Key) LeftBase(p.Entity);
        if (b is null)
        {
            inBase.Remove(p.Entity);
            AuraOff(p.Entity);
            return;
        }
        inBase[p.Entity] = b.Id;
        if (post is { } found)
        {
            AuraOn(p.Entity, found.Key, AuraOf(found.Post.Villager));
            if (arriving) MaybeTale(p, found.Key, found.Post, force: false);
        }
        else AuraOff(p.Entity);
    }

    public void Entered(BaseEnteredEvent e)
    {
        var post = PostFor(e.Base);
        if (auras.TryGetValue(e.Player, out var old) && old.Post != post?.Key) LeftBase(e.Player);
        inBase[e.Player] = e.Base;
        if (post is not { } found) { AuraOff(e.Player); return; }
        AuraOn(e.Player, found.Key, AuraOf(found.Post.Villager));
        if (Players.Find(e.Player) is { } p)
        {
            present.TryAdd(p.Entity, (core.CompanionPlayerKey(p), p));
            var why = MaybeTale(p, found.Key, found.Post, force: false);
            if (why is not null) Log.Info($"vanguard: {p.Name} came home to {found.Post.BaseName}: {why}");
        }
    }

    public void Left(BaseLeftEvent e)
    {
        // Already in the next base (its enter came first): that one counts.
        if (inBase.TryGetValue(e.Player, out var now) && now != e.Base) return;
        if (e.Reason == BaseLeaveReason.PlayerLeft && present.TryGetValue(e.Player, out var current) && ((PlayerRef)current.Player).IsOnline) return;
        inBase.Remove(e.Player);
        LeftBase(e.Player);
    }

    void LeftBase(EntityId player)
    {
        RememberDeparture(player);
        foreach (var t in tales.Where(t => t.Player == player).ToList()) EndTale(t, told: false);
        AuraOff(player);
    }

    void RememberDeparture(EntityId player)
    {
        if (auras.TryGetValue(player, out var a) && present.TryGetValue(player, out var owner) && owner.Key.Length > 0)
            Listener(owner.Key).LeftAt[a.Post] = DateTime.UtcNow;
    }

    public void WorldStopping()
    {
        foreach (var player in auras.Keys) RememberDeparture(player);
    }

    void AuraOn(EntityId player, string post, uint buff)
    {
        if (auras.TryGetValue(player, out var a))
        {
            a.Post = post;
            if (a.Buff == buff) return;
            AuraOff(player);
        }
        auras[player] = new Aura { Buff = buff, Post = post };
        core.Buffs.On(player, buff, BuffHolder);
    }

    void AuraOff(EntityId player)
    {
        if (auras.Remove(player, out var a)) core.Buffs.Off(player, a.Buff, BuffHolder);
    }

    // ---- Tales of the raid

    TaleListener Listener(string who)
    {
        if (!State.Listeners.TryGetValue(who, out var l)) State.Listeners[who] = l = new TaleListener();
        return l;
    }

    // A homecoming: a tale maybe. Null when one starts, else why not (for the log and `legends test tale`). force: no time
    // away, cooldown or chance (the test command).
    public string? MaybeTale(Player p, string postKey, VanguardPost post, bool force)
    {
        var who = core.CompanionPlayerKey(p);
        if (who.Length == 0) return "Kiln has no persistent character or account id for this player";
        if (tales.Any(t => t.Player == p.Entity)) return "a tale is being told to them already";
        if (tales.Any(t => t.NpcId == post.NpcId)) return $"{Name(post.Villager)} is telling another player a tale";
        var now = DateTime.UtcNow;
        var listener = Listener(who);
        if (!force)
        {
            if (!listener.LeftAt.Remove(postKey, out var left)) return "no previous departure from this post";
            if (now - left < TimeAway) return $"away only {(now - left).TotalMinutes:0.0} min";
            if (listener.NextTale is { } next && now < next) return $"no tale before {next.ToLocalTime():HH:mm}";
        }
        if (FindVillager(post.Villager, post.NpcId, p) is not { } v || v.Position is null) return $"{Name(post.Villager)} is not in the world";
        if (VillagerCombat.Available && VillagerCombat.Get(v) is { Mode: not VillagerCombatMode.Civilian }) return $"{Name(post.Villager)} is fighting";
        listener.Heard.TryGetValue(post.Villager, out var heard);
        if (PickTale(post, heard, force) is not { } tale) return $"no tale written for {Name(post.Villager)} in this biome (or only the last one told)";
        if (!force)
        {
            var chance = Math.Min(TaleChanceMax, TaleChance + TaleChanceStep * listener.Misses);
            if (Random.Shared.NextDouble() >= chance)
            {
                listener.Misses++;
                return $"no tale this time ({chance:P0}); next time {Math.Min(TaleChanceMax, chance + TaleChanceStep):P0}";
            }
        }
        StartTale(p, who, postKey, post, v, tale, force);
        return null;
    }

    // The base's biome's tales, else the "any" tales: a tale whose gift needs more tales heard waits, and never the one
    // told last (unless forced and there is no other).
    TaleSpec? PickTale(VanguardPost post, TalesHeard? heard, bool force)
    {
        if (Lines(post.Villager)?.Vanguard is not { } vg) return null;
        string? biome = null;
        if (post.At is { } at)
        {
            try { biome = LivingLegendsMod.BiomeAt(at.ToPosition()); }
            catch (KilnUnavailableException ex) { WarnOnce("biome", $"vanguard: no biome map ({ex.Message}); only \"any\" tales are told"); }
        }
        var count = heard?.Count ?? 0;
        List<TaleSpec> Eligible(string name) => vg.Tales
            .Where(kv => string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase))
            .SelectMany(kv => kv.Value)
            .Where(t => t.Lines.Count > 0 && (t.Gift is null || count >= t.Gift.MinTales)).ToList();
        var pools = new List<List<TaleSpec>>();
        if (biome is not null) pools.Add(Eligible(biome));
        pools.Add(Eligible("any"));
        foreach (var pool in pools)
        {
            var fresh = pool.Where(t => heard is null || TaleId(t) != heard.Last).ToList();
            if (fresh.Count > 0) return fresh[Random.Shared.Next(fresh.Count)];
            if (force && pool.Count > 0) return pool[0];
        }
        return null;
    }

    // FNV-1a of the tale's lines: which tale was told last, the same across loads and however the chapters are ordered.
    static uint TaleId(TaleSpec t)
    {
        var h = 2166136261u;
        foreach (var ch in string.Join('\n', t.Lines))
        {
            h ^= ch;
            h *= 16777619u;
        }
        return h;
    }

    void StartTale(Player p, string who, string postKey, VanguardPost post, Villager v, TaleSpec tale, bool force)
    {
        var run = new TaleRun
        {
            Post = postKey, Villager = post.Villager, PlayerKey = who, NpcId = post.NpcId, Id = TaleId(tale), Player = p.Entity,
            Tale = tale, Started = core.Step, Session = (PlayerRef)p, Forced = force,
        };
        // He walks up and stands by the player for the whole tale: a hold keeps his routine from taking him away.
        if (LivingLegendsMod.PosOf(p) is { } pp && v.Position is { } vp && Villagers.CanHold)
        {
            var d = vp.DistanceTo(pp);
            var spot = d <= TaleDistance ? vp
                : new WorldPosition(pp.X + (vp.X - pp.X) * TaleDistance / d, pp.Y + (vp.Y - pp.Y) * TaleDistance / d, pp.Z + (vp.Z - pp.Z) * TaleDistance / d);
            var hold = TimeSpan.FromSeconds((double)(TaleWalk + LineGap * (ulong)(tale.Lines.Count + 1)) / Second);
            try { v.HoldAt(spot, hold); run.Held = true; }
            catch (Exception ex) when (ex is NotSupportedException or ArgumentException or KeyNotFoundException or InvalidOperationException)
            {
                v.Release();
                Log.Warn($"vanguard: {Name(post.Villager)}: HoldAt refused ({ex.Message}); tells the tale where he stands");
            }
        }
        core.ClaimVillager(v.Entity);
        tales.Add(run);
        Log.Info($"vanguard: {Name(post.Villager)} walks up to {p.Name} with a tale ({tale.Lines.Count} lines{(tale.Gift is { } g ? $", gift {g.Item}" : "")})");
    }

    void Tales()
    {
        foreach (var t in tales.ToList())
        {
            var p = t.Session.IsOnline ? Players.Find(t.Player) : null;
            var v = FindVillager(t.Villager, t.NpcId, null);
            if (p is null || v is null) { EndTale(t, told: false); continue; }
            // A hostile came near: the fight comes first.
            if (VillagerCombat.Available && VillagerCombat.Get(v) is { Mode: not VillagerCombatMode.Civilian }) { EndTale(t, told: false); continue; }
            var distance = v.Position is { } vp && LivingLegendsMod.PosOf(p) is { } pp ? vp.DistanceTo(pp) : double.PositiveInfinity;
            if (distance > LivingLegendsMod.TalkRange && (t.Talking || core.Step >= t.Started + TaleWalk))
            {
                EndTale(t, told: false);
                continue;
            }
            if (!t.Talking)
            {
                if (distance > TaleNear && core.Step < t.Started + TaleWalk) continue;
                t.Talking = true;
                t.Due = core.Step;
            }
            if (core.Step < t.Due) continue;
            if (t.Next < t.Tale.Lines.Count)
            {
                if (!core.Say(v, LivingLegendsMod.Fill(t.Tale.Lines[t.Next], p), p))
                {
                    EndTale(t, told: false, v, p);
                    continue;
                }
                t.Next++;
                t.Due = core.Step + LineGap;
                continue;
            }
            EndTale(t, told: true, v, p);
        }
    }

    void EndTale(TaleRun t, bool told, Villager? v = null, Player? p = null)
    {
        tales.Remove(t);
        v ??= FindVillager(t.Villager, t.NpcId, null);
        // Let go of the tale's hold; a fight has a hold of its own, which stays.
        if (t.Held && v is { IsHeld: true } && !(VillagerCombat.Available && VillagerCombat.Get(v) is { Mode: not VillagerCombatMode.Civilian }))
            v.Release();
        // A hold could have ended his watch: check it.
        if (State.VanguardPosts.ContainsKey(t.Post)) toOrder.Add(t.Post);
        if (!told) { Log.Info($"vanguard: {Name(t.Villager)}'s tale was cut short"); return; }
        var listener = Listener(t.PlayerKey);
        if (!t.Forced)
        {
            listener.Misses = 0;
            listener.NextTale = DateTime.UtcNow + TaleCooldown;
        }
        if (!listener.Heard.TryGetValue(t.Villager, out var heard)) listener.Heard[t.Villager] = heard = new TalesHeard();
        heard.Count++;
        heard.Last = t.Id;
        Log.Info($"vanguard: {Name(t.Villager)} told {p?.Name} tale {heard.Count}");
        if (t.Tale.Gift is { Item.Length: > 0 } g && p is not null) _ = Give(p, g, t.Villager);
    }

    async Task Give(Player p, GiftSpec g, string key)
    {
        try
        {
            var r = await Items.Give(p.Entity, g.Item, Math.Max(1, g.Count), options: GiveOptions.Notify);
            if (r.Succeeded) Log.Info($"vanguard: {Name(key)} gave {p.Name} {r.Done} x {g.Item}");
            else Log.Warn($"vanguard: {Name(key)}'s gift {g.Item} not given to {p.Name}: {r.Status} {r.Message}");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException)
        {
            Log.Warn($"vanguard: {Name(key)}'s gift {g.Item} not given to {p.Name}: {ex.Message}");
        }
    }

    // ---- "We feel safer": another villager of the base, near a player there, says one of the Vanguard's safer lines.

    void Safer()
    {
        List<Villager>? all = null;
        foreach (var (key, post) in State.VanguardPosts)
        {
            if (Lines(post.Villager)?.Vanguard?.Safer is not { Count: > 0 } lines) continue;
            if (saferAt.TryGetValue(key, out var at) && core.Step < at) continue;
            var here = auras.Where(kv => kv.Value.Post == key).Select(kv => Players.Find(kv.Key)).OfType<Player>()
                .Select(p => (P: p, At: LivingLegendsMod.PosOf(p))).Where(x => x.At is not null).ToList();
            if (here.Count == 0 || Random.Shared.NextDouble() >= SaferChance) continue;
            try { all ??= Villagers.List().ToList(); }
            catch (KilnUnavailableException) { return; }
            var (p, pp) = here[Random.Shared.Next(here.Count)];
            var speakers = all.Where(v => v.NpcId != post.NpcId && !core.OnDuty(v.NpcId) && !tales.Any(t => t.NpcId == v.NpcId)
                                          && v.Position is { } vp && vp.DistanceTo(pp!.Value) <= LivingLegendsMod.TalkRange
                                          && BaseAt(vp) is { } b && PostFor(b)?.Key == key).ToList();
            if (speakers.Count == 0) continue;
            var s = speakers[Random.Shared.Next(speakers.Count)];
            // One bubble for every player near him: with more than one, no line naming one of them.
            var crowd = Players.All.Count(x => LivingLegendsMod.PosOf(x) is { } at && at.DistanceTo(s.Position!.Value) <= LivingLegendsMod.TalkRange) > 1;
            var pool = lines.Where(l => !crowd || !LivingLegendsMod.Names(l)).ToList();
            if (pool.Count == 0) continue;
            saferAt[key] = core.Step + SaferCooldown;
            core.Say(s, LivingLegendsMod.Fill(pool[Random.Shared.Next(pool.Count)], p), p);
        }
    }

    // ---- Every second

    public void Tick()
    {
        if (tales.Count > 0) Tales();
        if (toOrder.Count > 0) Orders();
        if (core.Crossed(SaferEvery) && State.VanguardPosts.Count > 0) Safer();
    }

    // A test: a tale now for the player in the base they stand in, without the time away, the cooldown or the chance.
    public string ForceTale(Player p)
    {
        if (!core.Ready) return Idle;
        if (!inBase.TryGetValue(p.Entity, out var id) || PostFor(id) is not { } found) return "You are not in a base with a Vanguard.";
        return MaybeTale(p, found.Key, found.Post, force: true) is { } why ? $"No tale: {why}." : $"{Name(found.Post.Villager)} walks up with a tale.";
    }

    // The post of the base the player stands in. Its NpcId says which copy of a crafter guards it.
    public VanguardPost? PostHere(Player p) => inBase.TryGetValue(p.Entity, out var id) && PostFor(id) is { } f ? f.Post : null;

    // ---- Helpers

    void WarnOnce(string what, string text)
    {
        if (warned.Add(what)) Log.Warn(text);
    }

    Villager? FindVillager(string key, uint npcId, Player? near)
    {
        List<Villager> matches;
        try { matches = Villagers.List().Where(v => v.Position is not null && (npcId != 0 ? v.NpcId == npcId : VillagerKeys.KeyOf(v.NpcId) == key)).ToList(); }
        catch (KilnUnavailableException) { return null; }
        if (near is null || matches.Count < 2 || LivingLegendsMod.PosOf(near) is not { } at) return matches.FirstOrDefault();
        return matches.OrderBy(v => v.Position!.Value.DistanceTo(at)).First();
    }
}

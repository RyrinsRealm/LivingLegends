using Kiln;

namespace LivingLegends;

// Sidekicks, stage 2: what a Sidekick brings while he is with his player (issue #32).
//
// - Role buff: while he follows his player and is within NearDistance of them, that player has his role's buff (the
//   chapter's "sidekick": { "buffs": [...] }, game buff ids), kept on by core/PlayerBuffs.cs. It comes off when he waits,
//   goes home or is swapped, when the player leaves, and when they are farther apart. A list of more than one takes turns,
//   one at a time, SongTime each (a bard's songs). Each player has their own.
// - Biome lines: a line when he comes into a biome other than the one he last spoke about ("biomes": { "<biome>": [...] }),
//   and now and then an idle line about where he is (that biome's lines and "any"). Never mid-fight, never the same line
//   twice in a row, and a cooldown between any two. Said through the core's Say, as every other line.
internal sealed partial class Sidekicks
{
    // How near his player he is for the buff: well past his follow distance, so a few steps of a fight or a glide's start
    // don't flicker it, and inside the 40 m where his catch-up brings him back.
    const double NearDistance = 30;
    // Each of a list's buffs (a bard's songs) holds this long before the next. Long enough to be felt through a fight,
    // short enough that a session hears every song.
    const ulong SongTime = 300 * Second;
    // Biome lines. A new biome counts once he has been in it BiomeSettle (a border crossed back and forth says nothing);
    // after any biome line none for LineCooldown; an idle line every IdleMin to IdleMax.
    const ulong BiomeSettle = 10 * Second, LineCooldown = 90 * Second;
    const int IdleMin = 300, IdleMax = 600;
    // Who wants the role buff on a player, for core/PlayerBuffs.cs.
    const string BuffHolder = "sidekick";

    // The role buff on each player (player key -> their entity and the buff).
    readonly Dictionary<string, (EntityId Player, uint Buff)> roleBuffs = new();
    // Which of a list's buffs is on for each player, and when the next one comes.
    readonly Dictionary<string, (int Index, ulong Next)> songs = new();
    // Biome talk per player's Sidekick.
    readonly Dictionary<string, BiomeTalk> talks = new();

    sealed class BiomeTalk
    {
        public string Villager = "";
        // The biome he last spoke about (or set out in); one he is in now that differs, and since when.
        public string? Biome, Coming;
        public ulong ComingSince, NextLine, NextIdle;
        public string? Last;
    }

    void ResetRoles()
    {
        roleBuffs.Clear();
        songs.Clear();
        talks.Clear();
    }

    SidekickLines? LinesOf(string key) => core.Chapters.Villagers.TryGetValue(key, out var l) ? l.Sidekick : null;

    // The chapter's buff ids for him; one that is not an id is skipped and logged once.
    List<uint> BuffIds(string key)
    {
        var ids = new List<uint>();
        foreach (var text in LinesOf(key)?.Buffs ?? [])
        {
            if (PlayerBuffs.TryParseId(text, out var id)) ids.Add(id);
            else WarnOnce($"buff:{key}:{text}", $"sidekick: {Name(key)}'s buff \"{text}\" is not a buff id (\"0x1234abcd\"); skipped");
        }
        return ids;
    }

    // Every two seconds: each Sidekick's buff and biome lines, by where he and his player are.
    void Roles()
    {
        foreach (var who in talks.Keys.Where(k => !State.Sidekicks.ContainsKey(k)).ToList()) talks.Remove(who);
        if (roleBuffs.Count == 0 && !State.Sidekicks.Values.Any(r => r.Mode == SidekickMode.Follow)) return;
        List<Villager> all;
        try { all = Villagers.List().ToList(); }
        catch (KilnUnavailableException ex)
        {
            WarnOnce("buff-range", $"sidekick: cannot check companion range: {ex.Message}");
            foreach (var who in roleBuffs.Keys.ToList()) RoleBuffOff(who);
            return;
        }
        foreach (var (who, rec) in State.Sidekicks)
        {
            Player? p = present.Values.FirstOrDefault(x => x.Key == who).Player;
            if (p is not null && !((PlayerRef)p).IsOnline) p = null;
            var v = rec.Mode == SidekickMode.Follow && p is not null ? Pick(all, rec.Villager, rec.NpcId, p) : null;
            if (v is null && rec.Mode == SidekickMode.Follow && p is not null) arrived[who] = p;
            double? apart = v?.Position is { } vp && p is not null && LivingLegendsMod.PosOf(p) is { } pp ? vp.DistanceTo(pp) : null;
            uint want = 0;
            if (apart <= NearDistance && BuffIds(rec.Villager) is { Count: > 0 } ids) want = ids[Song(who, ids.Count)];
            SetRoleBuff(who, p?.Entity, want);
            if (v is not null && apart <= LivingLegendsMod.TalkRange && !escorts.ContainsKey(v.NpcId)) BiomeLines(who, rec, v, p!, force: false);
        }
        // A player whose Sidekick went (home, released) keeps nothing.
        foreach (var who in roleBuffs.Keys.Where(k => !State.Sidekicks.ContainsKey(k)).ToList()) RoleBuffOff(who);
    }

    // ---- Role buff

    // Which of n buffs is on for this player now; the next one after SongTime.
    int Song(string who, int n)
    {
        if (n == 1) return 0;
        if (!songs.TryGetValue(who, out var s)) s = (0, core.Step + SongTime);
        else if (core.Step >= s.Next) s = (s.Index + 1, core.Step + SongTime);
        songs[who] = s;
        return s.Index % n;
    }

    void SetRoleBuff(string who, EntityId? player, uint buff)
    {
        if (roleBuffs.TryGetValue(who, out var on))
        {
            if (buff != 0 && on.Player == player && on.Buff == buff) return;
            core.Buffs.Off(on.Player, on.Buff, BuffHolder);
            roleBuffs.Remove(who);
            Log.Info($"sidekick: role buff 0x{on.Buff:x8} off {PlayerNameOf(on.Player)}");
        }
        if (buff == 0 || player is not { } p) return;
        core.Buffs.On(p, buff, BuffHolder);
        roleBuffs[who] = (p, buff);
        Log.Info($"sidekick: requested role buff 0x{buff:x8} for {PlayerNameOf(p)}");
    }

    void RoleBuffOff(string who) => SetRoleBuff(who, null, 0);

    void EndRole(string who)
    {
        RoleBuffOff(who);
        songs.Remove(who);
        talks.Remove(who);
    }

    string PlayerNameOf(EntityId player) => present.TryGetValue(player, out var p) ? p.Player.Name ?? $"player {player}" : $"player {player}";

    string BuffStatus(string who)
    {
        if (!roleBuffs.TryGetValue(who, out var on)) return "no role buff on";
        var status = core.Buffs.Active(on.Player, on.Buff) switch { true => "on", false => "requested, absent", null => "requested, unreadable" };
        return $"role buff 0x{on.Buff:x8} {status}";
    }

    // A test: the next of the player's Sidekick's buffs now.
    public string NextSong(Player p)
    {
        if (!core.Ready) return "Living Legends is idle; kiln.log says why.";
        var who = PlayerKey(p);
        if (!State.Sidekicks.TryGetValue(who, out var rec)) return "You have no Sidekick.";
        var n = BuffIds(rec.Villager).Count;
        if (n < 2) return $"{Name(rec.Villager)} has {(n == 0 ? "no buff" : "one buff")} in the chapters; nothing takes turns.";
        songs[who] = songs.TryGetValue(who, out var s) ? (s.Index, core.Step) : (0, core.Step);
        return "The next buff comes within two seconds while your Sidekick follows you and is near.";
    }

    // ---- Biome lines

    // force: the test command, a line now whatever the rates (a new biome's if he is in one, else an idle one).
    string? BiomeLines(string who, SidekickRecord rec, Villager v, Player p, bool force)
    {
        if (LinesOf(rec.Villager) is not { Biomes.Count: > 0 } lines) return "no biome lines in the chapters";
        string? biome;
        try { biome = LivingLegendsMod.BiomeAt(v.Position!.Value); }
        catch (KilnUnavailableException ex)
        {
            WarnOnce("biome", $"sidekick: no biome map ({ex.Message}); no biome lines");
            return "no biome map";
        }
        if (biome is null) return "off the biome map";
        // Setting out: the biome he lives in is where he starts from, not news.
        if (!talks.TryGetValue(who, out var t) || t.Villager != rec.Villager)
        {
            talks[who] = t = new BiomeTalk { Villager = rec.Villager, Biome = biome, NextLine = core.Step + LineCooldown, NextIdle = core.Step + IdleTime() };
            if (!force) return null;
        }
        var ready = force || core.Step >= t.NextLine;
        if (biome != t.Biome)
        {
            if (t.Coming != biome) { t.Coming = biome; t.ComingSince = core.Step; }
            if (force || ready && core.Step >= t.ComingSince + BiomeSettle)
            {
                var pool = Pool(lines, biome);
                // No lines for it: nothing to say about it (he speaks once he is somewhere he has lines for), and his
                // idle lines go on as anywhere.
                if (pool.Count > 0 && Speak(t, pool, v, p, $"comes into {biome}"))
                {
                    t.Biome = biome;
                    t.Coming = null;
                    return null;
                }
            }
            else return null;
        }
        else t.Coming = null;
        if (!force && (!ready || core.Step < t.NextIdle)) return null;
        t.NextIdle = core.Step + IdleTime();
        var idle = Pool(lines, biome).Concat(Pool(lines, "any")).ToList();
        return Speak(t, idle, v, p, $"idle in {biome}") ? null : $"no {biome} or \"any\" line to say (or only the last one said)";
    }

    static List<string> Pool(SidekickLines lines, string biome) =>
        lines.Biomes.Where(kv => string.Equals(kv.Key, biome, StringComparison.OrdinalIgnoreCase)).SelectMany(kv => kv.Value).ToList();

    ulong IdleTime() => (ulong)Random.Shared.Next(IdleMin, IdleMax + 1) * Second;

    // One line over his head: not the one he said last, and none naming a player while another one is near (they all see
    // the one bubble).
    bool Speak(BiomeTalk t, List<string> pool, Villager v, Player p, string why)
    {
        var at = v.Position!.Value;
        var crowd = present.Values.Count(x => x.Player is not null && LivingLegendsMod.PosOf(x.Player) is { } xp && xp.DistanceTo(at) <= LivingLegendsMod.TalkRange) > 1;
        var fresh = pool.Where(l => l != t.Last && (!crowd || !LivingLegendsMod.Names(l))).Distinct().ToList();
        if (fresh.Count == 0) return false;
        var line = fresh[Random.Shared.Next(fresh.Count)];
        t.NextLine = core.Step + LineCooldown;
        if (t.NextIdle < t.NextLine) t.NextIdle = t.NextLine;
        if (!core.Say(v, LivingLegendsMod.Fill(line, p), p))
        {
            WarnOnce("biome-speech", "sidekick: the game refused a biome line");
            return false;
        }
        t.Last = line;
        Log.Info($"sidekick: {Name(t.Villager)} {why}: \"{line}\"");
        return true;
    }

    // A test: the player's Sidekick says a biome line now.
    public string ForceBiomeLine(Player p)
    {
        if (!core.Ready) return "Living Legends is idle; kiln.log says why.";
        var who = PlayerKey(p);
        if (!State.Sidekicks.TryGetValue(who, out var rec) || rec.Mode != SidekickMode.Follow) return "No Sidekick is following you.";
        List<Villager> all;
        try { all = Villagers.List().ToList(); }
        catch (KilnUnavailableException ex) { return $"No villagers: {ex.Message}"; }
        if (Pick(all, rec.Villager, rec.NpcId, p) is not { Position: not null } v) return $"{Name(rec.Villager)} is not in this world.";
        return BiomeLines(who, rec, v, p, force: true) is { } why ? $"No line: {why}." : $"{Name(rec.Villager)} speaks.";
    }
}

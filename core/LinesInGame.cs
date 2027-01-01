using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Chapter lines in the game's own bubble: greetings, chatter, lines about neighbours and goodbyes, every 2 s while lines
// is on. A line that reads a player's story goes by what holds for everyone within 40 m (LineCondition.HoldsForAll),
// except greetings and goodbyes while playerlines is on, which Kiln asks the host for, player by player.
public sealed partial class LivingLegendsMod
{
    // Villagers whose greeting and goodbye Kiln picks per player (SpeechPick.By), by entity, with their villager key.
    readonly Dictionary<EntityId, string> pickedFor = new();
    // Those of them whose per-player goodbyes Kiln took, and when to try again for the ones it refused.
    readonly HashSet<EntityId> farewellsPicked = new();
    readonly Dictionary<EntityId, ulong> pickedRetryAt = new();
    // The greeting pool each villager's override was picked from, to tell when what holds near him has changed.
    readonly Dictionary<EntityId, string> greetingPool = new();
    // Core's own bubbles, so a lower line never cuts off a higher one.
    readonly BubbleRanks bubbles = new();

    void VillagerLinesNow()
    {
        List<Villager> all;
        List<(Player P, WorldPosition At)> players;
        try
        {
            all = Villagers.List().ToList();
            players = PlayersAt();
        }
        catch (KilnUnavailableException) { return; }
        if (players.Count == 0) return;

        foreach (var v in all)
        {
            if (v.Position is not { } at || VillagerKeys.KeyOf(v.NpcId) is not { } key) continue;
            if (!chapters.Villagers.TryGetValue(key, out var lines)) continue;
            var talking = players.Where(x => x.At.DistanceTo(at) <= TalkRange).OrderBy(x => x.At.DistanceTo(at)).ToList();
            if (talking.Count == 0) continue;
            var near = StoriesNear(at, players);
            if (config.Value.PlayerLines && LinePicker.HasPerPlayer(lines)) KeepPickedLines(v, key, lines);
            else KeepGreeting(v, lines, near, talking[0].P, talking.Count > 1);
            MaybeIdle(v, lines, near, talking[0].P, talking.Count > 1);
        }
        Farewells(all, players);
    }

    List<(Player P, WorldPosition At)> PlayersAt()
    {
        var found = new List<(Player P, WorldPosition At)>();
        foreach (var p in Players.All)
            if (PosOf(p) is { } at) found.Add((p, at));
        return found;
    }

    // The story of each player within 40 m.
    List<PlayerStory> StoriesNear(WorldPosition at, List<(Player P, WorldPosition At)> players) =>
        players.Where(x => x.At.DistanceTo(at) <= LineCondition.NearRange).Select(x => StoryOf(x.P.Entity)).ToList();

    // A player who hasn't joined since core 1.4.0 has no story yet: no side, no flags.
    PlayerStory StoryOf(EntityId player) => State.Story.GetValueOrDefault(Legends.PlayerKey(player)) ?? new PlayerStory();

    internal static string Fill(string line, Player p) => line.Replace("{player}", p.Name ?? "Flameborn");

    // A bubble is one per villager, and every player near him sees it: with more than one player in talk range, a line
    // that names one of them is wrong for the others.
    internal static bool Names(string line) => line.Contains("{player}", StringComparison.Ordinal);

    static string? PickOne(IEnumerable<string> pool)
    {
        var list = pool as IList<string> ?? pool.ToList();
        return list.Count == 0 ? null : list[Random.Shared.Next(list.Count)];
    }

    // crowd: more than one player in talk range. Then only lines without {player}; with none, the game's own greeting.
    // A greeting is picked again when its pool changes, and one that names a player as soon as a second player comes near.
    void KeepGreeting(Villager v, VillagerLines lines, List<PlayerStory> near, Player p, bool crowd)
    {
        if (!speechOn) return;
        var have = greetingUntil.TryGetValue(v.Entity, out var g);
        // A greeting naming a player is picked again when a crowd gathers or another player is now the nearest (#40).
        var named = have && g.Named && (crowd || g.For != p.Entity);
        var pool = LinePicker.PoolFor(lines, "greetings", State, near);
        var from = string.Join('\n', pool);
        var changed = have && greetingPool.GetValueOrDefault(v.Entity) != from;
        if (have && Step < g.Until && !named && !changed) return;
        try
        {
            if (PickOne(pool.Where(l => !crowd || !Names(l))) is not { } line)
            {
                if (have) { Npcs.Speech(v.Entity).Clear(); greetingUntil.Remove(v.Entity); }
                return;
            }
            if (!Npcs.CanSpeak(v.Entity)) return;
            var s = Npcs.Speech(v.Entity);
            s.Priority = SpeechPriority;
            greetingPool[v.Entity] = from;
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
        catch (ArgumentException ex)
        {
            // This villager's line is at fault, so the others keep talking.
            Log.Warn($"greeting refused for {VillagerKeys.NameOf(VillagerKeys.KeyOf(v.NpcId)!)}: {ex.Message}");
            greetingUntil[v.Entity] = (Step + 10 * StepsPerSecond, false, p.Entity);
        }
        catch (Exception ex) when (ex is InvalidOperationException or KilnUnavailableException)
        {
            Log.Warn($"greeting failed: {ex.Message}; greetings off this session");
            speechOn = false;
        }
    }

    // Once per villager until the lines change: Kiln holds every line and asks PickFor for each player's next one.
    void KeepPickedLines(Villager v, string key, VillagerLines lines)
    {
        if (!speechOn || pickedFor.ContainsKey(v.Entity)) return;
        if (pickedRetryAt.TryGetValue(v.Entity, out var retry) && Step < retry) return;
        var greetings = LinePicker.Choices(lines, "greetings");
        var farewells = LinePicker.Choices(lines, "farewells");
        try
        {
            if (!Npcs.CanSpeak(v.Entity)) return;
            var greeting = Npcs.Speech(v.Entity);
            if (greetings.Count == 0) greeting.Clear();
            else
            {
                greeting.Priority = SpeechPriority;
                greeting.Pick = SpeechPick.By(ctx => PickFor(key, greetings, ctx));
                var r = greeting.Replace(greetings.Select(c => c.Text).ToArray());
                if (!r.Ok)
                {
                    Log.Warn($"story-lines: greetings refused for {key}: {r.Reason}");
                    pickedRetryAt[v.Entity] = Step + 10 * StepsPerSecond;
                    return;
                }
            }
            greetingUntil.Remove(v.Entity);
            pickedFor[v.Entity] = key;
            if (farewells.Count > 0)
            {
                var farewell = Npcs.Farewells(v.Entity);
                farewell.Priority = SpeechPriority;
                farewell.Pick = SpeechPick.By(ctx => PickFor(key, farewells, ctx));
                var r = farewell.Replace(farewells.Select(c => c.Text).ToArray());
                if (r.Ok) farewellsPicked.Add(v.Entity);
                else Log.Warn($"story-lines: goodbyes refused for {key}: {r.Reason}");
            }
        }
        catch (ArgumentException ex)
        {
            // This villager's list is at fault: left alone until the lines change.
            Log.Warn($"story-lines: lines refused for {key}: {ex.Message}");
            pickedRetryAt[v.Entity] = ulong.MaxValue;
        }
        catch (Exception ex) when (ex is InvalidOperationException or KilnUnavailableException)
        {
            Log.Warn($"story-lines failed: {ex.Message}; greetings off this session");
            speechOn = false;
        }
    }

    // Kiln asks on the tick thread, one greeting ahead of each player.
    int PickFor(string key, IReadOnlyList<LineChoice> choices, NpcLineContext ctx)
    {
        if (!Ready) return -1;
        var picked = LinePicker.IndexFor(choices, State, StoryOf(ctx.Player), ctx.Last);
        if (picked >= 0) Log.Info($"story-lines: {key} picked for {NameOf(ctx.Player)}: {choices[picked].Text}");
        return picked;
    }

    // A player's side or flags changed: Kiln picks every player's next greeting and goodbye again now, and the other
    // villagers pick theirs at the next lines pass.
    internal void StoryChanged()
    {
        if (pickedFor.Count > 0) RefreshPicked();
        foreach (var (npc, g) in greetingUntil.ToList()) greetingUntil[npc] = (0, g.Named, g.For);
    }

    // The picked lines' calls are on their own, as is everything of Kiln's since 0.2.0-dev.32: a method that names one is
    // compiled only when it first runs, and an older Kiln (the offline tests' TestKit) has none of them.
    void RefreshPicked()
    {
        foreach (var npc in pickedFor.Keys)
        {
            try
            {
                Npcs.Speech(npc).Refresh();
                Npcs.Farewells(npc).Refresh();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException) { }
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
        greetingPool.Clear();
        pickedRetryAt.Clear();
        if (pickedFor.Count > 0) ClearPicked();
    }

    void ClearPicked()
    {
        foreach (var npc in pickedFor.Keys)
        {
            try
            {
                Npcs.Speech(npc).Clear();
                Npcs.Farewells(npc).Clear();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException) { }
        }
        pickedFor.Clear();
        farewellsPicked.Clear();
    }

    void MaybeIdle(Villager v, VillagerLines lines, List<PlayerStory> near, Player p, bool crowd)
    {
        if (idleAt.TryGetValue(v.Entity, out var at) && Step < at) return;
        idleAt[v.Entity] = Step + (ulong)Random.Shared.Next(60, 150) * StepsPerSecond;
        if (Random.Shared.NextDouble() > 0.4) return;
        var (pool, priority) = LinePicker.RankedPool(lines, "idle", State, near);
        // Now and then a line about a neighbour who is in the same base.
        if (lines.About.Count > 0 && Random.Shared.NextDouble() < 0.3)
        {
            // Same base only: two villagers 40 m apart can live in neighbouring bases (#40).
            var home = BaseOf(v.Entity);
            var here = Villagers.List().Where(o => o.Entity != v.Entity && o.Position is { } op && v.Position is { } vp && op.DistanceTo(vp) < 40
                                                   && BaseOf(o.Entity) == home)
                .Select(o => VillagerKeys.KeyOf(o.NpcId)).Where(k => k is not null && lines.About.ContainsKey(k)).ToList();
            // A higher idle line that holds goes first. With none holding there is nothing to outrank.
            if (here.Count > 0)
            {
                var neighbour = here[Random.Shared.Next(here.Count)]!;
                var rank = lines.PriorityAbout(neighbour);
                if (pool.Count == 0 || rank >= priority) (pool, priority) = (lines.About[neighbour], rank);
            }
        }
        if (PickOne(pool.Where(l => !crowd || !Names(l))) is { } line) Say(v, Fill(line, p), p.Name, priority);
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

    // A villager whose goodbyes Kiln picks per player says them in the talk menu's box, so he says no bubble as well.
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
            if (farewellsPicked.Contains(v.Entity)) continue;
            if (VillagerKeys.KeyOf(v.NpcId) is not { } key || !chapters.Villagers.TryGetValue(key, out var lines)) continue;
            var (pool, priority) = LinePicker.RankedPool(lines, "farewells", State, StoriesNear(vp, players));
            if (PickOne(pool) is { } line) Say(v, Fill(line, p), p.Name, priority);
        }
    }

    // Every bubble core puts up goes through here, ranked by its priority.
    (bool Said, string Why) Say(Villager v, string line, string? listener, int priority)
    {
        if (!bubbles.Allows(v.NpcId, priority, Step)) return (false, "a higher line is showing");
        var why = "speech is off";
        if (speechOn)
        {
            try
            {
                var r = Npcs.Say(v.Entity, line, TimeSpan.FromSeconds(6));
                if (r.Ok)
                {
                    bubbles.Take(v.NpcId, priority, Step, Step + 6 * StepsPerSecond);
                    return (true, "");
                }
                why = r.Reason ?? "refused";
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KilnUnavailableException) { why = ex.Message; }
        }
        // No chat fallback: nobody sees chat in a solo world (#9), and a notice per idle line would bury real ones.
        var key = VillagerKeys.KeyOf(v.NpcId);
        Log.Info($"unsaid ({(key is null ? "villager" : VillagerKeys.NameOf(key))} to {listener}, {why}): {line}");
        return (false, why);
    }

    // Legends.Say: the copy of that villager nearest to any player, within 40 m, speaks to everyone near. One log line
    // either way.
    internal (bool Said, string Why) SayAs(string key, string line, int priority, string? when)
    {
        var (said, why) = TrySayAs(key, line, priority, when);
        Log.Info(said ? $"say: {key} p{priority} said" : $"say: {key} p{priority} not said: {why}");
        return (said, why);
    }

    (bool Said, string Why) TrySayAs(string key, string line, int priority, string? when)
    {
        if (priority is < 1 or > 10) return (false, $"priority {priority} is not 1 to 10");
        if (when is not null && !LineCondition.IsKnown(when)) return (false, $"'{when}' is not a condition (side:, story:, !story:, flag: or !flag:)");
        if (string.IsNullOrEmpty(line)) return (false, "the line is empty");
        if (!Ready) return (false, "no world runs here");
        List<Villager> all;
        List<(Player P, WorldPosition At)> players;
        try
        {
            all = Villagers.List().Where(v => v.Position is not null && VillagerKeys.KeyOf(v.NpcId) == key).ToList();
            players = PlayersAt();
        }
        catch (KilnUnavailableException ex) { return (false, ex.Message); }
        (Villager V, Player P, double D)? best = null;
        foreach (var (p, pp) in players)
        {
            foreach (var v in all)
            {
                var d = v.Position!.Value.DistanceTo(pp);
                if (d < LineCondition.NearRange && (best is null || d < best.Value.D)) best = (v, p, d);
            }
        }
        if (best is not { } b) return (false, $"no {key} within 40 m of a player");
        if (when is not null && !LineCondition.HoldsForAll(when, State, StoriesNear(b.V.Position!.Value, players)))
            return (false, $"{when.Trim()} doesn't hold for everyone near");
        return Say(b.V, Fill(line, b.P), b.P.Name, priority);
    }
}

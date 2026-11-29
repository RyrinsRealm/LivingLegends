using Kiln;

namespace LivingLegends;

// Sidekicks, stage 2: fighting beside the player (issue #32).
//
// An Escort keeps a villager in Fighting mode for as long as it lasts: his villager worker is skipped altogether (no
// routine, no talk state, no way home) and his enemy brain moves him. Kiln's docs leave a talk mid-fight unseen. So he
// follows as in stage 1 (Follow: his talk menu works, Wait here and Go home are there) while things are calm, and only
// while his player is in a fight does he escort them: from the first hit on the player or by the player on a hostile
// (kiln.combat's EntityDamagedEvent, the Pre after it) until CalmAfter without a hit on or by either of them. Then he
// stands down and follows again. As a civilian no hit lands on him and nobody targets him, so the switch leaves no gap
// in his protection, and an Escort fights only who hurts the player and what the player hits anyway.
//
// - Wait here, Go home, a new Sidekick, a release and the player leaving stand him down first: a Follow, a hold or the
//   game's commands given while he fights are not taken. A talk (the menu that said it) refuses the stand until it is
//   over; then it is tried again at the talk's end (VillagerStateEvent) and he is settled as his record says by then.
// - Downed: he gets up after Kiln's 20 s and fights on (Recover); once the fight is over he follows again. A Sidekick
//   sent home walking from a fight would leave the player without him far from his base, and nothing to settle.
// - A chapter turns fighting off for a Sidekick with "sidekick": { "fight": false }.
internal sealed partial class Sidekicks
{
    // No hit on or by the player or him for this long: the fight is over. Longer than Kiln's Watch default (10 s): a fight
    // has gaps while enemies close in or reposition, and each switch swaps his brains.
    const ulong CalmAfter = 15 * Second;
    const ulong RetryAfter = 10 * Second;

    sealed class Escort
    {
        public string Key = "", Who = "";
        public EntityId Player, Villager;
        // The last hit on or by the player or him.
        public ulong LastHit;
        // Busy: a talk with him refused the order; it follows when the talk ends, if the fight is still on.
        public bool Waiting;
    }

    // Our escorts by NpcId: ordered, or waiting for a talk to end.
    readonly Dictionary<uint, Escort> escorts = new();
    // Sidekicks whose stand a talk refused, by NpcId: tried again until it is taken, then settled.
    readonly HashSet<uint> standing = new();
    // Sidekicks whose escort ended because he left the world while it lasted (Kiln has no event for a villager
    // appearing, kiln-ask #30): looked at every two seconds until he is back, then he follows again.
    readonly HashSet<uint> refollow = new();
    // Sidekicks who can't fight this session (no combat body, a refusal that does not pass): no order each hit.
    readonly HashSet<uint> noFight = new();
    // Sidekicks whose order was refused for a reason that passes: not asked again before this step (one ask, and one log
    // line, per RetryAfter rather than per hit).
    readonly Dictionary<uint, ulong> retryAt = new();
    readonly HashSet<string> warned = new();

    void ResetEscorts()
    {
        escorts.Clear();
        standing.Clear();
        refollow.Clear();
        noFight.Clear();
        retryAt.Clear();
    }

    bool FightsOn(string key) =>
        core.Chapters.Villagers.TryGetValue(key, out var l) ? l.Sidekick?.Fight != false : true;

    static VillagerFightOptions OptionsFor(string key) => new()
    {
        Style = Fighters.StyleOf(key),
        Downed = new VillagerDownedPolicy { Then = VillagerDownedOutcome.Recover },
    };

    // Whether Kiln holds an order of ours on him.
    static bool Ours(Villager v) =>
        VillagerCombat.Available && VillagerCombat.Get(v) is { } snap && snap.Owner?.Id == LivingLegendsMod.Id;

    // ---- Into a fight

    // A hit changed someone's health: the player it was on or by is in a fight, and so is a Sidekick hit or hitting.
    public void Damaged(EntityDamagedEvent e)
    {
        foreach (var x in escorts.Values)
            if (x.Villager == e.Target || x.Villager == e.Attacker) x.LastHit = Math.Max(x.LastHit, core.Step);
        // Hurt by something that is not a player (players' hits on each other are their own business).
        if (e.Attacker != EntityId.None && present.TryGetValue(e.Target, out var hurt) && !present.ContainsKey(e.Attacker))
            InFight(hurt.Key, hurt.Player);
        // Hitting something that fights them: not a tree, not a training dummy, not another player. Asked only for a player
        // whose Sidekick follows: every player's every swing (a pot, a crate, a tree) comes through here.
        else if (present.TryGetValue(e.Attacker, out var hitter) && !present.ContainsKey(e.Target)
                 && State.Sidekicks.TryGetValue(hitter.Key, out var rec) && rec.Mode == SidekickMode.Follow && Hostile(e.Target, e.Attacker))
            InFight(hitter.Key, hitter.Player);
    }

    // Does the target fight the player (the game's own check)? Without kiln.npcai's answer any target counts.
    bool Hostile(EntityId target, EntityId player)
    {
        try { return !Factions.Available || Factions.Between(target, player).Fights; }
        // One of them has no faction (a pot or a crate a hit gave health to, an entity gone after its killing blow): no fight.
        catch (KeyNotFoundException) { return false; }
        // kiln.npcai missing (KilnUnavailableException is one) or its hooks off.
        catch (NotSupportedException) { return true; }
    }

    void InFight(string who, Player p, ulong? until = null)
    {
        if (!State.Sidekicks.TryGetValue(who, out var rec) || rec.Mode != SidekickMode.Follow) return;
        var last = until ?? core.Step;
        if (escorts.Values.FirstOrDefault(x => x.Who == who) is { } on) { on.LastHit = Math.Max(on.LastHit, last); return; }
        if (!FightsOn(rec.Villager) || noFight.Contains(rec.NpcId) || standing.Contains(rec.NpcId)) return;
        if (retryAt.TryGetValue(rec.NpcId, out var retry) && core.Step < retry) return;
        if (FindVillager(rec.Villager, rec.NpcId, p) is not { } v) return;
        var x = new Escort { Key = rec.Villager, Who = who, Player = p.Entity, Villager = v.Entity, LastHit = last };
        if (Order(x, v)) escorts[v.NpcId] = x;
    }

    // Escorts his player. False when he does not fight now (logged); true when he does or a talk holds it up.
    bool Order(Escort x, Villager v)
    {
        if (!VillagerCombat.Available)
        {
            WarnOnce("combat", "sidekick: villager combat is off on this Kiln (capability villagers.combat); Sidekicks follow without fighting");
            // Not looked for again at every hit (a pass over every villager each time).
            retryAt[v.NpcId] = core.Step + RetryAfter;
            return false;
        }
        if (!VillagerCombat.CanFight(v))
        {
            noFight.Add(v.NpcId);
            WarnOnce($"body:{v.NpcId}", $"sidekick: {Name(x.Key)} has no combat body in this start (villagers.combat.body in kiln.log says why; a crafter on his own skeleton waits for Kiln's phase 2); follows without fighting");
            return false;
        }
        var options = OptionsFor(x.Key);
        var r = VillagerCombat.Fight(v, new VillagerFightOrder.Escort(x.Player, FollowDistance, CatchUp), options);
        if (r.Ok)
        {
            x.Waiting = false;
            core.ClaimVillager(v.Entity);
            Log.Info($"sidekick: {Name(x.Key)} fights beside {PlayerName(x)} ({options.Style})");
            return true;
        }
        switch (r.Refusal)
        {
            case VillagerCombatRefusal.Busy:
                // His state leaves WaitingCloseToPlayer when the talk ends; Watch makes Kiln look at it four times a second.
                if (!x.Waiting) Log.Info($"sidekick: {Name(x.Key)} joins {PlayerName(x)}'s fight once the talk ends");
                x.Waiting = true;
                Villagers.Watch(v.Entity);
                return true;
            case VillagerCombatRefusal.Unavailable:
            case VillagerCombatRefusal.PlayerOffline:
            case VillagerCombatRefusal.Downed:
            // Another mod's order: until that mod stands him down or unloads.
            case VillagerCombatRefusal.OrderedByAnotherMod:
                // Passes: a hit after RetryAfter asks again.
                retryAt[v.NpcId] = core.Step + RetryAfter;
                Log.Info($"sidekick: {Name(x.Key)}: escort refused for now: {r.Refusal} ({r.Reason})");
                return false;
            default:
                noFight.Add(v.NpcId);
                Log.Warn($"sidekick: {Name(x.Key)}: escort refused: {r.Refusal} ({r.Reason}); follows without fighting this session");
                return false;
        }
    }

    string PlayerName(Escort x) => present.TryGetValue(x.Player, out var p) ? p.Player.Name ?? "their player" : "their player";

    // ---- Out of a fight

    // Ends a fight of ours on him: true when he is a civilian now (or never fought for us). False: a talk refused the
    // stand; it is tried again when the talk ends, and then he is settled as his record says.
    bool StandDown(Villager v)
    {
        escorts.Remove(v.NpcId);
        if (!Ours(v)) { standing.Remove(v.NpcId); return true; }
        var r = VillagerCombat.Stand(v);
        if (r.Ok)
        {
            standing.Remove(v.NpcId);
            Log.Info($"sidekick: {SidekickName(v)} stands down from the fight");
            return true;
        }
        if (r.Refusal == VillagerCombatRefusal.Busy)
        {
            standing.Add(v.NpcId);
            Villagers.Watch(v.Entity);
            return false;
        }
        standing.Remove(v.NpcId);
        Log.Warn($"sidekick: {SidekickName(v)}: stand down refused: {r.Refusal} ({r.Reason})");
        return true;
    }

    static string SidekickName(Villager v) => VillagerKeys.KeyOf(v.NpcId) is { } k ? Name(k) : $"villager 0x{v.NpcId:x8}";

    // A civilian again after a fight: back to what his record says. Following: the Follow again. Waiting: his hold. Home
    // or nobody's: nothing (his routine took over at the stand, and a trip home goes on).
    void Settle(Villager v)
    {
        var rec = State.Sidekicks.Values.FirstOrDefault(r => r.NpcId == v.NpcId);
        if (rec is null) return;
        var who = State.Sidekicks.First(kv => kv.Value == rec).Key;
        switch (rec.Mode)
        {
            case SidekickMode.Follow when present.Values.FirstOrDefault(x => x.Key == who) is { Player: not null } here:
                try
                {
                    v.Follow(here.Player.Entity, FollowDistance, CatchUp);
                    core.ClaimVillager(v.Entity);
                    Log.Info($"sidekick: {Name(rec.Villager)} follows {here.Player.Name} again after the fight");
                }
                catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
                {
                    Log.Warn($"sidekick: {Name(rec.Villager)}: Follow refused after the fight: {ex.Message}");
                }
                break;
            case SidekickMode.Wait when rec.WaitAt is { } spot:
                Hold(v, spot.ToPosition());
                break;
        }
    }

    // Every second: fights gone calm, stands a talk held up, Sidekicks back in the world. An order a talk held up is given
    // at the talk's end (StateChanged), as for the Vanguards, not asked again here.
    void Escorts()
    {
        if (escorts.Count == 0 && standing.Count == 0 && refollow.Count == 0) return;
        List<Villager> all;
        try { all = Villagers.List().ToList(); }
        catch (KilnUnavailableException) { return; }
        foreach (var (npcId, x) in escorts.ToList())
        {
            // Gone from the world (seen here before Kiln's Gone event, which then finds no escort): back to following once
            // he is back.
            if (all.FirstOrDefault(v => v.NpcId == npcId) is not { } v) { escorts.Remove(npcId); refollow.Add(npcId); continue; }
            if (core.Step >= x.LastHit + CalmAfter)
            {
                // Calm: a waiting order is dropped; a fighter stands down and follows again.
                if (x.Waiting) { escorts.Remove(npcId); continue; }
                // Stand wakes a downed villager immediately. Let his recovery policy run first.
                if (VillagerCombat.Get(v)?.Mode == VillagerCombatMode.Downed) continue;
                Log.Info($"sidekick: {Name(x.Key)}: the fight is over");
                if (StandDown(v)) Settle(v);
            }
        }
        foreach (var npcId in standing.ToList())
            if (all.FirstOrDefault(v => v.NpcId == npcId) is { } v) { if (StandDown(v)) Settle(v); }
            else standing.Remove(npcId);
        if (!core.Crossed(2 * Second)) return;
        foreach (var npcId in refollow.ToList())
        {
            var rec = State.Sidekicks.Values.FirstOrDefault(r => r.NpcId == npcId);
            if (rec is not { Mode: SidekickMode.Follow }) { refollow.Remove(npcId); continue; }
            if (all.FirstOrDefault(v => v.NpcId == npcId) is not { } v) continue;
            refollow.Remove(npcId);
            // In a fight again since (he follows once it is over).
            if (!v.IsFollowing && !escorts.ContainsKey(npcId)) Settle(v);
        }
    }

    // A talk ended (the state a Busy refusal reads): the stand or the order it held up.
    public void StateChanged(VillagerStateEvent e)
    {
        if (e.From != VillagerState.WaitingCloseToPlayer) return;
        var waiting = escorts.TryGetValue(e.NpcId, out var x) && x.Waiting ? x : null;
        if (!standing.Contains(e.NpcId) && waiting is null) return;
        if (Villagers.Of(e.Entity) is not { } v) return;
        if (standing.Contains(e.NpcId)) { if (StandDown(v)) Settle(v); return; }
        if (core.Step >= waiting!.LastHit + CalmAfter || !Order(waiting, v)) escorts.Remove(e.NpcId);
    }

    public void CombatChanged(VillagerCombatChangedEvent e)
    {
        if (e.Owner?.Id != LivingLegendsMod.Id || e.Villager is not { } v) return;
        if (!escorts.TryGetValue(v.NpcId, out var x)) return;
        Log.Info($"sidekick: {Name(x.Key)}: {e.From} -> {e.To} ({e.Reason})");
        if (e.Order is not null || e.Reason == VillagerCombatChange.Stand) return;
        // Kiln ended his escort: his player left (the stage 1 grace sends him home if they stay away), he left the world,
        // the mod unloads, or he got up a civilian walking home (a downing handler, maybe another mod's, set GoHome for
        // him): his record still says he follows, so he does.
        escorts.Remove(v.NpcId);
        if (e.Reason == VillagerCombatChange.Gone) refollow.Add(v.NpcId);
        else if (e.Reason == VillagerCombatChange.Recovered) Settle(v);
    }

    // A chapter reload can turn a Sidekick's fighting off.
    public void ChaptersChanged()
    {
        noFight.Clear();
        retryAt.Clear();
        foreach (var (npcId, x) in escorts.ToList())
        {
            if (FightsOn(x.Key)) continue;
            Log.Info($"sidekick: {Name(x.Key)} no longer fights (the chapter's \"fight\": false)");
            if (FindVillager(x.Key, npcId, null) is { } v) { if (StandDown(v)) Settle(v); }
            else escorts.Remove(npcId);
        }
    }

    string FightStatus(SidekickRecord rec)
    {
        if (!FightsOn(rec.Villager)) return "fighting off (chapter)";
        if (escorts.TryGetValue(rec.NpcId, out var x)) return x.Waiting ? "joins a fight once the talk ends" : "fighting beside them";
        if (standing.Contains(rec.NpcId)) return "stands down once the talk ends";
        if (noFight.Contains(rec.NpcId)) return "can't fight (kiln.log says why)";
        return Fighters.Has(rec.Villager) ? "fights when they do" : "no combat body (follows without fighting)";
    }

    // A test: the player's Sidekick fights beside them now, for this long (the fight is "on" until then).
    public string ForceEscort(Player p, int seconds)
    {
        if (!core.Ready) return "Living Legends is idle; kiln.log says why.";
        var who = PlayerKey(p);
        if (!State.Sidekicks.TryGetValue(who, out var rec) || rec.Mode != SidekickMode.Follow) return "No Sidekick is following you.";
        noFight.Remove(rec.NpcId);
        retryAt.Remove(rec.NpcId);
        // The fight counts as on until then: its last hit CalmAfter before it.
        var until = core.Step + (ulong)Math.Max(0, seconds) * Second;
        InFight(who, p, until > CalmAfter ? until - CalmAfter : 0);
        return escorts.TryGetValue(rec.NpcId, out var x)
            ? x.Waiting ? $"{Name(rec.Villager)} joins once the talk ends." : $"{Name(rec.Villager)} fights beside you for {seconds} s with no hostile near (kiln.log has the order)."
            : $"{Name(rec.Villager)} does not fight: {FightStatus(rec)}.";
    }

    void WarnOnce(string what, string text)
    {
        if (warned.Add(what)) Log.Warn(text);
    }
}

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
//   game's commands given while he fights are not taken. Only starting a Fight can be Busy in 31.33. Stand ends our existing order immediately.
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
        // The first clock time at which he can return to following.
        public ulong CalmAt;
        // Busy: a talk with him refused the order; it follows when the talk ends, if the fight is still on.
        public bool Waiting;
    }

    // Our escorts by NpcId: ordered, or waiting for a talk to end.
    readonly Dictionary<uint, Escort> escorts = new();
    // Sidekicks who can't fight this session (no combat body, a refusal that does not pass): no order each hit.
    readonly HashSet<uint> noFight = new();
    // Sidekicks whose order was refused for a reason that passes: not asked again before this step (one ask, and one log
    // line, per RetryAfter rather than per hit).
    readonly Dictionary<uint, ulong> retryAt = new();
    readonly HashSet<string> warned = new();

    void ResetEscorts()
    {
        escorts.Clear();
        noFight.Clear();
        retryAt.Clear();
        // The next world warns about villager combat being off once again.
        warned.RemoveWhere(w => w.StartsWith("combat:", StringComparison.Ordinal));
    }

    bool FightsOn(string key) =>
        core.Chapters.Villagers.TryGetValue(key, out var l) ? l.Sidekick?.Fight != false : true;

    static VillagerFightOptions OptionsFor(string key) => new()
    {
        Style = Fighters.StyleOf(key),
        Downed = new VillagerDownedPolicy { Then = VillagerDownedOutcome.Recover },
    };

    // ---- Into a fight

    // A hit changed someone's health: the player it was on or by is in a fight, and so is a Sidekick hit or hitting.
    public void Damaged(EntityDamagedEvent e)
    {
        foreach (var x in escorts.Values)
            if (x.Villager == e.Target || x.Villager == e.Attacker) x.CalmAt = Math.Max(x.CalmAt, core.Step + CalmAfter);
        // Hurt by something that is not a player (players' hits on each other are their own business).
        if (e.Attacker != EntityId.None && present.TryGetValue(e.Target, out var hurt) && !present.ContainsKey(e.Attacker))
            InFight(hurt.Key, hurt.Player);
        // Hitting something that fights them: not a tree, not a training dummy, not another player. Asked only for a player
        // whose Sidekick follows: every player's every swing (a pot, a crate, a tree) comes through here.
        else if (present.TryGetValue(e.Attacker, out var hitter) && !present.ContainsKey(e.Target)
                 && State.Sidekicks.TryGetValue(hitter.Key, out var rec) && rec.Mode == SidekickMode.Follow && Hostile(e.Target, e.Attacker))
            InFight(hitter.Key, hitter.Player);
    }

    // Does the target fight the player (the game's own check)? An unclassified target cannot start an outgoing fight.
    // TryBetween has no answer when one of them has no faction (a pot or a crate a hit gave health to, an entity gone
    // after its killing blow), or without kiln.npcai or its hooks.
    bool Hostile(EntityId target, EntityId player)
    {
        if (Factions.TryBetween(target, player) is { } between) return between.Fights;
        if (!Factions.Available) WarnOnce("factions", "sidekick: cannot classify an outgoing hit: kiln.npcai is not available; a Sidekick joins a fight when his player is hit");
        return false;
    }

    void InFight(string who, Player p, ulong? until = null)
    {
        if (!((PlayerRef)p).IsOnline || !State.Sidekicks.TryGetValue(who, out var rec) || rec.Mode != SidekickMode.Follow) return;
        var calmAt = until ?? (core.Step + CalmAfter);
        // An order Kiln drops later says so (CombatChanged, Refused): one in escorts is in effect or waits for a talk.
        if (escorts.TryGetValue(rec.NpcId, out var on))
        {
            on.CalmAt = Math.Max(on.CalmAt, calmAt);
            return;
        }
        if (!FightsOn(rec.Villager) || noFight.Contains(rec.NpcId)) return;
        if (retryAt.TryGetValue(rec.NpcId, out var retry) && core.Step < retry) return;
        if (FindVillager(rec.Villager, rec.NpcId, p) is not { } v) return;
        var x = new Escort { Key = rec.Villager, Who = who, Player = p.Entity, Villager = v.Entity, CalmAt = calmAt };
        if (Order(x, v)) escorts[v.NpcId] = x;
    }

    // Escorts his player. False when he does not fight now (logged); true when he does or a talk holds it up.
    bool Order(Escort x, Villager v)
    {
        if (!VillagerCombat.Available)
        {
            // Once per reason (#52): a fight after the reason changed says so again. The change itself is logged as it
            // happens (LivingLegendsMod.OnCapabilityChanged).
            var why = Fighters.WhyCombatOff();
            WarnOnce($"combat:{why}", $"sidekick: villager combat is off on this Kiln: {why}; Sidekicks follow without fighting");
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
                // A failed switch may already have ended Follow and rolled the villager back to civilian.
                if (!v.IsFollowing && VillagerCombat.Get(v) is null) Settle(v);
                goto case VillagerCombatRefusal.PlayerOffline;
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

    // Stand also works while downed and while talking. It only refuses another mod's order.
    bool StandDown(Villager v)
    {
        escorts.Remove(v.NpcId);
        if (VillagerCombat.Get(v) is not { } snap) return true;
        if (snap.Owner?.Id != LivingLegendsMod.Id) return false;
        var r = VillagerCombat.Stand(v);
        if (!r.Ok) Log.Warn($"sidekick: {SidekickName(v)}: stand down refused: {r.Refusal} ({r.Reason})");
        else Log.Info($"sidekick: {SidekickName(v)} stands down from the fight");
        return r.Ok;
    }

    static string SidekickName(Villager v) => VillagerKeys.KeyOf(v.NpcId) is { } k ? Name(k) : $"villager 0x{v.NpcId:x8}";

    // A civilian again after a fight: back to what his record says. Following: the Follow again. Waiting: his hold. Home
    // or nobody's: nothing (his routine took over at the stand, and a trip home goes on).
    void Settle(Villager v)
    {
        if (VillagerCombat.Get(v) is not null) return;
        var rec = State.Sidekicks.Values.FirstOrDefault(r => r.NpcId == v.NpcId);
        if (rec is null) return;
        var who = State.Sidekicks.First(kv => kv.Value == rec).Key;
        switch (rec.Mode)
        {
            case SidekickMode.Follow when present.Values.FirstOrDefault(x => x.Key == who) is { Player: not null } here && ((PlayerRef)here.Player).IsOnline:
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
            case SidekickMode.Home when rec.Resume:
                if (present.Values.FirstOrDefault(x => x.Key == who).Player is { } owner) arrived[who] = owner;
                break;
            case SidekickMode.Wait when rec.WaitAt is { } spot:
                Hold(v, spot.ToPosition());
                break;
        }
    }

    // Every second: fights gone calm, Sidekicks back in the world. An order a talk held up is given
    // at the talk's end (StateChanged), as for the Vanguards, not asked again here.
    void Escorts()
    {
        foreach (var (npcId, x) in escorts.ToList())
        {
            if (core.Step < x.CalmAt) continue;
            if (Villagers.Of(x.Villager) is not { } v || v.NpcId != npcId)
            {
                escorts.Remove(npcId);
                ResumeWhenPresent(x);
                continue;
            }
            if (x.Waiting) { escorts.Remove(npcId); continue; }
            // Stand wakes a downed villager immediately. Let his recovery policy run first.
            if (VillagerCombat.Get(v)?.Mode == VillagerCombatMode.Downed) continue;
            Log.Info($"sidekick: {Name(x.Key)}: the fight is over");
            if (StandDown(v)) Settle(v);
        }
    }

    void ResumeWhenPresent(Escort x)
    {
        if (present.TryGetValue(x.Player, out var owner) && owner.Key == x.Who) arrived[x.Who] = owner.Player;
    }

    // A talk ended (the state a Busy refusal reads): the escort order it held up.
    public void StateChanged(VillagerStateEvent e)
    {
        if (e.From != VillagerState.WaitingCloseToPlayer) return;
        // A "Come with me." the talk held up goes first (#49): an escort order given after it ends the Follow, and the
        // fight's end gives it back (Settle).
        if (comeAfterTalk.TryGetValue(e.NpcId, out var come) && come.Villager == e.Entity) ComeAfterTalkEnds(e.NpcId);
        var waiting = escorts.TryGetValue(e.NpcId, out var x) && x.Waiting ? x : null;
        if (waiting is null || waiting.Villager != e.Entity) return;
        if (!present.TryGetValue(waiting.Player, out var owner) || owner.Key != waiting.Who || !((PlayerRef)owner.Player).IsOnline ||
            !State.Sidekicks.TryGetValue(waiting.Who, out var rec) || rec.Mode != SidekickMode.Follow || rec.NpcId != e.NpcId)
        {
            escorts.Remove(e.NpcId);
            return;
        }
        if (Villagers.Of(e.Entity) is not { } v) return;
        if (core.Step >= waiting.CalmAt || !Order(waiting, v)) escorts.Remove(e.NpcId);
    }

    public void CombatChanged(VillagerCombatChangedEvent e)
    {
        var v = e.Villager;
        if (e.Order is null && trips.Find(t => t.NpcId == v.NpcId) is { } trip) trip.WaitingForStand = false;
        if (e.Owner?.Id != LivingLegendsMod.Id)
        {
            if (e.Order is null && e.Reason != VillagerCombatChange.Gone &&
                State.Sidekicks.Values.Any(r => r.NpcId == v.NpcId)) Settle(v);
            return;
        }
        if (!escorts.TryGetValue(v.NpcId, out var x) || x.Villager != v.Entity) return;
        Log.Info($"sidekick: {Name(x.Key)}: {e.From} -> {e.To} ({e.Reason}{(e.Reason == VillagerCombatChange.Refused ? $": {e.Refusal}, {e.RefusalReason}" : "")})");
        if (e.Order is not null || e.Reason == VillagerCombatChange.Stand) return;
        // Kiln ended his escort: his player left (the stage 1 grace sends him home if they stay away), he left the world,
        // the mod unloads, or he got up a civilian walking home (a downing handler, maybe another mod's, set GoHome for
        // him): his record still says he follows, so he does.
        escorts.Remove(v.NpcId);
        if (e.Reason == VillagerCombatChange.Gone) ResumeWhenPresent(x);
        else if (e.Reason == VillagerCombatChange.Recovered) Settle(v);
        // Kiln took the escort, then the game refused his switch (#39: a sleeper's once he was up, a Recover after a
        // downing). He is a civilian with no order, and the Fight ended his Follow: he follows again, and a hit within
        // RetryAfter does not order him again at once.
        else if (e.Reason == VillagerCombatChange.Refused)
        {
            retryAt[v.NpcId] = core.Step + RetryAfter;
            Settle(v);
        }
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
        // First (#52): with villager combat off nobody fights, whatever else holds.
        if (!VillagerCombat.Available) return $"can't fight: {CombatOff()}";
        if (!FightsOn(rec.Villager)) return "fighting off (chapter)";
        if (escorts.TryGetValue(rec.NpcId, out var x)) return x.Waiting ? "joins a fight once the talk ends" : "fighting beside them";
        if (noFight.Contains(rec.NpcId)) return "can't fight (kiln.log says why)";
        return Fighters.Has(rec.Villager) ? "fights when they do" : "no combat body (follows without fighting)";
    }

    // A test: the player's Sidekick fights beside them now, for this long (the fight is "on" until then).
    public string ForceEscort(Player p, int seconds)
    {
        if (!core.Ready) return "Living Legends is idle; kiln.log says why.";
        var who = PlayerKey(p);
        if (!State.Sidekicks.TryGetValue(who, out var rec) || rec.Mode != SidekickMode.Follow) return "No Sidekick is following you.";
        if (!VillagerCombat.Available) return $"{Name(rec.Villager)} can't fight: {CombatOff()}.";
        noFight.Remove(rec.NpcId);
        retryAt.Remove(rec.NpcId);
        var until = core.Step + (ulong)Math.Max(0, seconds) * Second;
        InFight(who, p, until);
        return escorts.TryGetValue(rec.NpcId, out var x)
            ? x.Waiting ? $"{Name(rec.Villager)} joins once the talk ends." : $"{Name(rec.Villager)} fights beside you for {seconds} s with no hostile near (kiln.log has the order)."
            : $"{Name(rec.Villager)} does not fight: {FightStatus(rec)}.";
    }

    static string CombatOff() => $"villager combat is off on this Kiln: {Fighters.WhyCombatOff()}";

    void WarnOnce(string what, string text)
    {
        if (warned.Add(what)) Log.Warn(text);
    }
}

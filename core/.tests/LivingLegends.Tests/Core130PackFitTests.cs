using System.Collections;
using System.Text.RegularExpressions;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape140;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShapeKit;

namespace LivingLegends.Tests;

// Core 1.3.0-test.6: a camp pack is never lost to a full bag or a restart (spec: .modkit/specs/core-cade-kit/SPEC.md,
// part 1). New members are reached by name, so one the build hasn't made yet reads "missing: <what>".
public class Core130PackFitTests
{
    const string MakeRoom = "Make room in your bag to pack up this camp.";
    const string CantCheck = "Couldn't check your bag; try again.";

    [Fact]
    public void PackUpAsksTheBagBeforeAnyPiece()
    {
        var (packs, camps, world, log) = Camping();
        Assert.True(packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 0, false).Ok);
        var asked = new List<(string Player, string ModId, string Pack, int Removed)>();
        (bool?, string) bag = (false, "NoRoom");
        SetFits(packs, (player, modId, pack) =>
        {
            asked.Add((player, modId, pack, world.Removed.Count));
            return bag;
        });
        var removed = world.Removed.Count;

        // A full bag: nothing comes up, nothing is given, the camp stays whole.
        Assert.Equal((false, MakeRoom), PackUp(packs, "p1"));
        Assert.Equal(("p1", Proof, Pack, removed), Assert.Single(asked));
        Assert.Equal(removed, world.Removed.Count);
        Assert.Empty(world.Given);
        Assert.Equal(3, Assert.Single(camps).Pieces.Count);
        Assert.Contains($"packs: {Proof}:{Pack} not packed up for p1: their bag is full", log);

        // Kiln can't tell, or the question throws: the same, with its own line.
        bag = (null, "the player isn't in the game");
        Assert.Equal((false, CantCheck), PackUp(packs, "p1"));
        Assert.Contains($"packs: {Proof}:{Pack} not packed up for p1: Kiln can't tell whether the pack fits their bag: the player isn't in the game", log);
        SetMember(packs, "Fits", (Func<string, string, string, Task<(bool?, string)>>)((_, _, _) => throw new InvalidOperationException("no world step")));
        Assert.Equal((false, CantCheck), PackUp(packs, "p1"));
        Assert.Contains($"packs: {Proof}:{Pack} not packed up for p1: Kiln can't tell whether the pack fits their bag: no world step", log);
        Assert.Equal(removed, world.Removed.Count);
        Assert.Equal(3, Assert.Single(camps).Pieces.Count);

        // Room: it packs up as before.
        asked.Clear();
        SetFits(packs, (player, modId, pack) =>
        {
            asked.Add((player, modId, pack, world.Removed.Count));
            return (true, "");
        });
        Assert.Equal((true, $"packs: {Proof}:{Pack} packed up by p1: 3 pieces taken up"), PackUp(packs, "p1"));
        Assert.Equal(removed, Assert.Single(asked).Removed); // asked before the first piece came up
        Assert.Equal(("p1", Proof, Pack), Assert.Single(world.Given));
        Assert.Empty(camps);

        // Someone else's camp, or none: the bag isn't asked.
        Assert.True(packs.Unpack(Proof, Pack, "p2", 50, 0, 50, 0, false).Ok);
        asked.Clear();
        Assert.Equal((false, "You have no camp to pack up."), PackUp(packs, "p1"));
        Assert.Equal((false, "This camp isn't yours to pack up."), Answer(Invoke(packs, "PackUp", [typeof(Camp), typeof(string)], camps[0], "p1")));
        Assert.Empty(asked);

        var sources = AllSources();
        foreach (var text in new[] { "Legends.Packs.Fits", "GiveOptions.DryRun" })
            Assert.Contains(text, sources);
    }

    [Fact]
    public void WorldStartOwesThePackBack()
    {
        var (packs, camps, _, log) = Camping();
        if (Member(packs, "Owed") is not IList) Missing("CampPacks.Owed, the packs owed to players");
        var owed = new List<object>();
        SetMember(packs, "Owed", MakeOwedList(owed));
        camps.Add(OutsideCamp("p1", 0));
        camps.Add(new Camp { ModId = Proof, Pack = Pack, PlayerKey = "p2", X = 40, InBase = true, Pieces = [new CampPiece { Prop = "proof-tent", X = 40 }] });
        camps.Add(OutsideCamp("p3", 80));
        camps.Add(new Camp { ModId = "living-gone", Pack = "old-pack", PlayerKey = "p1", InBase = false, Pieces = [] });

        Assert.Equal(3, packs.WorldStarted());
        Assert.Equal(["p2"], camps.Select(c => c.PlayerKey));
        var list = ListMember(packs, "Owed").Cast<object>().Select(OwedText).ToList();
        // In the order the camps were listed. A pack of a mod that isn't here now is kept for when it comes back.
        Assert.Equal([$"{Proof}:{Pack} to p1", $"{Proof}:{Pack} to p3", "living-gone:old-pack to p1"], list);
        Assert.Contains($"packs: {Proof}:{Pack} owed to p1: its camp outside a base is gone after the restart", log);
        Assert.Contains("packs: living-gone:old-pack owed to p1: its camp outside a base is gone after the restart", log);

        // A second start owes nothing more.
        Assert.Equal(0, packs.WorldStarted());
        Assert.Equal(3, ListMember(packs, "Owed").Count);

        var state = TypeNamed("LivingLegends.LegendState");
        var saved = PropertyOf(state, "PacksOwed");
        Assert.Equal(typeof(List<>).MakeGenericType(ApiType("OwedPack")), saved.PropertyType);
        Assert.Equal(0, ((IList)saved.GetValue(Make(state))!).Count);
        Assert.Contains("Legends.Packs.Owed = State.PacksOwed", AllSources());
    }

    [Fact]
    public void JoinGivesOwedPacksBack()
    {
        var (packs, _, world, log) = Camping();
        SetMember(packs, "Owed", MakeOwedList([Owed("p1"), Owed("p2"), Owed("p1", "living-gone", "old-pack"), Owed("p1")]));
        var full = true;
        SetFits(packs, (_, _, _) => full ? (false, "NoRoom") : (true, ""));

        // A full bag: everything stays owed, and chat says so once.
        Assert.Equal([MakeRoom], Joined(packs, "p1"));
        Assert.Empty(world.Given);
        Assert.Equal(4, ListMember(packs, "Owed").Count);
        Assert.Contains($"packs: {Proof}:{Pack} owed to p1 waits: their bag is full", log);
        Assert.Contains("packs: living-gone:old-pack owed to p1 waits: living-gone has no pack old-pack here", log);

        // Room at the next join: each of that player's packs this world has comes back, one chat line each.
        full = false;
        Assert.Equal(["Your Proof Camp Pack is back in your bag.", "Your Proof Camp Pack is back in your bag."], Joined(packs, "p1"));
        Assert.Equal([("p1", Proof, Pack), ("p1", Proof, Pack)], world.Given);
        Assert.Equal([$"{Proof}:{Pack} to p2", "living-gone:old-pack to p1"], ListMember(packs, "Owed").Cast<object>().Select(OwedText));
        Assert.Contains($"packs: {Proof}:{Pack} given back to p1: owed since a restart", log);

        // Kiln can't tell, or the give fails: still owed, nothing in chat.
        SetFits(packs, (_, _, _) => (null, "the player isn't in the game"));
        Assert.Empty(Joined(packs, "p2"));
        Assert.Contains($"packs: {Proof}:{Pack} owed to p2 waits: Kiln can't tell whether it fits their bag: the player isn't in the game", log);
        SetFits(packs, (_, _, _) => (true, ""));
        world.Gives = false;
        Assert.Empty(Joined(packs, "p2"));
        Assert.Contains($"packs: {Proof}:{Pack} owed to p2 waits: the pack couldn't be put in their bag", log);
        Assert.Equal(2, ListMember(packs, "Owed").Count);
        world.Gives = true;
        Assert.Equal(["Your Proof Camp Pack is back in your bag."], Joined(packs, "p2"));

        // Nobody owed: nothing asked, nothing said.
        Assert.Empty(Joined(packs, "p9"));

        var sources = AllSources();
        Assert.Contains("Legends.Packs.Joined(", sources);
    }

    [Fact]
    public void CampsListPacksOwed()
    {
        var (packs, _, _, _) = Camping();
        SetMember(packs, "Owed", MakeOwedList([]));
        Assert.Equal(["camps: 0"], packs.List().Split('\n')); // nothing owed adds no line

        Assert.True(packs.Unpack(Proof, Pack, "p1", 10, 0, 20, 90, false).Ok);
        SetMember(packs, "Owed", MakeOwedList([Owed("p2"), Owed("p3", "living-gone", "old-pack")]));
        Assert.Equal(["camps: 1", $"{Proof}:{Pack} for p1 at 10,0,20 facing 90, outside a base: proof-tent, proof-bedroll, proof-campfire",
            $"owed: {Proof}:{Pack} to p2", "owed: living-gone:old-pack to p3"], packs.List().Split('\n'));
    }

    [Fact]
    public void FillCommandFillsTheBag()
    {
        var fill = CommandThere("legends test fill");
        Assert.Equal("Admin", PermissionOf(fill));
        Assert.Contains("legends test fill [player name]", DescriptionOf(fill));
        var unfill = CommandThere("legends test unfill");
        Assert.Equal("Admin", PermissionOf(unfill));
        Assert.Contains("legends test unfill [player name]", DescriptionOf(unfill));

        var sources = AllSources();
        foreach (var text in new[] { "FreeSlots()", "GiveOptions.NoMerge", "\"Material_T1_Twigs\"", "test: filled ", "test: took back " })
            Assert.Contains(text, sources);
    }

    [Fact]
    public void DocsDescribeThePackFix()
    {
        var core = VersionOfCore();
        VersionIsAtLeast(core, "1.3.0", "core");
        Assert.DoesNotContain(core, new[] { "1.3.0-test.1", "1.3.0-test.2", "1.3.0-test.3", "1.3.0-test.4", "1.3.0-test.5" });

        var contract = ReadModFile("integration", "CONTRACT.md");
        foreach (var text in new[] { MakeRoom, "owed", "next join" })
            Assert.Contains(text, contract);
        ContractDocIsAtLeast(contract, "1.5");

        var commands = KilnCommands();
        foreach (var text in new[] { "1.3.0-test.6", "`legends test fill [player name]`", "`legends test unfill [player name]`", "owed: <mod>:<pack> to <player key>", "their bag is full" })
            Assert.Contains(text, commands);

        var surface = ReadModFile("integration", "api-surface.json");
        foreach (var text in new[] { "OwedPack", "Fits", "Joined(string playerKey)" })
            Assert.Contains(text, surface);

        var unreleased = UnreleasedChangelog();
        Assert.Contains(MakeRoom, unreleased);
        Assert.Matches(new Regex("restart", RegexOptions.IgnoreCase), unreleased);
    }

    [Fact]
    public void WorldEndOwesThePacksStillWaiting()
    {
        var (packs, _, world, log) = Camping();
        if (Member(packs, "Owed") is not IList) Missing("CampPacks.Owed, the packs owed to players");
        var saved = MakeOwedList([]);
        SetMember(packs, "Owed", saved);

        // Every give is held until the test answers it, as the game answers a step or two later.
        var gives = new List<(string Player, TaskCompletionSource<bool> Answer)>();
        SetMember(packs, "GiveConfirmed", (Func<string, string, string, Task<bool>>)((player, _, _) =>
        {
            var answer = new TaskCompletionSource<bool>();
            gives.Add((player, answer));
            return answer.Task;
        }));
        SetMember(packs, "Room", (Func<string, CampPiece, (bool?, string)>)((_, _) => (null, "Unresolved")));

        // p1's pack waits until test.4 gives up and sends it back, a give the game hasn't answered; p2's still waits for Kiln.
        Assert.Equal((false, ""), packs.Unpack(Proof, Pack, "p1", 0, 0, 0, 0, false));
        for (var i = 0; i < 4; i++) packs.Retry();
        Assert.Equal((false, ""), packs.Unpack(Proof, Pack, "p2", 40, 0, 40, 0, false));
        packs.Retry();
        Assert.Equal(["p1"], gives.Select(g => g.Player));

        Assert.Equal(2, Invoke(packs, "WorldEnded", []));
        Assert.Same(saved, Member(packs, "Owed"));
        Assert.Equal([$"{Proof}:{Pack} to p1", $"{Proof}:{Pack} to p2"], saved.Cast<object>().Select(OwedText));
        Assert.Contains($"packs: {Proof}:{Pack} owed to p1: the world ended before it reached their bag", log);
        Assert.Contains($"packs: {Proof}:{Pack} owed to p2: the world ended before it reached their bag", log);

        // Nothing more is given for them now: not by the world's end, not by a retry, not by a second call.
        Invoke(packs, "Use", [typeof(List<Camp>)], new List<Camp>());
        Assert.Empty(packs.Retry());
        Assert.Equal(0, Invoke(packs, "WorldEnded", []));
        Assert.Single(gives);
        Assert.Empty(world.Given);
        Assert.Equal(2, saved.Count);

        // p1's give turns out to have reached the bag: that pack is no longer owed.
        gives[0].Answer.SetResult(true);
        var waitedUntil = DateTime.UtcNow.AddSeconds(5);
        while (saved.Count > 1 && DateTime.UtcNow < waitedUntil) Thread.Sleep(10);
        Assert.Equal([$"{Proof}:{Pack} to p2"], saved.Cast<object>().Select(OwedText));
        Assert.Contains($"packs: {Proof}:{Pack} given back to p1 as the world ended, so it is no longer owed", log);

        // The next join gives p2's once, and p1 nothing more.
        SetMember(packs, "GiveConfirmed", null);
        SetFits(packs, (_, _, _) => (true, ""));
        Assert.Empty(Joined(packs, "p1"));
        Assert.Equal(["Your Proof Camp Pack is back in your bag."], Joined(packs, "p2"));
        Assert.Equal([("p2", Proof, Pack)], world.Given);
        Assert.Empty(saved);

        // In the game core owes them before the world's camps are let go, while Owed is still the save's list.
        var file = CoreSources().FirstOrDefault(f => f.Text.Contains("Legends.Packs.Use([])", StringComparison.Ordinal));
        Assert.NotNull(file);
        var ended = file.Text.IndexOf("Legends.Packs.WorldEnded()", StringComparison.Ordinal);
        Assert.True(ended >= 0, "core calls Legends.Packs.WorldEnded() where the world ends");
        Assert.True(ended < file.Text.IndexOf("Legends.Packs.Use([])", StringComparison.Ordinal), "WorldEnded comes before Use([])");
    }

    // A List<OwedPack> holding these, for CampPacks.Owed.
    static IList MakeOwedList(IEnumerable<object> owed)
    {
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(ApiType("OwedPack")))!;
        foreach (var o in owed) list.Add(o);
        return list;
    }
}

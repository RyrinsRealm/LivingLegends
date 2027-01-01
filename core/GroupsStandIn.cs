using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Host to a joined player's game: the groups-test block is on the host's page with these values, or gone (On false).
sealed class GroupsTestMessage
{
    public bool On { get; set; }
    public Dictionary<string, double> Days { get; set; } = new();
}

// The groups stand-in's foods, 5 groups of 20, and its settings.
static class GroupsTestFoods
{
    static readonly (string Group, string[] Foods)[] Foods =
    [
        ("Meat", ["beef", "pork", "lamb", "mutton", "veal", "venison", "boar", "rabbit", "hare", "goat", "chicken", "duck",
            "goose", "turkey", "quail", "pheasant", "bacon", "ham", "sausage", "jerky"]),
        ("Vegetables", ["carrot", "onion", "leek", "garlic", "cabbage", "kale", "turnip", "parsnip", "beet", "radish",
            "potato", "pea", "bean", "lentil", "pumpkin", "squash", "celery", "spinach", "lettuce", "mushroom"]),
        ("Grain", ["wheat", "barley", "oats", "rye", "corn", "rice", "millet", "flour", "bread", "biscuit", "cracker",
            "porridge", "groats", "bran", "malt", "dough", "flatbread", "pie-crust", "noodle", "dumpling"]),
        ("Dairy", ["milk", "cream", "butter", "cheese", "curd", "whey", "yogurt", "buttermilk", "goat-milk", "goat-cheese",
            "soft-cheese", "hard-cheese", "smoked-cheese", "cream-cheese", "custard", "egg", "duck-egg", "goose-egg",
            "quail-egg", "ghee"]),
        ("Fish", ["trout", "salmon", "carp", "pike", "perch", "eel", "cod", "herring", "mackerel", "sardine", "anchovy",
            "tuna", "catfish", "bass", "sturgeon", "crab", "shrimp", "mussel", "oyster", "clam"]),
    ];

    // Every food keeps its days under "<food>-days". The Meat settings carry given names ("Beef: days kept"); the rest
    // show their keys in readable form ("Carrot days"). The host and a joined game's copy both come from here.
    internal static IReadOnlyList<Setting> Settings(Func<string, double> read, Action<string, double> write) =>
        Foods.SelectMany(g => g.Foods.Select(food =>
        {
            var name = $"{food}-days";
            var setting = Setting.Number(name, 1, 30, 1, () => read(name), days => write(name, days)).In(g.Group);
            return g.Group == "Meat" ? setting.Shown($"{char.ToUpperInvariant(food[0])}{food[1..]}: days kept") : setting;
        })).ToList();
}

// A stand-in mod with a long, grouped list of settings, for a look at the page's groups and search box: groups-test, 100
// numbers in 5 groups of 20, kept in memory, on the page only while `legends test groups on` has it there. A joined
// player's page gets a copy from the host, read-only like every other setting there.
public sealed partial class LivingLegendsMod
{
    const string GroupsTest = "groups-test";

    volatile bool groupsTestOn;
    // A joined game's copy of the host's block, which never writes.
    volatile bool groupsTestMirrored;
    readonly Dictionary<string, double> groupsTestDays = new();
    readonly Dictionary<EntityId, ulong> groupsTestOwed = new();

    [Command("legends test groups", Description = "Test: adds the stand-in mod groups-test, 100 number settings in 5 groups with a search box, or takes it away: legends test groups on|off", Permission = CommandPermission.Admin)]
    string TestGroups(CommandContext c, [Greedy] string text = "")
    {
        if (!Started) return Idle;
        switch (text.Trim().ToLowerInvariant())
        {
            case "on":
                lock (groupsTestDays) groupsTestDays.Clear();
                AddGroupsTest(mirrored: false);
                Log.Info($"groups: stand-in {GroupsTest} added");
                TellPlayersAboutGroupsTest();
                return $"{GroupsTest} is on the page: 100 settings in 5 groups.";
            case "off":
                if (!groupsTestOn) return $"{GroupsTest} isn't on the page.";
                RemoveGroupsTest();
                Log.Info($"groups: stand-in {GroupsTest} removed");
                TellPlayersAboutGroupsTest();
                return $"{GroupsTest} is gone from the page.";
            default:
                return "legends test groups on|off";
        }
    }

    // Every food keeps 5 days until set.
    void AddGroupsTest(bool mirrored)
    {
        groupsTestMirrored = mirrored;
        Legends.Settings.Register(GroupsTest, GroupsTest, GroupsTestFoods.Settings(DaysOf, SetDays));
        groupsTestOn = true;
        ShowOptions(SavedNote());
    }

    double DaysOf(string name)
    {
        lock (groupsTestDays) return groupsTestDays.GetValueOrDefault(name, 5);
    }

    // A joined game's page is read-only, so a copy's write never comes; the host's values arrive by message.
    void SetDays(string name, double days)
    {
        if (groupsTestMirrored) return;
        lock (groupsTestDays) groupsTestDays[name] = days;
        TellPlayersAboutGroupsTest();
    }

    void RemoveGroupsTest()
    {
        groupsTestOn = groupsTestMirrored = false;
        Legends.Settings.Remove(GroupsTest);
        ShowOptions(SavedNote());
    }

    GroupsTestMessage GroupsTestNow()
    {
        lock (groupsTestDays) return new() { On = groupsTestOn, Days = new(groupsTestDays) };
    }

    void TellPlayersAboutGroupsTest()
    {
        if (welcomeChannel is null) return;
        List<Player> players;
        try { players = Players.All.Where(p => p.InGame && p.Entity != Client.LocalPlayer).ToList(); }
        catch (KilnUnavailableException) { return; }
        foreach (var p in players) SendTo(p.Entity, GroupsTestNow(), "groups");
    }

    bool SendGroupsTest(EntityId player) => SendTo(player, GroupsTestNow(), "groups");

    // A joined game, main thread.
    void OnGroupsTestMessage(GroupsTestMessage message, NetContext context)
    {
        if (started) return;
        if (!message.On)
        {
            if (groupsTestOn) RemoveGroupsTest();
            return;
        }
        lock (groupsTestDays)
        {
            groupsTestDays.Clear();
            foreach (var (name, days) in message.Days) groupsTestDays[name] = days;
        }
        if (!groupsTestOn) AddGroupsTest(mirrored: true);
        else ShowOptions(SavedNote());
    }
}

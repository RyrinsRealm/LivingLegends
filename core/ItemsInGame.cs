using Kiln;
using LivingLegends.Api;

namespace LivingLegends;

// Host to a joined player's game: the page's "Items: N from M mods" line, as the host counts it.
sealed class ItemsMessage
{
    public string Summary { get; set; } = "";
}

// The item pipeline in the game: Kiln's side of Legends.Items, its commands, the page's count and the stand-in mod
// items-test, which goes through the same Legends.Items calls an add-on makes.
public sealed partial class LivingLegendsMod
{
    const string ItemsStandIn = "items-test";
    // Fixed forever, like any released item's: a test world may keep a stack of the bundle.
    static readonly Guid BundleGuid = Guid.Parse("ad681d13-7800-448f-83a7-a722c8878807");
    static readonly Guid BundleRecipeGuid = Guid.Parse("396fd2f9-cfe0-4e61-8650-fcb5cac3286a");

    // The count a joined game got from its host; null in a game that runs its own world.
    volatile string? hostItems;
    // The count the joined players were last sent.
    string itemsSent = "";
    readonly Dictionary<EntityId, ulong> itemsOwed = new();

    // OnLoad, before the add-ons' OnLoad: they register through Legends.Items there.
    void ConnectItems()
    {
        Legends.Items.Log = Log.Info;
        Legends.Items.Worlds = Definitions;
        Legends.Items.Connect(SendItem, SendRecipe, SendBed, SendProp, SendItemBlock);
    }

    // Kiln's outcome of every definition. Where new content isn't there, nothing was defined either.
    static IReadOnlyList<ContentDefinition> Definitions()
    {
        try { return NewContent.Definitions(); }
        catch (KilnUnavailableException) { return []; }
    }

    // Each second while the world runs: what each world really has, once per change.
    void LogWorldLines()
    {
        Legends.Items.WorldsHere = Client.IsDedicatedServer ? 1 : 2;
        foreach (var line in Legends.Items.WorldLines()) Log.Info(line);
    }

    // Kiln makes each definition the calling mod's, so core registers them all as its own. One Kiln already has from a
    // mod that registered it itself stays that mod's: two definitions of one item would both claim the saved stacks. A
    // game without new content (KilnUnavailableException) is Kiln refusing, which the pipeline records as such.
    uint SendItem(ItemDefinition item)
    {
        try
        {
            var theirs = NewContent.Definitions().FirstOrDefault(d => d.Guid == item.Guid && !d.IsPlaceholder && d.Mod is { } m && m != Id);
            if (theirs is not null) throw new ArgumentException($"GUID {item.Guid} is already {theirs.Mod}'s item {theirs.Name} in Kiln");
            return NewContent.Register(item).Id;
        }
        catch (KilnUnavailableException ex)
        {
            throw new NotSupportedException(ex.Message, ex);
        }
    }

    uint SendRecipe(RecipeDefinition recipe)
    {
        try
        {
            // Kiln counts a definition made during an add-on's OnLoad as the add-on's, core's calls included. A recipe
            // sent again from there (its held light has just registered) finds itself under that mod's id.
            var sender = Legends.Items.All.FirstOrDefault(r => r.Guid == recipe.Guid && r.State == "registered")?.ModId;
            var theirs = NewContent.Definitions().FirstOrDefault(d => d.Guid == recipe.Guid && !d.IsPlaceholder && d.Mod is { } m && m != Id && m != sender);
            if (theirs is not null) throw new ArgumentException($"GUID {recipe.Guid} is already {theirs.Mod}'s {theirs.Name} in Kiln");
            return NewContent.Register(recipe).Id;
        }
        catch (KilnUnavailableException ex)
        {
            throw new NotSupportedException(ex.Message, ex);
        }
    }

    // Called from the add-on's Register in its OnLoad, so Kiln names the block after the add-on. Which mod's folder Kiln
    // reads Visual.Model and Visual.Icon from for a block defined this way hasn't been seen in a game yet. A spawn point
    // that sleeps the night through unless the bed says not.
    static uint SendBed(string modId, BedSpec bed)
    {
        try
        {
            return Blocks.Define(bed.Name, ItemPipeline.ToBlock(bed)).Id;
        }
        catch (BlockError ex)
        {
            throw new ArgumentException(ex.Message, ex);
        }
        catch (KilnUnavailableException ex)
        {
            throw new NotSupportedException(ex.Message, ex);
        }
    }

    static uint SendProp(string modId, PropSpec prop)
    {
        try
        {
            return Blocks.Define(prop.Name, ItemPipeline.ToBlock(prop)).Id;
        }
        catch (BlockError ex)
        {
            throw new ArgumentException(ex.Message, ex);
        }
        catch (KilnUnavailableException ex)
        {
            throw new NotSupportedException(ex.Message, ex);
        }
    }

    // An item with a model of its own, from the add-on's Register in its OnLoad as a bed is, so Kiln names the block after
    // the add-on and finds its light in the add-on's own blocks/*.json. The ground item goes first: the item's look names it.
    static uint SendItemBlock(string modId, ItemSpec item)
    {
        try
        {
            var theirs = NewContent.Definitions().FirstOrDefault(d => d.Guid == item.Guid && !d.IsPlaceholder && d.Mod is { } m && m != modId);
            if (theirs is not null) throw new ArgumentException($"GUID {item.Guid} is already {theirs.Mod}'s item {theirs.Name} in Kiln");
            Blocks.Define(ItemPipeline.GroundName(item), ItemPipeline.GroundOf(modId, item));
            return Blocks.Define(item.Name, ItemPipeline.ToBlock(modId, item)).Id;
        }
        catch (BlockError ex)
        {
            throw new ArgumentException(ex.Message, ex);
        }
        catch (KilnUnavailableException ex)
        {
            throw new NotSupportedException(ex.Message, ex);
        }
    }

    // Each second while the world runs, only while a recipe waits for its switch: an add-on changes its switches on
    // its own too, so asking is the one way to hear it.
    void SendSwitchedRecipes()
    {
        if (Legends.Items.WaitsForSwitches) Legends.Items.SendRecipes(SwitchIsOn);
    }

    bool SwitchIsOn(string modId, string name)
    {
        if (!IsLoaded(modId) || Legends.Settings.KindOf(modId, name) != "switch") return false;
        try { return Legends.Settings.Get(modId, name) == "on"; }
        catch (Exception ex)
        {
            WarnOnce(modId, "read", $"items: {modId} could not read its switch {name}: {ex.Message}");
            return false;
        }
    }

    string ItemsLine() => hostItems ?? Legends.Items.Summary;

    // Each second on the host: joined players' pages follow a new count (the stand-in, a recipe's switch).
    void SendItemsCount()
    {
        var summary = Legends.Items.Summary;
        if (summary == itemsSent) return;
        List<Player> players;
        try { players = Players.All.Where(p => p.InGame && p.Entity != Client.LocalPlayer).ToList(); }
        catch (KilnUnavailableException) { return; }
        foreach (var p in players) SendItemsTo(p.Entity);
        itemsSent = summary;
    }

    bool SendItemsTo(EntityId player) => SendTo(player, new ItemsMessage { Summary = Legends.Items.Summary }, "items");

    // A joined game, main thread.
    void OnItemsMessage(ItemsMessage message, NetContext context)
    {
        if (started) return;
        hostItems = message.Summary;
    }

    [Command("legends items", Description = "Every item, recipe, bed and prop the Living mods added through core: its id, or why it waits or was refused", Permission = CommandPermission.Everyone)]
    string ItemsCommand(CommandContext c) => Legends.Items.List();

    [Command("legends items show", Description = "Every field core handed Kiln for a bed or prop of a Living mod: legends items show <mod>:<name>", Permission = CommandPermission.Everyone)]
    string ItemsShow(CommandContext c, [Greedy] string text = "")
    {
        var (ok, message) = Legends.Items.Show(text);
        Log.Info(ok ? message : $"items: show '{text.Trim()}' refused: {message}");
        return message;
    }

    [Command("legends items give", Description = "Puts an item, bed or prop of a Living mod, or a game item, in a player's bag (yours with no name): legends items give <mod>:<name> [count] [player name]", Permission = CommandPermission.Admin)]
    string ItemsGive(CommandContext c, [Greedy] string text = "")
    {
        if (!Ready) return Idle;
        var (ok, why, id, name, count, playerName) = Legends.Items.ParseGive(text);
        if (!ok)
        {
            Log.Info($"items: give '{text.Trim()}' refused: {why}");
            return why;
        }
        if (PlayerNamed(c, playerName) is not { } p) return NoSuchPlayer(playerName);
        var shown = text.Trim().Split(' ')[0];
        _ = GiveItem(p, id, name, shown, count);
        return $"Giving {count} {shown} to {p.Name}.";
    }

    // Items.Give answers with a Task; a command must not wait on the tick thread. A pipeline item goes by its id, a game
    // item by its name.
    async Task GiveItem(Player p, uint id, string name, string shown, int count)
    {
        try
        {
            var given = id != 0 ? await Items.Give(p.Entity, new ItemId(id), count) : await Items.Give(p.Entity, name, count);
            if (given.Done > 0) Log.Info($"items: gave {given.Done} {shown} to {p.Name}");
            if (given.Status != ItemsStatus.Done) Log.Warn($"items: {shown} for {p.Name}: {given.Status} {given.Message}");
        }
        catch (Exception ex) when (ex is KilnUnavailableException or InvalidOperationException or ArgumentException)
        {
            Log.Warn($"items: {shown} not given to {p.Name}: {ex.Message}");
        }
    }

    [Command("legends test items", Description = "Test: saves this PC's switch (test-switches.json in core's data folder) for the stand-in mod items-test (a bundle, its recipe at hand and a copy that reuses the bundle's GUID), which goes through Legends.Items at the next start of this game or server: legends test items on|off", Permission = CommandPermission.Admin)]
    string TestItemsCommand(CommandContext c, [Greedy] string text = "")
    {
        // Works in a joined game too: the switch is this PC's own, in core's data folder, and only takes effect at load.
        var (on, answer) = TestItemsSwitch(switches.TestItems, text);
        switches.TestItems = on;
        switches.Save();
        if (switches.LastWriteError is { } e) answer = $"items: test switch not saved: {e}";
        Log.Info(answer);
        return answer;
    }

    // The switch after the command, and its answer.
    static (bool On, string Answer) TestItemsSwitch(bool on, string text)
    {
        switch (text.Trim().ToLowerInvariant())
        {
            case "on":
                if (on) return (true, "items: test switch already on");
                return (true, $"items: test switch on; the stand-in {ItemsStandIn} registers at the next start of this game or server");
            case "off":
                if (!on) return (false, "items: test switch already off");
                // Kiln keeps a definition for the life of the process, so the stand-in's stacks stay valid.
                return (false, $"items: test switch off; the stand-in {ItemsStandIn} is left out from the next start (its items stay registered until the game closes)");
            default:
                return (on, "legends test items on|off");
        }
    }

    // OnLoad with the test switch on: the same calls an add-on makes in its OnLoad. The copy is refused on purpose.
    static IReadOnlyList<string> RegisterStandIn(ItemPipeline items) =>
    [
        items.Register(ItemsStandIn, new ItemSpec
        {
            Guid = BundleGuid,
            Name = "LegendsTest_Bundle",
            LooksLike = "Material_T1_Twigs",
            DisplayName = "Test Bundle",
            Description = "Twigs tied up to test Living Legends' items.",
        }).Message,
        items.Register(ItemsStandIn, new RecipeSpec
        {
            Guid = BundleRecipeGuid,
            Name = "LegendsTest_Bundle_Recipe",
            Station = "hand",
            Inputs = [("Material_T1_Twigs", 2)],
            Outputs = [("LegendsTest_Bundle", 1)],
        }).Message,
        items.Register(ItemsStandIn, new ItemSpec
        {
            Guid = BundleGuid,
            Name = "LegendsTest_Copy",
            LooksLike = "Material_T1_Twigs",
            DisplayName = "Test Copy",
            Description = "Never registered: its GUID is the Test Bundle's.",
        }).Message,
    ];
}

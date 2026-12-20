using System.Globalization;
using System.Text.RegularExpressions;
using Kiln;

namespace LivingLegends.Api;

// An item a Living mod adds: a copy of the game item LooksLike, which brings its model, picture and behaviour (a copy of
// a food or potion keeps its effect), under the mod's own fixed GUID. Saved stacks find the item again by that GUID, so a
// released one never changes.
public sealed class ItemSpec
{
    public Guid Guid { get; init; }
    // The debug name recipes and `legends items give` use: 3 to 64 letters, digits and underscores, starting with a letter.
    public string Name { get; init; } = "";
    public string LooksLike { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string Description { get; init; } = "";
    // A PNG in the mod's own folder ("icons/rope.png"), or null for LooksLike's picture.
    public string? Icon { get; init; }
}

// A recipe a Living mod adds, unlocked for everyone. Station is "hand" (the player's own crafting menu) or a game
// workshop as "0x" and 8 hex digits. Switch names one of the mod's own switches: the recipe waits until it is on.
public sealed class RecipeSpec
{
    public Guid Guid { get; init; }
    public string Name { get; init; } = "";
    public string Station { get; init; } = "hand";
    public IReadOnlyList<(string Item, int Count)> Inputs { get; init; } = [];
    public IReadOnlyList<(string Item, int Count)> Outputs { get; init; } = [];
    public string? Switch { get; init; }
}

// A bed a Living mod adds: a copy of the game bed LooksLike that is also a spawn point and sleeps the night through.
public sealed class BedSpec
{
    // 3 to 64 lower-case letters, digits and hyphens ("camp-bed").
    public string Name { get; init; } = "";
    public string LooksLike { get; init; } = "";
    public string DisplayName { get; init; } = "";
}

// One thing a mod handed the pipeline. Kind is "item", "recipe" or "bed"; State "waiting", "registered" or "refused",
// with Problem saying why when it isn't registered. Guid is empty for a bed, whose id Kiln makes from its name.
public sealed record ItemRecord(string ModId, string Kind, string Name, Guid Guid, string State, uint Id, string Problem);

// Core's one road for the Living mods' items, recipes and beds: it checks each description, hands it to Kiln under the
// GUID the mod wrote and keeps a record of what became of it. Core registers everything as its own, so two mods never
// both define one item. Any thread; a mod calls Register in its OnLoad.
public sealed partial class ItemPipeline
{
    const int MaxStacks = 32;
    const int MaxCount = 65535;
    const int MaxGive = 999;
    const string NoKiln = "core is not connected to Kiln yet";

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]{2,63}$")]
    private static partial Regex ItemName();

    [GeneratedRegex("^[a-z0-9-]{3,64}$")]
    private static partial Regex BedName();

    [GeneratedRegex("^0x[0-9A-Fa-f]{8}$")]
    private static partial Regex Workshop();

    // A game item's debug name, as `legends items give` takes it ("Material_T1_Twigs").
    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_.\-]*$")]
    private static partial Regex GameItemName();

    Func<ItemDefinition, uint>? sendItem;
    Func<RecipeDefinition, uint>? sendRecipe;
    Func<string, BedSpec, uint>? sendBed;
    // Each record with the description it was made from, to send it once Kiln is there (or its recipe's switch is on).
    readonly List<(ItemRecord Record, object Spec)> entries = [];
    readonly Lock gate = new();

    // No Kiln: everything waits until core connects it.
    public ItemPipeline() { }

    // Each sender gives back the Kiln id, or throws ArgumentException or NotSupportedException when Kiln refuses.
    public ItemPipeline(Func<ItemDefinition, uint> sendItem, Func<RecipeDefinition, uint> sendRecipe, Func<string, BedSpec, uint> sendBed)
    {
        this.sendItem = sendItem;
        this.sendRecipe = sendRecipe;
        this.sendBed = sendBed;
    }

    // Each registration's line, for core's log.
    internal Action<string>? Log { get; set; }

    // Core in its OnLoad, before the add-ons' OnLoad: what waited for Kiln goes now, except recipes waiting for a switch.
    internal void Connect(Func<ItemDefinition, uint> items, Func<RecipeDefinition, uint> recipes, Func<string, BedSpec, uint> beds)
    {
        lock (gate)
        {
            sendItem = items;
            sendRecipe = recipes;
            sendBed = beds;
            foreach (var (record, spec) in entries.Where(e => e.Record.State == "waiting" && e.Record.Problem == NoKiln).ToList())
                Tell(Send(record, spec, switchOn: false));
        }
    }

    public static ItemDefinition ToKiln(ItemSpec spec) => new()
    {
        Guid = spec.Guid,
        Name = spec.Name,
        BaseOn = spec.LooksLike,
        DisplayName = spec.DisplayName,
        Description = spec.Description,
        Icon = spec.Icon,
    };

    public static RecipeDefinition ToKiln(RecipeSpec spec) => new()
    {
        Guid = spec.Guid,
        Name = spec.Name,
        Station = spec.Station,
        Inputs = spec.Inputs.Select(s => new RecipeIngredient(s.Item, s.Count)).ToList(),
        Outputs = spec.Outputs.Select(s => new RecipeIngredient(s.Item, s.Count)).ToList(),
        Unlock = RecipeUnlock.Always,
    };

    public (bool Ok, string Message) Register(string modId, ItemSpec spec)
    {
        var why = CheckMod(modId) ?? CheckGuid(spec.Guid) ?? CheckName(spec.Name)
                  ?? Blank(spec.LooksLike, "LooksLike") ?? Blank(spec.DisplayName, "DisplayName");
        return Register(modId, "item", spec.Name, spec.Guid, spec, why);
    }

    public (bool Ok, string Message) Register(string modId, RecipeSpec spec)
    {
        var why = CheckMod(modId) ?? CheckGuid(spec.Guid) ?? CheckName(spec.Name) ?? CheckStation(spec.Station)
                  ?? CheckStacks(spec.Inputs, "Inputs") ?? CheckStacks(spec.Outputs, "Outputs")
                  ?? (spec.Switch is { } s && string.IsNullOrWhiteSpace(s) ? "Switch is blank: name one of the mod's switches, or leave it null" : null);
        return Register(modId, "recipe", spec.Name, spec.Guid, spec, why);
    }

    public (bool Ok, string Message) Register(string modId, BedSpec spec)
    {
        var why = CheckMod(modId)
                  ?? (spec.Name is { } n && BedName().IsMatch(n) ? null : $"Name '{spec.Name}' is not 3 to 64 lower-case letters, digits and hyphens")
                  ?? Blank(spec.LooksLike, "LooksLike") ?? Blank(spec.DisplayName, "DisplayName");
        return Register(modId, "bed", spec.Name, Guid.Empty, spec, why);
    }

    (bool Ok, string Message) Register(string modId, string kind, string name, Guid guid, object spec, string? why)
    {
        lock (gate)
        {
            var mine = entries.Select(e => e.Record)
                .FirstOrDefault(r => r.ModId == modId && r.Kind == kind && r.Name == name && r.State != "refused");
            if (why is null && mine is not null && mine.Guid == guid)
            {
                if (mine.State == "waiting") return Tell((true, Line(mine, $"waiting: {mine.Problem}")));
                return Tell((true, Line(mine, $"already registered 0x{mine.Id:x8}")));
            }
            why ??= Conflict(modId, kind, name, guid);
            var record = new ItemRecord(modId, kind, name, guid, "waiting", 0, "");
            if (why is not null)
            {
                // A name the mod already has stays as it is; the refusal is only answered.
                if (mine is null) Keep(record with { State = "refused", Problem = why }, spec);
                return Tell((false, Line(record, $"refused: {why}")));
            }
            return Tell(Send(record, spec, switchOn: false));
        }
    }

    (bool Ok, string Message) Tell((bool Ok, string Message) answer)
    {
        Log?.Invoke(answer.Message);
        return answer;
    }

    static string Line(ItemRecord r, string what) => $"items: {r.ModId}:{r.Name} {what}";

    // A GUID is one thing of one mod under one name; a name is one item (or one recipe, or one bed) of one mod.
    string? Conflict(string modId, string kind, string name, Guid guid)
    {
        var live = entries.Select(e => e.Record).Where(r => r.State != "refused").ToList();
        if (guid != Guid.Empty && live.FirstOrDefault(r => r.Guid == guid) is { } owner)
            return owner.ModId == modId
                ? $"GUID {guid} is already this mod's {owner.Kind} {owner.Name}"
                : $"GUID {guid} is already {owner.ModId}'s {owner.Kind} {owner.Name}";
        if (live.FirstOrDefault(r => r.Kind == kind && r.Name == name) is { } named)
            return $"the name {name} is already {named.ModId}'s {kind}";
        return null;
    }

    // Under the lock. Kiln refusing is the mod's problem to fix, never a reason to stop the next registration.
    (bool Ok, string Message) Send(ItemRecord record, object spec, bool switchOn)
    {
        if (spec is RecipeSpec { Switch: { } switchName } && !switchOn)
            return Wait(record with { State = "waiting", Problem = SwitchOff(record.ModId, switchName) }, spec);
        if (sendItem is null || sendRecipe is null || sendBed is null) return Wait(record with { State = "waiting", Problem = NoKiln }, spec);
        try
        {
            var id = spec switch
            {
                ItemSpec item => sendItem(ToKiln(item)),
                RecipeSpec recipe => sendRecipe(ToKiln(recipe)),
                _ => sendBed(record.ModId, (BedSpec)spec),
            };
            var registered = record with { State = "registered", Id = id, Problem = "" };
            Keep(registered, spec);
            return (true, Line(registered, $"registered 0x{id:x8}"));
        }
        catch (Exception ex)
        {
            // Whatever Kiln throws, the record is refused: it is kept, so a recipe is not sent (and does not throw) again
            // each second, and the next registration still goes through.
            var refused = record with { State = "refused", Problem = ex.Message };
            Keep(refused, spec);
            return (false, Line(refused, $"refused: {ex.Message}"));
        }
    }

    (bool Ok, string Message) Wait(ItemRecord waiting, object spec)
    {
        Keep(waiting, spec);
        return (true, Line(waiting, $"waiting: {waiting.Problem}"));
    }

    static string SwitchOff(string modId, string switchName) => $"switch {modId}:{switchName} is off";

    // One record per mod, kind and name: a new answer replaces the old one in its place in the list.
    void Keep(ItemRecord record, object spec)
    {
        var at = entries.FindIndex(e => e.Record.ModId == record.ModId && e.Record.Kind == record.Kind && e.Record.Name == record.Name);
        if (at < 0) entries.Add((record, spec));
        else entries[at] = (record, spec);
    }

    // Recipes waiting for a switch go to Kiln once their switch (mod id, switch name) is on, once each. The answer is how
    // many went.
    public int SendRecipes(Func<string, string, bool> switchOn)
    {
        lock (gate)
        {
            if (sendRecipe is null) return 0;
            var due = entries.Where(e => e.Record.State == "waiting" && e.Spec is RecipeSpec { Switch: { } s }
                                         && e.Record.Problem == SwitchOff(e.Record.ModId, s) && switchOn(e.Record.ModId, s)).ToList();
            foreach (var (record, spec) in due) Tell(Send(record, spec, switchOn: true));
            return due.Count;
        }
    }

    // Whether a recipe waits for its switch: core asks the switches only then.
    internal bool WaitsForSwitches
    {
        get
        {
            lock (gate) return entries.Any(e => e.Record.State == "waiting" && e.Record.Problem != NoKiln);
        }
    }

    public IReadOnlyList<ItemRecord> All
    {
        get
        {
            lock (gate) return entries.Select(e => e.Record).ToList();
        }
    }

    // "Items: N from M mods": the registered items and beds, and the mods they come from.
    public string Summary
    {
        get
        {
            var shown = All.Where(r => r.State == "registered" && r.Kind != "recipe").ToList();
            return $"Items: {shown.Count} from {shown.Select(r => r.ModId).Distinct().Count()} mods";
        }
    }

    // The summary, then one line per thing.
    public string List()
    {
        var lines = new List<string> { Summary };
        foreach (var r in All)
        {
            lines.Add(r.State == "registered"
                ? $"{r.ModId}:{r.Name} {r.Kind} 0x{r.Id:x8} registered"
                : $"{r.ModId}:{r.Name} {r.Kind} {r.State}: {r.Problem}");
        }
        return string.Join("\n", lines);
    }

    // `legends items give <mod>:<name> [count] [player name]`, or a game item's name in place of <mod>:<name>. Id is the
    // pipeline item's or bed's, 0 for a game item (given by name); Player is "" for whoever ran the command.
    public (bool Ok, string Message, uint Id, string Name, int Count, string Player) ParseGive(string text)
    {
        const string Usage = "legends items give <mod>:<name> [count] [player name]";
        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return Refuse(Usage);
        var count = 1;
        if (parts.Length > 1 && (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out count) || count < 1 || count > MaxGive))
            return Refuse($"'{parts[1]}' is not a count from 1 to {MaxGive}. {Usage}");
        var player = string.Join(' ', parts.Skip(2));

        var target = parts[0];
        var cut = target.IndexOf(':');
        if (cut < 0)
        {
            if (!GameItemName().IsMatch(target)) return Refuse($"'{target}' is not an item name. {Usage}");
            return (true, "", 0, target, count, player);
        }
        var (modId, name) = (target[..cut], target[(cut + 1)..]);
        var found = All.Where(r => r.ModId == modId && r.Name == name).ToList();
        if (found.Count == 0) return Refuse($"{target} is not an item core has. legends items lists them.");
        if (found.FirstOrDefault(r => r.Kind != "recipe") is not { } thing) return Refuse($"{target} is a recipe, not an item.");
        if (thing.State != "registered") return Refuse($"{target} is not registered ({thing.State}: {thing.Problem}).");
        return (true, "", thing.Id, name, count, player);
    }

    static (bool, string, uint, string, int, string) Refuse(string why) => (false, why, 0, "", 0, "");

    static string? CheckMod(string modId) => string.IsNullOrWhiteSpace(modId) ? "no mod id" : null;

    static string? CheckGuid(Guid guid) => guid == Guid.Empty ? "the GUID is empty: write a fixed one and never change it" : null;

    static string? CheckName(string name) =>
        name is not null && ItemName().IsMatch(name) ? null : $"Name '{name}' is not 3 to 64 letters, digits and underscores starting with a letter";

    static string? Blank(string text, string field) => string.IsNullOrWhiteSpace(text) ? $"{field} is blank" : null;

    static string? CheckStation(string station) =>
        station == "hand" || (station is not null && Workshop().IsMatch(station)) ? null : $"Station '{station}' is not hand or 0x and 8 hex digits";

    static string? CheckStacks(IReadOnlyList<(string Item, int Count)>? stacks, string field)
    {
        if (stacks is null || stacks.Count is 0 or > MaxStacks) return $"{field} has {stacks?.Count ?? 0} stacks, not 1 to {MaxStacks}";
        foreach (var (item, count) in stacks)
        {
            if (string.IsNullOrWhiteSpace(item)) return $"{field} has a blank item name";
            if (count is < 1 or > MaxCount) return $"{field} asks {count} {item}, not 1 to {MaxCount}";
        }
        return null;
    }
}

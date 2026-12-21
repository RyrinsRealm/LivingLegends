using System.Reflection;
using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.0.3 (spec: .modkit/specs/core-1.0.3/SPEC.md). The spec names no types, so these
// tests fix the shape the build must give them. All of it is in LivingLegends.Api:
//   Setting                      static Switch(name, Func<bool> read, Action<bool> write)
//                                static Choice(name, IReadOnlyList<string> states, Func<string> read, Action<string> write)
//                                static Number(name, double min, double max, double step, Func<double> read, Action<double> write)
//                                static TextList(name, Func<IReadOnlyList<string>> read, Action<IReadOnlyList<string>> write)
//   SettingsRegistry             Register(modId, title, IReadOnlyList<Setting>)           (the old switch overloads stay)
//                                NamesOf(modId)  KindOf(modId, name): "switch" | "choice" | "number" | "textlist"
//                                Get(modId, name): the value as text; a switch is "on" or "off", a text list is "a, b, c"
//                                TrySet(modId, name, text): (bool Ok, string? Why); a refusal calls no write callback
//                                SetFromCommand("mod:name", text): (bool Ok, string Message), what `legends set` calls
//   Walkthrough                  Add(modId, stepId, text, comesAfter, IReadOnlyList<string> settingNames)
//                                SettingsOf(modId, stepId, isLoaded): the names that step shows, empty when its mod isn't loaded
//   Legends.Contract             "1.1"
// A name in a text list is letters, digits, spaces, '-', '_' and an apostrophe; nothing else ("bad name!" is refused).
public class Core103Tests
{
    static readonly string[] Switches = ["foods", "drinks"];

    // ---- Building settings through Setting's factories, so a missing factory reads "missing: Setting.Choice(...)"

    static Type SettingType => TypeNamed("LivingLegends.Api.Setting");

    static object Build(string factory, params object[] args)
    {
        var found = SettingType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(m => m.Name == factory && m.GetParameters().Length == args.Length);
        if (found is null) Missing($"Setting.{factory} taking {args.Length} arguments");
        return found.Invoke(null, args)!;
    }

    // A list typed IReadOnlyList<Setting>, which is what Register takes.
    static object SettingList(params object[] settings)
    {
        var list = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(SettingType))!;
        foreach (var s in settings) list.Add(s);
        return list;
    }

    sealed class Store
    {
        public bool Switch;
        public string Choice = "gentle";
        public double Number = 5;
        public List<string> Coffee = ["latte", "mocha"];
        public int Writes;
    }

    static object[] FourKinds(Store s) =>
    [
        Build("Switch", "foods", (Func<bool>)(() => s.Switch), (Action<bool>)(v => { s.Switch = v; s.Writes++; })),
        Build("Choice", "rested", (IReadOnlyList<string>)new[] { "gentle", "normal", "harsh" }, (Func<string>)(() => s.Choice),
            (Action<string>)(v => { s.Choice = v; s.Writes++; })),
        Build("Number", "days", 1.0, 10.0, 1.0, (Func<double>)(() => s.Number), (Action<double>)(v => { s.Number = v; s.Writes++; })),
        Build("TextList", "coffee", (Func<IReadOnlyList<string>>)(() => s.Coffee),
            (Action<IReadOnlyList<string>>)(v => { s.Coffee = v.ToList(); s.Writes++; })),
    ];

    static SettingsRegistry PageWithFourKinds(Store s)
    {
        var registry = new SettingsRegistry();
        Method(typeof(SettingsRegistry), "Register", typeof(string), typeof(string), typeof(IReadOnlyList<>).MakeGenericType(SettingType))
            .Invoke(registry, ["living-test", "Living Test", SettingList(FourKinds(s))]);
        return registry;
    }

    static string Get(SettingsRegistry r, string name) => (string)Call(r, "Get", "living-test", name)!;

    static (bool Ok, string? Why) TrySet(SettingsRegistry r, string name, string text)
    {
        var answer = Call(r, "TrySet", "living-test", name, text)!;
        return ((bool)Member(answer, "Item1")!, (string?)Member(answer, "Item2"));
    }

    // ---- Tests

    [Fact]
    public void OldSwitchRegisterStillWorks()
    {
        var on = new HashSet<string> { "drinks" };
        var registry = new SettingsRegistry();
        registry.Register("living-old", "Living Old", Switches, name => on.Contains(name), (name, value) =>
        {
            if (value) on.Add(name); else on.Remove(name);
        });

        Assert.Equal(["living-old"], registry.PagesFor(_ => true));
        Assert.Empty(registry.PagesFor(_ => false)); // an unloaded mod still shows nothing
        Assert.Equal(Switches, ((IEnumerable<string>)Call(registry, "NamesOf", "living-old")!).ToArray());
        Assert.Equal("switch", Call(registry, "KindOf", "living-old", "foods"));
        Assert.Equal("on", Call(registry, "Get", "living-old", "drinks"));
        Assert.Equal("off", Call(registry, "Get", "living-old", "foods"));

        var answer = Call(registry, "TrySet", "living-old", "foods", "on")!;
        Assert.Equal(true, Member(answer, "Item1"));
        Assert.Contains("foods", on);

        // The page with no callbacks lists its switches and writes nothing.
        registry.Register("living-bare", "Living Bare", Switches);
        Assert.Equal(Switches, ((IEnumerable<string>)Call(registry, "NamesOf", "living-bare")!).ToArray());
    }

    [Fact]
    public void RegistersAllFourKinds()
    {
        var store = new Store { Switch = true };
        var registry = PageWithFourKinds(store);

        Assert.Equal(["foods", "rested", "days", "coffee"], ((IEnumerable<string>)Call(registry, "NamesOf", "living-test")!).ToArray());
        Assert.Equal("switch", Call(registry, "KindOf", "living-test", "foods"));
        Assert.Equal("choice", Call(registry, "KindOf", "living-test", "rested"));
        Assert.Equal("number", Call(registry, "KindOf", "living-test", "days"));
        Assert.Equal("textlist", Call(registry, "KindOf", "living-test", "coffee"));

        Assert.Equal("on", Get(registry, "foods"));
        Assert.Equal("gentle", Get(registry, "rested"));
        Assert.Equal("5", Get(registry, "days"));
        Assert.Equal("latte, mocha", Get(registry, "coffee"));
        Assert.Equal(0, store.Writes); // reading writes nothing
    }

    [Fact]
    public void ChoiceRefusesUnknownState()
    {
        var store = new Store();
        var registry = PageWithFourKinds(store);

        var (ok, why) = TrySet(registry, "rested", "furious");
        Assert.False(ok);
        Assert.False(string.IsNullOrWhiteSpace(why)); // the reason that goes to the log
        Assert.Equal("gentle", store.Choice);
        Assert.Equal(0, store.Writes);

        Assert.True(TrySet(registry, "rested", "harsh").Ok);
        Assert.Equal("harsh", store.Choice);
        Assert.Equal(1, store.Writes);
    }

    [Fact]
    public void NumberRefusesOutOfRange()
    {
        var store = new Store();
        var registry = PageWithFourKinds(store);

        foreach (var bad in new[] { "0", "11", "-3", "many", "", "NaN", "5.5" }) // 5.5 is off the step of 1
        {
            var (ok, why) = TrySet(registry, "days", bad);
            Assert.False(ok, $"'{bad}' should be refused");
            Assert.False(string.IsNullOrWhiteSpace(why));
        }
        Assert.Equal(5, store.Number);
        Assert.Equal(0, store.Writes); // nothing clamped, nothing written

        Assert.True(TrySet(registry, "days", "10").Ok); // the top of the range is allowed
        Assert.Equal(10, store.Number);
    }

    [Fact]
    public void TextListRefusesBadName()
    {
        var store = new Store();
        var registry = PageWithFourKinds(store);

        foreach (var bad in new[] { "latte, bad name!", "latte,, mocha", "a<b" })
        {
            Assert.False(TrySet(registry, "coffee", bad).Ok, $"'{bad}' should be refused");
            Assert.Equal(["latte", "mocha"], store.Coffee); // the old list stays
        }
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public void TextListParsesCommaNames()
    {
        var store = new Store();
        var registry = PageWithFourKinds(store);

        Assert.True(TrySet(registry, "coffee", "a, b,c").Ok);
        Assert.Equal(["a", "b", "c"], store.Coffee);
        Assert.Equal("a, b, c", Get(registry, "coffee"));

        Assert.True(TrySet(registry, "coffee", "flat white").Ok); // a space inside a name is fine
        Assert.Equal(["flat white"], store.Coffee);
    }

    [Fact]
    public void SetCommandUsesSameChecks()
    {
        Assert.NotNull(CommandNamed("legends set")); // `legends switch` keeps working beside it
        Assert.NotNull(CommandNamed("legends switch"));

        var store = new Store();
        var registry = PageWithFourKinds(store);
        (bool Ok, string Message) Set(string target, string text)
        {
            var answer = Call(registry, "SetFromCommand", target, text)!;
            return ((bool)Member(answer, "Item1")!, (string)Member(answer, "Item2")!);
        }

        Assert.True(Set("living-test:rested", "normal").Ok);
        Assert.Equal("normal", store.Choice);

        var bad = Set("living-test:rested", "furious");
        Assert.False(bad.Ok);
        Assert.Contains("furious", bad.Message);
        Assert.Equal("normal", store.Choice); // the old value kept

        Assert.False(Set("living-test:days", "99").Ok);
        Assert.Equal(5, store.Number);
        Assert.False(Set("living-test:nothing", "on").Ok); // no such setting
        Assert.False(Set("living-nobody:foods", "on").Ok); // no such mod
        Assert.False(Set("foods", "on").Ok); // not <mod>:<name>
    }

    [Fact]
    public void WalkthroughStepNamesSettings()
    {
        var walkthrough = new Walkthrough();
        var add = Method(typeof(Walkthrough), "Add", typeof(string), typeof(string), typeof(string), typeof(string),
            typeof(IReadOnlyList<string>));
        add.Invoke(walkthrough, ["living-test", "rest", "Pick how hard rest is.", null, new[] { "rested", "days" }]);
        walkthrough.Add("living-text", "intro", "Welcome.", null); // the old overload names no settings

        string[] Names(string mod, string step, Func<string, bool> loaded) =>
            ((IEnumerable<string>)Call(walkthrough, "SettingsOf", mod, step, loaded)!).ToArray();

        Assert.Equal(["rested", "days"], Names("living-test", "rest", _ => true));
        Assert.Empty(Names("living-test", "rest", id => id != "living-test")); // its mod isn't loaded
        Assert.Empty(Names("living-text", "intro", _ => true));
        Assert.Equal(["living-test:rest", "living-text:intro"], walkthrough.StepsFor(_ => true));
    }

    [Fact]
    public void SettingsOffOnExistingWorld()
    {
        // Registering a page, walking its steps and reading its values all happen at load; none may write.
        var store = new Store();
        var registry = PageWithFourKinds(store);
        var walkthrough = new Walkthrough();
        Method(typeof(Walkthrough), "Add", typeof(string), typeof(string), typeof(string), typeof(string), typeof(IReadOnlyList<string>))
            .Invoke(walkthrough, ["living-test", "rest", "Rest.", null, new[] { "rested" }]);
        _ = walkthrough.StepsFor(_ => true);
        _ = registry.PagesFor(_ => true);
        foreach (var name in new[] { "foods", "rested", "days", "coffee" }) _ = Get(registry, name);
        Assert.Equal(0, store.Writes);

        // A switch the mod reports off shows off; core adds no setting that starts on.
        Assert.Equal("off", Get(registry, "foods"));
        Assert.Equal(Intensity.Off, Legends.Intensity);
        var config = TypeNamed("LivingLegends.LegendsConfig");
        var made = Make(config);
        foreach (var field in config.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType == typeof(bool)))
            Assert.False((bool)field.GetValue(made)!, $"LegendsConfig.{field.Name} starts on");
    }

    [Fact]
    public void ContractIs11AndAcceptsOldMods()
    {
        Assert.Equal("1.4", StaticValue(typeof(Legends), "Contract"));
        Assert.True(Legends.Supports("1.0", "living-old"));
        Assert.True(Legends.Supports("1.1", "living-new"));
        Assert.True(Legends.Supports("1.2", "living-newer"));
        Assert.True(Legends.Supports("1.3", "living-items"));
        Assert.True(Legends.Supports("1.4", "living-props"));
        Assert.False(Legends.Supports("1.5", "living-future"));
        Assert.False(Legends.Supports("2.0", "living-later"));
        Assert.StartsWith("1.2.0", VersionOfCore());
    }

    [Fact]
    public void ApiSurfaceListsNewTypes()
    {
        var surface = ReadModFile("integration", "api-surface.json");
        Assert.Contains("\"contract\": \"1.4\"", surface);
        Assert.Contains("LivingLegends.Api.Setting", surface);
        foreach (var factory in new[] { "Switch", "Choice", "Number", "TextList" })
            Assert.Contains($"static Setting {factory}(", surface);
        Assert.Contains("SetFromCommand", surface);
        Assert.Contains("SettingsOf", surface);
    }
}

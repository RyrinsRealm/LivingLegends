using Xunit;
using static LivingLegends.Tests.CoreShape;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.0 (spec: .modkit/specs/core-1.0/SPEC.md). They name the types core 1.0 adds:
//   LivingLegends.Api.Intensity            enum Off, Gentle, Normal, Harsh
//   LivingLegends.LegendsConfig.Intensity  the one intensity setting, default Off
//   LivingLegends.Api.SettingsRegistry     Register(modId, title, switchNames) / PagesFor(isLoaded)
//   LivingLegends.Api.Walkthrough          Add(modId, stepId, text, comesAfter) / StepsFor(isLoaded)
//   LivingLegends.Api.WelcomeBook          HasSeen(playerKey) / MarkSeen(playerKey)
//   LivingLegends.Api.StoryFlags           Get(playerKey, flag) / Set(playerKey, flag, value), Set not public
//   LivingLegends.Api.Legends.SetFlag(string playerKey, string flag, long value)  the add-ons' door to the flags
public class CoreTests
{
    static readonly Func<string, bool> OnlyLarderLoaded = id => id == "living-larder";

    [Fact]
    public void SwitchesStartOffOnExistingWorld()
    {
        // A saved settings file from before 1.0 has no keys for the new switches, and a world that has never seen
        // them reads the defaults: every switch must come up off.
        var config = new LegendsConfig();
        var on = typeof(LegendsConfig).GetProperties()
            .Where(p => p.PropertyType == typeof(bool) && (bool)p.GetValue(config)!)
            .Select(p => p.Name).ToList();
        Assert.Empty(on); // the names of the switches that start on
    }

    [Fact]
    public void IntensityDefaultsOffAndHasFourSteps()
    {
        var intensity = TypeNamed("LivingLegends.Api.Intensity");
        Assert.True(intensity.IsEnum);
        Assert.Equal(new[] { "Off", "Gentle", "Normal", "Harsh" }, Enum.GetNames(intensity));
        var property = typeof(LegendsConfig).GetProperty("Intensity");
        if (property is null) Missing("LegendsConfig.Intensity");
        Assert.Equal(intensity, property.PropertyType);
        Assert.Equal("Off", property.GetValue(new LegendsConfig())!.ToString());
    }

    [Fact]
    public void OptionsListsOnlyLoadedMods()
    {
        var registry = Make(TypeNamed("LivingLegends.Api.SettingsRegistry"));
        Call(registry, "Register", "living-larder", "Living Larder", new[] { "foods" });
        Call(registry, "Register", "living-lanterns", "Living Lanterns", new[] { "fuel" });
        var pages = ((IEnumerable<string>)Call(registry, "PagesFor", OnlyLarderLoaded)!).ToList();
        Assert.Equal(new[] { "living-larder" }, pages);
    }

    [Fact]
    public void WalkthroughSkipsMissingGateMod()
    {
        var walk = Make(TypeNamed("LivingLegends.Api.Walkthrough"));
        // Lanterns' step comes after Larder's; Larder is loaded, Lanterns is not, and Lethargy's step comes after a
        // mod that is not there at all.
        Call(walk, "Add", "living-larder", "foods", "Turn on the foods you want.", null);
        Call(walk, "Add", "living-lanterns", "fuel", "Pick a fuel.", "living-larder");
        Call(walk, "Add", "living-larder", "meals", "Choose mealtimes.", "living-lethargy");
        var steps = ((IEnumerable<string>)Call(walk, "StepsFor", OnlyLarderLoaded)!).ToList();
        Assert.Equal(new[] { "living-larder:foods", "living-larder:meals" }, steps);
    }

    [Fact]
    public void WelcomeSeenFlagIsPerPlayer()
    {
        var book = Make(TypeNamed("LivingLegends.Api.WelcomeBook"));
        Assert.False((bool)Call(book, "HasSeen", "character:1")!);
        Call(book, "MarkSeen", "character:1");
        Assert.True((bool)Call(book, "HasSeen", "character:1")!);
        Assert.False((bool)Call(book, "HasSeen", "character:2")!);
    }

    [Fact]
    public void StoryFlagsArePerPlayer()
    {
        var flags = Make(TypeNamed("LivingLegends.Api.StoryFlags"));
        Call(flags, "Set", "character:1", "feud.accepted", 1L);
        Assert.Equal(1L, Call(flags, "Get", "character:1", "feud.accepted"));
        Assert.Equal(0L, Call(flags, "Get", "character:2", "feud.accepted"));
    }

    [Fact]
    public void OnlyCoreWritesFlags()
    {
        // Kiln lets only the defining mod write a ModValue, so add-ons never get the store itself: they get the
        // reader on StoryFlags and one writer on Legends that core runs.
        var flags = TypeNamed("LivingLegends.Api.StoryFlags");
        var set = flags.GetMethods().Where(m => m.Name == "Set").ToList();
        Assert.Empty(set); // a public StoryFlags.Set would let add-ons write flags without going through core
        var door = TypeNamed("LivingLegends.Api.Legends")
            .GetMethod("SetFlag", new[] { typeof(string), typeof(string), typeof(long) });
        if (door is null) Missing("Legends.SetFlag(string playerKey, string flag, long value)");
        Assert.True(door.IsPublic);
    }
}

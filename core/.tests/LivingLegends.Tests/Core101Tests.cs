using System.Reflection;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;

namespace LivingLegends.Tests;

// Offline tests of Living Legends core 1.0.1 (spec: .modkit/specs/core-1.0.1/SPEC.md). They name what 1.0.1 adds:
//   core/LivingLegends.csproj                     Sdk="Kiln.Sdk/0.2.0-dev.33.4", Version 1.0.1 (or 1.0.1-<pre>)
//   LivingLegends.MenuPage                         Title "Living Legends", SectionId "main" (the page in Kiln's menu)
//   LivingLegends.OptionsAccess.ReadOnlyNote(bool hostsTheWorld)  null for the host; the "host sets these" line otherwise
//   LivingLegends.Api.WelcomeBook.OnJoin(string playerKey)        true: tell that player's game to open the welcome; writes nothing
//   LivingLegends.Api.PlayerCounters.OptionsFor(string id)        the ModValueOptions core defines a value with (Sync not None)
//   commands "legends welcome show", "legends welcome check" (Admin) and "legends page"
public class Core101Tests
{
    [Fact]
    public void CoreIs101OnKiln33_4()
    {
        var project = ReadModFile("core", "LivingLegends.csproj");
        // Kiln.Sdk 0.2.0-dev.33.4 until core 1.3.0-test.4 (core-1.3-fix3 moved it to 33.34): any 0.2.0-dev.33 SDK.
        Assert.Matches(new System.Text.RegularExpressions.Regex("Sdk=\"Kiln\\.Sdk/0\\.2\\.0-dev\\.33\\.(4|34)\""), project);
        var version = Core.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        // At least 1.0.1: core 1.0.2 moved on from it (spec core-1.0.2 rule 23).
        Assert.True(Version.TryParse(version.Split('-', '+')[0], out var number) && number >= new Version(1, 0, 1),
            $"core is {version}, older than 1.0.1");
    }

    [Fact]
    public void MenuPageIsOneSectionCalledLivingLegends()
    {
        var page = TypeNamed("LivingLegends.MenuPage");
        Assert.Equal("Living Legends", StaticValue(page, "Title"));
        Assert.Equal("main", StaticValue(page, "SectionId"));
        // The proof build keeps the F8 window beside the page (Q1).
        Assert.NotNull(Core.GetType("LivingLegends.OptionsWindow"));
    }

    [Fact]
    public void JoinedPlayerSeesSettingsReadOnly()
    {
        var access = TypeNamed("LivingLegends.OptionsAccess");
        var note = Method(access, "ReadOnlyNote", typeof(bool));
        Assert.Null(note.Invoke(null, [true])); // the host changes them
        var joined = Assert.IsType<string>(note.Invoke(null, [false]));
        Assert.Contains("host", joined, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void JoiningOpensWelcomeAndWritesNothing()
    {
        var countersType = TypeNamed("LivingLegends.Api.PlayerCounters");
        var counters = Make(countersType);
        var book = MakeWith(TypeNamed("LivingLegends.Api.WelcomeBook"), counters);

        Assert.Equal(true, Call(book, "OnJoin", "character:2"));
        Assert.Empty((IEnumerable<string>)Member(counters, "Ids")!); // joining wrote no value
        Call(book, "MarkSeen", "character:2");
        Assert.Equal(false, Call(book, "OnJoin", "character:2"));
        Assert.Equal(true, Call(book, "OnJoin", "character:3")); // seen is per player

        // Nothing written on join, so nothing to declare (Q7).
        var manifest = Path.Combine(ModFolder(), "core", "kiln.mod.json");
        if (File.Exists(manifest)) Assert.DoesNotContain("joinEffects", File.ReadAllText(manifest));
    }

    [Fact]
    public void WelcomeSeenMarkIsSentToItsPlayer()
    {
        var counters = Make(TypeNamed("LivingLegends.Api.PlayerCounters"));
        var options = Call(counters, "OptionsFor", "welcome.seen");
        if (options is null) Missing("PlayerCounters.OptionsFor(\"welcome.seen\") returning the value's ModValueOptions");
        var sync = Member(options, "Sync")?.ToString();
        Assert.Contains(sync, new[] { "OwnerMod", "Readers" }); // None would keep a joined game from reading its seen mark
    }

    [Fact]
    public void JoinedPlayersGetNoNotice()
    {
        var core = Path.Combine(ModFolder(), "core");
        var notice = Directory.GetFiles(core, "*.cs", SearchOption.TopDirectoryOnly)
            .Where(f => File.ReadAllText(f).Contains("to stop this notice", StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileName).ToList();
        Assert.Empty(notice); // files that still send the joined player's "legends welcome done" notice
    }

    [Fact]
    public void WelcomeTestCommandsExist()
    {
        Assert.NotNull(CommandNamed("legends welcome now")); // rc.1's command: proves the lookup itself works
        var missing = new[] { "legends welcome show", "legends welcome check", "legends page" }
            .Where(c => CommandNamed(c) is null).ToList();
        Assert.Empty(missing);
        foreach (var admin in new[] { "legends welcome show", "legends welcome check" })
            Assert.Equal("Admin", PermissionOf(CommandNamed(admin)!));
    }

    [Fact]
    public void FormatDocNamesNoAddOnFields()
    {
        var doc = ReadModFile("docs", "legends-format.md");
        var gone = new[] { "\"job\":", "\"role\":", "\"sidekick\":", "\"vanguard\":", "### Sidekicks" }
            .Where(k => doc.Contains(k, StringComparison.Ordinal)).ToList();
        Assert.Empty(gone); // add-on fields core no longer reads
        Assert.Contains("still load", doc, StringComparison.OrdinalIgnoreCase);
        foreach (var addOn in new[] { "Labor", "Liegemen", "Lookout" }) Assert.Contains(addOn, doc);
    }
}

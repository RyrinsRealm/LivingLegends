using LivingLegends.Api;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;

namespace LivingLegends.Tests;

// Core 1.3.0 mod links: is another Living mod here, and the yes/no and word values it shares
// (spec: .modkit/specs/core-1.3-parts/SPEC.md rules 18 to 22 and 38).
public class Core130LinksTests
{
    static Type ValueType => ApiType("SharedValue");

    sealed class World
    {
        public readonly HashSet<string> Loaded = [Proof, "living-old"];
        public readonly HashSet<string> KeptOff = ["living-old"];
        public bool RunsWorld = true;
        public readonly List<string> Log = [];
    }

    static object Links(World world)
    {
        var links = New(ApiType("ModLinks"), [typeof(Func<string, bool>), typeof(Func<string, bool>), typeof(Func<bool>)],
            (Func<string, bool>)world.Loaded.Contains, (Func<string, bool>)world.KeptOff.Contains, (Func<bool>)(() => world.RunsWorld));
        SetMember(links, "Log", (Action<string>)world.Log.Add);
        return links;
    }

    static object YesNo(string name, Func<bool> read) => InvokeStatic(ValueType, "YesNo", [typeof(string), typeof(Func<bool>)], name, read)!;
    static object YesNo(string name, Func<string, bool> read) => InvokeStatic(ValueType, "YesNo", [typeof(string), typeof(Func<string, bool>)], name, read)!;

    static object Word(string name, string[] words, Func<string> read) =>
        InvokeStatic(ValueType, "Word", [typeof(string), typeof(IReadOnlyList<string>), typeof(Func<string>)], name, words, read)!;

    static object Word(string name, string[] words, Func<string, string> read) =>
        InvokeStatic(ValueType, "Word", [typeof(string), typeof(IReadOnlyList<string>), typeof(Func<string, string>)], name, words, read)!;

    static (bool Ok, string Message) Share(object links, string modId, params object[] values)
    {
        var listType = typeof(IReadOnlyList<>).MakeGenericType(ValueType);
        return Answer(Invoke(links, "Share", [typeof(string), listType], modId, ListOf(ValueType, values)));
    }

    static string? Read(object links, string modId, string name, string? player = null) =>
        (string?)Invoke(links, "Read", [typeof(string), typeof(string), typeof(string)], modId, name, player);

    static bool? ReadYesNo(object links, string modId, string name, string? player = null) =>
        (bool?)Invoke(links, "ReadYesNo", [typeof(string), typeof(string), typeof(string)], modId, name, player);

    static readonly string[] Weather = ["dry", "wet", "stormy"];

    [Fact]
    public void IsHereMeansLoadedAndLetIn()
    {
        var links = Links(new World());
        bool IsHere(string mod) => (bool)Invoke(links, "IsHere", [typeof(string)], mod)!;
        string Here(string mod) => (string)Invoke(links, "Here", [typeof(string)], mod)!;

        Assert.True(IsHere(Proof)); // all its switches off still counts
        Assert.False(IsHere("living-old"));
        Assert.False(IsHere("living-lanterns"));
        Assert.Equal($"links: {Proof} is here", Here(Proof));
        Assert.Equal("links: living-old is not here: core kept it off (it needs a newer contract)", Here("living-old"));
        Assert.Equal("links: living-lanterns is not here: Kiln hasn't loaded it", Here("living-lanterns"));
    }

    [Fact]
    public void ShareChecksNamesAndWords()
    {
        var links = Links(new World());
        var lit = YesNo("proof-lit", key => key == "p1");
        var weather = Word("proof-weather", Weather, () => "dry");
        Assert.Equal((true, $"links: {Proof} shares proof-lit, proof-weather"), Share(links, Proof, lit, weather));
        Assert.Equal(("proof-lit", "yes-no", "player", 0),
            ((string)Member(lit, "Name")!, (string)Member(lit, "Kind")!, (string)Member(lit, "For")!, ((IReadOnlyList<string>)Member(lit, "Words")!).Count));
        Assert.Equal(("word", "world"), ((string)Member(weather, "Kind")!, (string)Member(weather, "For")!));
        // Arrays inside a tuple compare by reference, so the words get their own check.
        Assert.Equal(Weather, (IReadOnlyList<string>)Member(weather, "Words")!);

        var bad = new (object Value, string Named)[]
        {
            (YesNo("Proof Lit", () => true), "Proof Lit"),
            (YesNo("", () => true), "''"),
            (Word("proof-one", ["dry"], () => "dry"), "proof-one"),
            (Word("proof-same", ["dry", "dry"], () => "dry"), "proof-same"),
            (Word("proof-case", ["dry", "Wet"], () => "dry"), "proof-case"),
            (Word("proof-many", Enumerable.Range(0, 17).Select(i => $"w{i}").ToArray(), () => "w0"), "proof-many"),
            (YesNo("proof-lit", () => true), "proof-lit"), // shared before
        };
        foreach (var (value, named) in bad)
        {
            var (ok, message) = Share(links, Proof, YesNo("proof-good", () => true), value);
            Assert.False(ok, message);
            Assert.StartsWith($"links: {Proof} refused: ", message);
            if (named != "''") Assert.Contains(named, message);
            Assert.Null(Read(links, Proof, "proof-good")); // the call shared nothing
        }
        var twice = Share(links, Proof, YesNo("proof-twice", () => true), YesNo("proof-twice", () => false));
        Assert.False(twice.Ok, twice.Message);
        Assert.Contains("proof-twice", twice.Message);
        Assert.True(Share(links, Proof, Word("proof-sixteen", Enumerable.Range(0, 16).Select(i => $"w{i}").ToArray(), () => "w3")).Ok);
    }

    [Fact]
    public void ReadAnswersLiveOrNotThere()
    {
        var world = new World();
        var links = Links(world);
        var lit = false;
        var moods = new Dictionary<string, string> { ["p1"] = "wet" };
        Share(links, Proof,
            YesNo("proof-lit", () => lit),
            Word("proof-mood", Weather, key => moods.GetValueOrDefault(key, "dry")),
            YesNo("proof-bad", () => throw new InvalidOperationException("boom")),
            Word("proof-odd", Weather, () => "snowy"));

        Assert.Equal("no", Read(links, Proof, "proof-lit"));
        lit = true;
        Assert.Equal("yes", Read(links, Proof, "proof-lit")); // live, each time
        Assert.Equal("yes", Read(links, Proof, "proof-lit", "p1")); // a world value ignores the key
        Assert.Equal("wet", Read(links, Proof, "proof-mood", "p1"));
        Assert.Equal("dry", Read(links, Proof, "proof-mood", "p2"));
        Assert.Null(Read(links, Proof, "proof-mood")); // a player value needs a player
        Assert.Null(Read(links, Proof, "proof-none"));
        Assert.Null(Read(links, "living-lanterns", "proof-lit"));
        Assert.Null(Read(links, Proof, "proof-odd")); // not one of its words

        Assert.Null(Read(links, Proof, "proof-bad"));
        Assert.Null(Read(links, Proof, "proof-bad"));
        Assert.Equal($"links: {Proof}:proof-bad read failed: boom", Assert.Single(world.Log, l => l.Contains("proof-bad")));

        Assert.Equal(true, ReadYesNo(links, Proof, "proof-lit"));
        lit = false;
        Assert.Equal(false, ReadYesNo(links, Proof, "proof-lit"));
        Assert.Null(ReadYesNo(links, Proof, "proof-mood", "p1")); // a word, not yes or no

        world.KeptOff.Add(Proof);
        Assert.Null(Read(links, Proof, "proof-lit")); // not here any more
        world.KeptOff.Remove(Proof);
        world.RunsWorld = false;
        Assert.Null(Read(links, Proof, "proof-lit")); // a joined game reads nothing (Q7)
        Assert.Null(ReadYesNo(links, Proof, "proof-lit"));
    }

    [Fact]
    public void LinksListShowsEveryValue()
    {
        var links = Links(new World());
        Share(links, Proof, YesNo("proof-lit", key => key == "p1"), Word("proof-weather", Weather, () => "dry"));
        Share(links, "living-lanterns", YesNo("torch-lit", () => true)); // shared in OnLoad, but Kiln never loaded it

        string List(string? player) => (string)Invoke(links, "List", [typeof(string)], player)!;
        Assert.Equal(
            [
                "links: 3 values from 2 mods",
                $"{Proof}:proof-lit yes-no player = yes",
                $"{Proof}:proof-weather word (dry, wet, stormy) world = dry",
                "living-lanterns:torch-lit yes-no world = not there",
            ],
            Lines(List("p1")));
        Assert.Contains($"{Proof}:proof-lit yes-no player = not there", Lines(List(null)));
        Assert.Contains($"{Proof}:proof-lit yes-no player = no", Lines(List("p2")));
    }

    [Fact]
    public void LinksCommandsAreThere()
    {
        var list = CommandThere("legends links");
        Assert.NotEqual("Admin", PermissionOf(list));
        Assert.Contains("[player name]", DescriptionOf(list));
        var here = CommandThere("legends links here");
        Assert.NotEqual("Admin", PermissionOf(here));
        Assert.Contains("<mod id>", DescriptionOf(here));
        Assert.IsType(ApiType("ModLinks"), StaticValue(typeof(Legends), "Links"));
    }
}

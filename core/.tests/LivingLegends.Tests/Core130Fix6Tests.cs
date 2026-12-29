using System.Text.RegularExpressions;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShapeKit;

namespace LivingLegends.Tests;

// Core 1.3.0-test.8: a camp on steeper ground, after most tries on a hill in test.7 were refused.
public class Core130Fix6Tests
{
    static string OneLine(string text) => Regex.Replace(text, @"\s+", " ");

    [Fact]
    public void CornersMayBeAMetreOff()
    {
        var ray = MethodOf(TypeNamed("LivingLegends.RoomBox"), "Ray", typeof(double), typeof(double), typeof(double));
        object? Ray(double sampleGround) => ray.Invoke(null, [10.2, sampleGround, 13.0]);

        // 1 m exactly still counts, though 11.2 - 10.2 isn't quite 1 in doubles.
        foreach (var ground in new[] { 10.96, 11.2, 9.44, 9.2 }) Assert.NotNull(Ray(ground));
        foreach (var ground in new[] { 11.21, 9.19 }) Assert.Null(Ray(ground));
    }

    [Fact]
    public void DocsDescribeTheSixthFix()
    {
        var core = Regex.Match(VersionOfCore(), @"^1\.3\.0(?:-test\.(\d+))?$");
        Assert.InRange(!core.Success ? 0 : core.Groups[1].Success ? int.Parse(core.Groups[1].Value) : int.MaxValue, 8, int.MaxValue);

        var contract = OneLine(ReadModFile("integration", "CONTRACT.md"));
        Assert.Contains("more than 1 m above or below the piece's", contract);
        Assert.DoesNotContain("0.75 m", contract);

        var unreleased = OneLine(UnreleasedChangelog());
        Assert.Contains("up to 1 m between its pieces, and 1 m under one piece", unreleased);
        Assert.DoesNotContain("0.75 m", unreleased);

        // Players read this one on the mod's page too, which is written from the changelog.
        foreach (var text in new[] { unreleased, OneLine(ReadModFile("README.md")) })
        {
            Assert.Contains("Known issues", text);
            Assert.Contains("only give twigs", text);
        }
    }
}

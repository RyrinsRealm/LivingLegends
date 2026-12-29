using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;
using static LivingLegends.Tests.CoreShape;
using static LivingLegends.Tests.CoreShape140;
using static LivingLegends.Tests.CoreShape101;
using static LivingLegends.Tests.CoreShape102;
using static LivingLegends.Tests.CoreShape130;
using static LivingLegends.Tests.CoreShapeKit;
using static LivingLegends.Tests.Core130Fix2Tests;

namespace LivingLegends.Tests;

// Core 1.3.0 itself. The proof's fire is apart from its tent: a 7 m camp swung about its tent's front while it was
// placed on a slope.
public class Core130ReleaseTests
{
    static string OneLine(string text) => Regex.Replace(text, @"\s+", " ");

    [Fact]
    public void ProofCampIsTheTentAndBagOnly()
    {
        var pieces = Initializers(ProofCode(), "PieceSpec").Where(p => p.ContainsKey("Prop")).Select(p => (string)p["Prop"]);
        Assert.Equal(["proof-tent", "proof-bedroll"], pieces);

        var file = File.ReadAllBytes(Path.Combine(ProofFolder(), "models", "proof-pack.glb"));
        using var gltf = JsonDocument.Parse(file.AsMemory(20, BitConverter.ToInt32(file, 12)));
        var meshes = gltf.RootElement.GetProperty("meshes").EnumerateArray().Select(m => m.GetProperty("name").GetString()!);
        Assert.DoesNotContain(meshes, name => name.Contains("fire", StringComparison.Ordinal));
        // The game draws the cooked model's materials, so it was cooked again too.
        Assert.DoesNotContain("proof-pack-stone", ProofFile("blocks", "proof-pack.materials.json"));
    }

    [Fact]
    public void ProofCampfireIsAnOrdinaryFire()
    {
        var fire = SpecBlock(ProofCode(), "proof-campfire");
        Assert.DoesNotContain("PackPiece", fire);
        Assert.Contains("OutsideBase = true", fire);
        var proof = Regex.Match(ProofFile("LegendsItemsProof.csproj"), @"<Version>0\.2\.0-test\.(\d+)</Version>");
        Assert.InRange(proof.Success ? int.Parse(proof.Groups[1].Value) : 0, 17, int.MaxValue);
    }

    [Fact]
    public void PlayersReadWhatTheReleaseDoes()
    {
        CoreIsAtLeast("1.3.0");

        var notes = string.Join(" ", WhatsNewNotes.Lines);
        var readme = OneLine(ReadModFile("core", "package", "README.md"));
        var changelog = OneLine(UnreleasedChangelog());
        foreach (var text in new[] { notes, readme, changelog })
        {
            Assert.DoesNotContain("campfire in front", text);
            Assert.DoesNotContain("a bedroll and a campfire", text);
            Assert.DoesNotContain("tent, bedroll and campfire", text);
            // The camp goes at a restart, and its pack comes back.
            Assert.Contains("back in your bag the next time you join", text);
        }
        // Never true of a released core.
        Assert.DoesNotContain("only rock and walls are checked", notes);
        Assert.DoesNotContain("The pack couldn't be put in your bag.", readme);
        Assert.DoesNotContain("chat says", readme);
        Assert.DoesNotMatch(@"[Ii]n test\.\d", changelog);
        Assert.Contains("Make room in your bag to pack up this camp.", readme);
        Assert.Contains("only give twigs", readme);
    }
}

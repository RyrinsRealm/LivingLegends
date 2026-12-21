using System.Text.Json;
using System.Text.Json.Nodes;

namespace LivingLegends;

// Core's test switches, in test-switches.json in core's Kiln data folder (kiln/data/living-legends on each PC or
// server). No Kiln screen or launcher lists that folder, so players never see them. Reading and writing never throw:
// a missing or broken file reads every switch off.
internal sealed class TestSwitches
{
    const string FileName = "test-switches.json";
    static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    readonly string directory;

    TestSwitches(string directory) => this.directory = directory;

    // Registers the stand-in mod items-test at the next start of this game or server.
    public bool TestItems { get; set; }

    // Why the last Save failed, or null after one that worked.
    public string? LastWriteError { get; private set; }

    string FilePath => Path.Combine(directory, FileName);

    public static TestSwitches Load(string directory)
    {
        var switches = new TestSwitches(directory);
        try
        {
            if (JsonNode.Parse(File.ReadAllText(switches.FilePath))?["testItems"] is JsonValue on && on.TryGetValue(out bool testItems))
                switches.TestItems = testItems;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
                                       or ArgumentException or NotSupportedException)
        {
            // No file, or one that can't be read: off.
        }
        return switches;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(FilePath, new JsonObject { ["testItems"] = TestItems }.ToJsonString(Indented));
            LastWriteError = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            LastWriteError = $"cannot write {FilePath}: {ex.Message}";
        }
    }
}

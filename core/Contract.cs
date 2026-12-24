using System.Text.RegularExpressions;

namespace LivingLegends.Api;

// Answers a Living mod that asks whether this core keeps the contract it was built for. A contract is "<major>.<minor>":
// a mod built for 1.0 works on a core with 1.0 or 1.3, never on 2.0. A mod told no keeps one notice for the host,
// however often it asks.
public sealed partial class ContractCheck
{
    [GeneratedRegex(@"^(\d{1,4})\.(\d{1,4})$")]
    private static partial Regex Shape();

    readonly string coreContract;
    readonly (int Major, int Minor) core;
    readonly List<(string ModId, string Text)> notices = [];
    readonly Lock gate = new();

    public ContractCheck(string coreContract)
    {
        if (Parse(coreContract) is not { } parsed) throw new ArgumentException($"'{coreContract}' is not <major>.<minor>", nameof(coreContract));
        this.coreContract = coreContract;
        core = parsed;
    }

    public static (int Major, int Minor)? Parse(string? contract)
    {
        if (contract is null || Shape().Match(contract) is not { Success: true } m) return null;
        return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
    }

    // What the host is told about a mod this core turns away.
    public string NoticeFor(string needs, string modId) =>
        $"{modId} needs Living Legends contract {needs}; this core has {coreContract}, so it stays off.";

    public bool Supports(string needs, string modId)
    {
        if (Parse(needs) is { } asked && asked.Major == core.Major && asked.Minor <= core.Minor) return true;
        lock (gate)
        {
            if (notices.All(n => n.ModId != modId)) notices.Add((modId, NoticeFor(needs, modId)));
        }
        return false;
    }

    // Whether this core has told the mod no: it stays off, whatever Kiln loaded.
    public bool Refused(string modId)
    {
        lock (gate) return notices.Any(n => n.ModId == modId);
    }

    // One per mod, from the first time it was refused, in that order.
    public IReadOnlyList<string> Notices
    {
        get
        {
            lock (gate) return notices.Select(n => n.Text).ToList();
        }
    }
}

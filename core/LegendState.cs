namespace LivingLegends;

// What Living Legends remembers about one world (WorldData "legends"): the player's side in the feud, story flags
// set by quests and commands, and who is a Sidekick or Vanguard.
public sealed class LegendState
{
    // "none", "light" or "shadow". Picked by the first feud quest a player accepts; one per world.
    public string Side { get; set; } = "none";
    public HashSet<string> Flags { get; set; } = new();
    // The villager key following the player as a Sidekick (one at a time), or "".
    public string Sidekick { get; set; } = "";
    // Base name or altar id -> villager key guarding it as a Vanguard.
    public Dictionary<string, string> Vanguards { get; set; } = new();
}

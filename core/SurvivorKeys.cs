namespace LivingLegends.Api;

// The game's survivors by the villager keys chapters use ("carpenter01"), read-only: every answer is a copy, so nothing
// a mod does with it changes the table. The base copies of a crafter ("_8k_versionN", one per base) share a key.
public sealed class SurvivorKeys
{
    internal SurvivorKeys() { }

    // Every key, in order.
    public IReadOnlyList<string> All { get; } = VillagerKeys.Names.Keys.Order(StringComparer.Ordinal).ToList().AsReadOnly();

    // Null for an NpcId that is none of the survivors.
    public string? KeyOf(uint npcId) => VillagerKeys.KeyOf(npcId);

    // "Cade Hawthorn"; null for an unknown key.
    public string? NameOf(string key) => VillagerKeys.Names.GetValueOrDefault(key);

    // The NpcIds that key covers, one per copy of the villager; empty for an unknown key.
    public IReadOnlyList<uint> NpcIdsOf(string key) =>
        VillagerKeys.ByNpcId.Where(n => n.Value == key).Select(n => n.Key).ToList().AsReadOnly();
}

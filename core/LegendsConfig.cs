using Kiln;

namespace LivingLegends;

// One switch per system. Kept in the mod's settings file, so it holds for every world on this PC.
public sealed class LegendsConfig
{
    [Comment("Villagers greet you, chat now and then, and say goodbye with lines from the chapters.")]
    public bool Lines { get; set; } = true;

    [Comment("When a station of his trade starts working near you, a villager with that job walks over and works at it.")]
    public bool Jobs { get; set; } = true;

    [Comment("Unlocked villagers offer \"Come with me\" in their talk menu. Off: no new Sidekick; one already out can still be sent home.")]
    public bool Sidekicks { get; set; } = true;

    [Comment("Unlocked villagers offer \"Guard this base\" in their talk menu. Off: no new Vanguard; one on guard can still be stood down.")]
    public bool Vanguards { get; set; } = true;
}

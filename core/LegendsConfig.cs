using Kiln;

namespace LivingLegends;

// One switch per system the core runs. Kept in the mod's settings file, so it holds for every world on this PC.
// Sidekicks and Vanguards get theirs when they exist.
public sealed class LegendsConfig
{
    [Comment("Villagers greet you, chat now and then, and say goodbye with lines from the chapters.")]
    public bool Lines { get; set; } = true;

    [Comment("A villager with a job walks over to a station of his trade when you use it.")]
    public bool Jobs { get; set; } = true;

    [Comment("A villager who follows you gets his bed back when he stops following.")]
    public bool FollowerBeds { get; set; } = true;
}

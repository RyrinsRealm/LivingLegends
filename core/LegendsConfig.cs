using Kiln;

namespace LivingLegends;

// One switch per system. Kept in the mod's settings file, so it holds for every world on this PC.
public sealed class LegendsConfig
{
    [Comment("Villagers greet you, chat now and then, and say goodbye with lines from the chapters.")]
    public bool Lines { get; set; } = true;
}

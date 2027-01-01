using Kiln;

namespace LivingLegends.Api;

// The core's public face for add-ons and chapters that have C#. Server side, tick thread, unless a member says
// otherwise. Add-ons call into core; core never calls an add-on's types.
public static class Legends
{
    internal static LivingLegendsMod? Core;

    // The welcome's and What's new's seen marks, and the story flags core 1.3.0 kept, read once more for each player's
    // copy into their story (StoryFlags.CopyOnce).
    internal static readonly PlayerCounters Counters = new();

    // The integration contract this core keeps (integration\CONTRACT.md). A Living mod asks Supports first in its OnLoad
    // and registers nothing when the answer is no. 1.1 adds the choice, number and text-list settings to 1.0; 1.2 adds
    // each mod's own intensity (Setting.Intensity, IntensityOf, IntensityChanged); 1.3 adds the item pipeline (Items);
    // 1.4 adds beds and props of a mod's own (PropSpec, ComfortSpec, SpotSpec, BlockRecipeSpec, BedSpec's new fields);
    // 1.5 adds an item's own model (ItemSpec.Model), a model at the hip (Hip), a prop's solid boxes (PropSpec.Colliders),
    // mod links (Links) and camp packs (PackSpec, Packs). 1.6 adds story flags in the world's save and a side per player
    // (SideOf, SetSide), lines per player, speech priority (Say with a priority), setting groups (Setting.In), the
    // survivor keys (Villagers) and readable setting names (Setting.Shown). Mods built for 1.0 to 1.5 run unchanged.
    public const string Contract = "1.6";

    internal static readonly ContractCheck Contracts = new(Contract);

    // Capabilities beyond the contract, by name: "items" is the item pipeline, "props" its beds and props, the 1.5 parts
    // "item-models", "hip-models", "colliders", "links" and "packs", and the 1.6 parts "story", "player-lines",
    // "speech-priority", "setting-groups", "villager-keys" and "setting-labels".
    public static bool Has(string capability) =>
        capability is "items" or "props" or "item-models" or "hip-models" or "colliders" or "links" or "packs"
            or "story" or "player-lines" or "speech-priority" or "setting-groups" or "villager-keys"
            or "setting-labels";

    public static bool Supports(string contract) => Contracts.Supports(contract, "A Living mod");

    // As Supports(contract), with the mod's id in the host's notice when the answer is no.
    public static bool Supports(string contract, string modId) => Contracts.Supports(contract, modId);

    // Whether the core is running in this world.
    public static bool Ready => Core is { Ready: true };

    // The shared intensity step: Gentle, Normal or Harsh, Normal until the player picks one. Off only while no core runs.
    public static Intensity Intensity => Core?.Intensity ?? Intensity.Off;

    // The step a mod runs on: its own, or the shared one when it is set to Linked or has no intensity of its own. Off
    // only while no core runs.
    public static Intensity IntensityOf(string modId) => Core?.Links.StepOf(modId) ?? Intensity.Off;

    // Raised on the tick thread with the new shared step each time it changes, so a linked mod can reset its numbers at
    // once. A mod on its own step can ignore it.
    public static event Action<Intensity>? IntensityChanged;

    // Each mod hears it even when one before it throws; the one that threw is named in core's log.
    internal static void TellIntensityChanged(Intensity step, Action<string> warn)
    {
        if (IntensityChanged is not { } changed) return;
        foreach (var listener in changed.GetInvocationList().Cast<Action<Intensity>>())
        {
            try { listener(step); }
            catch (Exception ex) { warn($"intensity: a mod's IntensityChanged threw ({listener.Method.DeclaringType?.Assembly.GetName().Name}): {ex.Message}"); }
        }
    }

    // Add-ons register their Options page here, in their OnLoad.
    public static SettingsRegistry Settings { get; } = new();

    // Add-ons register their welcome steps here, in their OnLoad.
    public static Walkthrough Walkthrough { get; } = new();

    // Add-ons register their items, recipes and beds here, in their OnLoad, after Supports("1.3", Id) and Has("items"),
    // and their props and the 1.4 bed fields after Supports("1.4", Id) and Has("props"). Core sends items and recipes
    // to Kiln as its own, under each mod's fixed GUIDs.
    public static ItemPipeline Items { get; } = new();

    // Core's place at a player's hip, living-legends:hip: one body part of a Living mod's own data files at a time, while
    // the mod says so (contract 1.5, Has("hip-models")). Tick thread.
    public static HipModels Hip { get; } = new(
        (player, part) => Core is null ? (false, "Living Legends isn't running") : LivingLegendsMod.SetHip(player, part),
        player => Core is null ? (false, "Living Legends isn't running") : LivingLegendsMod.ClearHip(player),
        player => Core is null ? null : LivingLegendsMod.HipWorn(player));

    // Whether another Living mod is here, and the yes/no and word values each mod shares (contract 1.5, Has("links")).
    // A mod shares in its OnLoad; a value is read live on the tick thread, and only where the world runs.
    public static ModLinks Links { get; } = new(
        modId => Core?.IsLoaded(modId) ?? false,
        Contracts.Refused,
        () => Core?.Started ?? false);

    // The camps a mod's pack (PackSpec) unpacked in this world (contract 1.5, Has("packs")). Tick thread.
    public static CampPacks Packs { get; } = new(Items, [],
        (modId, piece, pack, x, y, z, facing) => Core?.PlacePiece(modId, piece, pack, x, y, z, facing) ?? false,
        (modId, prop, x, y, z) => Core?.RemovePropAt(modId, prop, x, y, z) ?? false,
        (playerKey, modId, pack) => Core?.GivePack(playerKey, modId, pack) ?? false);

    // Each player's story, in the world's save while its data is open.
    public static StoryFlags Flags { get; } = new(() => Core is { Ready: true } core ? core.State : null);
    public static WelcomeBook Welcome { get; } = new(Counters);
    internal static WhatsNewBook WhatsNew { get; } = new(Counters);

    // The survivors by villager key (contract 1.6, Has("villager-keys")). Any thread.
    public static SurvivorKeys Villagers { get; } = new();

    // The key core keeps per-player values under: the player's character on this world, stable across sessions.
    public static string PlayerKey(EntityId player) => CharacterData.KeyOf(player).Text;

    // The add-ons' one way to change a story flag, for a player in the game or away. False while no world's data is open.
    // A bad flag name throws (StoryFlags.IsValidName).
    public static bool SetFlag(string playerKey, string flag, long value)
    {
        if (!StoryFlags.IsValidName(flag)) throw new ArgumentException($"'{flag}' is not a flag name", nameof(flag));
        if (Core is not { Ready: true } core) return false;
        var before = Flags.Get(playerKey, flag);
        var (ok, why) = Flags.Set(playerKey, flag, value);
        if (!ok) core.ModLog.Warn($"story flag {flag} for {playerKey} not set: {why}");
        // A mod may set the same value often; only a real change is worth picking every villager's lines again.
        else if (value != before) core.StoryChanged();
        return ok;
    }

    // A player's own side (contract 1.6): "none", "light" or "shadow". "none" until their first join on core 1.4.0.
    public static string SideOf(string playerKey) => Flags.SideOf(playerKey);

    // False while no world's data is open, or for a side that isn't none, light or shadow (the reason goes to core's log).
    public static bool SetSide(string playerKey, string side)
    {
        if (Core is not { Ready: true } core) return false;
        var before = Flags.SideOf(playerKey);
        var (ok, why) = Flags.SetSide(playerKey, side);
        if (!ok) core.ModLog.Warn($"story: side for {playerKey} not set: {why}");
        else if (side != before) core.StoryChanged();
        return ok;
    }

    // The world's side from before each player had their own (contract 1.0). Only `legends side world` changes it now;
    // a player's own side is SideOf.
    public static string Side => Core?.State.Side ?? "none";

    // World-level flags, only for events that change the shared land. A player's own story goes in Flags.
    public static bool HasFlag(string flag) => Core?.State.Flags.Contains(flag) ?? false;
    public static void SetFlag(string flag, bool on = true)
    {
        if (Core is not { Ready: true }) return;
        if (on) Core.State.Flags.Add(flag); else Core.State.Flags.Remove(flag);
    }

    // A line's priority when a mod gives none: the same as core's own greetings and chatter.
    public const int DefaultSpeechPriority = 5;

    // One line over a villager's head, by villager key ("carpenter01"), at priority 5. False if that villager isn't near
    // a player.
    public static bool Say(string villagerKey, string line) => Say(villagerKey, line, DefaultSpeechPriority);

    // As Say(villagerKey, line), at a priority from 1 to 10 (contract 1.6): false while a line of a higher priority from
    // core shows over that villager. Never throws; why it said nothing goes to core's log.
    public static bool Say(string villagerKey, string line, int priority) => SayWithReason(villagerKey, line, priority, null).Said;

    // As Say(villagerKey, line, priority), only when the condition holds (docs/legends-format.md): a world flag, or a
    // player's side or story flag, which must then hold for every player within 40 m of that villager.
    public static bool Say(string villagerKey, string line, int priority, string when) => SayWithReason(villagerKey, line, priority, when).Said;

    internal static (bool Said, string Why) SayWithReason(string villagerKey, string line, int priority, string? when) =>
        Core?.SayAs(villagerKey, line, priority, when) ?? (false, "Living Legends isn't running");
}

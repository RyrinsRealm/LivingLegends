# {DisplayName}: joining Living Legends

## OnLoad

Built from core's own registration (`core\LivingLegendsMod.cs`). Ask first; register nothing on a no.

```csharp
using Kiln;
using LivingLegends.Api;

public sealed class LivingMod : Mod
{
    public const string Id = "{ModuleId}";

    ModConfig<LivingModSettings> config = null!;
    WorldConfig<LivingModWorldSettings> world = null!;

    public override void OnLoad()
    {
        // Core tells the host why when this is false; the mod stays off.
        if (!Legends.Supports("1.4", Id)) return;

        config = Config.Register<LivingModSettings>();
        world = Config.RegisterWorld<LivingModWorldSettings>();
        // The settings in legends.module.json's settings, in page order. The Living Legends page, the welcome and
        // `legends set {ModuleId}:<name> <value>` change them; core checks each value, then calls write on the tick thread.
        Legends.Settings.Register(Id, "{DisplayName}",
        [
            // The mod's own intensity, first on its block: Linked follows the shared step.
            Setting.Intensity(() => world.Value.Intensity, choice =>
            {
                world.Value.Intensity = choice;
                world.Save();
                ApplyIntensity();
            }),
            Setting.Switch("enabled", () => config.Value.Enabled, on =>
            {
                config.Value.Enabled = on;
                config.Save();
            }),
            Setting.Choice("pace", ["slow", "steady", "quick"], () => config.Value.Pace, pace =>
            {
                config.Value.Pace = pace;
                config.Save();
            }),
        ]);
        // One call per step in legends.module.json's welcomeSteps; the fourth argument is its comesAfter, the last the
        // settings the welcome shows under the step (leave it off for none).
        Legends.Walkthrough.Add(Id, "intro", "What {DisplayName} adds, and which switch turns it on.", {ComesAfter},
            ["enabled", "pace"]);
        // Items and recipes go through core, which registers them with Kiln under these GUIDs. Make your own GUIDs and
        // never change a released one: saved stacks find their item by it. Taking the mod out keeps only bag stacks
        // (as [Missing: ...]); on a self-hosted world its stacks in chests and its placed blocks are lost for good.
        if (Legends.Has("items"))
        {
            Legends.Items.Register(Id, new ItemSpec
            {
                Guid = Guid.Parse("<a new GUID>"),
                Name = "LivingMod_Bundle",
                LooksLike = "Material_T1_Twigs",
                DisplayName = "Bundle",
                Description = "What it is for, in a line.",
                Icon = null,
            });
            // Listed while the enabled switch is on.
            Legends.Items.Register(Id, new RecipeSpec
            {
                Guid = Guid.Parse("<another new GUID>"),
                Name = "LivingMod_Bundle_Recipe",
                Station = "hand",
                Inputs = [("Material_T1_Twigs", 2)],
                Outputs = [("LivingMod_Bundle", 1)],
                Switch = "enabled",
            });
        }
        // Props and the 1.4 bed fields. No GUID: Kiln makes the id from the mod and the name, so never change a
        // released name. The recipe is listed whenever the mod is installed; a switch can't hold it back.
        if (Legends.Has("props"))
        {
            Legends.Items.Register(Id, new PropSpec
            {
                Name = "living-mod-tent",
                LooksLike = "Prop_Decoration_Ancients_Banner_Standing_01",
                DisplayName = "Tent",
                Description = "What it is for, in a line.",
                Comfort = new ComfortSpec { Category = "carpet", Amount = 2 },
                Recipe = new BlockRecipeSpec { Station = "hand", Inputs = [("Material_T1_Twigs", 2)] },
                // The game drops anything placed outside a base at the next restart; keeping it is this mod's job.
                OutsideBase = null,
            });
        }
        // A linked mod follows the shared step the moment it changes.
        Legends.IntensityChanged += _ => ApplyIntensity();
        ApplyIntensity();
    }

    // How much the mod pushes, from its step: Legends.IntensityOf gives its own, or the shared one while linked.
    double strength = 1;

    void ApplyIntensity() => strength = Legends.IntensityOf(Id) switch
    {
        Intensity.Gentle => 0.5,
        Intensity.Harsh => 2,
        _ => 1,
    };
}

public sealed class LivingModWorldSettings
{
    [Synced]
    [Comment("Linked, Gentle, Normal or Harsh. Linked follows the shared intensity on the Living Legends page.")]
    public IntensityChoice Intensity { get; set; } = IntensityChoice.Normal;
}

public sealed class LivingModSettings
{
    [Synced]
    [Comment("Off until the player turns it on.")]
    public bool Enabled { get; set; }

    [Synced]
    [Comment("slow, steady or quick.")]
    public string Pace { get; set; } = "steady";
}
```

## A mod that uses contract 1.6

Ask for 1.6 instead, depend on `>=1.4.0` and put `"contract": "1.6"` in `legends.module.json`. Then the mod can keep a
player's own story, speak at a priority and group its settings:

```csharp
if (!Legends.Supports("1.6", Id) || !Legends.Has("story")) return;

// A player's own side and story flags, in the world's save; a flag can be set for a player who is away.
var key = Legends.PlayerKey(player);
if (Legends.SideOf(key) == "none") Legends.SetSide(key, "light");
Legends.SetFlag(key, "living-mod.met-cade", 1);

// A line at priority 8, only when every player near Cade has met him.
Legends.Say("carpenter01", "Good to see you again.", 8, "story:living-mod.met-cade");

// Settings under a heading on the page; legends.module.json lists it under settings.groups.
Setting.Number("beef-days", 1, 30, 1, () => config.Value.BeefDays, d => { config.Value.BeefDays = d; config.Save(); }).In("Meat");

// The name players read on the page (Legends.Has("setting-labels")); the key stays "beef-days" for legends set and
// saves. legends.module.json may list it under settings.labels.
Setting.Number("beef-days", 1, 30, 1, () => config.Value.BeefDays, d => { config.Value.BeefDays = d; config.Save(); })
    .In("Meat").Shown("Beef: days kept");
```

## Project file

```xml
<KilnModId>{ModuleId}</KilnModId>
...
<ItemGroup>
  <KilnDependency Include="living-legends" Version=">=1.2.0" />
</ItemGroup>
```

## legends.module.json

Beside the project file, never in the zip.

```json
{
  "moduleId": "{ModuleId}",
  "displayName": "{DisplayName}",
  "version": "1.0.0",
  "contract": "1.4",
  "comesAfter": {ComesAfter},
  "welcomeSteps": [
    { "id": "intro", "text": "What {DisplayName} adds, and which switch turns it on.", "settings": ["enabled", "pace"] }
  ],
  "settings": {
    "title": "{DisplayName}",
    "intensity": true,
    "switches": ["enabled"],
    "choices": [{ "name": "pace", "states": ["slow", "steady", "quick"] }]
  },
  "provides": {
    "items": ["LivingMod_Bundle"],
    "props": ["living-mod-tent"]
  }
}
```

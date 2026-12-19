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

    public override void OnLoad()
    {
        // Core tells the host why when this is false; the mod stays off.
        if (!Legends.Supports("1.1", Id)) return;

        config = Config.Register<LivingModSettings>();
        // The settings in legends.module.json's settings, in page order. The Living Legends page, the welcome and
        // `legends set {ModuleId}:<name> <value>` change them; core checks each value, then calls write on the tick thread.
        Legends.Settings.Register(Id, "{DisplayName}",
        [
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
    }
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

## Project file

```xml
<KilnModId>{ModuleId}</KilnModId>
...
<ItemGroup>
  <KilnDependency Include="living-legends" Version=">=1.0.3" />
</ItemGroup>
```

## legends.module.json

Beside the project file, never in the zip.

```json
{
  "moduleId": "{ModuleId}",
  "displayName": "{DisplayName}",
  "version": "1.0.0",
  "contract": "1.1",
  "comesAfter": {ComesAfter},
  "welcomeSteps": [
    { "id": "intro", "text": "What {DisplayName} adds, and which switch turns it on.", "settings": ["enabled", "pace"] }
  ],
  "settings": {
    "title": "{DisplayName}",
    "switches": ["enabled"],
    "choices": [{ "name": "pace", "states": ["slow", "steady", "quick"] }]
  }
}
```

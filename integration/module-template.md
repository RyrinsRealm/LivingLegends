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
        if (!Legends.Supports("1.0", Id)) return;

        config = Config.Register<LivingModSettings>();
        // One call per step in legends.module.json's welcomeSteps; the last argument is its comesAfter.
        Legends.Walkthrough.Add(Id, "intro", "What {DisplayName} adds, and which switch turns it on.", {ComesAfter});
        // The switches in legends.module.json's settings. With read and write, the Living Legends page and
        // `legends switch {ModuleId}:<switch>` can flip them; core calls both on the tick thread.
        Legends.Settings.Register(Id, "{DisplayName}", ["enabled"],
            name => name == "enabled" && config.Value.Enabled,
            (name, on) =>
            {
                if (name != "enabled") return;
                config.Value.Enabled = on;
                config.Save();
            });
    }
}

public sealed class LivingModSettings
{
    [Synced]
    [Comment("Off until the player turns it on.")]
    public bool Enabled { get; set; }
}
```

## Project file

```xml
<KilnModId>{ModuleId}</KilnModId>
...
<ItemGroup>
  <KilnDependency Include="living-legends" Version=">=1.0.2" />
</ItemGroup>
```

## legends.module.json

Beside the project file, never in the zip.

```json
{
  "moduleId": "{ModuleId}",
  "displayName": "{DisplayName}",
  "version": "1.0.0",
  "contract": "1.0",
  "comesAfter": {ComesAfter},
  "welcomeSteps": [
    { "id": "intro", "text": "What {DisplayName} adds, and which switch turns it on." }
  ],
  "settings": {
    "title": "{DisplayName}",
    "switches": ["enabled"]
  }
}
```

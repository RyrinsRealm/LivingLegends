# Living Legends 1.1.0

The core mod for the Living series of Enshrouded mods. Every Living mod (Living Larder, Living Lethargy and the
rest) needs it. On its own it adds no villagers, items or jobs. It holds the settings every Living mod shares, and
the Living mods add their items and recipes through it.

Everything starts off, on new worlds and old ones. Nothing changes in your world until you turn it on.

## What it does

- One Living Legends page in Kiln's menu (F8, or Living Legends in the pause menu). It shows settings only for the
  Living mods you have installed: tick boxes, dropdowns, number buttons and text boxes.
- A shared Intensity (Gentle, Normal or Harsh) for each world, and each Living mod's own Intensity beside it on the
  page: Linked follows the shared one, or pick the mod's own step. Link every mod links them all.
- The items and recipes the Living mods add. The page shows how many ("Items: 3 from 2 mods"), and an item stays
  registered whenever its mod is installed, so your stacks are kept.
- A short welcome the first time you join a world, and What's new after core updates (off unless you turn it on).

## Requirements

- Enshrouded with the Kiln mod loader.
- Kiln on every player's game in co-op.

## Installation

1. Open the Kiln launcher.
2. Drag `living-legends-1.1.0.zip` into it.
3. Start the game.

Upgrading: drag the new zip in the same way. Your settings are kept.

## Uninstalling

Remove Living Legends in the Kiln launcher. Remove every Living mod that needs it first.

## Commands

- `legends set` lists every setting. `legends set <mod>:<name> <value>` sets one.
- `legends intensity` lists the shared intensity and each mod's. `legends intensity gentle|normal|harsh` sets the
  shared one, `legends intensity <mod> linked|gentle|normal|harsh` one mod, `legends intensity link-all` links them all.
- `legends switch <name> on|off`
- `legends page` opens the Living Legends page.
- `legends items` lists every item, recipe and bed the Living mods added, and whether it registered.

## License

MIT. See LICENSE.

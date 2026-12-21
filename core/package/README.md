# Living Legends 1.2.0

The core mod for the Living series of Enshrouded mods. Every Living mod (Living Larder, Living Lethargy and the
rest) needs it. On its own it adds no villagers, items or jobs. It holds the settings every Living mod shares, and
the Living mods add their items, recipes, beds and props through it.

Everything starts off, on new worlds and old ones. Nothing changes in your world until you turn it on.

## What it does

- One Living Legends page in Kiln's menu (F8, or Living Legends in the pause menu). It shows settings only for the
  Living mods you have installed: tick boxes, dropdowns, number buttons and text boxes.
- A shared Intensity (Gentle, Normal or Harsh) for each world, and each Living mod's own Intensity beside it on the
  page: Linked follows the shared one, or pick the mod's own step. Link every mod links them all.
- The items and recipes the Living mods add. The page shows how many ("Items: 3 from 2 mods"), and an item stays
  registered whenever its mod is installed, so your stacks are kept.
- The beds and props the Living mods add, like a bedroll, a tent or a campfire, each with its own comfort and warmth,
  recipe and look. Their recipes are listed whenever the mod is installed, even while its switch is off.
- A short welcome the first time you join a world, and What's new after core updates (off unless you turn it on).

## Beds and props: what you can lose

- Anything placed outside a base is gone the next time the world starts. That is the game's own rule, and a camp
  outside your base won't survive a restart.
- If you host a world and turn off a Living mod, the beds and props from that mod you placed are lost.

## Requirements

- Enshrouded with the Kiln mod loader.
- Kiln on every player's game in co-op.

## Installation

1. Open the Kiln launcher.
2. Drag `living-legends-1.2.0.zip` into it.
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
- `legends items` lists every item, recipe, bed and prop the Living mods added, and whether it registered.
- `legends items show <mod>:<name>` says everything a bed or prop was given: its look, comfort, picture, recipe and
  where it can be placed.

## License

MIT. See LICENSE.

# Living Legends 1.4.0

The core mod for the Living series of Enshrouded mods. Every Living mod (Living Larder, Living Lethargy and the
rest) needs it. On its own it adds no villagers, items or jobs. It holds the settings every Living mod shares, and
the Living mods add their items, recipes, beds and props through it.

Everything starts off, on new worlds and old ones. Nothing changes in your world until you turn it on.

## What it does

- The Living Legends page in the Insert menu (Kiln's menu; F8 opens it too). It shows settings only for the Living
  mods you have installed: tick boxes, dropdowns, number buttons and text boxes.
- A shared Intensity (Gentle, Normal or Harsh) for each world, and each Living mod's own Intensity beside it on the
  page: Linked follows the shared one, or pick the mod's own step. Link every mod links them all.
- The items and recipes the Living mods add. The page shows how many ("Items: 3 from 2 mods"). Take a mod out and
  its stacks in your bag wait as "[Missing: ...]" until you put it back. On a world you host yourself, a mod you turn
  off loses its stacks in chests and its placed things (a bed) for good, so keep a Living mod installed while its
  things are in chests or placed. This is a Kiln limit and has been reported.
- The beds and props the Living mods add, like a bedroll, a tent or a campfire, each with its own comfort and warmth,
  recipe and look. Their recipes are listed whenever the mod is installed, even while its switch is off.
- Models of the Living mods' own, in your hand, on the ground and at your hip; tents you walk into; and camp packs
  that unpack into a camp where you place them and pack up again with E on the tent.
- Your own story in each world: your own side in the feud and your own story flags, kept in the world's save, so
  two friends on one world can be on different sides.
- Villagers whose lines follow your own side and story. With others near, a villager says only what fits everyone
  there, unless you turn on greetings and goodbyes picked for each player.
- For mod makers: integration contract 1.6, which the Living mods build against.
- A short welcome the first time you join a world, and What's new after core updates (off unless you turn it on).

## Player guide

### In one minute

Living Legends holds what the Living mods share: one options page, the shared Intensity, a welcome for new players
and the items the Living mods add. Every switch starts off. Install it alongside each Living mod you play.

### 1. Where the options are

- Open the Living Legends page in the Insert menu (Kiln's menu; F8 opens it too).
- It shows only the Living mods you have installed. Each mod has its own switch.
- Changes are saved as soon as you make them.
- A Living mod with many settings can put them in groups that open and close, with a search box above them.
- The page shows settings by readable names, like "Villagers eat", and the search box finds them by those names too.
  `legends set` lists each setting's key with its name in brackets: `larder:villagers-eat (Villagers eat): on`.
- Kiln's own Settings > Living Legends screen has Lines, greetings and goodbyes picked for each player, What's new
  and the world's Intensity (Gentle, Normal or
  Harsh). A change there works the same as on the page.

### 2. Intensity

- Each world has a shared Intensity: Gentle, Normal or Harsh. It starts at Normal.
- Each Living mod has its own Intensity beside it. Linked follows the shared one; pick Gentle, Normal or Harsh to set
  that mod on its own. "Link every mod" puts them all back on Linked.

### 3. Items from Living mods (1.1.0)

- Living mods add their items and recipes through Living Legends, and the page shows how many: "Items: 3 from 2 mods".
- A mod's recipes show at the hand menu or its station while that mod's own switch is on.
- Take a mod out and its stacks in your bag wait as [Missing: ...]. Put the mod back and they return.
- On a world you host yourself, a mod you turn off loses its stacks in chests and its placed things, such as a bed,
  for good. Keep the mod installed while its things are in chests or placed. This is a Kiln limit and has been
  reported.

### 4. Beds and props (1.2.0)

- Living mods can add beds and things to place, like a tent or a campfire, with their own comfort, warmth, recipe and look.
- Their recipes are listed whenever the mod is installed, even while the mod's switch is off. The page counts them with the items.
- Anything placed outside a base is gone the next time the world starts. That is the game's own rule. A camp set up from
  a camp pack goes too, but you get its pack back (section 5).
- If you host a world and turn off a Living mod, the beds and props from that mod you placed are lost.
- A bed that doesn't skip the night, like a bedroll, keeps the night at its normal speed while you sleep on it. While
  anyone sleeps on one, the night runs at normal speed for everyone in the world.

### 5. Models, tents and camp packs (1.3.0)

- A Living mod's things can have models of their own, like a tent. A light you hold shows its model in your hand and
  on the ground when it's dropped. Other items you carry look like the game item they're copied from. The picture in
  your bag is the mod's own.
- A Living mod can put one of its things at your hip, like a lantern on your belt. It is saved with your character,
  so it is still there after you die or rejoin. Your hip holds one mod's thing at a time.
- A Living mod's tent can be solid only at its walls and roof: walk in through the open front and lie down inside.
- A camp pack turns into a camp where you place it: a tent with a bedroll inside, turned the way the pack you placed.
- To pack up your camp, press E on the tent ("Pack up"). The whole camp comes up and you get the pack back. Don't count
  on the game's own pick-up, which can be refused on a camp's pieces. You never keep a loose tent or bedroll.
- An admin can also pack up a camp with `legends camps pack [player name]`. With no name it packs up their own newest camp.
- If your bag is full, nothing comes up and you read "Make room in your bag to pack up this camp."
- A camp's messages show on the line under your XP, not in chat, so you see them with the server's text chat off too.
- While you place a pack, its outline covers the whole camp, so you see where the tent and bedroll will fit.
- Each piece sits on the ground under it, so a camp unpacks on a slope or uneven ground: up to 1 m between its pieces,
  and 1 m under one piece. On ground that's too steep nothing is placed, the pack goes back in your bag and you read
  "The ground here is too steep to unpack."
- Before anything goes down, each piece's spot is checked for rock, walls, trees, furniture and anything else in the
  way, on a dedicated server too. Ferns, grass and bushes don't count. If one has no room, nothing is placed, the pack
  goes back in your bag and you read "There's no room to unpack here." When the game can't tell yet, it is asked again
  for a few seconds; if it still can't, you get the pack back and read "Couldn't check for room here; try again."
- A camp's pieces can't be broken, inside or outside a base. If one goes missing anyway, the camp is packed up for you
  and you get the pack back.
- A camp inside a base stays when you restart and still packs up as one. The game takes a camp outside a base at a
  restart, as it does everything placed outside a base, and its pack is back in your bag the next time you join. If your
  bag is full then, the pack waits for a later join.
- If you host a world and a camp's mod is turned off, the camp is lost, as every placed thing from that mod is.

### 6. Your own story (1.4.0)

- Each player has their own side in the feud (none, light or shadow) and their own story flags in each world. A Living
  mod's story sets them; they stay with the world, even while you're away.
- The first time you join on 1.4.0, the flags you had and the world's side come over to you, once. A flag cleared after
  that stays cleared.
- A villager's lines can follow your own side and story. A bubble over his head is seen by everyone near, so it only
  shows when it fits every player within 40 m.
- Greetings and goodbyes picked for each player (off at first, on the page and on Kiln's Settings screen): a villager
  whose lines follow your story greets you and says goodbye by yours, even with a friend of the other side beside you.
  Only players with Kiln see these; a player without Kiln sees the game's own lines.
- Lines through Living Legends have a priority from 1 to 10. A more important line is never cut short by a smaller
  one. A mod that speaks without going through Living Legends (Living Larder's hunger greetings) is outside that.

### 7. Welcome and What's new

- The first time you join a world, a short welcome walks you through the settings.
- What's new shows a few lines once after Living Legends updates. It is off until you turn it on.

### 8. Commands

- `legends items` lists every item, recipe and bed the Living mods added, and whether it is in the game.
- `legends camps` lists the camps in your world, whose they are and whether they're in a base.
- `legends camps pack [player name]` (admin) packs up that player's newest camp.
- `legends links` shows what the Living mods tell each other, and `legends links here <mod id>` whether a Living mod
  is running.
- `legends story [player name]` (admin) shows a player's own side and story flags.
- `legends set`, `legends intensity`, `legends switch` and `legends page` are listed under Commands below.

## Known issues

- Going back to 1.3.0 after playing on 1.4.0: your flags are as they were before 1.4.0, and core 1.3.0 drops what
  1.4.0 kept for each player (your own side and the flags set since) the next time it saves. Nothing else in the save
  is touched. Back up your world before you go back.
- Some small trees only give twigs. Core takes them for bushes, so a camp can go up through one. If that happens, pack
  the camp up and place it somewhere else.

## Requirements

- Enshrouded with the Kiln mod loader, Kiln 0.2.0-dev.33.34 or newer.
- Kiln on every player's game in co-op, and on a dedicated server.

## Installation

1. Open the Kiln launcher.
2. Drag `LivingLegends-1.4.0.zip` into it.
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
- `legends items show <mod>:<name>` says everything a bed or prop was given: its look, comfort, picture, recipe,
  where it can be placed and where it is solid.
- `legends camps` lists the camps the Living mods' packs made in this world.
- `legends camps pack [player name]` (admin) packs up that player's newest camp, or yours with no name.
- `legends links` lists the values the Living mods share. `legends links here <mod id>` says whether a mod is here.
- `legends story [player name]` (admin) shows a player's own side, their story flags and whether 1.3.0's were copied.
- `legends side light|shadow|none [player name]` (admin) sets a player's own side; `legends side world
  light|shadow|none` the old world side.

## License

MIT. See LICENSE.

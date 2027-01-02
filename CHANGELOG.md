# Changelog

All notable changes to Living Legends core. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions
follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- Each player has their own story in a world: their own side in the feud (none, light or shadow) and their own story
  flags, kept in the world's save. Two friends on one world can be on different sides.
- The first time you join on 1.4.0, the flags 1.3.0 kept for you and the world's side are copied into your own story,
  once. What 1.4.0 already holds for you wins, and a flag cleared later never comes back. kiln.log says
  `story: <name> copied <n> flags and side <side>`.
- A Living mod can set a story flag for a player who is away, and story flags have no cap any more.
- A villager's lines can follow a player's own side and story flags (`story:<name>`, `!story:<name>`,
  `story:<name>=<n>`, `story:<name>>=<n>`). A bubble is seen by everyone near, so such a line shows only when it fits
  every player within 40 m.
- Greetings and goodbyes picked for each player: a new switch, off on new and existing worlds, on the page and on
  Kiln's Settings screen (`legends switch playerlines on|off`). With it on, a villager whose lines follow a player's
  story greets each player and says goodbye by their own, in Kiln games. It ships only if the two-player test shows
  two players getting different greetings from the same villager.
- Speech priority: each chapter line has a priority from 1 to 10 (`"priority"`, 5 when left out), a pool holds only
  its top-priority lines, and a higher line from core is never cut off by a lower one.
- Living mods with many settings can put them in groups that open and close on the page, with a search box above
  them.
- Settings on the page show readable names: "Villagers eat" where the page showed `villagers-eat`. A mod can give each
  setting its own name, and a setting with none shows its key in readable form. The search box finds a setting by its
  readable name or its key, and `legends set` lists each key with its readable name in brackets, like
  `larder:villagers-eat (Villagers eat): on (switch)`.
- Commands: `legends story [player name]`, `legends side light|shadow|none [player name]`,
  `legends side world light|shadow|none`, `legends flags set <flag> <value> [player name or key]`,
  `legends test say`, `legends test say-if` and `legends test groups on|off`. `legends flags check` shows each
  player's side.
- For mod makers: integration contract 1.6 adds `Legends.SideOf` and `Legends.SetSide`, story flags in the world's
  save, `side:` and `story:` conditions on the player's own story, speech priority (`Legends.Say` with a priority and a
  condition, `Legends.DefaultSpeechPriority`), setting groups (`Setting.In`, `SettingsRegistry.GroupsOf`, `NamesIn`,
  `Find`, `settings.groups` in the manifest) and the survivor keys (`Legends.Villagers`). Mods built for 1.0 to 1.5
  run unchanged. A mod asking for 1.6 depends on core `>=1.4.0`.
- For mod makers: readable setting names join contract 1.6 as `setting-labels`. `.Shown("Villagers eat")` gives a
  setting its name, chained like `.In(group)`, and `settings.labels` in the manifest lists the same names for the
  validator. The key stays what `legends set`, saves and the page's ids use. A mod's intensity always shows as
  Intensity.

### Changed
- `legends side` sets a player's own side now; the old world side is `legends side world`. The world side stays in
  the save for old chapters and mods built before contract 1.6.
- Core no longer writes a story flag to Kiln's ModValues. The old ones stay where they are and are read once for each
  player's copy.
- Core needs Kiln 0.2.0-dev.33.45 or newer on every PC and server.

### Fixed
- Story lines from a Living mod installed as a .kiln now load. Core 1.3.0 skipped them and didn't say so.

### Known issues
- Going back to 1.3.0 after playing on 1.4.0 brings back your flags as they were before 1.4.0, and core 1.3.0 drops
  what 1.4.0 kept per player (your own side and the flags set since) the next time it saves. Nothing else in the save
  is touched. Back up the world before going back.

## [1.3.0] - 2026-12-28

Tested on Kiln 0.2.0-dev.33.42 (game) and 0.2.0-dev.33.40 (dedicated server).

### Added
- Living mods can bring things with a model of their own, like a tent. A light you hold shows its model in your hand
  and on the ground when it's dropped. Other items you carry look like the game item they're copied from. The picture
  in your bag is still the mod's own.
- A Living mod can put one of its own things at your hip, like a lantern on your belt. It is saved with your character,
  so it is still there after you die or rejoin. One thing at a time: a second mod waits until the first takes its off.
- A Living mod's tent can be solid only at its walls and roof, so you walk in through the open front and lie down
  inside it.
- A camp pack unpacks where you place it into a tent with a bedroll inside. It packs up as one, so you never end up with
  a loose tent or bedroll.
- Press E on a camp's tent and choose "Pack up": every piece comes up and the pack goes back in your bag. Only the
  player who set the camp up can pack it. An admin can do the same with `legends camps pack [player name]`.
- If your bag is full, nothing comes up and you're told "Make room in your bag to pack up this camp."
- A camp's messages show on the line under your XP, not in chat, so you see them with the server's text chat off too.
- While you place a camp pack, its outline covers the whole camp, so you can see where the tent and bedroll will fit
  before you put it down.
- A camp won't unpack into rock, a wall, furniture or another thing. Core checks the room for every piece before any of
  them goes down; when there isn't any, or something there can't be measured, nothing is placed, the pack goes back in
  your bag and you're told "There's no room to unpack here." This works on a dedicated server too.
- Ferns, grass and bushes don't stop a camp from unpacking, and neither does a twig bush. Trees and stumps do, and so do
  rocks.
- A camp unpacks on a slope or uneven ground, each piece sitting on the ground under it: up to 1 m between its pieces,
  and 1 m under one piece. On ground that's too steep nothing goes down, the pack goes back in your bag and you're told
  "The ground here is too steep to unpack." When the game can't tell yet whether there's room, core asks again for a few
  seconds before it gives up and says "Couldn't check for room here; try again."
- A camp's pieces can't be broken, inside or outside a base, from the first hit on.
- A camp that lost a piece anyway is packed up for you, and its pack goes back in your bag (or comes back at your next
  join if your bag is full).
- A camp inside a base stays over a restart and still packs up as one. The game takes a camp outside a base at a
  restart, as it does everything placed outside a base, and its pack is back in your bag the next time you join. If your
  bag is full then, it waits and tries again each time you join.
- A camp pack that didn't unpack and can't get back into your bag, for example because it's full, stays owed to you. Core
  tries again every second until it's in, and if the world closes first you get it the next time you join. Until that
  pack is sorted out, another one from the same mod is refused and you're told "Your last camp pack is still being
  sorted out; try again in a moment."
- A camp is lost if you host and turn off the mod it came from, as every placed thing from that mod is.
- Furniture a Living mod adds with a model of its own is as strong as the game's standing banner.
- `legends camps` lists the camps in your world, with each piece marked as standing or gone, and `legends links` shows
  what the Living mods share with each other. `legends hip` says what each player has at their hip, which mod put it
  there and whether your game draws it. A thing whose mod isn't loaded is listed as `unknown part (mod not loaded)`.
- For mod makers: `legends.module.json` can list what a mod adds in an optional `provides` field, with its items,
  effects, resources and props, so other Living mods can find something to work with. A mod on any contract can fill it
  in, and the validate tool checks it.
- For mod makers: integration contract 1.5, kept from core 1.3.0 on. `ItemSpec.Model` gives an item a model of the
  mod's own; `PropSpec.Colliders` (`BoxSpec`) makes a prop solid only in the boxes you give; `Legends.Hip` puts a body
  part of the mod's own in core's hip place; `Legends.Links` says whether another Living mod is here and shares yes/no
  and word values (`SharedValue`); `PackSpec` and `PieceSpec` make a camp pack, and `Legends.Packs` lists the camps.
  `Legends.Has` names each part: `item-models`, `hip-models`, `colliders`, `links` and `packs`.
- For mod makers: `legends.module.json` can list the values a mod shares in an optional `shares` field, which the
  validate tool checks. A mod that asks for contract 1.5 needs `living-legends` at `>=1.3.0`.
- For mod makers: `legends test drop`, `legends test packs` and `legends links here` are new test commands.
- For mod makers: `Legends.Packs.PackUp` packs up a player's newest camp.
- For mod makers: the hip is a body place of core's own, `living-legends:hip` (`core/blocks/hip.json`). A mod's part
  for it is a `bodyParts` entry in the mod's own data file with `"place": "living-legends:hip"` and a rigid look on the
  `Pelvis`; `Legends.Hip.Show(modId, player, part)` takes that part's short name and refuses while another mod's part
  is there. `HipModels` takes Kiln's set, clear and wearing calls, has a `Log` for its refusals, and
  `HipModels.Report` writes a `legends hip` line.
- For mod makers: `PropSpec.PlacingSize` (`SizeSpec`: `Width`, `Height`, `Depth`, each up to 32 m) is the box the game
  needs free to place a prop, centred on it, so a camp pack's ghost can cover the whole camp. `Legends.Packs.Ground`
  sets each piece on its own ground, and `Legends.Packs.Retry()` asks again for an unpack Kiln couldn't check yet.
- For mod makers: core 1.3.0 is built on Kiln.Sdk 0.2.0-dev.33.34 and needs Kiln 0.2.0-dev.33.34 or newer on every PC
  and server.
- A Living mod can now add a light you hold: it shows the mod's own model in your hand, lights the ground all round you
  from the first start of the game and burns down while you hold it. Dropped by core it stands on the ground as its own
  model; one you drop from your bag lies as the game's torch, and picks up as itself. No Living mod's lantern is one
  yet, so the Belt Lantern still looks like the wooden club in your hand and on the ground.
- For mod makers: `ItemSpec.Light` (`HeldLightSpec`: `BurnSeconds`, `BurnsOutInto`, `Vfx`, `GroundModel`) makes an
  item with a model a held light. `HeldLightSpec.Vfx` names its light, a VFX block in the mod's own `blocks/*.json` or
  `game:<name>`. `HeldLightSpec.GroundModel` is how it lies on the ground, as the item `<Name>_Ground` core defines
  beside it. Such an item goes to Kiln as an item block that keeps its GUID, and your recipes name it as before. An item
  with a model and no light stays a copy of its `LooksLike`. A prop with a model of its own goes to Kiln without its
  look, so its `Colliders` are taken. `legends test drop` takes a game item's name too.
- For mod makers: mark each piece of a camp pack with `PackPiece`, so hits can't break it. `legends test unfill` takes
  back only the Twigs `legends test fill` put in.
- For mod makers: `legends test fill` and `legends test unfill` fill a bag and empty it again, to try a full bag;
  `legends test camps lose` takes one piece of a camp away, to try a lost piece; `legends camps` lists packs owed to
  players.

### Changed
- `legends items` now says which worlds really have each thing (`registered in server`), or why none does, so a thing
  the game never took no longer reads as registered.

### Known issues
- Some small trees only give twigs. Core takes them for bushes, so a camp can go up through one. If that happens, pack
  the camp up and place it somewhere else.

## [1.2.1] - 2026-12-23

Tested on Kiln 0.2.0-dev.33.28 (game) and 0.2.0-dev.33.16 (dedicated server).

### Fixed
- Core no longer gets switched off by Kiln when one of its once-a-second jobs keeps failing. That job is skipped for
  the second, kiln.log says so once, and everything else carries on.
- If Kiln can't keep per-character values on a world, kiln.log now says that story flags and welcome marks last only
  until the world closes, and a mod that sets a flag is told it won't be kept.
- If the Living Legends page can't open in a joined game, kiln.log says so once instead of on every frame. If F8 or the
  pause-menu entry can't be added, the rest of the page still is.
- Closing the welcome or What's new again, once it's already marked seen, no longer writes anything or adds to kiln.log.
- The player guide says that a bed that doesn't skip the night keeps the night at normal speed for everyone in the world
  while anyone sleeps on it.
- For mod makers: the chapter format doc says that `flag:` in a `when` block is a world flag (`Legends.SetFlag(flag)`),
  not a player's story flag.

## [1.2.0] - 2026-12-22

Tested on Kiln 0.2.0-dev.33.27.

### Added
- Living mods can now add beds and things you place, like a tent or a campfire, each with its own comfort and warmth,
  its own crafting recipe and its own look and picture. Living Lethargy's camping kit will be the first to use it.
- A mod's bed can choose not to skip the night, or not to be where you come back after dying, so a bedroll can be
  just a place to rest.
- A bed that doesn't skip the night, like a bedroll, keeps the night going at its normal speed while you sleep on it.
  While anyone sleeps on one, the night runs at normal speed for everyone in the world.
- `legends test clock` shows the clock's time, its speed, who holds it, and who sleeps on which bed.
- A bed's or prop's recipe is listed whenever its mod is installed, even while that mod's switch is off.
- Some beds and props can be placed outside a base. The game removes anything placed outside a base the next time
  the world starts, so a camp outside your base will be gone after a restart.
- If you host a world and turn off a mod, the beds and props from that mod you placed are lost.
- `legends items` lists props too, `legends items give` gives them, and `legends items show <mod>:<name>` says
  everything a bed or prop was given: its look, comfort, picture, recipe and where it can be placed.

### Changed
- Kiln's own Settings > Living Legends screen now shows only Lines, What's new and the world's Intensity, which offers
  Gentle, Normal or Harsh. A change made there reaches every Living mod at once, the same as on the Living Legends page.
- The Test items switch moved off the Settings screen. `legends test items on` turns it on again; it's saved in core's
  data folder on that PC or server and works from the next start. An "on" left from 1.1 isn't carried over.
- A world not opened since core 1.0.3 starts at Normal, like a new world. It no longer takes the old intensity from
  your PC. Every world opened on 1.0.4 or later keeps its own step.
- Old settings files keep loading. Kiln marks the lines it no longer uses "Unknown key" and leaves them in the file.
- `legends contract` answers `contract: 1.4; items: yes; props: yes`.
- For mod makers: integration contract 1.4 (`Legends.Supports("1.4", Id)`), add-only, so mods built for 1.0 to 1.3
  load and work unchanged, and every 1.1 bed behaves as before. `Legends.Has("props")` is true. New:
  `Legends.Items.Register(modId, PropSpec)`, `ComfortSpec` (category, amount, range, warmth), `BlockRecipeSpec` (the
  block's own recipe, listed whenever the mod is installed), `SpotSpec` (where the player lies), and on `BedSpec`
  `Description`, `SpawnPoint`, `SkipsNight`, `Comfort`, `Recipe`, `Model`, `Icon`, `Lies` and `OutsideBase`. A model
  of your own is a glTF in your folder with a model step in your own `assets/cook.json`, and needs `Icon` and, on a
  bed, `Lies`. Core refuses a bad value before Kiln is asked and names the field. `legends test comfort [player]`
  reads a player's comfort, warmth and body heat as the game holds them.
- For mod makers: core doesn't keep or put back a prop placed outside a base (the game drops it at the next restart)
  or the placed things of a mod turned off on a world you host. That is the add-on's job.
- For mod makers: a mod that uses props or the new bed fields depends on `living-legends >=1.2.0`, and the validator
  checks it for a contract 1.4 manifest.
- For mod makers: `Legends.IntensityChanged` now also fires when the shared step is changed on Kiln's Settings screen
  or in the world's file.

## [1.1.0] - 2026-12-20

Tested on Kiln 0.2.0-dev.33.22.

### Added
- Each Living mod can have its own Intensity on the Living Legends page (F8): Linked, Gentle, Normal or Harsh. It is
  the first thing in the mod's block, and shows "Linked (Normal)", with the shared step in brackets, while it follows
  the shared one.
- A "Link every mod" button under the shared intensity sets every mod to Linked at once. Picking a step in one mod
  afterwards changes that mod only.
- `legends intensity` lists the shared intensity and each mod's. `legends intensity <mod> linked|gentle|normal|harsh`
  sets one mod, `legends intensity link-all` links them all, and `legends set <mod>:intensity linked` works too.

Core 1.1.0, released together with Living Larder 1.3.1:

- Living mods can now bring their own items and recipes through core: Lethargy's camping kit, Lanterns' fuel,
  Lifeblood's remedies and Larder's spoiled food go this way. Each item registers whenever its mod is installed. Take
  a mod out and its stacks in your bag wait as "[Missing: ...]" until you put it back.
- On a world you host yourself, a mod you turn off loses its stacks in chests and its placed things (a bed) for good.
  Keep a Living mod installed while its things are in chests or placed. This is a Kiln limit and has been reported.
- A mod's recipes show up at the hand menu or a game station while that mod's own switch is on. Turning the switch
  off takes them away the next time you start the game.
- The Living Legends page shows how many items the Living mods have added: "Items: 3 from 2 mods".
- `legends items` lists every item, recipe and bed the mods added, with its id and whether it registered (and why
  not). `legends items give <mod>:<name> [count] [player]` puts one in a bag, and a game item's name works too.

### Changed
- The intensity at the top of the page is now "Shared intensity", and mods set to Linked follow it. A mod that has
  never picked a step starts on its own Normal; a world that already saved a step keeps it.
- The shared intensity is saved per world. The first time a world opens on 1.1.0 it takes the setting you had before,
  once.
- The shared intensity starts at Normal and has no Off any more: each mod has its own switch to turn it off. A saved
  Off reads as Normal until you pick a step.
- The welcome's intensity step shows the shared dropdown, and says each mod can also be set on its own on the page.
- For mod makers: integration contract 1.2 (`Legends.Supports("1.2", Id)`), add-only, so mods built for 1.0 and 1.1
  load and work unchanged. New: `IntensityChoice`, `Setting.Intensity(read, write)` (name and kind `intensity`, kept
  in the mod's own per-world settings, Normal by default), `Legends.IntensityOf(modId)` and the
  `Legends.IntensityChanged` event, raised with the new shared step. `Legends.Intensity` is still the shared step, and
  `Intensity.Off` stays in the enum.
- For mod makers: a mod with its own intensity depends on `living-legends >=1.0.4`. `legends.module.json` gains
  `settings.intensity`, and the validator checks it, the contract it needs and the dependency version.

- The download is now named `LivingLegends-1.1.0.zip`. Kiln still lists the mod as living-legends, and your settings
  and worlds are kept.
- `legends contract` answers `contract: 1.3; items: yes`.
- For mod makers: integration contract 1.3 (`Legends.Supports("1.3", Id)`), add-only, so mods built for 1.0 to
  1.2 load and work unchanged. `Legends.Has("items")` is true. New: `Legends.Items.Register(modId, ...)` with
  `ItemSpec` (a fixed GUID, a name, the game item it copies, display name, description, icon) and `RecipeSpec` (a
  fixed GUID, `hand` or a `0x` station, inputs, outputs, an optional switch). Core refuses a GUID or a name another
  item already has, and says why in kiln.log. Never change a released GUID.
- For mod makers: a mod that uses items depends on `living-legends >=1.1.0`, and the validator checks it for a
  contract 1.3 manifest.

## [1.0.3] - 2026-12-19

Tested on Kiln 0.2.0-dev.33.18.

### Added
- The Living Legends page (F8) shows more than tick boxes for a Living mod: a dropdown for a setting with named
  states, - and + buttons for a number, and one text box for a list of names separated by commas (Enter saves it).
- A Living mod's welcome step can show some of its settings under the step's text. Changing one there changes it on
  the page at once.
- `legends set` lists every setting with its value, and `legends set <mod>:<name> <value>` sets any of them, core's
  own too (`living-legends:intensity`, `:lines`, `:whatsnew`). `legends switch` still works.

### Removed
- The leftover test quest "Legends test: A Walk for Cade", which earlier versions shipped by mistake.

### Changed
- The download now has a README and the MIT LICENSE inside.
- A value that doesn't fit, such as a state the setting doesn't have, a number outside its range or a list with a bad
  name, is turned away. The old value stays, nothing is saved, and kiln.log has one line saying why.
- A player who joined someone else's world sees the host's values for every kind of setting as text.
- For mod makers: integration contract 1.1 (`Legends.Supports("1.1", Id)`), add-only, so mods built for 1.0 load and
  work unchanged. New: `Setting.Switch`, `Setting.Choice`, `Setting.Number` and `Setting.TextList`;
  `Legends.Settings.Register(modId, title, settings)` beside the old switch overloads, plus `NamesOf`, `KindOf`, `Get`,
  `TrySet` and `SetFromCommand`; `Legends.Walkthrough.Add(..., settingNames)` and `SettingsOf`.
- For mod makers: a mod that uses the new kinds depends on `living-legends >=1.0.3`. `legends.module.json` gains
  `settings.choices`, `settings.numbers`, `settings.textLists` and a step's `settings`, and the validator checks them,
  the contract they need and the dependency version.

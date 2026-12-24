# Question plan: Living Legends core 1.3.0 item models, prop colliders, mod links and camp pack swap

Thread core-1.3-parts. Written by the spec interviewer, 2026-12-23. Ask in this order.

Asked for (Marshall, through the lead): four parts of core 1.3.0, contract 1.5. This spec raises `Legends.Contract` to 1.5 and core to 1.3.0.
(2) A mod's own item (`ItemSpec`) gets its own 3D model: Lanterns 1.0's belt lantern first, Larder 1.5's foods later. (3) A placed prop (`PropSpec`) says where it is solid, so you walk into Lethargy's tent through the front and are blocked everywhere else. (4) Mod links: one Living mod can tell another is installed and read one value it shares ("is the torch lit?", "fed or starving"). (5) Camp pack swap: placing Lethargy 1.1's camp pack swaps it for the bag, tent and bonfire. Marshall OK'd this for 1.3.0 on 2026-12-21. Part 1, the `provides` list, has its own approved spec (core-1.3-provides) and isn't asked again.

Code read (worktree on 0727636, core 1.2.1): `integration\CONTRACT.md` (contract 1.4; "Not in 1.4": no events but `IntensityChanged`, no colliders of your own), `core\Items.cs` (`ItemSpec` has Guid, Name, LooksLike, DisplayName, Description, Icon and no model; `PropSpec` has Model and Icon but no collider; `CheckStacks` checks only that recipe input names aren't blank), `core\ItemsInGame.cs` (items go through `NewContent.Register(ItemDefinition)`, beds and props through `Blocks.Define` in the add-on's OnLoad), `core\LivingLegendsMod.cs` 252 (`IsLoaded` from `Mods.All`), `core\PlayerCounters.cs` (core already keeps synced ModValues), `CHANGELOG.md` 1.2.0 and 1.2.1, `.modkit\specs\core-1.3-provides\questions.md`. Core builds against Kiln.Sdk 0.2.0-dev.33.4; NuGet has up to 33.16 on this PC.
Kiln checked: the installed game runs Kiln 0.2.0-dev.33.28 (kiln.log, 2026-12-23); the dedicated server is on 33.16 (CHANGELOG 1.2.1). Read in the 33.28 XML docs in `C:\Games\Steam\steamapps\common\Enshrouded\kiln\host`: `Kiln.Content.xml` `ItemDefinition.Model` ("a model GUID sets the equipment model only") and `VisualModels`; `Kiln.Blocks.xml` `VisualBlock.Model` (a consumable holds its own model in the right hand only since 33.28; any other item keeps its starter's held model), `VisualBlock.Carry` (33.28), `PropBlock.Collider` and `Colliders`, `BoxCollider`, `PlacementBlock.Size`, `WornLook`, `WornAttach.Pelvis`; `Kiln.Gameplay.xml` `BuildEvent` (Kind PlaceProp and PickUpProp, Player, ItemId, Target, Position, Outcome; reported after the game ran it); `Kiln.Build.xml` `PlaceProp`, `RemoveProp`, `TryRemoveProp`, `BuildOptions.KeepFilledContainers`; `Kiln.Registry.xml` `ItemEntry.VisualTemplate`. In the local 33.4 docs (`C:\Dev\Enshrouded\_toolchain\docs`): `repo-docs\modding\world-blocks.md` 75-77, 169-175 and 189, `repo-docs\modding\models.md` 18-27, `repo-docs\modding\cosmetics.md` 9 and 143, `repo-docs\modding\inventory.md` 645-690, `references\api-index\Blocks-world-2.md` 50-51. `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` rows 136, 140, 279-284, 293-300. `C:\Dev\Enshrouded\LivingLanterns\LIVING-LANTERNS-KILN-READINESS.md` row 10 (the belt lantern is an extra equipment slot, its look a light on the pelvis). Lethargy's unfinished `lethargy-1.1-pack` plan (header and Q1 to Q8) for what the pack needs.
Release schedule: EnshroudedModKit `docs\planning\LEGENDS-CORE-RELEASE-SCHEDULE-2026-12-22.md` rows 1, 2, 2b, 3, 4 and conflict 2. Row 1 (a mod item as a recipe input) was meant to be proven in the 1.2.0 test. No such step is in the 1.2 specs, so it is still untried. Per-player and per-world saved values are in core 1.5.0, not here.

Kiln limits found (each is marked on its question):
- Own item models: Kiln documents them, but no model of a mod's own on an item has been seen in a game through core. The two Kiln docs disagree on where a model alone shows: Content says the hand, Blocks says only on the ground except for food. A food model in the hand needs Kiln 33.28, and the dedicated server is on 33.16.
- A model on the belt while the lantern sits in Kiln's extra slot: there is no Kiln route for it. Kiln's extra slots draw nothing on the body, worn looks exist only for armour and the five vanity slots (and none has been drawn in a client yet), and the game's holster look is read-only.
- Prop colliders: documented since 33.4, only for a prop with a model of its own, at most 16 boxes. world-blocks.md 189: bumping into them has never been seen in a client. The box the cursor checks for room stays one box around all of them.
- Pack swap: the placed event, removing a prop and placing one by code are all documented, but none is recorded as tried by us in game. A code-placed prop outside a base doesn't come back after a restart (world-blocks.md 175).
- A recipe that uses up a mod's own item, or another mod's: untried.

Standing answers (project memory has no standing-rule ids, so the memory file names are used, as before): core-1-3-tent-and-camp-pack (colliders and the swap are in 1.3.0, not 1.2), legends-item-pipeline (never promise that placed things survive a mod being turned off; a Kiln ask needs his OK on a card), living-lethargy-1-1 (Lethargy's items go through core; Marshall makes the tent and pack models), release-test-setups (tested solo and on the dedicated server; don't ask), release-order-source (no dates in questions or specs), living-legends-project-rules (every system starts off; player guide in the README only).

Settled and not asked:
- Contract 1.5 and core 1.3.0. `Legends.Has` gains one name per part. A mod that uses any of them asks for 1.5 and depends on `living-legends >=1.3.0`, and the validator checks it, as 1.3 and 1.4 did. Mods built for 1.0 to 1.4 run unchanged.
- An item with a `Model` needs an `Icon`, as a bed or prop does. The bag picture never comes from the model (MODDING-LIMITS 294). A model means `clients: mod` and a model step with `stem` in the mod's own cook.json, and the .kiln ships its cooked files with LF materials (kiln-cook-readonly-materials).
- Colliders are for props only. Kiln refuses them on beds, stations and a game item's look, so a `PropSpec` with colliders and no `Model` of its own is refused by core, naming the field.
- The tent's actual boxes, the pack's layout and its comfort numbers are Lethargy's to set in its own spec. Core sets only the limits.
- A shared value is live: the sharing mod's read callback, called on the tick thread like a setting's. Nothing is saved; saved values come in core 1.5.0. There is no change signal in 1.3.0: a mod asks when it needs the value. A value of a mod that isn't installed reads as "not there", never as an error.
- The in-game test uses the proof mod `legends-items-proof` (worktree `proof\LegendsItemsProof`) for an item model, a walk-in prop, a shared value and a pack. Every check has a console command the lead fires, and nothing waits on game time.

## Q1
question: Where should a Living mod's own item model show: in your hand when you hold it, on the ground when you drop it, or both?
suggested: Both, where Kiln allows. In the hand, and on the ground when dropped; its bag picture stays its own picture. Each place is checked in core 1.3.0's test with a proof item, and one that doesn't show goes back to you before release
option: Only on the ground for now
option: Only in the hand for now
why: It decides which model fields core hands Kiln for an item and which test steps prove them. Food shows in the hand only on the newest Kiln.
kiln-limit: yes (checked: Kiln 0.2.0-dev.33.28 Kiln.Content.xml ItemDefinition.Model "sets the equipment model only", Kiln.Blocks.xml VisualBlock.Model "a model alone shows on the ground only", except food in the hand since 33.28; models.md 18-27, rigid held models shown in game only for a weapon override; MODDING-LIMITS 139-140. No own item model has been seen through core, and the dedicated server is on 33.16.) Offer: limit to what Kiln documents today, hold each place for the 1.3.0 proof build, or drop item models
standing: none

## Q2
question: Lanterns wants its lantern to show hanging on your belt while it's in the lantern slot. Kiln has no way to draw a model there yet. What should core 1.3.0 do?
suggested: Limit it: core 1.3.0 gives the lantern its model in your hand and on the ground (Q1); on the belt Lanterns keeps its light on the hip. A model on the belt goes on the ask-Kiln list, as a draft you OK before it's sent
option: Hold the belt model for a small proof build first
option: Drop the belt model
why: It decides whether core promises Lanterns a belt model in 1.3.0, and what goes under Known Kiln limits.
kiln-limit: yes (checked: Kiln 0.2.0-dev.33.28 inventory.md 645-690, Kiln's extra equipment slots draw nothing on the body; cosmetics.md 9 and 143, worn looks only in armour and the five vanity slots, "nothing here has been drawn by a game client yet"; Kiln.Registry.xml ItemEntry.VisualTemplate, the game's belt and back holster look, read-only; LIVING-LANTERNS-KILN-READINESS row 10)
standing: none

## Q3
question: How should a mod say where its tent (or any prop) is solid?
suggested: As a few solid boxes, up to 16, each with its size and where it sits on the prop. The tent would be back wall, two sides and roof, with the front left open. Only a prop with its own model can have them. Held until a 1.3.0 test step shows you walking in through the front and bumping into the walls
option: One solid box only
option: Hold the whole part for a small proof build first
why: It sets the new field on a prop, what core refuses, and the walk-in test step.
kiln-limit: yes (checked: Kiln 0.2.0-dev.33.4 world-blocks.md 75-77, PropBlock Collider or Colliders, boxes only, at most 16, only with a model of the mod's own, each box at most 32 m; also in Kiln.Blocks.xml 33.28; world-blocks.md 189, "not proven with a client: bumping into its box or boxes") Offer: limit, hold for the 1.3.0 proof build, or drop
standing: core-1-3-tent-and-camp-pack (colliders go in 1.3.0)

## Q4
question: In the 1.2 test nothing could be placed under the tent. With walls of its own, Kiln may still check the whole tent's outline when you place your own things, like a chest, inside it. Does 1.3.0 have to let you do that?
suggested: No: the camp pack puts the bag inside the tent by itself (Q9), so 1.3.0's test checks that you walk in and lie down. Whether you can place your own things inside is a test step that's noted, not promised
option: Yes: if Kiln still blocks it, hold the tent until it doesn't
why: It decides whether placing your own things inside a prop is a rule with a pass or fail, or only a finding.
kiln-limit: yes (checked: Kiln 0.2.0-dev.33.4 world-blocks.md 77, "the box a player's cursor checks for room, and the item's placement collider, stay one: the box around them all"; PlacementBlock.Size in Kiln.Blocks.xml 33.28, "its collision stays its starter's"; never tried) Offer: limit, hold for a proof build, or drop
standing: none

## Q5
question: When one Living mod asks "is Living Lanterns here?", what should count as here?
suggested: Installed and running: Kiln loaded it and core let it in. A mod with all its switches off still counts as here; whether its feature is on is something it can share as a value (Q6)
option: Installed at all, even if core kept it off (too old a contract)
option: Installed and its main switch on, which would make every Living mod have a main switch
why: It decides what the "is it here" call answers in each case, and its tests.
kiln-limit: no (checked: core already reads Mods.All and IsLoaded, core\LivingLegendsMod.cs 252; Kiln 0.2.0-dev.33.28)
standing: none

## Q6
question: What kind of value can a mod share for others to read?
suggested: Yes or no ("torch lit"), or one word from its own short list ("fed", "hungry", "starving"), either for one player or for the whole world
option: Numbers too ("fuel left: 40")
option: Yes or no only
why: It sets the kinds core checks, what a reading mod gets back, and the tests for each.
kiln-limit: no (checked: values pass between mods inside core, as settings do today; no Kiln call involved)
standing: none

## Q7
question: Should a mod running on a friend's game, when he joins yours or a server, be able to read the shared values too, or only the game that runs the world?
suggested: Only the game that runs the world (your solo game, your hosted game, or the server), where Lanterns, Larder and Lethargy make their decisions. A joined friend's game gets "not there" in 1.3.0
option: Joined games too: core sends the values to each friend once a second, as it does for the item count
why: It decides whether core sends values over the network, and adds a step on the dedicated server with a joined player.
kiln-limit: no (checked: core already sends the host's item count to joined games, core\ItemsInGame.cs SendItemsCount, proven on the dedicated server in 1.2.0-test.2; Kiln 0.2.0-dev.33.16 server)
standing: none

## Q8
question: Should each mod list the values it shares in its description file, beside the new list of what it adds?
suggested: Yes: a "shares" list with each value's name, its kind and whether it's per player or for the world. The checking tool checks only the form, the way it checks the "provides" list
option: No: a mod only registers them in code, and `legends links` lists them in game
why: It decides whether the description file and the checking tool change, which overlaps the approved "provides" spec.
kiln-limit: no (checked: legends.module.json is read only by integration\tool, never in game)
standing: none

## Q9
question: How much of the camp pack swap should core do?
suggested: Core does the swap. Lethargy tells core which of its own pieces the pack holds and where each goes from the pack's spot, turned the way the pack faced. Before swapping, core asks Lethargy "OK here?", so Lethargy can still refuse steep ground or a second camp. Afterwards core tells Lethargy which pieces went down. Held until a 1.3.0 test step swaps a proof pack solo and on the server
option: Core only tells Lethargy the pack was placed, and where; Lethargy removes it and puts the pieces down itself
option: Core does nothing: Lethargy uses Kiln for it all
why: It decides whether 1.3.0 gives mods a new way to be asked and told, which contract 1.4 doesn't have, and how big the swap's tests are.
kiln-limit: yes (checked: Kiln 0.2.0-dev.33.28 Kiln.Gameplay.xml BuildEvent PlaceProp with Player, ItemId, Target, reported after the game placed it; Kiln.Build.xml PlaceProp and TryRemoveProp; world-blocks.md 169-175; none recorded as tried by us in game) Offer: limit, hold for the 1.3.0 proof build, or drop
standing: core-1-3-tent-and-camp-pack (the swap goes in 1.3.0)

## Q10
question: What happens when one of the pieces won't go down: no room, or a protected area or base refuses it?
suggested: All or nothing: core takes back any pieces it already put down, gives the pack back to your bag, and chat says "There's no room to unpack here."
option: Put down what fits and give you the rest as items
option: Leave the pack standing where you put it, unswapped
why: It sets what the player ends up with when the swap fails, and the test that forces a failure.
kiln-limit: yes (checked: Kiln 0.2.0-dev.33.28 Kiln.Build.xml PlaceProp "returns ... when a zone, a base, a flame altar ... or a handler refused it"; giving the pack back is Items.Give, proven in core 1.1; a failed code placement never tried) Offer: limit, hold for the 1.3.0 proof build, or drop
standing: none

## Q11
question: When you pick up one piece of an unpacked camp, what should you get back?
suggested: The pack. Core takes up the other pieces too, so you're never left with a loose tent and bag. Not promised: a camp outside a base is gone after a restart, and a camp whose mod is turned off is lost
option: That piece only, as its own item; the mod decides the rest
option: Pieces can't be picked up; the camp packs up only by a command
why: It decides what dismantling a piece gives back and whether core listens for pick-ups as well as placing.
kiln-limit: yes (checked: Kiln 0.2.0-dev.33.28 Kiln.Build.xml PlaceProp's item, "what dismantling gives back", and BuildEvent PickUpProp; world-blocks.md 175, a code-placed prop outside a base doesn't come back after a restart; MODDING-LIMITS 284, placed things are lost when their mod is off; none tried) Offer: limit, hold for the 1.3.0 proof build, or drop
standing: legends-item-pipeline (never promise placed things survive a mod being turned off), so keeping the camp is not offered

## Q12
question: Lethargy's pack upgrades use up the tier below, and other mods want recipes that use another mod's item. Nobody has tried that in game. Should core 1.3.0's test prove it?
suggested: Yes: the proof mod gets one recipe that uses up one of its own placeable things and one that uses another mod's item. Until those steps pass, the guide says it's untried
option: Limit it: only game materials as recipe inputs until Kiln shows it works
option: Leave it to Lethargy's own test
why: It decides whether core's test plan grows by two crafting steps, and what the contract says about recipe inputs.
kiln-limit: yes (checked: schedule row 1 "core has it, never tested"; core\Items.cs CheckStacks checks only that names aren't blank; no core 1.2 spec step crafts one; Lethargy lethargy-1.1-pack Q1 left it held; Kiln 0.2.0-dev.33.28) Offer: limit, hold for the 1.3.0 proof build, or drop
standing: none

# Question plan: Living Legends: get the camp kit back from Cade

Thread core-cade-kit. Written by the spec interviewer. 11 questions. Ask in this order.

Asked for (Marshall, through the lead), about the two faults left open after core 1.3.0-test.3 (PR 93): "If your bag is full
when you pack up, every piece is already put away, so there's no tent left to press E on. On a server, only an admin's
`legends camps pack` can then get the pack back. / A camp outside a base that's still waiting on a full bag is forgotten
when the world next starts. — lets make an easy way to get the kit back after it has been unlocked. can fix both problems.
I suggest talking to cade after you build the parts with a sort of quest that hands him the blueprints then he can make
them for you for 5 gold"

Read: core `Packs.cs` (`PackUp` takes every piece up first, then `GivePackThenForget`; `WorldStarted` drops every camp not
`InBase`), `PartsInGame.cs` (the give is `Items.Give(..., GiveOptions.AllOrNothing)`), `Items.cs` (`RecipeSpec.Station` takes
`hand` or any `0x` workshop id), `VillagerKeys.cs` (carpenter01 = Cade Hawthorn, five NpcIds), `LivingLegends.csproj`
(Kiln.Sdk 0.2.0-dev.33.4, `KilnClients` mod, `KilnBake` false, Quests in its services), CHANGELOG [Unreleased],
`proof\LegendsItemsProof\LegendsItemsProofMod.cs` (the proof pack is crafted by hand from 1 Twigs; its Check refuses a
second camp), the core-1.3-fix2 plan, Living Lethargy's `lethargy-1.1-pack` plan (three pack tiers crafted by hand; only Q1
asked so far), `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` (Living Legends section).

Kiln checked: frostdev-ops/kiln main 85a154e (2026-12-26), docs sparse-cloned to
`C:\Users\Marshall Sisler\AppData\Local\Temp\claude\s\939625823736\scratchpad\kiln\src\docs\kiln`: `modding\quests.md`,
`services\quests.md`, `services\npcs.md` (What needs what, Limits, Lab), `modding\npc-dialogue.md`, `modding\item-blocks.md`
(recipes at the Carpenter, "A recipe players unlock", Tracking), `services\items.md` (full bag, `DryRun`, `GiveOrDrop`),
`services\build.md` 88. Releases: 0.2.0-dev.33.36 (2026-12-26) is the newest, bug fixes only, mod API 0.2.79 unchanged,
nothing on quests, talk or recipes. EnshroudedModKit `docs\kiln-capability-index.md`, `docs\kiln-update-33.28.md` (there is
no `kiln-update-33.33.md` in that folder). Kiln.Api XML of SDK 33.4 in the NuGet cache (`Kiln.Quests.xml`: `Dialogues.Define`,
`Knowledge.Grant`; `Kiln.Items.xml`: `DryRun`, `GiveOrDrop`; `Kiln.Blocks.xml`: no `RecipeBlock.Unlock`). The client catalog
`%LOCALAPPDATA%\Kiln\catalog\client.json` (2026-11-24). `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` rows 117, 118, 131,
293, 300, 333, 341. Release order `C:\Dev\Enshrouded\EnshroudedModKit\docs\planning\MASTER-RELEASE-ORDER-2026-12-22.md` and
the core schedule beside it (rows 16, 22, 34).

Standing answers (project memory has no standing-rule ids, so the memory file names are used, as in core-1.3-fix2):
release-test-setups (every test is solo and on the dedicated server: not asked), living-legends-project-rules (back up the
world before a test, no workarounds, ask before any outside send, build only the release named), release-order-source (order
only, no dates anywhere), kiln-limits-check-capability-index (say "documented, not seen in a client", never "no way"),
legends-item-pipeline (a mod that is off loses its placed props and chest stacks: a camp from a mod turned off is gone),
living-lethargy-1-1 (the kit's items go through core), core-1-3-tent-and-camp-pack (camp packs are core 1.3.0's).

## Settled, no question (with the evidence)

1. **The 5 gold is the game's Gold Coins.** Catalog item `Build_TerrainMaterial_T6_Wetlands_Gold_Coins` (`0x995ab3e1`,
   "Gold Coins", kind Materials, stack 1000). The game itself prices in it: 145 game recipes take it, all at the Fisher
   trader's workshop (for example 5 coins with bamboo, steel and string). Living Livelihood's coins don't exist yet, and the
   schedule's row 34 says "coins are game items". The catalog files it under the Wetlands biome (T6); where an early player
   finds coins is not in the catalog (Q9).
2. **Cade's crafting screen is a workshop Kiln can add to.** Catalog workshop `NPC_Crafter_Carpenter01` `0xbddd74e6`
   "Carpenter"; Kiln `item-blocks.md` 418 uses it as a recipe station, and core's `RecipeSpec.Station` already takes a `0x` id.
   Not tried by us at a villager's workshop: the release order puts "a recipe at a villager's workshop" in core 1.6.0 as
   "not sure", and Kiln says "the workbench screen in a player's game is not checked yet" (Q8).
3. **Talk topics on a game villager are proven in Marshall's game.** MODDING-LIMITS row 118: Living Legends M1, Kiln 31.33,
   through Kiln's `dialogues` data (the villager's own lines stay; `if`, `do`, `once`, `close`). One dialogue can serve all
   five Cade NpcIds (`npcs.md`, "One dialogue for several NPCs", since 31.33). Core has no dialogue today. A dialogue defined
   from core's code shows from the next start (`KilnBake` false); one in core's `quests\*.json` from the first.
4. **A journal quest has never run in Marshall's game.** MODDING-LIMITS row 117 "Claimed"; Kiln's own quest NPC Tobin was
   seen in a real client joined to a lab (`services\quests.md`, Manual test). Quests and dialogues need `"clients": "mod"`,
   which core already is.
5. **What Kiln keeps when a mod is off.** Quest progress stays in Kiln's world sidecar and counts again when the mod comes
   back (`modding\quests.md`, Saving). Knowledge a mod declares is dropped by a start without the mod and stays lost after it
   comes back (`services\npcs.md` Lab, row Q3). Knowledge granted to a player travels with the character to other worlds.
6. **A locked recipe needs a newer Kiln than core builds on.** `RecipeBlock.Unlock = "knowledge:<name>"` is since
   0.2.0-dev.33.28 and is not in Kiln.Sdk 33.4's `Kiln.Blocks.xml`. Without it a recipe is listed for every player.
7. **Core can ask whether the pack fits before anything comes up.** `Items.Give` with `GiveOptions.DryRun` "runs and rolls
   back the whole transaction" (`services\items.md` 94, 194; in SDK 33.4). A give into a full bag is `NoRoom` and creates
   nothing (lab, server 27235125). `Items.GiveOrDrop` (since 32.37, in SDK 33.4) drops what doesn't fit at the player's feet as
   the game's loose pickup, which the game does not save.
8. **A camp outside a base has no pieces after a restart.** Kiln `services\build.md` 88: "props placed outside a base are not
   kept (seen on servers 27054986 and 27094742)"; MODDING-LIMITS row 300. So today every camp outside a base loses its pack at
   the next world start, full bag or not: the second fault is wider than a full bag.
9. **The pack can already be crafted again.** The proof pack is 1 Twigs by hand; Lethargy's three tiers are crafted by hand
   from materials. Cade's remake is a cheaper way back, not the only one.

## Q1
question: Before Cade comes in: should core itself stop losing the pack? Today it takes every piece up and only then tries your bag, and at a world start it drops every camp outside a base, whose pieces the game has already removed, so that pack is gone too.
suggested: Yes, both. Before any piece comes up core asks Kiln whether the pack fits (a trial give that changes nothing); with a full bag nothing comes up and chat says "Make room in your bag to pack up this camp." At a world start a camp outside a base isn't just dropped: its owner gets the pack back in their bag the next time they're in that world, and if the bag is full then it waits and is tried again at each join, with the same chat line
option: Only the full-bag refusal; a camp outside a base is still lost at a world start, and Cade's remake is the way back
option: Both, but a pack that doesn't fit drops at your feet instead of waiting (the game's loose pickup, which the game doesn't save, so it's lost if nobody picks it up before the next restart)
option: No change in core: Cade's remake is the only fix
why: It decides `PackUp`'s order (ask first, then take up), what `WorldStarted` does with a camp outside a base, whether core keeps a list of packs owed to players, and the full-bag and restart steps.
kiln-limit: no (checked: Kiln services\items.md 94 and 194, `GiveOptions.DryRun`, and 274 to 279, a full bag is `NoRoom` and nothing is created, lab server 27235125; 288 to 300 `Items.GiveOrDrop`, the drop is not saved by the game; all in Kiln.Api SDK 33.4 `Kiln.Items.xml`; services\build.md 88, props outside a base not kept; core PartsInGame.cs already gives packs with `Items.Give`. The trial give is documented, untried by us)
standing: legends-item-pipeline (a camp of a mod that is off is lost; nothing core can give back then)

## Q2
question: Where should Cade's remake live? The real camp kit is Living Lethargy's, story and quests are moving out of core to Living Lore, and coins will be Living Livelihood's. Core holds only the shared pack swap and the proof pack.
suggested: Core, as a general remake for any pack: a Living mod says on its pack who remakes it and for what (Cade, 5 Gold Coins), and core does the talk topics, the unlock mark and the hand-over. Core's test proves it with the proof pack; Lethargy turns it on for its real kit by filling in those two fields. Lore can later write Cade's longer story around it without changing how it works
option: Lethargy does it all for its own kit with Kiln's talk data, and core only gets the Q1 fixes
option: Wait for Living Lore: Cade's quest goes in Lore's first wave, which needs core 1.4.0; until then the Q1 fixes and crafting a new pack are the way back
why: It decides whether core's contract grows (new fields on `PackSpec`, a new `Legends.Has` part), which mod ships the dialogue, and whose test proves it.
kiln-limit: no (where the code lives; the Kiln parts are Q7 and Q8)
standing: living-lethargy-1-1 (the kit's items go through core), core-1-3-tent-and-camp-pack

## Q3
question: Which release should this go in? Core 1.3.0 is mid-test: test.4 is taken by the fix spec for the test.3 faults (unpacking and the room check), so this builds after it, against CampPacks as test.4 leaves it, and the order after it is Landmarks 1.0, Lanterns 1.0, Lethargy 1.1's camp pack, then core 1.4.0 (story and speech).
suggested: The Q1 fixes go into core 1.3.0 as test.5, after the test.4 fixes, since they are faults in 1.3.0's own camp packs. Cade's remake goes in core 1.4.0, the story and speech release, so 1.3.0 doesn't grow a new system mid-test; Lethargy 1.1 ships with the fixes and can turn the remake on once 1.4.0 is out
option: All of it in core 1.3.0 test.5: Lethargy 1.1 gets Cade from the start, but 1.3.0 grows a talk topic, a new switch and new test steps, and Lanterns and Lethargy 1.1 wait on it longer
option: All of it in core 1.4.0: 1.3.0 ships with both faults written up for players
why: It decides the version and contract the spec pins (1.5 or 1.6), which test the steps join, and which CHANGELOG section it goes in.
kiln-limit: no
standing: release-order-source (order only, no dates); living-legends-project-rules (build only the release named under Release now)

## Q4
question: Which packs can Cade remake?
suggested: Any Living mod's pack whose mod asks for it on its pack (Q2's two fields); a pack that doesn't ask can't be remade. Core's own test uses the proof pack
option: Every pack registered through core, automatically, at one price core sets
option: Only the proof pack for now: the real kit's remake is spec'd in Lethargy later
why: It decides whether the fields are optional on `PackSpec`, what `legends items` lists for a pack, and the refusal tests for a pack that didn't ask.
kiln-limit: no
standing: none

## Q5
question: What counts as "unlocked": what has a player done before Cade will take the plans?
suggested: Set up that camp once: the first time your pack unpacks into a camp, core marks you for that pack. Core sees the unpack itself, so nothing new is asked of Kiln
option: Crafted the pack once (Kiln's "crafted once" mark on a recipe: documented for tracked recipes only, from the next game start since core isn't baked, untried by us)
option: Built each piece yourself (the game's "build" count: core puts the pieces down, not you, so it likely never counts them; untried)
option: Nothing: any player can give Cade the plans
why: It decides what sets the mark, the unlock test, and what the player must have done before the plans topic shows.
kiln-limit: no for the suggestion (core's own `Unpack`); the two Kiln marks are untried (checked: Kiln item-blocks.md Tracking, `KnowledgeBlock` `Craft` with `TrackCrafted`, "from the next start, or from the first one when the mod is built with Kiln.Sdk", core's `KilnBake` false; modding\quests.md Objectives, `build` counts "placing it"; Kiln 0.2.0-dev.33.36)
standing: none

## Q6
question: Is the unlock (and Cade having the plans) per player or for the whole world, and should it stay when the pack's mod is off for a while?
suggested: Per character, kept in core's own world save beside the camps, so it stays when the pack's mod is off and is still there when it comes back. It doesn't follow your character to another world
option: For the whole world: once anyone has given Cade the plans, he remakes kits for every player
option: Kept by Kiln as game knowledge on your character: it follows you to other worlds, but a mod's knowledge is dropped by one start without that mod and doesn't come back
why: It decides where the mark is stored, whose topics show, and the save and mod-off tests.
kiln-limit: no (checked: Kiln services\npcs.md Lab row Q3, a mod's knowledge is dropped by a restart without the mod and stays lost; modding\quests.md, a quest's state stays in Kiln's world data and knowledge granted to a player travels with the character; core 1.2.1, kiln.log says when per-character values can't be kept on a world)
standing: legends-item-pipeline

## Q7
question: What should the quest with Cade be? You said "a sort of quest that hands him the blueprints".
suggested: Two talk topics, no journal entry. Once you're unlocked, Cade has "I've drawn up plans for my camp kit." His reply: "Leave them with me. Bring me five gold and I'll make you another." From then on he has "Make me a new camp kit." (Q8). Nothing to hand in but the talk. The server decides it all, solo and on a server alike. If you haven't rescued Cade yet, there's no one to give the plans to. The lead writes the lines; you see them on the approval card
option: A short journal quest, "Plans for Cade": one step, talk to Cade Hawthorn, with the game's quest popups (we've never run a journal quest in your game; Kiln has seen one in a real client joined to its lab)
option: The plans cost something to hand over: Cade takes the materials of one pack the first time, as the blueprints
why: It decides whether core ships a quest or only dialogue topics, the topics' conditions, the lines, and the talk steps.
kiln-limit: no for topics (checked: MODDING-LIMITS row 118, topics on game villagers proven, Living Legends M1, Kiln 31.33; Kiln npcs.md, a dialogue on a game NPC adds topics and keeps its own lines, one dialogue for several NPCs since 31.33). The journal option is untried by us (MODDING-LIMITS row 117 "Claimed"; services\quests.md, Tobin's journal seen in a client joined to Kiln's lab)
standing: kiln-limits-check-capability-index

## Q8
question: How does Cade make the new kit? Talk topics on a game villager are proven in your game; a recipe on his crafting screen hasn't been tried, and locking it until you've given him the plans needs a newer Kiln than core builds on.
suggested: A talk topic, "Make me a new camp kit.", shown only once he has your plans and you carry 5 Gold Coins. Picking it, core first checks the pack fits your bag: a full bag gets "Make room in your bag first." and nothing is taken; otherwise it takes 5 Gold Coins and puts the pack in your bag
option: A recipe on Cade's crafting screen (5 Gold Coins makes 1 pack), the way the game's Fisher sells for coins. Locked until he has your plans: core moves to Kiln's SDK 33.28 or newer, so core then refuses to load on any older Kiln for every player and server (a Kiln minimum raise: only with your yes)
option: The same recipe, unlocked for everyone from the start (no plans needed, no Kiln raise)
why: It decides whether core adds a dialogue with a code action or a recipe at the Carpenter's workshop, core's Kiln SDK, and the remake step.
kiln-limit: yes (checked: MODDING-LIMITS row 118, topics proven; a topic's action running core's code (`call`, `Quests.RegisterAction`) and Kiln's `take`/`item` actions from a topic are documented, untried by us (modding\quests.md Actions); Kiln item-blocks.md 404 to 456, a recipe at the Carpenter `0xbddd74e6`, "the workbench screen in a player's game is not checked yet", `Unlock` since 0.2.0-dev.33.28, not in Kiln.Sdk 33.4; release order row 22, villager-workshop recipes "not sure"; Kiln 0.2.0-dev.33.36) Offer: limit to the topic, hold the recipe for a proof build, or drop the remake
standing: kiln-limits-check-capability-index

## Q9
question: What does a new kit cost? You said 5 gold: that's the game's Gold Coins (stack 1000; the Fisher trader already sells for them). The game files list them as a Wetlands item, so a newer player near Cade may have none yet.
suggested: 5 Gold Coins, fixed. Living Livelihood can change the price when it comes
option: A price setting on the options page (1 to 100 Gold Coins, default 5)
option: Materials instead of coins: the pack's own recipe less a share, so an early player can pay
why: It decides the price fields core keeps, any setting, and what the remake step gives the player to pay with.
kiln-limit: no (checked: catalog item `Build_TerrainMaterial_T6_Wetlands_Gold_Coins` 0x995ab3e1, maxStack 1000, 145 Fisher-trader recipes take it; schedule row 34, "coins are game items")
standing: none

## Q10
question: When can you get a new kit from Cade: any time, or only when yours is lost? Core sees your bag and your camps, not your chests.
suggested: Any time, as many as you pay for. Core doesn't try to tell a lost kit from one in a chest. The pack's own mod still refuses a second camp while one is up (the proof says "You already have a camp set up."), and an old camp still standing stays yours to pack up
option: Only while you have no pack in your bag and no camp up (a pack left in a chest still counts as lost)
option: Only after a loss core saw (a camp dropped at a world start, a pack that couldn't be given), one kit per loss
why: It decides the topic's conditions, what core checks before taking the coins, and the second-remake test.
kiln-limit: no (checked: MODDING-LIMITS row 131, no call lists chests outside a base; Kiln services\items.md reads a player's own bag; core `Packs.Of`)
standing: none

## Q11
question: What switch and test commands should this have?
suggested: Its own core switch, "Cade remakes camp kits" (`remake`), off on new and existing worlds like every core system. Test commands, admin only: `legends test remake unlock [player name]` marks a player as having set up the camp (no pack placing needed), `legends test remake reset [player name]` takes the mark and Cade's plans back, and `legends test fill [player name]` fills a bag's empty slots for the full-bag steps. Coins come from `legends items give Build_TerrainMaterial_T6_Wetlands_Gold_Coins 5`. `legends camps` also lists packs owed and who has given Cade the plans. A world restart (Q1) can't be skipped; it's a real restart, not a wait
option: No switch of its own: it follows the pack's mod's switch
option: The switch and the unlock command only; the full bag is filled by hand in the test
why: It decides the switch name and default, the test-only commands the build must make, their offline tests, and the in-game steps.
kiln-limit: no (core's `legends switch` and `legends items give` exist; KILN-COMMANDS.md Living Legends section)
standing: living-legends-project-rules (every system starts off)

## Q12
question: Your rule is that tents can't be destroyed: in test.5 one torch swing broke the tent outside your base. How should test.6 protect a camp?
suggested: Core puts Kiln's god mode on every piece of every camp, tent, bag and fire, in and outside a base, and puts it back each time a piece loads in again (Kiln drops it when the piece unloads). test.6 gets its own step: you hit the tent, the bag and the fire with a torch and a weapon, in and outside your base. Kiln documents this for any entity but nobody has tried it on a placed thing, so the step is the proof. If a piece still breaks, the step fails and comes back to you before release
option: The same, and core also cancels every hit on a camp piece as it comes in. Kiln then makes every hit in the world, on every player and creature, wait one game step while core listens
option: Hold: a small proof build of the proof mod tries god mode first, and test.6 waits for it
option: Drop it from test.6: tents stay breakable in test.6 and the camp pack doesn't release until Kiln documents a way
why: It decides whether core holds god mode on the pieces (and puts it back on each load), whether it listens to every hit, and the new hit step with its PASS.
kiln-limit: yes (checked: Kiln services\combat.md, `Combat.SetInvulnerable(entity)` drops damage hits "per mod; ends when the mod unloads", lab-tested on a creature only; 31.32 notes, a hold on an entity that is gone is released, so it is set again on load; `EntityHurtEvent.Cancel()` is documented, and "while anything subscribes to EntityHurtEvent, Kiln holds every game hit one step"; whether a hit on a placed thing reaches either is not documented (the game hits a placed thing through its `Destructible` part, docs\re\combat.md `applyHitToEntity`); emf-lua-api.md, a placed thing gets health at its first hit and is removed at 0. Not tried by anyone on a prop. Kiln 0.2.0-dev.33.40, SDK 33.34) Offer: limit to what holds in the step, hold for a proof build, or drop
standing: no-native-plugins (no plugin of our own, only Kiln's API); kiln-limits-check-capability-index
big: yes

## Q13
question: If a piece of a camp is gone anyway (broken, or removed some way core didn't see), what should core do? In test.5 the bag and fire stayed, the Pack up prompt went with the tent, core still counted the camp, and only an admin's `legends camps pack` cleared it.
suggested: Each second, as now just after an unpack, core checks every camp a player is near. When a piece is gone, core takes up the pieces left, forgets the camp, and gives the pack back the way a pack-up does: it checks the bag first, and if the bag is full the pack is owed and comes back at your next join (the Q1 list). kiln.log names the piece that went, and you're told "Your camp lost its <piece>, so it was packed up for you." A test-only command takes a piece away without packing up, for its step, since god mode (Q12) should stop a torch
option: Forget the camp and take up what's left, but give no pack back: the pack is lost, as the tent was
option: No change: an admin's `legends camps pack` stays the only way to clear it
why: It decides whether core watches camps all the time (not only just after an unpack), a third way a pack becomes owed beside rules 4 and 7, a new line for the player, a test-only command and its step.
kiln-limit: no (checked: core PartsInGame.cs `PieceStands`, which uses `Build.Props` and says gone only when a player is near (Kiln lists only loaded props, services\build.md); seen working in test.5 step N, where the tent was gone and core's log had it. Kiln's `EntityLeaveLevelEvent` (services\gameplay.md) also fires when things unload, so it can't tell broken from out of range; not used)
standing: legends-item-pipeline (a camp of a mod that is off is lost; no pack owed for it)
big: yes

## Q14
question: Core's lines to the player go to chat, and with the server's text chat off you saw none of them. Where should they go?
suggested: Every line core shows a player about a camp (no room, too steep, full bag, the pack's mod's own "You already have a camp set up.", "is back in your bag", Q13's line) goes as one of Kiln's notices on the game's own HUD line under the +XP line. Kiln puts it in chat only for a player whose game can't show notices, and kiln.log has it either way. The steps say "the line under your XP says ..." in place of "chat says"; one step runs with the server's text chat off
option: Kiln's notice in the bottom right corner (the same notice, Kiln's own corner box, not the game's HUD)
option: Both: a notice and the chat line every time, so with text chat on you see it twice
option: Keep chat only, and CONTRACT.md tells server owners to turn text chat on
why: It decides how rules 2, 5 and 6 deliver their lines, the unpack refusals' delivery, and every step's PASS that now reads "chat says".
kiln-limit: yes (checked: Kiln services\chat.md, clients only show text chat with `enableTextChat` on; services\notices.md, `Notices.ShowAt(player, text, NoticePlace.GameLine, ...)` since 0.2.0-dev.31.35 with a chat fallback, and its "Not seen in a real game" list covers every path to a player; Kiln's corner toast drawn by a client mod (`Hud.Toast`) was seen in your game in the Landmarks 1.0.0-test.17 run; a server's notice (`Notices`), to the host or to a joined player, and the HUD line are untried. Core already calls `Notices.Show` for its test buffs) Offer: try it in test.6 with its own step, hold for a proof build, or drop (keep chat)
standing: release-test-setups (the chat-off step runs on the server; solo has its own chat)
big: yes

## Q15
question: Core's room check lets a camp go up next to things Kiln couldn't measure, on the idea that "the pack's ghost checked them". By a wall the pack's outline stayed blue and the game placed it, so the ghost checks nothing past the roll. What should core do with a thing it can't measure?
suggested: Core asks Kiln about each placed thing near a piece on its own. One whose size Kiln can't read, standing inside that piece's space, counts as in the way ("<its name> is in the way"); the rest are measured as now. The "ghost checked them" wording goes. Step P's PASS changes to what test.5 saw: by a wall the outline may stay blue, core refuses with "There's no room to unpack here." and the pack is back in your bag. No camp stands in a wall
option: Anything Kiln can't measure makes the answer "can't tell" and the camp is refused. In test.5, 23 room checks had something unmeasured nearby, so nearly every camp would be refused
option: Keep it as it is: a camp can go up into a thing Kiln couldn't measure (none has been seen to), written up
why: It decides `RoomFor`'s handling of unmeasured things (a per-thing check), the log wording, a new offline test, and step P's PASS.
kiln-limit: no for the per-thing check (checked: Kiln services\prop-geometry-and-attachments.md, an overlap query is incomplete when any loaded thing is unknown "wherever the prop stands", while `Build.PropColliderBounds(entity)` answers for one thing with `ColliderKnown`; in SDK 33.34; test.5 kiln-1.log, 23 "couldn't all be measured: a prop's parts could not be followed" lines; MODDING-LIMITS row 367, the pack's placing box: test.5 step P showed it doesn't hold the ghost back by a wall. Untried per thing)
standing: none
big: yes

## Q16
question: You want the whole camp to show as a ghost while you place the pack. Today only the roll shows. Should test.6 do it, or later?
suggested: Prove it in test.6 with the proof's stand-ins. The game draws a pack's own model as its ghost (you saw the roll in test.5 step J), so the proof's pack gets one model of the tent, bag and fire as they stand in the camp; core changes nothing. Its step: you place the pack and see the whole camp, turning with you. Lethargy 1.1's real kit then makes its pack model the same way. The game's box around that model also becomes the pack's own collision for the moment it stands before core swaps in the pieces
option: Later, in Lethargy 1.1 with the real kit's models: test.6 keeps the roll
option: Later, in core 1.4.0
why: It decides whether the proof mod changes in test.6 (rule 10 says it doesn't), the new model, and a placing step.
kiln-limit: no (checked: test.5 step J PASS, the pack's own model drawn while placing, seen in your game; Kiln modding\world-blocks.md, a prop with a model of its own collides as the box around its meshes unless `Collider` says otherwise. A ghost this big is untried, and a dedicated server draws none: the ghost is drawn by your game)
standing: none

## Q17
question: Outside a base, only core's Pack up shows on the tent, not the game's Pick up, and core's is a tap where the game's is a hold. In a base both show and both work. What should test.6 do?
suggested: Keep core's Pack up as the way to pack up outside a base, as a tap: Kiln's prompts have no hold. Step N's PASS changes to: in a base the game's Pick up works, outside it core's Pack up does. A Kiln ask for a hold on prompts is drafted for you to send or not
option: In a base, show only the game's Pick up (core adds its Pack up outside a base only), so the tent never has two prompts
option: Hold the camp pack until Kiln has a held prompt
why: It decides where core puts its prompt, step N's PASS, and whether a Kiln ask is drafted.
kiln-limit: yes (checked: Kiln modding\offers.md, `OfferOptions` has `Sequence` (the hand movement, `OfferSequences.Touch`), `RangeMeters`, `LowPriority`, `BuildMode`, `Reach` and `From`, and no hold, Kiln 0.2.0-dev.33.40; why the game's Pick up doesn't show outside a base isn't in Kiln's docs. Seen in test.5 steps L and N) Offer: limit to the tap, hold for Kiln, or drop the prompt
standing: living-legends-project-rules (ask before any outside send)

## Q18
question: A fern (Scatter Grassland Ripfern C) and a bush counted as in the way and refused two unpacks. Should plants block a camp?
suggested: No: the world's scattered plants (things named Scatter_, such as ferns, bushes and grass) don't count as in the way. They stay where they are, so one can poke through the tent's floor. Rocks (Destructible Resource Stone) and everything else still count
option: Only low plants pass (under 0.5 m by Kiln's box); bushes still block
option: Plants still block, as now
why: It decides which things the room check skips, an offline test, and a step on a ferny spot.
kiln-limit: no (checked: test.5 kiln-1.log 22:21, "Scatter Grassland Ripfern C is in the way" and "Scatter Grassland Above Bush is in the way"; 22:29 a "Destructible Resource Stone Grassland" refused correctly; Kiln gives no plant group for props (services\build.md filters), so the name is what tells them apart)
standing: none

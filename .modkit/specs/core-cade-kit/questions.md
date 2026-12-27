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

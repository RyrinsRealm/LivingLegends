# Question plan: Living Legends core 1.3.0 test.1 fixes: tent, item models, bread, hip

Thread core-1.3-fix. Written by the spec interviewer. A fix build: 5 questions. Ask in this order.

Asked for (Marshall, through the lead): "fix spec" after the in-game test of core 1.3.0-test.1 ended 5 pass, 17 fail
(`C:\Dev\Enshrouded\LivingLegends\.modkit\tests\1.3.0-test.1\RESULTS.md`). This spec fixes the four faults for core
1.3.0-test.2: still core 1.3.0, contract 1.5. The approved spec being fixed is
`C:\Dev\Enshrouded\_worktrees\LivingLegends-1.3-fix\.modkit\specs\core-1.3-parts\SPEC.md` (rules 5 to 17, 30, 32, Known Kiln
limits, steps A to V).

Read: the lead's `findings.md` in this folder (not redone), RESULTS.md, the parts SPEC.md, `core\Hip.cs`, `core\PartsInGame.cs`
(`HipHold`, `PelvisSlot = 3`), `core\Items.cs` (`ToKiln`, `Visual`), `core\ItemsInGame.cs`, `core\LivingLegends.csproj` and
`proof\LegendsItemsProof\LegendsItemsProof.csproj` (both on Kiln.Sdk 0.2.0-dev.33.4; the newest Kiln.Sdk on this PC is 33.16, so
a 33.34 or newer SDK isn't here yet), `C:\Dev\Enshrouded\LivingLanterns\LivingLanternsMod.cs` 19-23 (Lanterns 1.0.0-test.1 stays
off unless core has `items`, `item-models` and `hip-models`) and `Tracking\LanternTracking.cs` (it calls `Legends.Hip.Show` and
`Hide`).
Kiln checked (frostdev-ops/kiln main, newest release note 0.2.0-dev.33.35, copies in the lead's scratchpad
`C:\Users\Marshall Sisler\AppData\Local\Temp\claude\s\580176619392\scratchpad\kiln\`): content.md "Kitbash" (the `model`,
`visual` and `refs` keys; `equipment.visualEntity` is the hand, `overridePickupModels` the ground; a dropped item keeps the model
it was dropped with), modding_models.md "A new item with its own model" (cook `visual` step plus `refs`; status: "an overridden
weapon model renders", "still to check ... a crafted new item"), modding_item-blocks.md 32, 50 and 290 (`VisualBlock.Dropped`;
a tool keeps its starter's held model "until the look has a `Vfx`"; Kiln pickups' look and fall "in a player's game is not
checked yet"), player-body.md and modding_cosmetics.md "Parts in places of your own" (since 33.34, experimental KILNX037, "not
yet seen in a real game", mod API 0.2.79, `attach` takes `Pelvis`, saved with the character, lost once an older Kiln saves the
character), services_attachments.md ("An unavailable slot refuses the request, and losing the slot after activation ends the
relation"; point "rendering ... not yet checked in a game client"), modding_controlled-creatures.md (the slot lookup through
`GameTypes.Find("keen::AttachmentSlot")`), release notes 33.29 to 33.35 (nothing on item models, pickups or attachments after
33.28). EnshroudedModKit `docs\kiln-capability-index.md` (attachments, creature-attachments, decisions) and
`docs\kiln-update-33.28.md`. `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` rows 328 to 332.

Standing answers (project memory has no standing-rule ids, so the memory file names are used, as before):
kiln-limits-check-capability-index (say "documented, not seen in a client", never "no way"), legends-item-pipeline (a mod
turned off or refused loses its placed things on a world; GUIDs are in saves), living-legends-project-rules (back up the world
before a test; no workarounds), release-test-setups (every test is solo and on the dedicated server; not asked),
release-order-source (no dates). None of them answers a question below.

Settled and not asked (the lead's, checked against the code and docs):
- The tent: a prop with a `Model` of its own goes to Kiln with no `Visual.Like` (world-blocks.md "What it starts from": with
  only `Visual.Model` a plain game prop for `Placement.On` brings the rest). Lanterns' hip prop and the proof bedroll go the same
  way. The offline test checks `Visual.Like` is null, which the old collider test never did.
- The proof bread starts from `Food_T3_dish_grain_baked_FlatBread`, keeping its GUID (no world ever registered it, so no save
  has it). The bread's model in the hand stays a recorded finding, as before (a food holds nothing in the game's hand).
- Core reads `NewContent.Definitions()`: `legends items` and the load log say `registered` only when a world has the item, and
  name Kiln's problem otherwise.
- Before the owner is called, the lead reads kiln.log on the server and the PC: no `refused`, `not registered in the ... world`
  or `not found` lines. A load fault never reaches his test.
- The hip keeps its API (`Legends.Hip.Show` / `Hide`, the same lines), so Lanterns 1.0.0-test.1 needs no change whatever Q3
  picks. Core logs why Kiln ended a hip relation, so a failure says which of attachments.md's reasons it was.
- Core 1.3.0-test.2; the proof mod moves to its next test number (0.2.0-test.10). Only the failing parts and steps change.

## Q1
question: The proof lantern showed as the game's torch in your hand and on the ground, because core only gave Kiln the model for the "equipment" field. How should core give an item its own model in the hand and on the ground?
suggested: Keep items where they are (Kiln's item content, same GUIDs) and also give Kiln the hand look and the ground model by name: the mod's own cook makes a copy of the starter item's hand template with our model in it, and core points the item's hand and ground fields at it. Held for test.2's steps B, C and S, which are the proof
option: Move items that have a model to Kiln's item blocks (model, ground model and a glow of their own). They get new ids, so this is only safe for items no save has yet: an item already in saves that gains a model later would lose its stacks
option: Take item models out of 1.3.0. Lanterns 1.0 then stays off, because it asks core for item models
why: It decides which Kiln fields core fills for an item, whether item ids change, and what steps B, C and S check.
kiln-limit: yes (checked: content.md "Kitbash", `refs` sets "any reference field by path", `equipment.visualEntity` is "the template the server spawns in the hand", `overridePickupModels` "the item lying on the ground"; modding_models.md "A new item with its own model", documented, and "a crafted new item" is still to check in a client; modding_item-blocks.md 50, a tool keeps its starter's held model until the look has a `Vfx`; Kiln.Content `ItemDefinition.Model` "sets the equipment model only", SDK 33.4; nothing newer in release notes 33.29 to 33.35. Documented, not seen in a client.) Offer: limit 1.3.0 to what shows in test.2, hold for test.2 as the proof, or drop item models
standing: none

## Q2
question: The dropped lantern couldn't be picked up, though the "E Loot" prompt showed. No log line or Kiln page explains it. How should the next test find the cause?
suggested: Two extra drops beside the proof lantern in step C: the game's own torch dropped with the same test command (`legends test drop` takes a game item's name too), and the proof lantern dropped from your bag the game's way. If the game's torch can't be picked up either, it's Kiln's test drop, not our item; if only ours fails, it's our item. Either way the step records which, and a fault in our item goes back to you before release
option: Only the game's torch through the same command, no drop from the bag
option: Leave pick-up out of 1.3.0: step C checks only the look on the ground
why: It decides whether `legends test drop` must take game item names, and which drops step C (and S solo) asks for.
kiln-limit: yes (checked: modding_item-blocks.md 290, Kiln's pickups (`Spawn.Item`) are read back on the server, "how they look and fall in a player's game is not checked yet"; content.md, "a dropped item keeps the model it was dropped with"; RESULTS.md step S screenshot shows the prompt. Untried.) Offer: limit to the look on the ground, hold for test.2's comparison drops, or drop the pick-up check
standing: none

## Q3
question: Nothing showed at your hip. Kiln dropped core's first hold at once and the lantern was left lying where it spawned. Core used Kiln's attachments with a guessed slot number. Which way should the hip go?
suggested: Both in test.2, so one test settles it. Core keeps Kiln's attachments, now finding the pelvis slot by its name and logging why Kiln ends a hold, so core still works on every Kiln. The test-only proof mod also tries Kiln's newer "places of your own" (a part on the pelvis joint, like Hands-Free Lantern's belt lantern) on its own, as a second hip step. The proof is never released, so no player's Kiln matters. If only the places route shows, core's move to it comes back to you before release, with its costs below
option: Only Kiln's attachments, slot found by name. Works with the Kiln that core 1.3.0 already needs. Weak point: Kiln says drawing at a point "is not yet checked in a game client", and the first try already failed
option: Move core to "places of your own" now. It's built for this: it follows the character's animation, size and death, everyone sees it, also who joins later, and no loose prop is ever left in the world. Costs: core's Kiln SDK goes from 33.4 to 33.34 or newer, so core 1.3.0 won't load on an older Kiln for any player or server, and every Living mod stays off there too, which can lose their placed beds and props on that world. It's saved with the character: if a character later visits a world with an older Kiln, that Kiln saves the look without it (and without other mods' body changes). Needs the dedicated server on 33.34 or newer (Q4)
option: Take the hip out of 1.3.0. Lanterns 1.0 then stays off, because it asks core for hip models
why: It decides what `Legends.Hip` uses inside, which Kiln core needs, whether the proof mod moves to a newer SDK, and the hip steps D to F and T.
kiln-limit: yes (checked: services_attachments.md, point attachments need a live initialized slot, "losing the slot after activation ends the relation", rendering at a point "not yet checked in a game client"; modding_controlled-creatures.md, the slot is looked up with `GameTypes.Find("keen::AttachmentSlot")`, "a direct cast assumes the two numberings agree"; player-body.md and modding_cosmetics.md "Parts in places of your own": since 0.2.0-dev.33.34, experimental KILNX037, "not yet seen in a real game", mod API 0.2.79, older Kilns refuse a mod built with it, `attach` takes `Pelvis`, saved with the character, "A Kiln before 0.2.0-dev.33.34 does lose it"; Hands-Free Lantern, Nexus 235, ShroudForge, single player, draws a belt lantern on the character. Both routes documented, neither seen in a client.) Offer: limit to one route, hold both for test.2 as the proof, or drop the hip
standing: kiln-limits-check-capability-index (both routes are named as documented, not seen in a client)

## Q4
question: Your dedicated server runs Kiln 0.2.0-dev.33.16 and your PC 33.35. None of the four faults came from that, but the next test does depend on it. Update the server's Kiln for test.2?
suggested: Yes, to the same Kiln as your PC, with the server stopped and its world backed up first, then the backup checked. Needed if Q3 tries the places route (33.34 or newer on the server and every player), and it means the server test runs on the Kiln players have. I only do it after your yes on a card
option: Test as is on 33.16. The places route (Q3) then can't be tried on the server, only solo
option: Update both the server and the PC to the newest Kiln there is when test.2 starts
why: It decides which Kiln the test steps run on and whether the places route can be tested on the server at all.
kiln-limit: no (checked: findings.md, the same faults on 33.16 and 33.35; player-body.md, places need 33.34 on the server and every player, and a character saved by an older Kiln loses them, so the server isn't taken back to 33.16 after; release notes 33.29 to 33.35 list fixes for servers and mod items, none that the server's older Kiln needs to keep)
standing: none

## Q5
question: Test.2 is the build that becomes core 1.3.0. Should its test run every step again, or only the 17 that failed?
suggested: Every step again, the 5 that passed (F, N, O, P, Q) word for word as before. The fix changes how items and props go to Kiln, which N's recipes use, and F's hip off goes with the new hip. Steps N to Q take a few minutes
option: Only the failed steps and F (it belongs with the hip)
option: Only the failed steps
why: It decides which steps the spec lists for test.2 and whether the passes of test.1 count for the release.
kiln-limit: no
standing: none

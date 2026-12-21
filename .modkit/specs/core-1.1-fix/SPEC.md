# Living Legends core 1.1.0-test.2 stand-in on joined players and honest missing-mod text

## What it is
The second test build of core 1.1.0. It fixes the two failures of 1.1.0-test.1. The stand-in mod `items-test` was registered only on the server, so a joined player saw "Missing mod item". Now a test switch saved on each PC makes core register the stand-in at load, the same way real add-ons register. Core's texts stop promising that chest stacks are never lost, because Kiln loses a turned-off mod's chest stacks and placed things on a self-hosted world. This spec changes Rules 12 and 14 of `.modkit\specs\core-1.1-items\SPEC.md`. Everything else in that spec still holds.

## Rules
1. Test switch (Q1): `LegendsConfig` gets `TestItems` (file key `testItems`), a bool that is false by default. It has a `[Comment]` ("Test only: registers the stand-in mod items-test at the next start of this game or server.") and no `[Synced]`. Each PC keeps its own value: the dedicated server's file, the host's file and each joined game's file.
2. `legends test items on|off` (Admin, Q1) works on every side, including while core is idle (a joined game, or no world yet). It never registers anything while the game runs. Its logic is `static (bool On, string Answer) LivingLegendsMod.TestItemsSwitch(bool on, string text)`. The text is trimmed and case doesn't matter. The answers are exactly:
   - `on` when off: `items: test switch on; the stand-in items-test registers at the next start of this game or server`
   - `on` when on: `items: test switch already on`
   - `off` when on: `items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)`
   - `off` when off: `items: test switch already off`
   - anything else: `legends test items on|off`, and the switch doesn't change

   The command sets `TestItems` and calls `Save()`. If `LastWriteError` isn't null afterwards, it answers `items: test switch not saved: <LastWriteError>`. Otherwise it gives the answer above. Every answer is also logged. The command's Description says the switch takes effect at the next start ("next start").
3. At load (Q1): in `OnLoad`, after `ConnectItems();`, if `TestItems` is on, core logs `items: stand-in items-test registered at load (test switch on)`. It then calls `static IReadOnlyList<string> LivingLegendsMod.RegisterStandIn(ItemPipeline items)` with `Legends.Items` and logs each line it returns. `RegisterStandIn` registers the same three things as 1.1.0-test.1, with the same GUIDs, names and texts:
   - `LegendsTest_Bundle` ("Test Bundle", like `Material_T1_Twigs`)
   - `LegendsTest_Bundle_Recipe` at `hand` (2 Twigs to 1 bundle, no switch)
   - `LegendsTest_Copy`, which reuses the bundle's GUID and is refused

   It returns the three pipeline messages in that order. `AddItemsStandIn` and the runtime registration are removed. With the switch off, nothing of the stand-in registers. This replaces Rule 14 of the core 1.1.0 spec.
4. Joined games (Q1): a joined game whose own switch is on has the stand-in in its registry from load. Its Test Bundle shows its name and the Twigs picture, and its recipe can be crafted at the hand menu. Its page still shows the host's `Items:` count. A joined game with the switch off sees the server's stand-in as "Missing mod item", which is what Kiln does for any mod the player lacks.
5. Honest texts (Q2), written by the build:
   - CHANGELOG.md [Unreleased], replacing the "never lost" sentence: stacks in your bag wait as "[Missing: ...]" when a mod is taken out and come back with it. On a world you host yourself, stacks in chests and placed things (a bed) of a mod you turn off are lost for good, so keep a Living mod installed while its things are in chests or placed. This is a Kiln limit and has been reported.
   - `core\package\README.md` (the player README) stays in line with the CHANGELOG. Its items line drops "so your stacks are kept" and gives the same warning, naming chests and placed things.
   - `core\WhatsNewNotes.cs` keeps its text and Version with one change (owner, 2026-12-20): the first 1.1.0 line drops "so your stacks are kept", and a line says that on a world you host yourself a turned-off mod's chest stacks and placed things are lost (a Kiln limit, reported). Only the "what does this mod do" intro stays out of the game (board, EnshroudedModKit PR 52).
   - `integration\CONTRACT.md` replaces "saved stacks never go missing" with a warning for mod makers. It names chests and placed blocks and says what is kept: bag stacks as `[Missing: ...]`. `integration\module-template.md` gets the same warning beside `new ItemSpec`. `dist\module-integration-brief.md` follows CONTRACT.md.
6. Where it happens (Q5, owner 2026-12-20: no dedicated-server check this time): the texts say "on a world you host yourself". A dedicated server is untried and the texts say nothing about it.
7. No warning code (Q3): core adds no missing-mod warning on the page or in kiln.log. Kiln's own `missing content:` line stays the record.
8. Release (Q4): core 1.1.0 (with Larder 1.3.1) releases once 1.1.0-test.2's steps pass, with the limit stated as in Rule 5. The self-hosted missing-mod steps stay on the sheet as Kiln-limit checks. PASS is the bag stacks kept and back. The lead records what the chest and the bed did, so a Kiln fix shows the day it lands. This replaces Rule 12 of the core 1.1.0 spec.
9. Commands file (house rule): `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` changes in the same change as the command. The `legends test items on|off` row says it saves `testItems` on the PC it runs on, that the stand-in registers at the next start, and lists the answers and the load line. It no longer says "in memory".
10. Version (lead): `1.1.0-test.2`, contract stays `1.3`. `legends contract` still answers `contract: 1.3; items: yes`.
11. Player guide (board, EnshroudedModKit PR 52): `core\package\README.md` gets a `## Player guide` section in the shape of `docs/examples/player-guide-1.3.0.md` on EnshroudedModKit main: player words, no code terms (no API, type or field names, no GUIDs), short numbered sections. It holds a section whose heading is tagged `1.1.0` ("Items from Living mods (1.1.0)") saying, in player words: Living mods' items and recipes come through Living Legends and the page shows how many; take a mod out and its stacks in your bag wait as [Missing: ...] until you put it back; on a world you host yourself, a turned-off mod's stacks in chests and its placed things are lost for good, so keep the mod installed while its things are in chests or placed (a Kiln limit, reported). The guide says where the options are and lists the player commands (`legends items`). The guide lives in the README and on Nexus only (Publisher copies it); nothing in game explains the mod.
12. Options page name (board, PR 52): the README and guide text this spec touches call the page's home the Insert menu (Kiln's menu), with F8 as the shortcut: "the Living Legends page in the Insert menu (Kiln's menu; F8 opens it too)". The README's "What it does" line about the page changes to that. The F8 binding doesn't change.
13. Release zip (board naming rule, PR 52): the release zip is `LivingLegends-<version>.zip` (PascalCase; for this build `LivingLegends-1.1.0-test.2.zip`). Kiln.Sdk 0.2.0-dev.33.4's KilnPack names its zip `$(KilnResolvedModId)-$(KilnResolvedModVersion).zip` (`_KilnReleaseFile` in `Kiln.Mod.targets`), so `core\LivingLegends.csproj` adds a target that runs after KilnPack (`AfterTargets="KilnPack"`) and copies `$(_KilnReleaseFile)` to `bin\<config>\LivingLegends-$(KilnResolvedModVersion).zip`, then deletes the lower-case zip, so only the PascalCase one is left. The contents are the same: the `.kiln` inside keeps the mod id's name (`living-legends-<version>.kiln`), and the mod id `living-legends` never changes. The csproj's header comment and `CONTRIBUTING.md`'s core pack line (line 18) name `bin\Debug\LivingLegends-<version>.zip`.
14. API (board rule 9, PR 52): nothing is added to the API add-ons see. `integration\api-surface.json` stays as it is; the test switch is a config entry, and `TestItemsSwitch` and `RegisterStandIn` are core's own (not public) members.
15. Versions are x.y.z: the spec, the CHANGELOG and the guide write 1.1.0 and 1.1.0-test.2, never "1.1".
16. Merging (board, PR 52): the build pushes to its own branch; the merge to main waits for Marshall to look at the PR and OK it.
17. After the sheet, the lead updates the core 1.1.0 rows of `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` with what steps E to G showed.

## Known Kiln limits
- A turned-off mod's stacks in chests, and its placed things (a bed), are lost on a self-hosted world (1.1.0-test.1 steps J and K, Kiln 0.2.0-dev.33.19; release notes 0.2.0-dev.32.36 line 15 call chests a "separate follow-up"). Core can't fix it. Texts state it (Q2), and core releases with it stated (Q4). The Kiln issue draft `KILN-ASK-chest-placeholders.md` waits for Marshall's OK on a card.
- On a dedicated server, chests and placed things of a missing mod are untried. Kiln's notes only say servers keep carried stacks. Not checked in this test (owner, 2026-12-20).
- An item registered at run time never reaches a joined game of a `"clients": "mod"` mod. Only `"clients": "kiln"` mods' definitions are synced, and registering in a running client world is documented as too late (`services\content.md` "Client worlds"). That is why the stand-in registers at load and needs a restart on each side (Q1).
- Whether a `[Synced]` value reaches a joining game before its item registry loads is not documented, so the switch is per PC and not sent from the server (Q1).

## Out of scope
- A missing-mod warning on the page or in kiln.log (Q3).
- Any workaround for the chest loss (not storable items, moving stacks out of chests).
- Posting the Kiln issue (Marshall's card).
- Any other change to `core\WhatsNewNotes.cs` or the in-game What's new window.
- New public API beyond what `integration\api-surface.json` lists.
- Larder 1.3.1's move to the pipeline (its own thread, larder-1.3.1).
- Steps A, B and E to I of 1.1.0-test.1 passed and aren't run again, except where a step below needs the same setup.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- TestSwitchIsSavedPerPc: `LegendsConfig.TestItems` is a bool, false by default, with a `[Comment]` and no `[Synced]` (Rule 1)
- TestSwitchAnswers: `TestItemsSwitch` gives the exact answers and new state for on, off, already on, already off, mixed case and spaces, and anything else (Rule 2)
- TestCommandRegistersNothing: `legends test items` is Admin, its Description has "on|off" and "next start", and its body calls `TestItemsSwitch(`, `Save()` and reads `LastWriteError`. It registers nothing and has no idle check. `AddItemsStandIn` is gone (Rules 2, 3)
- StandInRegistersAtLoad: `RegisterStandIn` on an `ItemPipeline` with fake senders sends the bundle (GUID, name, Twigs base, "Test Bundle") and its hand recipe. It returns the registered lines for both and the copy's refusal naming the bundle's GUID (Rule 3)
- OnLoadRegistersStandInWhenOn: `OnLoad` calls `RegisterStandIn(Legends.Items)` after `ConnectItems();`, guarded by `TestItems`, and core logs `items: stand-in items-test registered at load (test switch on)` (Rule 3)
- DocsWarnAboutChestsAndPlacedThings: CHANGELOG [Unreleased] has no "never lost" and names `[Missing: ...]`, chests, placed things and Kiln. The package README drops "so your stacks are kept" and names chests and placed things. CONTRACT.md and the brief have no "never go missing" and name chests and placed. The module template names chests and placed (Rules 5, 6)
- PlayerGuideCovers110: the package README has `## Player guide`, a heading in it tagged `1.1.0`, and the guide names `[Missing: ...]`, chests, placed things, the Insert menu and `legends items`, with no code terms (`Legends.`, `ItemSpec`, `RecipeSpec`, `BedSpec`, `GUID`, `api-surface`) (Rules 11, 12)
- ReleaseZipIsPascalCase: `core\LivingLegends.csproj` has a target with `AfterTargets="KilnPack"` that writes `LivingLegends-$(KilnResolvedModVersion).zip` from `$(_KilnReleaseFile)`; its header comment and CONTRIBUTING.md name `LivingLegends-<version>.zip` and not `living-legends-<version>.zip` (Rule 13)
- ApiSurfaceUnchanged: `integration\api-surface.json` names none of `TestItems`, `TestItemsSwitch` or `RegisterStandIn`, and `TestItemsSwitch` and `RegisterStandIn` aren't public (Rule 14)
- WhatsNewKeepsItsTextButDropsTheStacksPromise: What's new no longer says "so your stacks are kept", keeps the openings of its two 1.1.0 lines, and names chests
- KilnCommandsDescribeTestSwitch: the `legends test items` row of KILN-COMMANDS.md says "next start" and `testItems`, and not "in memory" (Rule 9)
- VersionIsTest2: core is `1.1.0-test.2` and the contract `1.3` (Rule 10)

### In game
- Load: the server's and the client's kiln.log show living-legends 1.1.0-test.2 and Faults 0. The test zip in `C:\Dev\Enshrouded\_staging` is `LivingLegends-1.1.0-test.2.zip`, installed on the client through the Kiln launcher.
- `legends contract` answers `contract: 1.3; items: yes`.
- `legends test items on` (switch off) answers and logs `items: test switch on; the stand-in items-test registers at the next start of this game or server`. Again, it answers `items: test switch already on`.
- After a restart with the switch on, kiln.log has `items: stand-in items-test registered at load (test switch on)`, then `items: items-test:LegendsTest_Bundle registered 0x`, `items: items-test:LegendsTest_Bundle_Recipe registered 0x` and `items: items-test:LegendsTest_Copy refused:` naming the bundle's GUID.
- On a joined game whose switch is on, kiln.log has the same load lines. It has no `the game asked the client world's registry for item 0x` line for the bundle's id.
- `legends test items off` answers and logs `items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)`.
- Missing-mod checks: the server's or game's kiln.log has `missing content:` naming `legends-items-proof:LegendsProof_SpoiledThing` while the proof mod is off.

### Your steps
A. Server switch. <lead> fires this on the server: `legends test items on`; then the lead restarts the dedicated server: stops its own enshrouded_server.exe (C:\Games\Steam\steamapps\common\EnshroudedServer) and starts it again. PASS: the answer is `items: test switch on; the stand-in items-test registers at the next start of this game or server`, and after the restart the server's kiln.log has `items: stand-in items-test registered at load (test switch on)` and the three `items-test` lines.
B. Your game's switch. Join the server. <lead> fires this in your game: `legends test items on`. Then quit to the desktop, start the game and join the server again. PASS: your game answers `items: test switch on; ...`, and after the restart your kiln.log has `items: stand-in items-test registered at load (test switch on)`.
C. The bundle on a joined game. Open the Living Legends page in the Insert menu (F8 opens it too). <lead> fires this on the server: `legends items give items-test:LegendsTest_Bundle 5 <your character>`. PASS: the page reads `Items: 3 from 2 mods`, and 5 Test Bundle are in your bag with the Twigs picture and the name and text on hover. Take a screenshot of the slot and its hover.
D. Craft it by hand. <lead> fires this on the server: `legends items give Material_T1_Twigs 4 <your character>`; then you open your crafting menu and craft one Test Bundle. PASS: the recipe is listed, takes 2 Twigs, and you now have 6 Test Bundle.
E. Self-hosted stacks to keep. Quit the server and open your own world. <lead> fires this in your game: `legends items give legends-items-proof:LegendsProof_SpoiledThing 4`, then `legends items give legends-items-proof:proof-bed`; then you put 2 Proof Spoiled Thing in a chest inside your base and place the Proof Bed there. PASS: the chest holds 2, your bag 2, and the bed stands.
F. Self-hosted without the proof mod (Kiln-limit check). Quit to the desktop, turn legends-items-proof off in the Kiln launcher, start the game and open the same world. No command: the game's start without the mod is the thing under test. PASS: kiln.log has `missing content:` naming LegendsProof_SpoiledThing, and your bag holds 2 `[Missing: ...]`. The lead notes what the chest holds and whether the bed stands (an empty chest or an unplaced bed is the known Kiln limit, not a FAIL). Take a screenshot of the bag, the chest and the bed's spot.
G. The proof mod comes back (Kiln-limit check). Quit to the desktop, turn legends-items-proof on in the Kiln launcher, start the game and open the same world. No command: the game's start with the mod back is the thing under test. PASS: your bag holds 2 Proof Spoiled Thing with the name and purple picture back. The lead notes what the chest holds and whether the bed stands.
H. Switches off. <lead> fires this in your game: `legends test items off`; then on the server: `legends test items off`. PASS: both answer `items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)`.

# Question plan: Living Legends core 1.1.0-test.2 stand-in on joined players and honest missing-mod text

Thread core-1.1-fix. Written by the spec interviewer, 2026-12-20. Ask in this order.
Asked for (Marshall, 2026-12-20): fix the stand-in, draft a Kiln issue, and use the lead's picks. Comes from the 1.1.0-test.1 sheet (`.modkit\tests\1.1.0-test.1\RESULTS.md`): C and D failed (the stand-in exists only on the server), J and K failed (Kiln loses a turned-off mod's chest stacks and placed bed on a self-hosted world).
Kiln docs checked (Kiln 0.2.0-dev.33.19 docs): `_toolchain\docs\repo-docs\services\content.md` ("New items and recipes", "Lifecycle", "Client worlds: before the first step", "Missing content: placeholders"); `repo-docs\sync.md` ("Content sync"; `@definitions` only for mods with `"clients": "kiln"`); `repo-docs\config.md` (`[Synced]`, server locks); `repo-docs\release-notes\0.2.0-dev.32.36.md` line 15 (chests on self-hosted worlds "still need a separate follow-up"; dedicated servers "were already unaffected" for carried stacks); `C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md` (Legends core 1.1 rows).
Code read: core\ItemsInGame.cs (the stand-in registers from the `legends test items` command, at run time, only where the command runs; the command answers Idle on a joined game), core\LivingLegends.csproj (`KilnClients` is `mod`, so Kiln's content sync never sends core's definitions to joiners), core\LegendsConfig.cs and LivingLegendsMod.cs (`Config.Register` runs in OnLoad, so a PC-local setting is readable there), CHANGELOG.md line 21, integration\CONTRACT.md line 134, the core-1.1-items SPEC.md (Rules 12 and 14).
Standing answers: legends-item-pipeline (don't promise "stacks are never lost" for chests or placed things until Kiln changes; a Kiln ask needs Marshall's OK on a card), larder-1-3-1-core-tandem (core 1.1.0 and Larder 1.3.1 release together).
Settled and not asked: version 1.1.0-test.2, contract stays 1.3 (lead); the Kiln issue draft `KILN-ASK-chest-placeholders.md` goes to Marshall on a card, not through this spec; steps A, B and E to I passed and stay on the sheet as they are; offline tests first.

## Q1
question: The Test Bundle only exists on the server, so a joined player sees "Missing mod item". How should the stand-in reach every side?
suggested: A test switch saved on each PC: `legends test items on` saves it in core's own settings on the PC it runs on (server, host or joined game, even while core is idle there) and answers that it takes effect at the next start; at the next start core registers the stand-in in its OnLoad, like a real add-on. `legends test items off` clears it for the next start. The lead turns it on on the server and on the joined game, and both restart.
option: Move the stand-in out of core into the test-only mod `legends-items-proof` (it registers in that mod's OnLoad on both sides) and drop `legends test items`
option: The server sets a flag that is sent to joiners ([Synced] or the world's settings), and the stand-in registers on a joined game at its next join (hold for a proof build: see kiln-limit)
option: Keep the command at run time and push the stand-in to joined games while they play (hold for a proof build: see kiln-limit)
why: It decides whether the fix is a saved setting read at load (the route the proof mod's items already passed on a joined game) or a new route Kiln hasn't shown working, and it changes `legends test items` and Rule 14.
kiln-limit: no for the suggested answer and the proof-mod option (checked: content.md "Lifecycle" and "Client worlds": definitions made in OnLoad go into every world, server and client, when its item registry loads; proven on a joined game by steps E and F; config.md: `Config.Register` in OnLoad, a setting without `[Synced]` stays the PC's own). yes for the third and fourth options: sync.md sends `@definitions` only for mods with `"clients": "kiln"` and core is `mod`; whether a `[Synced]` value reaches a joining game before its client world's registry loads is not documented; content.md "Client worlds" says registering in a running client world is too late (`apply_armor` faulted on a held item). So those two need a proof build or get dropped.
standing: none

## Q2
question: Kiln loses a turned-off mod's chest stacks and its placed things on a self-hosted world. What should core's CHANGELOG, README and the mod-maker docs say?
suggested: Say it plainly. CHANGELOG line 21 becomes: stacks in your bag wait as "[Missing: ...]" and come back with the mod; on a world you host yourself, stacks in chests and placed things (a bed) of a mod you turn off are lost for good, so keep a Living mod installed while its things are in chests or placed; this is a Kiln limit and has been reported. `integration\CONTRACT.md` (line 134) and `integration\module-template.md` get the same warning for mod makers, naming chests and placed blocks.
option: Only the mod-maker docs warn; the CHANGELOG just drops the "never lost" promise without explaining
option: Also tell mod makers to keep their items out of chests (for example, not storable) until Kiln fixes it
why: The current line 21 promises something the test showed false, and Lethargy's tent and bedroll and Larder's spoiled food in chests are exactly what would be lost.
kiln-limit: yes (checked: RESULTS.md steps J and K on Kiln 0.2.0-dev.33.19; release notes 0.2.0-dev.32.36 line 15). The spec states the limit; the fix is Kiln's (the ask waits for Marshall's OK). Offered: limit the spec (state it, as suggested), hold for a proof build, or drop the promise only.
standing: legends-item-pipeline (don't promise "stacks are never lost" for chests or placed things until Kiln changes), so keeping the promise is not offered

## Q3
question: Should core also do something itself when a Living mod with items is missing, such as a warning on the Living Legends page and in kiln.log naming the mod?
suggested: No, docs only for now. By the time core could warn, the world has already loaded the save and the chest stacks are gone, so a warning can't save them; Kiln already logs `missing content:` with every missing item.
option: Yes: at world ready core reads Kiln's placeholder list and shows "Missing: <mod> (N items). Bag stacks are kept; chest stacks and placed things may be lost" on the page and in kiln.log (hold for a proof build: see kiln-limit)
why: A warning adds a code path, offline tests and in-game steps, but it would tell a player why a chest is empty.
kiln-limit: yes for the warning option (checked: content.md "Missing content": `NewContent.Placeholders()` is documented but no mod has called it in a game; the placeholders are made about 10 s before the save is read, so the loss happens before a page could show). Offered: docs only (limit the spec), hold the warning for a proof build, or drop it.
standing: none

## Q4
question: Core 1.1.0's spec says it isn't released until steps H to K pass, and J and K failed because of Kiln. What happens to the release now?
suggested: Release 1.1.0 with the limit stated (Q2) once 1.1.0-test.2 passes. J and K stay on the next sheet as Kiln-limit checks: PASS is the bag stacks kept and back, and the lead notes what the chest and the bed did, so a Kiln fix shows the day it lands. Rule 12 of the 1.1 spec changes to say so.
option: Hold 1.1.0 (and Larder 1.3.1 with it) until Kiln keeps chest stacks and placed things
option: Release, and drop J and K from the sheet
why: Larder 1.3.1 releases with core, and Lethargy's kit waits on core. Larder 1.3's spoiled items are already registered by Larder itself, so moving them to core doesn't make the chest loss worse than it is today.
kiln-limit: yes (same limit as Q2; checked RESULTS.md J and K). Offered: limit the spec (release with it stated), hold for Kiln, or drop the steps.
standing: larder-1-3-1-core-tandem (core 1.1.0 and Larder 1.3.1 release together, so holding one holds both)

## Q5
question: Kiln's notes say dedicated servers keep a missing mod's carried stacks; nobody has tried chests or a placed bed there. Should the next sheet also run J and K on the dedicated server?
suggested: Yes, once: with the proof mod taken out of the server's `kiln\mods` only, check the chest, the bag and the placed bed after a server restart, then put it back. The answer decides whether the CHANGELOG says "on a world you host yourself" or "on any world".
option: No, self-hosted only; the CHANGELOG warns for every world to be safe
why: Most players of the Living mods on a server would lose nothing if servers keep chests, and the Kiln ask is sharper if it says where it happens.
kiln-limit: yes (checked: release notes 0.2.0-dev.32.36 line 15 say only that dedicated servers were unaffected for carried stacks; chests and placed blocks on a server are untried). Offered: hold for this check on the next sheet (suggested), limit the spec to "any world", or drop it.
standing: none

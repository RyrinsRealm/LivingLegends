# Living Legends Core 1.0.4 Per-mod intensity

## What it is
Each Living mod gets its own Intensity dropdown on the Living Legends page: Linked, Gentle, Normal or Harsh. A mod set to Linked follows the shared intensity at the top of the page, and a "Link every mod" button links them all. The shared intensity is now saved per world, and Off leaves the page because each mod has its own on/off switch.

## Rules
1. Each mod's step is Linked, Gentle, Normal or Harsh. The mod saves it in its own per-world settings. Core draws the dropdown and saves only the shared step. (Q1, Q2)
2. Linked is one more choice in the mod's Intensity dropdown, not a separate tick box. A linked mod uses the shared step. A mod with no intensity setting of its own (built for contract 1.0 or 1.1) also gets the shared step. (Q2, Q8)
3. A "Link every mod" button under the shared dropdown links every mod at once. There is no unlink-all. Picking a step in one mod afterwards unlinks that mod only. A mod that is already Linked is not written again. (Q3)
4. The shared step is saved per world (`Config.RegisterWorld`, in a new `LegendsWorldConfig`). The first time a world opens on 1.0.4, the old PC (or server) value is copied into it once, and a world already copied is never overwritten. Hosting a second world without restarting the game stays out of the steps (see Known Kiln limits). (Q4)
5. A mod that has never picked a step starts on its own Normal. A world that already saved a step keeps it. Loading, reading and drawing write nothing. (Q5, series rule: new systems start off on existing worlds)
6. Off leaves the page, the welcome and the console: the shared dropdown and every mod's dropdown show only Gentle, Normal and Harsh (plus Linked for a mod). Turning a mod off stays its own switch. The shared step starts at Normal. A saved Off (from 1.0.3 or older) reads as Normal and isn't rewritten until the player picks a step. `Intensity.Off` stays in the enum, still 0, so mods built for 1.0 and 1.1 still load. With no core running, `Legends.Intensity` stays Off as before. (Q6)
7. When the shared step changes, core tells every mod at once, through `Legends.IntensityChanged`, with the new step. Setting the step it already has, or a refused value, tells nobody. (Q7)
8. `Legends.Intensity` keeps meaning the shared step. `Legends.IntensityOf(modId)` gives a mod its own step, or the shared one when it is linked. This is contract 1.2, add-only, checked with `Legends.Supports("1.2", Id)`. Mods built for 1.0 and 1.1 load and work unchanged. (Q8)
9. Lethargy doesn't move this round; it moves in its own thread right after. Core's in-game steps use a stand-in mod, `intensity-test`, with its own Intensity dropdown kept in memory, that core adds only while the test-only `legends test intensity on` is on and removes with `legends test intensity off` (Admin). (Q9, series rule: each system a console command, test commands fire on demand)
10. Console (Q10):
    - `legends intensity` lists the shared step and each mod's, one per line: `Shared intensity: Normal`, then `<mod> Linked (Normal)` or `<mod> Harsh`.
    - `legends intensity <gentle|normal|harsh>` sets the shared step.
    - `legends intensity <mod> <linked|gentle|normal|harsh>` sets one mod.
    - `legends intensity link-all` links every mod.
    - `legends set <mod>:intensity <linked|gentle|normal|harsh>` works too, with the same checks.
    - Off, an unknown mod, an unknown step or a missing step is refused, and the old value stays. Setting needs Admin, as today.
    - Each change logs one line: `intensity: shared is now <Step>`, `intensity: <mod> is now <Choice>`, `intensity: linked <n> mods`.
11. The page (Q11):
    - The shared dropdown stays at the top, renamed "Shared intensity", with the line "Mods set to Linked follow this" and the "Link every mod" button under it.
    - Each mod's block starts with its own Intensity dropdown, showing "Linked (Normal)" (the shared step in brackets) while linked.
    - A joined player sees the host's values as text, as today.
12. The welcome's intensity step shows only the shared dropdown. Its text says each mod can be set on its own on the page, and no longer says "Off does nothing". (Q11)
13. Version 1.0.4. A What's new note and a `CHANGELOG.md` entry under [Unreleased], in player words, "For mod makers:" lines last. (Q12)
14. `integration\CONTRACT.md` (title "contract 1.2", Linked, `IntensityOf`, `IntensityChanged`), `integration\module-template.md` (`Legends.Supports("1.2", Id)`, `Setting.Intensity(...)`, a default of Normal in the mod's per-world settings), `integration\api-surface.json`, the module manifest schema and the validator describe and check the new setting. `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md` lists every new and changed command in the same change. (Q8, Q10, house rule)
15. Shape (so the tests and the build agree), all in LivingLegends.Api unless named:
    - `enum IntensityChoice { Linked, Gentle, Normal, Harsh }`.
    - `Setting.Intensity(Func<IntensityChoice> read, Action<IntensityChoice> write)`: name and kind "intensity". `Get` gives the choice's name ("Linked"). `TrySet` takes any case and refuses Off and anything else.
    - `IntensityLinks(SettingsRegistry settings, Func<Intensity> readShared, Action<Intensity> writeShared)` with:
      - `Shared` (a saved Off reads Normal);
      - `SetShared(text)` and `Command(text)`, each returning `(bool Ok, string Message)`; `Command` is what `legends intensity` runs;
      - `StepOf(modId)`, `Describe(modId)` ("Linked (Normal)" or "Harsh") and `LinkAll()`, which returns how many mods it changed;
      - `event Action<Intensity> SharedChanged`.
    - `Legends.IntensityOf(string modId)` and `static event Action<Intensity> Legends.IntensityChanged`.
    - `LivingLegends.LegendsWorldConfig` with `Intensity` (default Normal), `PcValueCopied` (default false) and `bool CopyFromPc(Intensity pcValue)`.
    - The PC `LegendsConfig.Intensity` stays, default Off, as the value copied on first open. (tests, 2026-12-19)
16. The 1.0.2 and 1.0.3 tests that pin contract "1.1", a 1.0.3 version, `"contract": "1.1"` in api-surface.json and `Supports("1.2")` false (`Core102Tests` and `Core103Tests.ContractIs11AndAcceptsOldMods`, `ApiSurfaceListsNewTypes`) are updated by the build to 1.2 and 1.0.4. (tests, 2026-12-19)

## Known Kiln limits
- Hosting a second world after the first without restarting the game has only been run on a lab server, never in a game client (Kiln `modding/lifecycle.md`). The per-world shared step is checked only by opening one world per game start. Switching worlds in one session isn't in the steps; it goes on the "ask Kiln" list. (Q4)

## Out of scope
- Moving Living Lethargy to Linked (its own thread, right after this one).
- An unlink-all button.
- A per-mod intensity list in the welcome.
- Removing `Intensity.Off` from the enum.
- Proving a world switch in one session.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- ModIntensityChoicesAreLinkedGentleNormalHarsh: IntensityChoice is Linked, Gentle, Normal, Harsh; Setting.Intensity is first on the mod's block, kind "intensity", reads Normal
- ModIntensityRefusesOff: off, unknown and empty are refused with a reason and no write; harsh and LINKED are taken
- SetCommandAcceptsLinked: `legends set <mod>:intensity linked` links the mod; off is refused
- LinkedModFollowsShared: a linked mod and a mod with no intensity of its own follow the shared step; a mod on its own step keeps it
- DescribeShowsLinkedWithShared: "Linked (Normal)" while linked, "Harsh" for its own step, and the bracket follows the shared step
- LinkAllLinksEveryMod: Link every mod links the two unlinked mods, skips the linked one; picking a step afterwards unlinks only that mod
- SharedChangeNotifiesEveryMod: a shared change raises SharedChanged once with the new step; the same step, off and a bad word raise nothing and write nothing
- SavedOffReadsNormal: a saved Off reads as Normal for the shared step and linked mods without a write; Intensity.Off is still 0
- IntensityCommandListsAndSets: `legends intensity` lists shared and each mod, and sets shared, one mod, link-all; off, unknown mod and missing step are refused
- SharedStepIsPerWorldAndCopiedOnce: LegendsWorldConfig starts Normal, takes the PC value once on first open, and a PC Off becomes Normal
- LoadingWritesNoStep: registering, reading, describing and listing write nothing; a saved step is kept
- IntensityCommandsAreThere: `legends intensity` mentions link-all; `legends test intensity on|off` is Admin; the stand-in mod intensity-test is in core
- ContractIs12AndAcceptsOldMods: Contract is "1.2", Supports 1.0 to 1.2 true, 1.3 and 2.0 false, version 1.0.4, IntensityOf and IntensityChanged exist
- ApiSurfaceListsIntensityTypes: api-surface.json has contract 1.2, IntensityChoice, IntensityLinks, Setting.Intensity, IntensityOf, IntensityChanged
- DocsDescribeLinked: CONTRACT.md is contract 1.2 with Linked and IntensityChanged; module-template uses Supports("1.2", Id) and Setting.Intensity; KILN-COMMANDS.md lists link-all and legends test intensity
- PageAndWelcomeText: the page has "Shared intensity", "Mods set to Linked follow this" and "Link every mod"; the welcome's intensity step says each mod can be set on its own and drops "Off does nothing"

### In game
- Load: kiln.log shows living-legends 1.0.4 and Faults 0, and `started; intensity Normal` (or the world's copied step).
- `legends test intensity on` logs `intensity: stand-in intensity-test added` and `legends intensity` then lists `intensity-test Normal`.
- `legends intensity intensity-test linked`, then `legends intensity harsh` log `intensity: intensity-test is now Linked`, `intensity: shared is now Harsh`, and `legends intensity` lists `intensity-test Linked (Harsh)`.
- `legends intensity off` and `legends intensity intensity-test off` are refused: the console answer names off, and kiln.log has no `is now` line for them.
- `legends intensity intensity-test gentle`, then `legends intensity link-all` log `intensity: linked 1 mods`.
- `legends set intensity-test:intensity normal` logs `options: intensity-test:intensity is now Normal`.
- `legends test intensity off` logs `intensity: stand-in intensity-test removed`.

### Your steps
A. Server first: <lead> fires this, `legends test intensity on` on the dedicated server, then `legends intensity`. PASS: the answer lists `Shared intensity: Normal` and `intensity-test Normal`.
B. Join the server and press F8 to open the page (`legends page` works only for the local player). PASS: "Shared intensity" sits at the top with "Mods set to Linked follow this" and the Link every mod button as text (a joined player sees the host's values), and the intensity-test block starts with Intensity: Normal.
C. Linked follows shared on the server: <lead> fires this, `legends intensity intensity-test linked`, then `legends intensity harsh`. PASS: your open page shows the shared step Harsh and intensity-test "Linked (Harsh)".
D. Leave the server. Solo, in your own world: <lead> fires this, `legends test intensity on`, then you press F8. PASS: the shared dropdown has Gentle, Normal and Harsh and no Off; it shows the step your PC had (Normal if it was Off), and intensity-test's dropdown has Linked, Gentle, Normal and Harsh.
E. Pick a step on the page: No command: picking in the dropdown is the thing under test, so you set intensity-test to Gentle, then the shared dropdown to Harsh. PASS: intensity-test still says Gentle; the shared one says Harsh.
F. Link every mod: No command: the button is the thing under test, so you press Link every mod. PASS: intensity-test shows "Linked (Harsh)".
G. Shared change reaches the linked mod: <lead> fires this, `legends intensity gentle`. PASS: the page shows "Linked (Gentle)" at once, and kiln.log has `intensity: shared is now Gentle`.
H. Off is gone: <lead> fires this, `legends intensity off`. PASS: the console refuses it and the page still says Gentle.
I. Saved per world: close the game, start it, open the same world, then type `legends intensity`. PASS: the answer says `Shared intensity: Gentle`.
J. Welcome: <lead> fires this, `legends welcome reset`. PASS: the intensity step shows only the shared dropdown, with no Off, and says each mod can be set on its own on the page.
K. Clean up: <lead> fires this, `legends test intensity off`. PASS: intensity-test is gone from the page and from `legends intensity`.

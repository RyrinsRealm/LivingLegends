# Living Legends 1.4.0 Story lines from packed mods

## What it is
A small fix after the 1.4.0-test.1 round (F and P failed). Core looks for a mod's story files (`legends/*.json`) in a folder
made from `ModEntry.Directory`. For a mod installed as a `.kiln` that is the path of the `.kiln` file, so its lines were
skipped with no message. Core now asks Kiln for the files. Core 1.3.0 has the same fault.

## Rules

### Reading the files
1. Core reads its own story files through `Context.Files` and every other mod's through `Context.Dependents` (each
   `DependentMod.Files`), for folder mods and `.kiln` mods alike. It never opens a `.kiln` itself and never builds a path
   from a mod's `Directory`. It asks for `Context.Dependents` afresh each time and keeps no list or `ModFiles` between
   reads, because Kiln closes the files of a version a reload replaced. (Q1)
2. Core moves from Kiln.Sdk 0.2.0-dev.33.34 to 0.2.0-dev.33.45 (mod API 0.2.85), the first with `Context.Dependents`, and
   not to the 1.0 beta. Core 1.4.0 then needs Kiln 0.2.0-dev.33.45 or newer on every PC and server. (Q1)
3. Only `.json` files directly in `legends/` are read, in ordinal order of their names; `.JSON` counts too. Kiln's
   `Enumerate` also lists subfolders, and those files are left out, as now. (Q1)
4. Mods are read in load order, core first, as now, because that order decides whose lines come first. `Context.Dependents`
   comes in id order, so core sorts it by `Mods.All` and leaves out a mod that isn't loaded. (Q1)
5. One change: `Context.Dependents` has only mods that require core. Until now a mod with core as an optional dependency was
   read too. Every Living mod requires core. (Q1)
6. Text is decoded as now (UTF-8, or what the file's byte order mark says), so a file saved with a mark still loads. (Q1)
7. When something can't be read, whatever Kiln throws, the rest still loads (Q3, lead's pick):
   - a mod whose files can't be listed is skipped whole: `<mod>/legends: <reason>`;
   - a file that can't be read or isn't a valid chapter is skipped, and the mod's other files load: `<mod>/<file>: <reason>`.

   Each goes in `Chapters.Problems`, so `legends status` shows it after `problems:` and kiln.log has
   `chapter problem: <it>`, as now.
8. Files are read only when they are now: when the world starts, on `legends reload`, and when core or a mod that depends on
   it is reloaded. Nothing new runs on a tick, and nothing goes in saves. (Q1)
9. The shape, so it can be tested with no game (all internal, in `core\Chapters.cs`) (Q1):
   - `sealed record ChapterSource(string Id, Func<IEnumerable<string>> List, Func<string, byte[]> Read)`. `List` answers as
     `ModFiles.Enumerate("legends")` does, with paths from the mod's root (`legends/proof-story.json`). `Read` takes one of
     those paths.
   - `static IEnumerable<ChapterSource> ChapterSource.InLoadOrder(IEnumerable<string> loaded, IEnumerable<ChapterSource> sources)`:
     the sources whose id is in `loaded`, in that order.
   - `static Chapters Chapters.Load(IEnumerable<ChapterSource> sources)` reads them in the order given. It replaces
     `Chapters.Load(string coreId)`.

### Version and docs
10. Core is 1.4.0-test.2 with only this fix. The contract stays 1.6 and `api-surface.json` doesn't change. `Chapters.Load(string)`
    was public in the DLL, but it isn't in the contract or `api-surface.json`, and no Living mod calls it. (Q2, lead's pick)
11. Docs (Q2, lead's pick):
    - `CHANGELOG.md` [Unreleased] gets `### Fixed`: "Story lines from a Living mod installed as a .kiln now load. Core 1.3.0
      skipped them and didn't say so." Under `### Changed`: "Core needs Kiln 0.2.0-dev.33.45 or newer on every PC and server."
      Released entries keep their text.
    - `core\package\README.md`, Requirements: `Kiln 0.2.0-dev.33.45 or newer`.
    - `integration\CONTRACT.md`: "Core 1.4.0 needs Kiln 0.2.0-dev.33.45 or newer on every PC and server" is added beside the
      1.3.0 line. The two 33.34 lines stay, since they are still true of core 1.3.0 and of body parts.
    - `docs\legends-format.md` says how files are found: a folder or a `.kiln`, directly in `legends/` and not in a subfolder,
      from a mod that lists `living-legends` as a required dependency.
    - `C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md`: the `legends status` row adds "and any mod or story file that couldn't be read".
    - `dist\module-integration-brief.md` is written by the integration tool (`brief`) and isn't in git. Nobody edits it by hand.
12. Older tests this spec changes. They pass before and after the build. Every other test stays as it is. (Q1)
    - `Core101Tests.CoreIs101OnKiln33_4` and `Core102Tests.CoreIs102OnKiln33_4`: Kiln.Sdk 33.4 or later, not only 33.4 or 33.34.
    - `Core130Fix3Tests.CoreIsOnKiln33_34WithAHipPlace` and `Core130Fix4Tests.DocsDescribeTheFourthFix`: 33.34 or later, not
      exactly 33.34.
    - `CoreShape140.cs` gains the two helpers they use, `CoreSdk` and `CoreSdkIsAtLeast`.
13. The proof mod stays at 0.2.0-test.18, the zip already in `C:\Dev\Enshrouded\_staging`, and isn't built again. Its project can stay on SDK 33.34: in a trial it compiled against a
    stand-in for this core. The real 33.45 wasn't on this PC to try. (Q4, lead's pick)

## Known Kiln limits
- `Context.Dependents` needs Kiln 33.45. An older Kiln refuses core, so every Living mod stays off there. (Q1)
- `Context.Dependents` is documented (the Kiln.Api text of SDK 1.0.6-beta.1 says "Since 0.2.0-dev.33.45"), but none of our
  mods has used it in a game yet. Steps F and P are its first run.
- The docs don't say which error Kiln throws for the files of a replaced `.kiln`, so rule 7 takes any.
- Kiln.Sdk and Kiln.Api 0.2.0-dev.33.45 aren't on this PC. The build needs both in `kiln-feed` first, from Kiln's GitHub release.

## Out of scope
- Any other change to core, the contract or the proof mod.
- Reading files from mods that only have core as an optional dependency.
- Breaking a `.kiln` on purpose in a game: rule 7 is checked offline only.
- The other 1.4.0 steps, which passed on test.1.

## Tests

### Offline
project: core/.tests/LivingLegends.Tests
- StoryFilesLoadThroughAModsFiles: (rules 1, 9) the proof's own story file loads from a source and is listed as `legends-items-proof/proof-story.json (1 villagers)`
- OnlyJsonDirectlyInLegendsIsRead: (rule 3) subfolders and other files are never read, and names go in ordinal order
- FilesWithAByteOrderMarkStillLoad: (rule 6) UTF-8 without and with a mark, and UTF-16
- ModsAreReadInLoadOrder: (rule 4) id order becomes load order, a mod that isn't loaded is left out, and lines merge in that order
- WhatCantBeReadIsNamedAndTheRestLoads: (rule 7) a list that fails, one that fails halfway, a file that fails and a bad chapter
- CoreAsksKilnForTheFiles: (rules 1, 2) SDK 33.45 or later and no beta, `Context.Files` and `Context.Dependents` used, no mod's `Directory` and no zip reading
- DocsNameTheNewKilnFloor: (rules 10, 11) version, README, CONTRACT.md, the format doc, CHANGELOG and KILN-COMMANDS.md

### In game
Core 1.4.0-test.2 with legends-items-proof 0.2.0-test.18, both installed as their `.kiln`, never unpacked. (Q4, lead's pick)
- Load: kiln.log has living-legends 1.4.0-test.2 and legends-items-proof 0.2.0-test.18 loaded, Faults 0.
- `legends status` lists `legends-items-proof/proof-story.json (1 villagers)` and has no `problems:` line; kiln.log has `chapter: legends-items-proof/proof-story.json (1 villagers)`.
- `legends reload` answers the same, and kiln.log has the `chapter:` line again and no `chapter problem:`.

### Your steps
The letters F, G and P are the ones in `.modkit\tests\TEST-1.4.0.md`. F and G are on the dedicated server, P and T solo. (Q4, lead's pick)
F. Cade follows your side. The lead fires `legends status`, `legends switch lines on`, `legends switch playerlines on` and `legends side light <your character>`; you walk up to Cade; then `legends side shadow <your character>` and you walk away and back. PASS: the status lists `legends-items-proof/proof-story.json (1 villagers)`; you read "Proof: light greeting.", then "Proof: shadow greeting."; kiln.log has `story-lines: carpenter01 picked for`.
G. Two players, two greetings. Needs a second player with Kiln 0.2.0-dev.33.45 or newer. The lead fires `legends status`, `legends switch playerlines on`, `legends side light <your character>` and `legends side shadow <friend's character>`; both stand by Cade. PASS: the status lists `legends-items-proof/proof-story.json (1 villagers)`; each reads their own side's greeting at the same time; one screenshot from each. Not run without a second player.
P. Cade solo. The lead fires `legends status`, `legends switch lines on`, `legends switch playerlines on` and `legends side light`; you walk up to Cade; then `legends side shadow` and away and back; then `legends switch playerlines off` and away and back. PASS: the status lists `legends-items-proof/proof-story.json (1 villagers)`; light, shadow, then shadow again with no new `story-lines:` line.
T. The release Kiln. You switch your game to Kiln 0.2.0-dev.33.47 in the launcher yourself, when it suits you, and load the solo world; the lead backs that world up first. The lead fires `legends status`, `legends switch lines on`, `legends switch playerlines on` and `legends side light`; you walk up to Cade. PASS: kiln.log has both mods loaded, Faults 0; the status lists `legends-items-proof/proof-story.json (1 villagers)`; you read "Proof: light greeting.". This is here because steps C onward of the last round ran only on the Kiln 1.0.6 beta.

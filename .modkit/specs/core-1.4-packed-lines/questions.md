# Questions: Living Legends 1.4.0 Story lines from packed mods

Written by the lead, since the fault and its cause are already known from the 1.4.0-test.1 test (steps F and P).

What was checked: `core\Chapters.cs` line 73 joins `ModEntry.Directory` with `legends` and lists that folder. For a mod
installed as a `.kiln`, Kiln gives the path of the `.kiln` file there (`kiln\state\mods.json` shows it on the server and in
the game), so the folder never exists and the mod is skipped with no message. Kiln's docs say the same for 0.2
(`_toolchain\docs\repo-docs\modding\packages.md`, "Read files through Context.Files", and the `ModEntry.Directory` text in
the 33.34 SDK), so it isn't a 1.0 change. In SDK 33.34 a mod can only read its own files. Reading the files of mods that
depend on you (`Context.Dependents`) came in Kiln 33.45.

## Q1. How should core read the story files inside a packed mod?
- suggested: Core opens the mod's .kiln file itself, read-only, and reads legends/*.json from it
- option: Kiln's own call for it (Context.Dependents), which needs a newer SDK and Kiln 33.45 or newer for every player
- option: Each mod hands its story files to core in code
- why: It keeps the SDK, needs nothing from players, and works for story packs that have no code.
- kiln limit: partly (SDK 33.34 has no call for another mod's files; 33.45 has)
- big: yes

## Q2. What else goes in this build?
- suggested: Only this fix, as core 1.4.0-test.2; the contract stays 1.6
- option: More small changes
- why: Everything else that was run passed.

## Q3. What happens when a packed mod's story files can't be read?
- suggested: That mod's lines are skipped, and `legends status` and kiln.log name the mod and the reason
- option: Skip it with no message
- why: Skipping with no message is why this took a guided test to find.

## Q4. Which steps does the next test run?
- suggested: F and G on the server and P solo, all with the proof mod packed as players get it, then a short check on the release Kiln
- option: The whole 1.4.0 test again
- why: F and P failed for this one cause, G waits for a second player, and steps C on ran on the
  Kiln 1.0.6 beta only.

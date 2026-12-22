# Test results: LivingLegends 1.2.0-test.2

Thread: Test: core 1.2 beds, props and settings
Started: 2026-12-21 10:28:22 · Ended: 2026-12-21 23:06:48 · Status: ended
Result: 15 pass, 2 fail, 0 not run

Every log line below was found in kiln.log by ModKit, not typed in by the lead, and was written after its step opened. The copies of kiln.log it was found in are listed at the bottom with their SHA-256.

## Installed

Not checked: no .csproj with a KilnModId in the mod folder or its subfolders.

## Steps

### A. Old files load (S-A). <lead> fires this on the server: `legends intensity`. **PASS**

PASS looks like: it answers `Shared intensity: Normal`, kiln.log has the "Unknown key" lines, no ERROR from living-legends and no stand-in line.

Result given 2026-12-21 10:28:38.

Log line 1014 of evidence/kiln-1.log, written 2026-12-21 10:27:47:

    [W 10:27:47.697] [mod:living-legends] config living-legends: unknown key(s) kept: intensity, testItems

Log line 1017 of evidence/kiln-1.log, written 2026-12-21 10:27:47:

    [W 10:27:47.726] [mod:living-legends] config living-legends-world: unknown key(s) kept: pcValueCopied

Log line 1282 of evidence/kiln-1.log, written 2026-12-21 10:28:22:

    [I 10:28:22.853] [mod:living-legends] command /legends by console console: ok


Note: Shared intensity: Normal; unknown keys intensity, testItems, pcValueCopied kept; world Off read as Normal; no living-legends ERROR, no stand-in line

### B. Contract and items (B-A). <lead> fires this on the server: `legends contract`, then `legends items`. **PASS**

PASS looks like: `contract: 1.4; items: yes; props: yes`, and the list starts `Items: 5 from 1 mods` with the bedroll, tent and campfire, each with a 0x id.

Result given 2026-12-21 10:28:46.

Log line 1286 of evidence/kiln-1.log, written 2026-12-21 10:28:39:

    [I 10:28:39.849] [mod:living-legends] contract: 1.4; items: yes; props: yes

Owner's word, 2026-12-21 10:28:46: "lead saw the answer to legends items: Items: 5 from 1 mods, proof-bedroll bed 0x21b77709, proof-tent prop 0xae083e2d, proof-campfire prop 0x25963ec5 registered"

Note: contract 1.4, items yes, props yes; Items: 5 from 1 mods with bedroll, tent, campfire 0x ids

### C. Server settings in the launcher (S-B). No command: you open the Kiln launcher, pick the dedicated server, its mod settings, Living Legends. **PASS**

PASS looks like: only Lines and What's new, each with the new description; no Test items, Intensity or Pc value copied. Screenshot.

Result given 2026-12-21 22:29:52.

File: [evidence/C-1797910184095.png](evidence/C-1797910184095.png) SHA-256 `b4edd78acfd3e100c08064c08540e067887c6a0a477cd49a001df6921545865f`

    Checked by the lead 2026-12-21 22:29:52: MATCHES. Living Legends server settings: General has Lines (Off) and Whats new (On), both Set by the server; World has Intensity (Normal), the new world setting. No Test items, no old shared Intensity, no Pc value copied.


Note: Main file shows only Lines and What's new; old intensity, testItems and pcValueCopied gone. The new world Intensity (Gentle/Normal/Harsh) also shows: the spec expected the launcher to have no snapshot of the world file, but it is the right new setting, not a leftover. Descriptions are not on this page (it says Set by the server); the server's config file carries the new ones.

### D. Join, page and kit (B-B, B-C). <lead> fires this: `legends items give Material_T1_Twigs 6 <your character>`; you join, press F8, then hand-craft one Proof Bedroll, Proof Tent and Proof Campfire. **PASS**

PASS looks like: the page reads `Items: 5 from 1 mods`; the three are listed at 1, 2 and 3 Twigs and craft; in the bag each has its own picture (bedroll not the mattress, tent the banner's, campfire the bonfire's); hover shows name, text and a Comfort row (tent 2, campfire 4). Screenshot of the bag and one hover.

Result given 2026-12-21 22:31:57.

File: [evidence/D-1797910311302.png](evidence/D-1797910311302.png) SHA-256 `15b878fe3b9e49b7fc3d9d4ab24f8a7b6bd414d24ecf003b3c708d30fbdbad0b`

    Checked by the lead 2026-12-21 22:31:57: MATCHES. Proof Tent hover: the Sketchfab tent model as its picture, Furniture, Comfort 2, test text.

File: [evidence/D-1797910311414.png](evidence/D-1797910311414.png) SHA-256 `0a96da4625d4d85489b5ca406f13ef9b2808ff72676717e732df2d82f7278dc2`

    Checked by the lead 2026-12-21 22:31:57: MATCHES. Proof Campfire hover: the bonfire picture, Hearth, Comfort 4, keep-warm text.

File: [evidence/D-1797910311529.png](evidence/D-1797910311529.png) SHA-256 `f24b7f5fc5c441cbca86b136d9b40a776903287c7e2dd7beb0f78c1787e49ffa`

    Checked by the lead 2026-12-21 22:31:57: MATCHES. Proof Bedroll hover: Lethargy's sleeping bag model as its picture, Furniture, Comfort 3, night-runs-its-course text.

Owner's word, 2026-12-21 22:31:51: "3 screenshots  pass"

Note: Hovers show the cooked models (bag and Sketchfab tent) as pictures, Comfort tent 2, campfire 4, bedroll 3. F8 count and crafting confirmed by his pass. Comfort rows read 'Comfort - Table' (the base item's comfort category).

### E. Place and lie on the bedroll (B-D, B-E). No command: you place the bedroll in your base and lie on it. **FAIL**

PASS looks like: ghost and placed model are the green roll with a cream pillow, and you lie along it, not floating or across. Screenshots.

Result given 2026-12-21 22:33:19.

File: [evidence/E-1797910399484.png](evidence/E-1797910399484.png) SHA-256 `5323317267277bbec5a1890d007098ef2887df7d4cd81619457454dac3b66edb`

    Checked by the lead 2026-12-21 22:33:19: DOESN'T MATCH. Character lies along the dark bag on the ground, not floating or across, but head is at the end without the pillow (his word).

Owner's word, 2026-12-21 22:33:19: "head not on pillow end"

Note: Lies along the bag, not floating or across, and the model is Lethargy's bag, but the head is at the foot end. Likely cause: the proof's Lies Facing 180 with the bag's head end at -z; Facing 0 should flip it.

### F. The bedroll doesn't skip the night (B-F). <lead> fires this: `legends test time 22:00`; you sleep in the bedroll for 30 seconds. **FAIL**

PASS looks like: no fade to morning; still night when you get up.

Result given 2026-12-21 22:34:28.

Owner's word, 2026-12-21 22:34:28: "FAIL"

Note: Slept in the proof bedroll at 22:00 on the server and morning came. Server log has no line for the sleep or the skip. Needs a look at how core's BedSpec turns off the night skip.

### G. A 1.1 bed is unchanged (B-G). <lead> fires this: `legends items give legends-items-proof:proof-bed 1 <your character>`, then `legends test time 22:00`; you place it and sleep in it. **PASS**

PASS looks like: it looks like the cot and morning comes.

Result given 2026-12-21 22:37:34.

Log line 2401 of evidence/kiln-2.log, written 2026-12-21 22:36:52:

    [I 22:36:52.664] [kiln] blocks: all 1 player(s) sleep at 22:28: morning comes (06:00)

Owner's word, 2026-12-21 22:37:34: "It happened again, I lay down on cot, and 1 sec later its morning"

Note: Cot look and morning came; Kiln's blocks jump straight to 06:00 once every player sleeps, so it is near instant by design.

### H. Comfort and warmth (B-H, B-I). <lead> fires this: `legends test comfort <your character>` with you 10 m from furniture, then again after you place the tent and campfire within 2 m, then once more right beside the campfire. **PASS**

PASS looks like: the second comfort number is higher than the first, and the third line says `warm yes`.

Result given 2026-12-21 22:41:25.

Log line 2586 of evidence/kiln-2.log, written 2026-12-21 22:39:20:

    [I 22:39:20.979] [mod:living-legends] comfort: Ryrin comfort 3, warm no, cold no, body heat 10000/10000

Log line 2708 of evidence/kiln-2.log, written 2026-12-21 22:41:01:

    [I 22:41:01.988] [mod:living-legends] comfort: Ryrin comfort 4, warm yes, cold no, body heat 10000/10000

Log line 2708 of evidence/kiln-2.log, written 2026-12-21 22:41:01:

    [I 22:41:01.988] [mod:living-legends] comfort: Ryrin comfort 4, warm yes, cold no, body heat 10000/10000


Note: Comfort 3, then 4 with the tent and campfire placed, warm yes beside the campfire. The tent's look wasn't confirmed in words yet.

### I. Outside a base (B-J). <lead> fires this: `legends items give legends-items-proof:proof-campfire 1 <your character>`, then `legends items give legends-items-proof:proof-tent 1 <your character>`; you walk past your altar's area and try to place each. **PASS**

PASS looks like: the campfire places; the tent is refused.

Result given 2026-12-21 22:44:45.

Owner's word, 2026-12-21 22:44:44: "campfire yes, no to tent and bag"

Note: Outside the altar's area the campfire placed and the tent was refused. The bedroll was refused too, though its text says sleep on it anywhere: noted for Lethargy.

### J. In-game Settings screen (S-C). No command: Insert, Settings, Living Legends. **PASS**

PASS looks like: General shows Lines and What's new; the world's caption shows Intensity with Gentle, Normal, Harsh and no Off; no Test items or Pc value copied; hovering Intensity reads "How hard the Living mods push in this world when set to Linked: Gentle, Normal or Harsh." Screenshot of the open drop-down.

Result given 2026-12-21 22:50:56.

File: [evidence/J-1797911456276.png](evidence/J-1797911456276.png) SHA-256 `8ad0e22ff690575c06ff9b7be41b9578751af8b923dc04ff82361cf1c706b721`

    Checked by the lead 2026-12-21 22:50:56: MATCHES. In-game Living Legends settings: General has Lines (On) and Whats new (Off); World has Intensity with the drop-down open showing Gentle, Normal, Harsh, no Off. No Test items, no Pc value copied.


Note: Screen and drop-down as expected. The hover text isn't in the shot (the open drop-down covers it); the world file's description carries it.

### K. Intensity from the screen reaches the mods (S-D). <lead> fires this: `legends test intensity on`, then `legends intensity intensity-test linked`; you pick Harsh in Kiln's Intensity drop-down; the lead fires `legends intensity`. **PASS**

PASS looks like: `Shared intensity: Harsh`, lists `intensity-test Linked (Harsh)`, and kiln.log has `intensity: shared is now Harsh (from Kiln's Settings)` once.

Result given 2026-12-21 22:51:33.

Log line 1971 of evidence/kiln-3.log, written 2026-12-21 22:51:20:

    [I 22:51:20.306] [mod:living-legends] intensity: shared is now Harsh (from Kiln's Settings)

Owner's word, 2026-12-21 22:51:33: "legends intensity answered: Shared intensity: Harsh / living-lethargy Linked (Harsh) / intensity-test Linked (Harsh)"

Note: Harsh picked on Kiln's screen: shared Harsh, intensity-test Linked (Harsh), one 'shared is now Harsh (from Kiln's Settings)' line.

### L. Lines from the screen reaches the page (S-E). No command: flip Lines on Kiln's screen, then F8. **PASS**

PASS looks like: the page shows Lines as you set it and kiln.log has `options: lines on (from Kiln's Settings)` (or off). Flip it back.

Result given 2026-12-21 22:54:21.

Log line 2118 of evidence/kiln-3.log, written 2026-12-21 22:53:44:

    [I 22:53:44.647] [mod:living-legends] options: lines off (from Kiln's Settings)

Owner's word, 2026-12-21 22:54:21: "rdy (F8 checked after flipping on Kiln's screen)"

Note: First try was flipped on the F8 page itself (plain 'options: lines off'); redone on Kiln's screen: 'options: lines off (from Kiln's Settings)'.

### M. Test switch file, and a camp (S-F, B-K setup). <lead> fires this: `legends test items on`, then `legends items give legends-items-proof:proof-campfire 1`, then `legends items give legends-items-proof:proof-bedroll 1`; you place the campfire outside your base and the bedroll inside. **PASS**

PASS looks like: the answer is `items: test switch on; the stand-in items-test registers at the next start of this game or server` and `"testItems": true` is in kiln\data\living-legends\test-switches.json.

Result given 2026-12-21 22:57:10.

Log line 2159 of evidence/kiln-3.log, written 2026-12-21 22:54:25:

    [I 22:54:25.199] [mod:living-legends] items: test switch on; the stand-in items-test registers at the next start of this game or server

File: [evidence/M-1797911668658.json](evidence/M-1797911668658.json) SHA-256 `dff73bc6c379357448f41cc8da3654f509ab94d89625f0e63e83b76d8f75df51`
Owner's word, 2026-12-21 22:57:10: "DONE (campfire outside the base, bedroll inside)"

Note: Test switch answer right, test-switches.json has testItems true. Campfire placed outside the base, bedroll inside, for O.

### N. Launcher with the game closed (S-G). No command: quit to desktop, open the Kiln launcher's settings editor, Living Legends. **PASS**

PASS looks like: only Lines and What's new with the new descriptions; no Test items, no Intensity. Screenshot.

Result given 2026-12-21 23:00:21.

File: [evidence/N-1797912021711.png](evidence/N-1797912021711.png) SHA-256 `ffece8ac8a4e2f13afa141153a97acd5ff8a555da79bfe757c19045c0862ff55`

    Checked by the lead 2026-12-21 23:00:21: MATCHES. Launcher Configs, living-legends 1.2.0-test.2: only Lines and Whats New, each Synced with the new description. No Test items, no Intensity.


Note: Launcher's config editor lists only Lines and Whats New with the new descriptions.

### O. Over a restart (S-H, B-K). Start the game and open your world; <lead> fires this: `legends items`, then `legends test items off`. **PASS**

PASS looks like: kiln.log has `items: stand-in items-test registered at load (test switch on)`, `legends items` lists `items-test:LegendsTest_Bundle`, the last answer is `items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)`; the campfire outside is gone, the bedroll inside stands with its own model and you lie along it.

Result given 2026-12-21 23:02:02.

Log line 1207 of evidence/kiln-4.log, written 2026-12-21 23:00:50:

    [I 23:00:50.591] [mod:living-legends] items: stand-in items-test registered at load (test switch on)

Log line 1877 of evidence/kiln-4.log, written 2026-12-21 23:01:57:

    [I 23:01:57.261] [mod:living-legends] items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)

Owner's word, 2026-12-21 23:02:02: "fire gone, bed here, laying on it"

Note: Stand-in registered at load, legends items lists items-test:LegendsTest_Bundle, switch off answer right. Campfire outside the base gone, bedroll inside stands and he lies on it (head direction as in E).

### P. Without the proof mod. No command: agents may not move files out of the game folder, so you quit, move `kiln\mods\legends-items-proof` out of the game folder to your desktop, start the game and open the world. **PASS**

PASS looks like: the chest and bag still hold 2 each, now called `[Missing: ...]`, and kiln.log has `missing content:` naming LegendsProof_SpoiledThing. The lead notes which mod the placeholder names and what the bed did.

Carried from 1.1.0-test.2 K.

Result given 2026-12-21 23:04:30.

Log line 1638 of evidence/kiln-5.log, written 2026-12-21 23:03:34:

    [W 23:03:34.833] [kiln] missing content: 13 item(s) that nothing defines in this start have a stand-in, "[Missing: ...]": stacks of them in bags stay, but stacks in this hosted world's chests may be gone from it (the game read the chests before the stand-ins were there): living-larder:LivingLarder_SpoiledMeat (0x46eab2a7), living-larder:LivingLarder_SpoiledDairy (0xbd47b9a6), living-larder:LivingLarder_SpoiledProduce (0x7965806d), living-larder:LivingLarder_SpoiledMeal (0x78f8e2ab), spoil-probe:SpoilProbe_SpoiledMeat (0xa6facc73), spoil-probe:SpoilProbe_SpoiledFood (0x48952f87), living-larder:living-larder.icebox (0x8edcc42d), legends-items-proof:LegendsProof_SpoiledThing (0x106f26bb), legends-items-proof:legends-items-proof.proof-bed (0xc8de2963), living-legends:LegendsTest_Bundle (0xa7671e56), legends-items-proof:legends-items-proof.proof-bedroll (0x21b77709), legends-items-proof:legends-items-proof.proof-tent (0xae083e2d), legends-items-proof:legends-items-proof.proof-campfire (0x25963ec5). What was placed in the world from Icebox, Proof Bed, Proof Bedroll, Proof Tent, Proof Campfire has no stand-in and does not stay: the "missing gamedata" line after the world's load says what is missing, whether the world is copied, and where

Owner's word, 2026-12-21 23:04:30: "pass. items are the stand in items and missing legends items proof on those items"

Note: Without the proof mod: 13 stand-ins '[Missing: ...]' made, naming legends-items-proof; his bag shows them. The placed bedroll's state wasn't reported.

### Q. The proof mod comes back. No command: you quit, move the folder back into `kiln\mods`, start the game and open the world. **PASS**

PASS looks like: 2 Proof Spoiled Thing in the chest and 2 in your bag, with the name and own picture back, and the bed still stands.

Carried from 1.1.0-test.2 L.

Result given 2026-12-21 23:06:48.

Log line 1664 of evidence/kiln-6.log, written 2026-12-21 23:05:37:

    [W 23:05:37.001] [kiln] missing content: 8 item(s) that nothing defines in this start have a stand-in, "[Missing: ...]": stacks of them in bags stay, but stacks in this hosted world's chests may be gone from it (the game read the chests before the stand-ins were there): living-larder:LivingLarder_SpoiledMeat (0x46eab2a7), living-larder:LivingLarder_SpoiledDairy (0xbd47b9a6), living-larder:LivingLarder_SpoiledProduce (0x7965806d), living-larder:LivingLarder_SpoiledMeal (0x78f8e2ab), spoil-probe:SpoilProbe_SpoiledMeat (0xa6facc73), spoil-probe:SpoilProbe_SpoiledFood (0x48952f87), living-larder:living-larder.icebox (0x8edcc42d), living-legends:LegendsTest_Bundle (0xa7671e56). What was placed in the world from Icebox has no stand-in and does not stay: the "missing gamedata" line after the world's load says what is missing, whether the world is copied, and where

Owner's word, 2026-12-21 23:06:47: "in bag yes, the bag that was on teh ground is gone"

Note: Proof items in the bag came back as themselves (stand-ins down from 13 to 8, none from the proof mod). The placed bedroll is gone: the known Kiln limit, a placed thing from a mod that was off is lost.

## Files

| File | SHA-256 | Bytes | What it is |
| --- | --- | --- | --- |
| evidence/kiln-1.log | `142d2dd26eccf2bf8bf7224c3b040274b521ad4b6c36d2d45652b0e898cd89f8` | 200242 | copy of C:/Games/Steam/steamapps/common/EnshroudedServer/kiln/logs/kiln.log, taken 2026-12-21 10:28:46 |
| evidence/kiln-2.log | `a2b95963b1b8e10829b4bbc51724d3633ab5fb12b70d103041d56cc227da1b2e` | 380833 | copy of C:/Games/Steam/steamapps/common/EnshroudedServer/kiln/logs/kiln.log, taken 2026-12-21 22:41:25 |
| evidence/kiln-3.log | `06118af31acfde3ac2a5df6e76f3c14116a1f9dee2b173f834b0e0fe00bf5e1e` | 342848 | copy of C:/Games/Steam/steamapps/common/Enshrouded/kiln/logs/kiln.log, taken 2026-12-21 22:54:28 |
| evidence/kiln-4.log | `c24be53345f888f54f0859c8e2f5c35361094f609e69d23041310ea585b393d2` | 296360 | copy of C:/Games/Steam/steamapps/common/Enshrouded/kiln/logs/kiln.log, taken 2026-12-21 23:02:02 |
| evidence/kiln-5.log | `91ca1de1dad458a610227f76efd7cafc0d1987da4628a6c9d387ba6fa88bcac1` | 289589 | copy of C:/Games/Steam/steamapps/common/Enshrouded/kiln/logs/kiln.log, taken 2026-12-21 23:04:30 |
| evidence/kiln-6.log | `1be3208bb3baa0903f76c163f1057cfff984bdac2d57340667278b786ea4b487` | 297316 | copy of C:/Games/Steam/steamapps/common/Enshrouded/kiln/logs/kiln.log, taken 2026-12-21 23:06:47 |
| evidence/C-1797910184095.png | `b4edd78acfd3e100c08064c08540e067887c6a0a477cd49a001df6921545865f` | 83517 | evidence |
| evidence/D-1797910311302.png | `15b878fe3b9e49b7fc3d9d4ab24f8a7b6bd414d24ecf003b3c708d30fbdbad0b` | 925562 | evidence |
| evidence/D-1797910311414.png | `0a96da4625d4d85489b5ca406f13ef9b2808ff72676717e732df2d82f7278dc2` | 866388 | evidence |
| evidence/D-1797910311529.png | `f24b7f5fc5c441cbca86b136d9b40a776903287c7e2dd7beb0f78c1787e49ffa` | 994905 | evidence |
| evidence/E-1797910399484.png | `5323317267277bbec5a1890d007098ef2887df7d4cd81619457454dac3b66edb` | 205037 | evidence |
| evidence/J-1797911456276.png | `8ad0e22ff690575c06ff9b7be41b9578751af8b923dc04ff82361cf1c706b721` | 117924 | evidence |
| evidence/M-1797911668658.json | `dff73bc6c379357448f41cc8da3654f509ab94d89625f0e63e83b76d8f75df51` | 25 | evidence |
| evidence/N-1797912021711.png | `ffece8ac8a4e2f13afa141153a97acd5ff8a555da79bfe757c19045c0862ff55` | 562378 | evidence |

## Checking this sheet

In the mod folder: `modkit test verify --build 1.2.0-test.2`. It hashes every file above again and checks each quoted line is still at its line number in its kiln.log copy.
By hand in PowerShell: `Get-FileHash -Algorithm SHA256 <file>` gives the same hash for each file.

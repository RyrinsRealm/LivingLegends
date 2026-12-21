# Test results: LivingLegends 1.1.0-test.2

Thread: core-1.1-fix
Started: 2026-12-20 21:58:15 · Ended: 2026-12-20 22:19:52 · Status: ended
Result: 10 pass, 2 fail, 0 not run

Every log line below was found in kiln.log by ModKit, not typed in by the lead, and was written after its step opened. The copies of kiln.log it was found in are listed at the bottom with their SHA-256.

## Installed

Not checked: no .csproj with a KilnModId in the mod folder or its subfolders.

## Steps

### A. Server switch. <lead> fires this on the server: `legends test items on`; then the lead restarts the dedicated server: stops its own enshrouded_server.exe (C:\Games\Steam\steamapps\common\EnshroudedServer) and starts it again. **PASS**

PASS looks like: the answer is `items: test switch on; the stand-in items-test registers at the next start of this game or server`, and after the restart the server's kiln.log has `items: stand-in items-test registered at load (test switch on)` and the three `items-test` lines.

Result given 2026-12-20 21:59:39.

File: [evidence/A-1797821970158.log](evidence/A-1797821970158.log) SHA-256 `3c30dd99e1e0e6a22faf4027958f3fbb863aa236f8db61efda52afc6d4fa2700`
Log line 1019 of evidence/kiln-1.log, written 2026-12-20 21:58:38:

    [I 21:58:38.591] [mod:living-legends] items: stand-in items-test registered at load (test switch on)


### B. Your game's switch. Join the server. <lead> fires this in your game: `legends test items on`. Then quit to the desktop, start the game and join the server again. **PASS**

PASS looks like: your game answers `items: test switch on; ...`, and after the restart your kiln.log has `items: stand-in items-test registered at load (test switch on)`.

Result given 2026-12-20 22:02:19.

Log line 1591 of evidence/kiln-2.log, written 2026-12-20 22:00:21:

    [I 22:00:21.334] [mod:living-legends] items: test switch on; the stand-in items-test registers at the next start of this game or server

Log line 1252 of evidence/kiln-3.log, written 2026-12-20 22:01:04:

    [I 22:01:04.977] [mod:living-legends] items: stand-in items-test registered at load (test switch on)


### C. The bundle on a joined game. Open the Living Legends page in the Insert menu (F8 opens it too). <lead> fires this on the server: `legends items give items-test:LegendsTest_Bundle 5 <your character>`. **PASS**

PASS looks like: the page reads `Items: 3 from 2 mods`, and 5 Test Bundle are in your bag with the Twigs picture and the name and text on hover. Take a screenshot of the slot and its hover.

Result given 2026-12-20 22:04:44.

File: [evidence/C-1797822234226.png](evidence/C-1797822234226.png) SHA-256 `27ac8511def19981f4acece8a0cac5e418f432df0479edd9e50c29bc2b5490c5`

    Checked by the lead 2026-12-20 22:03:59: MATCHES. Living Legends page reads Items: 3 from 2 mods

File: [evidence/C-1797822263219.jpg](evidence/C-1797822263219.jpg) SHA-256 `43c5941bf68c9890214fb474f650351f5c84858cb7623c940b4b795c24f0d943`

    Checked by the lead 2026-12-20 22:04:23: CAN'T TELL. Bag shows a Twigs-picture stack of 5 (row 5, slot 7), but the hover is on Skull Summoning Vessel I, not the bundle

File: [evidence/C-1797822284819.jpg](evidence/C-1797822284819.jpg) SHA-256 `f24a90fd1d60b8805dd9d6791ef9da14f4706afe30a4f72116f49ecba38d9741`

    Checked by the lead 2026-12-20 22:04:44: MATCHES. Test Bundle x5, Materials, Twigs picture, hover text 'Twigs tied up to test Living Legends' items.'


### D. Craft it by hand. <lead> fires this on the server: `legends items give Material_T1_Twigs 4 <your character>`; then you open your crafting menu and craft one Test Bundle. **PASS**

PASS looks like: the recipe is listed, takes 2 Twigs, and you now have 6 Test Bundle.

Result given 2026-12-20 22:06:49.

Log line 1669 of evidence/kiln-3.log, written 2026-12-20 22:04:56:

    [I 22:04:56.241] [service:kiln-content.dll] new content: the crafting menu lists 4 new recipe(s) (3 of 3 subcategory list(s) rewritten)

Owner's word, 2026-12-20 22:06:49: "DONE (crafted one Test Bundle by hand)"

### E. Self-hosted stacks to keep. Quit the server and open your own world. <lead> fires this in your game: `legends items give legends-items-proof:LegendsProof_SpoiledThing 4`, then `legends items give legends-items-proof:proof-bed`; then you put 2 Proof Spoiled Thing in a chest inside your base and place the Proof Bed there. **PASS**

PASS looks like: the chest holds 2, your bag 2, and the bed stands.

Result given 2026-12-20 22:09:41.

File: [evidence/E-1797822569457.jpg](evidence/E-1797822569457.jpg) SHA-256 `14904e2451ea5e90b546772f19a11bec0a460737a0384e55f80d69d50b89a7cb`

    Checked by the lead 2026-12-20 22:09:29: MATCHES. Bag holds 4 Proof Spoiled Thing (2 from an earlier test), chest Prepared Foods holds 2; bag also shows 6 Test Bundle from D. Bed not in shot.

Owner's word, 2026-12-20 22:09:29: "my bag is holding 4 as I had 2 from a previous test, 2 are in chest named prepared foods"
Owner's word, 2026-12-20 22:09:41: "bed is placed   pass"

### F. Self-hosted without the proof mod (Kiln-limit check). Quit to the desktop, turn legends-items-proof off in the Kiln launcher, start the game and open the same world. No command: the game's start without the mod is the thing under test. **PASS**

PASS looks like: kiln.log has `missing content:` naming LegendsProof_SpoiledThing, and your bag holds 2 `[Missing: ...]`. The lead notes what the chest holds and whether the bed stands (an empty chest or an unplaced bed is the known Kiln limit, not a FAIL). Take a screenshot of the bag, the chest and the bed's spot.

Result given 2026-12-20 22:17:12.

Log line 1687 of evidence/kiln-4.log, written 2026-12-20 22:11:12:

    [W 22:11:12.516] [kiln] missing content: 2 item(s) of mods that are not loaded are kept as placeholders (their saved stacks stay): legends-items-proof:LegendsProof_SpoiledThing (0x106f26bb), legends-items-proof:legends-items-proof.proof-bed (0xc8de2963)

File: [evidence/F-1797822755883.jpg](evidence/F-1797822755883.jpg) SHA-256 `1abd1c983e15c86441feeab2eaf9c641f84bbe5d73c0b8d5affd32532e660dc8`

    Checked by the lead 2026-12-20 22:12:39: DOESN'T MATCH. Bed's spot in the base is empty floor: the placed Proof Bed is gone (known Kiln limit)

File: [evidence/F-1797822755963.jpg](evidence/F-1797822755963.jpg) SHA-256 `2800e86573a32dd713834ad909840a27c7f7ffcecc517103e197a6ffb8c47490`

    Checked by the lead 2026-12-20 22:12:39: CAN'T TELL. Bag slot that held 4 Proof Spoiled Thing now shows a Twigs-picture stack of 4 (no hover, name unseen); Prepared Foods chest's 2 Spoiled Thing are gone (known Kiln limit)

File: [evidence/F-1797823031920.png](evidence/F-1797823031920.png) SHA-256 `83c5688d8529b3592c5d8bf7bf843f93f65529dc51351f427afaa596161c43f3`

    Checked by the lead 2026-12-20 22:17:12: MATCHES. Bag stack x4 hover reads '[...-proof:LegendsProof_SpoiledThing]' (placeholder, cut off at the left), Materials, Twigs picture; chest stacks and bed lost (Kiln limit)


Note: Bag 4 kept as placeholder named [..LegendsProof_SpoiledThing] with Twigs picture. Kiln limit seen: chest's 2 gone, placed bed gone.

### G. The proof mod comes back (Kiln-limit check). Quit to the desktop, turn legends-items-proof on in the Kiln launcher, start the game and open the same world. No command: the game's start with the mod back is the thing under test. **PASS**

PASS looks like: your bag holds 2 Proof Spoiled Thing with the name and purple picture back. The lead notes what the chest holds and whether the bed stands.

Result given 2026-12-20 22:19:23.

Log line 1266 of evidence/kiln-5.log, written 2026-12-20 22:18:06:

    [I 22:18:06.434] [host] mod legends-items-proof 0.1.0-test.1 loaded in 25.2 ms (layout check 0.0 ms, assemblies 0.7 ms, OnLoad 24.2 ms) (after living-legends)

File: [evidence/G-1797823163516.jpg](evidence/G-1797823163516.jpg) SHA-256 `a89ca087117440d66d185d8b1fb3498e3ea348ea0a9469a42a417da4b364a6f6`

    Checked by the lead 2026-12-20 22:19:23: MATCHES. Bag row 5 slot 4 shows the purple P picture x4 again (Proof Spoiled Thing back); Prepared Foods chest still has no Spoiled Thing (Kiln limit, lost for good). Bed spot not in shot; it was gone at F.


Note: Bag 4 back with purple picture. Kiln limit: chest's 2 did not come back; bed was gone at F.

### H. Switches off. <lead> fires this in your game: `legends test items off`; then on the server: `legends test items off`. **PASS**

PASS looks like: both answer `items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)`.

Result given 2026-12-20 22:19:34.

Log line 1989 of evidence/kiln-5.log, written 2026-12-20 22:19:24:

    [I 22:19:24.059] [mod:living-legends] items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)

Log line 2256 of evidence/kiln-1.log, written 2026-12-20 22:19:29:

    [I 22:19:29.710] [mod:living-legends] items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)


### I. Join the server and press F8. <lead> fires this: `legends items give items-test:LegendsTest_Bundle 5 <your character>`. **PASS**

PASS looks like: the page's core block reads `Items: 3 from 2 mods`, and 5 Test Bundle are in your bag with the Twigs picture and the name and text on hover.

Carried from 1.1.0-test.1 C.

Result given 2026-12-20 22:19:46.

File: [evidence/I-1797823185929.png](evidence/I-1797823185929.png) SHA-256 `27ac8511def19981f4acece8a0cac5e418f432df0479edd9e50c29bc2b5490c5`

    Checked by the lead 2026-12-20 22:19:46: MATCHES. Same run as C: page reads Items: 3 from 2 mods

File: [evidence/I-1797823186020.jpg](evidence/I-1797823186020.jpg) SHA-256 `f24a90fd1d60b8805dd9d6791ef9da14f4706afe30a4f72116f49ecba38d9741`

    Checked by the lead 2026-12-20 22:19:46: MATCHES. Same run as C: Test Bundle x5 with name, Twigs picture and text on a joined game


Note: Covered by C this test

### J. Craft it by hand. <lead> fires this: `legends items give Material_T1_Twigs 4 <your character>`; then you open your crafting menu and craft one Test Bundle. **PASS**

PASS looks like: the recipe is listed, takes 2 Twigs and you now have 6 Test Bundle.

Carried from 1.1.0-test.1 D.

Result given 2026-12-20 22:19:46.

File: [evidence/J-1797823186391.jpg](evidence/J-1797823186391.jpg) SHA-256 `14904e2451ea5e90b546772f19a11bec0a460737a0384e55f80d69d50b89a7cb`

    Checked by the lead 2026-12-20 22:19:46: MATCHES. Same run as D: bag shows 6 Test Bundle after the hand craft


Note: Covered by D this test

### K. Without the proof mod. No command: agents may not move files out of the game folder, so you quit, move `kiln\mods\legends-items-proof` out of the game folder to your desktop, start the game and open the world. **FAIL**

PASS looks like: the chest and bag still hold 2 each, now called `[Missing: ...]`, and kiln.log has `missing content:` naming LegendsProof_SpoiledThing. The lead notes which mod the placeholder names and what the bed did.

Carried from 1.1.0-test.1 J.

Result given 2026-12-20 22:19:46.

No evidence.

Note: Kiln limit (spec Rule 8, known): chest's 2 Proof Spoiled Thing lost with the mod off and did not come back (F, G). Not a release blocker.

### L. The proof mod comes back. No command: you quit, move the folder back into `kiln\mods`, start the game and open the world. **FAIL**

PASS looks like: 2 Proof Spoiled Thing in the chest and 2 in your bag, with the name and own picture back, and the bed still stands.

Carried from 1.1.0-test.1 K.

Result given 2026-12-20 22:19:46.

No evidence.

Note: Kiln limit (spec Rule 8, known): placed Proof Bed lost with the mod off (F). Not a release blocker.

## Files

| File | SHA-256 | Bytes | What it is |
| --- | --- | --- | --- |
| evidence/kiln-1.log | `ef53f8c16bc673e625583aed8e6be7bfc22bd1d98638b5dc99d3896db2340989` | 321305 | copy of C:\Games\Steam\steamapps\common\EnshroudedServer\kiln\logs\kiln.log, taken 2026-12-20 22:19:30 |
| evidence/kiln-2.log | `d603672a3260837d181aa8f6f9a8d2b461e4221fd3db2601d90a0fe93c8cec41` | 244625 | copy of C:/Games/Steam/steamapps/common/Enshrouded/kiln/logs/kiln.log, taken 2026-12-20 22:00:24 |
| evidence/kiln-3.log | `b32eaa82ebd0b96184f9d4d49c260389105b6ea8c5471f4e4682555709d78d88` | 264847 | copy of C:/Games/Steam/steamapps/common/Enshrouded/kiln/logs/kiln.log, taken 2026-12-20 22:06:48 |
| evidence/kiln-4.log | `b7f0f93516a9c10438fd99a060acc226e0047f98d3a126a53d524a854549eb93` | 311586 | copy of C:/Games/Steam/steamapps/common/Enshrouded/kiln/logs/kiln.log, taken 2026-12-20 22:12:35 |
| evidence/kiln-5.log | `ebc98cd7b63991529290e3b712bb2f7d3f429c4009e89af563b87f66d587e687` | 310581 | copy of C:/Games/Steam/steamapps/common/Enshrouded/kiln/logs/kiln.log, taken 2026-12-20 22:19:29 |
| evidence/A-1797821970158.log | `3c30dd99e1e0e6a22faf4027958f3fbb863aa236f8db61efda52afc6d4fa2700` | 193555 | evidence |
| evidence/C-1797822234226.png | `27ac8511def19981f4acece8a0cac5e418f432df0479edd9e50c29bc2b5490c5` | 39490 | evidence |
| evidence/C-1797822263219.jpg | `43c5941bf68c9890214fb474f650351f5c84858cb7623c940b4b795c24f0d943` | 539206 | evidence |
| evidence/C-1797822284819.jpg | `f24a90fd1d60b8805dd9d6791ef9da14f4706afe30a4f72116f49ecba38d9741` | 511538 | evidence |
| evidence/E-1797822569457.jpg | `14904e2451ea5e90b546772f19a11bec0a460737a0384e55f80d69d50b89a7cb` | 239295 | evidence |
| evidence/F-1797822755883.jpg | `1abd1c983e15c86441feeab2eaf9c641f84bbe5d73c0b8d5affd32532e660dc8` | 249916 | evidence |
| evidence/F-1797822755963.jpg | `2800e86573a32dd713834ad909840a27c7f7ffcecc517103e197a6ffb8c47490` | 281428 | evidence |
| evidence/F-1797823031920.png | `83c5688d8529b3592c5d8bf7bf843f93f65529dc51351f427afaa596161c43f3` | 7139338 | evidence |
| evidence/G-1797823163516.jpg | `a89ca087117440d66d185d8b1fb3498e3ea348ea0a9469a42a417da4b364a6f6` | 862292 | evidence |
| evidence/I-1797823185929.png | `27ac8511def19981f4acece8a0cac5e418f432df0479edd9e50c29bc2b5490c5` | 39490 | evidence |
| evidence/I-1797823186020.jpg | `f24a90fd1d60b8805dd9d6791ef9da14f4706afe30a4f72116f49ecba38d9741` | 511538 | evidence |
| evidence/J-1797823186391.jpg | `14904e2451ea5e90b546772f19a11bec0a460737a0384e55f80d69d50b89a7cb` | 239295 | evidence |

## Checking this sheet

In the mod folder: `modkit test verify --build 1.1.0-test.2`. It hashes every file above again and checks each quoted line is still at its line number in its kiln.log copy.
By hand in PowerShell: `Get-FileHash -Algorithm SHA256 <file>` gives the same hash for each file.

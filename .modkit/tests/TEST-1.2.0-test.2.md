# Living Legends core 1.2.0-test.2: guided test

Specs: core-1.2-settings-cleanup (S-A to S-H) and core-1.2-beds-props (B-A to B-K), combined, server first.
Setup done before A: server backed up to D:\Backups\Enshrouded\server-2026-12-21-before-core-1.2.0-test.2, 1.1.0-shaped
living-legends.json (intensity Harsh, testItems true) and world file (intensity Off, pcValueCopied true) written, core
1.2.0-test.2 installed on the server and the PC. The world's step before the test was Normal.

## Steps

Part 1, on the dedicated server.
A. Old files load (S-A). <lead> fires this on the server: `legends intensity`. PASS: it answers `Shared intensity: Normal`, kiln.log has the "Unknown key" lines, no ERROR from living-legends and no stand-in line.
B. Contract and items (B-A). <lead> fires this on the server: `legends contract`, then `legends items`. PASS: `contract: 1.4; items: yes; props: yes`, and the list starts `Items: 5 from 1 mods` with the bedroll, tent and campfire, each with a 0x id.
C. Server settings in the launcher (S-B). No command: you open the Kiln launcher, pick the dedicated server, its mod settings, Living Legends. PASS: only Lines and What's new, each with the new description; no Test items, Intensity or Pc value copied. Screenshot.
D. Join, page and kit (B-B, B-C). <lead> fires this: `legends items give Material_T1_Twigs 6 <your character>`; you join, press F8, then hand-craft one Proof Bedroll, Proof Tent and Proof Campfire. PASS: the page reads `Items: 5 from 1 mods`; the three are listed at 1, 2 and 3 Twigs and craft; in the bag each has its own picture (bedroll and tent Lethargy's own, campfire the bonfire's); hover shows name, text and a Comfort row (tent 2, campfire 4). Screenshot of the bag and one hover.
E. Place and lie on the bedroll (B-D, B-E). No command: you place the bedroll in your base and lie on it. PASS: ghost and placed model are Lethargy's sleeping bag (not the mattress), and you lie along it, head at the rolled end, not floating or across. Screenshots.
F. The bedroll doesn't skip the night (B-F). <lead> fires this: `legends test time 22:00`; you sleep in the bedroll for 30 seconds. PASS: no fade to morning; still night when you get up.
G. A 1.1 bed is unchanged (B-G). <lead> fires this: `legends items give legends-items-proof:proof-bed 1 <your character>`, then `legends test time 22:00`; you place it and sleep in it. PASS: it looks like the cot and morning comes.
H. Comfort and warmth (B-H, B-I). <lead> fires this: `legends test comfort <your character>` with you 10 m from furniture, then again after you place the tent (Lethargy's tent model, not the banner) and campfire within 2 m, then once more right beside the campfire. PASS: the second comfort number is higher than the first, and the third line says `warm yes`.
I. Outside a base (B-J). <lead> fires this: `legends items give legends-items-proof:proof-campfire 1 <your character>`, then `legends items give legends-items-proof:proof-tent 1 <your character>`; you walk past your altar's area and try to place each. PASS: the campfire places; the tent is refused.

Part 2, solo in your own world on your PC.
J. In-game Settings screen (S-C). No command: Insert, Settings, Living Legends. PASS: General shows Lines and What's new; the world's caption shows Intensity with Gentle, Normal, Harsh and no Off; no Test items or Pc value copied; hovering Intensity reads "How hard the Living mods push in this world when set to Linked: Gentle, Normal or Harsh." Screenshot of the open drop-down.
K. Intensity from the screen reaches the mods (S-D). <lead> fires this: `legends test intensity on`, then `legends intensity intensity-test linked`; you pick Harsh in Kiln's Intensity drop-down; the lead fires `legends intensity`. PASS: `Shared intensity: Harsh`, lists `intensity-test Linked (Harsh)`, and kiln.log has `intensity: shared is now Harsh (from Kiln's Settings)` once.
L. Lines from the screen reaches the page (S-E). No command: flip Lines on Kiln's screen, then F8. PASS: the page shows Lines as you set it and kiln.log has `options: lines on (from Kiln's Settings)` (or off). Flip it back.
M. Test switch file, and a camp (S-F, B-K setup). <lead> fires this: `legends test items on`, then `legends items give legends-items-proof:proof-campfire 1`, then `legends items give legends-items-proof:proof-bedroll 1`; you place the campfire outside your base and the bedroll inside. PASS: the answer is `items: test switch on; the stand-in items-test registers at the next start of this game or server` and `"testItems": true` is in kiln\data\living-legends\test-switches.json.
N. Launcher with the game closed (S-G). No command: quit to desktop, open the Kiln launcher's settings editor, Living Legends. PASS: only Lines and What's new with the new descriptions; no Test items, no Intensity. Screenshot.
O. Over a restart (S-H, B-K). Start the game and open your world; <lead> fires this: `legends items`, then `legends test items off`. PASS: kiln.log has `items: stand-in items-test registered at load (test switch on)`, `legends items` lists `items-test:LegendsTest_Bundle`, the last answer is `items: test switch off; the stand-in items-test is left out from the next start (its items stay registered until the game closes)`; the campfire outside is gone, the bedroll inside stands with its own model and you lie along it.

Cleanup: the lead restores the server's world and settings from the backup.

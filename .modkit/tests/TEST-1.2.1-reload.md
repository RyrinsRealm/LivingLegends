# Living Legends core 1.2.1: reload and leak test

This checks review finding #4 (an add-on's settings page, welcome steps and listeners keep its old code alive after it unloads) and the start-up part of #5 (the page after a hot reload of core). The lead fires every command through `kiln-control.ps1`, so nothing is typed in game. The add-on is `legends-items-proof`, which depends on core and is already on the server and the PC.

Setup: core 1.2.1 and legends-items-proof installed on the dedicated server (`C:\Games\Steam\steamapps\common\EnshroudedServer`) and on the PC. The server is running its world. The lead keeps kiln.log open from the line count at the start of each step.

## Steps

Part 1, on the dedicated server. No one needs to be in game.
A. Baseline. The lead fires `mods`, then `gc`. PASS: living-legends and legends-items-proof are loaded with 0 faults. `gc` gives a count of unloaded mod contexts still alive. Note that number; it is the baseline.
B. Add-on reloaded alone, three times. The lead fires `reload-test legends-items-proof 3`. PASS: the leak check at the end of the answer reports no leaked context for legends-items-proof, and kiln.log has no ERROR from living-legends.
C. Add-on unloaded alone. The lead fires `unload legends-items-proof`, then `gc`, then `gc` again. PASS: the second `gc` gives the step A baseline, or lower. A higher count means core still holds the add-on's code, so #4 is real and needs its fix.
D. Back again. The lead fires `load <the add-on's folder or .kiln name, from step A's mods answer>`, then `mods`. PASS: legends-items-proof is loaded with 0 faults, and `legends items` lists its items once, not twice.

Part 2, solo in your own world on your PC.
E. Core reloaded in a running game. You are in your world with no menu open. The lead warns you, then fires `reload living-legends` at the game folder (`C:\Games\Steam\steamapps\common\Enshrouded`), then `gc`. PASS: the answer says living-legends and legends-items-proof came back. kiln.log has no `options: no` line and no `no options page` line. You press F8 and the Living Legends page opens once and closes on a second F8. A screenshot is needed only if the page looks wrong.
F. Leak after the core reload. The lead fires `gc` once more. PASS: the count is no higher than step E's.

Cleanup: none. Nothing in the world or the settings changes.

# Interview: Living Legends core 1.3.0 item models, prop colliders, mod links and camp pack swap

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-23 23:34 -05:00 · asked
question: Where should a Living mod's own item model show: in your hand when you hold it, on the ground when you drop it, or both?
suggested: Both, where Kiln allows. In the hand, and on the ground when dropped; its bag picture stays its own picture. Each place is checked in core 1.3.0's test with a proof item, and one that doesn't show goes back to you before release
option: Only on the ground for now
option: Only in the hand for now
why: It decides which model fields core hands Kiln for an item and which test steps prove them. Food shows in the hand only on the newest Kiln.
kiln-limit: yes
plan: Q1

### Q1 · 2026-12-23 23:44 -05:00 · answered
answer: Both, where Kiln allows. In the hand, and on the ground when dropped; its bag picture stays its own picture. Each place is checked in core 1.3.0's test with a proof item, and one that doesn't show goes back to you before release
by: Owner

### Q2 · 2026-12-23 23:44 -05:00 · asked
question: Lanterns wants its lantern to show hanging on your belt while it's in the lantern slot. Kiln has no way to draw a model there yet. What should core 1.3.0 do?
suggested: Limit it: core 1.3.0 gives the lantern its model in your hand and on the ground (Q1); on the belt Lanterns keeps its light on the hip. A model on the belt goes on the ask-Kiln list, as a draft you OK before it's sent
option: Hold the belt model for a small proof build first
option: Drop the belt model
why: It decides whether core promises Lanterns a belt model in 1.3.0, and what goes under Known Kiln limits.
kiln-limit: yes
plan: Q2

### Q2 · 2026-12-23 23:57 -05:00 · answered
answer: Corrected question (Kiln has documented routes, not seen in a client; Hands-Free Lantern, Nexus 235, draws one with ShroudForge): hold it for the 1.3.0 proof build. Core lets a mod hang its own model at the hip while the item sits in its slot, tried through Kiln's attachments with a proof lantern, solo and on the server; if it doesn't show it comes back to the owner before release. The light stays at the hip either way. Not the vanity-slot worn look.
by: Owner

### Q3 · 2026-12-23 23:57 -05:00 · asked
question: How should a mod say where its tent (or any prop) is solid?
suggested: As a few solid boxes, up to 16, each with its size and where it sits on the prop. The tent would be back wall, two sides and roof, with the front left open. Only a prop with its own model can have them. Held until a 1.3.0 test step shows you walking in through the front and bumping into the walls
option: One solid box only
option: Hold the whole part for a small proof build first
why: It sets the new field on a prop, what core refuses, and the walk-in test step.
kiln-limit: yes
plan: Q3

### Q3 · 2026-12-23 23:58 -05:00 · answered
answer: As a few solid boxes, up to 16, each with its size and where it sits on the prop. The tent would be back wall, two sides and roof, with the front left open. Only a prop with its own model can have them. Held until a 1.3.0 test step shows you walking in through the front and bumping into the walls
by: Owner

### Q4 · 2026-12-23 23:58 -05:00 · asked
question: In the 1.2 test nothing could be placed under the tent. With walls of its own the inside should be open, but placing your own things inside a prop, like a chest, has never been tried. Does 1.3.0 have to let you do that?
suggested: No: the camp pack puts the bag inside the tent by itself (Q9), so 1.3.0's test checks that you walk in and lie down. Whether you can place your own things inside is a test step that's noted, not promised
option: Yes: if Kiln still blocks it, hold the tent until it doesn't
why: It decides whether placing your own things inside a prop is a rule with a pass or fail, or only a finding.
kiln-limit: yes
plan: Q4

### Q4 · 2026-12-23 23:59 -05:00 · answered
answer: No: the camp pack puts the bag inside the tent by itself (Q9), so 1.3.0's test checks that you walk in and lie down. Whether you can place your own things inside is a test step that's noted, not promised
by: Owner

### Q5 · 2026-12-23 23:59 -05:00 · asked
question: When one Living mod asks 'is Living Lanterns here?', what should count as here?
suggested: Installed and running: Kiln loaded it and core let it in. A mod with all its switches off still counts as here; whether its feature is on is something it can share as a value (Q6)
option: Installed at all, even if core kept it off (too old a contract)
option: Installed and its main switch on, which would make every Living mod have a main switch
why: It decides what the 'is it here' call answers in each case, and its tests.
kiln-limit: yes
plan: Q5

### Q5 · 2026-12-24 00:00 -05:00 · answered
answer: Installed and running: Kiln loaded it and core let it in. A mod with all its switches off still counts as here; whether its feature is on is something it can share as a value (Q6) (owner: use your picks for the rest)
by: Owner

### picks · 2026-12-24 00:00 -05:00
The owner said to use the lead's picks for the rest.

### Q6 · 2026-12-24 00:00 -05:00 · asked
question: What kind of value can a mod share for others to read?
suggested: Yes or no ("torch lit"), or one word from its own short list ("fed", "hungry", "starving"), either for one player or for the whole world
option: Numbers too ("fuel left: 40")
option: Yes or no only
why: It sets the kinds core checks, what a reading mod gets back, and the tests for each.
kiln-limit: no
plan: Q6

### Q6 · 2026-12-24 00:00 -05:00 · answered
answer: Yes or no ("torch lit"), or one word from its own short list ("fed", "hungry", "starving"), either for one player or for the whole world
by: picks

### Q7 · 2026-12-24 00:00 -05:00 · asked
question: Should a mod running on a friend's game, when he joins yours or a server, be able to read the shared values too, or only the game that runs the world?
suggested: Only the game that runs the world (your solo game, your hosted game, or the server), where Lanterns, Larder and Lethargy make their decisions. A joined friend's game gets "not there" in 1.3.0
option: Joined games too: core sends the values to each friend once a second, as it does for the item count
why: It decides whether core sends values over the network, and adds a step on the dedicated server with a joined player.
kiln-limit: no
plan: Q7

### Q7 · 2026-12-24 00:00 -05:00 · answered
answer: Only the game that runs the world (your solo game, your hosted game, or the server), where Lanterns, Larder and Lethargy make their decisions. A joined friend's game gets "not there" in 1.3.0
by: picks

### Q8 · 2026-12-24 00:00 -05:00 · asked
question: Should each mod list the values it shares in its description file, beside the new list of what it adds?
suggested: Yes: a "shares" list with each value's name, its kind and whether it's per player or for the world. The checking tool checks only the form, the way it checks the "provides" list
option: No: a mod only registers them in code, and `legends links` lists them in game
why: It decides whether the description file and the checking tool change, which overlaps the approved "provides" spec.
kiln-limit: no
plan: Q8

### Q8 · 2026-12-24 00:00 -05:00 · answered
answer: Yes: a "shares" list with each value's name, its kind and whether it's per player or for the world. The checking tool checks only the form, the way it checks the "provides" list
by: picks

### Q9 · 2026-12-24 00:00 -05:00 · asked
question: How much of the camp pack swap should core do?
suggested: Core does the swap. Lethargy tells core which of its own pieces the pack holds and where each goes from the pack's spot, turned the way the pack faced. Before swapping, core asks Lethargy "OK here?", so Lethargy can still refuse steep ground or a second camp. Afterwards core tells Lethargy which pieces went down. Held until a 1.3.0 test step swaps a proof pack solo and on the server
option: Core only tells Lethargy the pack was placed, and where; Lethargy removes it and puts the pieces down itself
option: Core does nothing: Lethargy uses Kiln for it all
why: It decides whether 1.3.0 gives mods a new way to be asked and told, which contract 1.4 doesn't have, and how big the swap's tests are.
kiln-limit: yes
plan: Q9

### Q9 · 2026-12-24 00:00 -05:00 · answered
answer: Core does the swap. Lethargy tells core which of its own pieces the pack holds and where each goes from the pack's spot, turned the way the pack faced. Before swapping, core asks Lethargy "OK here?", so Lethargy can still refuse steep ground or a second camp. Afterwards core tells Lethargy which pieces went down. Held until a 1.3.0 test step swaps a proof pack solo and on the server
by: picks

### Q10 · 2026-12-24 00:00 -05:00 · asked
question: What happens when one of the pieces won't go down: no room, or a protected area or base refuses it?
suggested: All or nothing: core takes back any pieces it already put down, gives the pack back to your bag, and chat says "There's no room to unpack here."
option: Put down what fits and give you the rest as items
option: Leave the pack standing where you put it, unswapped
why: It sets what the player ends up with when the swap fails, and the test that forces a failure.
kiln-limit: yes
plan: Q10

### Q10 · 2026-12-24 00:00 -05:00 · answered
answer: All or nothing: core takes back any pieces it already put down, gives the pack back to your bag, and chat says "There's no room to unpack here."
by: picks

### Q11 · 2026-12-24 00:00 -05:00 · asked
question: When you pick up one piece of an unpacked camp, what should you get back?
suggested: The pack. Core takes up the other pieces too, so you're never left with a loose tent and bag. Not promised: a camp outside a base is gone after a restart, and a camp whose mod is turned off is lost
option: That piece only, as its own item; the mod decides the rest
option: Pieces can't be picked up; the camp packs up only by a command
why: It decides what dismantling a piece gives back and whether core listens for pick-ups as well as placing.
kiln-limit: yes
plan: Q11

### Q11 · 2026-12-24 00:00 -05:00 · answered
answer: The pack. Core takes up the other pieces too, so you're never left with a loose tent and bag. Not promised: a camp outside a base is gone after a restart, and a camp whose mod is turned off is lost
by: picks

### Q12 · 2026-12-24 00:00 -05:00 · asked
question: Lethargy's pack upgrades use up the tier below, and other mods want recipes that use another mod's item. Nobody has tried that in game. Should core 1.3.0's test prove it?
suggested: Yes: the proof mod gets one recipe that uses up one of its own placeable things and one that uses another mod's item. Until those steps pass, the guide says it's untried
option: Limit it: only game materials as recipe inputs until Kiln shows it works
option: Leave it to Lethargy's own test
why: It decides whether core's test plan grows by two crafting steps, and what the contract says about recipe inputs.
kiln-limit: yes
plan: Q12

### Q12 · 2026-12-24 00:00 -05:00 · answered
answer: Yes: the proof mod gets one recipe that uses up one of its own placeable things and one that uses another mod's item. Until those steps pass, the guide says it's untried
by: picks

Repaired 2026-12-24: the lead's own shell loop had cut Q6 to Q12's question, suggested, why and answer fields to their first letter and Q6's first option at its quote marks, and marked Q6 to Q8 as Kiln limits. The fields above are restored word for word from questions.md, which the picks took them from. The kit's scripts didn't cut anything.

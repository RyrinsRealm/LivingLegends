# Interview: Living Legends: get the camp kit back from Cade

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-26 18:17 -05:00 · asked
question: Should core itself stop losing the pack: refuse to pack up with a full bag, and give back the pack of a camp outside a base at a world start?
suggested: Yes, both: a trial give before any piece comes up; a camp outside a base gives its pack back at the owner's next join, waiting while the bag is full
option: Only the full-bag refusal
option: Both, but a pack that doesn't fit drops at your feet
why: Cade's remake replaces a lost kit but doesn't stop the loss, and every camp outside a base loses its pack at a restart today, full bag or not.
plan: Q1

### Q1 · 2026-12-26 19:54 -05:00 · answered
answer: Yes, both: a trial give before any piece comes up; a camp outside a base gives its pack back at the owner's next join, waiting while the bag is full
by: Owner

### Q2 · 2026-12-26 19:54 -05:00 · asked
question: Where should Cade's remake live?
suggested: Core, as a general remake any pack can turn on; Lethargy fills in who and what for its kit
option: Lethargy does it all for its own kit
option: Wait for Living Lore
why: It decides whether core's contract grows, which mod ships the dialogue, and whose test proves it.
plan: Q2

### Q2 · 2026-12-26 19:59 -05:00 · answered
answer: Core, as a general remake any pack can turn on; Lethargy fills in who and what for its kit
by: Owner

### Q3 · 2026-12-26 19:59 -05:00 · asked
question: Which release should this go in?
suggested: Q1 fixes in core 1.3.0 test.5 after the test.4 fixes; Cade's remake in core 1.4.0
option: All of it in core 1.3.0 test.5
option: All of it in core 1.4.0
why: It decides the version and contract the spec pins, which test the steps join, and which CHANGELOG section it goes in.
plan: Q3

### Q3 · 2026-12-26 20:01 -05:00 · answered
answer: Q1 fixes in core 1.3.0 test.5 after the test.4 fixes; Cade's remake in core 1.4.0
by: Owner

### picks · 2026-12-26 20:01 -05:00
The owner said to use the lead's picks for the rest.

### Q4 · 2026-12-26 20:01 -05:00 · asked
question: Which packs can Cade remake?
suggested: Any Living mod's pack whose mod asks for it on its pack; the test uses the proof pack
option: Every pack registered through core, automatically
option: Only the proof pack for now
why: It decides whether the fields are optional on PackSpec and the refusal tests.
plan: Q4

### Q4 · 2026-12-26 20:01 -05:00 · answered
answer: Any Living mod's pack whose mod asks for it on its pack; the test uses the proof pack
by: picks

### Q5 · 2026-12-26 20:01 -05:00 · asked
question: What counts as unlocked?
suggested: Set up that camp once: the first unpack into a camp marks you for that pack
option: Crafted the pack once (Kiln mark, untried)
option: Built each piece yourself (game build count, untried)
option: Nothing: anyone can give Cade the plans
why: It decides what sets the mark and what must happen before the plans topic shows.
plan: Q5

### Q5 · 2026-12-26 20:01 -05:00 · answered
answer: Set up that camp once: the first unpack into a camp marks you for that pack
by: picks

### Q6 · 2026-12-26 20:01 -05:00 · asked
question: Per player or per world, and does it stay with the pack's mod off?
suggested: Per character, kept in core's own world save; stays while the pack's mod is off
option: For the whole world
option: Kiln game knowledge on the character
why: It decides where the mark is stored and the save and mod-off tests.
plan: Q6

### Q6 · 2026-12-26 20:01 -05:00 · answered
answer: Per character, kept in core's own world save; stays while the pack's mod is off
by: picks

### Q7 · 2026-12-26 20:01 -05:00 · asked
question: What should the quest with Cade be?
suggested: Two talk topics on Cade, no journal entry, nothing to hand in
option: A short journal quest, Plans for Cade
option: Cade takes one pack's materials as the blueprints
why: It decides whether core ships a quest or only dialogue topics, and the talk steps.
plan: Q7

### Q7 · 2026-12-26 20:01 -05:00 · answered
answer: Two talk topics on Cade, no journal entry, nothing to hand in
by: picks

### Q8 · 2026-12-26 20:01 -05:00 · asked
question: How does Cade make the new kit?
suggested: A talk topic shown once he has your plans and you carry 5 Gold Coins; checks the bag fits, takes 5 coins, gives the pack
option: A locked recipe on Cade's crafting screen (needs Kiln SDK 33.28+)
option: The same recipe, open to everyone
why: Topics on game villagers are proven in game; a locked workshop recipe needs a Kiln minimum raise and is unchecked in a client.
kiln-limit: yes
plan: Q8

### Q8 · 2026-12-26 20:01 -05:00 · answered
answer: A talk topic shown once he has your plans and you carry 5 Gold Coins; checks the bag fits, takes 5 coins, gives the pack
by: picks

### Q9 · 2026-12-26 20:01 -05:00 · asked
question: What does a new kit cost?
suggested: 5 Gold Coins, fixed
option: A price setting, 1 to 100 coins
option: Materials instead of coins
why: It decides the price fields and what the test gives the player to pay with.
plan: Q9

### Q9 · 2026-12-26 20:01 -05:00 · answered
answer: 5 Gold Coins, fixed
by: picks

### Q10 · 2026-12-26 20:01 -05:00 · asked
question: When can you get a new kit from Cade?
suggested: Any time, as many as you pay for
option: Only with no pack in the bag and no camp up
option: Only after a loss core saw, one per loss
why: Core sees the bag and camps, not chests; it decides the topic's conditions.
plan: Q10

### Q10 · 2026-12-26 20:01 -05:00 · answered
answer: Any time, as many as you pay for
by: picks

### Q11 · 2026-12-26 20:01 -05:00 · asked
question: What switch and test commands?
suggested: Core switch remake, off on all worlds; legends test remake unlock/reset, legends test fill; legends camps lists packs owed and plans given
option: No switch: follows the pack's mod's switch
option: Switch and unlock command only
why: It decides the switch, the test-only commands and the in-game steps.
plan: Q11

### Q11 · 2026-12-26 20:01 -05:00 · answered
answer: Core switch remake, off on all worlds; legends test remake unlock/reset, legends test fill; legends camps lists packs owed and plans given
by: picks

### Q12 · 2026-12-27 22:54 -05:00 · asked
question: How should test.6 protect a camp so tents can't be destroyed?
suggested: God mode on every piece, in and outside a base, set again each load; a hit step is the proof
option: The same, and core cancels every hit on a camp piece
option: Hold for a small proof build first
option: Drop it from test.6
why: It decides whether core holds god mode on the pieces, whether it listens to every hit, and the new hit step.
kiln-limit: yes
plan: Q12
big: yes

### Q12 · 2026-12-27 23:14 -05:00 · answered
answer: God mode on every piece, in and outside a base, set again each load; a hit step is the proof
by: Owner

### Q13 · 2026-12-27 23:14 -05:00 · asked
question: If a camp piece is gone anyway, what should core do?
suggested: Core takes up what's left, forgets the camp and gives the pack back (owed if the bag is full), and tells you
option: Forget the camp and take up what's left, no pack back
option: No change: only an admin's legends camps pack clears it
why: It decides whether core watches camps all the time, a third way a pack becomes owed, a new line and a test command.
plan: Q13
big: yes

### Q13 · 2026-12-28 09:09 -05:00 · answered
answer: Core takes up what's left, forgets the camp and gives the pack back (owed if the bag is full), and tells you
by: Owner

### Q14 · 2026-12-28 09:09 -05:00 · asked
question: Where should core's camp lines go, since text chat off hid them?
suggested: Kiln's notice on the game's HUD line under +XP, chat fallback, kiln.log kept; one step with text chat off
option: Kiln's notice in the bottom right corner
option: Both a notice and the chat line
option: Chat only; CONTRACT.md tells owners to turn chat on
why: It decides how rules 2, 5 and 6 deliver their lines and every step that reads chat says.
kiln-limit: yes
plan: Q14
big: yes

### Q14 · 2026-12-28 09:10 -05:00 · answered
answer: Kiln's notice on the game's HUD line under +XP, chat fallback, kiln.log kept; one step with text chat off
by: Owner

### Q15 · 2026-12-28 09:10 -05:00 · asked
question: What should the room check do with a thing Kiln can't measure?
suggested: Ask Kiln about each nearby thing; one it can't measure inside a piece's space counts as in the way
option: Anything unmeasured makes it can't tell and refuses
option: Keep it as is, written up
why: It decides RoomFor's handling of unmeasured things, a new offline test and step P's PASS.
plan: Q15
big: yes

### Q15 · 2026-12-28 09:12 -05:00 · answered
answer: Ask Kiln about each nearby thing; one it can't measure inside a piece's space counts as in the way
by: Owner

### Q16 · 2026-12-28 09:12 -05:00 · asked
question: Should the whole-camp ghost while placing be in test.6 or later?
suggested: Prove it in test.6: the proof pack gets one model of the tent, bag and fire; core changes nothing
option: Later, in Lethargy 1.1 with the real kit
option: Later, in core 1.4.0
why: It decides whether the proof mod changes in test.6, the new model and a placing step.
plan: Q16

### Q16 · 2026-12-28 09:12 -05:00 · answered
answer: Prove it in test.6: the proof pack gets one model of the tent, bag and fire; core changes nothing
by: picks

### Q17 · 2026-12-28 09:12 -05:00 · asked
question: Outside a base only core's tap Pack up shows; what should test.6 do?
suggested: Keep core's Pack up as a tap outside a base; step N's PASS changes; a Kiln ask for a hold is drafted for you
option: In a base show only the game's Pick up
option: Hold the camp pack until Kiln has a held prompt
why: It decides where core puts its prompt, step N's PASS and whether a Kiln ask is drafted.
kiln-limit: yes
plan: Q17

### Q17 · 2026-12-28 09:12 -05:00 · answered
answer: Keep core's Pack up as a tap outside a base; step N's PASS changes; a Kiln ask for a hold is drafted for you
by: picks

### Q18 · 2026-12-28 09:12 -05:00 · asked
question: Should plants block a camp?
suggested: No: Scatter_ plants don't count as in the way; rocks and everything else still do
option: Only low plants pass, bushes still block
option: Plants still block, as now
why: It decides which things the room check skips, an offline test and a step.
plan: Q18

### Q18 · 2026-12-28 09:12 -05:00 · answered
answer: No: Scatter_ plants don't count as in the way; rocks and everything else still do
by: picks

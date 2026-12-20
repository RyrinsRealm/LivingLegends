# Interview: Living Legends Core 1.0.4 Per-mod intensity

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-19 18:18 -05:00 · asked
question: Where should each mod's own Gentle, Normal or Harsh be saved?
suggested: In the mod's own settings for that world; core saves only the shared step and draws each mod's dropdown
option: Core saves every mod's step in one Living Legends file for the world
why: It decides whether each mod keeps its numbers next to its step or core has to hand them over.
plan: Q1

### Q1 · 2026-12-19 18:19 -05:00 · answered
answer: In the mod's own settings for that world; core saves only the shared step and draws each mod's dropdown (answered from standing answer living-intensity-per-mod)
by: standing living-intensity-per-mod

### Q2 · 2026-12-19 18:19 -05:00 · asked
question: How does a player link a mod to the shared setting?
suggested: Linked is one more choice in that mod's Intensity dropdown: Linked, Gentle, Normal, Harsh
option: A 'Use the shared setting' tick box beside the mod's dropdown, which greys the dropdown while ticked
why: It decides what the mod saves (one value or two) and what the page and the console accept.
plan: Q2

### Q2 · 2026-12-19 18:46 -05:00 · answered
answer: Linked is one more choice in that mod's Intensity dropdown: Linked, Gentle, Normal, Harsh
by: Marshall

### Q3 · 2026-12-19 18:46 -05:00 · asked
question: Should there be one click that links every mod at once, or unlinks them all?
suggested: Yes, a 'Link every mod' button under the shared setting; no 'unlink all', since an unlinked mod needs its own step picked anyway
option: Both 'Link every mod' and 'Unlink every mod' (unlinking keeps the step each was following)
option: No, each mod is linked on its own
why: It adds a button, a console word and their tests, or leaves them out.
plan: Q3

### Q3 · 2026-12-19 18:48 -05:00 · answered
answer: Yes, a 'Link every mod' button under the shared setting; no 'unlink all'. Picking a step in one mod afterwards unlinks only that mod.
by: Marshall

### Q4 · 2026-12-19 18:48 -05:00 · asked
question: Should the shared setting be saved per world, like the mods' own, or stay one setting for the whole PC (or server)?
suggested: Per world, with the old PC setting copied into each world the first time it opens on 1.0.4; switching to a second world without restarting the game stays out of the steps and is named under Known Kiln limits
option: Per world, but hold for a proof build that hosts one world and then another in one session first
option: Stay one setting per PC or server, as now
why: Today the shared step is per PC while each mod's own is per world, so a linked mod could change when you open another world.
kiln-limit: yes
plan: Q4

### Q4 · 2026-12-19 18:48 -05:00 · answered
answer: Per world, limited to what Kiln has shown: the old PC setting is copied into each world the first time it opens on 1.0.4; switching to a second world without restarting the game stays out of the steps and goes under Known Kiln limits
by: Marshall

### Q5 · 2026-12-19 18:48 -05:00 · asked
question: Which setting should a mod start on in a world that has never picked one?
suggested: Its own Normal; a world that already saved a step (like a Lethargy world) keeps it
option: Linked, so a new mod follows the shared setting until you change it
why: It decides the default every mod registers and what an old world shows after the update.
plan: Q5

### Q5 · 2026-12-19 19:43 -05:00 · answered
answer: Its own Normal; a world that already saved a step (like a Lethargy world) keeps it
by: Marshall

### Q6 · 2026-12-19 19:43 -05:00 · asked
question: Should Off stay one of the intensity steps?
suggested: Off leaves the page: turning a mod off is its own switch. The shared setting starts at Normal, and a save that says Off reads as Normal. Off stays in the code so mods built for 1.0 and 1.1 still load
option: Off stays on the shared setting only; a linked mod does nothing while it is Off
option: Off stays everywhere, in the shared setting and in every mod's dropdown
why: Today the shared step starts Off while Lethargy has no Off and uses its own switch, so the answer decides what a linked mod does on Off.
plan: Q6

### Q6 · 2026-12-19 19:44 -05:00 · answered
answer: Off leaves the page: turning a mod off is its own switch. The shared setting starts at Normal, and a save that says Off reads as Normal. Off stays in the code so mods built for 1.0 and 1.1 still load
by: Marshall

### Q7 · 2026-12-19 19:44 -05:00 · asked
question: When you change the shared setting, how does a linked mod find out?
suggested: Core tells every mod at once, so a linked mod resets its numbers the moment you pick a step
option: Each mod checks the shared setting whenever it needs it, and core tells nobody
why: Without the notice, numbers a mod sets from its step (Lethargy's hours) stay on the old step until something else changes them.
plan: Q7

### Q7 · 2026-12-19 19:44 -05:00 · answered
answer: Core tells every mod at once, so a linked mod resets its numbers the moment you pick a step
by: Marshall

### Q8 · 2026-12-19 19:44 -05:00 · asked
question: Mods built for today's core read one shared step. What should they get after the update?
suggested: The shared step, unchanged, so they keep working; mods that want Linked use the new part, which needs contract 1.2 (add-only), checked with Legends.Supports(1.2, Id)
option: The new contract is 2.0, and mods built for 1.x stop loading until they are rebuilt
why: It decides what the contract, the template and the validator say, and whether any mod breaks on the update.
plan: Q8

### picks · 2026-12-19 19:45 -05:00
The owner said to use the lead's picks for the rest.

### Q8 · 2026-12-19 19:45 -05:00 · answered
answer: The shared step, unchanged, so they keep working; mods that want Linked use the new part, which needs contract 1.2 (add-only), checked with Legends.Supports(1.2, Id)
by: picks

### Q9 · 2026-12-19 19:45 -05:00 · asked
question: Should Lethargy move to the new Linked setting in this round?
suggested: Not in this spec: core 1.0.4 alone, and Lethargy moves in its own thread right after. Core's in-game steps use a stand-in mod that core adds only while a test-only command legends test intensity is on
option: Yes, core 1.0.4 and a Lethargy update together
why: It decides whether the steps can prove linking on a real mod and how many mods this round builds.
plan: Q9

### Q9 · 2026-12-19 19:45 -05:00 · answered
answer: Not in this spec: core 1.0.4 alone, and Lethargy moves in its own thread right after. Core's in-game steps use a stand-in mod that core adds only while a test-only command legends test intensity is on
by: picks

### Q10 · 2026-12-19 19:45 -05:00 · asked
question: What should the console commands be?
suggested: legends intensity lists the shared step and each mod's (for example living-lethargy Linked (Normal)); legends intensity normal sets the shared step; legends intensity <mod> harsh or legends intensity <mod> linked sets one mod; legends intensity link-all links every mod; legends set <mod>:intensity linked works too
option: Only legends set <mod>:intensity <step> for one mod
why: It decides the commands the lead fires in the in-game checks and what goes into KILN-COMMANDS.md.
plan: Q10

### Q10 · 2026-12-19 19:45 -05:00 · answered
answer: legends intensity lists the shared step and each mod's (for example living-lethargy Linked (Normal)); legends intensity normal sets the shared step; legends intensity <mod> harsh or legends intensity <mod> linked sets one mod; legends intensity link-all links every mod; legends set <mod>:intensity linked works too
by: picks

### Q11 · 2026-12-19 19:45 -05:00 · asked
question: What should the Living Legends page and the welcome show?
suggested: The page keeps the shared dropdown at the top, renamed Shared intensity, with 'Mods set to Linked follow this' and the Link every mod button; each mod's block starts with its own Intensity dropdown, showing Linked (Normal) while linked. The welcome's intensity step shows only the shared dropdown and says each mod can be set on its own on the page
option: One list at the top of the page with every mod and its dropdown
option: The welcome also shows every mod's dropdown
why: It decides the text on the page and in the welcome, and what the owner's steps look at.
plan: Q11

### Q11 · 2026-12-19 19:45 -05:00 · answered
answer: The page keeps the shared dropdown at the top, renamed Shared intensity, with 'Mods set to Linked follow this' and the Link every mod button; each mod's block starts with its own Intensity dropdown, showing Linked (Normal) while linked. The welcome's intensity step shows only the shared dropdown and says each mod can be set on its own on the page
by: picks

### Q12 · 2026-12-19 19:45 -05:00 · asked
question: What version is this?
suggested: 1.0.4, as 1.0.3 added contract 1.1 in a patch
option: 1.1.0
why: It decides the version mods depend on and the What's new note.
plan: Q12

### Q12 · 2026-12-19 19:45 -05:00 · answered
answer: 1.0.4, as 1.0.3 added contract 1.1 in a patch
by: picks

# Interview: Living Legends Core 1.0.1

One question at a time. Written with `modkit spec ask` and `modkit spec answer`.

### Q1 · 2026-12-15 23:17 -05:00 · asked
question: How should the Options window move from F8 to a Kiln menu page?
suggested: Hold for a proof: add the page beside F8, remove F8 only after you've seen it work
option: Replace F8 now
option: Keep F8 and skip the menu page
why: Kiln's menu-page API exists since 32.3 behind an opt-in, but no mod's own page has been seen working in a real game.
kiln-limit: yes
plan: Q1

### Q1 · 2026-12-15 23:34 -05:00 · answered
answer: Hold for a proof: add the page beside F8, remove F8 only after you've seen it work
by: Owner

### Q2 · 2026-12-15 23:34 -05:00 · asked
question: Once the menu page works, what should F8 do?
suggested: F8 opens Kiln's menu straight on the Living Legends page
option: F8 does nothing; Insert, then Living Legends on the rail
option: F8 keeps opening the old floating window as well
why: It sets whether the F8 binding stays and what the welcome's Options line says.
plan: Q2

### Q2 · 2026-12-15 23:35 -05:00 · answered
answer: F8 opens Kiln's menu straight on the Living Legends page
by: Owner

### Q3 · 2026-12-15 23:35 -05:00 · asked
question: Which Kiln SDK should 1.0.1 build on?
suggested: 0.2.0-dev.33.4
option: 0.2.0-dev.32.16
option: Newest SDK (33.7 or later)
why: Sets the lowest Kiln a player needs and whether joinEffects can be written.
plan: Q3

### Q3 · 2026-12-15 23:36 -05:00 · answered
answer: 0.2.0-dev.33.4
by: Owner

### Q4 · 2026-12-15 23:36 -05:00 · asked
question: Players who join your world should get the welcome window instead of today's notice. How should it work for them?
suggested: Same welcome window on their own screen the first time they join; seen mark saved on the host's world
option: Window plus the notice as backup
option: No window at join; opened from the Living Legends page
why: Decides whether core syncs the seen mark between host and joined game.
kiln-limit: yes
plan: Q4

### Q4 · 2026-12-15 23:36 -05:00 · answered
answer: Same welcome window on their own screen the first time they join; seen mark saved on the host's world
by: Owner

### picks · 2026-12-15 23:36 -05:00
The owner said to use the lead's picks for the rest.

### Q5 · 2026-12-15 23:37 -05:00 · asked
question: What does a joined player see on the Living Legends page?
suggested: The same settings, read-only, with a line saying the host sets them
why: Decides whether host settings sync to joined games.
plan: Q5

### Q5 · 2026-12-15 23:37 -05:00 · answered
answer: The same settings, read-only, with a line saying the host sets them
by: picks

### Q6 · 2026-12-15 23:37 -05:00 · asked
question: Should the welcome have its own Options switch?
suggested: No switch; it shows once per player per world
why: Series rule says switches start off, which would hide the welcome forever.
plan: Q6

### Q6 · 2026-12-15 23:37 -05:00 · answered
answer: No switch; it shows once per player per world
by: picks

### Q7 · 2026-12-15 23:37 -05:00 · asked
question: Should 1.0.1 declare joinEffects?
suggested: Declare nothing, and add a test that joining writes nothing
why: Declaring makes every server owner approve a change core never makes.
plan: Q7

### Q7 · 2026-12-15 23:37 -05:00 · answered
answer: Declare nothing, and add a test that joining writes nothing
by: picks

### Q8 · 2026-12-15 23:37 -05:00 · asked
question: How are the joined-player checks tested?
suggested: You run the free dedicated server on your PC and join it; the two-player flags check stays open
why: Needs a second game.
plan: Q8

### Q8 · 2026-12-15 23:37 -05:00 · answered
answer: You run the free dedicated server on your PC and join it; the two-player flags check stays open
by: picks

### Q9 · 2026-12-15 23:37 -05:00 · asked
question: What happens to the job, Sidekick and Vanguard fields in docs/legends-format.md?
suggested: Remove them and add one line that older files still load and the keys now belong to the add-ons
why: One doc rule plus an offline check.
plan: Q9

### Q9 · 2026-12-15 23:37 -05:00 · answered
answer: Remove them and add one line that older files still load and the keys now belong to the add-ons
by: picks

### Q10 · 2026-12-15 23:37 -05:00 · asked
question: Which DLL do add-ons reference: one LivingLegends.dll or a split Api.dll?
suggested: Keep the one LivingLegends.dll and correct the spec rule
why: Decides every add-on's csproj reference.
plan: Q10

### Q10 · 2026-12-15 23:37 -05:00 · answered
answer: Keep the one LivingLegends.dll and correct the spec rule
by: picks

### Q11 · 2026-12-15 23:37 -05:00 · asked
question: Is the handoff zip part of 1.0.1?
suggested: Not part of the mod spec; separate chore adding main's removed files (f56c27c) to the existing zip
why: Current zip came from branches, not main.
plan: Q11

### Q11 · 2026-12-15 23:37 -05:00 · answered
answer: Not part of the mod spec; separate chore adding main's removed files (f56c27c) to the existing zip
by: picks

### Q12 · 2026-12-15 23:37 -05:00 · asked
question: Fix ModKit's csproj lookup in 1.0.1?
suggested: Not in this mod; fix ModKit as its own change
why: Tooling, not the mod.
plan: Q12

### Q12 · 2026-12-15 23:37 -05:00 · answered
answer: Not in this mod; fix ModKit as its own change
by: picks

# Question plan: Living Legends Core 1.0.1

Thread core-1.0.1. Written once by the Spec interviewer, 2026-12-15. Ask in this order.
Kiln docs checked: C:\Dev\Enshrouded\_toolchain\docs (Kiln 0.2.0-dev.33.4, mod API 0.2.62; Marshall's game now runs 33.7 per `<game>\kiln\.install.json`), C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md, C:\Dev\Enshrouded\_toolchain\KILN-COMMANDS.md and C:\Dev\Enshrouded\LivingLegends\docs\KILN-READINESS.md (core's readiness file, checked against 33.4).
Standing answers: the project memory folder holds one feedback note (the lead fires test commands with `modkit kiln`, Marshall doesn't type them) and no standing-answer ids, so every question says `standing: none`. The note shapes the spec's steps, not a question.
Settled by the brief and not asked: every system has an Options switch and a console command, new systems start off on existing worlds, test commands fire events on demand, each build gets a new version, anything Kiln can't do yet is marked WAITING and parked, specs promise mouse and keyboard only with one in-game controller check (MODDING-LIMITS, 2026-12-15).
Facts found while planning:
- Core 1.0.0-rc.1 builds on Kiln.Sdk 0.2.0-dev.31.35. The 32.16 SDK is in C:\Dev\Enshrouded\_toolchain\feed and the nuget cache, but core's own nuget.config points at LivingLegends\kiln-feed, which only holds 31.19 to 31.33. Nothing newer than 32.16 is on this PC.
- Menu sections (`Ui.AddMenuSection`) came in 32.3 (mod API 0.2.36) behind `KILNX033`. `joinEffects` came in 32.27 and has no MSBuild property: it goes in a kiln.mod.json in the project folder, which the SDK validates "same rules as the loader". The 32.16 SDK's task DLL has no `joinEffects` string in it, so whether 32.16 lets the key through is unchecked.
- rc.1's review accepted four gaps: the F8 Options window, the joined-player notice, no joinEffects, and no separate LivingLegends.Api.dll (core exports LivingLegends.dll; the 1.0 spec's Rule 1 says Api.dll).
- A handoff zip already exists: C:\Dev\Enshrouded\_staging\legends-handoff-2026-12-15.zip (13:19, before the rc.1 removal merged). It was made from the local branches faction-cold-talk (b5e2f40) and path-points (bd9c172), not from main at f56c27c.
- rc.1's results sheet says "Installed: Not checked: no .csproj with a KilnModId in the mod folder". The root holds LegendsGate.csproj (a pack wrapper with no KilnModId), and the real one is core\LivingLegends.csproj.

## Q1
question: Kiln's menu (Insert) can take a Living Legends page, but no mod's own page has been seen in a real game yet. How should 1.0.1 handle the move off F8?
suggested: Hold for a proof: the first 1.0.1 test build adds the Living Legends page to Kiln's menu beside today's F8 window, and the F8 window goes only after you've seen the page work. If Kiln refuses the page, core logs why and the console commands still work.
option: Limit: stay on the F8 window for 1.0.1 and park the menu page as WAITING
option: Drop the menu page; F8 window stays for good
why: It decides whether the spec has rules and tests for the menu page (one page, installed mods only, a refused page never stops core loading) and whether the old window's code is removed in this version.
kiln-limit: yes (checked: _toolchain\docs\repo-docs\modding\game-look-ui.md "Your own menu section (since 0.2.0-dev.32.3)"; references\versions.md dev.32.3 "not verified in a real game: ... menu sections"; release-notes\0.2.0-dev.32.3.md line 123; references\api-contract.md: KILNX033 "needs its own opt-in ... none is covered by the additive-API promise"; MODDING-LIMITS "Custom in-game windows/menus" row. The API exists; nobody has seen a mod's page drawn in a game.)
standing: none

## Q2
question: Once the menu page works, what should F8 do?
suggested: F8 opens Kiln's menu straight on the Living Legends page
option: F8 does nothing; Insert, then Living Legends on the rail
option: F8 keeps opening the old floating window as well
why: It sets whether the F8 key binding stays (opening the page with Ui.OpenMenuSection) and what the welcome's "Options are on F8" line says, which a test checks.
kiln-limit: no for the key and the open call (checked: game-look-ui.md "Opening it": `Ui.OpenMenuSection(modId)`; KeyBindings already used by core in rc.1). The page itself is Q1's limit.
standing: none

## Q3
question: Which Kiln SDK should 1.0.1 build on?
suggested: 0.2.0-dev.33.4, the version the docs on this PC describe (the files have to be fetched into the feed first). Older Kilns than 33.4 refuse to load core.
option: 0.2.0-dev.32.16, already on this PC (enough for the menu page; it predates joinEffects, so that key may not get through the build)
option: The newest SDK Kiln has released (33.7 or later, matching your game); docs on this PC would need a refresh too
why: It sets the lowest Kiln a player needs (32.16 means mod API 0.2.44, 33.4 means 0.2.62), whether joinEffects can be written (32.27+), and which docs the spec's rules are checked against.
kiln-limit: no (checked: references\versions.md rows dev.32.16 and dev.33.4; _toolchain\feed holds 32.16; core\LivingLegends.csproj is on 31.35; LivingLegends\kiln-feed holds 31.19 to 31.33 only)
standing: none

## Q4
question: Players who join your world should get the welcome window instead of today's notice. How should it work for them?
suggested: Each joined player gets the same welcome window on their own screen the first time they join that world. Closing it marks it seen on the host's world, and the "type legends welcome done" notice goes away. The lead can open it on a joined player's screen on demand for testing.
option: The window, plus the notice as a backup when their game can't open it
option: No window at join; a joined player opens it from the Living Legends page when they want
why: It decides whether core sends the seen mark between the host and each joined game (the joined game opens the window, the host saves "seen"), the test command for opening it on another player, and the offline test that seen is per player.
kiln-limit: yes (checked: references\versions.md dev.32.1 "Not seen in a real game: ... content sync at a real join"; repo-docs\services\mod-values.md: a joined player's game reads its own copy with `ModValues.Synced`, row stats.sync; core's KILN-READINESS.md "What cannot be settled without an in-game test" item 6, ModValues over join on a hosted world. Every piece is documented; none has been seen with a real joined player, and Marshall plays solo.)
standing: none

## Q5
question: What does a joined player see on the Living Legends page?
suggested: The same settings, read-only, with a line saying the host sets them
option: Nothing: the page says "Only the host changes Living Legends settings"
option: Joined players with admin rights can change them
why: It decides whether the host's settings are sent to joined games ([Synced]) and whether core needs a way for a joined admin to change a host setting, each with its own test.
kiln-limit: no for a read-only view (checked: repo-docs\ui.md Kiln menu: "server configs are read-only while connected"; KILN-READINESS row "Config, switches, intensity": `[Synced]`). Admin edits from a joined game have no Kiln route in the docs read; drawn on a joined game it is untried, as in Q4.
standing: none

## Q6
question: Should the welcome have its own Options switch? Your rule is that every system has one and starts off.
suggested: No switch: the welcome is how a player learns to turn things on, so it shows once per player per world whatever the switches say. `legends welcome done` and the "seen" mark stay.
option: A switch that starts on (the one exception to "starts off")
option: A switch that starts off, so nobody sees it until the host turns it on
why: It settles the one clash between the series rule and the welcome, and the test SwitchesStartOffOnExistingWorld either lists the welcome or names it as not a system.
kiln-limit: no (config switch, KILN-READINESS row "Config, switches, intensity")
standing: none

## Q7
question: Core writes nothing into a character or the world when someone joins (the welcome's seen mark is written only when the player closes it). Should 1.0.1 still declare joinEffects?
suggested: Declare nothing, and add a test that joining writes nothing, so a server owner isn't asked to approve a change that never happens
option: Declare "characters", with a line saying core marks the welcome seen when a player closes it
option: Declare "characters" and "world", to cover the story flags add-ons set later
why: joinEffects makes the launcher ask every server owner for a yes before adding core; Kiln's docs say to declare it "when the mod writes into every character that joins". It decides a manifest file in core\ and a test either way.
kiln-limit: no on Kiln 32.27 or later (checked: repo-docs\modding\manifest.md "joinEffects, since 0.2.0-dev.32.27": no MSBuild property, the key goes in core\kiln.mod.json; release-notes\0.2.0-dev.32.27.md). On the 32.16 SDK it is unchecked whether the build lets the key through (Q3).
standing: none

## Q8
question: The joined-player checks (the welcome on a joined game, read-only Options, and `legends flags check` showing one player's flag isn't another's) need a second game. How should they be tested?
suggested: You run the free Enshrouded Dedicated Server with Kiln on your PC and join it from your game, so you are the joined player. That tests the welcome and the read-only page. The two-player flags check stays open until a second player can join.
option: A friend with Kiln and core joins your world for one session and every check runs then
option: Park every joined-player check; they go under Known Kiln limits as not tested
why: It decides which in-game checks and lettered steps the spec has, and whether the lead can fire commands there (the console folder is documented for a solo or hosted world; on a dedicated server the lead would use its own console).
kiln-limit: no (checked: repo-docs\dedicated-servers.md "Install the dedicated server: Steam's Enshrouded Dedicated Server tool"; MOD-BUILDING.md line 60: no dedicated test server set up yet; KILN-COMMANDS.md section 2)
standing: none

## Q9
question: docs\legends-format.md still describes the job, Sidekick and Vanguard fields that left core. What should happen to them?
suggested: Remove them from core's doc and add one line: older chapter files with those keys still load, core skips them, and they now belong to Labor, Liegemen and Lookout
option: Move those sections into a separate file for the add-ons, out of core's doc
option: Remove them with no note
why: It decides one doc rule and an offline check that the format doc names no field core no longer reads.
kiln-limit: no (documentation only)
standing: none

## Q10
question: The 1.0 spec says add-ons build against a separate LivingLegends.Api.dll; rc.1 exports the whole LivingLegends.dll instead. You're about to update every project to 1.0.1. Which should they reference?
suggested: Keep the one LivingLegends.dll (add-ons see only its public LivingLegends.Api types) and correct the spec rule to match
option: Split out LivingLegends.Api.dll now, before the add-ons update
why: It decides what every add-on's .csproj references, which is cheapest to change before you update them all, and a test that the exported types are the API ones.
kiln-limit: no (checked: KILN-READINESS row "Shared code and public APIs": exports listed under `exports`, dependents reference them Private="false")
standing: none

## Q11
question: The Lore, Lookout, Liegemen and Labor handoff zip: is it part of 1.0.1?
suggested: Not part of the mod spec: the lead adds the files rc.1 removed from main (as of commit f56c27c) to the existing legends-handoff-2026-12-15.zip as a "main" folder, as a separate chore
option: Part of 1.0.1, with a check that every removed file is in the zip
option: Leave the zip as it is (it already holds the newer branch code)
why: The current zip came from two local branches, not from main, so code that only lived on main may be missing; the answer decides whether it goes under Rules or Out of scope.
kiln-limit: no (no Kiln feature)
standing: none

## Q12
question: ModKit's install check looks for the .csproj in the mod's top folder, and core's is in core\, so rc.1's "Installed" line was not checked. Fix it in 1.0.1?
suggested: Not in this mod: fix ModKit to find the project with a KilnModId in a subfolder, as its own ModKit change before the 1.0.1 test
option: In 1.0.1: move core's .csproj to the top folder
option: Leave it; the Installed line stays unchecked
why: It decides whether 1.0.1's in-game checks can include "installed version matches", and whether core's folder layout changes.
kiln-limit: no (ModKit tooling, not Kiln)
standing: none

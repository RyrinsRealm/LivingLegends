# Question plan: Living Legends Core 1.0.4

Thread core-1.0.4. Written by the spec interviewer, 2026-12-19. Ask in this order.
Asked for (Marshall, 2026-12-19): Gentle, Normal and Harsh stay, but each Living mod can be set on its own or linked, instead of one setting for the whole suite.
Kiln docs checked: C:\Dev\Enshrouded\_workspace\MODDING-LIMITS.md (a mod's settings window that saves while the game runs, per-world file: Proven, Living Larder), C:\Dev\Enshrouded\LivingLegends\docs\KILN-READINESS.md (config and intensity READY, `Config.RegisterWorld<T>()` per world), C:\Dev\Enshrouded\_toolchain\docs\repo-docs\config.md and modding\lifecycle.md (per-world config; "Not yet run in a game client: hosting a second world after the first").
Code read: core\Settings.cs, core\Api.cs, core\LegendsConfig.cs, core\OptionsWindow.cs, core\LivingLegendsMod.cs, integration\CONTRACT.md, LivingLethargy\Fatigue\LethargySettings.cs and WorldSettings.cs, LivingLethargy\CoreLink.cs (Lethargy registers only switches with core, through the 1.0 Register; its Intensity is its own, per world, set with `lethargy intensity`).
Standing answers: living-intensity-per-mod (each Living mod keeps its own Gentle/Normal/Harsh, saved per world).
Settled and not asked: joined players see the host's values read-only, as now; only an admin changes intensity, as now; `legends set` refuses a bad value and keeps the old one, as now; offline tests first.

## Q1
question: Where should each mod's own Gentle, Normal or Harsh be saved?
suggested: In the mod's own settings for that world, as Lethargy does now; core saves only the shared step and draws each mod's dropdown
option: Core saves every mod's step in one Living Legends file for the world
why: It decides whether each mod keeps its numbers next to its step or core has to hand them over, and what an old Lethargy world already holds.
kiln-limit: no (checked: MODDING-LIMITS.md, per-world settings file Proven in Living Larder; KILN-READINESS.md, RegisterWorld READY)
standing: living-intensity-per-mod

## Q2
question: How does a player link a mod to the shared setting?
suggested: "Linked" is one more choice in that mod's Intensity dropdown: Linked, Gentle, Normal, Harsh
option: A "Use the shared setting" tick box beside the mod's dropdown, which greys the dropdown while ticked
why: It decides what the mod saves (one value or two) and what the page and the console accept.
kiln-limit: no (checked: KILN-READINESS.md and core 1.0.3, the dropdown is already drawn for choices)
standing: none

## Q3
question: Should there be one click that links every mod at once, or unlinks them all?
suggested: Yes, a "Link every mod" button under the shared setting; no "unlink all", since an unlinked mod needs its own step picked anyway
option: Both "Link every mod" and "Unlink every mod" (unlinking keeps the step each was following)
option: No, each mod is linked on its own
why: It adds a button, a console word and their tests, or leaves them out.
kiln-limit: no (checked: KILN-READINESS.md, buttons are in UiKit and already used on the page)
standing: none

## Q4
question: Should the shared setting be saved per world, like the mods' own, or stay one setting for the whole PC (or server)?
suggested: Per world, with the old PC setting copied into each world the first time it opens on 1.0.4; switching to a second world without restarting the game stays out of the steps and is named under Known Kiln limits
option: Per world, but hold for a proof build that hosts one world and then another in one session first
option: Stay one setting per PC or server, as now
why: Today the shared step is per PC while Lethargy's is per world, so a linked mod could change when you open another world.
kiln-limit: yes (checked: MODDING-LIMITS.md, a per-world file is Proven in Living Larder; Kiln's lifecycle.md says hosting a second world after the first has only been run on a lab server, never in a game client. Offer: limit the spec, hold for a proof build, or drop it and stay per PC)
standing: living-intensity-per-mod

## Q5
question: Which setting should a mod start on in a world that has never picked one?
suggested: Its own Normal; a world that already saved a step (like a Lethargy world) keeps it
option: Linked, so a new mod follows the shared setting until you change it
why: It decides the default every mod registers and what an old world shows after the update.
kiln-limit: no
standing: living-intensity-per-mod

## Q6
question: Should Off stay one of the intensity steps?
suggested: Off leaves the page: turning a mod off is its own switch. The shared setting starts at Normal, and a save that says Off reads as Normal. Off stays in the code so mods built for 1.0 and 1.1 still load
option: Off stays on the shared setting only; a linked mod does nothing while it is Off
option: Off stays everywhere, in the shared setting and in every mod's dropdown
why: Today the shared step starts Off, while Lethargy has no Off and uses its own switch, so the answer decides what a linked mod does on Off.
kiln-limit: no
standing: none

## Q7
question: When you change the shared setting, how does a linked mod find out?
suggested: Core tells every mod at once, so a linked mod resets its numbers the moment you pick a step (Lethargy sets its stage hours from its step)
option: Each mod checks the shared setting whenever it needs it, and core tells nobody
why: Without the notice, numbers a mod sets from its step (Lethargy's hours) stay on the old step until something else changes them.
kiln-limit: no (core raises it itself; no Kiln feature needed)
standing: none

## Q8
question: Mods built for today's core read one shared step. What should they get after the update?
suggested: The shared step, unchanged, so they keep working; mods that want Linked use the new part, which needs contract 1.2 (add-only), checked with `Legends.Supports("1.2", Id)`
option: The new contract is 2.0, and mods built for 1.x stop loading until they are rebuilt
why: It decides what the contract, the template and the validator say, and whether any mod breaks on the update.
kiln-limit: no
standing: none

## Q9
question: Should Lethargy move to the new Linked setting in this round?
suggested: Not in this spec: core 1.0.4 alone, and Lethargy moves in its own thread right after. Core's in-game steps use a stand-in mod that core adds only while a test-only command `legends test intensity` is on
option: Yes, core 1.0.4 and a Lethargy update together, and the in-game steps link and unlink Lethargy
why: It decides whether the steps can prove linking on a real mod and how many mods this round builds.
kiln-limit: no
standing: living-intensity-per-mod

## Q10
question: What should the console commands be?
suggested: `legends intensity` lists the shared step and each mod's (for example "living-lethargy Linked (Normal)"); `legends intensity normal` sets the shared step as now; `legends intensity living-lethargy harsh` or `legends intensity living-lethargy linked` sets one mod; `legends set <mod>:intensity linked` works too
option: Only `legends set <mod>:intensity <step>` for one mod; `legends intensity` stays shared-only
why: It decides the commands the lead fires in the in-game checks and what goes into KILN-COMMANDS.md.
kiln-limit: no
standing: none

## Q11
question: What should the Living Legends page and the welcome show?
suggested: The page keeps the shared dropdown at the top, renamed "Shared intensity", with "Mods set to Linked follow this"; each mod's block starts with its own Intensity dropdown, showing "Linked (Normal)" while linked. The welcome's intensity step shows only the shared dropdown and says each mod can be set on its own on the page
option: One list at the top of the page with every mod and its dropdown, the mod blocks unchanged
option: The welcome also shows every mod's dropdown
why: It decides the text on the page and in the welcome, and what the owner's steps look at.
kiln-limit: no (checked: KILN-READINESS.md, dropdowns and text are drawn on the page and welcome today)
standing: none

## Q12
question: What version is this?
suggested: 1.0.4, as 1.0.3 added contract 1.1 in a patch
option: 1.1.0, since the shared setting changes meaning and moves into the world
why: It decides the version mods depend on (`living-legends >=1.0.4`) and the What's new note.
kiln-limit: no
standing: none

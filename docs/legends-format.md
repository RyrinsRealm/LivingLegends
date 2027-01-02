# legends/*.json format (format 1)

A chapter's `legends/` folder holds one or more JSON files. Comments (`//`) and trailing commas are allowed.

Core finds them in any loaded mod that lists `living-legends` as a required dependency, whether the mod is installed as a
folder or a `.kiln`. Only `.json` files directly in `legends/` are read, not ones in a subfolder. A mod or file that can't
be read is skipped, and `legends status` lists it under problems.

```jsonc
{
  "format": 1,
  "chapter": "hawthorn",          // the chapter's short name
  "spoilers": false,              // true for late-game (1.0) content
  "villagers": {
    "carpenter01": {              // the villager key: see `legends villagers` in game
      "name": "Cade Hawthorn",
      "priority": 5,              // 1 to 10, 5 when left out: a pool holds only its top-priority lines
      "greetings": ["I'll keep an eye out. Well. The one."],   // shown as his greeting, rotated
      "farewells": ["Mind the splinters."],                    // said when you walk away after talking
      "idle":      ["Measure twice, cut once. Then cut again."], // now and then while you're near
      "about": {                                               // lines about other villagers, by their key
        "chinesenewyear_trader": ["Mei-Yin? No reason. Why do you ask?"]
      },
      "when": [                                                // lines that only show in a state
        { "if": "side:light",  "greetings": ["Hannah says you're good people."] },
        { "if": "flag:hawthorn.asked_out", "idle": ["She said yes. SHE SAID YES."] },
        { "if": "story:hawthorn.helped>=2", "priority": 8, "greetings": ["Back again? The roof held, thanks to you."] }
      ]
    }
  }
}
```

`{player}` in a line becomes the player's name. A condition in `when` is one of:

- `side:light`, `side:shadow`, `side:none`: the player's own side (`Legends.SideOf`), not the world's.
- `story:<name>`: the player's own story flag `<name>` is not 0. `!story:<name>`: it is 0.
- `story:<name>=<n>` and `story:<name>>=<n>`: the flag is `<n>`, or at least `<n>`.
- `flag:<name>` and `!flag:<name>`: a world flag (set with `Legends.SetFlag(name)`) is set, or isn't.

A bubble over a villager is seen by everyone near him, so a `side:` or `story:` block counts only when it holds for
every player within 40 m. Greetings and goodbyes are the exception while the host's `playerlines` switch is on: Kiln
then picks one for each player, and lines with `{player}` are left out of those.

`"priority"` (1 to 10) goes on a villager, 5 when left out, and on a `when` block, the villager's when left out. A
pool holds only its top-priority lines: a priority 8 line that holds beats every priority 5 line. A file with a
priority outside 1 to 10 isn't loaded, and `legends status` lists it under problems.

Older chapter files with `job`, `role`, `sidekick` or `vanguard` keys still load: core skips those keys, which now belong
to the add-ons (Labor for jobs, Liegemen for Sidekicks, Lookout for Vanguards).

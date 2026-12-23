# legends/*.json format (format 1)

A chapter's `legends/` folder holds one or more JSON files. Comments (`//`) and trailing commas are allowed.

```jsonc
{
  "format": 1,
  "chapter": "hawthorn",          // the chapter's short name
  "spoilers": false,              // true for late-game (1.0) content
  "villagers": {
    "carpenter01": {              // the villager key: see `legends villagers` in game
      "name": "Cade Hawthorn",
      "greetings": ["I'll keep an eye out. Well. The one."],   // shown as his greeting, rotated
      "farewells": ["Mind the splinters."],                    // said when you walk away after talking
      "idle":      ["Measure twice, cut once. Then cut again."], // now and then while you're near
      "about": {                                               // lines about other villagers, by their key
        "chinesenewyear_trader": ["Mei-Yin? No reason. Why do you ask?"]
      },
      "when": [                                                // lines that only show in a state
        { "if": "side:light",  "greetings": ["Hannah says you're good people."] },
        { "if": "flag:hawthorn.asked_out", "idle": ["She said yes. SHE SAID YES."] }
      ]
    }
  }
}
```

`{player}` in a line becomes the player's name. A condition in `when` is one of: `side:light`, `side:shadow`,
`side:none`, `flag:<name>` (a world flag, set with `Legends.SetFlag(name)`; a player's own story flags are not read here), `!flag:<name>`.

Older chapter files with `job`, `role`, `sidekick` or `vanguard` keys still load: core skips those keys, which now belong
to the add-ons (Labor for jobs, Liegemen for Sidekicks, Lookout for Vanguards).

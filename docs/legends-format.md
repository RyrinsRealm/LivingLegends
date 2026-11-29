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
      ],
      "job":  { "stations": ["sawmill"], "range": 25 },        // optional: walks to these when you use them
      "role": null,                                            // optional: "sidekick" or "vanguard"
      "sidekick": {                                            // optional: a Sidekick's answers, said in the bubble
        "follow": ["Right behind you. Mind the low branches."],  // told "Come with me."
        "wait":   ["I'll hold the fort. Well. The tree."],       // told "Wait here."
        "home":   ["Back to the shavings, then."]                // told "Go home."
      }
    }
  }
}
```

`{player}` in a line becomes the player's name. A condition in `when` is one of: `side:light`, `side:shadow`,
`side:none`, `flag:<name>` (a flag a quest or the core set), `!flag:<name>`.

### Sidekicks

A villager with `"role": "sidekick"` becomes a Sidekick in a world once unlocked there. A chapter's quest unlocks one
with the action `{ "call": "legends.unlock_sidekick.<key>" }` (e.g. in its `rewards`), C# with
`Legends.UnlockSidekick("<key>")`. Both set the flag `sidekick.<key>`, so `when` blocks can use `flag:sidekick.<key>`.
The player then finds "Come with me.", "Wait here." and "Go home." in that villager's talk menu. Each player has one
Sidekick at a time.

The `sidekick` lines are optional; with none the villager just does it. Later chapters add to them like other lines,
and `{player}` works. The core's topics cover the design bible's seven Sidekicks and Cade
(`core/quests/sidekicks.json`); a chapter with another Sidekick adds a topic for that villager in its own
`quests/*.json`, with the conditions `{ "predicate": "legends.sidekick.come" }` (also `.wait`, `.home`) and the same
names as `call` actions. They work out the villager from the one talked to, so one dialogue can serve them all.

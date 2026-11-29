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
      },
      "vanguard": {                                            // optional: a Vanguard's lines, tales and switches
        "safer": ["With Oswald on watch, I sleep like a log."],  // said by the base's OTHER villagers
        "tales": {                                             // tales of the raid, by biome; "any" for the rest
          "grassland": [ ["Scavengers at dawn.", "I sent them home lighter."] ],
          "any": [
            ["Something sniffed at the gate.", "It won't again."],
            { "lines": ["Here. One of them dropped it."], "gift": { "item": "Ring_T1_Ring_of_Health", "minTales": 3 } }
          ]
        },
        "aura": "0xefc72030",                                  // optional: the buff in his base (a game buff id)
        "fight": true                                          // optional: false = he guards without fighting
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

### Vanguards

A villager with `"role": "vanguard"` becomes a Vanguard in a world once unlocked there: the quest action
`{ "call": "legends.unlock_vanguard.<key>" }`, or `Legends.UnlockVanguard("<key>")` in C#. Both set the flag
`vanguard.<key>`. Standing in a base that has no Vanguard yet, he then has "Guard this base." in his talk menu, and
"Stand down." once he guards it. One Vanguard per base, and a Vanguard is never a Sidekick at the same time. The core's
topics cover the design bible's five (`core/quests/vanguards.json`); a chapter with another Vanguard adds a topic for
that villager in its own `quests/*.json`, with the conditions `{ "predicate": "legends.vanguard.post" }` and
`legends.vanguard.standdown`, and the same names as `call` actions. `Legends.VanguardOf(position)` gives the key of the
Vanguard guarding the base at a place.

While he guards a base, a player inside it has the **aura**, a protection buff. A chapter can pick another with
`"aura"`: a game buff id as `"0x..."`. The default is Protective Barrier `0xefc72030` ("Increases Physical
Resistance."). Other buffs that fit, from the game's own list:

| Id | Name | What the game says |
| --- | --- | --- |
| `0xefc72030` | Protective Barrier (default) | Increases Physical Resistance. |
| `0x8e1bfb65` | Tower | Incoming physical damage is reduced. (three more Tower ids are hidden buffs) |
| `0xa6483730` | Warden | Incoming magical damage is reduced. (two more Warden ids are hidden buffs) |
| `0xf6cc7240` | Armored | You resist any damage. (likely far too strong) |
| `0xe3b00187` | Earth Aura | Embervale protects the companions around you. |

A player who already has that buff from somewhere else loses it on leaving the base, so a buff players can't get
otherwise is the safer pick.

All of the `vanguard` block is optional, and later chapters add to it like other lines:

- **`safer`**: now and then (about once in four minutes while a player is in the base) another villager of the base,
  near that player, says one of these about the Vanguard.
- **`tales`**: tales of the raid, by biome. A key is one of the game's biomes in lower case: `grassland`, `deepforest`,
  `desert`, `wetland`, `steppes`, `coldheights`, `talltrees`, `ancientland` (`legends biome` in game says which one you
  stand in), or `any`. The base's biome is read at the Vanguard's post. The biome's tales are told there; a base whose
  biome has none gets the `any` tales. A tale is a list of lines, said one by one over his head (6 s each). It can also
  be an object with `lines` and a `gift`: an item (a game item's name such as `Ring_T1_Ring_of_Health`, or a mod
  item's), `count` (default 1), and `minTales`: the tale is told only once the player has heard that many tales from
  this Vanguard, so rarer gifts come later. The gift is given each time that tale is told.
- **`aura`**: above. **`fight`**: `false` keeps him from fighting; by default a Vanguard with a combat body fights a
  hostile that comes within 40 m of his post.

When a tale comes: a player who comes into the base after at least 10 minutes away (out of that base, or out of the
world) has a chance of one. The chance starts at 20% and grows by 10 points with each homecoming in a row without a
tale, up to 60%; after a tale it starts at 20% again, and that player hears no other tale for 20 minutes. A player never
hears the same tale twice in a row from one Vanguard. Each player's tale count per Vanguard is kept with the world.
`{player}` in a tale is the player he tells it to.

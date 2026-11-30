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
      "sidekick": {                                            // optional: a Sidekick's answers, lines and switches
        "follow": ["Right behind you. Mind the low branches."],  // told "Come with me."
        "wait":   ["I'll hold the fort. Well. The tree."],       // told "Wait here."
        "home":   ["Back to the shavings, then."],               // told "Go home."
        "buffs":  ["0x8e1bfb65"],                                // optional: his role's buff near you (game buff ids)
        "biomes": {                                            // optional: lines about where he is, by biome
          "deepforest": ["Good timber. Wasted on trees."],
          "any": ["My boots have seen more of Embervale than I have."]
        },
        "places": {                                            // optional: lines for the game's named places, by kind
          "dungeon": ["I don't like {place}."]                   // {place}: the place's name
        },
        "fight": true                                          // optional: false = he follows without fighting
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
and `{player}` works. The core's topics cover the design bible's seven Sidekicks, Cade and Aunt Braelyn
(`core/quests/sidekicks.json`); a chapter with another Sidekick adds a topic for that villager in its own
`quests/*.json`, with the conditions `{ "predicate": "legends.sidekick.come" }` (also `.wait`, `.home`) and the same
names as `call` actions. They work out the villager from the one talked to, so one dialogue can serve them all. Extra base copies of a crafter have their own templates. Each copy needs its own NPC binding for the talk menu. The commands can select a copy by proximity.

#### Fighting beside you

A Sidekick with a combat body fights beside the player he follows. While things are calm he simply follows (his talk
menu works as ever); from the first hit on the player, or by the player on something hostile, he fights at their side
with the player's own moves, and once no hit was on or by either of them for 15 seconds he goes back to following.
"Wait here." and "Go home." stand him down first. A lethal hit never kills him: he goes down for 20 seconds, gets up
at a quarter of his health and fights on, then follows as before.

Who can fight is the core's list (`core/Fighters.cs`): in this Kiln the villagers on the player's skeleton, so of the
seven Lady LeClair, Marianne, Gabrielle, Kaori, Hugo and Gunther. Valory (a crafter on a skeleton of their own) follows
without fighting until Kiln's next phase, as do the other crafters (Cade). Each fights with one of the three melee
styles there are so far: Lady LeClair, Kaori and Gunther unarmed, Marianne and Hugo with two daggers, Gabrielle with
sword and shield; there is no bow, staff, wand or healing style yet. `"fight": false` keeps a Sidekick from fighting.
`legends sidekicks` says, for each, whether he fights and why not.

#### Role buff

While he follows the player and is within 30 m of them, that player has his role's **buff**: `"buffs"`, a list of the
game's buff ids as `"0x..."`. One buff is on for as long as he is near. A list of more than one takes turns, one at a
time, five minutes each (Valory's songs). It comes off when he waits, goes home or is swapped, when the player leaves,
and while they are farther apart; each player has their own. A later chapter's `"buffs"` replaces an earlier one's.

Buffs that fit the seven roles, from the game's own list (none is a perfect match; the visible ones show in the buff
bar):

| Role | Id | Name | What the game says |
| --- | --- | --- | --- |
| Bard (Valory), stamina | `0x60f203c2` | Reaping | Stamina Regeneration increased (four more Reaping ids) |
| Bard, mana | `0x77f66529` | Mana Over Time | Your body is regenerating over time (also `0xc454e5a0`) |
| Bard, damage | `0x792f6a20` | Blood Rage | Melee weapon damage increased. |
| Necromancer (Lady LeClair) | `0xd98a51cb` | Shroud Resistance | 15% increased Shroud Resistance |
| | `0x917845d0` | Bloodlust | After picking up a Health Orb, each attack deals additional damage. ... |
| | `0x2a09eb22` | Hyperspecialization | Kills grant Focus for Special Abilities. |
| Archer (Marianne) | `0x21073237` | Slice and Dice | Increased damage with next Bow attack. (used up by one shot; back at the next renewal) |
| Guardian tank (Gabrielle) | `0x8e1bfb65` | Tower | Incoming physical damage is reduced. |
| | `0xa6483730` | Warden | Incoming magical damage is reduced. |
| | `0xefc72030` | Protective Barrier | Increases Physical Resistance. (the Vanguards' default aura) |
| Healer (Kaori) | `0x88ddedb4` | Healing Over Time | Your body is regenerating over time (also `0x339519bd`) |
| | `0x0c20af86` | Water Aura | Health regeneration is increased by nearby Water Aura. |
| Thief (Hugo) | `0xe0e95129` | Swiftness | Your attacks deal bonus Cutting damage |
| | `0x792f6a20` | Blood Rage | Melee weapon damage increased. |
| Mage (Gunther) | `0x1aa947c5` | Sting | Increased wand damage. |
| | `0x9511c327` | Blast and Cast | Increased damage with next Staff attack. |
| | `0x16c8ff44` | Storm's Eye | Lightning jumps to recently hit enemies (a hidden buff: no icon) |

The game's food buffs (Meat, Vegetable "Ranged damage bonus", Mushroom "Magic Damage bonus", ...) are left out on
purpose: they sit in the player's food slots. Like the Vanguards' aura, the buff is the core's own share of it (Kiln's
buff grants): when it comes off, the same buff from somewhere else stays on, be it a Vanguard's aura of the same id,
another mod's or the game's own. Kiln's one exception: the same buff given again while the core's share had the later
end goes with it.

#### Biome lines

`"biomes"`: lines about where he is, by biome. The keys are the Vanguards' tale keys (`default` for unpainted terrain, `grassland`, `deepforest`,
`desert`, `wetland`, `steppes`, `coldheights`, `talltrees`, `ancientland`; `legends biome` says which one you stand
in), and `any` for everywhere. While he follows a player within 12 m of him:

- **Into a biome:** once he has been 10 seconds in a biome other than the one he last spoke about, he says one of that
  biome's lines. The biome he sets out from counts as spoken about. A biome with no lines gets none.
- **Now and then:** every 5 to 10 minutes, one of the lines of the biome he is in, or of `any`.
- At most one biome line in 90 seconds, never the same line twice in a row, none mid-fight, and while another player is
  near too, none with `{player}`. Later chapters add lines like other lines.

#### Place lines

`"places"`: lines for the game's named places, the ones a player discovers by walking in (Kiln's places: Hollow Halls,
a village, a district of the capital). The keys are the place's **kind**: `region` (an area the map names without an
icon: a district, a lake, a peak, a ruined village), `dungeon` (Hollow Halls, dungeons, ancient vaults, hidden tombs,
shroud lairs, elixir wells) and `pointofinterest` (villages, camps, farms, mines, caves, enemy camps, flame shrines,
spires, obelisks and the like). Any other key loads but is never said, and the log warns about it at load. `legends
place` says which place you stand in, and its kind. `{place}` in a place line
is the place's name as the game shows it, so `"dungeon": ["I don't like {place}."]` says "I don't like Hollow Halls."
there.

The kind is the key because it is the same in every language and build. A place's name is not: it is the game's text in
the language of the game that hosts the world, and on a dedicated server Kiln's English catalog or, without it, a name
made from the game's template name.

Place lines go with the biome lines, by their rules (while he follows a player within 12 m of him):

- **Into a place:** once he has been 10 seconds in a named place other than the one he last spoke about, he says one of
  the lines for its kind, before any biome line. The place he sets out from counts as spoken about. Leaving a place, or
  a place whose kind has no lines, says nothing. Places nest (a district of the capital): the most specific one counts.
- The now-and-then lines stay the biome's and `any`. One cooldown for both kinds of line: at most one in 90 seconds,
  never the same line twice in a row, none mid-fight, and while another player is near too, none with `{player}`.
  Later chapters add lines like other lines.
- Near the edge of a big place Kiln's answer of where it ends is approximate.

### Vanguards

A villager with `"role": "vanguard"` becomes a Vanguard in a world once unlocked there: the quest action
`{ "call": "legends.unlock_vanguard.<key>" }`, or `Legends.UnlockVanguard("<key>")` in C#. Both set the flag
`vanguard.<key>`. Standing in a base that has no Vanguard yet, he then has "Guard this base." in his talk menu, and
"Stand down." once he guards it. One Vanguard per base, and a Vanguard is never a Sidekick at the same time. The core's
topics cover the design bible's five (`core/quests/vanguards.json`); a chapter with another Vanguard adds a topic for
that villager in its own `quests/*.json`, with the conditions `{ "predicate": "legends.vanguard.post" }` and
`legends.vanguard.standdown`, and the same names as `call` actions. `Legends.VanguardOf(position)` gives the key of the
Vanguard guarding the base at a place. If two guarded bases merge, the first saved post inside the merged base supplies its watch and aura. The other post is suspended. A post also suspends when its base disappears. Splitting or rebuilding the base can reactivate the saved post.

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

The aura is the core's own share of that buff (Kiln's buff grants), so a player who has the same buff from somewhere
else (a Sidekick's buff, another mod, the game) keeps it on leaving the base. Kiln's one exception: the same buff given
again while the aura had the later end goes with the aura, so a buff players can't get otherwise is still the safer
pick.

All of the `vanguard` block is optional, and later chapters add to it like other lines:

- **`safer`**: now and then (about once in four minutes while a player is in the base) another villager of the base,
  near that player, says one of these about the Vanguard.
- **`tales`**: tales of the raid, by biome. A key is one of the game's biomes in lower case: `default`, `grassland`, `deepforest`,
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

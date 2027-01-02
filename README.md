# Suret

An arena roguelite with twelve heroes, each called up the same mountain by a voice of their own. The game was first built for the browser. This repository is its move to Unity.

![Round four in the ruined temple](docs/fight.png)

**Status: early.** Twelve heroes can climb the whole mountain: ten stops, sixty weapons, thirteen kinds of foes, eight places with three maps each, the shop, the blacksmith, the choice of road with its tasks, and nine strangers who may be standing on it. One of three bosses holds the gate half way up, and one of three keepers waits on the summit. Every hero has three of his own up there, thirty-six in all, and each of them asks something about his sin. Each hero has a sin of his own, a power that pulls him into danger. Souls are kept between climbs and spent in a skill tree with three roads, each with a second skill of its own, and a climb can be left and taken up again. The way underground still exists only in the web version. [docs/PORTING.md](docs/PORTING.md) lists what is done and what is next.

| Between two rounds | Then the next road |
|---|---|
| ![The shop](docs/shop.png) | ![Two roads](docs/roads.png) |

## Play it

Open the `unity` folder with Unity 6.7 LTS and choose **Suret > Play** from the menu. **Suret > Watch the bot** lets a simple bot play instead.

| Key | Does |
|---|---|
| WASD or arrows | Walk |
| Mouse | Aim. The hero strikes by himself |
| Space | A short step aside |
| Left click or Q | Charge |
| Right click or E | The second skill, once a road is chosen in the tree |
| P | Pause, or save and leave |

The knight grows stronger while he holds his ground inside the blue circle, and loses it all when he walks out. Charging out keeps half.

## The idea behind the port

The rules never touch Unity. They are plain C# in their own package, and the compiler enforces it: the assembly is built with `noEngineReferences`, and again by `dotnet` on a machine that has no Unity at all.

That makes one useful thing possible. The web version already answers every question the rules can be asked, so it is used as the referee:

1. `tools/export_rules.js` runs the web game's own code on 720 random heroes, half of them in the middle of a fight, and writes down the answers.
2. The C# rules get the same 720 questions.
3. The tests pass only if every number agrees to one part in a billion.

Whole climbs are checked the same way. A bot climbed 60 times in the web game, up to five rounds each, and every key it pressed and every card it bought was written down. The C# climb gets the same hands. The hero, the crowd, the health and the coins must be where they were in the browser to one part in a million, and every shop must offer the same cards at the same price. A second set of eighteen fights puts a stronger knight straight in front of each boss, so that every move of all three is seen, wounded or not; those long fights must agree to a ten-thousandth of a pixel. The three on the summit are tested in the same way, and so are 48 rounds from the upper half of the mountain. The other eleven heroes play 220 rounds on every road of their trees, with every weapon, bare and in full dress, and then stand 198 times in front of their own keepers.

Up there something interesting happens. Sixty foes push each other so hard that a difference in the last digit of one sine doubles again and again until somebody stands elsewhere, and two correct programs part ways. So the exporter plays each of those rounds twice in the web game, the second time with the last digit pushed on purpose, and keeps only the part where the web game still agrees with itself. What is left, half an hour of fighting, is a fair question to ask C#.

 The strangers on the road are asked too: every answer to every one of them, twelve throws of the dice each, down to the words they say.

| Part | What it does |
|---|---|
| `Runtime/Core/Rng.cs` | The only source of chance. Same seed, same game. |
| `Runtime/Core/Loadout.cs` | Weapon, items, sets, skill tree and rune, added up into one list of powers |
| `Runtime/Core/Condition.cs` | What changes during a fight: health, anger, debt |
| `Runtime/Core/Stats.cs` | The final numbers: damage, speed, cooldown |
| `Runtime/Core/Climb*.cs` | What lasts longer than a round: gold, the shop, the roads, the strangers |
| `Runtime/Core/Fight/` | One round, sixty steps a second: hero, blows, elements, foes, tasks, coins |
| `Runtime/Core/SoulTree.cs`, `Saves.cs` | What outlives a climb: souls, learned steps, runes, the climb that was left |
| `Runtime/Data/` | Reads the tables, writes and reads the save |
| `Runtime/Data/Wardrobe.cs` | Puts every frame of a hero together from cut-outs, so what he wears is seen on him. 240 random outfits must match the web game's pixel by pixel |
| `Runtime/Data/Synth.cs` | Renders every sound and the music from recipes and notes. There is not one sound file in this repository |
| `Tests/` | The web game's answers, and small tests for single rules |

A save also holds the state of the dice, so a climb that was left goes on exactly as if it had never stopped. The tests prove it: every recorded climb is written down and read back at each stop, and must still end like the web game's.

All of these are under `packages/com.bartuergovan.suret.core`. The Unity side is in `unity/Assets/Scripts` and only draws: `FightRunner` feeds the rules and passes on what happened, the `View` classes show it. `ShopScreen` and `RoadScreen` draw themselves again after every click, so nothing on them can be out of date.

## Run the tests

With the .NET 8 SDK, no Unity needed:

```
dotnet test dotnet/Suret.Tests
```

In Unity the same tests appear under Window > General > Test Runner > EditMode.

The golden tests were themselves tested. For the first round every number in the loadout and stat rules was changed one at a time, 122 in all, to see whether a test notices. Gaps found that way were closed by adding better questions. Two changes still go unseen and are harmless: a safety floor for health that no real hero can reach, and the length of an array. It also turned up two powers the web game had formulas for but never gave to anyone. They were left out.

## Design choices

- **Totals are counted again from nothing** after every change, never patched. Selling an item cannot leave a forgotten bonus behind.
- **Loadout and Condition are separate** because one changes in the shop and the other sixty times a second.
- **Powers are named numbers** (`"dmg": 0.12`), so a new item is a line of data and not a new class. The price is that a typing mistake in a name is not caught by the compiler. The golden tests catch it.
- **`double`, not `float`.** JavaScript only has 64-bit numbers, and comparing against it should not fail because of rounding.

## Known limits

- The hidden thirteenth hero is not ported yet.
- The climb ends behind the gate at the fifth stop.
- The skills of the other eleven heroes look simpler than in the web version. Their own drawings come later.
- Souls are counted, but there is no skill tree to spend them on.
- The hero is always drawn in the same armor, whatever he wears.
- No sound yet.
- Changing a script while the game is playing in the editor stops that round. Press Stop and Play again.

## Credits and licence

Game idea and design by Bartu Ergovan. Code and drawings were made together with Claude. The code is MIT. The pictures, story and tables are not, see [LICENSE-CONTENT.md](LICENSE-CONTENT.md). The fonts are [Jersey 20](https://github.com/scfried/soft-type-jersey) by The Soft Type Project Authors and [Atkinson Hyperlegible](https://brailleinstitute.org/freefont) by the Braille Institute, both under the SIL Open Font License.

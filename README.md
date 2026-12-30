# Suret

An arena roguelite with twelve heroes, each called up the same mountain by a voice of their own. The game was first built for the browser. This repository is its move to Unity.

**Status: early.** The rules that turn a hero, a weapon and up to eleven worn items into fighting numbers are done and tested. There is nothing to play here yet.

## The idea behind the port

The rules never touch Unity. They are plain C# in their own package, and the compiler enforces it: the assembly is built with `noEngineReferences`, and again by `dotnet` on a machine that has no Unity at all.

That makes one useful thing possible. The web version already answers every question the rules can be asked, so it is used as the referee:

1. `tools/export_rules.js` runs the web game's own code on 720 random heroes, half of them in the middle of a fight, and writes down the answers.
2. The C# rules get the same 720 questions.
3. The tests pass only if every number agrees to one part in a billion.

| Part | What it does |
|---|---|
| `Runtime/Core/Rng.cs` | The only source of chance. Same seed, same game. |
| `Runtime/Core/Loadout.cs` | Weapon, items, sets, skill tree and rune, added up into one list of powers |
| `Runtime/Core/Condition.cs` | What changes during a fight: health, anger, debt |
| `Runtime/Core/Stats.cs` | The final numbers: damage, speed, cooldown |
| `Runtime/Data/RulesJson.cs` | Reads the tables |
| `Tests/` | The web game's answers, and small tests for single rules |

All of these are under `packages/com.bartuergovan.suret.core`.

## Run the tests

With the .NET 8 SDK, no Unity needed:

```
dotnet test dotnet/Suret.Tests
```

In Unity the same tests appear under Window > General > Test Runner > EditMode.

The golden tests were themselves tested: every number in the rules was changed one at a time, 122 in all, to see whether a test notices. Gaps found that way were closed by adding better questions. Two changes still go unseen and are harmless: a safety floor for health that no real hero can reach, and the length of an array. It also turned up two powers the web game had formulas for but never gave to anyone. They were left out.

## Design choices

- **Totals are counted again from nothing** after every change, never patched. Selling an item cannot leave a forgotten bonus behind.
- **Loadout and Condition are separate** because one changes in the shop and the other sixty times a second.
- **Powers are named numbers** (`"dmg": 0.12`), so a new item is a line of data and not a new class. The price is that a typing mistake in a name is not caught by the compiler. The golden tests catch it.
- **`double`, not `float`.** JavaScript only has 64-bit numbers, and comparing against it should not fail because of rounding.

## Known limits

- The hidden thirteenth hero is not ported yet.
- Fights, foes and the shop still exist only in the web version.

## Credits and licence

Game idea and design by Bartu Ergovan. Code and drawings were made together with Claude. The code is MIT. The pictures, story and tables are not, see [LICENSE-CONTENT.md](LICENSE-CONTENT.md).

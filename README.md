# geoCrush

A 2D match-3 game for Android, built in Unity 6.3 LTS. It is a personal learning project, in development, made to
practise mobile game architecture, testing and performance.

| Gameplay | Level complete | Shop |
|---|---|---|
| <img src="Docs/Images/gameplay.png" width="240" alt="An 8x8 board of gems with moves, score and a hammer button"> | <img src="Docs/Images/level-complete.png" width="240" alt="The level complete popup with stars, score and coins earned"> | <img src="Docs/Images/shop.png" width="240" alt="The shop screen with coins, hammers owned and a buy button"> |

Screenshots are from a development build on a Samsung Galaxy S21 FE.

## What is in the game

- **Board:** swipe to swap, matches of three or more, gravity, refill and cascades.
- **Special gems:** line (4 in a row), diagonal (L, T or + shape) and shockwave (5 in a row), plus combos.
- **Levels:** 5 levels defined as data, with score or collect goals, limited moves and 1 to 3 stars.
- **Flow:** main menu, level select, HUD, pause, win and lose popups, Android back button.
- **Progress:** versioned JSON save with migration, a crash-safe write and a fallback for damaged files.
- **Economy:** coins, a shop and a hammer booster.
- **Content:** level backgrounds loaded and released through Addressables.

## How it is built

- **Logic separate from Unity.** Board, scoring, economy and save rules are plain C# in `Game.Core`, which does not
  use the engine. MonoBehaviours in `Game.Runtime` read input and draw.
- **The model reports, the view animates.** A turn is resolved at once into a list of steps (clear, create, fall,
  spawn) that the view then plays back.
- **MVP for screens.** Presenters talk to view interfaces, so they are tested with fake views.
- **Dependencies are passed in.** One `Bootstrap` object creates the services. No singletons and no DI framework.
- **Pooling** for the gems, **sprite atlases** for gems and UI, **ScriptableObjects** for levels and tuning numbers.

## Quality

- 546 EditMode tests over the game logic, presenters, save format and asset setup. There are no PlayMode tests yet.
- Allocation and draw call measurements are logged in [Docs/PERF_LOG.md](Docs/PERF_LOG.md). Most are Editor
  measurements; a full on-device profiling pass is still to be done.
- Design choices and their alternatives are in [Docs/DECISIONS.md](Docs/DECISIONS.md).

## Working with AI

The project is developed with Claude Code and the Unity CLI. I set the direction and rules
([CLAUDE.md](CLAUDE.md), [Docs/AI](Docs/AI)), approve plans and review the results, and builds are checked on a real
phone. Much of the code is written by the AI under those rules, which is why many commits carry a co-author line. The
[notes](Docs/NOTES.md) and code tours in `Docs` are part of how I learn the code.

## Run it

1. Install Git LFS, then clone the repository.
2. Open the project with Unity **6000.3.27f1**.
3. Open `Assets/_Project/Scenes/Level.unity` and press Play. The mouse acts as a finger.
4. Tests: Window > General > Test Runner > EditMode.

## Not done yet

Remote content updates, analytics, ads, in-app purchases and crash reporting, visual effects and audio, on-device
optimization, and a store release.

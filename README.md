# geoCrush

A 2D match-3 game for Android, built in Unity 6.3 LTS. It is a personal learning project, in development, made to
practise mobile game architecture, testing and performance. The code is written with an AI under rules I set (see
[Working with AI](#working-with-ai)).

| Menu | Level map | Gameplay | Level complete | Shop |
|---|---|---|---|---|
| <img src="Docs/Images/menu.jpg" width="170" alt="The main menu with the game title, a coin counter and a Play button"> | <img src="Docs/Images/level-map.jpg" width="170" alt="The level map: five round level nodes on a winding path, with stars under each and Back and Shop buttons"> | <img src="Docs/Images/gameplay.jpg" width="170" alt="An 8x8 board of gems in a frame, with moves, score, goal, a pause button and a hammer button"> | <img src="Docs/Images/level-complete.jpg" width="170" alt="The level complete popup with two of three stars, score, goal, coins earned and three buttons"> | <img src="Docs/Images/shop.jpg" width="170" alt="The shop screen with the coin count, hammers owned and a Buy button priced in coins"> |

Menu, map, gameplay and shop are screenshots from a development build on a Samsung Galaxy S21 FE (the green line on
the gameplay screen is the development FPS meter). The level complete popup is rendered from the Editor at the
phone's resolution, because it needs a won level.

## What is in the game

- **Board:** swipe to swap, or tap a gem and then a neighbour. Matches of three or more, gravity, refill and cascades.
- **Special gems:** line (4 in a row), diagonal (L, T or + shape) and shockwave (5 in a row), plus combos. The gems of
  a 4+ match fly into the new special gem.
- **Feel:** gems fall with gravity and sweep in from left to right, a picked gem glows and breathes, every match
  puffs rock dust tinted by the gem colour, and score, moves and goal update as each cascade wave plays, with a
  floating "+N".
- **Levels:** 5 levels defined as data, with score or collect goals, limited moves and 1 to 3 stars.
- **Flow:** main menu, level map (locked, unlocked and current levels, stars), HUD, pause, win and lose popups,
  Android back button.
- **Progress:** versioned JSON save with migration, a crash-safe write and a fallback for damaged files.
- **Economy:** coins (5 per win, 10 per new star), a shop and a hammer booster.
- **Content:** level data and backgrounds are loaded and released through Addressables and can be hosted remotely:
  I changed a level's picture and move limit on a phone without reinstalling the app, and cached levels still
  load offline.

## How it is built

- **Logic separate from Unity.** Board, scoring, economy, level progress and save rules are plain C# in `Game.Core`,
  which does not use the engine. MonoBehaviours in `Game.Runtime` read input and draw.
- **The model reports, the view animates.** A turn is resolved at once into a list of steps (clear, create, fall,
  spawn) that the view then plays back, wave by wave.
- **MVP for screens.** Presenters talk to view interfaces, so they are tested with fake views.
- **Dependencies are passed in.** One `Bootstrap` object creates the services. No singletons and no DI framework.
- **Pooling** for the gems and the floating texts, **sprite atlases** for gems and UI, **ScriptableObjects** for
  levels and tuning numbers, and one **static TextMeshPro font** (no glyphs are drawn at runtime).
- **Effects stay cheap.** The match dust is a single particle system that is moved and resized onto each match
  instead of one system per match, and it adds no garbage per frame.

## Quality

- 634 EditMode tests over the game logic, presenters, save format, economy and asset setup. There are no PlayMode
  tests yet.
- On the phone the game holds 60 fps (slowest frame 17 ms) in normal play; Android would otherwise run it at 30. No
  per-frame allocation is added by turns or effects (Editor probe). Gameplay is still at about 68 draw calls against
  a budget of 50. All numbers are in [Docs/PERF_LOG.md](Docs/PERF_LOG.md); most are Editor measurements, and a full
  on-device profiling pass is still to be done.
- Design choices and their alternatives are in [Docs/DECISIONS.md](Docs/DECISIONS.md), and what I did and checked
  each session is in [Docs/NOTES.md](Docs/NOTES.md).

## Working with AI

The project is developed with Claude Code and the Unity CLI. I set the direction and rules
([CLAUDE.md](CLAUDE.md), [Docs/AI](Docs/AI)), approve plans and review the results, and builds are checked on a real
phone. Much of the code is written by the AI under those rules, which is why many commits carry a co-author line. The
notes and code tours in [Docs](Docs) are part of how I learn the code.

## Run it

1. Install Git LFS, then clone the repository.
2. Open the project with Unity **6000.3.27f1**.
3. Open `Assets/_Project/Scenes/Level.unity` and press Play. The mouse acts as a finger.
4. Tests: Window > General > Test Runner > EditMode.

On a phone, development builds fetch the level data from a small local web server (`Tools/serve_content.ps1`, on
the same Wi-Fi). Release builds refuse plain `http://` content on purpose, so a shipped build needs an HTTPS host.

## Not done yet

Analytics, ads, in-app purchases and crash reporting; audio; effects for special gems and animation for the UI;
art for the popup panels and the hammer button; on-device optimization; and a store release.

# CODE_TOUR_WEEK5.md — A guided tour of Week 5 (game loop and UI)

Written 2026-11-29. Real code, with a **reading card** for each piece: what it is for, a step table with real values, a
test that tells the same story, and the trap an AI could fall into. Use it with `DEBUGGER_CARD.md`: predict a value,
then check it with a red dot, hover and F10.

## The big picture

```
Main Menu --Play--> Level Select --tap a level--> Gameplay --win/lose popup--> Next Level / Retry / Level Select
     ^                    ^   back                    | HUD: moves, score, goal
     +------ back --------+                          v
                              LevelSession: LevelProgress (score, moves, goal) + PlayerProgress (stars)
```
`AppFlow` decides which page shows. `LevelSession` runs a level. Presenters (plain C#, tested) decide what each button
does; views (MonoBehaviours) only show things and report clicks.

## Part 1 — `AppFlow.PlayLevel` and `ApplyScreen` (`Runtime/App/AppFlow.cs`)
```csharp
public void PlayLevel(int levelIndex)
{
    _navigator.Go(AppScreen.Gameplay);
    _session.StartLevel(levelIndex);
}

private void ApplyScreen(AppScreen screen)
{
    for (var i = 0; i < _screens.Length; i++)
    {
        if (_screens[i].Screen == screen) _screens[i].Show(); else _screens[i].Hide();
    }
    _board.SetInputEnabled(screen == AppScreen.Gameplay);
    ...close Pause / Win / Lose popups when leaving gameplay...
}
```
- **For:** tapping a level switches to the Gameplay page and starts that level; only the right page is visible, and the
  board only listens to swipes on the game page.
- **Steps** (on Level Select, `PlayLevel(1)`): `Go(Gameplay)` sets `Current` and raises `ScreenChanged`; `ApplyScreen`
  hides the menu pages, shows the HUD and gems, turns input on; `StartLevel(1)` builds the board.
- **Test story:** none for `AppFlow` itself (it is a scene object). Its pieces have tests: `ScreenNavigatorTests`,
  `LevelSelectPresenterTests`. A Play-mode check lives outside the repo: a real PlayMode test is still to do.
- **Trap, and a correction:** I wrote a comment claiming the order of the two lines in `PlayLevel` matters. I **measured**
  it (swapped the lines, started a level, compared the sprite renderers and the HUD): same result. The comment now says
  the order is a safe habit, not a requirement. *A claim in a comment needs checking like any other claim.*

## Part 2 — `LevelProgress.ApplyTurn` (`Core/Level/LevelProgress.cs`)
```csharp
if (State != LevelState.InProgress) return;
var progressBefore = GoalProgress;
Moves.Consume();
var points = _rules.Calculate(steps);
if (points > 0) { Score += points; ScoreChanged?.Invoke(Score); }
if (GoalType == LevelGoalType.CollectColor) Collected += CountCleared(steps, GoalColor);
if (GoalProgress != progressBefore) GoalProgressChanged?.Invoke(GoalProgress);
if (GoalProgress >= GoalAmount) SetState(LevelState.Won);
else if (Moves.Remaining == 0) SetState(LevelState.Lost);
```
- **For:** called after every accepted swap: uses a move, adds points and collected gems, tells the HUD, decides won or lost.
- **Steps** (goal 30, 1 move, a turn worth 30 points): after `Consume` Remaining is 0; after `Score += points` Score and
  GoalProgress are 30; the `if` is true so `Won` is set and the `else if` never runs. *Checked in the debugger.*
- **Test story:** `ApplyTurn_GoalReachedOnTheLastMove_WinsInsteadOfLosing`: the last move reaches the goal, so it is a win.
  Checking "lost" first fails exactly this test (proved by changing the order on purpose).
- **Trap:** swapping the last two checks, or removing the early `return` (then a finished level keeps scoring).

## Part 3 — `ScoreRules.Calculate` (`Core/Level/ScoreRules.cs`)
```csharp
var total = 0; var wave = 1; var previousWasSpawn = false;
for (var i = 0; i < steps.Count; i++)
{
    var kind = steps[i].Kind;
    if (kind == BoardStepKind.Clear)
    {
        if (previousWasSpawn) wave++;
        total += _pointsPerGem * Math.Min(wave, _maxWaveMultiplier);
    }
    else if (kind == BoardStepKind.Create) total += _specialBonus;
    previousWasSpawn = kind == BoardStepKind.Spawn;
}
```
- **For:** turns a turn's recorded steps into points: 10 per gem, times the cascade wave (capped at x2), plus a bonus per
  new special gem.
- **Steps:** Clear Clear Clear, Spawn Spawn Spawn, Clear Clear Clear: the first three clears are wave 1 (3 x 10 = 30);
  a Clear right after a Spawn starts wave 2 (3 x 10 x 2 = 60); total 90.
- **A full trace** (Clear x3, Create, Spawn x3, Clear x3, Spawn x3, Clear x3):

  | Steps | wave | Gem value | Running total |
  |---|---|---|---|
  | Clear x3 | 1 | 10 x 1 each | 30 |
  | Create | 1 | +50 bonus | 80 |
  | Spawn x3 | | `previousWasSpawn` becomes true | 80 |
  | Clear x3 | 2 (`wave++` at the first one) | 10 x 2 each | 140 |
  | Spawn x3 | | | 140 |
  | Clear x3 | 3, capped: `Math.Min(3, 2)` = 2 | 10 x 2 each | 200 |

  A **wave** is one full round of the board (clear, fall, refill). Every gem of a wave counts the same.
- **Test story:** `Calculate_Cascade_SecondWaveCountsDoubleAndLaterWavesStayAtDoubleByDefault`.
- **Trap:** the cap. Without it a lucky cascade won level 1 in two turns (seen on the phone). The cap and the level goals
  were chosen by measuring virtual players (`LevelBalanceTests`), not by guessing.

## Part 4 — A presenter: `LevelSelectPresenter` (`Core/UI/LevelSelectPresenter.cs`)
```csharp
private void HandleLevelClicked(int levelIndex)
{
    if (levelIndex < 0 || levelIndex >= _player.LevelCount) return;
    if (_player.IsUnlocked(levelIndex)) _flow.PlayLevel(levelIndex);
}
```
- **For:** the screen reports "button N was tapped"; the presenter decides what that means: ignore a bad index, ignore a
  locked level, otherwise start it.
- **Why a presenter:** it is plain C# (no scene), so a test can use a fake view and a real `PlayerProgress`.
- **Test story:** `LevelClicked_LockedLevel_DoesNothing` (removing the `IsUnlocked` check fails exactly this test) and
  `LevelClicked_IndexOutsideTheLevels_DoesNothingAndDoesNotThrow`.
- **Trap:** putting this rule in the button view ("logic in views", R9): then it needs a scene to test.

## Part 5 — The back button (`Runtime/UI/PopupManager.cs`)
```csharp
public void HandleBackPress()
{
    if (_stack.Count > 0) _stack.CloseTopOnBack();
    else BackPressedWithoutPopup?.Invoke();
}
```
- **For:** a popup gets the back press first (a win or lose popup refuses it and stays); with no popup open, `AppFlow`
  decides: Level Select goes back to the menu, a level opens the Pause popup.
- **The bug story:** on the phone the first back press after launch was lost. The cause was reading only
  `Keyboard.current`; the phone has six keyboard-type devices. The fix checks Escape on all of them (6 of 6 first
  presses worked afterwards). I had first called it an `adb` artifact, and I was wrong: you confirmed it with a real
  gesture. *Verify with the real thing before blaming the test tool.*
- **Test story:** `CloseTopOnBack_EndPopup_StaysOpen` for the refusing rule; the key reading itself needs a phone.

## Week 5 lessons (for interviews)
1. **Measure before you optimize.** Four ideas, two dropped by the numbers (HUD canvas split: 0.01 ms; raycast cleanup:
   nothing to fix); the one fix (a UI atlas) cut Level Select from 15-16 batches to 8.
2. **Tune with simulation, not guesses.** Two virtual players (random and greedy) and `LevelBalanceTests` keep the five
   levels inside designed win-rate bands.
3. **Keep logic out of views.** Presenters decide, views show; the presenters are tested without a scene.
4. **Check your own claims.** Two comments and one diagnosis turned out wrong when tested; the fix was to test.
5. **Order matters when one step writes what another reads:** the stars are recorded before the win popup opens, because
   the popup asks whether the next level is unlocked as it opens (`StateChanged_Won_RecordsTheStarsBeforeThePopupOpens`).

## AI-supervision checklist additions
- Does a comment or the AI's explanation make a claim ("this order is required")? Can you test it in two minutes?
- Is a number a guess? Is there a test or a measurement behind it?
- Does a rule live in a view instead of a presenter or model?
- Would the code still be right on the **first** try after launch, on the **real device**, with the **real input**?

## Week 5 review (2026-11-29): about 4 of 5
Wave multiplier needed a trace (right total by luck); the stars-before-popup order, star thresholds, back-button cases and the measure-first decisions were all correct.

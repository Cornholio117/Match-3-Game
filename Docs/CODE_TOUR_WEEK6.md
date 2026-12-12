# CODE_TOUR_WEEK6.md — A guided tour of Week 6 (save, economy, content, polish)

Written 2026-12-12, from the week 6 review session. Real code, with a **reading card** for each piece: what it is for,
a step table with real values, a test that tells the same story, and the trap an AI could fall into. Each part also
keeps the questions we asked and how they went, so you can cover the answers and try again before an interview.

**Not covered yet:** the score waves (`BoardWave`, `ScoreRules.PointsForWave`, `ScoreFeedbackPresenter`: the HUD
preview that adds up per cascade wave and must match the real score at the end). That part is for a later session.

## The big picture of week 6

```
Win a level --> RewardCalculator (coins) --> Wallet --> SaveSnapshot --> SaveMigrator --> file on the phone
Match gems  --> BoardStep list --> BoardView plays waves --> PieceTweener (gem motion) + MatchAreas (dust)
Shop screen --> Buy button (SinkingButton) --> Wallet / BoosterInventory
```

---

## Part 1 — `RewardCalculator.ForWin` (`Core/Economy/RewardCalculator.cs`)

```csharp
var newStars = Math.Max(0, starsEarned - bestStarsBefore);
return _rules.WinReward + _rules.NewStarReward * newStars;
```

- **For:** what a won level pays: a flat reward every time (replays pay, so the player can always save up) plus a
  bonus for each star **above** the best they had before.
- **Steps** (`WinReward = 5`, `NewStarReward = 10`):

| Best before | Stars earned | `newStars` | Coins |
|---|---|---|---|
| 1 | 3 | 2 | 5 + 10 × 2 = **25** |
| 3 | 1 | `Math.Max(0, -2)` = 0 | **5** |
| 3 | 1, with `Math.Max` deleted | -2 | 5 + 10 × (-2) = **-15** |

- **Test story:** `ForWin_BestStarsBeforeAndStarsEarned_PaysTheExpectedCoins` (a table of before / earned / expected) and
  `ForWin_StarsOutOfRange_Throws`.
- **Trap:** a subtraction that feeds a reward. Without the clamp, winning a replay with fewer stars would **take coins
  away**. *Whenever a subtraction feeds a reward, ask what happens when it goes negative.*
- **The review:** Q1 25 correct. Q2 5 correct, with the right reason (the negative number).

## Part 2 — `SaveMigrations.V1ToV2` and `SaveMigrator.TryMigrate` (`Core/Save/`)

```csharp
public static SaveSnapshot V1ToV2(SaveSnapshot old)
{
    return new SaveSnapshot(2, old.LevelStars, 0, 0);
}
```
```csharp
if (input.Version < 1)              return MigrationResult.Invalid;
if (input.Version > CurrentVersion) return MigrationResult.TooNew;

for (var version = input.Version; version < CurrentVersion; version++)
{
    snapshot = _steps[version - 1](snapshot);
    if (snapshot == null || snapshot.Version != version + 1)
        throw new InvalidOperationException($"The migration step from version {version} must return version {version + 1}.");
}
```

- **For:** a save written by an older version of the game is brought up to today's format, **one version at a time**,
  like a conveyor belt of patches. A version 1 save had only stars; version 2 adds coins and hammers, which start at 0.
- **Steps** (a game with 3 steps, so `CurrentVersion = 4`; a version 1 save arrives):

| `version` | Step run | Result |
|---|---|---|
| 1 | `_steps[0]` (v1 to v2) | a version 2 snapshot |
| 2 | `_steps[1]` (v2 to v3) | a version 3 snapshot |
| 3 | `_steps[2]` (v3 to v4) | a version 4 snapshot; the loop ends |

  With `CurrentVersion = 2`: version 0 gives `Invalid`, version 2 gives the same data back, version 3 gives `TooNew`
  (and `output` is `null`).
- **Test story:** `V1ToV2_KeepsTheStarsAndStartsCoinsAndHammersAtZero`,
  `TryMigrate_VersionOneSnapshot_ComesOutAsVersionTwo`, `Load_OldVersionOneFile_RestoresTheStarsAndLeavesCoinsAtZero`,
  and in `SaveMigratorTests`: `TryMigrate_NewerThanTheGameKnows_IsRefusedAndNothingIsChanged`,
  `TryMigrate_StepThatForgetsToBumpTheVersion_Throws`.
- **Traps:**
  1. **Editing an old step.** A player already on version 2 will not run `V1ToV2` again, so after the edit "version 2"
     would mean two different things. Old steps are history: add a new step, never rewrite one.
  2. **A forgotten version bump** (`new SaveSnapshot(1, ...)`). The `snapshot.Version != version + 1` check is a smoke
     alarm: without it the file would still say version 1, the next launch would run `V1ToV2` again, and **coins would
     be wiped on every launch**.
  3. **Reading a save from a newer game** (`TooNew`). An old build cannot know what the new fields mean; saving it back
     would silently drop them. Refuse, keep a backup, start from defaults.
- **The review:** Q3 stars `[3, 1, 0]`, coins 0, hammers 0 (half right: the coins and hammers are new fields). Why not
  edit it: right instinct, and now the exact reason. Q4 and Q5 were mixed up with each other (the `TooNew` guard
  and the thrown message). Q6 `Invalid`, same data, `TooNew`: all correct.

## Part 3 — `MatchAreas` (`Core/Board/MatchAreas.cs`): the area under each dust puff

```csharp
// index = y * width + x          x = index % width          y = index / width
while (top > 0)                                    // while the pile of "gems to visit" is not empty
{
    var index = _stack[--top];                     // take one off the pile
    ...                                            // count it, widen the min/max x and y
    if (x > 0 && _marked[index - 1]) Take(index - 1, ref top);                   // left
    if (x < _width - 1 && _marked[index + 1]) Take(index + 1, ref top);          // right
    if (y > 0 && _marked[index - _width]) Take(index - _width, ref top);         // below
    if (y < height - 1 && _marked[index + _width]) Take(index + _width, ref top);// above
}
...
private void Take(int index, ref int top)
{
    _marked[index] = false;                        // cross it off the checklist
    _colorCounts[(int)_colors[index]]++;
    _stack[top++] = index;                         // put it on the pile
}
```

- **For:** the cleared gems of a wave become **areas of touching cells** (a flood fill), so the dust emits one puff per
  match, sized and placed from the area's box: `Width = MaxX - MinX + 1`, `CenterX = (MinX + MaxX) * 0.5`.
- **Steps** (8 wide; a row of 3 cleared gems at `(2,5) (3,5) (4,5)`, indexes 42, 43, 44):

| Step | Pile | Gem taken | What it finds |
|---|---|---|---|
| start | `[42]` | | |
| 1 | `[]` | 42 | left (41) not cleared; right (43) is: push 43 |
| 2 | `[43]` | 43 | right (44) is cleared: push 44 |
| 3 | `[44]` | 44 | nothing new |
| end | `[]` | | 3 gems, x 2 to 4, y 5 to 5: width 3, height 1, centre `(3, 5)` |

- **Test story:** `MatchAreasTests`: `Find_RowOfThree_OneAreaThreeWideOneHigh`, `Find_LShape_...`,
  `Find_TwoSeparateMatches_TwoAreas`, `Find_DiagonalNeighbours_AreSeparateAreas`,
  `Find_SameSizeWaveAgain_AllocatesNothing` (100 repeated waves allocate 0 bytes).
- **Traps:**
  1. **Deleting `_marked[index] = false`** (the tick). Gem A sees B and goes to B; B sees A still on the list and goes
     back: **an endless loop, the phone freezes** on the first match. *For every `while` loop ask: what makes this stop?*
     Here: the pile is empty, which only happens because each gem is ticked off the first time it is visited.
  2. **Removing an edge check** (`x > 0`). On a flat list, `index - 1` for a gem at the far left of row 1 (seat 8) is
     seat 7, the far **right** of the row below. Two matches in opposite corners would join into one giant area, and
     no crash would warn you. *Every `index ± 1` on a flat grid needs an edge check next to it.*
- **The review:** index of `(3, 2)` on an 8-wide board is **19** (first answer 22: mixed up the pieces; `2 * 8 + 3`).
  Seat 10 is `(2, 1)` correct. Width, height and centre of the example: correct. Far right has `x = 7`: correct.
  The maths is hard for you: you do not need to calculate, only to recognise the pattern and test it with one example.

## Part 4 — `PieceTweener.Apply` and `BoardMotion.EaseInQuad` (`Runtime/Board/PieceTweener.cs`, `Core/Board/BoardMotion.cs`)

```csharp
var elapsed = now - tween.Start;           // how long since my job started
if (elapsed < 0f) return false;            // negative: my turn has not come yet
var t = elapsed / tween.Duration;          // progress bar: 0 = just started, 1 = done
piece.transform.position = Vector3.Lerp(tween.From, tween.To, BoardMotion.EaseInQuad(t));

public static float EaseInQuad(float t) => t * t;     // "starts slowly, speeds up" (it also clamps t to 0..1)
```

- **For:** every moving gem has its own job card (`Start`, `Duration`, `From`, `To`). The animations overlap because
  there are many cards at once; the left-to-right column sweep is just each column's card starting a little later.
  `Start` is the departure time (a moment on the clock), `Duration` is the length of the journey, `now` is the clock.
- **Steps** (a fall with `Start = 1.0`, `Duration = 0.2`):

| `now` | `elapsed = now - Start` | `t = elapsed / Duration` | `EaseInQuad(t)` | Distance covered |
|---|---|---|---|---|
| 1.05 | 0.05 | 0.25 | 0.0625 | 6% |
| 1.1 | 0.1 | 0.5 | 0.25 | 25% (a straight line would be 50%) |
| 1.2 | 0.2 | 1.0 | 1.0 | 100% |

- **Test story:** `EaseInQuad_Time_StartsSlowlyAndSpeedsUp`, `EaseOutQuad_Time_StartsFastAndEndsSoftly` (`BoardMotionTests`).
- **Trap:** `EaseInQuad(t) => t + t`. It gives 1.0 at `t = 0.5` and 2.0 at `t = 1`. `Vector3.Lerp` clamps, so the gem
  arrives in **half the time at a steady "elevator" speed** and then waits, with no gravity feel and wrong timing.
  *The test for any easing function: 0 at `t = 0`, 1 at `t = 1`, and it stays between 0 and 1 in between.*
- **The review:** the first `t` answer used `0.5` instead of `0.05` (a decimal slip, and a `t` above 1 is a red flag:
  progress cannot be 250%). Second time: `elapsed = 0.1`, `t = 0.5` correct. `EaseInQuad(0.5) = 0.25`, and the gem is
  **behind** the straight-line gem: correct. The `t + t` results (1 and 2) were right, and "like an elevator" was
  exactly the right guess.

## Part 5 — `SinkingButton.DoStateTransition` (`Runtime/UI/SinkingButton.cs`)

```csharp
protected override void DoStateTransition(SelectionState state, bool instant)
{
    base.DoStateTransition(state, instant);        // the normal Button thing first: swap to the pressed or grey art
    ...
    var sunk = state == SelectionState.Pressed || state == SelectionState.Disabled;
    _content.anchoredPosition = sunk ? _restPosition + _sinkOffset : _restPosition;
}
```

- **For:** the Buy button's price is live text (not painted into the art). When the pressed or unavailable art shows the
  button pushed down 7 px, the price label moves down by the same amount. A `Button` subclass is like a prefab variant:
  everything from the original, plus its extras. Unity calls this method on every state change; no `Update`.
- **Steps** (`_restPosition = (0, 0)`, `_sinkOffset = (0, -7)`): Normal gives `(0, 0)`; Pressed gives `(0, -7)`;
  Disabled gives `(0, -7)`; back to Normal gives `(0, 0)`.
- **Test story:** none (a view; checked in Play mode renders and on the phone: holding Buy showed the price sunk).
- **Traps:**
  1. **Deleting the `base.` call.** The pressed and grey art would never show, while the price still moves.
     *Whenever you see `override`, look for the `base.` call.*
  2. **`sunk ? _content.anchoredPosition + _sinkOffset : ...`** (adding to the current position instead of the saved
     resting position). Unity can call this method more than once for the same state, so the label would drift:
     `(0, -7)`, then `(0, -14)`, and so on. *For anything Unity can call twice, ask: is the result the same if it runs
     twice? Code that sets a fixed result is safe; code that adds to the current value drifts.* It is the difference
     between `position += down` and `position = rest + down`.
- **The review:** deleting `base.`: "it wouldn't change its look when pressed" (correct). Pressed `(0, -7)`, Normal
  `(0, 0)`: correct. The drifting bug: first guess was that it stays at `(0, -7)`; it goes to `(0, -14)`.

---

## The reviewer's checklist (collected from the traps above)

When an AI hands you a change, read it with these questions:

1. **A subtraction feeding a reward or a count:** can it go negative? Is there a clamp?
2. **A version number or a format:** was it bumped? Was an *old* step edited (it must not be)?
3. **A `while` or recursive loop:** what makes it stop? Is every item crossed off the first time it is visited?
4. **Index maths on a flat grid (`index ± 1`, `± width`):** is there an edge check for each direction?
5. **Animation maths:** is `t` between 0 and 1? Does the easing give 0 at the start and 1 at the end?
6. **An `override`:** is the `base.` call still there?
7. **Code Unity may call twice** (`OnEnable`, state changes, events): is the result the same if it runs twice?
8. **Read the tests first.** Does a test tell this story? If a bug was planted (as in the exercises), would a test fail?

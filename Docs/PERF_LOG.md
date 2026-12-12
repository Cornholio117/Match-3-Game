# PERF_LOG.md — Profiling and optimization log

All measurements on the **test device** unless stated. Development build, Profiler attached, same level each time.

**Test device:** <model> · Android <version> · <RAM> GB · <GPU>
**Test scene:** <level / scenario, e.g. "Level 5, 20 moves with cascades">

## Budgets

| Metric | Budget |
|---|---|
| Frame time (CPU main thread) | ≤ 16.6 ms (60 fps) |
| GC Alloc per frame (gameplay) | 0 B |
| Draw calls / batches (gameplay) | ≤ 50 |
| Memory (total used) | ≤ <set in week 8> MB |
| Cold start to main menu | ≤ <set in week 8> s |
| AAB download size | ≤ <set in week 8> MB |

## Measurements

| Date | Change | Metric | Before | After | Notes |
|---|---|---|---|---|---|
| | Baseline | Frame time | | | |
| | Baseline | GC Alloc / frame | | | |
| | Baseline | Batches | | | |
| | Baseline | Memory | | | |
| | Baseline | Cold start | | | |
| | Baseline | Build size | | | |

### Week 5 UI performance (Unity Editor Play mode, Game view 1404x790, `UnityStats` + `ProfilerRecorder`)

Method: a probe walks the app through six scenarios (Main Menu idle, Level Select idle, Gameplay idle, HUD only with the board hidden, 3 real turns, Pause popup open) for 150 frames each (the turn scenario until three turns finish), and records per scenario: batches, draw calls and SetPass calls (`UnityStats`), `Canvas.BuildBatch` and `Layout` marker times (`ProfilerRecorder`), and managed allocation per frame (`GC.GetAllocatedBytesForCurrentThread`, no allocation in the probe itself). Editor numbers, not device numbers: re-measure on the phone in week 8. "Batches" includes a baseline of about 3 to 4 from the camera and 2D renderer, so the UI part is the difference.

| Date | Change | Metric | Before | After | Notes |
|---|---|---|---|---|---|
| 2026-11-26 | UI sprites packed in `SPR_Atlas_UI`: own 9-slice button (`SPR_UI_Button`) replaces Unity's built-in sprite (which cannot be atlased), `SPR_UI_Star`, and a solid fill (`SPR_UI_Solid`) replaces the default white texture of backgrounds and dims | Level Select batches | 15-16 | 8 | SetPass calls 12-13 to 8. After only the button and the star: 13, so the default white texture was the bigger cause |
| 2026-11-26 | same | Main Menu batches | 6 | 4 | SetPass 5 to 4 |
| 2026-11-26 | same | HUD only (board hidden) batches | 5 | 4 | SetPass 5 to 4 |
| 2026-11-26 | same | Pause popup scenario batches | 72-74 | 71 | includes the 64 board draw calls |
| 2026-11-26 | (measured, not changed) | HUD canvas rebuild per turn | 0.01 ms | n/a | `Canvas.BuildBatch`, 1 to 2 rebuilds per 3 turns |
| 2026-11-26 | (measured, not changed) | UI managed GC alloc / frame | 0 B | 0 B | on every screen |
| 2026-11-26 | (audited, not changed) | Raycast targets | 25 of 76 graphics | 25 | all 25 needed: 10 buttons, 5 lock overlays, 5 page and popup blockers, plus the pause button |

**Decisions made from the numbers**
- **Split the HUD into static and dynamic canvases: not done.** The labels change once per turn and the whole HUD canvas rebuild costs 0.01 ms; a split would add a nested canvas for no measurable gain. To revisit only if the device shows a rebuild cost.
- **Raycast Target cleanup: nothing to do.** Text, stars and panels were created with it off; only graphics that must catch or block touches have it on.
- **UI atlas: done**, because it halved Level Select's batches.

**Open items**
- **Gameplay draw calls: 68-69 against the budget of 50 (the 64 gems are separate draw calls; SetPass is only 5 to 6 because the SRP Batcher is on).** Turning dynamic batching on in the URP asset did not change it (68). To investigate in week 8 on the device (for example one mesh for the board, or checking why the 2D renderer does not merge the gem sprites).
- TextMeshPro text uses its own font atlas texture, which cannot go into the sprite atlas, so text and images still alternate between two textures.

### Week 6 motion polish, session 1 (Galaxy S21 FE, development build, `FpsMeter` readout; Editor for allocations)

Method: the `FpsMeter` label counts frames over one second and shows the slowest frame. The "before" build was the same game without the frame rate setting; "after" has the target set and the new board animation. Phone numbers, display set to 60 Hz. The allocation check is the Week 4 probe (6 swap turns, `GC Allocated In Frame`, difference between turn frames and idle frames).

| Date | Change | Metric | Before | After | Notes |
|---|---|---|---|---|---|
| 2026-12-09 | `Application.targetFrameRate` = 60 (Android defaults to 30 when unset) | Frame rate, gameplay screen | 30 fps | 60 fps | idle on level 1 |
| 2026-12-09 | same | Slowest frame in a 1 s window | 33 ms | 17 ms | idle; during 6 played moves every window read 60 fps / 17 ms except one window of 58 fps / 50 ms (a single hitch, not investigated) |
| 2026-12-09 | Overlapping gem animations (`PieceTweener`), gravity falls, column sweep | GC Alloc / frame during a turn, minus idle (median) | 0 B | 0 B (-10 KB, Editor noise) | no per-frame allocation added |

### Week 6 match dust (`MatchDust`, Unity Editor Play mode, `GC Allocated In Frame`, median over frames; phone `FpsMeter`)

Method: the Week 4 probe (6 swap turns, 240 idle frames first), run with the dust effect in the scene. The number that matters is the difference between turn frames and idle frames. The effect is one particle system (one draw call), emitted per match area from `BoardView.WavePlayed`. Phone: Galaxy S21 FE, development build, display 60 Hz.

| Date | Change | Metric | Before | After | Notes |
|---|---|---|---|---|---|
| 2026-12-10 | One particle system, `Emit` per match area (`MatchAreas` reuses its buffers) | GC Alloc / frame during a turn, minus idle (median) | 0 B | 0 B | idle median 260,450 B and turn median 260,450 B (Editor overhead); `MatchAreasTests` also checks 0 bytes for 100 repeated waves |
| 2026-12-10 | same | Frame rate and slowest frame while matching on the phone | 60 fps / 17 ms | 60 fps / 17 ms | `FpsMeter` read 60 fps, worst 17 ms with dust on screen |

### Week 6 hammer turn (`BoardController`, Unity Editor Play mode, `GC Allocated In Frame`, median over frames)

Method: the Week 4 probe, with the turn started by a hammer tap instead of a swipe (6 hammer turns, 240 idle frames first). The number that matters is the difference between turn frames and idle frames. Editor numbers; re-measure on the test device in week 8.

| Date | Change | Metric | Before | After | Notes |
|---|---|---|---|---|---|
| 2026-12-01 | (measured, not changed) hammer turn: plus-shaped clear, gravity, refill, cascades | GC Alloc / frame during a turn, minus idle (median) | n/a | 0 B | idle median 10,206 B (Editor overhead), turn median 10,206 B; the 5-cell list is reused (`BoardGame._hammerCells`) |

### Week 4 board animations (`BoardView`, Unity Editor Play mode, `GC Allocated In Frame`, median over frames)

Method: a probe samples the per-frame allocation counter without allocating itself (preallocated arrays), first for 240 idle frames, then for the frames of 6 turns (a swap plus its cascade). The Editor allocates about 22 KB per frame on its own, so the number that matters is the **difference** between turn frames and idle frames. Editor numbers; re-measure on the test device in week 8.

| Date | Change | Metric | Before | After | Notes |
|---|---|---|---|---|---|
| 2026-11-18 | `await Awaitable.NextFrameAsync(destroyCancellationToken)` → `await Awaitable.NextFrameAsync()` + `destroyCancellationToken.ThrowIfCancellationRequested()` | GC Alloc / frame during a turn, minus idle (median) | 48 B | 0 B | passing the token each frame registers a new cancellation callback, which allocates; idle median 22,638 B, turn median 22,686 B → 22,638 B |

### Week 2 pool lab (`PoolLab`, Unity Editor Play mode, Profiler CPU Hierarchy, `PoolLab.Update` row, average per frame)

50 objects spawned and removed every frame from a simple quad prefab. Editor numbers, not device numbers; `Destroy` finishes later in the frame, so the whole-frame saving for the non-pool mode is likely larger than the `Update` row shows. Re-measure with the real gem prefab on the test device in week 8.

| Date | Change | Metric | Before | After | Notes |
|---|---|---|---|---|---|
| 2026-11-08 | `Instantiate`/`Destroy` → `ObjectPool<GameObject>` | GC Alloc / frame | 2.0 KB | 0 B | |
| 2026-11-08 | `Instantiate`/`Destroy` → `ObjectPool<GameObject>` | `PoolLab.Update` time | 0.55 ms | 0.25 ms | remaining cost is mostly `SetActive` on get/release |

### Week 1 study lab (`AllocationLab`, Unity Editor Play mode, Profiler GC Alloc column)

These are Editor numbers, not device numbers. Re-measure on the test device in week 8.

| Date | Change | Metric | Before | After | Notes |
|---|---|---|---|---|---|
| 2026-10-31 | Reuse one `List<int>` and `Clear()` instead of `new List<int>()` per call | GC Alloc / frame | 88 B | 0 B | |
| 2026-10-31 | Plain `for` loop with a counter instead of LINQ `Where().ToList()` with a captured variable | GC Alloc / frame | 284 B | 0 B | |
| 2026-10-31 | `TMP_Text.SetText("Frame: {0}", n)` instead of `text = "Frame: " + n` | GC Alloc / frame | 74 B (no label) | 98 B (unexplained) | Direct `SetText` calls measured about 0 B each; the 98 B in `AllocationLab.Update` is not explained. Re-check on device in week 8. |

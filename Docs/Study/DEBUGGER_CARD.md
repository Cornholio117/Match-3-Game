# DEBUGGER_CARD.md — Watch code run (Visual Studio + Unity)

A one-page card. You only need **a red dot, hover, F10 and F5**. Everything else can wait.

## Why use it
When someone (a test, an AI, you) says "the value is X here", the debugger lets you **see** the value instead of
guessing. It is the fastest way to check a claim about code.

## Setup (once per session, about 2 minutes)
1. In Unity, bottom-right corner, click the little bug icon and choose **Debug Mode**.
2. Open the script in Visual Studio (double-click it in Unity's Project window).
3. **Red dot:** click once in the grey strip left of a line number. A solid red circle appears. Click again to remove it.
4. **Attach:** Visual Studio menu **Debug ▸ Attach Unity Debugger**, pick your Unity Editor, OK.

## Run something that reaches the red dot
- **A test:** Unity ▸ Window ▸ General ▸ Test Runner ▸ EditMode, select a test, press **Run Selected**.
- **The game:** press Play in Unity and do the action that runs that line.

## When it stops (yellow arrow on the line, Unity freezes: that is normal)
| Key / action | What it does |
|---|---|
| **Hover the mouse** over a variable | shows its current value in a small box |
| **F10** | run this line, stop at the next one ("do this step") |
| **F5** | keep running until the next red dot, or until the end |
| **Shift+F5** | stop debugging |

Not needed yet: F11 (step *into* the method on this line), and the Autos, Locals and Watch windows (they show many
variables at once).

## If it does not stop
- The red dot is hollow or grey: the debugger is not attached, or the file changed. Attach again.
- Unity's bug icon says Release: switch it to Debug Mode.
- Nothing runs that line: run the test or action that really reaches it.

## The habit: predict, then look
1. Write your guess for the value on the next line.
2. Press F10.
3. Hover and compare. If you were wrong, that is the best moment to learn something.

## Done so far
- 2026-11-26: `ScreenNavigator.Go`: watched the history list grow and shrink (hover, F5).
- 2026-11-29: `LevelProgress.ApplyTurn`: watched `points` and `Score` become 30 (red dot, hover, F10, F5).

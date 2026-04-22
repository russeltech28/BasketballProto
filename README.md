# Basketball Heat Check

Small 3D basketball prototype built in Unity with gameplay feel as the priority.

## Controls

- `WASD`: move
- `Left Shift`: sprint
- `E`: pick up the ball
- Hold `Left Mouse Button`: charge the shot
- Release `Left Mouse Button`: throw
- `R`: reset the ball
- `Enter`: restart after the timer ends
- `Esc`: unlock the mouse cursor

## Feel / Twist

- Assisted arc-based throwing with charge, backspin, rim/backboard materials, and tuned bounce.
- Swishes trigger brief slow-mo, stronger feedback, and extra time.
- A timed arcade session pushes pacing.
- Hit 3 shots in a row to trigger `Heat Check`: the hoop starts moving.
- Shoot from the glowing trick-shot circle for bonus points.

## Architecture

- `PlayerBallController` handles pickup, hold, charge, and release.
- `ArcShotForceCalculator` owns the shot arc and aim assist logic.
- `Basketball` owns ball state and shot telemetry.
- `HoopScoreTrigger` evaluates made shots.
- `GameSessionController` owns score, timer, streaks, and heat mode.
- `FeedbackDirector` owns camera, audio, and slow-mo feedback.

## Scene Setup

The project includes an editor generator at `Tools > Basketball > Generate Game Scene`.

If the scene ever needs to be rebuilt, run that menu item or execute:

`BasketballGame.Editor.BasketballGameProjectSetup.GenerateProjectBatchMode`

# الحق التمر! (Save the dates)

A Piffle-style ball game for Saudi and Gulf players, built in Unity 6 with the Universal 2D template.

## Run the prototype

1. Open the project in Unity 6.6.
2. Choose **Alhaq → Build Prototype Scene**. It creates `Assets/_Game/Scenes/Prototype.unity` and opens it.
3. Press **Play**.
   - Drag to aim: point at the sky, or pull back below the kid like a slingshot. Release to kick.
   - Tap while the balls fly to speed up (x2, x3).
   - Keys: **R** recall (after 8 s in the air), **Space** restart, **N** switch level.
4. Optional: **Alhaq → Apply Project Settings** sets the product name «الحق التمر!», portrait only and linear colour.

The art is placeholder, drawn at runtime. Text is placeholder English with Western digits until the Arabic text setup is added.

## Tests

**Window → General → Test Runner → EditMode → Run All.** The ball rules in `Alhaq.Core` contain no engine code, so the same tests also run under plain .NET.

## Layout

| Folder | Contents |
| --- | --- |
| `Assets/_Game/Scripts/Core` | Rules, board, levels and the deterministic 240 Hz ball simulation (`Alhaq.Core`, no UnityEngine) |
| `Assets/_Game/Scripts/Game` | Views, input and camera (`Alhaq.Game`) |
| `Assets/_Game/Scripts/Editor` | Menu items (`Alhaq.Editor`) |
| `Assets/_Game/Tests/EditMode` | NUnit tests for the core |

## Design documents

- [Gameplay Port Plan](https://claude.ai/artifact/FPiq9ic7gRfeNb1bNsasMa)
- [120 fps animation plan](https://claude.ai/artifact/K7m3eFJykUqaUQNmw7gfcN)
- [Concept art canvas](https://claude.ai/artifact/Kf59xemovkNb2UkXBNhAbu)

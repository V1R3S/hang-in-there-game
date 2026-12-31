![Hang In There](pictures/banner.png)

# Hang In There

A small climbing game about ten seconds, made in 48 hours for **Slapjam #4** (theme: "10 Seconds").

Throw a stickman up a tall shaft and press in time to catch the next edge. The clock starts at ten. Every line you cross gives ten more seconds, a heart and a new pen.

**[Play it in your browser](https://khaled-alkhawaldeh.itch.io/hang-in-there)**, with one finger or a mouse. The [devlogs](https://khaled-alkhawaldeh.itch.io/hang-in-there/devlog) tell how it was made.

| | | |
|---|---|---|
| ![Menu](pictures/screenshot-1.png) | ![Bombs](pictures/screenshot-3.png) | ![Fire](pictures/screenshot-4.png) |

## How to play

1. Hold anywhere and pull back, like a slingshot.
2. Let go. He flies.
3. Press again when he touches a wall or an edge, or his hand slips.

Do not stand still, do not stay on a bomb, and watch the top.

## What is in here

| Folder | What it is |
|---|---|
| `game/` | The Unity project (Unity 6000.6.9f1, URP 2D) |
| `game/Assets/Core/` | The rules in plain C#, without Unity, so a test bot can play them very fast |
| `game/Assets/Scripts/` | What you see and hear: stickman, level, menus, effects, music |
| `game/Assets/Level/level.txt` | The whole level as text. One sign is one tile |
| `tools/pen/` | The Python program that draws every block, letter and icon with pen strokes |
| `tools/sim/` | Pretend players that measure how hard each line is |

To open it, add the folder `game` in Unity Hub and open `Assets/Scenes`. The drawings are already in the project; Python is only needed to change them.

## Who made it

Idea, rules and direction: Khaled Alkhawaldeh. The code and the pen tool that draws every picture were made with Claude (Anthropic) in Claude Code. The sound effects and the notes of the music were made with ChatGPT (OpenAI).

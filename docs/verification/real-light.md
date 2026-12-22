# Real light verification

Checked on 2026-12-22 (UTC) on the development laptop (RTX 3050 Ti), using Unity 6000.4.10f1 and Vulkan.
The code checked is commit `307702d`; the commit that adds this page changes documents only.
[How the game is drawn](../development/look.md#the-games-look) describes the look (D-44).

![The front step](images/real-light-step.jpg)

![The kitchen](images/real-light-kitchen.jpg)

![A conversation with the lamp behind the speaker](images/real-light-conversation.jpg)

![Title screen](images/real-light-title.jpg)

## What passed

| Check | Result |
|---|---|
| Full EditMode suite, with graphics | 225 of 225, four of them new and about this look |
| Full PlayMode suite, with graphics | 133 of 133 |
| `build_game.py --smoke` | Passed, `game-build-20261222T203523Z-jcadk_2g`: the season played in the built player, 98 scenes and nine outcomes in 262 seconds, at 61 frames a second at 1280×720 |

Evidence stays under `~/.local/state/common-house-unity/`. The SHA-256 of the build's file list is
`051478d346bd4830fe678390e0ea921bb5827db7e8ddfede3f043628fdbfe645`.

An earlier build of the same day, which differed only in the strength of the light on faces and in which
lamps reach people, also played the whole season at 2560×1440: 98 scenes at 59 frames a second.

## Speed

Frames a second at 2560×1440 with no frame limit, measured by `HouseFrames` in two builds made with
**Frame Timing Stats** on, one after the other. Graphics card times are in brackets.

| Place | Retro look | Real light |
|---|---|---|
| Front step | 486 (1.0 ms) | 98 (10.2 ms) |
| Commons, six people | 465 (1.1 ms) | 77 (13.0 ms) |
| Close to one person | 468 (1.1 ms) | 73 (13.7 ms) |
| Kitchen, five people | 460 (1.3 ms) | 70 (12.6 ms) |
| Radio room | 465 (1.3 ms) | 83 (10.3 ms) |
| Repair room | 400 (1.4 ms) | 88 (10.9 ms) |

Measured earlier that day while other programs kept the laptop busy, both looks were slower: 41 to 203
frames a second for the retro look and 50 to 78 for this one. The laptop shares its power between
processor and graphics card, so the processor slows down once the graphics card works hard.

## Case 01

Case 01 moved to the same look later that day, in commit `3996015`. The house was generated again with
more rays for its bounced light, which removed faint orange spots from its walls.

![The kitchen in Case 01](images/real-light-case-kitchen.jpg)

![Ren in the workshop](images/real-light-case-workshop.jpg)

| Check | Result |
|---|---|
| Full EditMode suite, with graphics | 228 of 228 |
| Full PlayMode suite, with graphics | 133 of 133, including all three resolutions and the refusal of Case 01 |
| `build_game.py --smoke` | Passed, `game-build-20261222T232614Z-ho1b19am`: 98 scenes and nine outcomes in 266 seconds, at 56 frames a second at 1280×720 |
| `build_poc.py --target local --smoke` | Passed, `local-poc-build-20261222T233745Z-lix28jot`: Case 01 builds alone, and its scripted refusal route passes. The first try ran out of time after five minutes, so the script now allows 30, like `build_game.py` |

`HouseFrames` in a built player at 2560×1440, going from the house straight into Case 01: radio room 58
frames a second (8.6 ms on the graphics card), kitchen 60 (8.7 ms), workshop with Ren 87 (8.9 ms). The
house took 9.4 to 14.6 ms in the same run, so Case 01 is the lighter of the two. The processor had
slowed down by then and set the frame rate.

The two boards that stand for Ren's repair note and the old roster are blank, as they were before. Their
text is in the panel that opens.

## Not checked

- The owner approved the look for the season and asked for it in Case 01 too. Nobody else has seen it.
- Only Linux with this one graphics card was tried. A weaker card may not reach 60 frames a second.
- The older scenes outside the game were not changed and keep the retro look.

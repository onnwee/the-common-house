# Whole game verification

Checked on 2026-12-23 on the development laptop (RTX 3050 Ti), using Unity 6000.4.10f1, Vulkan and the
normal local licence. The code checked is commit `d65d89a`; the commit that adds this page changes
documents only. [The playable game](../development/playable-game.md) describes how the game works, and
[the whole game](../design/whole-game.md) tells the story, with spoilers. The pictures here show nothing
from after chapter 8.

![Title screen](images/whole-game-title.jpg)

![The night desk: a caller on line 5 waits to be put through](images/whole-game-night-desk.jpg)

![The call floor, on the first floor](images/whole-game-call-floor.jpg)

![The switch hall, on the second floor](images/whole-game-switch-hall.jpg)

![A recording that the player can stand in](images/whole-game-recording.jpg)

## What passed

| Check | Result | What it shows |
|---|---|---|
| Full EditMode suite, with graphics | 239 of 239 | Rules, saves and content. It includes 40 seeded runs of the whole story with random answers, unfinished conversations and wrong numbers, and one test for each of the three endings. |
| Full PlayMode suite, with graphics | 135 of 135 | Every scene on every floor and in every recording can be reached on foot, people can walk between their places, and Case 01 plays through |
| `build_game.py --smoke` | Passed, `game-build-20261223T112514Z-wnzx3dul` | A fresh import and build, and the whole story played in the built player: 232 scenes in 632 seconds, at 60 frames a second at 1280×720, to the ending "Put them through" |
| The same build at 1920×1080 with 150% text and other answers | Passed | 223 scenes in 620 seconds at 60 frames a second, to the ending "Keep holding" |
| `build_poc.py --target local --smoke` | Passed, `local-poc-build-20261223T115739Z-msuun6qo` | Case 01 still builds alone, and its scripted refusal route passes |
| Python tools: tests, documents, file sizes, sources of assets | Passed | 76 tests; all 902 sourced files are listed with matching hashes |

The scripted play walks to each goal, through the doors on the way, and answers what it is asked. It fails
when it cannot reach something, when an error is logged, when somebody who speaks in person is not there,
and when the save does not match the finished game. It follows the goals only, so it does not open the 32
things with a history. The tests check that those can be reached.

The third ending, "Let go", was played to its end in a build made about half an hour earlier, also at 150%
text. After that only the layout of the ending and of record headings changed, and how near people come.

Pictures from these plays were looked at. They showed people speaking from other rooms, lamps that stayed
lit after a call, and long lists, records and the ending running out of their space at 150% text. All of
that was fixed before the checks above.

Evidence stays under `~/.local/state/common-house-unity/`. The SHA-256 of the build's file list is
`b2b70403f5d4dc9a5a01ff72068baa82f71b72e99e425909eedaeabf23ac4c1a`.

## The story

A separate program runs the story rules without Unity and counts the words shown, with a repeated line
counted once. In 25 random playthroughs the main story alone showed 27,836 to 28,377 words. With some
wandering it was 29,501 to 30,569. The text files hold about 45,000 words. All three endings came up.

## Speed

Frames a second at 2560×1440 with no frame limit, measured by `HouseFrames`. Graphics card times are in
brackets. The build was made a few hours earlier, before the last changes to panels and to where people
stand.

| Place | Result |
|---|---|
| Front step | 108 (9.2 ms) |
| Commons | 82 (12.1 ms) |
| Close to one person | 73 (13.6 ms) |
| Kitchen | 69 (14.5 ms) |
| Radio room | 93 (10.5 ms) |
| Repair room | 92 (10.4 ms) |
| Back stairs | 113 (8.4 ms) |
| Call floor | 116 (8.5 ms) |
| Switch hall | 107 (8.9 ms) |
| Records | 114 (8.7 ms) |
| Roof | 127 (5.5 ms) |
| Cellar | 109 (9.1 ms) |
| Recordings, nine of them | 111 to 136 (5.0 to 8.5 ms) |
| Case 01: radio room, kitchen, workshop | 92, 92, 97 (10.1 to 10.6 ms) |

## Played with real keys

The scripted play drives the game's own code, so it skips the keyboard. An earlier build of the same night
was also started as a player would start it, on an off-screen display with key presses. Seen working:

- title screen, **Continue**, a chapter card, walking, and the marker;
- the night desk: answering a lamp, choosing a line with the arrows and by typing its number, a wrong
  number, the right one, staying on the line, the log, the pause menu, and leaving in the middle of a call;
- the radio dial: turning it, jumping to the next station, and listening;
- following a tone: the meter falls and rises with distance, and the scene at the end of it starts.

A new game was first started this way on the evening of 23 December, in a build with the opening changed. Until
then the first view rested on the sign above the telephone, without a prompt, and the first step forward went
9 cm back. Now "Pick up the telephone" shows at once, `W` goes forward and `E` starts the call. Two tests in
`HouseTests` cover it; both failed before the change.

## Played with a controller

Also on the evening of 23 December, the built game was played on an off-screen display with a virtual Xbox 360
controller, which Linux sees as a real one. Seen working, without an error in the log:

- title screen, a new game, settings, chapters, and the pause menu;
- the first call, walking and looking with the sticks, and the marker, from the bunk to the radio room;
- choosing answers with the stick and with the D-pad, the notebook, and what has been said;
- the switchboard: answering, a wrong line, the right one, and leaving;
- the radio dial: turning it, jumping to the next station, and listening;
- Case 01: the welcome, its notebook, a hint, a note that `A` opens and a second `A` records, and its pause menu;
- the hints, which name keys again after a key press and buttons again after a stick is moved.

With the controller code in, at commit `073792e`, EditMode passed 239 of 239 and PlayMode 141 of 141, with a
real controller plugged in and untouched. The built game played the whole story again, 232 scenes in 717
seconds (`game-build-20261224T041710Z-rlybpxu6`).

`PadTests` covers the rest of the buttons. Case 01 was not played to its end with a controller, and no person
has held one: whether the look speed is comfortable is unknown.

## Sound

Nobody has listened to it. All 43 sounds were rendered outside Unity and measured: none clips, none has an
offset, the loops join with a step of 0.056 or less, and the loudest 0.4 seconds of each lies between -34
and -11 dB relative to full scale. That does not say whether they sound right.

## Not checked

- No person has played the whole game. Pace, clarity, mood, difficulty and comfort are unknown, and so is
  how long it takes.
- The owner has not reviewed the story. It was written with full freedom under
  [D-45](../design/decisions-and-open-questions.md) and changes the people and their histories.
- Only Linux with this one graphics card was tried. There is no Windows or macOS build.
- The game has not run for hours at a time in one sitting.
- In the last chapter, the kitchen walls show soft patches of light that no window explains.
- CI runs the Python tests and the document and asset checks. It does not run Unity.

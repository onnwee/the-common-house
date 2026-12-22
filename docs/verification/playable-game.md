# Playable game verification

Checked on 2026-12-22 (UTC) on the development laptop (RTX 3050 Ti), using Unity 6000.4.10f1, Vulkan and
the normal local licence. The code checked is commit `59fab38` of the pull request that added this page;
later commits in it change documents only.
[The playable game](../development/playable-game.md) describes the game itself.
The pictures show the retro look the season had then; [real light](real-light.md) replaced it later that day.

![Title screen](images/playable-title.jpg)

## What passed

| Check | Result | What it shows |
|---|---|---|
| Full EditMode suite, with graphics | 221 of 221 | Rules, saves, content and scenes load as written. It includes 40 seeded runs of the season with random choices. |
| Full PlayMode suite, with graphics | 133 of 133 | Every scene can be reached on foot, people can walk between their places, and the season and Case 01 play through |
| `build_game.py --smoke` | Passed, `game-build-20261222T074256Z-8eznkx00` | A fresh import and build in 10 minutes 33 seconds, including the season played in the built player: 98 scenes and nine outcomes in 261 seconds, at 62 frames a second at 1280×720 |
| `build_poc.py --target local --smoke` | Passed, `local-poc-build-20261222T075330Z-verw1kj5` | Case 01 still builds alone, and its scripted refusal route still passes |
| `tests/test_season_script.py` | Passed | The scripted lines are in the game word for word, except `IN-L101`, and the game has no line ID that the scripts do not have |

The script for `IN-L101` leaves the former company's name open, so the game's recording does not say one.

The same build also played the season at 1920×1080 with 150% text: passed, 98 scenes in 261 seconds at 62
frames a second (`season-large-20261222`). Panels from both runs were looked at, and no text was cut off in
them.

Evidence stays under `~/.local/state/common-house-unity/`. The SHA-256 of the build's file list is
`9db3e714bf9332bf85d60cd46d1cb826fffb32120d383e60565e0e76a39dfd2a`.

## Played with real keys

The smoke and the tests drive the game's own code, so they skip the keyboard. The built game was also
started as a player would start it, on an off-screen display, with key presses from the X server and an
empty settings folder. Seen working:

- title screen, changing settings, and the same settings after a restart;
- new season, walking to the door, knocking, Ren opening it, choosing answers, and the log;
- pausing in a conversation, then resuming it or quitting to the title;
- **Continue** after quitting;
- Case 01 from the title screen: recording evidence, notebook, hint, pause, automatic save and
  **Continue**, and a damaged save being set aside with a message.

Only the first and last parts were repeated on the final build: settings, the arrival up to Ren's first
questions, pausing, quitting to the title, and opening Case 01. The rest was seen on builds made
earlier the same night.

![A conversation in the radio room](images/playable-radio-room.jpg)

![What a confirmation shows before anything is sent](images/playable-confirmation.jpg)

![The notebook](images/playable-notebook.jpg)

## Sound

Nobody has listened to it. All 32 sounds were rendered outside Unity and measured: none clips, none has
an offset, the loops join without a step, and the loudest 0.4 seconds of each lies between -34 and
-11 dB relative to full scale. That does not say whether they sound right.

## Not checked

- No person has played the season. Pace, clarity, mood, difficulty and comfort are unknown.
- The connecting lines between the scripted ones have had no owner review.
- Only Linux with this one graphics card was tried. There is no Windows or macOS build.
- The game has not run for hours at a time, and nothing below this card's speed was measured.
- CI runs the Python tests and the document and asset checks. It does not run Unity.

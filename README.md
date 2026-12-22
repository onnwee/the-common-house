# The Common House

The radio in the old telecom office never goes fully quiet. Most nights it
carries ordinary voices from other refuges. Some calls come from somewhere
else.

The Common House is a first-person narrative investigation game in
development, built in Unity. You play a newcomer at a converted
telecommunications office that a found family has made into a home and a radio
outpost, some months after an incident that disrupted time and space. Strange
calls lead to cases about the people who took you in. The tone leans toward
suspense, mystery and unease.

It is an early version that you build yourself: there is no public build or
release. Character names, story details and art are working material that will
change, and it has not been playtested.

![A call in the radio room, from the game](docs/verification/images/playable-radio-room.jpg)

*From the game. The look it aims for is in [docs/design/style-board](docs/design/style-board.md).*

## What is playable

- **Season 1**: your arrival, eight episodes and a finale, played in order in one
  house. Listen to calls and recordings, keep records, compare them, talk to the
  residents, and decide what the house sends and to whom. Before anything is sent,
  the game names who will receive it and asks you to confirm. What you decide
  leaves traces in the house.
- **Case file: The Road Is Clear**: the first case, a separate investigation with
  its own notebook and three outcomes, including a refusal.
- **The house**: a converted telecom office with a commons, kitchen, radio room,
  archive, workshop, server racks and beds. Six residents sit, walk, work and turn
  to you when they talk. Upper floors are not built.
- **Title screen, saves and settings**: the season saves itself, any episode you
  have reached can be started again, and text size, look speed, volume and
  fullscreen can be changed.
- **Keyboard play**: the whole game can be played from the keyboard, with no timed
  choices, no colour-only decisions and captions for every sound that matters. Text
  scales from 100% to 150%.
- **Look and sound**: HDRP on Vulkan, with real light on simple low-poly rooms, detailed
  people in them, and CC0 scanned materials and models. All sound is made from code.
  Nobody is voiced.

City streets for later flashbacks, a prop kit and an exterior camera set have
their own review scenes and are not in the game.

### Controls

`WASD` moves; the mouse or arrow keys look. `E` uses what you are looking at and
continues a conversation, and the number keys choose an answer. `N` opens the
notebook, `H` marks the way, and `Escape` steps back or pauses.
[The playable game](docs/development/playable-game.md) lists the rest; the case
file has [its own keys](docs/development/keyboard-route.md).

## Quick start

You need:

- Unity `6000.4.10f1` with Linux build support (the exact version is in
  `ProjectSettings/ProjectVersion.txt`) and a Vulkan-capable GPU
- Git LFS: textures, models and animations under `Assets/` are LFS objects
- Python 3.10 or newer for the scripts and checks

```sh
git clone https://github.com/subculture-collective/the-common-house.git
cd the-common-house
git lfs install
git lfs pull
```

Build the game for Linux and start it:

```sh
python3 scripts/build_game.py --editor /path/to/Editor/Unity
Builds/TheCommonHouse-linux/TheCommonHouse.x86_64
```

Or open the project folder in the Unity Editor, open
`Assets/CommonHouse/Scenes/Title.unity` and press Play.

The helper scripts copy `Assets/`, `Packages/` and `ProjectSettings/` into a
disposable project, run the Editor there and remove the copy afterward. Pass
your Editor with `--editor /path/to/Editor/Unity` or the `UNITY_EDITOR`
environment variable:

```sh
python3 scripts/check_unity_import.py --editor /path/to/Editor/Unity     # fresh import
python3 scripts/run_unity_tests.py --platform editmode --filter CommonHouse.Tests.ProjectSmokeTests --editor /path/to/Editor/Unity
python3 scripts/run_unity_tests.py --platform playmode --filter CommonHouse.Tests.ProjectPlayModeSmokeTests --editor /path/to/Editor/Unity
python3 scripts/build_game.py --smoke --editor /path/to/Editor/Unity                 # the game, with the season played through
python3 scripts/build_poc.py --target local --smoke --editor /path/to/Editor/Unity   # Case 01 alone, with a scripted run
```

The Editor needs your normal Unity licence; the scripts never install Unity or
activate a licence.

Checks that need no Unity:

```sh
python3 -m unittest discover -s tests   # tests for the Python tools
python3 scripts/check_docs.py           # local Markdown links resolve
python3 scripts/check_binary_sizes.py   # binary size and LFS policy
python3 scripts/check_provenance.py     # asset provenance manifest
```

More commands, including scene and asset regeneration, are in the
[development guide](docs/development.md).

## Assets

Textures and models under `Assets/` are stored with Git LFS. Other binaries,
such as documentation images, stay in plain Git, and `check_binary_sizes.py`
fails on any plain-Git binary over 5 MiB or an LFS-pattern file committed
without an LFS pointer. Scanned assets must be CC0. Fonts are under the SIL Open
Font License. Every sourced file is listed in the
[provenance manifest](docs/development/asset-sourcing.md).

## Design documents

`docs/design/` is the design source. Start with the
[design index](docs/design/README.md), then:

- [Concept brief](docs/design/concept-brief.md)
- [Game design document](docs/design/game-design-document.md)
- [Proof of concept plan](docs/design/proof-of-concept-plan.md)
- [Season 1 roadmap](docs/design/season-01-story-roadmap.md)
- [First case](docs/design/case-01-the-road-is-clear.md)
- [Decisions and open questions](docs/design/decisions-and-open-questions.md)

Most design notes contain story spoilers.

## Project layout

```text
Assets/CommonHouse/   game code, scenes, art, content and tests
Packages/             Unity package manifest and lock
ProjectSettings/      Unity project settings and Editor version
scripts/              build, test, capture and check tools (Python)
tests/                tests for the Python tools
tools/                Blender character and mesh-decimation helpers, season pictures
docs/design/          concept, game design, story and art direction
docs/development/     how each system works and how to test it
```

## Contributing

Report bugs and request features in
[GitHub issues](https://github.com/subculture-collective/the-common-house/issues),
and bring questions and ideas to
[GitHub Discussions](https://github.com/subculture-collective/the-common-house/discussions).
For code, open a pull request on GitHub against `main`. CI runs the Python tool tests,
the documentation link check and the binary-size and provenance checks on
every pull request; they must pass before it merges. Unity tests are not run
in CI, so run the relevant ones locally.

## License

Original contributions are licensed under the GNU General Public License,
version 3 or any later version (`GPL-3.0-or-later`). See [LICENSE](LICENSE).
Third-party code, fonts, data and other assets keep their own licences and
attribution.

# The playable game

The game opens on a title screen and plays Season 1 from Arrival to the finale in one building. Case 01
is a separate case file on the same title screen. Decision
[D-43](../design/decisions-and-open-questions.md) records why this went past the proof of concept.
[Verification](../verification/playable-game.md) records what was checked and what was not.

## Build and start it

```sh
python3 scripts/build_game.py --smoke --editor /path/to/Editor/Unity
Builds/TheCommonHouse-linux/TheCommonHouse.x86_64
```

The build runs in a disposable copy of the project that starts from the
[kept Unity Library](../development.md#kept-unity-library). On the development laptop the first build takes
about 8 minutes, and later ones about one minute. `--smoke` then plays the season in the built player, about 5
minutes, with a configuration folder of its own. It needs a display. The finished game is copied to `Builds/`, which
Git ignores, and replaces only an earlier build of the same game. Delete the folder to remove it.

In the Editor, open `Assets/CommonHouse/Scenes/Title.unity` and press Play.

## Controls

| Key | In the house | In a conversation or record |
|---|---|---|
| `WASD` | Move | Up and down choose |
| Mouse or arrow keys | Look | Arrows choose |
| `E`, `Enter`, `Space` | Use what you are looking at | Continue, choose, keep, confirm |
| `1` to `9` | | Choose an answer directly |
| `N` or `Tab` | Notebook | |
| `H` | Mark the way for a few seconds | |
| `R` | | Read a record again |
| `L` | | What has been said so far |
| `Page Up`, `Page Down`, wheel | | Scroll |
| `Escape` | Pause | Step back, "not yet", or leave the conversation |

Case 01 keeps its own keys; see the [keyboard route](keyboard-route.md).

Settings are on the title screen and in the pause menu: look speed, inverted look, volume, music, text
size from 100% to 150%, whole lines at once, a marker that stays on, and fullscreen. Nothing is timed.

## What is saved

Everything is in Unity's folder for the game, `~/.config/unity3d/SUBCULT/The Common House/` on Linux.

| Path | Content |
|---|---|
| `season/season.save` | The season, written whenever something is recorded, with the previous good copy in `.bak` |
| `season/episode-N.save` | How episode N began, for **Episodes** on the title screen |
| `case-01/case-01.json` | Case 01, with its own `.bak` |
| `settings.json` | Settings |

Unity keeps the window size in a `prefs` file in the same folder. Started with `-screen-fullscreen`, it
uses `~/.config/unity3d/unknown/unknown/` instead, so the game does not store its settings there.

**Start again** renames the old files to `.previous` instead of deleting them; doing it twice replaces
the first set. A damaged save falls back to its `.bak`. A save that names an unknown fact or an
impossible combination is refused.

Tests, batch runs and `COMMON_HOUSE_ENV=test` always use the default settings, write no settings
and use a disposable folder.

## How it fits together

| Folder in `Assets/CommonHouse/` | Role |
|---|---|
| `Story/` | The content format, the rules of a scene, the season's state and its save. No Unity scene code. |
| `House/` | `HouseDirector` adds time, people, sound and the player's view to the rules. `HouseOverlay` draws, `HouseNotebook` lists what was kept, `HouseResident` and `HouseRoutes` move people. |
| `Interface/` | Settings, fonts, colours and shared drawing. |
| `Shell/` | Menus, the pause menu and moving between scenes. |
| `Audio/` | Every sound, made from code when the game starts. There are no recordings. |

[Season content format](season-content.md) describes the text files that hold the story.

`HouseSceneGenerator` builds `House.unity` and `Title.unity` from the same shell and office kit as the
Case 01 outpost, with its own furniture. One house scene plays every episode: `cast` lines place the
residents, and household traces appear after the outcome that causes them. Residents walk on floor
worked out from the scene's colliders when it loads. The arrival scene `IntroOpening.unity` stays in the
project with its tests, but the game plays Arrival from `00-arrival.txt` instead.

## Sound

Sounds repeat what the screen says. Each story cue has a caption, and speech is a short tone for each
syllable, with a different pitch for each resident. `SoundBank.cs` lists the recipes.

## Season smoke

```sh
COMMON_HOUSE_ENV=test COMMON_HOUSE_TEST_DATA_PATH=/some/empty/folder \
  XDG_CONFIG_HOME=/another/empty/folder \
  Builds/TheCommonHouse-linux/TheCommonHouse.x86_64 -screen-fullscreen 0 --common-house-smoke=season
```

`HouseSmoke` walks to each goal, aims at it, uses it and answers until the season ends. It writes
`smoke/season-result.txt` and screenshots under the data path. `COMMON_HOUSE_SMOKE_TEXT_SCALE=1.5`
runs it at the largest text size. It proves that the season can be finished in a build. It does not
judge whether it is clear, frightening or fun.

## Frame times

The same command with `--common-house-smoke=frames` measures how fast the build draws the house and
Case 01. With no frame limit, `HouseFrames` looks once all the way round from nine places with people in them. It writes
`frames/frames.txt` and a picture of each place. Times for the graphics card alone (`card-ms`) appear only
in a build made with **Frame Timing Stats** on in the player settings, which is off here. Other programs
running at the same time make the results slower.

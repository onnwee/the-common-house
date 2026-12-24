# The playable game

The game opens on a title screen and plays one story in fourteen chapters, from Arrival to Morning, in one
building with six levels. Case 01 is a separate case file on the same title screen. Decision
[D-45](../design/decisions-and-open-questions.md) records why there is a whole game now, and
[the whole game](../design/whole-game.md) is its plan, with spoilers.
[Verification](../verification/whole-game.md) records what was checked and what was not.

The main story shows about 28,000 words in one playthrough. Reading them takes two to three hours,
without the walking and the optional conversations. No person has timed it.

## Build and start it

```sh
python3 scripts/build_game.py --smoke --editor /path/to/Editor/Unity
Builds/TheCommonHouse-linux/TheCommonHouse.x86_64
```

The build runs in a disposable copy of the project that starts from the
[kept Unity Library](../development.md#kept-unity-library). On the development laptop the first build takes
about 9 minutes, and later ones about one minute. `--smoke` then plays the game in the built player, about ten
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

At the switchboard, the arrow keys or `WASD` move from lamp to lamp, and `1` to `9` and `0` type a line's
number. `E` answers a ringing line or plugs the caller in. At the radio dial, `A` and `D` turn it, `W` and `S`
jump to the next station, and `E` listens. While a tone is being followed, a meter shows how near it is.

Case 01 keeps its own keys; see the [keyboard route](keyboard-route.md).

### With a controller

Plug it in at any time. Keyboard and mouse keep working beside it, and the hints on the screen name the
buttons or the keys, whichever was used last. The names below are those of an Xbox controller. On other
controllers it is the button in the same place, and the hints use the name printed on it.

| Button | In the house | In a conversation or record |
|---|---|---|
| Left stick | Move | Up and down choose |
| D-pad | | Choose |
| Right stick | Look | Scroll |
| `A` | Use what you are looking at | Continue, choose, keep, confirm |
| `B` | | Step back, "not yet", or leave the conversation |
| `X` | Mark the way for a few seconds | |
| `Y` | Notebook | What has been said so far |
| `RB` | | Read a record again |
| `Start` | Pause | The same as `B` |

At the switchboard the left stick or the D-pad moves from lamp to lamp. At the radio dial, left and right
turn it, and up and down jump to the next station.

`Pad` in `Interface/` reads the controller through Unity's Input System package. Keys and mouse still go
through the older Input Manager, so both are switched on in the player settings. The Input System has a list
of controllers built in. If a cheaper one has its buttons in the wrong places, start the game with a
corrected line for it in `SDL_GAMECONTROLLERCONFIG`, in the format of SDL's
[controller list](https://github.com/mdqinc/SDL_GameControllerDB).

Settings are on the title screen and in the pause menu: look speed, inverted look, volume, music, text
size from 100% to 150%, whole lines at once, a marker that stays on, and fullscreen. Nothing is timed.

## The building

| Place | Opens in | How to get there |
|---|---|---|
| The step, with the telephone box | Chapter 0 | The game begins here |
| Ground floor: the house | Chapter 0 | The front door |
| Back stairs, first floor: the call floor | Chapter 2 | The stairs door, at the end of the corridor furthest from the radio room |
| Third floor: Records, where Nell lives | Chapter 2 | Stairs |
| Roof | Chapter 7 | Stairs |
| Second floor: the switch hall | Chapter 8 | Stairs. Ivo has the key. |
| Cellar: the cable chamber | Chapter 9 | Stairs, down |

Each of these is a separate part of the one scene, and only the part that the player is in is switched on. So
are the recordings that can be walked into. `H` points at the next door on the way when the goal is on
another floor.

## What is saved

Everything is in Unity's folder for the game, `~/.config/unity3d/SUBCULT/The Common House/` on Linux.

| Path | Content |
|---|---|
| `season/season.save` | The game, written whenever something is recorded, with the previous good copy in `.bak` |
| `season/episode-N.save` | How chapter N began, for **Chapters** on the title screen |
| `case-01/case-01.json` | Case 01, with its own `.bak` |
| `settings.json` | Settings |

Unity keeps the window size in a `prefs` file in the same folder. Started with `-screen-fullscreen`, it
uses `~/.config/unity3d/unknown/unknown/` instead, so the game does not store its settings there.

**Start again** renames the old files to `.previous` instead of deleting them; doing it twice replaces
the first set. Going back to an earlier chapter keeps a copy of the save as `season.save.previous`. A damaged save falls back to its `.bak`. A save that names an unknown fact or an
impossible combination is refused. Saves of the earlier season are refused too, because the story's facts
have changed; the title screen says so and sets the old file aside.

Tests, batch runs and `COMMON_HOUSE_ENV=test` always use the default settings, write no settings
and use a disposable folder.

## How it fits together

| Folder in `Assets/CommonHouse/` | Role |
|---|---|
| `Story/` | The content format, the rules of a scene, the game's state and its save. No Unity scene code. In the code the game is still a `Season` and a chapter an `Episode`. |
| `House/` | `HouseDirector` adds time, people, sound and the player's view to the rules. `HouseOverlay` draws, `HouseBoard` lights the switchboard, `HouseNotebook` lists what was kept, `HousePlace` is one floor or recording, `HouseResident` and `HouseRoutes` move people, and `HouseFigure` is a still person in a recording. |
| `Interface/` | Settings, fonts, colours and shared drawing. |
| `Shell/` | Menus, the pause menu and moving between scenes. |
| `Audio/` | Every sound, made from code when the game starts. There are no recordings. |

[Season content format](season-content.md) describes the text files that hold the story.

`HouseSceneGenerator` builds `House.unity` and `Title.unity`. The ground floor comes from the same shell and
office kit as the Case 01 outpost, with its own furniture. `HousePlaces` builds the other floors,
`HouseRecordings` the rooms to stand in, `HouseExtras` the objects that have a story, `HouseTraces` what the
player's decisions leave behind, and `HouseMorning` the last chapter. One scene plays every chapter: `cast`
lines place the residents, and traces appear after the decision that causes them. Residents walk on floor
worked out from the colliders of the place the player is in.

Someone who is about to speak in a scene but stands in another room is moved to a free spot near the player
while the picture is black, and walks back when the scene ends. A script line such as `Min (on the stairs):`
keeps that person where they are and only lets them be heard.

The arrival scene `IntroOpening.unity` stays in the project with its tests, but the game plays Arrival from
`00-arrival.txt` instead.

## Sound

Sounds repeat what the screen says. Each story cue has a caption, and speech is a short tone for each
syllable, with a different pitch for each resident. `SoundBank.cs` lists the recipes.

## Playing itself

```sh
COMMON_HOUSE_ENV=test COMMON_HOUSE_TEST_DATA_PATH=/some/empty/folder \
  XDG_CONFIG_HOME=/another/empty/folder \
  Builds/TheCommonHouse-linux/TheCommonHouse.x86_64 -screen-fullscreen 0 --common-house-smoke=season
```

`HouseSmoke` walks to each goal, through the doors on the way, aims at it, uses it and answers until the game
ends. It writes `smoke/season-result.txt` and screenshots under the data path.
`COMMON_HOUSE_SMOKE_TEXT_SCALE=1.5` runs it at the largest text size, and `COMMON_HOUSE_SMOKE_SEED` with a
number gives other answers and other endings. It proves that the game can be finished
in a build. It does not judge whether it is clear, moving or fun.

## Frame times

The same command with `--common-house-smoke=frames` measures how fast the build draws the
building, the recordings and Case 01. With no frame limit, `HouseFrames` looks once all the way round from six
places in the house, from the way in of every other floor and recording, and from three places in Case 01. It writes
`frames/frames.txt` and a picture of each place. Times for the graphics card alone (`card-ms`) appear only
in a build made with **Frame Timing Stats** on in the player settings, which is off here. Other programs
running at the same time make the results slower.

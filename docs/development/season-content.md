# Season content format

The playable season is written in text files under
`Assets/CommonHouse/Story/Resources/Season/`: `00-arrival.txt` to `09-common-channel.txt`, one per
writing unit, and `house.txt` for objects that can always be looked at. `EpisodeParser` reads them when the
game starts. `SeasonCheck` then rejects content that would strand a player, so a mistake stops the
game at the title screen instead of in the middle of an episode.

The [episode scripts](../design/season-01-story-roadmap.md) own the story. A line that carries an ID
from a script must match it word for word; `tests/test_season_script.py` compares all of them. Lines
without an ID were written for the game to join scripted moments together. IN-L101 is the one exception: the
script leaves the former company's name open, so the recording in the game does not say a name.

## Blocks

A block starts in the first column. Everything that belongs to it is indented below it. `#` starts a
comment line.

```text
episode RR 3 Read receipt
  card: Shown while the episode opens.

cast dev bench if !RR-S04 & !RR-DONE
cast min kitchen-side

source RR-T01 The kitchen export
  tag: Printed | group chat | exported this morning
  image: export
  > Narration.
  Dev (typed) [RR-L001]: A line from the script.
  limit: What this record does not show.

compare RR-X01 RR-T01 RR-T02
  ask: A question about the two records
  - A statement they do not support => Why not.
  + The one statement they do support => What follows.
  shows: What the two support together.
  open: What they leave open.

outcome RR-O01 A short title
  act: What the player is about to do.
  to: Who receives it.
  sends: What they receive.
  outside: Whether anything leaves the house.

scene RR-S01 at dev "Prompt shown on the target"
  @needs RR-S00 & !RR-S05
  @goal What the player is trying to do, shown on screen.
  Dev: Something to say.
```

| Block | Rules |
|---|---|
| `episode` | A code, its number and its title. Numbers run from 0 without gaps. |
| `cast` | Puts a resident at a spot. The first `cast` line for a resident whose condition holds is used; with none, that person is not in the house. |
| `source` | A record the player may keep. It needs a `tag` (what kind of thing it is) and a `limit`. |
| `compare` | Two records from the same episode. Each question has exactly one supported statement. |
| `outcome` | Something that goes to somebody. All four fields appear on the confirmation screen. |
| `scene` | What happens at a target. Without `@optional` or `@chat` it is part of the main story and needs a `@goal`. |

A condition is a list of facts: `&` means and, `|` means or, `!` means not, and `&` binds tighter.

## Inside a scene

| Line | Meaning |
|---|---|
| `Name (via) [ID]: text` | Someone speaks. `(via)`, such as `(radio)` or `(typed)`, and the ID are optional. |
| `> text` | Narration. |
| `~ cue \| caption` | A sound and its caption. The cue names are in `SoundBank.cs`. |
| `? prompt` | A question for the player. The prompt is optional. Options follow at the same indentation. |
| `+ text {condition}` | An option. `*` instead of `+` removes it once asked, for the rest of that conversation. |
| `:label`, `-> label` | A place to jump to, and a jump. |
| `if condition`, `else` | Indented lines that run only when the condition holds, or only when it does not. |
| `source ID` | Reads a record and offers to keep it. |
| `compare ID` | Opens a comparison. |
| `note ID Title \| who \| text` | Records what somebody said, with their name on it. |
| `set ID` | Records a fact. |
| `outcome ID else label` | Asks for confirmation. **Not yet** jumps to the label and records nothing. |
| `run ID` | Continues with another scene in the same episode. |
| `stage` | Fades out, moves everybody to where `cast` now puts them, and fades in. |
| `pause` | A short silence. |
| `end`, `end undone` | Ends the scene. `undone` leaves it available. |
| `next`, `finish` | Ends the episode, or the season. Each episode has exactly one. |

Reaching the end of a scene records the scene's own ID, so `@needs RR-S01` means that scene has been
played. An episode records its code followed by `-DONE`, such as `RR-DONE`, when its outcome is
confirmed, or when it ends if it has no outcomes.

Reading or hearing a record does not keep it. A record is kept, a comparison settled and an outcome
confirmed only by a separate action. A `note` is recorded when it appears, because it repeats what
somebody has just said. Leaving a conversation half-way keeps what was already recorded and lets the
scene start again.

## Spots, targets and pictures

`HouseSceneGenerator` places the spots (`cast` uses their names), the targets (`at` uses them, and a
resident's name is a target too), and the household traces that appear after an outcome. A source's
`image` names a picture in `Assets/CommonHouse/House/Resources/Images/`, drawn by
`tools/season/draw_images.py`. A picture never holds a clue that its text leaves out.

After changing the scene code or adding a spot, regenerate and copy back:

```sh
python3 scripts/run_editor_method.py CommonHouse.Editor.HouseSceneGenerator.Generate --copy-back
```

Changing only the text files needs no regeneration.

## Checks

```sh
python3 -m unittest tests.test_season_script
python3 scripts/run_unity_tests.py --platform editmode --filter CommonHouse.Tests.SeasonTests
python3 scripts/run_unity_tests.py --platform playmode --filter CommonHouse.Tests.HouseTests --timeout 1200
```

`SeasonTests` plays the season to its end 40 times in random orders, with abandoned conversations,
cancelled confirmations and wrong comparisons, and checks saving, damaged saves and content mistakes.
`HouseTests` checks that the scene has everything the content names, that each target can be reached
on foot, and that the season can be finished from the keyboard.

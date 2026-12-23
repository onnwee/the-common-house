# Story content format

The game is written in text files under `Assets/CommonHouse/Story/Resources/Season/`:
`00-arrival.txt` to `13-morning.txt`, one per chapter, and four files for what is in the house whatever
the chapter:

| File | Holds |
|---|---|
| `house.txt` | Doors, and objects that can always be looked at |
| `house-things.txt` | The ledger of things: what to ask about, and who knows |
| `house-lines.txt` | The cards beside the switchboard, and what each line says to a wrong number |
| `house-radio.txt` | The programmes on the dial |

`EpisodeParser` reads them when the game starts. `SeasonCheck` then rejects content that would strand a
player, so a mistake stops the game at the title screen instead of in the middle of a chapter.

These files are the script. [The whole game](../design/whole-game.md) is the plan behind them. The
[older episode scripts](../design/season-01-story-roadmap.md) are where the cases came from, and the
game no longer follows their wording. In the code and in fact IDs a chapter is still called an episode.

## Blocks

A block starts in the first column. Everything that belongs to it is indented below it. `#` starts a
comment line.

```text
episode RR 4 Read receipt
  part: Printed over the title of the first chapter of a part.
  card: Shown while the chapter opens.

cast dev bench if !RR-S04 & !RR-DONE
cast min kitchen-side

source RR-T01 The kitchen export
  tag: Printed | group chat | exported this morning
  image: export
  > Narration.
  Dev (typed): What the record says.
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
| `compare` | Two records, from this chapter or an earlier one. Each question has exactly one supported statement. |
| `outcome` | Something that goes to somebody. All four fields appear on the confirmation screen. |
| `scene` | What happens at a target. Without `@optional`, `@chat` or `@thing` it is part of the main story and needs a `@goal`. |
| `program ID 94.2 "Title"` | Something on the radio. The body is a scene. A station plays its first programme that has not been heard and whose `@needs` holds, and then repeats the last. |
| `line 9 North Steps if CONDITION` | A card beside the switchboard. The first card for a number whose condition holds is shown. `wrong: Name (line 9): text` is what they say to a wrong number, in turn. |
| `tone FACT at TARGET until FACT` | A tone that the player follows to a target, from one fact to another. The meter and the sound grow stronger with nearness, and a door on the way counts for half. |

`@thing Name | Entry` makes a scene an entry in the ledger of things, which is written into the notebook
once it has been played.

A condition is a list of facts: `&` means and, `|` means or, `!` means not, and `&` binds tighter. There
are no brackets. `#HEARD>2` counts the facts that end in `-HEARD`.

## Inside a scene

| Line | Meaning |
|---|---|
| `Name (via): text` | Someone speaks. `(via)`, such as `(radio)`, `(line 9)` or `(typed)`, is optional. |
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
| `go PLACE`, `go back` | Fades out, takes the player to another place, and fades in. `back` leaves a recording for where the headset was put on. |
| `lamp 9 on`, `off`, `blink` | A lamp on the switchboard. `clear` puts them all out and pulls the cords. |
| `ring 9` | A lamp flashes until the player answers it. |
| `connect 9` | The caller on line 9 waits to be put through. Answers follow at the same indentation: `+ 12` or `+ 12, 14` is right, `- 7` has a reply of its own, and `- *` is any other line. Without `- *`, the card's `wrong:` line is used and the caller comes back to the board. |
| `listen FACT` | The call is through. The indented lines are what the player hears if they stay on, which records `FACT-HEARD`. |
| `dial` | Ends the scene at the radio dial. |
| `stage` | Fades out, moves everybody to where `cast` now puts them, and fades in. |
| `pause` | A short silence. |
| `end`, `end undone` | Ends the scene. `undone` leaves it available. |
| `next`, `finish` | Ends the chapter, or the game. Each chapter has exactly one, except the last. |

Whoever speaks in person is brought near the player if `cast` has them in another room, and walks back
afterwards. Write `Ivo (by the door):` for somebody who is only heard; they stay where they are.

`{HEARD:call}` in a line becomes a count for this player, such as "three calls".

Reaching the end of a scene records the scene's own ID, so `@needs RR-S01` means that scene has been
played. An episode records its code followed by `-DONE`, such as `RR-DONE`, when its outcome is
confirmed, or when it ends if it has no outcomes.

Reading or hearing a record does not keep it. A record is kept, a comparison settled and an outcome
confirmed only by a separate action. A `note` is recorded when it appears, because it repeats what
somebody has just said. Leaving a conversation half-way keeps what was already recorded and lets the
scene start again.

## Places, spots, targets and pictures

A target or spot without a dot is in the house. `calls.board` is the target `board` on the call floor.
Places whose names start with `rec-` are recordings to stand in; while the player is in one, only what is
in it can be a goal.

| Code | Builds |
|---|---|
| `HouseSceneGenerator`, `HouseExtras`, `HouseTraces` | The house and the step, and what changes in them |
| `HousePlaces` | Stairs, call floor, switch hall, records, cellar and roof |
| `HouseRecordings` | The recordings |
| `HouseMorning` | The world outside, in the endings that have one |

`cast` uses the names of spots and `at` uses the names of targets; a resident's name is a target too. A
source's `image` names a picture in `Assets/CommonHouse/House/Resources/Images/`, drawn by
`tools/season/draw_images.py`. A picture never holds a clue that its text leaves out.

After changing the scene code or adding a spot, regenerate and copy back:

```sh
python3 scripts/run_editor_method.py CommonHouse.Editor.HouseSceneGenerator.Generate --copy-back
```

Changing only the text files needs no regeneration.

## Checks

```sh
python3 scripts/run_unity_tests.py --platform editmode --filter CommonHouse.Tests.SeasonTests
python3 scripts/run_unity_tests.py --platform playmode --filter CommonHouse.Tests.HouseTests --timeout 1200
```

`SeasonTests` plays the story to its end 40 times in random orders, with abandoned conversations,
cancelled confirmations, wrong comparisons and wrong numbers, going from place to place by the doors
that are open. It also checks that all three endings can be reached, and saving, damaged saves and
content mistakes. `HouseTests` checks that the scene has everything the content names, that each target
can be reached on foot, and that the game can be finished from the keyboard.

# Development environment

The repository includes a Unity `6000.4.10f1` project and the design pack. The
[playable game](development/playable-game.md) page explains how to build and
start the game, its controls and saves, and how its parts fit together. The
[season content format](development/season-content.md) describes the text files
that hold the story. There is no database or web game server. The existing T3
profile remains a document-source preview and link check using Python 3; it does
not launch Unity.

## Actions and commands

Portable document checks need Python 3.10 or newer and no packages:

```sh
python3 scripts/check_docs.py
python3 scripts/check_docs.py docs/design/case-01-the-road-is-clear.md
python3 -m unittest discover -s tests -p test_check_docs.py
```

Textures and models under `Assets/` go through Git LFS; `.gitattributes` lists
the formats. Run `git lfs install` once per clone before adding them. Other
binaries stay in plain Git. Before committing binary files, run
`python3 scripts/check_binary_sizes.py`. It fails on a plain-Git binary over
5 MiB, and on a file that matches an LFS pattern but was staged without an LFS
pointer. `python3 scripts/check_provenance.py` checks the asset provenance
manifest; see [asset sourcing](development/asset-sourcing.md). Tests for both
are in `tests/`.

The checker supports simple inline Markdown links and images, angle-bracket
destinations, percent-encoded filenames, and optional quoted titles. It skips
fenced/inline code, external URLs, and anchor validation. Reference-style links,
HTML links, escaped delimiters, and nested-parenthesis destinations are outside
its scope. Local targets must be files inside the repository, including after
symlink resolution. The existing T3 recipe remains unchanged.

The T3 project on the development host has Setup Worktree, Start Dev, Watch Changes, Sync
Changes, Preview URL, Test, Check Code, Dev Status, Dev Logs, and Stop Dev.
New threads default to worktrees; existing threads keep their current checkout.
Run these commands from the intended checkout:

```sh
rtk proxy ~/.local/bin/t3-dev --profile the-common-house start
rtk proxy ~/.local/bin/t3-dev --profile the-common-house url
rtk proxy ~/.local/bin/t3-dev --profile the-common-house sync
rtk proxy ~/.local/bin/t3-dev --profile the-common-house test
rtk proxy ~/.local/bin/t3-dev --profile the-common-house verify
rtk proxy ~/.local/bin/t3-dev --profile the-common-house stop
```

Start Dev serves the copied `docs/` directory. Open `/design/` beneath the
printed loopback URL to browse the design files. Markdown is served as source,
not rendered HTML. Edit this worktree, then Sync Changes, or run Watch Changes
in a separate terminal. Stop the watch terminal separately when finished.

Test checks that Markdown documents are nonempty and that simple inline local
file links in the repository README and `docs/` resolve inside the snapshot.
Check Code also parses `docs/import-provenance.json`. These commands do not
check remote links, heading anchors, every Markdown link syntax, historical
import hashes, creative consistency, Unity compilation, or gameplay.

## Isolation and cleanup

The launcher copies source into worktree-specific development state. App and
test snapshots are separate. Preview uses `APP_ENV=development`; checks use
`APP_ENV=test`. No database or Redis service is configured, and their preview
connection variables are empty. No production data, credentials, or Unity
license is needed. The app network is isolated and the host preview binds to
loopback. Tests remove their containers and networks when done. Stop Dev
removes preview containers and networks while retaining snapshots and caches
under `~/.local/state/t3-dev-environments/fleet/`.

## Native Unity import

```sh
python3 scripts/check_unity_import.py
# On another machine, supply its actual matching Editor:
python3 scripts/check_unity_import.py --editor /absolute/path/to/Editor/Unity
```

`UNITY_EDITOR` is also accepted. Without an override, the tool uses the path
in the development host's readiness inventory and verifies its version against the generated
project pin. It fails if that Editor is absent or mismatched. This is a Linux
local-desktop tool; it does not install Unity, activate licenses, or configure
a remote worker. Python 3.10 or newer is required.

Only `Assets/`, `Packages/`, and `ProjectSettings/` enter the temporary project.
External symlinks, credential-like files, and unreviewed local/Git package
references are rejected. In the copy only, a unique company/product identity
keeps Unity's persistent-data path separate from user saves. The temporary
project and that run's save directory are removed afterward. Logs, source
hashes, and result receipts remain privately under
`~/.local/state/common-house-unity/`. These may contain local licensing
diagnostics; do not commit or post the raw logs.

Unity needs the existing normal HOME/XDG licensing context. Redirecting its
configuration home caused exit 198 during qualification; no license data was
copied or activation changed. Native verification isolates project and save
state, but it is not a container security/network sandbox. Do not use it to run
unreviewed source. The T3 container and Open Pilot worker remain unqualified
for Unity. See [project evidence](development/unity-project.md).

## Kept Unity Library

`build_game.py`, `build_poc.py`, `run_unity_tests.py` and `run_editor_method.py` start
their disposable project from the `Library` of the last run whose Editor ended well.
It holds the imported assets and compiled shaders. Unity compares it with the sources
and redoes only what changed. Scripts compile again in every run, because Unity's
script builds only work in the folder they were made in. The copy is per Editor version, in
`~/.cache/common-house-unity/`, and takes about 4 GB.

A failed Editor run does not replace it. Delete the folder to make the next run
start clean, for example after a strange import result. `check_unity_import.py`
never uses it, because it checks that the sources import from nothing.

## Focused Unity tests

```sh
python3 -m unittest discover -s tests -p test_unity_runner.py
python3 scripts/run_unity_tests.py --platform editmode --filter CommonHouse.Tests.ProjectSmokeTests
python3 scripts/run_unity_tests.py --platform playmode --filter CommonHouse.Tests.ProjectPlayModeSmokeTests
```

The runner uses the pinned Editor and accepts a fully qualified namespace,
fixture, or test name. `--timeout SECONDS` bounds execution (default 240).
Both smoke suites passed with `-nographics` on the development host. `--graphics` instead uses
the normal local display for future tests that require rendering; that mode
and wider graphical interaction are not qualified by these headless checks.

Unity Test Framework 1.6.0 is supplied by the installed Editor and recorded in
the manifest/lock. Missing tooling, version mismatch, license failure, process
failure, compiler errors, missing or malformed XML, zero selected tests, skipped
tests, failed tests, and inconsistent result counts fail the command. Each test
must belong to the requested fixture/namespace. The runner never passes `-quit`
to a test invocation, allowing Test Framework to finish writing its results.

The smoke tests check actual scene import/load and the disposable persistent-data
namespace. They intentionally require the runner's explicit test context rather
than writing to the ordinary project save location. Native execution retains
the licensing limitations described above. The successful receipts and failed
probes are summarized in [M0 verification](verification/milestone-0.md).

Run all Python regression checks through the existing isolated T3 environment:

```sh
rtk proxy ~/.local/bin/t3-dev --profile the-common-house test --command 'python3 -m unittest discover -s tests && python3 scripts/check_docs.py'
```

The unchanged default T3 Test/Check Code actions still check the document pack;
the command above adds the Python tools' regression suite. Unity tests must
use the separately qualified native runner.

Recipe ownership: `~/Work/Tools/t3-dev-environments` on the development host.
Installed copy: `~/.local/share/t3-dev-environments`. The profile works with
the original design-only checkout because it needs no new repository scripts.
The private canonical remote is
`https://git.subcult.tv/subculture-collective/the-common-house.git`.
The [implementation plan](implementation-plan.md) links the Gitea task backlog.

## Arrival intro content

The [intro content guide](development/intro-content.md) documents the isolated authored arrival asset and `IntroContentTests`. It loads separately from Case 01. The [intro state guide](development/intro-state.md) describes explicit acknowledgment, recovery, optional expression, and `IntroRehearsalTests`. The [playable opening guide](development/intro-opening.md) covers the separate threshold, reception, and welcome scene. Full-intro presentation and persistence remain later units.

## Case content

The [Case 01 content guide](development/case-content.md) describes the authored
evidence asset, validation rules, and focused `CaseContentTests` command.

The [in-memory state guide](development/case-state.md) describes event retry
behavior, partial evidence, disclosure records, and `CaseStateTests`.

The [consent and routing guide](development/routing-rules.md) describes explicit
authorization, send summaries, selected material, and `RoutingRulesTests`.

The [Case 01 rehearsal](planning/case-01-rehearsal.md) includes observed text
traces for all three outcomes and the focused `CaseRehearsalTests` command.

## Outpost and local POC foundations

The [blockout verification](verification/outpost-foundations.md) covers the
three-room scene, Editor-rendered captures, and physical traversal. Open
`Assets/CommonHouse/Scenes/OutpostBlockout.unity` in the pinned Editor to inspect
the scene. [Movement controls](development/player-movement.md) use the existing
legacy input system. T3 still provides document preview; it does not launch the
game or the Editor.

The [save-store guide](development/case-persistence.md) describes versioned local
storage and disposable tests. The [observation worksheet](playtests/poc-observation-sheet.md)
is blank preparation for future owner-run sessions, not playtest evidence.

## Investigation readers

[Inspection](development/inspection.md) uses E to read and Enter to explicitly
record an inspectable item. The generated scene includes canonical D01/D02 documents.
[Radio review](development/transmission-log.md) uses R, arrow keys, and Enter;
[the notebook](development/notebook.md) uses N and arrow keys. These two readers
start empty until a case interaction acquires a source. A shared modal owner
handles Escape and movement pause, preventing panels from stealing focus.

[Response confirmation](development/send-confirmation.md) opens at the radio
console with E. It renders the selected material and recipients before sending;
the public route needs a separate unauthorized-disclosure acknowledgment.
[Keyboard route](development/keyboard-route.md) lists the movement, look,
focused-action, reader, confirmation, save/load, and pause controls used by
the scripted local route.

[Dialogue presentation](development/dialogue.md) opens with E at a reachable
resident, then uses arrows and Enter. [Ren's private identity and consent
conversation](development/ren-consent.md) stays in the archive alcove; it is
not available through a global shortcut.

Run `python3 scripts/capture_panels.py` to launch a temporary graphical Editor,
open the generated scene, and capture actual Game-view panels including their
text overlays. This operation needs the local display and normal Unity license.
It seeds one received call only inside the disposable copy for the reader
captures. The script exits its Editor and removes project/save state while
retaining private images and receipts. Inspect those images before making a
visual claim. This is scripted rendering evidence, not a human playtest.

[Reader verification and rendered panels](verification/investigation-readers.md)
record the local checks and their limits.

## Case interactions and source comparison

[The household opening](development/opening-household.md) offers care before
the waiting first call. Closing the welcome does not consume the call or
require a reward task. World targets share E, range checks, and occlusion with
inspection. The radio-desk call target opens Ada's transcript.

[The archive tape](development/archive-tape.md) provides E02 through a dated
transcript and sound caption. [Evidence comparison](development/evidence-comparison.md)
adds two player-selected notebook columns; unknown source times are explicit.
[Private-route inspection](development/route-inspection.md) compares the diagram
with actual recipients and records verification separately from consent.

[Case interaction verification](verification/case-interactions.md) records
the focused and integrated results and rendered panels.

## Resident evidence and explicit consent

[The roster and repair note](development/roster-evidence.md) feed the notebook
only after explicit Enter acquisition. Their shared mark remains a hypothesis.
[Ivo's page](development/missing-page.md) has a recoverable conversation path;
[the two repair accounts](development/caller-corroboration.md) support either
consultation order. [Ren's private conversation](development/ren-consent.md)
confirms identity and initially authorizes refusal. Private-contact agreement
is a separate later question after corroboration and route verification.

[Resident evidence verification](verification/resident-evidence.md) records
the scene checks and inspected conversation captures.

See [case resolution verification](verification/case-resolution.md) for send, aftermath, and hint evidence.

## Save controls and readable keyboard panels

[Runtime save/reload](development/runtime-save-reload.md) requires an explicit
development save root. [Keyboard controls](development/keyboard-route.md) cover
movement, looking, scene actions, readers, decisions, and save/load. The shared
[text scale](development/text-scale.md) supports 100–150% at 800×600 or larger.
[Control guidance](development/control-guidance.md) puts the existing nonspoiling
reference in the welcome and ordinary Escape pause screen.
See [verification and screenshots](verification/access-and-reload.md).

## Complete scene routes and local player

[Case route qualification](verification/case-01-routes.md) covers all three
outcomes in both investigation orders, muted transcripts, replay, defer/resume,
and pre/post-send reload. [Local Linux build verification](verification/local-build.md)
records the compiled player, artifact hash, launch command, cleanup, and the
remaining owner-supplied playtest evidence.

```sh
python3 scripts/build_poc.py --target local --smoke
```

## Rendering

The project uses HDRP on Vulkan in linear colour (D-20). Graphical captures need
the local display and the Vulkan device. `scripts/run_editor_method.py` runs
one or more Editor methods in a disposable copy; `--copy-back` returns the
changed `Assets/`, `Packages/`, and `ProjectSettings/` to the checkout. Use it to
regenerate the HDRP settings or the outpost scene, then review the diff. The
[HDRP migration report](verification/hdrp-migration.md) lists the settings,
the light setup HDRP requires, and the verification results.

The game is drawn with real light (D-44); see [how the game is drawn](development/look.md).
Regenerate the Case 01 outpost with
`python3 scripts/build_outpost.py` instead of running the generator directly.
It decimates props, applies the look, and records provenance.

The outpost's floors, walls, and ceilings use saved HDRP materials built from
the CC0 scans by `CommonHouse.Editor.OutpostMaterials.Build`, which the scene
generator calls. They are under `Assets/CommonHouse/Art/Materials/`, and their
mask maps are under `Assets/CommonHouse/Art/Generated/`. Run `git lfs pull`
before regenerating. See [outpost materials](verification/outpost-materials.md).

CC0 models from Poly Haven furnish the rooms. `scripts/fetch_polyhaven.py` downloads
them with provenance entries; `CommonHouse.Editor.OutpostProps` prepares their
materials; and the scene generator places them. See
[outpost props](verification/outpost-props.md).

Residents are generated with MPFB2 from recipes in `tools/characters/recipes/`
(decision D-23). See [characters](development/characters.md) for setup, building,
and the review capture.
[Resident animation](development/resident-animation.md) describes talking, sitting,
and the short walking routines, with the focused scene test command.

## Style board

The [procedural style board](design/style-board.md) is generated by Editor code
under `Assets/Editor/StyleBoard/`. It builds its own unsaved scene and does not
change the playable outpost. Render it with the local display and normal Unity
license:

```sh
python3 scripts/capture_style_board.py
```

## Converted-office home base

The [office complex guide](development/office-complex.md) covers ground-floor
locations, the reusable procedural kit, regeneration, and native checks.
The [home-base design](design/home-base.md) records the owner-selected modern
office reference and DedSec influence while leaving character writing open.

The [telecommunications environment guide](development/telecom-environment.md)
covers connected presentation props, cable trays, patching equipment, and
original printed graphics.

## City assets

The [city kit guide](development/city-assets.md) covers reusable prefabs, snap
dimensions, the separate street review scene, and native checks for future
flashback asset preparation.

## Season 1 props

The whole game uses some of these. They were made for the season that it replaced.

The [Season 1 asset inventory](design/season-01-asset-inventory.md) maps existing, new,
and deferred assets to the scripts. The [reusable prop kit](development/season-one-assets.md)
provides small broadcast, privacy, record, and shared-table objects in a separate review scene.

The [Motion detected source set](development/motion-detected-source-assets.md) adds
reusable exterior basement steps, door variants, a repaired rail, drain, and bin.
Its fixed camera review remains separate from the game.

# How the game is drawn

The whole game, which is the title screen, the house and Case 01, uses [real light](#the-games-look)
(D-44). The older scenes that are not in the game keep [the retro look](#the-retro-look) (D-24).

## The game's look

[D-44](../design/decisions-and-open-questions.md) keeps the simple low-poly rooms and their small
square-edged textures, lights them with real lamps, and puts detailed people in them.

[Verification](../verification/real-light.md) has pictures and frame rates.

`HouseSceneGenerator` and `OutpostSceneGenerator` build the scenes and run `RetroLook` for the low-poly
models and small textures. Then
`CommonHouse.Editor.RealLook` replaces everything that stood in for light:

| Part | What it does |
|---|---|
| Surfaces | Every `CommonHouse/Retro` material gets an HDRP/Lit twin in `Art/RealLight/Materials/`. Textures up to 256 px keep hard edges; larger pictures are smoothed. |
| Props | Those in `DetailedProps` go back to their original models. Decimation broke them, and real light shows it. |
| Residents | The detailed characters in `Art/Characters/resident-*`; see [characters](characters.md). |
| Lamps | Every lamp casts shadows. Colours are 40% closer to white than in the retro look, because skin turns orange otherwise. |
| Faces | A weak light beside the player's head reaches only the residents, so that somebody with a lamp behind them still has a face. |
| Bounced light | Worked out once, when the scene is generated, and stored in light probes half a metre apart (`HouseProbes*` and `OutpostProbes*` in `Art/RealLight/`). The street, the roof and the recordings do without it and use the sky's light or a few extra lamps. |
| Air | Each floor and recording has its own brightness, haze and colour, in a local volume that reaches only that place. Some have several, such as the light and dark ends of the cellar. |
| Glass | `ClearGlass` is for the telephone box, the partitions and the wallboard. `Mirror` is for windows seen from outside by day. The retro step only knows solid surfaces, so glass is added after it. |
| Boxes | The rooms are made of thousands of boxes. `RoomMerger` joins those that share a material, stand near each other and appear together, and stores the result in `Art/RealLight/Rooms/`. |
| Frame | At most 1080 lines, scaled up by HDRP's temporal upscaler, with thin haze and a little bloom. |

Regenerate the house and the title screen, or Case 01, with:

```sh
python3 scripts/run_editor_method.py CommonHouse.Editor.HouseSceneGenerator.Generate --copy-back
python3 scripts/build_outpost.py
```

Both need a graphics card. **After moving a lamp, wall or piece of furniture, generate again**, or the
bounced light will belong to the old room.

### What keeps it fast

Measured on the development laptop (RTX 3050 Ti, 2560×1440); times are for the graphics card alone.

- Working out bounced light every frame cost 11 to 12 ms, more than everything else together. Hence the probes.
- People are 30,000 to 50,000 triangles each, and every lamp in reach draws them again for its shadows.
  Teeth, eyes and lashes therefore cast none.
- Small lamps, such as those on desks, draw their shadows once. People and anything that appears later
  cast none from them, and except for the porch light they do not light people either: the light would
  come through their heads. Doing the same for the room lamps and updating them when needed was slower than
  drawing them every frame.
- The moon has one shadow map instead of four, because it only reaches the street.
- Only the floor or recording that the player is in is switched on. They stand 150 m apart, so that no lamp
  reaches the next one.
- `HouseFrames` measures a built player; see [the playable game](playable-game.md#frame-times).

### Things to know

- The player setting `UNIFIED_BAKER` makes Unity work out the probes on the graphics card. Without it,
  Unity asks for an OpenCL driver.
- `Bake` describes the objects to Unity in very small textures. With the usual size, the thousands of objects
  in the building filled the graphics card and crashed the Editor.
- Generating the house again changes the probes and the joined rooms. Refresh their checksums in the
  [provenance manifest](asset-sourcing.md) afterwards, or `check_provenance.py` fails.
- Orange spots on the walls mean too few rays for each probe; `Bake` uses eight times Unity's usual number.
- Pictures for review: `CommonHouse.Editor.HouseEvidence.Capture` for the house and
  `python3 scripts/capture_outpost.py` for Case 01.

## The retro look

Case 01 was drawn in this look until D-44. It is still the first step for every scene, and the older
scenes, such as `IntroOpening` and the asset reviews, stop there. It was chosen in
[D-24](../design/decisions-and-open-questions.md): models and graphics after late-1990s and early-2000s console games (GTA 3, Silent Hill,
GoldenEye 007, Mission: Impossible 64, Resident Evil, Mizzurna Falls, System Shock). The base is
PS1-style surfaces, with a PS2-era treatment over them. Gameplay, the first-person camera, and tone
are unchanged. The experiments that led here are on the `experiment/*` branches and in
`docs/experiments/` there.

### Regenerating Case 01

```sh
python3 scripts/characters.py setup   # once: pinned Blender, used for decimation
python3 scripts/build_outpost.py      # add --redecimate after changing a decimation target
```

`build_outpost.py` decimates each prop in `tools/look/decimate_targets.json` with Blender into
`Assets/CommonHouse/Art/Retro/Models/`. It then runs `OutpostSceneGenerator.Generate` in a
disposable copy, copies the result back, strips Unity's trailing whitespace, and records
`generated` provenance for the models and textures. Existing decimated models are kept, because
FBX export embeds a timestamp. Rebuilding unchanged models would only add churn.

The generator first builds the realistic outpost (CC0 materials, props, lights). Then
`CommonHouse.Editor.RetroLook` converts it as below, before `RealLook` replaces the light:

| Part | What it does |
|---|---|
| Surfaces | Every material becomes a `CommonHouse/Retro` material. The shader lights and fogs each vertex and samples small textures without filtering. Geometry is not snapped to a pixel grid, and textures use ordinary perspective correction. |
| Textures | Each colour map is area-averaged to 64 px (`Art/Retro/Textures/`). Walls, floors, and ceilings repeat every 1.6 m. |
| Props | Each Poly Haven prop is swapped for its decimated model, lined up with the original's bounds. The chalkboard and pendant lamp keep their original meshes, because decimation broke them. |
| Lighting | `RetroLighting` passes the scene's point lights, ambient colour, and fog (5–22 m, brownish grey) to the shader. Shadows are off. |
| Frame | `RetroScreen` on the player camera renders 448 lines through HDRP dynamic resolution, scaled up with Catmull-Rom. Then `HazeFilter` (glow, warm tint, lifted blacks) and `ColorDepth` (6 bits per channel, light ordered dither) run. |

IMGUI panels are drawn after the scale-up, at full resolution, so text stays sharp.

On 2026-09-29, the owner reported texture swimming during camera movement and requested removal of that effect for now. The shared surface shader now uses stable geometry and perspective-correct texture mapping in its colour and depth passes. Existing scenes use the change without regeneration. Low-poly assets, small textures, lighting, fog, and the frame post-processing remain in place.

The local graphical check `python3 scripts/capture_panels.py --intro --scale 1.5` passed after this change. The arrival-world image was inspected and the surface shader rendered successfully. Evidence is retained privately at `~/.local/state/common-house-unity/panel-graphics-20260930T033838Z-ifsy1lvd`. The disposable snapshot included the owner's current Editor-generated project settings; those files were not edited or committed for this task. This static capture is not a human camera-motion playtest or a new desktop build.

### Limits of the retro look

- HDRP only applies dynamic resolution in play mode. Editor captures (`capture_outpost.py`)
  reproduce it by rendering 448 lines and scaling up. Only the built player or play mode shows the
  real path.
- `ColorDepth` and `HazeFilter` find their shaders by name, so the shaders live in
  `Look/Resources/`. Moving them elsewhere strips them from builds, and the player logs
  "Missing shader".
- The retro shader is unlit as far as HDRP knows. HDRP lights, shadows, decals, fog, and ambient
  occlusion do not affect it. Lamps still matter, because `RetroLighting` reads them.
- Tuning is in `RetroLighting` (ambient, fog, lamp strength), in the volume profile that
  `RetroLook` writes (haze and dither), and in `RetroScreen.lines`.

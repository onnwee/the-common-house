# Six looks for the current house

Made on 2026-12-22 so the owner can choose an art direction. This is an experiment:
D-24 still sets the look, and nothing here is used by the game.

Each picture shows the same camera, room and residents.

| Look | What changes from the game | Residents and furniture |
|---|---|---|
| `now` | Nothing: 448 lines scaled up, 64 px room textures, 6-bit color with dither, haze | Low-poly |
| `clean` | Full resolution, smoothed edges, larger filtered textures, light per pixel; no dither, light haze | Low-poly |
| `anime` | Flat color, a hard shadow edge on people, soft light in rooms, ink lines | Detailed |
| `lit` | Real shadows, bounced light and light haze; textures stay small and sharp-edged | Low-poly, 512 px faces |
| `real` | The same light as `lit` with the scanned materials | Detailed |
| `mix` | The rooms and light of `lit` | Detailed residents, low-poly furniture |

Pictures: [front step](house-looks/compare-step.jpg), [commons](house-looks/compare-commons.jpg),
[kitchen](house-looks/compare-kitchen.jpg), [radio room](house-looks/compare-radio.jpg),
[repair](house-looks/compare-repair.jpg), [Ren](house-looks/compare-ren.jpg).
The mix was added later: [`lit`, `mix` and `real` side by side](house-looks/compare-lit-mix-real.jpg).

## Limits

- These are Editor stills, averaged over 40 frames at 1440 lines. None of the new looks
  has been played, and no frame rate has been measured.
- The office furniture, windows and plant are simple boxes in every look. They stand out most in `real`.
- Residents' faces are the current ones. No look includes new modeling.
- Dev's skin comes from a CC0 pack whose file names no author, so `scripts/characters.py build`
  stops on it. The pictures used a placeholder credit in a throwaway copy. Record the author
  before using detailed residents in the game.

## Take the pictures again

Use a disposable copy of the project. `HouseLooks.Capture` opens `House.unity`, changes it in
memory and saves nothing to the scene.

1. Build the detailed residents: `python3 scripts/characters.py build resident-ren resident-ivo resident-jo resident-min resident-dev resident-kit`.
2. For sharper faces, set `RETRO_TEXTURE_SIZE` to 512, run `scripts/characters.py retro` for the same
   residents, and copy each `<id>_albedo.png` to `Assets/CommonHouse/Experiments/Looks/Faces/<id>_512.png`.
   Without these files the looks use the game's own textures.
3. Run Unity 6000.4.10f1 with a graphics device, `COMMON_HOUSE_ENV=test` and
   `COMMON_HOUSE_TEST_DATA_PATH` set to a disposable folder:
   `Unity -batchmode -quit -force-vulkan -projectPath <copy> -executeMethod CommonHouse.Editor.Experiments.HouseLooks.Capture`.

`COMMON_HOUSE_LOOKS` and `COMMON_HOUSE_VIEWS` limit the run, for example `anime,lit` and `kitchen`.
On the 31 GB laptop, Unity needs `taskset -c 0-4`; with all cores it passed 7 GB.

# The curling hall, the stones, the brooms and the sounds

What the files in `assets/arena` are made with. The mod only loads those, so none of this is needed to build the mod.

1. `builder` (C#, no game needed) models everything, draws the prints and signs (`Art.cs`, the small ones in `Small.cs`), makes the textures (`Textures.cs`) and works out the light of the lamps (`Baker.cs`). It writes to `out`.
2. `sounds/make.mjs` (Node and ffmpeg) makes the sounds.
3. `unity` (Unity 6000.2.15f1, no packages but the built-in modules in its manifest) turns all of that into asset bundles. The shaders are in `unity/Assets/Curling`.

The hall has the walls, roof and stands of the game's arena, at the same measures: the game's spectators sit in our seats, and its Christmas lights hang from our beams. Everything about the ice, from the hog lines to the sheets' width, comes from `src/Shared/Plan.cs`, which the mod's rules use as well. The lines and rings are drawn by the ice's shader (`Ice.hlsl`), so they stay sharp up close.

| Where | What |
|---|---|
| `Hall.cs` | walls, roof, windows, ice, carpet, boards, scoreboards |
| `Hall.Stands.cs` | seats, steps, rails, and what people leave between the seats |
| `Hall.Rig.cs` | big lamps, truss, stage lamps, hoists, air ducts, loudspeakers |
| `Hall.Tables.cs`, `Hall.Desk.cs` | the long tables behind the sheets, and everything that lies on them |
| `Hall.Studio.cs`, `Hall.Cases.cs` | television cameras, flight cases |
| `Hall.Cafe.cs`, `Hall.Store.cs`, `Hall.Fixed.cs` | the coffee stand, the storage corners, what is fixed to the walls |
| `Outside.cs`, `Hills.cs`, `Trees.cs`, `Evening.cs` | what is behind the windows: car park, village, pond, woods, mountains, sky. The windows are real openings with panes in them |
| `Things.cs`, `Gear.cs` | stones and brooms |
| `Local.cs`, `Kit.cs`, `Shapes.cs` | what all of it is built with |

Small things come twice: in full, and simpler for whoever is further away (`Group`, `Twice` and `Fine` in `Local.cs`). In the game that is a `LODGroup` each, and the mod sets their distances to the player's graphics setting (`HallView.cs`).

`curling.bundle` has the hall put together, and the sounds. The shapes and pictures are in `curling-1.bundle` to `curling-7.bundle`, because the game unpacks several files at the same time: the hall is there in a third of the time one file takes. How many there are is set in `Arena.cs` and in the mod's `Bundle.cs`.

Competitive Adjustments takes every part with "glass" in its name for the rink's, which is why the windows are called panes (`Safe` in `Arena.cs`).

## Making it

In Git Bash:

```bash
node get.mjs                                            # once: the pictures, about 150 MB
cd builder && dotnet build -c Release                   # once, and then
dotnet bin/Release/net10.0/CurlingBuilder.dll textures  # after a change in Textures.cs
dotnet bin/Release/net10.0/CurlingBuilder.dll art       # after a change in Art.cs or Small.cs
cd ../sounds && node get.mjs 424169 316688 481864 792565 858891 560966 669719 732880   # once: the recordings
node make.mjs && cd ..                                  # after a change in make.mjs

./go.sh 0.1 quick      # model, light and bundles, rough and fast (under a minute)
./go.sh 2.25 build     # the best light and compression, for what goes out (five minutes)
cp unity/Build/curling*.bundle ../../assets/arena/
```

`CurlingBuilder.dll bake 0.1 photo,end,side` draws pictures of the model with its light into `out/looks`, without the game: the views are in `shots.txt`. `CurlingBuilder.dll check 30000` looks around everywhere for holes and for surfaces seen from behind, which the game doesn't draw. With `COSTS=1` set, `CurlingBuilder.dll costs 40` lists what takes the most triangles.

## The pictures

From [ambientCG](https://ambientcg.com) (free, CC0): Carpet012, Concrete046, CorrugatedSteel007A, Fabric030, Fingerprints002, Granite002A, PaintedMetal004, Rubber003, Snow010A, SurfaceImperfections003, SurfaceImperfections013, Wood049. `get.mjs` puts them into `sources`.

## The recordings

From [Freesound](https://freesound.org), all given away by their authors ([CC0](https://creativecommons.org/publicdomain/zero/1.0/)). They aren't in the repo.

| Number | Recording | By | In |
|---|---|---|---|
| [424169](https://freesound.org/s/424169/) | stone_sliding | Rooms_Boxes | slide |
| [316688](https://freesound.org/s/316688/) | Stone rolling on stone_pestle & mortar | Alex_hears_things | slide |
| [481864](https://freesound.org/s/481864/) | Scrub with Stiff Brush | craigsmith | sweep |
| [792565](https://freesound.org/s/792565/) | Scrubbing Brush | Ultra-Edward | sweep |
| [858891](https://freesound.org/s/858891/) | Stone on Stone Hit | xtra1 | clack |
| [560966](https://freesound.org/s/560966/) | Stone Strike/Hit | Bricklover | clack, bump |
| [669719](https://freesound.org/s/669719/) | heavy thumps on stone | vestibule-door | bump |
| [732880](https://freesound.org/s/732880/) | Footsteps on frozen lake | SoundsLikeYukon | step |

## Fonts

Alfa Slab One, Anton, Graduate, Kaushan Script, Lobster, Racing Sans One, Righteous and Saira Condensed, all under the SIL Open Font License. Each one's copyright and licence is next to it in `fonts`.

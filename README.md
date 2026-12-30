<img src="assets/icon.svg" width="64" height="64" alt="">

# Curling

A curling game mode for [Puck](https://store.steampowered.com/app/2994020/Puck/): four sheets of curling ice in the hangar instead of the rink, granite stones instead of pucks, and brooms instead of sticks.

It's on the Workshop as [Curling](https://steamcommunity.com/sharedfiles/filedetails/?id=3866280922), for game build B1692.

## Playing

Server and players need the mod. Set `"gameMode": "curling"` in the server's `server_config.json`, or type `/mode curling` while it runs. In any other mode the mod only adds `/mode`.

During the warmup all four sheets are open. Stand at a hack, the two black footholds behind the house, and press slide to take a stone. Everybody can throw and sweep as much as they like. When the warmup is over, the match starts on sheet B.

Throwing, with the game's default keys:

| Key | |
|---|---|
| mouse | aims at the far house |
| A / D | which way the handle turns, and so the side the stone curls to |
| W | pushes off; hold sprint as well for a hard one |
| W / S | a little faster or slower while you slide |
| Space | lets go. At the hog line, the thick red one, the stone lets go by itself |

Everybody else sweeps: run along with the stone and move the mouse back and forth so the broom brushes the ice right in front of it. A swept stone goes further and curls less. Two sweepers do more than one, a third is only in the way.

- The teams take turns, stone by stone. You throw in the order of your positions: lead, second, third, fifth, skip.
- A stone has to get over the far hog line, and it is out when it touches a side line or goes over the back line.
- The first few stones of an end may not knock out a guard of the other team. If they do, everything is put back and the stone that did it is taken away.
- When all stones are thrown, the team with the stone closest to the middle gets a point for each of its stones that is closer than the other team's best.
- The team with the hammer throws the last stone. Whoever scores gives it to the others. After an end without points it stays where it is.
- A draw after the last end means an extra one.

### The hall

It has the measures of the game's hangar, with the game's crowd in the seats. Behind the windows it is a winter evening all year round, and the clocks on the walls show your own time. Things are drawn in full from close by and simpler from afar; how close depends on the quality in your settings.

### Commands

| Command | Who | What it does |
|---|---|---|
| `/mode` | everyone | shows the game modes |
| `/mode <name>` | everyone | changes the mode: moderators right away, everyone else starts a vote |
| `/test [players per team]` | moderators | puts you in a team, fills both up with bots and starts |
| `/bots [blue\|red] <count>` | moderators | adds bots; `/bots play`, `/bots still` and `/bots clear` make them play, stand still or leave |
| `/clear` | moderators | takes the stones off the ice during the warmup |

### Settings

The server writes `curling_game_mode_config.json` the first time curling runs.

| Setting | Default | |
|---|---|---|
| `phaseDurationMap` | `Play` 45 | seconds of every phase; `Play` is how long somebody has for a stone |
| `ends` | 4 | |
| `stonesPerTeam` | 4 | in an end, up to 8 |
| `guardedStones` | -1 | the first stones of an end that may not take out a guard; -1 is the share real curling has, 5 of 16 |
| `sheet` | `"B"` | where matches are played, A to D |
| `strictHogLine` | false | with this, a stone that isn't let go before the hog line is out |
| `practiceStones` | 8 | stones that stay on each sheet in the warmup before the oldest one goes |
| `guide` | true | shows players where a stone will go. Without it, it is all by eye |

### With Competitive Adjustments

Both mods can be on. How players skate there, how strong their sticks are, how large the arena is and how far a blade can be turned is all for hockey: in curling everybody walks in shoes, brooms lie flat on the ice, and the hall and its sheets keep their size. Hockey has its own settings back as soon as the mode changes.

### With a scenery mod

A building from Dem's Scenery Loader is taken down while curling is on, and comes back with the next mode. Players keep what they have chosen there.

## Building

Needs the .NET SDK and the game or its dedicated server, whose own assemblies it is built against.

```powershell
dotnet build CurlingMod.csproj -c Release
```

**This also puts the mod into the installed game's `Plugins` folder.** To build without touching the game, and against the dedicated server:

```powershell
dotnet build CurlingMod.csproj -c Release "-p:PluginDir=C:\some\folder" "-p:GameDir=C:\Program Files (x86)\Steam\steamapps\common\Puck Dedicated Server"
```

Raise `<Version>` in the csproj with every version that goes out: when someone has two copies of the mod on, the newest one runs. Server and players need versions with the same `Wire.Version` (`src/Net/Wire.cs`).

## What's in here

- `src`: the mod, server and client in one. `Game` has the rules, `Shared` the ice and the measurements of the hall, `Client` everything you see and hear, `Net` what the server tells the players, `Modes` the `/mode` command. `Debugging` only does something on a test server.
- `assets/arena`: the hall, the stones, the brooms and the sounds. All eight files belong together
- `tools/arena`: what those files are made with ([how](tools/arena/README.md))
- `tools/checks`: checks of the ice and the rules that need no game: `cd tools/checks && dotnet run -c Release`

## Credits

The textures are made from pictures by [ambientCG](https://ambientcg.com). The sounds are cut from recordings on [Freesound](https://freesound.org) that their authors gave away (CC0): Rooms_Boxes, Alex_hears_things, craigsmith, Ultra-Edward, xtra1, Bricklover, vestibule-door and SoundsLikeYukon. [Which ones](tools/arena/README.md)

The sponsors in the hall are made up.

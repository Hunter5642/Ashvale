# Ashvale

A medieval platformer made with MonoGame. The volcano above Ashvale has woken up and rocks are
raining down on the valley. As the knight, you climb the ledges, carry the stranded villagers
back to the castle, then haul a giant seal stone to the top of the volcano and plug it for good.

## Controls

|Key|Action|
|---|---|
|**Arrow keys** / **A** and **D**|Run|
|**Space**|Jump|
|**Down** / **S**|Drop through a ledge|
|**E**|Pick up a villager, or seal the crater|
|**Up** / **W** (hold)|Raise your shield|
|**Esc**|Pause, or go back a screen|
|**M**|Mute|
|**Mouse**|Click the menu buttons|

## How to play

There are four levels. The first three are rescues, and the last one is the climb up the volcano.

**Rescuing villagers.** Each rescue level has 5 villagers waiting on the road and the ledges.
Walk up to one, press **E** to put them on your back, and carry them to the castle gate on the
left. You can carry up to 3 at once, but each one slows you down and lowers your jump, so you
have to decide how many to grab per trip. The minimap at the top and the arrow at the edge of
the screen show you where to go.

**Rocks.** Rocks fall the whole time, and the volcano gets angrier with every villager you save.
Hide under a ledge, or hold **W** to raise your shield. The shield runs on an energy bar, and
once two villagers are safe a spinning shield power-up shows up to refill it.

**Cracked ledges.** These crumble a moment after you land on them, then come back a few
seconds later. Keep moving.

**The volcano.** You carry the seal stone over your head the whole way up. It's heavy, so you
can't jump the cliffs. Climb the zigzag ledges in front of each one instead. Every rock that
hits you chips the stone, and if it breaks you start over at the bottom with a new one. At the
very top, press **E** at the crater's edge to seal it.

**Lives.** You start with 3 lives and earn 1 more for each level you clear, up to 5. Getting hit
costs a life and drops anyone you were carrying, and they run back to where you found them.

**Stars.** Each level has 3 stars: clear it, don't lose a life, and beat the goal time. The goal
time stays a secret until you've cleared the level once.

|Level|Goal time|
|---|---|
|The Road to the Castle|1:15|
|The Foothills|1:20|
|The Foot of the Volcano|1:30|
|The Top of the Volcano|0:45|

**Saving.** The game saves as you go. **Continue** on the title screen picks up where you left
off, and your best times and stars are kept even after you win or lose.

## Running it

### From the code

Install the .NET 9 SDK (or newer), then run this in the project folder:

```
dotnet run
```

### The downloads

Players don't need .NET. On a Mac, run `./publish.sh` in the project folder. It makes three files
in `Releases/` (git ignores this folder), each with its own "How to start.txt":

|File|For|
|---|---|
|`Ashvale-Windows.zip`|Windows 10 or 11. Players run `Ashvale.exe`|
|`Ashvale-Mac.zip`|Any Mac, Apple Silicon or Intel. Players open `Ashvale.app`|
|`Ashvale-Linux.tar.gz`|64-bit Linux. Players run `Ashvale`|

The game isn't signed with a paid developer account, so the first time it opens:

- **Windows:** on "Windows protected your PC", click **More info**, then **Run anyway**.
- **Mac:** try to open it, then go to **System Settings > Privacy & Security**, click
  **Open Anyway** and enter your password.

## How it's built

- **Levels** are text files in `Content/` (`level1.txt` to `level4.txt`), read by `Tilemap.cs`.
  Each number is a tile: `1`-`2` road, `3`-`5` ledges, `6` a villager, `7` a cracked ledge, `8`
  the crater. The volcano also has a line of points for its solid rock (`Terrain.cs`).
- **Saving** writes JSON to the player's app data folder (`SaveFiles.cs`, `SaveData.cs`,
  `Records.cs`), so saves are never in the project or committed.
- **The 3D object** is the spinning shield power-up, built from triangles in `ShieldModel.cs`
  and drawn with a lit `BasicEffect`.
- **Particles** (`Particles/`) make the embers, falling ash, rock chips, dust, explosions and
  fireworks.
- **The camera** (`Camera.cs`) scrolls, zooms and shakes, and the background scrolls at half
  speed so it looks far away.
- **The game class** is split by job: `AshvaleGame.cs` (setup and menus), `.Levels.cs`,
  `.Play.cs`, `.Volcano.cs`, `.Ending.cs`, `.Draw.cs` and `.Hud.cs`. Level names, stories and
  goal times are in `Levels.cs`, and the menu text and credits are in `MenuText.cs`.
- **The art:** `Art/` has the original pictures, and the scripts in `Tools/` cut them out and
  size them into the game's art in `Content/`.
- **Unit tests** are in `Ashvale.Tests`. Run them with `dotnet test` in that folder.

## Credits

Every piece of art, sound and font is listed in [ASSETS.md](ASSETS.md) with where it came from
and its license. The knight and the castle painting are from ChiliGames (CC0), the font is
MedievalSharp (Open Font License), and the castle gate, villagers, rocks, platforms and
volcano art were made with Google Gemini. The music and sound effects were made with AI.

Made by Hunter Rush for CIS 580 - Foundations of Game Programming at
[Kansas State University](https://ksu.edu).

# Ashvale

A small medieval platformer built with MonoGame, grown out of the Ashvale title screen.

The volcano above Ashvale has woken, and rocks are raining down on the valley. A knight
climbs the ledges along the road to reach the villagers stranded outside the castle and
carries them back to the castle gate, taking cover under the ledges or under his raised
shield when the rocks come.

**Goal:** carry every villager in a level back through the castle gate, and clear all three
levels.

**3D object:** the spinning shield power-up that refills the shield's energy. It turns up
once two villagers are safe in a level. See [The 3D model](#the-3d-model).

## Running it

Requires the .NET 9 SDK. From the project folder:

1. `dotnet tool restore` (first time only, installs the MonoGame content builder)
2. `dotnet run`

## Controls

|Key|Action|
|---|---|
|**Left arrow** / **A**|Run left|
|**Right arrow** / **D**|Run right|
|**Space**|Jump|
|**Down arrow** / **S**|Drop through a ledge|
|**E**|Pick up the villager you are touching|
|**Up arrow** / **W** (hold)|Raise the shield over your head|
|**Left mouse button**|Press a menu button|
|**M**|Mute or unmute the sound|
|**Esc**|Exit|

## Menus

The title screen has four buttons:

- **Continue** picks up a saved game on the level it was on, with the same lives and the
villagers already brought home. It is greyed out when there is no save.
- **New Game** starts over from the first level, replacing any save.
- **Settings** opens a menu with two more screens: **Controls**, which lists every key,
and **How to Play**, which explains the objective and how to win or lose.
- **Quit** closes the game.

Each level opens with a story screen, and **Begin** starts it. When a level ends,
**Next Level** or **Play Again** carries on, and **Main Menu** goes back to the title
screen.

## Playing it

There are three levels: The Road to the Castle, The Foothills, and The Foot of the
Volcano. Each one opens with the volcano throwing a few rocks clear of its mouth, and
then the knight is free to move.

### Carrying villagers

Every level has **5 villagers** waiting on the road and the ledges. Walk up to one and
press **E** to lift them onto your back, then carry them to the **castle gate** at the
left end of the road. Walking into the gate lets everyone you're carrying through. Get
all 5 through to clear the level. When you pick up the first villager of a trip, and again
when your hands are full, a message at the top of the screen reminds you to carry them to
the gate.

You can carry up to **3** at once, which saves trips, but each one slows you down and
lowers your jump:

|Carrying|Run speed|Jump height|What you can climb|
|---|---|---|---|
|0|300|250|Everything|
|1|255|212|Everything, just|
|2|210|160|From a low ledge up to a high one only|
|3|165|116|Nothing, you can only drop down|

A low ledge is 200 pixels above the road and a high ledge 120 above a low one.

The minimap shows the gate (green), the waiting villagers (gold), the shield power-up
(blue) and the knight (white). When the next place to go is off screen, an arrow at the
edge points to it: the gate when your hands are full or nobody is left waiting, and the
nearest villager otherwise.

### Rocks and lives

Rocks fall from the sky the whole time. The first level starts with 3 and each later level
starts with one more. Rescuing villagers angers the volcano: every two through the gate add
a rock, and the ones on your back count half as much. When a rock joins the fall, the
volcano rumbles and throws up a shower of embers. There are never more than 8.

|Villagers|Rocks on level 1|
|---|---|
|None|3|
|Carrying 3|3|
|2 safe|4|
|2 safe, carrying 3|4|
|4 safe|5|
|4 safe, carrying 1|5|

Level 2 tops out at 6 rocks and level 3 at 7.

A rock that hits the knight, or anyone on his back, costs a life, and **anyone you're
carrying runs back to where you found them**, with a message saying how many you dropped.
The rock breaks on him, and the rocks they added break up in the sky at once. Villagers
already through the gate stay safe, and the level keeps going. The knight flashes for a
moment afterwards, and rocks pass through him while he does. He starts with **3 lives**
and earns one more for every level he clears, up to 5. Losing the last life ends the game.

### The shield

Hold **Up** or **W** to raise the shield over your head. Rocks that land on it smash
harmlessly, but while it's up you move at half speed and can't jump. It runs on the
energy bar under the minimap:

- Holding it up uses 25 energy a second, and each rock it blocks uses 30 more.
- Once it has been down for a second, the bar refills at 20 a second.
- If the bar runs out, the shield drops and stays locked (the bar turns red) until it
  refills to 40.

A full bar lasts 4 seconds held up with nothing hitting it. Holding it for 1.5 seconds and
blocking one rock leaves 100 - 37.5 - 30 = 32.5, and the bar is full again 1 + 67.5 / 20
= about 4.4 seconds later.

Once two villagers are safe in a level, the **shield power-up** turns up, spinning above a
ledge. Grab it to fill the energy bar. It comes back on another ledge 20 seconds after
you grab it.

## The tilemap

The road and the ledges are a tilemap (`Tilemap.cs`). Each level is a text file in
`Content/`:

```
tileset
80, 80
90, 15
0,0,0,0,0,...
...
1,1,2,1,1,...
```

The first line is the tileset, the second is the size of one tile in the tileset, and the
third is the size of the map in tiles. After that comes one line per row of the map, so the
file looks like the level. `0` is empty, `1` and `2` are the road, and `3`, `4` and `5`
are the left end, middle and right end of a ledge. A `6` marks where a villager waits,
standing on the tile below it. It isn't a tile, so that spot is left empty. The 80 pixel
tiles are drawn at half size, 40 pixels, so the 90 x 15 map fills the 3600 x 600 world
exactly.

Every tile that isn't empty is solid from above: the knight lands on it and so do the
rocks. You can jump up through a ledge from below, press **Down** or **S** to drop back
down through it, and walk underneath it, which is what makes ledges useful as cover. The
road can't be dropped through. The low ledges can be reached from the road, and the high
ones only from a low ledge.

## The art

The castle gate, the road, the villagers and the falling rocks were made with Google
Gemini, using the background and the knight as a style reference so everything matches
them. The original pictures are in `Art/`, and `Tools/cut_sprites.py` (it needs Pillow:
`pip install pillow`) cuts each one out of its white background, sizes it, and builds the
game's textures. It also makes the two road tiles join each other without a seam, and it
draws the ledge pieces to match Gemini's ledge.

Everything is drawn at twice the size the game shows it (the tiles are 80 pixels and shown
at 40), so it stays sharp when the camera zooms in on the volcano and the knight.

## The 3D model

The shield power-up is a 3D model built out of triangles in code, the same way as the crate
in the lighting and cameras tutorial. It is drawn with a lit `BasicEffect`, spinning and
bobbing above a ledge.

|File|What it does|
|---|---|
|`ShieldModel.cs`|Builds the shield: blue with a gold rim and a raised gold cross. The blue and gold parts are separate vertex buffers so each gets its own color|
|`ShieldPickup.cs`|Places the power-up over a ledge, spins and bobs it, and draws it|
|`Graphics3D.cs`|Shared 3D setup: the projection, the lights, and getting the graphics device ready to draw in 3D|

The model's three matrices are set up to match the 2D world:

- **World** scales, spins and moves the shield to its spot, in the same pixels as the sprites.
- **View** is the camera's `GetTransform()`, so the model scrolls, zooms and shakes with the
  world.
- **Projection** is orthographic, like SpriteBatch's, so one unit is one pixel.

SpriteBatch turns the depth buffer off, so `Graphics3D.Begin()` turns it back on before the
model is drawn. The power-up is drawn after the tilemap and before the knight.

## Saving

The game saves to `ashvale_save.json`, next to the game itself, using
`System.Text.Json` to serialize a `SaveData` object (`SaveData.cs`):

```json
{
  "Level": 1,
  "Lives": 4,
  "SafeVillagers": [ 0, 3 ]
}
```

`SafeVillagers` lists the villagers already through the gate, numbered in the order the
level file lists them (top to bottom, then left to right). It saves when a new game
starts, when villagers are brought through the gate, when the knight loses a life, and
when a level is cleared. **Continue** reads it back in and starts the saved level with
those villagers already safe and the lives the knight had. Winning or losing the game
deletes the save.

## The world

Ashvale is three screens wide, and the camera scrolls to follow the knight. The map
across the top of the screen shows the whole world, the part you can see, where the
knight is (white) and where the villager is (gold). When the villager is off screen, a
gold arrow at the edge points the way.

The castle and volcano painting scrolls at half the speed of the road, so it looks far
away. Every other copy of the painting is mirrored, so the copies meet without a seam.

## Visual effects

|Effect|Where it is|How it works|
|---|---|---|
|Scrolling, zoom and screen shake|`Camera.cs`|Every layer is drawn with `SpriteBatch.Begin(transformMatrix: camera.GetTransform(...))`. The camera zooms in on the volcano at the start of a level and on the knight when a level ends, and shakes the screen for eruptions, landing rocks and hits|
|Parallax layers|`ParallaxBackground.cs`|The background batch uses a transform that scrolls at 0.5 times the world's speed|
|Tile layer|`Tilemap.cs`, `CastleGate.cs`, `VillagerSprite.cs`|Drawn through the camera with `SamplerState.LinearClamp`, so the art, drawn at half size, stays smooth. Carried villagers are drawn smaller, stacked on the knight's back with their arms up|
|Spinning rocks|`RockAnimation.cs`|Each falling and erupting rock is one picture, turned a little more every frame|
|Volcano embers|`Particles/EmberParticleSystem.cs`|Sparks drawn with `BlendState.Additive` that fade from yellow to orange to red|
|Falling ash|`Particles/AshParticleSystem.cs`|Spinning, semi-transparent flakes, each tinted its own grey|
|Rock debris and dust|`Particles/DebrisParticleSystem.cs`, `Particles/DustParticleSystem.cs`|Rock chips tinted from a set of rock colors that tumble and settle on the road or a ledge, plus translucent clouds of dust|
|Explosion and sparkles|`Particles/ExplosionParticleSystem.cs`, `Particles/SparkleParticleSystem.cs`|Additive bursts when the knight is hit, when you pick up a villager or bring them through the gate, on his back and where villagers run back to after a hit, and as fireworks when you win|
|3D shield power-up|`ShieldModel.cs`, `Graphics3D.cs`|A lit 3D model drawn between the sprite batches, with the camera's transform as its view (see [The 3D model](#the-3d-model))|
|Raised shield|`KnightSprite.cs`|The shoulder pad stays on his shoulder, tipped up a little, while the shield angles up over his helmet, held by an arm hidden behind his head. Both pieces are cut from the knight's arm art. A white copy of the shield is drawn in blue with `BlendState.Additive` as a pulsing halo that dims as the energy runs down|
|Flashing after a hit|`KnightSprite.cs`|The knight is drawn faded every other tenth of a second while rocks pass through him|

The particle engine (`Particle.cs`, `ParticleSystem.cs`, `RandomHelper.cs`) draws through
the camera, which it gets from `Game.Services`.

## Sound

Music plays on a loop the whole time, and sound effects play when:

- a button is clicked
- a volcano erupts at the start of a level
- the knight jumps
- the knight picks up a villager (the rescue sound, pitched down), or tries to with his
  hands full (a low click)
- villagers are brought through the gate
- the shield goes up (a low click), blocks a rock (the hit sound, pitched up into a
  clang), or runs out of energy (a low thud)
- the knight picks up the shield power-up (the rescue sound, pitched up)
- a rock hits the knight, and on the last life the music drops so the loss stands out
- the last villagers of a level reach the gate and a fanfare plays

Press **M** at any time to mute or unmute everything.

## Unit tests

The energy bar (`ShieldEnergy.cs`) and the villager group (`VillagerGroup.cs`) have unit
tests in `Ashvale.Tests`. To run them:

1. `cd Ashvale.Tests`
2. `dotnet test`

## Assets

All artwork and fonts used are listed in [ASSETS.md](ASSETS.md), along with their
sources and licenses. Everything is CC0, public domain, CC-BY 4.0, the Open Font
License, or the Microsoft Permissive License.

The music and sound effects were made by AI, and so were the castle gate, road, villagers
and rocks (Google Gemini).

---

Created for CIS 580 - Foundations of Game Programming at
[Kansas State University](https://ksu.edu).

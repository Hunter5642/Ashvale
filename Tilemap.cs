using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashvale.Collisions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale;

/// <summary>
/// A level made of tiles, and on the volcano solid rock, read from a text file
/// </summary>
public class Tilemap
{
    /// <summary>
    /// How much the 80 pixel tiles are scaled, so each one is 40 pixels in the world. The art is
    /// twice the size it's drawn at so it stays sharp when the camera zooms in
    /// </summary>
    public const float SCALE = 0.5f;

    /// <summary>
    /// How far below a tile's top something still lands on it
    /// </summary>
    public const float LANDING_TOLERANCE = 1;

    /// <summary>
    /// The tiles that make a ledge: its left end, middle and right end. The road below them can't
    /// be dropped through
    /// </summary>
    private const int LEDGE_LEFT = 3;
    private const int LEDGE_RIGHT = 5;

    /// <summary>
    /// The numbers that mark where a villager waits and where the crater is in a map file. They
    /// aren't tiles, so those spots are left empty
    /// </summary>
    private const int VILLAGER_SPOT = 6;
    private const int CRATER_SPOT = 8;

    /// <summary>
    /// The number for a tile of a crumbling ledge. A row of them makes one ledge
    /// </summary>
    private const int CRUMBLING = 7;

    /// <summary>
    /// The tile size and the map size
    /// </summary>
    private int _tileWidth, _tileHeight, _mapWidth, _mapHeight;

    /// <summary>
    /// The tileset texture
    /// </summary>
    private Texture2D _tilesetTexture;

    /// <summary>
    /// The tiles in the tileset
    /// </summary>
    private Rectangle[] _tiles;

    /// <summary>
    /// The cracked ledge tiles, and their left end, middle and right end
    /// </summary>
    private Texture2D _crumblingTexture;
    private Rectangle[] _crumblingTiles;

    /// <summary>
    /// The ledges that fall away a moment after the knight lands on them
    /// </summary>
    private readonly List<CrumblingLedge> _crumblingLedges = new();

    /// <summary>
    /// The map's tiles
    /// </summary>
    private int[] _map;

    /// <summary>
    /// The map file's name
    /// </summary>
    private readonly string _filename;

    /// <summary>
    /// Where the villagers wait, in the order the map file lists them
    /// </summary>
    private readonly List<Vector2> _villagerSpots = new();

    /// <summary>
    /// Where each villager's feet go, in the order the map file lists them
    /// </summary>
    public IReadOnlyList<Vector2> VillagerSpots => _villagerSpots;

    /// <summary>
    /// Where the bottom of the crater goes, or null if the level has none
    /// </summary>
    public Vector2? CraterSpot { get; private set; }

    /// <summary>
    /// The solid rock of a level like the volcano, or null if the level has none
    /// </summary>
    public Terrain Terrain { get; private set; }

    /// <summary>
    /// How tall the level is in the world
    /// </summary>
    public float Height => _mapHeight * TileHeight;

    /// <summary>
    /// A tile's width in the world
    /// </summary>
    private float TileWidth => _tileWidth * SCALE;

    /// <summary>
    /// A tile's height in the world
    /// </summary>
    private float TileHeight => _tileHeight * SCALE;

    /// <summary>
    /// Creates a tilemap from a map file
    /// </summary>
    /// <param name="filename">The map file, like "level1.txt"</param>
    public Tilemap(string filename)
    {
        _filename = filename;
    }

    /// <summary>
    /// Reads the map file and loads its tileset. The file's first line names the tileset, the
    /// second gives the tile size, the third the map size, then one line per row of the map,
    /// and an optional "terrain" line and the rock's shape after that
    /// </summary>
    /// <param name="content">The ContentManager</param>
    public void LoadContent(ContentManager content)
    {
        // the map file sits next to the game
        using var stream = TitleContainer.OpenStream(Path.Join(content.RootDirectory, _filename));
        using var reader = new StreamReader(stream);
        string[] lines = reader.ReadToEnd().Split('\n');

        string tilesetName = lines[0].Trim();
        LoadTileset(content, tilesetName, lines[1]);
        ReadMap(lines);
        if (_crumblingLedges.Count > 0) LoadCrumblingTiles(content, tilesetName);
        ReadTerrain(content, lines);
    }

    /// <summary>
    /// Loads the tileset and cuts it into tiles
    /// </summary>
    /// <param name="content">The ContentManager</param>
    /// <param name="tilesetName">The tileset's name in Content</param>
    /// <param name="sizeLine">The map file's line with the tile size, like "80,80"</param>
    private void LoadTileset(ContentManager content, string tilesetName, string sizeLine)
    {
        _tilesetTexture = content.Load<Texture2D>(tilesetName);

        string[] size = sizeLine.Split(',');
        _tileWidth = int.Parse(size[0]);
        _tileHeight = int.Parse(size[1]);

        int columns = _tilesetTexture.Width / _tileWidth;
        int rows = _tilesetTexture.Height / _tileHeight;
        _tiles = new Rectangle[columns * rows];
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
                _tiles[y * columns + x] = new Rectangle(x * _tileWidth, y * _tileHeight, _tileWidth, _tileHeight);
    }

    /// <summary>
    /// Reads the map size and every row of the map, picking out the villager spots, the crater
    /// and the crumbling ledges
    /// </summary>
    /// <param name="lines">The map file's lines</param>
    private void ReadMap(string[] lines)
    {
        string[] size = lines[2].Split(',');
        _mapWidth = int.Parse(size[0]);
        _mapHeight = int.Parse(size[1]);

        _map = new int[_mapWidth * _mapHeight];
        _villagerSpots.Clear();
        _crumblingLedges.Clear();
        CraterSpot = null;

        for (int y = 0; y < _mapHeight; y++)
        {
            string[] row = lines[3 + y].Split(',');
            int crumblingStart = -1;

            // one step past the end, so a crumbling ledge at the edge still ends
            for (int x = 0; x <= _mapWidth; x++)
            {
                int tile = x < _mapWidth ? int.Parse(row[x]) : 0;

                if (tile == CRUMBLING && crumblingStart < 0) crumblingStart = x;
                if (tile != CRUMBLING && crumblingStart >= 0)
                {
                    AddCrumblingLedge(crumblingStart, x, y);
                    crumblingStart = -1;
                }
                if (x == _mapWidth) break;

                if (tile == VILLAGER_SPOT) _villagerSpots.Add(SpotOnTileBelow(x, y));
                else if (tile == CRATER_SPOT) CraterSpot = SpotOnTileBelow(x, y);

                // the marks aren't tiles
                _map[y * _mapWidth + x] = tile < VILLAGER_SPOT ? tile : 0;
            }
        }
    }

    /// <summary>
    /// Adds a crumbling ledge over a run of crumbling tiles
    /// </summary>
    /// <param name="firstColumn">The run's first column</param>
    /// <param name="endColumn">The column just past the run</param>
    /// <param name="row">The run's row</param>
    private void AddCrumblingLedge(int firstColumn, int endColumn, int row)
    {
        _crumblingLedges.Add(new CrumblingLedge(firstColumn * TileWidth, row * TileHeight,
                                                endColumn - firstColumn, TileWidth));
    }

    /// <summary>
    /// Loads the cracked ledge tiles, which are the tileset's name with "_crumbling" on the end:
    /// a left end, a middle and a right end
    /// </summary>
    /// <param name="content">The ContentManager</param>
    /// <param name="tilesetName">The tileset's name in Content</param>
    private void LoadCrumblingTiles(ContentManager content, string tilesetName)
    {
        _crumblingTexture = content.Load<Texture2D>(tilesetName + "_crumbling");
        _crumblingTiles = Enumerable.Range(0, 3)
            .Select(i => new Rectangle(i * _tileWidth, 0, _tileWidth, _tileHeight))
            .ToArray();
    }

    /// <summary>
    /// Reads the solid rock, if the map has a "terrain" line naming its painting, with its shape
    /// on the line after
    /// </summary>
    /// <param name="content">The ContentManager</param>
    /// <param name="lines">The map file's lines</param>
    private void ReadTerrain(ContentManager content, string[] lines)
    {
        Terrain = null;

        int terrainLine = 3 + _mapHeight;
        if (lines.Length <= terrainLine + 1 || !lines[terrainLine].StartsWith("terrain")) return;

        string textureName = lines[terrainLine].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[1];
        Terrain = new Terrain(Terrain.ParsePoints(lines[terrainLine + 1].Trim()), textureName);
        Terrain.LoadContent(content);
    }

    /// <summary>
    /// The middle of the top of the tile below a map cell, where something marked in that cell
    /// stands
    /// </summary>
    /// <param name="column">The marked cell's column</param>
    /// <param name="row">The marked cell's row</param>
    /// <returns>The spot, in world coordinates</returns>
    private Vector2 SpotOnTileBelow(int column, int row)
    {
        return new Vector2(column * TileWidth + TileWidth / 2, (row + 1) * TileHeight);
    }

    /// <summary>
    /// Whether a tile is solid
    /// </summary>
    /// <param name="column">The column</param>
    /// <param name="row">The row</param>
    /// <returns>Whether it is solid</returns>
    public bool IsSolid(int column, int row)
    {
        if (column < 0 || column >= _mapWidth || row < 0 || row >= _mapHeight) return false;
        return _map[row * _mapWidth + column] != 0;
    }

    /// <summary>
    /// Checks whether something falling landed on a tile or on the rock this frame
    /// </summary>
    /// <param name="left">Its left edge</param>
    /// <param name="right">Its right edge</param>
    /// <param name="oldBottom">Its bottom edge last frame</param>
    /// <param name="newBottom">Its bottom edge now</param>
    /// <param name="top">Where it stopped</param>
    /// <returns>Whether it landed</returns>
    public bool TryLand(float left, float right, float oldBottom, float newBottom, out float top)
    {
        // whichever it reached first
        bool landed = TryLandOnTile(left, right, oldBottom, newBottom, out top);
        foreach (var ledge in _crumblingLedges)
        {
            if (!ledge.TryLand(left, right, oldBottom, newBottom, out float ledgeTop)) continue;
            if (landed && ledgeTop >= top) continue;

            top = ledgeTop;
            landed = true;
        }

        if (Terrain == null || !Terrain.TryLand((left + right) / 2, oldBottom, newBottom, out float rockTop)) return landed;

        top = landed ? Math.Min(top, rockTop) : rockTop;
        return true;
    }

    /// <summary>
    /// Keeps something walking on the rock as it goes up or down a slope
    /// </summary>
    /// <param name="x">The middle of its feet</param>
    /// <param name="feet">How high its feet are</param>
    /// <param name="top">The top of the rock under it</param>
    /// <returns>Whether it is still on the rock</returns>
    public bool TryFollowGround(float x, float feet, out float top)
    {
        top = 0;
        return Terrain != null && Terrain.TryFollow(x, feet, out top);
    }

    /// <summary>
    /// Whether rock ahead is too high to walk into
    /// </summary>
    /// <param name="x">Where the leading edge is</param>
    /// <param name="feet">How high the feet are</param>
    /// <returns>Whether it is a wall</returns>
    public bool IsWall(float x, float feet)
    {
        return Terrain != null && Terrain.IsWall(x, feet);
    }

    /// <summary>
    /// Finds the ground to stand on at a point: the rock, or the road on levels without rock
    /// </summary>
    /// <param name="x">The world X</param>
    /// <returns>The world Y of the ground</returns>
    public float GroundAt(float x)
    {
        return Terrain?.HeightAt(x) ?? AshvaleGame.GROUND_Y;
    }

    /// <summary>
    /// Whether something standing at a height is on a ledge it can drop through, rather than the
    /// road or the rock
    /// </summary>
    /// <param name="left">Its left edge</param>
    /// <param name="right">Its right edge</param>
    /// <param name="feet">How high its feet are</param>
    /// <returns>Whether it is on a ledge</returns>
    public bool IsOnLedge(float left, float right, float feet)
    {
        if (_crumblingLedges.Any(ledge => ledge.IsUnder(left, right, feet))) return true;

        int row = (int)MathF.Round(feet / TileHeight);
        int firstColumn = Math.Clamp((int)MathF.Floor(left / TileWidth), 0, _mapWidth - 1);
        int lastColumn = Math.Clamp((int)MathF.Floor(right / TileWidth), 0, _mapWidth - 1);
        if (row < 0 || row >= _mapHeight || MathF.Abs(feet - row * TileHeight) > LANDING_TOLERANCE) return false;

        for (int column = firstColumn; column <= lastColumn; column++)
            if (IsLedge(_map[row * _mapWidth + column])) return true;
        return false;
    }

    /// <summary>
    /// Whether a tile is part of a ledge
    /// </summary>
    /// <param name="tile">The tile's number</param>
    /// <returns>Whether it is a ledge</returns>
    private static bool IsLedge(int tile)
    {
        return tile >= LEDGE_LEFT && tile <= LEDGE_RIGHT;
    }

    /// <summary>
    /// Checks whether something falling landed on a tile this frame
    /// </summary>
    /// <param name="left">Its left edge</param>
    /// <param name="right">Its right edge</param>
    /// <param name="oldBottom">Its bottom edge last frame</param>
    /// <param name="newBottom">Its bottom edge now</param>
    /// <param name="top">The top of the tile it landed on</param>
    /// <returns>Whether it landed</returns>
    private bool TryLandOnTile(float left, float right, float oldBottom, float newBottom, out float top)
    {
        top = 0;

        if (newBottom < oldBottom) return false;

        // rows it passed this frame
        int firstRow = (int)MathF.Ceiling((oldBottom - LANDING_TOLERANCE) / TileHeight);
        int lastRow = (int)MathF.Floor(newBottom / TileHeight);

        // columns it covers, kept inside the map
        int firstColumn = Math.Clamp((int)MathF.Floor(left / TileWidth), 0, _mapWidth - 1);
        int lastColumn = Math.Clamp((int)MathF.Floor(right / TileWidth), 0, _mapWidth - 1);

        // highest tile first
        for (int row = Math.Max(firstRow, 0); row <= lastRow && row < _mapHeight; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                if (IsSolid(column, row))
                {
                    top = row * TileHeight;
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Finds every spot on top of a solid tile
    /// </summary>
    /// <returns>Each spot, in world coordinates</returns>
    private List<Vector2> FindStandingSpots()
    {
        var spots = new List<Vector2>();
        for (int y = 0; y < _mapHeight; y++)
        {
            for (int x = 0; x < _mapWidth; x++)
            {
                if (IsSolid(x, y) && !IsSolid(x, y - 1))
                    spots.Add(new Vector2(x * TileWidth + TileWidth / 2, y * TileHeight));
            }
        }
        return spots;
    }

    /// <summary>
    /// The tile at a point in the world
    /// </summary>
    /// <param name="point">The point</param>
    /// <returns>The tile's number</returns>
    private int TileAt(Vector2 point)
    {
        return _map[(int)(point.Y / TileHeight) * _mapWidth + (int)(point.X / TileWidth)];
    }

    /// <summary>
    /// Finds every spot on a ledge, or on the road if there are no ledges
    /// </summary>
    /// <returns>Each spot, in world coordinates</returns>
    public List<Vector2> FindLedgeSpots()
    {
        var spots = FindStandingSpots();
        var ledges = spots.FindAll(spot => IsLedge(TileAt(spot)));
        return ledges.Count > 0 ? ledges : spots;
    }

    /// <summary>
    /// Counts down every crumbling ledge, starting the one under the knight's feet cracking
    /// </summary>
    /// <param name="seconds">Seconds since the last update</param>
    /// <param name="knight">The knight's bounding box</param>
    /// <param name="knightOnGround">Whether he is standing on something</param>
    /// <returns>The ledges that started cracking and the ledges that fell, this frame</returns>
    public (List<CrumblingLedge> Cracked, List<CrumblingLedge> Fell) UpdateCrumblingLedges(
        double seconds, BoundingRectangle knight, bool knightOnGround)
    {
        var cracked = new List<CrumblingLedge>();
        var fell = new List<CrumblingLedge>();
        foreach (var ledge in _crumblingLedges)
        {
            bool underKnight = knightOnGround && ledge.IsUnder(knight.Left, knight.Right, knight.Bottom);
            if (underKnight && ledge.Trigger()) cracked.Add(ledge);
            if (ledge.Update(seconds)) fell.Add(ledge);
        }
        return (cracked, fell);
    }

    /// <summary>
    /// Makes every crumbling ledge whole again
    /// </summary>
    public void ResetCrumblingLedges()
    {
        foreach (var ledge in _crumblingLedges) ledge.Reset();
    }

    /// <summary>
    /// Draws the map
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        Terrain?.Draw(spriteBatch);

        for (int y = 0; y < _mapHeight; y++)
        {
            for (int x = 0; x < _mapWidth; x++)
            {
                int index = _map[y * _mapWidth + x] - 1;
                if (index == -1) continue;
                spriteBatch.Draw(
                    _tilesetTexture,
                    new Vector2(
                        x * TileWidth,
                        y * TileHeight
                    ),
                    _tiles[index],
                    Color.White,
                    0f,
                    Vector2.Zero,
                    SCALE,
                    SpriteEffects.None,
                    0f
                );
            }
        }

        foreach (var ledge in _crumblingLedges) ledge.Draw(spriteBatch, _crumblingTexture, _crumblingTiles, SCALE);
    }
}

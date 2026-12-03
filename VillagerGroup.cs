using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Ashvale.Collisions;

namespace Ashvale;

/// <summary>
/// The villagers of one level: who is waiting, who the knight is carrying, and who is safe
/// </summary>
public class VillagerGroup
{
    /// <summary>
    /// How far apart the villagers on the knight's back are stacked
    /// </summary>
    private const float CARRY_STEP = 24;

    private readonly List<VillagerSprite> _villagers = new();

    /// <summary>
    /// The carried villagers, bottom of the stack first
    /// </summary>
    private readonly List<VillagerSprite> _carried = new();

    private readonly int _maxCarried;

    private Texture2D _texture;

    /// <summary>
    /// How many villagers the level has
    /// </summary>
    public int Count => _villagers.Count;

    /// <summary>
    /// How many villagers are through the castle gate
    /// </summary>
    public int SafeCount => _villagers.Count(villager => villager.State == VillagerState.Safe);

    /// <summary>
    /// How many villagers the knight is carrying
    /// </summary>
    public int CarriedCount => _carried.Count;

    /// <summary>
    /// Whether the knight can't carry any more
    /// </summary>
    public bool HandsFull => _carried.Count >= _maxCarried;

    /// <summary>
    /// Whether every villager is safe
    /// </summary>
    public bool AllSafe => _villagers.Count > 0 && SafeCount == _villagers.Count;

    /// <summary>
    /// The villagers still waiting to be picked up
    /// </summary>
    public IEnumerable<VillagerSprite> Waiting => _villagers.Where(villager => villager.State == VillagerState.Waiting);

    /// <summary>
    /// Which villagers are safe, by their order in the map file, for the save file
    /// </summary>
    public IEnumerable<int> SafeIndices =>
        Enumerable.Range(0, _villagers.Count).Where(i => _villagers[i].State == VillagerState.Safe);

    /// <summary>
    /// Constructs an empty group
    /// </summary>
    /// <param name="maxCarried">The most villagers the knight can carry at once</param>
    public VillagerGroup(int maxCarried)
    {
        if (maxCarried < 1) throw new ArgumentOutOfRangeException(nameof(maxCarried));

        _maxCarried = maxCarried;
    }

    /// <summary>
    /// Loads the villager sprite sheet
    /// </summary>
    /// <param name="content">The ContentManager to load with</param>
    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("villager");
    }

    /// <summary>
    /// Puts a waiting villager on each spot, replacing any from before
    /// </summary>
    /// <param name="spots">Where each villager's feet go</param>
    public void Place(IEnumerable<Vector2> spots)
    {
        if (spots == null) throw new ArgumentNullException(nameof(spots));

        _villagers.Clear();
        _carried.Clear();
        foreach (Vector2 spot in spots) _villagers.Add(new VillagerSprite(spot, _texture));
    }

    /// <summary>
    /// Marks villagers as already safe, from a save file. Numbers out of range are skipped
    /// </summary>
    /// <param name="indices">Which villagers, by their order in the map file</param>
    public void MarkSafe(IEnumerable<int> indices)
    {
        if (indices == null) return;

        foreach (int i in indices)
            if (i >= 0 && i < _villagers.Count && _villagers[i].State == VillagerState.Waiting) _villagers[i].MakeSafe();
    }

    /// <summary>
    /// Finds a waiting villager the knight is touching
    /// </summary>
    /// <param name="knight">The knight's bounding box</param>
    /// <returns>The villager, or null if none are in reach</returns>
    public VillagerSprite FindInReach(BoundingRectangle knight)
    {
        return Waiting.FirstOrDefault(villager => knight.CollidesWith(villager.Bounds));
    }

    /// <summary>
    /// Puts a waiting villager on the knight's back, if he has room
    /// </summary>
    /// <param name="villager">The villager to pick up</param>
    /// <returns>Whether they were picked up</returns>
    public bool PickUp(VillagerSprite villager)
    {
        if (villager == null || villager.State != VillagerState.Waiting || HandsFull) return false;

        villager.PickUp();
        _carried.Add(villager);
        return true;
    }

    /// <summary>
    /// Lets everyone the knight is carrying through the castle gate
    /// </summary>
    /// <returns>How many were let through</returns>
    public int DeliverCarried()
    {
        int delivered = _carried.Count;
        foreach (VillagerSprite villager in _carried) villager.MakeSafe();
        _carried.Clear();
        return delivered;
    }

    /// <summary>
    /// Sends everyone the knight is carrying back to where they were found
    /// </summary>
    /// <returns>The villagers sent back</returns>
    public List<VillagerSprite> SendCarriedHome()
    {
        var sent = new List<VillagerSprite>(_carried);
        foreach (VillagerSprite villager in sent) villager.SendHome();
        _carried.Clear();
        return sent;
    }

    /// <summary>
    /// Checks whether a rock hits anyone the knight is carrying
    /// </summary>
    /// <param name="rock">The rock's bounding circle</param>
    /// <returns>True if it hits a carried villager</returns>
    public bool CarriedHitBy(BoundingCircle rock)
    {
        return _carried.Any(villager => villager.Bounds.CollidesWith(rock));
    }

    /// <summary>
    /// Finds the waiting villager nearest to a point, left or right
    /// </summary>
    /// <param name="x">The world X to measure from</param>
    /// <returns>The villager, or null if nobody is waiting</returns>
    public VillagerSprite NearestWaiting(float x)
    {
        return Waiting.OrderBy(villager => Math.Abs(villager.Position.X - x)).FirstOrDefault();
    }

    /// <summary>
    /// Animates the villagers and stacks the carried ones on the knight's back
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="carryPoint">Where the bottom carried villager's feet go</param>
    public void Update(GameTime gameTime, Vector2 carryPoint)
    {
        foreach (VillagerSprite villager in _villagers) villager.Update(gameTime);

        for (int i = 0; i < _carried.Count; i++)
            _carried[i].CarryTo(carryPoint - new Vector2(0, i * CARRY_STEP));
    }

    /// <summary>
    /// Draws the waiting villagers, then the carried ones from the bottom of the stack up
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        foreach (VillagerSprite villager in Waiting) villager.Draw(gameTime, spriteBatch);
        foreach (VillagerSprite villager in _carried) villager.Draw(gameTime, spriteBatch);
    }
}

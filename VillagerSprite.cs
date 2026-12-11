using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ashvale.Collisions;

namespace Ashvale;

/// <summary>
/// Where a villager is in being rescued
/// </summary>
public enum VillagerState
{
    /// <summary>
    /// Stranded, waiting to be picked up
    /// </summary>
    Waiting,

    /// <summary>
    /// On the knight's back
    /// </summary>
    Carried,

    /// <summary>
    /// Through the castle gate
    /// </summary>
    Safe
}

/// <summary>
/// A villager stranded on the road or a ledge, waiting to be carried to the castle
/// </summary>
public class VillagerSprite
{
    /// <summary>
    /// The size of one frame in the sprite sheet
    /// </summary>
    private const int FRAME_WIDTH = 83;
    private const int FRAME_HEIGHT = 133;

    /// <summary>
    /// How many frames the waving animation has
    /// </summary>
    private const int FRAME_COUNT = 2;

    /// <summary>
    /// The frame with both arms up, used while being carried
    /// </summary>
    private const int CARRIED_FRAME = 1;

    /// <summary>
    /// How long each animation frame lasts, in seconds
    /// </summary>
    private const double ANIMATION_SPEED = 0.4;

    /// <summary>
    /// How much the artwork is scaled while waiting, and while carried on the knight's back.
    /// The art is twice the size it's drawn at so it stays sharp when the camera zooms in
    /// </summary>
    private const float SCALE = 0.5f;
    private const float CARRIED_SCALE = 0.4f;

    /// <summary>
    /// The collision box, in pixels of the artwork
    /// </summary>
    private const float BOUNDS_WIDTH = 40;
    private const float BOUNDS_HEIGHT = 116;

    private readonly Texture2D _texture;

    /// <summary>
    /// Time on the current frame of the waving, and which frame it is
    /// </summary>
    private double _animationTimer;
    private int _animationFrame;

    /// <summary>
    /// Where the villager's feet are
    /// </summary>
    public Vector2 Position { get; private set; }

    /// <summary>
    /// Where the villager waits, and runs back to if the knight is hit
    /// </summary>
    public Vector2 Home { get; }

    /// <summary>
    /// Whether the villager is waiting, carried or safe
    /// </summary>
    public VillagerState State { get; private set; } = VillagerState.Waiting;

    /// <summary>
    /// The middle of the villager
    /// </summary>
    public Vector2 Center => Position - new Vector2(0, FRAME_HEIGHT * DrawScale / 2);

    /// <summary>
    /// The bounding volume of the villager, smaller while carried
    /// </summary>
    public BoundingRectangle Bounds => new BoundingRectangle(
        Position.X - BOUNDS_WIDTH * DrawScale / 2,
        Position.Y - BOUNDS_HEIGHT * DrawScale,
        BOUNDS_WIDTH * DrawScale,
        BOUNDS_HEIGHT * DrawScale);

    /// <summary>
    /// How much the artwork is scaled up right now
    /// </summary>
    private float DrawScale => State == VillagerState.Carried ? CARRIED_SCALE : SCALE;

    /// <summary>
    /// Constructs a villager waiting at their home spot
    /// </summary>
    /// <param name="home">Where their feet go</param>
    /// <param name="texture">The villager sprite sheet</param>
    /// <param name="animationOffset">How far into the waving they start, so a group doesn't wave in step</param>
    public VillagerSprite(Vector2 home, Texture2D texture, double animationOffset = 0)
    {
        Home = home;
        Position = home;
        _texture = texture;
        _animationFrame = (int)(animationOffset / ANIMATION_SPEED) % FRAME_COUNT;
        _animationTimer = animationOffset % ANIMATION_SPEED;
    }

    /// <summary>
    /// Lifts the villager onto the knight's back
    /// </summary>
    public void PickUp()
    {
        State = VillagerState.Carried;
    }

    /// <summary>
    /// Moves a carried villager along with the knight
    /// </summary>
    /// <param name="feet">Where their feet go</param>
    public void CarryTo(Vector2 feet)
    {
        Position = feet;
    }

    /// <summary>
    /// Sends the villager back to wait at their home spot
    /// </summary>
    public void SendHome()
    {
        State = VillagerState.Waiting;
        Position = Home;
    }

    /// <summary>
    /// Lets the villager through the castle gate
    /// </summary>
    public void MakeSafe()
    {
        State = VillagerState.Safe;
    }

    /// <summary>
    /// Animates the villager
    /// </summary>
    /// <param name="gameTime">The game time</param>
    public void Update(GameTime gameTime)
    {
        _animationTimer += gameTime.ElapsedGameTime.TotalSeconds;

        if (_animationTimer > ANIMATION_SPEED)
        {
            _animationFrame = (_animationFrame + 1) % FRAME_COUNT;
            _animationTimer -= ANIMATION_SPEED;
        }
    }

    /// <summary>
    /// Draws the villager, waving while they wait and cheering while carried
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (State == VillagerState.Safe) return;

        int frame = State == VillagerState.Carried ? CARRIED_FRAME : _animationFrame;
        var source = new Rectangle(frame * FRAME_WIDTH, 0, FRAME_WIDTH, FRAME_HEIGHT);

        spriteBatch.Draw(_texture, Position, source, Color.White, 0f,
                         new Vector2(FRAME_WIDTH / 2f, FRAME_HEIGHT), DrawScale, SpriteEffects.None, 0f);
    }
}

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Ashvale.Collisions;

namespace Ashvale;

/// <summary>
/// The player's knight, drawn from six body parts around one position
/// </summary>
public class KnightSprite
{
    /// <summary>
    /// The knight's size on the title screen
    /// </summary>
    private const float TITLE_SCALE = 0.75f;

    /// <summary>
    /// How fast the knight bobs on the title screen
    /// </summary>
    private const float BOB_SPEED = 20;

    /// <summary>
    /// Seconds between changes of bobbing direction
    /// </summary>
    private const double BOB_INTERVAL = 1.2;

    /// <summary>
    /// How fast gravity pulls the knight down
    /// </summary>
    private const float GRAVITY = 2000;

    /// <summary>
    /// How fast the knight runs and jumps carrying 0 to 3 villagers. Empty-handed his feet rise
    /// 250 pixels. A low ledge is 200 above the road and a high ledge 120 above a low one, so with
    /// 1 villager he can still reach a low ledge, with 2 only a high one, and with 3 neither
    /// </summary>
    private static readonly float[] RUN_SPEEDS = { 300, 255, 210, 165 };
    private static readonly float[] JUMP_SPEEDS = { 1000, 920, 800, 680 };

    /// <summary>
    /// How much of his speed he keeps with the shield raised
    /// </summary>
    private const float RAISED_SHIELD_SPEED = 0.5f;

    /// <summary>
    /// Where the middle of the raised shield goes, before scaling, and how far it turns.
    /// It angles up just over the helmet, held by an arm hidden behind his head
    /// </summary>
    private static readonly Vector2 RAISED_SHIELD_CENTER = new Vector2(18, -150);
    private static readonly float RAISED_SHIELD_ANGLE = MathHelper.ToRadians(-60);

    /// <summary>
    /// Where the middle of the shoulder pad goes while the shield is raised, before scaling, and
    /// how far it tilts. It stays on his shoulder, tipped up a little by the lifted arm
    /// </summary>
    private static readonly Vector2 RAISED_PAD_CENTER = new Vector2(55, -10);
    private static readonly float RAISED_PAD_ANGLE = MathHelper.ToRadians(-20);

    /// <summary>
    /// How far above the raised shield's middle it still catches rocks, before scaling
    /// </summary>
    private const float RAISED_SHIELD_REACH = 60;

    /// <summary>
    /// Where the first villager he carries stands on his back, before scaling
    /// </summary>
    private static readonly Vector2 CARRY_OFFSET = new Vector2(100, -20);

    /// <summary>
    /// How long he flashes after a hit, when rocks pass through him
    /// </summary>
    private const double INVULNERABLE_TIME = 1.5;

    /// <summary>
    /// How fast he flashes, in seconds per flash
    /// </summary>
    private const double FLASH_INTERVAL = 0.1;

    /// <summary>
    /// How far below Position his feet are, before scaling
    /// </summary>
    private const float FOOT_OFFSET = 55 + 200;

    /// <summary>
    /// The collision box, before scaling, measured from Position
    /// </summary>
    private const float BOUNDS_X = -52;
    private const float BOUNDS_Y = -118;
    private const float BOUNDS_WIDTH = 161;
    private const float BOUNDS_HEIGHT = 373;

    /// <summary>
    /// Where the shield arm is drawn from Position, before scaling
    /// </summary>
    private static readonly Vector2 SHIELD_ARM_OFFSET = new Vector2(18, -40);

    /// <summary>
    /// The glow color of the shield
    /// </summary>
    private static readonly Color GLOW_COLOR = new Color(60, 170, 255);

    /// <summary>
    /// The size and brightness of each layer of the glow's halo
    /// </summary>
    private static readonly float[] HALO_SIZES = { 1.1f, 1.22f, 1.36f, 1.5f };
    private static readonly float[] HALO_BRIGHTNESS = { 1f, 0.75f, 0.5f, 0.25f };

    /// <summary>
    /// How fast the glow pulses
    /// </summary>
    private const float PULSE_SPEED = 5;

    private Texture2D body;
    private Texture2D head;
    private Texture2D leftArm;
    private Texture2D rightArm;

    /// <summary>
    /// The shield arm in two pieces, for when the shield is raised
    /// </summary>
    private Texture2D shoulderPad;
    private Texture2D raisedShield;
    private Texture2D leftLeg;
    private Texture2D rightLeg;

    /// <summary>
    /// A white copy of the shield, used for the glow
    /// </summary>
    private Texture2D shieldOutline;

    private double bobTimer;

    private bool movingDown = false;

    /// <summary>
    /// The knight's velocity
    /// </summary>
    private Vector2 velocity;

    /// <summary>
    /// Whether the knight is on the ground
    /// </summary>
    private bool onGround;

    /// <summary>
    /// How many villagers he is carrying
    /// </summary>
    private int _carrying;

    /// <summary>
    /// Time left flashing after a hit
    /// </summary>
    private double _invulnerableTimer;

    /// <summary>
    /// True on the frame the knight lands
    /// </summary>
    public bool JustLanded { get; private set; }

    /// <summary>
    /// The point the knight is drawn around
    /// </summary>
    public Vector2 Position;

    /// <summary>
    /// The knight's size
    /// </summary>
    public float Scale { get; set; } = TITLE_SCALE;

    /// <summary>
    /// Which way the knight faces
    /// </summary>
    public bool FacingRight { get; set; }

    /// <summary>
    /// Whether the knight is bobbing on the title screen
    /// </summary>
    public bool Bobbing { get; set; } = true;

    /// <summary>
    /// The shield's energy bar, and whether it is raised
    /// </summary>
    public ShieldEnergy Shield { get; } = new ShieldEnergy();

    /// <summary>
    /// The most villagers he can carry
    /// </summary>
    public static int MaxCarried => RUN_SPEEDS.Length - 1;

    /// <summary>
    /// How many villagers he is carrying, which slows his run and lowers his jump
    /// </summary>
    public int Carrying
    {
        get => _carrying;
        set => _carrying = Math.Clamp(value, 0, MaxCarried);
    }

    /// <summary>
    /// How fast he runs right now, in pixels per second
    /// </summary>
    public float RunSpeed => RUN_SPEEDS[_carrying] * (Shield.Raised ? RAISED_SHIELD_SPEED : 1);

    /// <summary>
    /// Where the first villager he carries stands, on his back
    /// </summary>
    public Vector2 CarryPoint => Position + Mirror(CARRY_OFFSET) * Scale;

    /// <summary>
    /// Whether he is flashing after a hit, when rocks pass through him
    /// </summary>
    public bool Invulnerable => _invulnerableTimer > 0;

    /// <summary>
    /// The middle of the knight's shield, or of his shield arm while it's lowered
    /// </summary>
    public Vector2 ShieldCenter => Shield.Raised
        ? Position + Mirror(RAISED_SHIELD_CENTER) * Scale
        : Position + (PartOffset(rightArm, SHIELD_ARM_OFFSET) + new Vector2(rightArm.Width, rightArm.Height) / 2) * Scale;

    /// <summary>
    /// The area over his head the raised shield catches rocks in
    /// </summary>
    public BoundingRectangle RaisedShieldBounds
    {
        get
        {
            BoundingRectangle body = Bounds;
            float top = ShieldCenter.Y - RAISED_SHIELD_REACH * Scale;
            return new BoundingRectangle(body.X, top, body.Width, body.Top - top);
        }
    }

    /// <summary>
    /// The knight's color, faded every other flash after a hit
    /// </summary>
    private Color Tint => Invulnerable && (int)(_invulnerableTimer / FLASH_INTERVAL) % 2 == 0
        ? Color.White * 0.35f
        : Color.White;

    /// <summary>
    /// The knight's collision box
    /// </summary>
    public BoundingRectangle Bounds => new BoundingRectangle(
        Position + new Vector2(BoxOffsetX, BOUNDS_Y * Scale),
        BOUNDS_WIDTH * Scale,
        BOUNDS_HEIGHT * Scale);

    /// <summary>
    /// The X offset of the collision box from Position
    /// </summary>
    private float BoxOffsetX => (FacingRight ? -(BOUNDS_X + BOUNDS_WIDTH) : BOUNDS_X) * Scale;

    /// <summary>
    /// Flips the artwork when the knight faces right
    /// </summary>
    private SpriteEffects Flip => FacingRight ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

    /// <summary>
    /// Where Position sits when the knight stands on the road
    /// </summary>
    private float GroundLine => AshvaleGame.GROUND_Y - FOOT_OFFSET * Scale;

    /// <summary>
    /// Where the knight's feet are
    /// </summary>
    private float Feet => Position.Y + FOOT_OFFSET * Scale;

    /// <summary>
    /// Loads the body parts and makes the glow texture
    /// </summary>
    /// <param name="content">The ContentManager</param>
    public void LoadContent(ContentManager content)
    {
        body = content.Load<Texture2D>("knight_body");
        head = content.Load<Texture2D>("knight_head");
        leftArm = content.Load<Texture2D>("knight_leftarm");
        rightArm = content.Load<Texture2D>("knight_rightarm");
        shoulderPad = content.Load<Texture2D>("knight_shoulder");
        raisedShield = content.Load<Texture2D>("knight_shield");
        leftLeg = content.Load<Texture2D>("knight_leftleg");
        rightLeg = content.Load<Texture2D>("knight_rightleg");

        // white copy of the shield
        var pixels = new Color[raisedShield.Width * raisedShield.Height];
        raisedShield.GetData(pixels);
        for (int i = 0; i < pixels.Length; i++)
        {
            byte alpha = pixels[i].A;
            pixels[i] = new Color(alpha, alpha, alpha, alpha);
        }
        shieldOutline = new Texture2D(raisedShield.GraphicsDevice, raisedShield.Width, raisedShield.Height);
        shieldOutline.SetData(pixels);
    }

    /// <summary>
    /// Puts the knight back on the title screen
    /// </summary>
    /// <param name="position">Where to put him</param>
    public void ReturnToTitle(Vector2 position)
    {
        Position = position;
        Scale = TITLE_SCALE;
        FacingRight = true;
        Bobbing = true;
        bobTimer = 0;
        movingDown = false;
        velocity = Vector2.Zero;
        ClearStatus();
    }

    /// <summary>
    /// Empties his hands, fills and lowers the shield, and stops any flashing
    /// </summary>
    public void ClearStatus()
    {
        Carrying = 0;
        Shield.Reset();
        _invulnerableTimer = 0;
    }

    /// <summary>
    /// Starts the flashing after a hit, when rocks pass through him
    /// </summary>
    public void StartInvulnerability()
    {
        _invulnerableTimer = INVULNERABLE_TIME;
    }

    /// <summary>
    /// Stands the knight on the road
    /// </summary>
    /// <param name="x">Where on the road</param>
    public void PlaceOnGround(float x)
    {
        Position = new Vector2(x, GroundLine);
        velocity = Vector2.Zero;
        onGround = true;
    }

    /// <summary>
    /// Jumps, if the knight is on the ground and his shield is down
    /// </summary>
    /// <returns>Whether he jumped</returns>
    public bool Jump()
    {
        if (!onGround || Shield.Raised) return false;

        velocity.Y = -JUMP_SPEEDS[_carrying];
        onGround = false;
        return true;
    }

    /// <summary>
    /// Drops the knight through the ledge he is on
    /// </summary>
    /// <returns>Whether he dropped</returns>
    public bool DropThrough()
    {
        if (!onGround || Feet >= AshvaleGame.GROUND_Y) return false;

        // step just below the ledge top
        Position.Y += Tilemap.LANDING_TOLERANCE + 1;
        velocity.Y = 0;
        onGround = false;
        return true;
    }

    /// <summary>
    /// Bobs the knight on the title screen, or moves him in play
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="tilemap">The level</param>
    public void Update(GameTime gameTime, Tilemap tilemap)
    {
        float t = (float)gameTime.ElapsedGameTime.TotalSeconds;
        JustLanded = false;

        if (_invulnerableTimer > 0) _invulnerableTimer -= gameTime.ElapsedGameTime.TotalSeconds;

        if (Bobbing)
        {
            bobTimer += gameTime.ElapsedGameTime.TotalSeconds;

            if (bobTimer > BOB_INTERVAL)
            {
                movingDown = !movingDown;
                bobTimer -= BOB_INTERVAL;
            }

            if (movingDown)
                Position += new Vector2(0, 1) * BOB_SPEED * t;
            else
                Position += new Vector2(0, -1) * BOB_SPEED * t;

            return;
        }

        float oldFeet = Feet;

        // gravity
        velocity.Y += GRAVITY * t;
        Position += velocity * t;

        // land on a tile
        bool wasOnGround = onGround;
        onGround = false;
        if (tilemap.TryLand(Bounds.Left, Bounds.Right, oldFeet, Feet, out float top))
        {
            Position.Y = top - FOOT_OFFSET * Scale;
            velocity.Y = 0;
            onGround = true;
            if (!wasOnGround) JustLanded = true;
        }

        // keep him in the world
        Position.X = MathHelper.Clamp(Position.X,
                                      -BoxOffsetX,
                                      AshvaleGame.WORLD_WIDTH - BoxOffsetX - BOUNDS_WIDTH * Scale);
    }

    /// <summary>
    /// Draws the assembled knight
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="spriteBatch">The SpriteBatch</param>
    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        // offsets to each part's top-left corner
        DrawPart(spriteBatch, leftArm, new Vector2(-215, -140));
        DrawPart(spriteBatch, leftLeg, new Vector2(-58, 60));
        DrawPart(spriteBatch, rightLeg, new Vector2(4, 55));
        DrawPart(spriteBatch, body, new Vector2(-52, -46));
        DrawPart(spriteBatch, head, new Vector2(-40, -118));

        if (Shield.Raised)
        {
            DrawTurnedPart(spriteBatch, shoulderPad, RAISED_PAD_CENTER, RAISED_PAD_ANGLE, 1, Tint);
            DrawTurnedPart(spriteBatch, raisedShield, RAISED_SHIELD_CENTER, RAISED_SHIELD_ANGLE, 1, Tint);
        }
        else
        {
            DrawPart(spriteBatch, rightArm, SHIELD_ARM_OFFSET);
        }
    }

    /// <summary>
    /// Draws the glow's halo behind the raised shield, dimmer as its energy runs down
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="spriteBatch">The SpriteBatch, using additive blending</param>
    public void DrawShieldHalo(GameTime gameTime, SpriteBatch spriteBatch)
    {
        float strength = Pulse(gameTime) * (0.3f + 0.7f * Shield.Fraction);
        for (int i = 0; i < HALO_SIZES.Length; i++)
            DrawTurnedPart(spriteBatch, shieldOutline, RAISED_SHIELD_CENTER, RAISED_SHIELD_ANGLE, HALO_SIZES[i],
                           GLOW_COLOR * (HALO_BRIGHTNESS[i] * strength));
    }

    /// <summary>
    /// How strong the glow is right now
    /// </summary>
    private static float Pulse(GameTime gameTime)
    {
        return 0.8f + 0.2f * MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * PULSE_SPEED);
    }

    /// <summary>
    /// Draws a part turned around its middle, mirrored when the knight faces right
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch</param>
    /// <param name="texture">The part</param>
    /// <param name="center">Where its middle goes from Position when he faces left, before scaling</param>
    /// <param name="angle">How far it turns when he faces left</param>
    /// <param name="size">Its size compared to the artwork</param>
    /// <param name="color">Its color and brightness</param>
    private void DrawTurnedPart(SpriteBatch spriteBatch, Texture2D texture, Vector2 center, float angle, float size, Color color)
    {
        var origin = new Vector2(texture.Width, texture.Height) / 2;
        float rotation = FacingRight ? -angle : angle;
        spriteBatch.Draw(texture, Position + Mirror(center) * Scale, null, color, rotation, origin, Scale * size, Flip, 0f);
    }

    /// <summary>
    /// Draws one body part
    /// </summary>
    private void DrawPart(SpriteBatch spriteBatch, Texture2D texture, Vector2 offset)
    {
        spriteBatch.Draw(texture, Position + PartOffset(texture, offset) * Scale, null, Tint,
                         0f, new Vector2(0,0), Scale, Flip, 0f);
    }

    /// <summary>
    /// Mirrors an offset from Position when the knight faces right
    /// </summary>
    /// <param name="offset">The offset when he faces left</param>
    /// <returns>The offset now</returns>
    private Vector2 Mirror(Vector2 offset)
    {
        return FacingRight ? new Vector2(-offset.X, offset.Y) : offset;
    }

    /// <summary>
    /// Where a body part goes from Position, mirrored when the knight faces right
    /// </summary>
    /// <param name="texture">The body part</param>
    /// <param name="offset">Where it goes when he faces left</param>
    /// <returns>Where it goes now</returns>
    private Vector2 PartOffset(Texture2D texture, Vector2 offset)
    {
        if (FacingRight) offset.X = -(offset.X + texture.Width);
        return offset;
    }
}

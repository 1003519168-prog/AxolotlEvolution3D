using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;

namespace AxolotlEvolution3D
{
    public enum SpeciesType { Shrimp, Goldfish, Crab, Shark }
    public enum DecorType { Rock, Coral, Seaweed, Anemone }

    public class Creature
    {
        public SpeciesType Type;
        public Vector3 Position;
        public float Rotation;
        public float Speed;
        public float SwimPhase;
        public int RequiredStage;
        public int XpValue;
        public Vector3 Target;
    }

    public class Decoration
    {
        public DecorType Type;
        public Vector3 Position;
        public float Scale;
        public float Rotation;
        public Color PrimaryColor;
        public Color SecondaryColor;
        public float Phase;
    }

    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private BasicEffect _effect;
        private SpriteBatch _spriteBatch;
        private Texture2D _pixel;
        private Texture2D _circleTex;

        // Player (Axolotl)
        private Vector3 _axolotlPos = Vector3.Zero;
        private float _axolotlRotation = 0f;
        private float _swimTimer = 0f;
        private int _xp = 0;
        private int _stage = 1;
        private float _axolotlScale = 0.7f;
        private float _levelUpFlash = 0f;
        private Vector3 _knockback = Vector3.Zero;

        // Virtual Joystick
        private bool _joystickActive = false;
        private int _joystickTouchId = -1;
        private Vector2 _joystickOrigin = Vector2.Zero;
        private Vector2 _joystickKnob = Vector2.Zero;
        private Vector2 _moveInput = Vector2.Zero;
        private const float JoystickRadius = 90f;

        // World, Creatures & Decorations
        private const float ArenaLimit = 12f;
        private List<Creature> _creatures = new List<Creature>();
        private List<Decoration> _decorations = new List<Decoration>();
        private List<Vector3> _bubbles = new List<Vector3>();
        private Random _rng = new Random();

        // Camera
        private Matrix _view;
        private Matrix _projection;

        // 3D Geometry
        private VertexPositionColor[] _cubeVertices;
        private short[] _cubeIndices;

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            _graphics.IsFullScreen = true;
            _graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        }

        protected override void Initialize()
        {
            for (int i = 0; i < 8; i++) SpawnCreature(SpeciesType.Shrimp);
            for (int i = 0; i < 6; i++) SpawnCreature(SpeciesType.Goldfish);
            for (int i = 0; i < 4; i++) SpawnCreature(SpeciesType.Crab);
            for (int i = 0; i < 2; i++) SpawnCreature(SpeciesType.Shark);

            GenerateReefDecorations();

            for (int i = 0; i < 30; i++)
            {
                _bubbles.Add(new Vector3(
                    (float)(_rng.NextDouble() * ArenaLimit * 2 - ArenaLimit),
                    (float)(_rng.NextDouble() * 4f - 1f),
                    (float)(_rng.NextDouble() * ArenaLimit * 2 - ArenaLimit)));
            }

            base.Initialize();
        }

        private void GenerateReefDecorations()
        {
            Color[] coralPalette = new[]
            {
                new Color(255, 110, 140), // Coral Pink
                new Color(255, 150, 75),  // Reef Orange
                new Color(195, 120, 255), // Lavender
                new Color(255, 210, 100)  // Warm Gold
            };

            Color[] anemonePalette = new[]
            {
                new Color(110, 255, 220), // Glowing Aqua
                new Color(255, 130, 225), // Neon Magenta
                new Color(170, 255, 120)  // Soft Lime
            };

            // Scatter rocks & coral clusters
            for (int i = 0; i < 16; i++)
            {
                Vector3 pos = RandomDecorPoint(keepCenterClear: true);
                Color col = coralPalette[_rng.Next(coralPalette.Length)];
                _decorations.Add(new Decoration
                {
                    Type = (i % 3 == 0) ? DecorType.Rock : DecorType.Coral,
                    Position = new Vector3(pos.X, -1.0f, pos.Z),
                    Scale = 0.7f + (float)_rng.NextDouble() * 0.75f,
                    Rotation = (float)(_rng.NextDouble() * Math.PI * 2),
                    PrimaryColor = col,
                    SecondaryColor = Color.Lerp(col, Color.White, 0.35f),
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2)
                });
            }

            // Swaying kelp / seaweed around the reef
            for (int i = 0; i < 18; i++)
            {
                Vector3 pos = RandomDecorPoint(keepCenterClear: true);
                _decorations.Add(new Decoration
                {
                    Type = DecorType.Seaweed,
                    Position = new Vector3(pos.X, -1.0f, pos.Z),
                    Scale = 0.8f + (float)_rng.NextDouble() * 0.9f,
                    Rotation = (float)(_rng.NextDouble() * Math.PI * 2),
                    PrimaryColor = new Color(35, 155, 100),
                    SecondaryColor = new Color(65, 200, 125),
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2)
                });
            }

            // Glowing sea anemones
            for (int i = 0; i < 10; i++)
            {
                Vector3 pos = RandomDecorPoint(keepCenterClear: true);
                Color tipCol = anemonePalette[_rng.Next(anemonePalette.Length)];
                _decorations.Add(new Decoration
                {
                    Type = DecorType.Anemone,
                    Position = new Vector3(pos.X, -1.0f, pos.Z),
                    Scale = 0.65f + (float)_rng.NextDouble() * 0.45f,
                    Rotation = (float)(_rng.NextDouble() * Math.PI * 2),
                    PrimaryColor = new Color(60, 85, 105),
                    SecondaryColor = tipCol,
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2)
                });
            }
        }

        private Vector3 RandomDecorPoint(bool keepCenterClear)
        {
            Vector3 p;
            do
            {
                p = new Vector3(
                    (float)(_rng.NextDouble() * (ArenaLimit * 1.95f) - ArenaLimit * 0.975f),
                    -1.0f,
                    (float)(_rng.NextDouble() * (ArenaLimit * 1.95f) - ArenaLimit * 0.975f));
            } while (keepCenterClear && Math.Sqrt(p.X * p.X + p.Z * p.Z) < 3.5);
            return p;
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _effect = new BasicEffect(GraphicsDevice)
            {
                VertexColorEnabled = true,
                LightingEnabled = false
            };

            _pixel = new Texture2D(GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });

            _circleTex = CreateCircleTexture(128);

            BuildCubeGeometry();

            float aspect = (float)GraphicsDevice.Viewport.Width / GraphicsDevice.Viewport.Height;
            _projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, aspect, 0.1f, 100f);
        }

        private Texture2D CreateCircleTexture(int diameter)
        {
            Texture2D tex = new Texture2D(GraphicsDevice, diameter, diameter);
            Color[] data = new Color[diameter * diameter];
            float r = diameter / 2f;
            float rSq = r * r;

            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float dx = x - r + 0.5f;
                    float dy = y - r + 0.5f;
                    data[y * diameter + x] = (dx * dx + dy * dy <= rSq) ? Color.White : Color.Transparent;
                }
            }
            tex.SetData(data);
            return tex;
        }

        private void SpawnCreature(SpeciesType type)
        {
            Vector3 pos;
            do
            {
                pos = new Vector3(
                    (float)(_rng.NextDouble() * (ArenaLimit * 1.8f) - ArenaLimit * 0.9f),
                    0f,
                    (float)(_rng.NextDouble() * (ArenaLimit * 1.8f) - ArenaLimit * 0.9f));
            } while (Vector3.Distance(pos, _axolotlPos) < 4f);

            var c = new Creature
            {
                Type = type,
                Position = pos,
                SwimPhase = (float)(_rng.NextDouble() * Math.PI * 2),
                Target = RandomArenaPoint()
            };

            switch (type)
            {
                case SpeciesType.Shrimp:
                    c.Speed = 2.2f; c.RequiredStage = 1; c.XpValue = 1;
                    break;
                case SpeciesType.Goldfish:
                    c.Speed = 2.8f; c.RequiredStage = 1; c.XpValue = 2;
                    break;
                case SpeciesType.Crab:
                    c.Speed = 1.9f; c.RequiredStage = 2; c.XpValue = 4;
                    break;
                case SpeciesType.Shark:
                    c.Speed = 3.1f; c.RequiredStage = 4; c.XpValue = 10;
                    break;
            }
            _creatures.Add(c);
        }

        private Vector3 RandomArenaPoint()
        {
            return new Vector3(
                (float)(_rng.NextDouble() * (ArenaLimit * 1.8f) - ArenaLimit * 0.9f),
                0f,
                (float)(_rng.NextDouble() * (ArenaLimit * 1.8f) - ArenaLimit * 0.9f));
        }

        private int NextStageXp() => _stage switch
        {
            1 => 8,
            2 => 20,
            3 => 40,
            _ => 40
        };

        private void CheckEvolution()
        {
            int newStage = _stage;
            if (_xp >= 40) newStage = 4;
            else if (_xp >= 20) newStage = 3;
            else if (_xp >= 8) newStage = 2;

            if (newStage > _stage)
            {
                _stage = newStage;
                _axolotlScale = _stage switch
                {
                    2 => 0.95f,
                    3 => 1.25f,
                    4 => 1.6f,
                    _ => 0.7f
                };
                _levelUpFlash = 0.6f;
            }
        }

        private void UpdateJoystick()
        {
            TouchCollection touches = TouchPanel.GetState();
            _moveInput = Vector2.Zero;

            bool foundActive = false;
            foreach (var touch in touches)
            {
                if (!_joystickActive && touch.State == TouchLocationState.Pressed)
                {
                    _joystickActive = true;
                    _joystickTouchId = touch.Id;
                    _joystickOrigin = touch.Position;
                    _joystickKnob = touch.Position;
                }

                if (_joystickActive && touch.Id == _joystickTouchId)
                {
                    if (touch.State == TouchLocationState.Released || touch.State == TouchLocationState.Invalid)
                    {
                        _joystickActive = false;
                        _joystickTouchId = -1;
                    }
                    else
                    {
                        foundActive = true;
                        Vector2 delta = touch.Position - _joystickOrigin;
                        float dist = delta.Length();
                        if (dist > JoystickRadius)
                        {
                            delta = Vector2.Normalize(delta) * JoystickRadius;
                        }
                        _joystickKnob = _joystickOrigin + delta;
                        if (dist > 8f)
                        {
                            _moveInput = delta / JoystickRadius;
                        }
                    }
                }
            }

            if (!foundActive)
            {
                _joystickActive = false;
                _joystickTouchId = -1;
            }
        }

        protected override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _swimTimer += dt * (5f + _stage * 0.8f);
            if (_levelUpFlash > 0f) _levelUpFlash -= dt;

            UpdateJoystick();

            // Move player with joystick + knockback
            float playerSpeed = 4.6f + (_stage * 0.45f);
            if (_moveInput.LengthSquared() > 0.01f)
            {
                _axolotlPos.X += _moveInput.X * playerSpeed * dt;
                _axolotlPos.Z += _moveInput.Y * playerSpeed * dt;
                _axolotlRotation = (float)Math.Atan2(_moveInput.X, _moveInput.Y);
            }

            _axolotlPos += _knockback * dt;
            _knockback = Vector3.Lerp(_knockback, Vector3.Zero, dt * 6f);

            _axolotlPos.X = MathHelper.Clamp(_axolotlPos.X, -ArenaLimit, ArenaLimit);
            _axolotlPos.Z = MathHelper.Clamp(_axolotlPos.Z, -ArenaLimit, ArenaLimit);

            // Update rising bubbles
            for (int i = 0; i < _bubbles.Count; i++)
            {
                Vector3 b = _bubbles[i];
                b.Y += dt * 0.8f;
                if (b.Y > 3.5f) b.Y = -1.2f;
                _bubbles[i] = b;
            }

            // Update AI creatures & eating collisions
            for (int i = _creatures.Count - 1; i >= 0; i--)
            {
                var c = _creatures[i];
                c.SwimPhase += dt * 6f;

                float distToPlayer = Vector3.Distance(c.Position, _axolotlPos);

                if (c.Type == SpeciesType.Shark && _stage < c.RequiredStage && distToPlayer < 6.5f)
                {
                    c.Target = _axolotlPos;
                }
                else if (c.RequiredStage <= _stage && distToPlayer < 3.5f)
                {
                    Vector3 away = Vector3.Normalize(c.Position - _axolotlPos + new Vector3(0.01f, 0, 0.01f));
                    c.Target = c.Position + away * 3f;
                }
                else if (Vector3.Distance(c.Position, c.Target) < 1f)
                {
                    c.Target = RandomArenaPoint();
                }

                Vector3 dir = c.Target - c.Position;
                dir.Y = 0;
                if (dir.LengthSquared() > 0.01f)
                {
                    dir.Normalize();
                    c.Position += dir * c.Speed * dt;
                    c.Rotation = (float)Math.Atan2(dir.X, dir.Z);
                }

                c.Position.X = MathHelper.Clamp(c.Position.X, -ArenaLimit, ArenaLimit);
                c.Position.Z = MathHelper.Clamp(c.Position.Z, -ArenaLimit, ArenaLimit);

                float eatDist = 0.85f * _axolotlScale;
                if (distToPlayer < eatDist)
                {
                    if (_stage >= c.RequiredStage)
                    {
                        _xp += c.XpValue;
                        SpeciesType respawnType = c.Type;
                        _creatures.RemoveAt(i);
                        CheckEvolution();
                        SpawnCreature(respawnType);
                    }
                    else
                    {
                        Vector3 bounce = Vector3.Normalize(_axolotlPos - c.Position + new Vector3(0.01f, 0, 0.01f));
                        _knockback = bounce * 8f;
                    }
                }
            }

            // Smooth follow camera
            Vector3 camTarget = _axolotlPos;
            Vector3 camPos = _axolotlPos + new Vector3(0f, 10.5f + _stage * 1.2f, 9.5f + _stage * 1.1f);
            _view = Matrix.CreateLookAt(camPos, camTarget, Vector3.Up);

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            Color bg = _stage == 4 ? new Color(12, 30, 62) : new Color(18, 72, 105);
            if (_levelUpFlash > 0f)
                bg = Color.Lerp(bg, Color.LightCyan, _levelUpFlash * 0.6f);

            GraphicsDevice.Clear(bg);
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;

            _effect.View = _view;
            _effect.Projection = _projection;

            // Sandy floor
            DrawBox(new Vector3(0, -1.2f, 0), new Vector3(ArenaLimit * 2.2f, 0.3f, ArenaLimit * 2.2f), 0f, new Color(40, 110, 120));

            // 4-sided reef border
            Color wallCol = new Color(25, 80, 95);
            float wallSpan = ArenaLimit * 2.2f;
            float wallOff = ArenaLimit + 0.6f;
            DrawBox(new Vector3(0, -0.9f, -wallOff), new Vector3(wallSpan, 0.9f, 0.8f), 0f, wallCol);
            DrawBox(new Vector3(0, -0.9f, wallOff), new Vector3(wallSpan, 0.9f, 0.8f), 0f, wallCol);
            DrawBox(new Vector3(-wallOff, -0.9f, 0), new Vector3(0.8f, 0.9f, wallSpan), 0f, wallCol);
            DrawBox(new Vector3(wallOff, -0.9f, 0), new Vector3(0.8f, 0.9f, wallSpan), 0f, wallCol);

            // Draw Coral Reef Decorations
            foreach (var d in _decorations)
                DrawDecoration(d);

            // Bubbles
            foreach (var b in _bubbles)
                DrawBox(b, new Vector3(0.14f), _swimTimer, new Color(180, 240, 255));

            // Aquatic creatures
            foreach (var c in _creatures)
                DrawCreature(c);

            // Cute 3D Axolotl
            DrawCuteAxolotl();

            // 2D UI: Virtual Joystick + Evolution XP Bar
            DrawHUD();

            base.Draw(gameTime);
        }

        private void DrawDecoration(Decoration d)
        {
            float s = d.Scale;
            switch (d.Type)
            {
                case DecorType.Rock:
                    DrawBox(d.Position + new Vector3(0, 0.25f * s, 0), new Vector3(1.1f * s, 0.55f * s, 0.9f * s), d.Rotation, new Color(65, 90, 105));
                    DrawBox(d.Position + new Vector3(0.2f * s, 0.55f * s, -0.1f * s), new Vector3(0.65f * s, 0.38f * s, 0.6f * s), d.Rotation + 0.5f, new Color(85, 110, 125));
                    break;

                case DecorType.Coral:
                    // Base + 3 branching arms
                    DrawBox(d.Position + new Vector3(0, 0.18f * s, 0), new Vector3(0.55f * s, 0.35f * s, 0.55f * s), d.Rotation, d.PrimaryColor);
                    DrawBox(d.Position + new Vector3(0, 0.58f * s, 0), new Vector3(0.26f * s, 0.72f * s, 0.26f * s), d.Rotation, d.PrimaryColor);
                    DrawBox(d.Position + new Vector3(0.28f * s, 0.48f * s, 0.12f * s), new Vector3(0.22f * s, 0.52f * s, 0.22f * s), d.Rotation + 0.4f, d.SecondaryColor);
                    DrawBox(d.Position + new Vector3(-0.26f * s, 0.42f * s, -0.15f * s), new Vector3(0.2f * s, 0.45f * s, 0.2f * s), d.Rotation - 0.3f, d.SecondaryColor);
                    break;

                case DecorType.Seaweed:
                    // 4 stacked swaying segments
                    for (int seg = 0; seg < 4; seg++)
                    {
                        float sway = (float)Math.Sin(_swimTimer * 0.45f + d.Phase + seg * 0.6f) * (0.12f * (seg + 1) * s);
                        Color col = (seg % 2 == 0) ? d.PrimaryColor : d.SecondaryColor;
                        DrawBox(
                            d.Position + new Vector3(sway, (0.2f + seg * 0.36f) * s, sway * 0.4f),
                            new Vector3(0.22f * s, 0.42f * s, 0.08f * s),
                            d.Rotation + sway * 0.3f,
                            col);
                    }
                    break;

                case DecorType.Anemone:
                    float pulse = 1f + (float)Math.Sin(_swimTimer * 0.8f + d.Phase) * 0.12f;
                    DrawBox(d.Position + new Vector3(0, 0.15f * s, 0), new Vector3(0.7f * s, 0.3f * s, 0.7f * s), d.Rotation, d.PrimaryColor);
                    for (int t = 0; t < 4; t++)
                    {
                        float ang = d.Rotation + t * (MathHelper.PiOver2);
                        Vector3 off = new Vector3((float)Math.Cos(ang) * 0.22f * s, 0.4f * s * pulse, (float)Math.Sin(ang) * 0.22f * s);
                        DrawBox(d.Position + off, new Vector3(0.14f * s, 0.38f * s * pulse, 0.14f * s), ang, d.SecondaryColor);
                    }
                    break;
            }
        }

        private void DrawCuteAxolotl()
        {
            Color bodyColor = _stage switch
            {
                1 => new Color(255, 200, 220),
                2 => new Color(255, 150, 195),
                3 => new Color(255, 220, 115),
                _ => new Color(115, 255, 245)
            };
            Color bellyColor = Color.Lerp(bodyColor, Color.White, 0.45f);
            Color gillColor = _stage switch
            {
                3 => new Color(255, 120, 50),
                4 => new Color(255, 80, 220),
                _ => new Color(255, 75, 130)
            };

            float s = _axolotlScale;
            float sway = (float)Math.Sin(_swimTimer) * 0.22f;
            float gillFlutter = (float)Math.Sin(_swimTimer * 1.4f) * 0.06f;

            Vector3 fwd = new Vector3((float)Math.Sin(_axolotlRotation), 0, (float)Math.Cos(_axolotlRotation));
            Vector3 right = new Vector3((float)Math.Cos(_axolotlRotation), 0, -(float)Math.Sin(_axolotlRotation));
            Vector3 up = Vector3.Up;

            // Body & Belly
            DrawBox(_axolotlPos, new Vector3(0.78f, 0.55f, 1.15f) * s, _axolotlRotation, bodyColor);
            DrawBox(_axolotlPos - up * (0.22f * s), new Vector3(0.62f, 0.22f, 0.95f) * s, _axolotlRotation, bellyColor);

            // 4 Cute Stubby Paddling Legs
            float legSwing = (float)Math.Sin(_swimTimer * 1.2f) * 0.14f;
            DrawBox(_axolotlPos + right * (0.52f * s) + fwd * (0.25f + legSwing) * s - up * (0.18f * s), new Vector3(0.32f, 0.2f, 0.22f) * s, _axolotlRotation, bodyColor);
            DrawBox(_axolotlPos - right * (0.52f * s) + fwd * (0.25f - legSwing) * s - up * (0.18f * s), new Vector3(0.32f, 0.2f, 0.22f) * s, _axolotlRotation, bodyColor);
            DrawBox(_axolotlPos + right * (0.52f * s) - fwd * (0.32f - legSwing) * s - up * (0.18f * s), new Vector3(0.32f, 0.2f, 0.22f) * s, _axolotlRotation, bodyColor);
            DrawBox(_axolotlPos - right * (0.52f * s) - fwd * (0.32f + legSwing) * s - up * (0.18f * s), new Vector3(0.32f, 0.2f, 0.22f) * s, _axolotlRotation, bodyColor);

            // Cute Wide Head
            Vector3 headPos = _axolotlPos + fwd * (0.78f * s) + up * (0.08f * s);
            DrawBox(headPos, new Vector3(1.0f, 0.65f, 0.78f) * s, _axolotlRotation, bodyColor);

            // Big Cute Eyes + White Sparkles
            Vector3 eyeL = headPos + right * (0.36f * s) + fwd * (0.36f * s) + up * (0.14f * s);
            Vector3 eyeR = headPos - right * (0.36f * s) + fwd * (0.36f * s) + up * (0.14f * s);
            DrawBox(eyeL, new Vector3(0.18f, 0.18f, 0.14f) * s, _axolotlRotation, Color.Black);
            DrawBox(eyeR, new Vector3(0.18f, 0.18f, 0.14f) * s, _axolotlRotation, Color.Black);
            DrawBox(eyeL + up * (0.05f * s) + fwd * (0.05f * s), new Vector3(0.06f, 0.06f, 0.06f) * s, _axolotlRotation, Color.White);
            DrawBox(eyeR + up * (0.05f * s) + fwd * (0.05f * s), new Vector3(0.06f, 0.06f, 0.06f) * s, _axolotlRotation, Color.White);

            // Happy Smile
            DrawBox(headPos + fwd * (0.39f * s) - up * (0.12f * s), new Vector3(0.34f, 0.06f, 0.06f) * s, _axolotlRotation, new Color(160, 45, 85));

            // 3 Fluffy External Gill Frills on Each Side
            for (int g = -1; g <= 1; g++)
            {
                Vector3 gOffset = up * (g * 0.18f * s) - fwd * (0.08f * s);
                float len = (0.48f - Math.Abs(g) * 0.08f) * s;
                DrawBox(headPos + right * (0.68f * s + gillFlutter) + gOffset, new Vector3(len, 0.11f * s, 0.14f * s), _axolotlRotation, gillColor);
                DrawBox(headPos - right * (0.68f * s + gillFlutter) + gOffset, new Vector3(len, 0.11f * s, 0.14f * s), _axolotlRotation, gillColor);
            }

            // Animated Tail + Fin
            Vector3 tailPos = _axolotlPos - fwd * (0.95f * s) + right * (sway * s);
            DrawBox(tailPos, new Vector3(0.28f, 0.36f, 1.05f) * s, _axolotlRotation + sway, bodyColor);
            DrawBox(tailPos + up * (0.12f * s), new Vector3(0.08f, 0.42f, 1.15f) * s, _axolotlRotation + sway, gillColor);
        }

        private void DrawCreature(Creature c)
        {
            float wiggle = (float)Math.Sin(c.SwimPhase) * 0.18f;
            Vector3 fwd = new Vector3((float)Math.Sin(c.Rotation), 0, (float)Math.Cos(c.Rotation));

            switch (c.Type)
            {
                case SpeciesType.Shrimp:
                    DrawBox(c.Position, new Vector3(0.25f, 0.2f, 0.45f), c.Rotation + wiggle, Color.Coral);
                    DrawBox(c.Position - fwd * 0.26f, new Vector3(0.18f, 0.15f, 0.22f), c.Rotation + wiggle, Color.OrangeRed);
                    break;
                case SpeciesType.Goldfish:
                    DrawBox(c.Position, new Vector3(0.32f, 0.4f, 0.55f), c.Rotation, Color.Gold);
                    DrawBox(c.Position - fwd * 0.38f, new Vector3(0.1f, 0.35f, 0.3f), c.Rotation + wiggle, Color.Orange);
                    break;
                case SpeciesType.Crab:
                    DrawBox(c.Position, new Vector3(0.75f, 0.32f, 0.58f), c.Rotation, Color.SteelBlue);
                    DrawBox(c.Position + fwd * 0.42f, new Vector3(0.95f, 0.2f, 0.22f), c.Rotation, Color.DeepSkyBlue);
                    break;
                case SpeciesType.Shark:
                    Color sharkCol = _stage >= 4 ? new Color(160, 120, 160) : new Color(60, 72, 92);
                    DrawBox(c.Position, new Vector3(0.85f, 0.72f, 1.9f), c.Rotation, sharkCol);
                    DrawBox(c.Position + new Vector3(0, 0.62f, 0), new Vector3(0.15f, 0.6f, 0.5f), c.Rotation, sharkCol);
                    DrawBox(c.Position - fwd * 1.15f, new Vector3(0.18f, 0.75f, 0.55f), c.Rotation + wiggle, sharkCol);
                    break;
            }
        }

        private void DrawHUD()
        {
            _spriteBatch.Begin();

            int w = GraphicsDevice.Viewport.Width;
            int h = GraphicsDevice.Viewport.Height;

            int barW = Math.Min(420, w - 80);
            int barH = 22;
            int barX = (w - barW) / 2;
            int barY = 24;

            float progress = _stage >= 4 ? 1f : MathHelper.Clamp((float)_xp / NextStageXp(), 0f, 1f);
            Color fillCol = _stage switch
            {
                1 => new Color(255, 160, 200),
                2 => new Color(255, 110, 175),
                3 => new Color(255, 215, 70),
                _ => new Color(90, 255, 240)
            };

            _spriteBatch.Draw(_pixel, new Rectangle(barX - 4, barY - 4, barW + 8, barH + 8), new Color(0, 0, 0, 130));
            _spriteBatch.Draw(_pixel, new Rectangle(barX, barY, (int)(barW * progress), barH), fillCol);

            for (int i = 1; i <= 4; i++)
            {
                Color pip = i <= _stage ? Color.White : new Color(255, 255, 255, 60);
                _spriteBatch.Draw(_pixel, new Rectangle(barX + (i - 1) * 28, barY + barH + 10, 18, 10), pip);
            }

            Vector2 baseCenter = _joystickActive ? _joystickOrigin : new Vector2(150, h - 150);
            Vector2 knobCenter = _joystickActive ? _joystickKnob : baseCenter;

            int baseSize = (int)(JoystickRadius * 2f);
            int knobSize = 72;

            _spriteBatch.Draw(_circleTex,
                new Rectangle((int)(baseCenter.X - baseSize / 2f), (int)(baseCenter.Y - baseSize / 2f), baseSize, baseSize),
                new Color(255, 255, 255, _joystickActive ? 90 : 45));

            _spriteBatch.Draw(_circleTex,
                new Rectangle((int)(knobCenter.X - knobSize / 2f), (int)(knobCenter.Y - knobSize / 2f), knobSize, knobSize),
                new Color(255, 210, 230, _joystickActive ? 220 : 120));

            _spriteBatch.End();
        }

        private void DrawBox(Vector3 position, Vector3 scale, float rotY, Color tint)
        {
            _effect.World = Matrix.CreateScale(scale) * Matrix.CreateRotationY(rotY) * Matrix.CreateTranslation(position);
            _effect.DiffuseColor = tint.ToVector3();

            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                GraphicsDevice.DrawUserIndexedPrimitives(
                    PrimitiveType.TriangleList,
                    _cubeVertices, 0, _cubeVertices.Length,
                    _cubeIndices, 0, _cubeIndices.Length / 3);
            }
        }

        private void BuildCubeGeometry()
        {
            _cubeVertices = new VertexPositionColor[]
            {
                new VertexPositionColor(new Vector3(-0.5f, -0.5f,  0.5f), Color.White),
                new VertexPositionColor(new Vector3( 0.5f, -0.5f,  0.5f), Color.White),
                new VertexPositionColor(new Vector3( 0.5f,  0.5f,  0.5f), Color.White),
                new VertexPositionColor(new Vector3(-0.5f,  0.5f,  0.5f), Color.White),
                new VertexPositionColor(new Vector3(-0.5f, -0.5f, -0.5f), Color.LightGray),
                new VertexPositionColor(new Vector3( 0.5f, -0.5f, -0.5f), Color.LightGray),
                new VertexPositionColor(new Vector3( 0.5f,  0.5f, -0.5f), Color.LightGray),
                new VertexPositionColor(new Vector3(-0.5f,  0.5f, -0.5f), Color.LightGray),
            };

            _cubeIndices = new short[]
            {
                0,1,2, 0,2,3,
                1,5,6, 1,6,2,
                5,4,7, 5,7,6,
                4,0,3, 4,3,7,
                3,2,6, 3,6,7,
                4,5,1, 4,1,0
            };
        }
    }
}

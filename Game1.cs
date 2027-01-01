using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;

namespace AxolotlEvolution3D
{
    public enum SpeciesType { Plankton, Shrimp, Goldfish, Crab, Pufferfish, Shark }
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
        public float Damage;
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
        private float _axolotlScale = 0.65f;
        private float _hp = 100f;
        private float _maxHp = 100f;
        private float _stamina = 100f;
        private bool _isDashing = false;
        private float _dashTimer = 0f;
        private float _hurtFlash = 0f;
        private float _levelUpFlash = 0f;
        private Vector3 _knockback = Vector3.Zero;

        // Mutations System
        private bool _choosingMutation = false;
        private int _speedLevel = 0;
        private int _biteLevel = 0;
        private int _hpLevel = 0;
        private Rectangle _cardSpeedRect;
        private Rectangle _cardBiteRect;
        private Rectangle _cardHpRect;

        // Virtual Joystick & Dash Button
        private bool _joystickActive = false;
        private int _joystickTouchId = -1;
        private Vector2 _joystickOrigin = Vector2.Zero;
        private Vector2 _joystickKnob = Vector2.Zero;
        private Vector2 _moveInput = Vector2.Zero;
        private const float JoystickRadius = 90f;
        private bool _dashPressed = false;

        // World, Creatures & Decorations
        private const float ArenaLimit = 14f;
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
            _graphics.IsFullScreen = true;
            _graphics.PreferredDepthStencilFormat = DepthFormat.Depth16;
            _graphics.GraphicsProfile = GraphicsProfile.Reach;
            _graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        }

        protected override void Initialize()
        {
            for (int i = 0; i < 14; i++) SpawnCreature(SpeciesType.Plankton);
            for (int i = 0; i < 8; i++) SpawnCreature(SpeciesType.Shrimp);
            for (int i = 0; i < 6; i++) SpawnCreature(SpeciesType.Goldfish);
            for (int i = 0; i < 5; i++) SpawnCreature(SpeciesType.Crab);
            for (int i = 0; i < 4; i++) SpawnCreature(SpeciesType.Pufferfish);
            for (int i = 0; i < 2; i++) SpawnCreature(SpeciesType.Shark);

            GenerateReefDecorations();

            for (int i = 0; i < 32; i++)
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
                new Color(255, 110, 140),
                new Color(255, 150, 75),
                new Color(195, 120, 255),
                new Color(255, 210, 100)
            };
            Color[] anemonePalette = new[]
            {
                new Color(110, 255, 220),
                new Color(255, 130, 225),
                new Color(170, 255, 120)
            };

            for (int i = 0; i < 18; i++)
            {
                Vector3 pos = RandomDecorPoint(true);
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

            for (int i = 0; i < 20; i++)
            {
                Vector3 pos = RandomDecorPoint(true);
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

            for (int i = 0; i < 10; i++)
            {
                Vector3 pos = RandomDecorPoint(true);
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
                    (float)(_rng.NextDouble() * (ArenaLimit * 1.9f) - ArenaLimit * 0.95f),
                    -1.0f,
                    (float)(_rng.NextDouble() * (ArenaLimit * 1.9f) - ArenaLimit * 0.95f));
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

            float w = Math.Max(1f, GraphicsDevice.Viewport.Width);
            float h = Math.Max(1f, GraphicsDevice.Viewport.Height);
            _projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, w / h, 0.1f, 120f);
            UpdateMutationCardRects();
        }

        private void UpdateMutationCardRects()
        {
            int w = GraphicsDevice.Viewport.Width;
            int h = GraphicsDevice.Viewport.Height;
            int cardW = Math.Min(210, (w - 140) / 3);
            int cardH = Math.Min(250, h - 120);
            int gap = 36;
            int totalW = cardW * 3 + gap * 2;
            int startX = (w - totalW) / 2;
            int startY = (h - cardH) / 2;

            _cardSpeedRect = new Rectangle(startX, startY, cardW, cardH);
            _cardBiteRect = new Rectangle(startX + cardW + gap, startY, cardW, cardH);
            _cardHpRect = new Rectangle(startX + (cardW + gap) * 2, startY, cardW, cardH);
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
                case SpeciesType.Plankton:
                    c.Speed = 0.6f; c.RequiredStage = 1; c.XpValue = 1; c.Damage = 0f;
                    break;
                case SpeciesType.Shrimp:
                    c.Speed = 2.2f; c.RequiredStage = 1; c.XpValue = 2; c.Damage = 0f;
                    break;
                case SpeciesType.Goldfish:
                    c.Speed = 2.9f; c.RequiredStage = 1; c.XpValue = 3; c.Damage = 0f;
                    break;
                case SpeciesType.Crab:
                    c.Speed = 2.0f; c.RequiredStage = 2; c.XpValue = 5; c.Damage = 12f;
                    break;
                case SpeciesType.Pufferfish:
                    c.Speed = 2.3f; c.RequiredStage = 3; c.XpValue = 8; c.Damage = 18f;
                    break;
                case SpeciesType.Shark:
                    c.Speed = 3.2f; c.RequiredStage = 5; c.XpValue = 20; c.Damage = 28f;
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
            1 => 10,
            2 => 25,
            3 => 50,
            4 => 85,
            _ => 85
        };

        private void CheckEvolution()
        {
            int newStage = _stage;
            if (_xp >= 85) newStage = 5;
            else if (_xp >= 50) newStage = 4;
            else if (_xp >= 25) newStage = 3;
            else if (_xp >= 10) newStage = 2;

            if (newStage > _stage)
            {
                _stage = newStage;
                _axolotlScale = _stage switch
                {
                    2 => 0.9f,
                    3 => 1.15f,
                    4 => 1.45f,
                    5 => 1.8f,
                    _ => 0.65f
                };
                _maxHp = 100f + (_stage - 1) * 25f + (_hpLevel * 35f);
                _hp = _maxHp;
                _levelUpFlash = 0.65f;

                // Open the 3-card Mutation picker!
                _choosingMutation = true;
                _joystickActive = false;
                _joystickTouchId = -1;
                _moveInput = Vector2.Zero;
                _isDashing = false;
                UpdateMutationCardRects();
            }
        }

        private void HandleMutationTap()
        {
            TouchCollection touches = TouchPanel.GetState();
            foreach (var touch in touches)
            {
                if (touch.State != TouchLocationState.Pressed) continue;
                Point p = new Point((int)touch.Position.X, (int)touch.Position.Y);

                if (_cardSpeedRect.Contains(p))
                {
                    _speedLevel++;
                    _choosingMutation = false;
                    _levelUpFlash = 0.35f;
                    break;
                }
                if (_cardBiteRect.Contains(p))
                {
                    _biteLevel++;
                    _choosingMutation = false;
                    _levelUpFlash = 0.35f;
                    break;
                }
                if (_cardHpRect.Contains(p))
                {
                    _hpLevel++;
                    _maxHp += 35f;
                    _hp = _maxHp;
                    _choosingMutation = false;
                    _levelUpFlash = 0.35f;
                    break;
                }
            }
        }

        private void UpdateTouchControls()
        {
            int w = GraphicsDevice.Viewport.Width;
            int h = GraphicsDevice.Viewport.Height;
            Vector2 dashBtnCenter = new Vector2(w - 135, h - 135);
            float dashBtnRadius = 78f;

            TouchCollection touches = TouchPanel.GetState();
            _moveInput = Vector2.Zero;
            _dashPressed = false;

            bool foundJoystick = false;
            foreach (var touch in touches)
            {
                if (Vector2.Distance(touch.Position, dashBtnCenter) <= dashBtnRadius + 24f &&
                    (touch.State == TouchLocationState.Pressed || touch.State == TouchLocationState.Moved))
                {
                    _dashPressed = true;
                    continue;
                }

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
                        foundJoystick = true;
                        Vector2 delta = touch.Position - _joystickOrigin;
                        float dist = delta.Length();
                        if (dist > JoystickRadius)
                            delta = Vector2.Normalize(delta) * JoystickRadius;
                        _joystickKnob = _joystickOrigin + delta;
                        if (dist > 8f)
                            _moveInput = delta / JoystickRadius;
                    }
                }
            }

            if (!foundJoystick)
            {
                _joystickActive = false;
                _joystickTouchId = -1;
            }
        }

        protected override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_levelUpFlash > 0f) _levelUpFlash -= dt;
            if (_hurtFlash > 0f) _hurtFlash -= dt;

            // Pause world while player picks a mutation
            if (_choosingMutation)
            {
                _swimTimer += dt * 3f;
                HandleMutationTap();
                base.Update(gameTime);
                return;
            }

            _swimTimer += dt * (5f + _stage * 0.7f + (_isDashing ? 5f : 0f));
            UpdateTouchControls();

            // Dash logic
            if (_dashPressed && !_isDashing && _stamina >= 35f)
            {
                _isDashing = true;
                _dashTimer = 0.25f;
                _stamina -= 35f;
            }
            if (_isDashing)
            {
                _dashTimer -= dt;
                if (_dashTimer <= 0f) _isDashing = false;
            }
            else
            {
                _stamina = Math.Min(100f, _stamina + dt * (26f + _speedLevel * 4f));
            }

            // Move player with Speed Mutation multiplier
            float speedMult = 1f + (_speedLevel * 0.20f);
            float baseSpeed = (4.6f + (_stage * 0.4f)) * speedMult;
            float playerSpeed = _isDashing ? baseSpeed * 2.1f : baseSpeed;

            if (_moveInput.LengthSquared() > 0.01f)
            {
                _axolotlPos.X += _moveInput.X * playerSpeed * dt;
                _axolotlPos.Z += _moveInput.Y * playerSpeed * dt;
                _axolotlRotation = (float)Math.Atan2(_moveInput.X, _moveInput.Y);
            }
            else if (_isDashing)
            {
                Vector3 fwd = new Vector3((float)Math.Sin(_axolotlRotation), 0, (float)Math.Cos(_axolotlRotation));
                _axolotlPos += fwd * playerSpeed * dt;
            }

            _axolotlPos += _knockback * dt;
            _knockback = Vector3.Lerp(_knockback, Vector3.Zero, dt * 6f);
            _axolotlPos.X = MathHelper.Clamp(_axolotlPos.X, -ArenaLimit, ArenaLimit);
            _axolotlPos.Z = MathHelper.Clamp(_axolotlPos.Z, -ArenaLimit, ArenaLimit);

            // Rising bubbles
            for (int i = 0; i < _bubbles.Count; i++)
            {
                Vector3 b = _bubbles[i];
                b.Y += dt * 0.8f;
                if (b.Y > 3.5f) b.Y = -1.2f;
                _bubbles[i] = b;
            }

            // AI creatures & Evolution Simulator collisions
            float biteMult = 1f + (_biteLevel * 0.25f);
            float armorMult = (float)Math.Pow(0.85, _hpLevel);

            for (int i = _creatures.Count - 1; i >= 0; i--)
            {
                var c = _creatures[i];
                c.SwimPhase += dt * 6f;

                float distToPlayer = Vector3.Distance(c.Position, _axolotlPos);

                if (c.Type == SpeciesType.Shark && _stage < c.RequiredStage && distToPlayer < 7.5f)
                {
                    c.Target = _axolotlPos;
                }
                else if (c.RequiredStage <= _stage && c.Type != SpeciesType.Plankton && distToPlayer < 3.8f)
                {
                    Vector3 away = Vector3.Normalize(c.Position - _axolotlPos + new Vector3(0.01f, 0, 0.01f));
                    c.Target = c.Position + away * 3.5f;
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

                float eatDist = 0.88f * _axolotlScale * biteMult;
                if (distToPlayer < eatDist)
                {
                    if (_stage >= c.RequiredStage)
                    {
                        int gainedXp = (int)Math.Ceiling(c.XpValue * (1f + _biteLevel * 0.25f));
                        _xp += gainedXp;
                        _hp = Math.Min(_maxHp, _hp + 6f + _hpLevel * 2f);
                        SpeciesType respawnType = c.Type;
                        _creatures.RemoveAt(i);
                        CheckEvolution();
                        SpawnCreature(respawnType);
                    }
                    else if (_hurtFlash <= 0f)
                    {
                        _hp -= c.Damage * armorMult;
                        _hurtFlash = 0.45f;
                        Vector3 bounce = Vector3.Normalize(_axolotlPos - c.Position + new Vector3(0.01f, 0, 0.01f));
                        _knockback = bounce * 9f;

                        if (_hp <= 0f)
                        {
                            // Reset run cleanly
                            _stage = 1;
                            _xp = 0;
                            _speedLevel = 0;
                            _biteLevel = 0;
                            _hpLevel = 0;
                            _axolotlScale = 0.65f;
                            _maxHp = 100f;
                            _hp = _maxHp;
                            _axolotlPos = Vector3.Zero;
                        }
                    }
                }
            }

            Vector3 camTarget = _axolotlPos;
            Vector3 camPos = _axolotlPos + new Vector3(0f, 10.5f + _stage * 1.4f, 9.5f + _stage * 1.25f);
            _view = Matrix.CreateLookAt(camPos, camTarget, Vector3.Up);

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            Color bg = _stage == 5 ? new Color(10, 22, 52) : new Color(18, 72, 105);
            if (_levelUpFlash > 0f) bg = Color.Lerp(bg, Color.LightCyan, _levelUpFlash * 0.65f);
            if (_hurtFlash > 0f) bg = Color.Lerp(bg, Color.DarkRed, _hurtFlash * 0.45f);

            GraphicsDevice.Clear(bg);
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;

            _effect.View = _view;
            _effect.Projection = _projection;

            DrawBox(new Vector3(0, -1.2f, 0), new Vector3(ArenaLimit * 2.2f, 0.3f, ArenaLimit * 2.2f), 0f, new Color(40, 110, 120));
            Color wallCol = new Color(25, 80, 95);
            float wallSpan = ArenaLimit * 2.2f;
            float wallOff = ArenaLimit + 0.6f;
            DrawBox(new Vector3(0, -0.9f, -wallOff), new Vector3(wallSpan, 0.9f, 0.8f), 0f, wallCol);
            DrawBox(new Vector3(0, -0.9f, wallOff), new Vector3(wallSpan, 0.9f, 0.8f), 0f, wallCol);
            DrawBox(new Vector3(-wallOff, -0.9f, 0), new Vector3(0.8f, 0.9f, wallSpan), 0f, wallCol);
            DrawBox(new Vector3(wallOff, -0.9f, 0), new Vector3(0.8f, 0.9f, wallSpan), 0f, wallCol);

            foreach (var d in _decorations) DrawDecoration(d);
            foreach (var b in _bubbles) DrawBox(b, new Vector3(0.14f), _swimTimer, new Color(180, 240, 255));
            foreach (var c in _creatures) DrawCreature(c);
            DrawCuteAxolotl();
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
                    DrawBox(d.Position + new Vector3(0, 0.18f * s, 0), new Vector3(0.55f * s, 0.35f * s, 0.55f * s), d.Rotation, d.PrimaryColor);
                    DrawBox(d.Position + new Vector3(0, 0.58f * s, 0), new Vector3(0.26f * s, 0.72f * s, 0.26f * s), d.Rotation, d.PrimaryColor);
                    DrawBox(d.Position + new Vector3(0.28f * s, 0.48f * s, 0.12f * s), new Vector3(0.22f * s, 0.52f * s, 0.22f * s), d.Rotation + 0.4f, d.SecondaryColor);
                    DrawBox(d.Position + new Vector3(-0.26f * s, 0.42f * s, -0.15f * s), new Vector3(0.2f * s, 0.45f * s, 0.2f * s), d.Rotation - 0.3f, d.SecondaryColor);
                    break;
                case DecorType.Seaweed:
                    for (int seg = 0; seg < 4; seg++)
                    {
                        float sway = (float)Math.Sin(_swimTimer * 0.45f + d.Phase + seg * 0.6f) * (0.12f * (seg + 1) * s);
                        Color col = (seg % 2 == 0) ? d.PrimaryColor : d.SecondaryColor;
                        DrawBox(d.Position + new Vector3(sway, (0.2f + seg * 0.36f) * s, sway * 0.4f), new Vector3(0.22f * s, 0.42f * s, 0.08f * s), d.Rotation + sway * 0.3f, col);
                    }
                    break;
                case DecorType.Anemone:
                    float pulse = 1f + (float)Math.Sin(_swimTimer * 0.8f + d.Phase) * 0.12f;
                    DrawBox(d.Position + new Vector3(0, 0.15f * s, 0), new Vector3(0.7f * s, 0.3f * s, 0.7f * s), d.Rotation, d.PrimaryColor);
                    for (int t = 0; t < 4; t++)
                    {
                        float ang = d.Rotation + t * MathHelper.PiOver2;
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
                1 => new Color(255, 210, 225),
                2 => new Color(255, 165, 200),
                3 => new Color(255, 130, 175),
                4 => new Color(255, 220, 100),
                _ => new Color(110, 255, 245)
            };
            Color bellyColor = Color.Lerp(bodyColor, Color.White, 0.45f);
            Color gillColor = _stage switch
            {
                4 => new Color(255, 120, 50),
                5 => new Color(255, 80, 220),
                _ => new Color(255, 75, 130)
            };

            float s = _axolotlScale;
            float sway = (float)Math.Sin(_swimTimer) * 0.22f;
            float gillFlutter = (float)Math.Sin(_swimTimer * 1.4f) * 0.06f;

            Vector3 fwd = new Vector3((float)Math.Sin(_axolotlRotation), 0, (float)Math.Cos(_axolotlRotation));
            Vector3 right = new Vector3((float)Math.Cos(_axolotlRotation), 0, -(float)Math.Sin(_axolotlRotation));
            Vector3 up = Vector3.Up;

            DrawBox(_axolotlPos, new Vector3(0.78f, 0.55f, 1.15f) * s, _axolotlRotation, bodyColor);
            DrawBox(_axolotlPos - up * (0.22f * s), new Vector3(0.62f, 0.22f, 0.95f) * s, _axolotlRotation, bellyColor);

            float legSwing = (float)Math.Sin(_swimTimer * 1.2f) * 0.14f;
            DrawBox(_axolotlPos + right * (0.52f * s) + fwd * (0.25f + legSwing) * s - up * (0.18f * s), new Vector3(0.32f, 0.2f, 0.22f) * s, _axolotlRotation, bodyColor);
            DrawBox(_axolotlPos - right * (0.52f * s) + fwd * (0.25f - legSwing) * s - up * (0.18f * s), new Vector3(0.32f, 0.2f, 0.22f) * s, _axolotlRotation, bodyColor);
            DrawBox(_axolotlPos + right * (0.52f * s) - fwd * (0.32f - legSwing) * s - up * (0.18f * s), new Vector3(0.32f, 0.2f, 0.22f) * s, _axolotlRotation, bodyColor);
            DrawBox(_axolotlPos - right * (0.52f * s) - fwd * (0.32f + legSwing) * s - up * (0.18f * s), new Vector3(0.32f, 0.2f, 0.22f) * s, _axolotlRotation, bodyColor);

            Vector3 headPos = _axolotlPos + fwd * (0.78f * s) + up * (0.08f * s);
            DrawBox(headPos, new Vector3(1.0f, 0.65f, 0.78f) * s, _axolotlRotation, bodyColor);

            Vector3 eyeL = headPos + right * (0.36f * s) + fwd * (0.36f * s) + up * (0.14f * s);
            Vector3 eyeR = headPos - right * (0.36f * s) + fwd * (0.36f * s) + up * (0.14f * s);
            DrawBox(eyeL, new Vector3(0.18f, 0.18f, 0.14f) * s, _axolotlRotation, Color.Black);
            DrawBox(eyeR, new Vector3(0.18f, 0.18f, 0.14f) * s, _axolotlRotation, Color.Black);
            DrawBox(eyeL + up * (0.05f * s) + fwd * (0.05f * s), new Vector3(0.06f, 0.06f, 0.06f) * s, _axolotlRotation, Color.White);
            DrawBox(eyeR + up * (0.05f * s) + fwd * (0.05f * s), new Vector3(0.06f, 0.06f, 0.06f) * s, _axolotlRotation, Color.White);

            DrawBox(headPos + fwd * (0.39f * s) - up * (0.12f * s), new Vector3(0.34f, 0.06f, 0.06f) * s, _axolotlRotation, new Color(160, 45, 85));

            for (int g = -1; g <= 1; g++)
            {
                Vector3 gOffset = up * (g * 0.18f * s) - fwd * (0.08f * s);
                float len = (0.48f - Math.Abs(g) * 0.08f) * s;
                DrawBox(headPos + right * (0.68f * s + gillFlutter) + gOffset, new Vector3(len, 0.11f * s, 0.14f * s), _axolotlRotation, gillColor);
                DrawBox(headPos - right * (0.68f * s + gillFlutter) + gOffset, new Vector3(len, 0.11f * s, 0.14f * s), _axolotlRotation, gillColor);
            }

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
                case SpeciesType.Plankton:
                    DrawBox(c.Position + new Vector3(0, wiggle * 0.25f, 0), new Vector3(0.22f), c.SwimPhase, Color.LimeGreen);
                    break;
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
                case SpeciesType.Pufferfish:
                    float puff = 1f + (float)Math.Sin(c.SwimPhase * 0.5f) * 0.12f;
                    DrawBox(c.Position, new Vector3(0.68f * puff, 0.68f * puff, 0.68f * puff), c.Rotation, Color.MediumPurple);
                    DrawBox(c.Position, new Vector3(0.92f * puff, 0.2f, 0.2f), c.Rotation + 0.7f, Color.Plum);
                    break;
                case SpeciesType.Shark:
                    Color sharkCol = _stage >= 5 ? new Color(160, 120, 160) : new Color(60, 72, 92);
                    DrawBox(c.Position, new Vector3(0.85f, 0.72f, 1.9f), c.Rotation, sharkCol);
                    DrawBox(c.Position + new Vector3(0, 0.62f, 0), new Vector3(0.15f, 0.6f, 0.5f), c.Rotation, sharkCol);
                    DrawBox(c.Position - fwd * 1.15f, new Vector3(0.18f, 0.75f, 0.55f), c.Rotation + wiggle, sharkCol);
                    break;
            }
        }

        private void DrawMutationCard(Rectangle r, Color accent, int level, int iconType)
        {
            // Dark card background + bright border
            _spriteBatch.Draw(_pixel, r, new Color(15, 28, 46, 235));
            _spriteBatch.Draw(_pixel, new Rectangle(r.X, r.Y, r.Width, 6), accent);
            _spriteBatch.Draw(_pixel, new Rectangle(r.X, r.Bottom - 6, r.Width, 6), accent);
            _spriteBatch.Draw(_pixel, new Rectangle(r.X, r.Y, 6, r.Height), accent);
            _spriteBatch.Draw(_pixel, new Rectangle(r.Right - 6, r.Y, 6, r.Height), accent);

            int cx = r.Center.X;
            int cy = r.Center.Y - 12;

            // Icon circle backdrop
            _spriteBatch.Draw(_circleTex, new Rectangle(cx - 46, cy - 46, 92, 92), new Color(accent, 55));

            if (iconType == 0)
            {
                // Speed icon (double forward chevrons / lightning)
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 22, cy - 16, 28, 10), accent);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 8, cy - 4, 30, 10), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 22, cy + 8, 28, 10), accent);
            }
            else if (iconType == 1)
            {
                // Bite / Jaw icon (two opposing teeth rows)
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 24, cy - 22, 48, 14), accent);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 20, cy - 8, 10, 10), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 5, cy - 8, 10, 10), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(cx + 10, cy - 8, 10, 10), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 24, cy + 10, 48, 14), accent);
            }
            else
            {
                // Titan HP icon (bright green cross)
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 10, cy - 28, 20, 56), accent);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 28, cy - 10, 56, 20), accent);
            }

            // Current level pips at bottom of card
            int pipStart = cx - 44;
            for (int i = 0; i < 4; i++)
            {
                Color pipCol = (i < level) ? accent : new Color(255, 255, 255, 50);
                _spriteBatch.Draw(_pixel, new Rectangle(pipStart + i * 24, r.Bottom - 36, 16, 12), pipCol);
            }
        }

        private void DrawHUD()
        {
            _spriteBatch.Begin();

            int w = GraphicsDevice.Viewport.Width;
            int h = GraphicsDevice.Viewport.Height;

            // Top Center: Evolution XP Bar
            int barW = Math.Min(420, w - 160);
            int barH = 20;
            int barX = (w - barW) / 2;
            int barY = 20;
            float progress = _stage >= 5 ? 1f : MathHelper.Clamp((float)_xp / NextStageXp(), 0f, 1f);
            Color fillCol = _stage switch
            {
                1 => new Color(255, 190, 215),
                2 => new Color(255, 140, 185),
                3 => new Color(255, 95, 165),
                4 => new Color(255, 215, 70),
                _ => new Color(90, 255, 240)
            };
            _spriteBatch.Draw(_pixel, new Rectangle(barX - 4, barY - 4, barW + 8, barH + 8), new Color(0, 0, 0, 140));
            _spriteBatch.Draw(_pixel, new Rectangle(barX, barY, (int)(barW * progress), barH), fillCol);

            for (int i = 1; i <= 5; i++)
            {
                Color pip = i <= _stage ? Color.White : new Color(255, 255, 255, 60);
                _spriteBatch.Draw(_pixel, new Rectangle(barX + (i - 1) * 26, barY + barH + 8, 16, 8), pip);
            }

            // Top-Left: HP Bar
            int hpW = 180;
            float hpPct = MathHelper.Clamp(_hp / _maxHp, 0f, 1f);
            _spriteBatch.Draw(_pixel, new Rectangle(24, 20, hpW + 6, 18), new Color(0, 0, 0, 140));
            _spriteBatch.Draw(_pixel, new Rectangle(27, 23, (int)(hpW * hpPct), 12), Color.Lerp(Color.Red, Color.LimeGreen, hpPct));

            // Top-Right: Stamina Bar
            float stPct = MathHelper.Clamp(_stamina / 100f, 0f, 1f);
            _spriteBatch.Draw(_pixel, new Rectangle(w - hpW - 30, 20, hpW + 6, 18), new Color(0, 0, 0, 140));
            _spriteBatch.Draw(_pixel, new Rectangle(w - hpW - 27, 23, (int)(hpW * stPct), 12), Color.DeepSkyBlue);

            if (_choosingMutation)
            {
                // Dim overlay + 3 Mutation cards
                _spriteBatch.Draw(_pixel, new Rectangle(0, 0, w, h), new Color(0, 0, 0, 150));
                DrawMutationCard(_cardSpeedRect, Color.DeepSkyBlue, _speedLevel, 0);
                DrawMutationCard(_cardBiteRect, Color.HotPink, _biteLevel, 1);
                DrawMutationCard(_cardHpRect, Color.LimeGreen, _hpLevel, 2);
            }
            else
            {
                // Bottom-Left: Virtual Joystick
                Vector2 baseCenter = _joystickActive ? _joystickOrigin : new Vector2(150, h - 150);
                Vector2 knobCenter = _joystickActive ? _joystickKnob : baseCenter;
                int baseSize = (int)(JoystickRadius * 2f);
                int knobSize = 72;
                _spriteBatch.Draw(_circleTex, new Rectangle((int)(baseCenter.X - baseSize / 2f), (int)(baseCenter.Y - baseSize / 2f), baseSize, baseSize), new Color(255, 255, 255, _joystickActive ? 90 : 45));
                _spriteBatch.Draw(_circleTex, new Rectangle((int)(knobCenter.X - knobSize / 2f), (int)(knobCenter.Y - knobSize / 2f), knobSize, knobSize), new Color(255, 210, 230, _joystickActive ? 220 : 120));

                // Bottom-Right: Dash Button
                int dashSize = 136;
                Vector2 dashCenter = new Vector2(w - 135, h - 135);
                Color dashCol = _stamina >= 35f ? new Color(100, 225, 255, _dashPressed ? 230 : 165) : new Color(120, 120, 120, 90);
                _spriteBatch.Draw(_circleTex, new Rectangle((int)(dashCenter.X - dashSize / 2f), (int)(dashCenter.Y - dashSize / 2f), dashSize, dashSize), dashCol);
            }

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

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;

namespace AxolotlEvolution3D
{
    public enum SpeciesType
    {
        Plankton,
        Shrimp,
        Clownfish,
        Goldfish,
        Jellyfish,
        Crab,
        MantaRay,
        SeaTurtle,
        Pufferfish,
        Shark
    }

    public enum DecorType { Rock, Coral, Seaweed, Anemone, Vent }

    public struct VertexPositionNormalColor : IVertexType
    {
        public Vector3 Position;
        public Vector3 Normal;
        public Color Color;

        public static readonly VertexDeclaration VertexDeclaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0)
        );

        VertexDeclaration IVertexType.VertexDeclaration => VertexDeclaration;

        public VertexPositionNormalColor(Vector3 position, Vector3 normal, Color color)
        {
            Position = position;
            Normal = normal;
            Color = color;
        }
    }

    public class ProceduralMesh
    {
        public VertexPositionNormalColor[] Vertices;
        public short[] Indices;
    }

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

        // Smooth Procedural Meshes
        private ProceduralMesh _sphereMesh;
        private ProceduralMesh _capsuleMesh;
        private ProceduralMesh _coneMesh;
        private ProceduralMesh _discMesh;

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

        // Vast Ocean World
        private const float ArenaLimit = 32f;
        private List<Creature> _creatures = new List<Creature>();
        private List<Decoration> _decorations = new List<Decoration>();
        private List<Vector3> _bubbles = new List<Vector3>();
        private Random _rng = new Random();

        // Smooth Camera & Viewport tracking
        private Matrix _view;
        private Matrix _projection;
        private Vector3 _camCurrentPos = new Vector3(0f, 12f, 11f);
        private int _lastViewportW = -1;
        private int _lastViewportH = -1;

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            _graphics.IsFullScreen = true;
            _graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
            _graphics.PreferredDepthStencilFormat = DepthFormat.Depth16;
            _graphics.GraphicsProfile = GraphicsProfile.Reach;
        }

        protected override void Initialize()
        {
            for (int i = 0; i < 24; i++) SpawnCreature(SpeciesType.Plankton);
            for (int i = 0; i < 14; i++) SpawnCreature(SpeciesType.Shrimp);
            for (int i = 0; i < 10; i++) SpawnCreature(SpeciesType.Clownfish);
            for (int i = 0; i < 10; i++) SpawnCreature(SpeciesType.Goldfish);
            for (int i = 0; i < 9; i++) SpawnCreature(SpeciesType.Jellyfish);
            for (int i = 0; i < 8; i++) SpawnCreature(SpeciesType.Crab);
            for (int i = 0; i < 6; i++) SpawnCreature(SpeciesType.MantaRay);
            for (int i = 0; i < 5; i++) SpawnCreature(SpeciesType.SeaTurtle);
            for (int i = 0; i < 6; i++) SpawnCreature(SpeciesType.Pufferfish);
            for (int i = 0; i < 4; i++) SpawnCreature(SpeciesType.Shark);

            GenerateVastOceanDecorations();

            for (int i = 0; i < 64; i++)
            {
                _bubbles.Add(new Vector3(
                    (float)(_rng.NextDouble() * ArenaLimit * 2 - ArenaLimit),
                    (float)(_rng.NextDouble() * 5f - 1.2f),
                    (float)(_rng.NextDouble() * ArenaLimit * 2 - ArenaLimit)));
            }

            base.Initialize();
        }

        private void GenerateVastOceanDecorations()
        {
            Color[] coralPalette = new[]
            {
                new Color(255, 105, 140),
                new Color(255, 155, 70),
                new Color(195, 115, 255),
                new Color(255, 215, 95),
                new Color(80, 235, 210)
            };
            Color[] anemonePalette = new[]
            {
                new Color(110, 255, 220),
                new Color(255, 130, 225),
                new Color(170, 255, 120)
            };

            for (int i = 0; i < 38; i++)
            {
                Vector3 pos = RandomDecorPoint(true);
                Color col = coralPalette[_rng.Next(coralPalette.Length)];
                _decorations.Add(new Decoration
                {
                    Type = (i % 3 == 0) ? DecorType.Rock : DecorType.Coral,
                    Position = new Vector3(pos.X, -1.0f, pos.Z),
                    Scale = 0.75f + (float)_rng.NextDouble() * 1.15f,
                    Rotation = (float)(_rng.NextDouble() * Math.PI * 2),
                    PrimaryColor = col,
                    SecondaryColor = Color.Lerp(col, Color.White, 0.35f),
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2)
                });
            }

            for (int i = 0; i < 42; i++)
            {
                Vector3 pos = RandomDecorPoint(true);
                _decorations.Add(new Decoration
                {
                    Type = DecorType.Seaweed,
                    Position = new Vector3(pos.X, -1.0f, pos.Z),
                    Scale = 0.9f + (float)_rng.NextDouble() * 1.4f,
                    Rotation = (float)(_rng.NextDouble() * Math.PI * 2),
                    PrimaryColor = new Color(28, 145, 92),
                    SecondaryColor = new Color(60, 205, 130),
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2)
                });
            }

            for (int i = 0; i < 20; i++)
            {
                Vector3 pos = RandomDecorPoint(true);
                Color tipCol = anemonePalette[_rng.Next(anemonePalette.Length)];
                _decorations.Add(new Decoration
                {
                    Type = DecorType.Anemone,
                    Position = new Vector3(pos.X, -1.0f, pos.Z),
                    Scale = 0.7f + (float)_rng.NextDouble() * 0.65f,
                    Rotation = (float)(_rng.NextDouble() * Math.PI * 2),
                    PrimaryColor = new Color(55, 80, 105),
                    SecondaryColor = tipCol,
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2)
                });
            }

            for (int i = 0; i < 10; i++)
            {
                float ang = (float)(_rng.NextDouble() * Math.PI * 2);
                float dist = ArenaLimit * (0.62f + (float)_rng.NextDouble() * 0.3f);
                _decorations.Add(new Decoration
                {
                    Type = DecorType.Vent,
                    Position = new Vector3((float)Math.Cos(ang) * dist, -1.0f, (float)Math.Sin(ang) * dist),
                    Scale = 1.0f + (float)_rng.NextDouble() * 0.9f,
                    Rotation = (float)(_rng.NextDouble() * Math.PI * 2),
                    PrimaryColor = new Color(40, 48, 60),
                    SecondaryColor = new Color(255, 110, 40),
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
            } while (keepCenterClear && Math.Sqrt(p.X * p.X + p.Z * p.Z) < 4.5);
            return p;
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _effect = new BasicEffect(GraphicsDevice)
            {
                VertexColorEnabled = true,
                FogEnabled = true,
                FogStart = 18f,
                FogEnd = 48f
            };
            _effect.EnableDefaultLighting();
            _effect.AmbientLightColor = new Vector3(0.42f, 0.54f, 0.62f);
            _effect.DirectionalLight0.DiffuseColor = new Vector3(0.95f, 0.97f, 1.0f);
            _effect.DirectionalLight0.Direction = Vector3.Normalize(new Vector3(-0.35f, -1.0f, -0.45f));
            _effect.DirectionalLight0.Enabled = true;
            _effect.SpecularPower = 28f;
            _effect.SpecularColor = new Vector3(0.4f, 0.5f, 0.55f);

            _pixel = new Texture2D(GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
            _circleTex = CreateCircleTexture(128);

            _sphereMesh = BuildSphereMesh(10, 14);
            _capsuleMesh = BuildCapsuleMesh(10, 12, 1.0f, 0.5f);
            _coneMesh = BuildConeMesh(12);
            _discMesh = BuildDiscMesh(32);

            EnsureProjectionAndLayout();
        }

        private void EnsureProjectionAndLayout()
        {
            if (GraphicsDevice == null) return;
            int w = Math.Max(1, GraphicsDevice.Viewport.Width);
            int h = Math.Max(1, GraphicsDevice.Viewport.Height);
            if (w == _lastViewportW && h == _lastViewportH) return;

            _lastViewportW = w;
            _lastViewportH = h;
            _projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, (float)w / h, 0.1f, 160f);
            UpdateMutationCardRects(w, h);
        }

        private void UpdateMutationCardRects(int w, int h)
        {
            int cardW = Math.Max(80, Math.Min(210, (w - 140) / 3));
            int cardH = Math.Max(100, Math.Min(250, h - 120));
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
                pos = RandomArenaPoint();
            } while (Vector3.Distance(pos, _axolotlPos) < 5f);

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
                    c.Speed = 0.6f; c.RequiredStage = 1; c.XpValue = 2; c.Damage = 0f;
                    break;
                case SpeciesType.Shrimp:
                    c.Speed = 2.2f; c.RequiredStage = 1; c.XpValue = 3; c.Damage = 0f;
                    break;
                case SpeciesType.Clownfish:
                    c.Speed = 2.6f; c.RequiredStage = 1; c.XpValue = 4; c.Damage = 0f;
                    break;
                case SpeciesType.Goldfish:
                    c.Speed = 2.9f; c.RequiredStage = 2; c.XpValue = 5; c.Damage = 0f;
                    break;
                case SpeciesType.Jellyfish:
                    c.Speed = 1.4f; c.RequiredStage = 3; c.XpValue = 7; c.Damage = 10f;
                    break;
                case SpeciesType.Crab:
                    c.Speed = 2.1f; c.RequiredStage = 3; c.XpValue = 9; c.Damage = 14f;
                    break;
                case SpeciesType.MantaRay:
                    c.Speed = 3.0f; c.RequiredStage = 4; c.XpValue = 12; c.Damage = 16f;
                    break;
                case SpeciesType.SeaTurtle:
                    c.Speed = 2.0f; c.RequiredStage = 5; c.XpValue = 16; c.Damage = 18f;
                    break;
                case SpeciesType.Pufferfish:
                    c.Speed = 2.4f; c.RequiredStage = 6; c.XpValue = 20; c.Damage = 22f;
                    break;
                case SpeciesType.Shark:
                    c.Speed = 3.4f; c.RequiredStage = 7; c.XpValue = 35; c.Damage = 32f;
                    break;
            }
            _creatures.Add(c);
        }

        private Vector3 RandomArenaPoint()
        {
            return new Vector3(
                (float)(_rng.NextDouble() * (ArenaLimit * 1.85f) - ArenaLimit * 0.92f),
                0f,
                (float)(_rng.NextDouble() * (ArenaLimit * 1.85f) - ArenaLimit * 0.92f));
        }

        private int NextStageXp() => _stage switch
        {
            1 => 12,
            2 => 30,
            3 => 60,
            4 => 100,
            5 => 150,
            6 => 220,
            7 => 320,
            _ => 320
        };

        private void CheckEvolution()
        {
            int newStage = _stage;
            if (_xp >= 320) newStage = 8;
            else if (_xp >= 220) newStage = 7;
            else if (_xp >= 150) newStage = 6;
            else if (_xp >= 100) newStage = 5;
            else if (_xp >= 60) newStage = 4;
            else if (_xp >= 30) newStage = 3;
            else if (_xp >= 12) newStage = 2;

            if (newStage > _stage)
            {
                _stage = newStage;
                _axolotlScale = 0.65f + (_stage - 1) * 0.24f;
                _maxHp = 100f + (_stage - 1) * 30f + (_hpLevel * 35f);
                _hp = _maxHp;
                _levelUpFlash = 0.65f;

                _choosingMutation = true;
                _joystickActive = false;
                _joystickTouchId = -1;
                _moveInput = Vector2.Zero;
                _isDashing = false;
                if (GraphicsDevice != null)
                {
                    UpdateMutationCardRects(
                        Math.Max(1, GraphicsDevice.Viewport.Width),
                        Math.Max(1, GraphicsDevice.Viewport.Height));
                }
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
            if (GraphicsDevice == null) return;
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

            if (_choosingMutation)
            {
                _swimTimer += dt * 3f;
                HandleMutationTap();
                base.Update(gameTime);
                return;
            }

            _swimTimer += dt * (5f + _stage * 0.6f + (_isDashing ? 5f : 0f));
            UpdateTouchControls();

            if (_dashPressed && !_isDashing && _stamina >= 32f)
            {
                _isDashing = true;
                _dashTimer = 0.25f;
                _stamina -= 32f;
            }
            if (_isDashing)
            {
                _dashTimer -= dt;
                if (_dashTimer <= 0f) _isDashing = false;
            }
            else
            {
                _stamina = Math.Min(100f, _stamina + dt * (28f + _speedLevel * 4f));
            }

            float speedMult = 1f + (_speedLevel * 0.18f);
            float baseSpeed = (4.8f + (_stage * 0.42f)) * speedMult;
            float playerSpeed = _isDashing ? baseSpeed * 2.15f : baseSpeed;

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

            for (int i = 0; i < _bubbles.Count; i++)
            {
                Vector3 b = _bubbles[i];
                b.Y += dt * 0.9f;
                if (b.Y > 4.2f) b.Y = -1.2f;
                _bubbles[i] = b;
            }

            float biteMult = 1f + (_biteLevel * 0.22f);
            float armorMult = (float)Math.Pow(0.86, _hpLevel);

            for (int i = _creatures.Count - 1; i >= 0; i--)
            {
                var c = _creatures[i];
                c.SwimPhase += dt * 5.5f;

                float distToPlayer = Vector3.Distance(c.Position, _axolotlPos);

                if (c.Type == SpeciesType.Shark && _stage < c.RequiredStage && distToPlayer < 9.5f)
                {
                    c.Target = _axolotlPos;
                }
                else if (c.RequiredStage <= _stage && c.Type != SpeciesType.Plankton && c.Type != SpeciesType.Jellyfish && distToPlayer < 4.5f)
                {
                    Vector3 away = Vector3.Normalize(c.Position - _axolotlPos + new Vector3(0.01f, 0, 0.01f));
                    c.Target = c.Position + away * 4.5f;
                }
                else if (Vector3.Distance(c.Position, c.Target) < 1.2f)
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
                        _hp = Math.Min(_maxHp, _hp + 7f + _hpLevel * 2f);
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
                        _knockback = bounce * 9.5f;

                        if (_hp <= 0f)
                        {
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

            Vector3 desiredCam = _axolotlPos + new Vector3(0f, 10.5f + _stage * 1.55f, 9.5f + _stage * 1.4f);
            _camCurrentPos = Vector3.Lerp(_camCurrentPos, desiredCam, MathHelper.Clamp(dt * 5.5f, 0f, 1f));
            _view = Matrix.CreateLookAt(_camCurrentPos, _axolotlPos, Vector3.Up);

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            if (GraphicsDevice == null || _effect == null || _spriteBatch == null || _pixel == null || _circleTex == null || _sphereMesh == null)
                return;

            EnsureProjectionAndLayout();

            float distFromCenter = _axolotlPos.Length() / ArenaLimit;
            Color reefColor = new Color(22, 92, 128);
            Color midColor = new Color(14, 52, 88);
            Color abyssColor = new Color(6, 16, 38);
            Color bg = distFromCenter < 0.5f
                ? Color.Lerp(reefColor, midColor, distFromCenter * 2f)
                : Color.Lerp(midColor, abyssColor, (distFromCenter - 0.5f) * 2f);

            if (_levelUpFlash > 0f) bg = Color.Lerp(bg, Color.LightCyan, _levelUpFlash * 0.65f);
            if (_hurtFlash > 0f) bg = Color.Lerp(bg, Color.DarkRed, _hurtFlash * 0.45f);

            GraphicsDevice.Clear(bg);
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;

            _effect.FogColor = bg.ToVector3();
            _effect.View = _view;
            _effect.Projection = _projection;

            Color floorCol = Color.Lerp(new Color(44, 122, 128), new Color(18, 38, 56), MathHelper.Clamp(distFromCenter, 0f, 1f));
            DrawMesh(_discMesh, new Vector3(0, -1.05f, 0), new Vector3(ArenaLimit * 1.15f, 1f, ArenaLimit * 1.15f), Vector3.Zero, floorCol);

            foreach (var d in _decorations) DrawDecoration(d);
            foreach (var b in _bubbles)
                DrawMesh(_sphereMesh, b, new Vector3(0.11f), Vector3.Zero, new Color(185, 245, 255));
            foreach (var c in _creatures) DrawCreature(c);
            DrawCuteAxolotl();
            DrawHUD();

            base.Draw(gameTime);
        }

        private void DrawDecoration(Decoration d)
        {
            if (Vector3.DistanceSquared(d.Position, _axolotlPos) > 1600f) return;

            float s = d.Scale;
            switch (d.Type)
            {
                case DecorType.Rock:
                    DrawMesh(_sphereMesh, d.Position + new Vector3(0, 0.22f * s, 0), new Vector3(0.75f * s, 0.4f * s, 0.62f * s), new Vector3(0, d.Rotation, 0), new Color(68, 94, 110));
                    DrawMesh(_sphereMesh, d.Position + new Vector3(0.28f * s, 0.42f * s, -0.1f * s), new Vector3(0.45f * s, 0.3f * s, 0.4f * s), new Vector3(0, d.Rotation + 0.5f, 0), new Color(92, 118, 134));
                    break;
                case DecorType.Coral:
                    DrawMesh(_sphereMesh, d.Position + new Vector3(0, 0.14f * s, 0), new Vector3(0.35f * s, 0.22f * s, 0.35f * s), new Vector3(0, d.Rotation, 0), d.PrimaryColor);
                    DrawMesh(_coneMesh, d.Position + new Vector3(0, 0.44f * s, 0), new Vector3(0.18f * s, 0.68f * s, 0.18f * s), new Vector3(0, d.Rotation, 0.08f), d.PrimaryColor);
                    DrawMesh(_coneMesh, d.Position + new Vector3(0.26f * s, 0.4f * s, 0.1f * s), new Vector3(0.14f * s, 0.52f * s, 0.14f * s), new Vector3(0.15f, d.Rotation + 0.4f, -0.45f), d.SecondaryColor);
                    DrawMesh(_coneMesh, d.Position + new Vector3(-0.24f * s, 0.36f * s, -0.12f * s), new Vector3(0.14f * s, 0.46f * s, 0.14f * s), new Vector3(-0.15f, d.Rotation - 0.3f, 0.42f), d.SecondaryColor);
                    break;
                case DecorType.Seaweed:
                    for (int seg = 0; seg < 4; seg++)
                    {
                        float sway = (float)Math.Sin(_swimTimer * 0.4f + d.Phase + seg * 0.6f) * (0.14f * (seg + 1) * s);
                        Color col = (seg % 2 == 0) ? d.PrimaryColor : d.SecondaryColor;
                        DrawMesh(_capsuleMesh,
                            d.Position + new Vector3(sway, (0.24f + seg * 0.38f) * s, sway * 0.4f),
                            new Vector3(0.15f * s, 0.32f * s, 0.08f * s),
                            new Vector3(0, d.Rotation, sway * 0.32f),
                            col);
                    }
                    break;
                case DecorType.Anemone:
                    float pulse = 1f + (float)Math.Sin(_swimTimer * 0.8f + d.Phase) * 0.12f;
                    DrawMesh(_sphereMesh, d.Position + new Vector3(0, 0.12f * s, 0), new Vector3(0.42f * s, 0.22f * s, 0.42f * s), Vector3.Zero, d.PrimaryColor);
                    for (int t = 0; t < 5; t++)
                    {
                        float ang = d.Rotation + t * (MathHelper.TwoPi / 5f);
                        Vector3 off = new Vector3((float)Math.Cos(ang) * 0.24f * s, 0.38f * s * pulse, (float)Math.Sin(ang) * 0.24f * s);
                        DrawMesh(_coneMesh, d.Position + off, new Vector3(0.09f * s, 0.4f * s * pulse, 0.09f * s), new Vector3(0, -ang, 0.3f), d.SecondaryColor);
                    }
                    break;
                case DecorType.Vent:
                    DrawMesh(_coneMesh, d.Position + new Vector3(0, 0.7f * s, 0), new Vector3(0.95f * s, 1.5f * s, 0.95f * s), Vector3.Zero, d.PrimaryColor);
                    DrawMesh(_sphereMesh, d.Position + new Vector3(0, 1.4f * s, 0), new Vector3(0.28f * s, 0.22f * s, 0.28f * s), Vector3.Zero, d.SecondaryColor);
                    break;
            }
        }

        private void DrawCuteAxolotl()
        {
            Color bodyColor = _stage switch
            {
                1 => new Color(255, 225, 115), // Baby Golden
                2 => new Color(255, 210, 75),  // Bright Gold
                3 => new Color(255, 195, 45),  // Sunlit Gold
                4 => new Color(255, 225, 90),  // Shimmering Gold
                5 => new Color(255, 185, 55),  // Amber Gold
                6 => new Color(255, 235, 130), // Champagne Gold
                7 => new Color(255, 200, 30),  // Royal Gold
                _ => new Color(255, 248, 170)  // 24K Cosmic Gold
            };
            Color bellyColor = Color.Lerp(bodyColor, Color.White, 0.45f);
            Color gillColor = _stage switch
            {
                4 => new Color(255, 140, 30),
                5 => new Color(255, 100, 60),
                6 => new Color(255, 165, 40),
                7 => new Color(255, 85, 120),
                8 => new Color(255, 255, 210),
                _ => new Color(255, 130, 35)
            };

            // Gentle metallic gold shimmer
            float shimmer = 0.5f + 0.5f * (float)Math.Sin(_swimTimer * 2.5f);
            bodyColor = Color.Lerp(bodyColor, new Color(255, 255, 210), shimmer * 0.28f);

            // Boost specular shine so the light glints off her curves
            _effect.SpecularPower = 10f;
            _effect.SpecularColor = new Vector3(1.0f, 0.9f, 0.45f);

            float s = _axolotlScale;
            float sway = (float)Math.Sin(_swimTimer) * 0.22f;
            float gillFlutter = (float)Math.Sin(_swimTimer * 1.4f) * 0.06f;

            Vector3 fwd = new Vector3((float)Math.Sin(_axolotlRotation), 0, (float)Math.Cos(_axolotlRotation));
            Vector3 right = new Vector3((float)Math.Cos(_axolotlRotation), 0, -(float)Math.Sin(_axolotlRotation));
            Vector3 up = Vector3.Up;

            DrawMesh(_capsuleMesh, _axolotlPos, new Vector3(0.46f, 0.56f, 0.38f) * s, new Vector3(MathHelper.PiOver2, _axolotlRotation, 0), bodyColor);
            DrawMesh(_sphereMesh, _axolotlPos - up * (0.14f * s), new Vector3(0.38f, 0.24f, 0.58f) * s, new Vector3(0, _axolotlRotation, 0), bellyColor);

            float legSwing = (float)Math.Sin(_swimTimer * 1.2f) * 0.14f;
            DrawMesh(_capsuleMesh, _axolotlPos + right * (0.42f * s) + fwd * (0.22f + legSwing) * s - up * (0.16f * s), new Vector3(0.14f, 0.22f, 0.14f) * s, new Vector3(0, _axolotlRotation, -MathHelper.PiOver2 + 0.3f), bodyColor);
            DrawMesh(_capsuleMesh, _axolotlPos - right * (0.42f * s) + fwd * (0.22f - legSwing) * s - up * (0.16f * s), new Vector3(0.14f, 0.22f, 0.14f) * s, new Vector3(0, _axolotlRotation, MathHelper.PiOver2 - 0.3f), bodyColor);
            DrawMesh(_capsuleMesh, _axolotlPos + right * (0.42f * s) - fwd * (0.28f - legSwing) * s - up * (0.16f * s), new Vector3(0.14f, 0.22f, 0.14f) * s, new Vector3(0, _axolotlRotation, -MathHelper.PiOver2 + 0.3f), bodyColor);
            DrawMesh(_capsuleMesh, _axolotlPos - right * (0.42f * s) - fwd * (0.28f + legSwing) * s - up * (0.16f * s), new Vector3(0.14f, 0.22f, 0.14f) * s, new Vector3(0, _axolotlRotation, MathHelper.PiOver2 - 0.3f), bodyColor);

            Vector3 headPos = _axolotlPos + fwd * (0.72f * s) + up * (0.08f * s);
            DrawMesh(_sphereMesh, headPos, new Vector3(0.58f, 0.42f, 0.48f) * s, new Vector3(0, _axolotlRotation, 0), bodyColor);

            Vector3 eyeL = headPos + right * (0.32f * s) + fwd * (0.32f * s) + up * (0.12f * s);
            Vector3 eyeR = headPos - right * (0.32f * s) + fwd * (0.32f * s) + up * (0.12f * s);
            DrawMesh(_sphereMesh, eyeL, new Vector3(0.11f) * s, Vector3.Zero, Color.Black);
            DrawMesh(_sphereMesh, eyeR, new Vector3(0.11f) * s, Vector3.Zero, Color.Black);
            DrawMesh(_sphereMesh, eyeL + up * (0.045f * s) + fwd * (0.06f * s), new Vector3(0.042f) * s, Vector3.Zero, Color.White);
            DrawMesh(_sphereMesh, eyeR + up * (0.045f * s) + fwd * (0.06f * s), new Vector3(0.042f) * s, Vector3.Zero, Color.White);

            DrawMesh(_sphereMesh, headPos + right * (0.36f * s) + fwd * (0.28f * s) - up * (0.08f * s), new Vector3(0.09f, 0.055f, 0.05f) * s, new Vector3(0, _axolotlRotation, 0), new Color(255, 130, 120));
            DrawMesh(_sphereMesh, headPos - right * (0.36f * s) + fwd * (0.28f * s) - up * (0.08f * s), new Vector3(0.09f, 0.055f, 0.05f) * s, new Vector3(0, _axolotlRotation, 0), new Color(255, 130, 120));

            for (int g = -1; g <= 1; g++)
            {
                Vector3 gOffset = up * (g * 0.16f * s) - fwd * (0.08f * s);
                float len = (0.44f - Math.Abs(g) * 0.08f) * s;
                float tilt = g * 0.35f;
                DrawMesh(_coneMesh, headPos + right * (0.62f * s + gillFlutter) + gOffset, new Vector3(0.09f * s, len, 0.09f * s), new Vector3(0, _axolotlRotation, -MathHelper.PiOver2 + tilt), gillColor);
                DrawMesh(_coneMesh, headPos - right * (0.62f * s + gillFlutter) + gOffset, new Vector3(0.09f * s, len, 0.09f * s), new Vector3(0, _axolotlRotation, MathHelper.PiOver2 - tilt), gillColor);
            }

            Vector3 tailPos = _axolotlPos - fwd * (0.88f * s) + right * (sway * s);
            DrawMesh(_coneMesh, tailPos, new Vector3(0.24f, 0.92f, 0.28f) * s, new Vector3(-MathHelper.PiOver2, _axolotlRotation + sway, 0), bodyColor);
            DrawMesh(_sphereMesh, tailPos + up * (0.12f * s), new Vector3(0.06f, 0.28f, 0.56f) * s, new Vector3(0, _axolotlRotation + sway, 0), gillColor);

            // Orbiting sparkly gold dust
            for (int i = 0; i < 6; i++)
            {
                float ang = _swimTimer * 1.1f + i * (MathHelper.TwoPi / 6f);
                float dist = (0.95f + 0.18f * (float)Math.Sin(_swimTimer * 2.0f + i)) * s;
                float bob = (float)Math.Sin(_swimTimer * 3.0f + i * 1.7f) * 0.28f * s;
                Vector3 sparkPos = _axolotlPos + new Vector3((float)Math.Cos(ang) * dist, 0.25f * s + bob, (float)Math.Sin(ang) * dist);
                float twinkle = (0.04f + 0.045f * Math.Abs((float)Math.Sin(_swimTimer * 4.5f + i * 2.1f))) * s;
                Color sparkCol = (i % 2 == 0) ? new Color(255, 240, 110) : Color.White;
                DrawMesh(_sphereMesh, sparkPos, new Vector3(twinkle), Vector3.Zero, sparkCol);
            }

            // Reset specular shine for the rest of the reef
            _effect.SpecularPower = 28f;
            _effect.SpecularColor = new Vector3(0.4f, 0.5f, 0.55f);
        }

        private void DrawCreature(Creature c)
        {
            if (Vector3.DistanceSquared(c.Position, _axolotlPos) > 1600f) return;

            float wiggle = (float)Math.Sin(c.SwimPhase) * 0.18f;
            Vector3 fwd = new Vector3((float)Math.Sin(c.Rotation), 0, (float)Math.Cos(c.Rotation));

            switch (c.Type)
            {
                case SpeciesType.Plankton:
                    DrawMesh(_sphereMesh, c.Position + new Vector3(0, wiggle * 0.25f, 0), new Vector3(0.14f), Vector3.Zero, Color.LimeGreen);
                    break;
                case SpeciesType.Shrimp:
                    DrawMesh(_capsuleMesh, c.Position, new Vector3(0.14f, 0.24f, 0.14f), new Vector3(MathHelper.PiOver2, c.Rotation + wiggle, 0), Color.Coral);
                    DrawMesh(_coneMesh, c.Position - fwd * 0.26f, new Vector3(0.12f, 0.22f, 0.1f), new Vector3(-MathHelper.PiOver2, c.Rotation + wiggle, 0), Color.OrangeRed);
                    break;
                case SpeciesType.Clownfish:
                    DrawMesh(_sphereMesh, c.Position, new Vector3(0.18f, 0.22f, 0.34f), new Vector3(0, c.Rotation, 0), new Color(255, 115, 30));
                    DrawMesh(_sphereMesh, c.Position, new Vector3(0.19f, 0.23f, 0.08f), new Vector3(0, c.Rotation, 0), Color.White);
                    DrawMesh(_coneMesh, c.Position - fwd * 0.35f, new Vector3(0.08f, 0.26f, 0.2f), new Vector3(MathHelper.PiOver2, c.Rotation + wiggle, 0), new Color(255, 115, 30));
                    break;
                case SpeciesType.Goldfish:
                    DrawMesh(_sphereMesh, c.Position, new Vector3(0.21f, 0.26f, 0.36f), new Vector3(0, c.Rotation, 0), Color.Gold);
                    DrawMesh(_coneMesh, c.Position - fwd * 0.38f, new Vector3(0.08f, 0.34f, 0.24f), new Vector3(MathHelper.PiOver2, c.Rotation + wiggle, 0), Color.Orange);
                    break;
                case SpeciesType.Jellyfish:
                    float bellPulse = 1f + (float)Math.Sin(c.SwimPhase * 0.6f) * 0.16f;
                    DrawMesh(_sphereMesh, c.Position + new Vector3(0, 0.35f, 0), new Vector3(0.36f * bellPulse, 0.28f / bellPulse, 0.36f * bellPulse), Vector3.Zero, new Color(180, 140, 255));
                    DrawMesh(_coneMesh, c.Position - new Vector3(0, 0.08f, 0), new Vector3(0.16f, 0.65f, 0.16f), Vector3.Zero, new Color(130, 240, 255));
                    break;
                case SpeciesType.Crab:
                    DrawMesh(_sphereMesh, c.Position, new Vector3(0.45f, 0.22f, 0.35f), new Vector3(0, c.Rotation, 0), Color.SteelBlue);
                    DrawMesh(_sphereMesh, c.Position + fwd * 0.32f, new Vector3(0.52f, 0.14f, 0.15f), new Vector3(0, c.Rotation, 0), Color.DeepSkyBlue);
                    break;
                case SpeciesType.MantaRay:
                    float flap = (float)Math.Sin(c.SwimPhase * 0.7f) * 0.2f;
                    DrawMesh(_sphereMesh, c.Position, new Vector3(0.95f, 0.12f, 0.55f), new Vector3(0, c.Rotation, flap * 0.3f), new Color(45, 78, 120));
                    DrawMesh(_coneMesh, c.Position - fwd * 0.85f, new Vector3(0.08f, 1.1f, 0.08f), new Vector3(-MathHelper.PiOver2, c.Rotation, 0), new Color(35, 62, 95));
                    break;
                case SpeciesType.SeaTurtle:
                    DrawMesh(_sphereMesh, c.Position, new Vector3(0.52f, 0.28f, 0.64f), new Vector3(0, c.Rotation, 0), new Color(46, 125, 80));
                    DrawMesh(_sphereMesh, c.Position + fwd * 0.68f, new Vector3(0.22f, 0.18f, 0.26f), new Vector3(0, c.Rotation, 0), new Color(80, 170, 105));
                    DrawMesh(_sphereMesh, c.Position, new Vector3(1.1f, 0.08f, 0.24f), new Vector3(0, c.Rotation, wiggle * 0.6f), new Color(75, 165, 100));
                    break;
                case SpeciesType.Pufferfish:
                    float puff = 1f + (float)Math.Sin(c.SwimPhase * 0.5f) * 0.12f;
                    DrawMesh(_sphereMesh, c.Position, new Vector3(0.45f * puff), Vector3.Zero, Color.MediumPurple);
                    DrawMesh(_coneMesh, c.Position + new Vector3(0, 0.46f * puff, 0), new Vector3(0.12f, 0.26f, 0.12f), Vector3.Zero, Color.Plum);
                    break;
                case SpeciesType.Shark:
                    Color sharkCol = _stage >= 7 ? new Color(175, 130, 175) : new Color(58, 72, 92);
                    DrawMesh(_capsuleMesh, c.Position, new Vector3(0.48f, 0.96f, 0.44f), new Vector3(MathHelper.PiOver2, c.Rotation, 0), sharkCol);
                    DrawMesh(_coneMesh, c.Position + new Vector3(0, 0.64f, 0), new Vector3(0.12f, 0.66f, 0.34f), new Vector3(0, c.Rotation, 0), sharkCol);
                    DrawMesh(_coneMesh, c.Position - fwd * 1.25f, new Vector3(0.14f, 0.68f, 0.38f), new Vector3(MathHelper.PiOver2, c.Rotation + wiggle, 0), sharkCol);
                    break;
            }
        }

        private void DrawMutationCard(Rectangle r, Color accent, int level, int iconType)
        {
            _spriteBatch.Draw(_pixel, r, new Color(15, 28, 46, 235));
            _spriteBatch.Draw(_pixel, new Rectangle(r.X, r.Y, r.Width, 6), accent);
            _spriteBatch.Draw(_pixel, new Rectangle(r.X, r.Bottom - 6, r.Width, 6), accent);
            _spriteBatch.Draw(_pixel, new Rectangle(r.X, r.Y, 6, r.Height), accent);
            _spriteBatch.Draw(_pixel, new Rectangle(r.Right - 6, r.Y, 6, r.Height), accent);

            int cx = r.Center.X;
            int cy = r.Center.Y - 12;

            _spriteBatch.Draw(_circleTex, new Rectangle(cx - 46, cy - 46, 92, 92), accent * 0.22f);

            if (iconType == 0)
            {
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 22, cy - 16, 28, 10), accent);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 8, cy - 4, 30, 10), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 22, cy + 8, 28, 10), accent);
            }
            else if (iconType == 1)
            {
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 24, cy - 22, 48, 14), accent);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 20, cy - 8, 10, 10), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 5, cy - 8, 10, 10), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(cx + 10, cy - 8, 10, 10), Color.White);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 24, cy + 10, 48, 14), accent);
            }
            else
            {
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 10, cy - 28, 20, 56), accent);
                _spriteBatch.Draw(_pixel, new Rectangle(cx - 28, cy - 10, 56, 20), accent);
            }

            int pipStart = cx - 44;
            for (int i = 0; i < 4; i++)
            {
                Color pipCol = (i < level) ? accent : Color.White * 0.2f;
                _spriteBatch.Draw(_pixel, new Rectangle(pipStart + i * 24, r.Bottom - 36, 16, 12), pipCol);
            }
        }

        private void DrawHUD()
        {
            _spriteBatch.Begin();

            int w = GraphicsDevice.Viewport.Width;
            int h = GraphicsDevice.Viewport.Height;

            int barW = Math.Max(120, Math.Min(420, w - 160));
            int barH = 20;
            int barX = (w - barW) / 2;
            int barY = 20;
            float progress = _stage >= 8 ? 1f : MathHelper.Clamp((float)_xp / NextStageXp(), 0f, 1f);
            Color fillCol = _stage switch
            {
                1 => new Color(255, 225, 115),
                2 => new Color(255, 210, 75),
                3 => new Color(255, 195, 45),
                4 => new Color(255, 225, 90),
                5 => new Color(255, 185, 55),
                6 => new Color(255, 235, 130),
                7 => new Color(255, 200, 30),
                _ => new Color(255, 248, 170)
            };
            _spriteBatch.Draw(_pixel, new Rectangle(barX - 4, barY - 4, barW + 8, barH + 8), Color.Black * 0.55f);
            _spriteBatch.Draw(_pixel, new Rectangle(barX, barY, (int)(barW * progress), barH), fillCol);

            for (int i = 1; i <= 8; i++)
            {
                Color pip = i <= _stage ? Color.White : Color.White * 0.24f;
                _spriteBatch.Draw(_pixel, new Rectangle(barX + (i - 1) * 22, barY + barH + 8, 14, 8), pip);
            }

            int hpW = 180;
            float hpPct = MathHelper.Clamp(_hp / _maxHp, 0f, 1f);
            _spriteBatch.Draw(_pixel, new Rectangle(24, 20, hpW + 6, 18), Color.Black * 0.55f);
            _spriteBatch.Draw(_pixel, new Rectangle(27, 23, (int)(hpW * hpPct), 12), Color.Lerp(Color.Red, Color.LimeGreen, hpPct));

            float stPct = MathHelper.Clamp(_stamina / 100f, 0f, 1f);
            _spriteBatch.Draw(_pixel, new Rectangle(w - hpW - 30, 20, hpW + 6, 18), Color.Black * 0.55f);
            _spriteBatch.Draw(_pixel, new Rectangle(w - hpW - 27, 23, (int)(hpW * stPct), 12), Color.DeepSkyBlue);

            if (_choosingMutation)
            {
                _spriteBatch.Draw(_pixel, new Rectangle(0, 0, w, h), Color.Black * 0.6f);
                DrawMutationCard(_cardSpeedRect, Color.DeepSkyBlue, _speedLevel, 0);
                DrawMutationCard(_cardBiteRect, Color.HotPink, _biteLevel, 1);
                DrawMutationCard(_cardHpRect, Color.LimeGreen, _hpLevel, 2);
            }
            else
            {
                Vector2 baseCenter = _joystickActive ? _joystickOrigin : new Vector2(150, h - 150);
                Vector2 knobCenter = _joystickActive ? _joystickKnob : baseCenter;
                int baseSize = (int)(JoystickRadius * 2f);
                int knobSize = 72;
                _spriteBatch.Draw(_circleTex, new Rectangle((int)(baseCenter.X - baseSize / 2f), (int)(baseCenter.Y - baseSize / 2f), baseSize, baseSize), Color.White * (_joystickActive ? 0.35f : 0.18f));
                _spriteBatch.Draw(_circleTex, new Rectangle((int)(knobCenter.X - knobSize / 2f), (int)(knobCenter.Y - knobSize / 2f), knobSize, knobSize), new Color(255, 225, 115) * (_joystickActive ? 0.86f : 0.47f));

                int dashSize = 136;
                Vector2 dashCenter = new Vector2(w - 135, h - 135);
                Color dashCol = _stamina >= 32f ? new Color(255, 220, 95) * (_dashPressed ? 0.9f : 0.65f) : new Color(120, 120, 120) * 0.35f;
                _spriteBatch.Draw(_circleTex, new Rectangle((int)(dashCenter.X - dashSize / 2f), (int)(dashCenter.Y - dashSize / 2f), dashSize, dashSize), dashCol);
            }

            _spriteBatch.End();
        }

        private void DrawMesh(ProceduralMesh mesh, Vector3 position, Vector3 scale, Vector3 rotation, Color tint)
        {
            if (_effect == null || mesh == null || mesh.Vertices == null || mesh.Indices == null) return;

            _effect.World = Matrix.CreateScale(scale)
                * Matrix.CreateRotationX(rotation.X)
                * Matrix.CreateRotationZ(rotation.Z)
                * Matrix.CreateRotationY(rotation.Y)
                * Matrix.CreateTranslation(position);
            _effect.DiffuseColor = tint.ToVector3();

            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                GraphicsDevice.DrawUserIndexedPrimitives(
                    PrimitiveType.TriangleList,
                    mesh.Vertices, 0, mesh.Vertices.Length,
                    mesh.Indices, 0, mesh.Indices.Length / 3);
            }
        }

        private ProceduralMesh BuildSphereMesh(int stacks, int slices)
        {
            var verts = new List<VertexPositionNormalColor>();
            var inds = new List<short>();

            for (int i = 0; i <= stacks; i++)
            {
                float phi = MathHelper.Pi * i / stacks;
                float sinPhi = (float)Math.Sin(phi);
                float cosPhi = (float)Math.Cos(phi);

                for (int j = 0; j <= slices; j++)
                {
                    float theta = MathHelper.TwoPi * j / slices;
                    float x = sinPhi * (float)Math.Cos(theta);
                    float y = cosPhi;
                    float z = sinPhi * (float)Math.Sin(theta);
                    Vector3 n = new Vector3(x, y, z);
                    verts.Add(new VertexPositionNormalColor(n, n, Color.White));
                }
            }

            int stride = slices + 1;
            for (int i = 0; i < stacks; i++)
            {
                for (int j = 0; j < slices; j++)
                {
                    short a = (short)(i * stride + j);
                    short b = (short)(a + stride);
                    inds.Add(a); inds.Add(b); inds.Add((short)(a + 1));
                    inds.Add(b); inds.Add((short)(b + 1)); inds.Add((short)(a + 1));
                }
            }
            return new ProceduralMesh { Vertices = verts.ToArray(), Indices = inds.ToArray() };
        }

        private ProceduralMesh BuildCapsuleMesh(int stacks, int slices, float halfHeight, float radius)
        {
            var verts = new List<VertexPositionNormalColor>();
            var inds = new List<short>();

            for (int i = 0; i <= stacks; i++)
            {
                float phi = MathHelper.Pi * i / stacks;
                float sinPhi = (float)Math.Sin(phi);
                float cosPhi = (float)Math.Cos(phi);
                float yOff = cosPhi >= 0 ? halfHeight * 0.5f : -halfHeight * 0.5f;

                for (int j = 0; j <= slices; j++)
                {
                    float theta = MathHelper.TwoPi * j / slices;
                    float nx = sinPhi * (float)Math.Cos(theta);
                    float ny = cosPhi;
                    float nz = sinPhi * (float)Math.Sin(theta);
                    Vector3 pos = new Vector3(nx * radius, ny * radius + yOff, nz * radius);
                    verts.Add(new VertexPositionNormalColor(pos, new Vector3(nx, ny, nz), Color.White));
                }
            }

            int stride = slices + 1;
            for (int i = 0; i < stacks; i++)
            {
                for (int j = 0; j < slices; j++)
                {
                    short a = (short)(i * stride + j);
                    short b = (short)(a + stride);
                    inds.Add(a); inds.Add(b); inds.Add((short)(a + 1));
                    inds.Add(b); inds.Add((short)(b + 1)); inds.Add((short)(a + 1));
                }
            }
            return new ProceduralMesh { Vertices = verts.ToArray(), Indices = inds.ToArray() };
        }

        private ProceduralMesh BuildConeMesh(int slices)
        {
            var verts = new List<VertexPositionNormalColor>();
            var inds = new List<short>();

            verts.Add(new VertexPositionNormalColor(new Vector3(0, 0.5f, 0), Vector3.Up, Color.White));
            verts.Add(new VertexPositionNormalColor(new Vector3(0, -0.5f, 0), Vector3.Down, Color.White));

            for (int j = 0; j <= slices; j++)
            {
                float theta = MathHelper.TwoPi * j / slices;
                float x = (float)Math.Cos(theta);
                float z = (float)Math.Sin(theta);
                Vector3 n = Vector3.Normalize(new Vector3(x, 0.5f, z));
                verts.Add(new VertexPositionNormalColor(new Vector3(x * 0.5f, -0.5f, z * 0.5f), n, Color.White));
            }

            for (int j = 0; j < slices; j++)
            {
                short rimA = (short)(2 + j);
                short rimB = (short)(2 + j + 1);
                inds.Add(0); inds.Add(rimA); inds.Add(rimB);
                inds.Add(1); inds.Add(rimB); inds.Add(rimA);
            }
            return new ProceduralMesh { Vertices = verts.ToArray(), Indices = inds.ToArray() };
        }

        private ProceduralMesh BuildDiscMesh(int slices)
        {
            var verts = new List<VertexPositionNormalColor>();
            var inds = new List<short>();

            verts.Add(new VertexPositionNormalColor(Vector3.Zero, Vector3.Up, Color.White));
            for (int j = 0; j <= slices; j++)
            {
                float theta = MathHelper.TwoPi * j / slices;
                verts.Add(new VertexPositionNormalColor(new Vector3((float)Math.Cos(theta), 0, (float)Math.Sin(theta)), Vector3.Up, Color.White));
            }

            for (int j = 0; j < slices; j++)
            {
                inds.Add(0);
                inds.Add((short)(1 + j));
                inds.Add((short)(1 + j + 1));
            }
            return new ProceduralMesh { Vertices = verts.ToArray(), Indices = inds.ToArray() };
        }
    }
}

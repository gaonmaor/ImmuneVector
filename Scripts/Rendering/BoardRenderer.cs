using System;
using System.Collections.Generic;
using Godot;
using ImmuneVector.Core;
using ImmuneVector.Persistence;

namespace ImmuneVector.Rendering
{
    public sealed class ShockwaveEffect
    {
        public Vector2 GridCenter;
        public float Elapsed;
        public float Duration;
        public float MaxRadiusCells;
        public Color Color;
    }

    public sealed class FloatingCallout
    {
        public Vector2 GridPos;
        public string Text = string.Empty;
        public Color Color;
        public float Elapsed;
        public float Duration = 1.35f;
    }

    public sealed class BioParticle
    {
        public Vector2 GridPos;
        public Vector2 GridVel;
        public Color Color;
        public float Size;
        public float Elapsed;
        public float Duration;
    }

    public sealed class AmbientMote
    {
        public Vector2 NormPos;
        public Vector2 NormVel;
        public float Radius;
        public float Alpha;
        public Color Color;
    }

    /// <summary>
    /// Renders the 120x100 dark-field microscope slide via a dirty-updated RGBA8 ImageTexture + custom shader,
    /// topped with large articulated bioluminescent virus anatomies, danger telegraphs, and a crystal-clear
    /// Kill-Spotlight freeze overlay that highlights the exact killer and impact point.
    /// </summary>
    public partial class BoardRenderer : Node2D
    {
        private GameSimulation? _sim;
        private Rect2 _arenaRect = new Rect2(100, 40, 840, 700);

        private Image? _maskImage;
        private ImageTexture? _maskTexture;
        private byte[] _maskBytes = Array.Empty<byte>();
        private Sprite2D? _boardSprite;
        private ShaderMaterial? _boardMaterial;
        private WorldEnvironment? _worldEnv;
        private Font _labelFont = ThemeDB.FallbackFont;
        private GraphicsQuality _quality = GraphicsQuality.High;

        private readonly List<ShockwaveEffect> _shockwaves = new List<ShockwaveEffect>();
        private readonly List<FloatingCallout> _callouts = new List<FloatingCallout>();
        private readonly List<BioParticle> _particles = new List<BioParticle>();
        private readonly List<AmbientMote> _motes = new List<AmbientMote>();
        private readonly Random _rng = new Random(901);

        private float _timeSec;
        private float _shakeIntensity;
        private Vector2 _shakeOffset;
        private float _screenFlashAlpha;
        private Color _screenFlashColor = Colors.White;
        private float _trailSparkAccum;
        private float _cutWaveAge = 9.0f;
        private Vector2 _cutWaveOrigin = new Vector2(0.5f, 0.5f);
        private float _cutWaveCaut;

        private static readonly (Color Primary, Color Secondary, Color Infected)[] SectorPalettes =
        {
            (new Color(0.86f, 0.22f, 0.34f), new Color(1.0f, 0.72f, 0.28f), new Color(0.28f, 0.05f, 0.28f)),
            (new Color(0.10f, 0.78f, 0.76f), new Color(0.54f, 0.96f, 0.88f), new Color(0.16f, 0.07f, 0.34f)),
            (new Color(0.18f, 0.48f, 0.96f), new Color(1.0f, 0.82f, 0.32f), new Color(0.22f, 0.04f, 0.32f)),
            (new Color(0.16f, 0.84f, 0.48f), new Color(0.76f, 0.44f, 1.0f), new Color(0.24f, 0.06f, 0.30f)),
            (new Color(0.92f, 0.64f, 0.20f), new Color(1.0f, 0.94f, 0.76f), new Color(0.28f, 0.08f, 0.20f)),
            (new Color(0.95f, 0.16f, 0.32f), new Color(1.0f, 0.85f, 0.35f), new Color(0.32f, 0.04f, 0.18f))
        };

        public void Initialize(GameSimulation sim)
        {
            _sim = sim;
            _labelFont = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            int w = sim.Board.Width;
            int h = sim.Board.Height;
            _maskBytes = new byte[w * h * 4];
            _maskImage = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
            _maskTexture = ImageTexture.CreateFromImage(_maskImage);

            var shader = GD.Load<Shader>("res://Shaders/darkfield_board.gdshader");
            _boardMaterial = new ShaderMaterial { Shader = shader };
            _boardMaterial.SetShaderParameter("mask_tex", _maskTexture);
            _boardMaterial.SetShaderParameter("grid_size", new Vector2(w, h));

            _boardSprite = new Sprite2D
            {
                Centered = false,
                Texture = _maskTexture,
                Material = _boardMaterial,
                TextureFilter = TextureFilterEnum.Nearest,
                ZIndex = -1,
                ShowBehindParent = true
            };
            AddChild(_boardSprite);

            _motes.Clear();
            for (int i = 0; i < 28; i++)
            {
                _motes.Add(new AmbientMote
                {
                    NormPos = new Vector2((float)_rng.NextDouble(), (float)_rng.NextDouble()),
                    NormVel = new Vector2(((float)_rng.NextDouble() - 0.5f) * 0.018f, ((float)_rng.NextDouble() - 0.5f) * 0.018f),
                    Radius = 2.5f + (float)_rng.NextDouble() * 8.0f,
                    Alpha = 0.05f + (float)_rng.NextDouble() * 0.09f,
                    Color = i % 3 == 0 ? new Color(0.28f, 0.88f, 1.0f) : new Color(0.72f, 0.32f, 0.96f)
                });
            }

            ApplySectorPalette(sim.StageNumber);
            SetupHdrEnvironment();
            UploadMaskIfDirty();
        }

        private void SetupHdrEnvironment()
        {
            // Selective Softlight HDR Bloom (Wyrm-Morph style; safe on Forward+ & Desktop GLES3, bypassed on Low/Med or Web)
            if (OperatingSystem.IsBrowser() || OS.HasFeature("web")) return;
            var env = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Canvas,
                GlowEnabled = false,
                GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
                GlowHdrThreshold = 1.15f,
                GlowIntensity = 0.65f,
                GlowStrength = 0.85f,
                GlowBloom = 0.14f
            };
            _worldEnv = new WorldEnvironment { Environment = env };
            AddChild(_worldEnv);
        }

        public void SetQuality(GraphicsQuality quality)
        {
            _quality = quality;
            if (_worldEnv?.Environment != null)
            {
                bool enableBloom = quality >= GraphicsQuality.High;
                _worldEnv.Environment.GlowEnabled = enableBloom;
                _worldEnv.Environment.GlowIntensity = quality == GraphicsQuality.Ultra ? 0.80f : 0.55f;
            }
        }

        public void ApplySectorPalette(int stageNumber)
        {
            if (_boardMaterial == null) return;
            int idx = Math.Max(0, stageNumber - 1) % SectorPalettes.Length;
            var pal = SectorPalettes[idx];
            _boardMaterial.SetShaderParameter("biome_id", idx);
            _boardMaterial.SetShaderParameter("tissue_primary", new Vector3(pal.Primary.R, pal.Primary.G, pal.Primary.B));
            _boardMaterial.SetShaderParameter("tissue_secondary", new Vector3(pal.Secondary.R, pal.Secondary.G, pal.Secondary.B));
            _boardMaterial.SetShaderParameter("infected_tint", new Vector3(pal.Infected.R, pal.Infected.G, pal.Infected.B));
        }

        public void SetArenaRect(Rect2 rect)
        {
            _arenaRect = rect;
            UpdateSpriteTransform();
            QueueRedraw();
        }

        public void TriggerEventFx(SimEvent ev)
        {
            Vector2 gp = new Vector2(ev.Position.X, ev.Position.Y);
            switch (ev.Kind)
            {
                case "cauterize_cut":
                    _cutWaveAge = 0f;
                    _cutWaveOrigin = new Vector2(gp.X / MathF.Max(1f, _sim?.Board.Width ?? 120), gp.Y / MathF.Max(1f, _sim?.Board.Height ?? 100));
                    _cutWaveCaut = 1.0f;
                    _shakeIntensity = MathF.Max(_shakeIntensity, 9.5f);
                    _screenFlashAlpha = 0.24f;
                    _screenFlashColor = new Color(1.0f, 0.88f, 0.42f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.65f,
                        MaxRadiusCells = 38f,
                        Color = new Color(1.0f, 0.86f, 0.36f, 0.96f)
                    });
                    SpawnBurst(gp, 28, new Color(1.0f, 0.88f, 0.42f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.94f, 0.48f));
                    break;

                case "healing_cut":
                    _cutWaveAge = 0f;
                    _cutWaveOrigin = new Vector2(gp.X / MathF.Max(1f, _sim?.Board.Width ?? 120), gp.Y / MathF.Max(1f, _sim?.Board.Height ?? 100));
                    _cutWaveCaut = 0.0f;
                    _shakeIntensity = MathF.Max(_shakeIntensity, 3.0f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.38f,
                        MaxRadiusCells = 15f,
                        Color = new Color(0.28f, 0.95f, 0.92f, 0.78f)
                    });
                    AddCallout(gp, ev.Label, new Color(0.45f, 0.98f, 0.94f));
                    break;

                case "bio_reaction":
                case "apex_splice":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 10.5f);
                    _screenFlashAlpha = 0.26f;
                    _screenFlashColor = new Color(0.75f, 0.45f, 1.0f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.78f,
                        MaxRadiusCells = 54f,
                        Color = new Color(0.92f, 0.62f, 1.0f, 0.98f)
                    });
                    SpawnBurst(gp, 34, new Color(1.0f, 0.86f, 0.36f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.92f, 0.48f));
                    break;

                case "mythic_core":
                case "twin_sever":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 12.0f);
                    _screenFlashAlpha = 0.30f;
                    _screenFlashColor = new Color(1.0f, 0.88f, 0.34f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.85f,
                        MaxRadiusCells = 62f,
                        Color = new Color(1.0f, 0.90f, 0.38f, 0.98f)
                    });
                    SpawnBurst(gp, 42, new Color(1.0f, 0.90f, 0.40f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.95f, 0.50f));
                    break;

                case "witch_time":
                    _screenFlashAlpha = 0.16f;
                    _screenFlashColor = new Color(0.62f, 0.38f, 1.0f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.48f,
                        MaxRadiusCells = 28f,
                        Color = new Color(0.74f, 0.48f, 1.0f, 0.92f)
                    });
                    SpawnBurst(gp, 16, new Color(0.76f, 0.52f, 1.0f));
                    AddCallout(gp, ev.Label, new Color(0.84f, 0.66f, 1.0f));
                    break;

                case "mutation_pick":
                    SpawnBurst(gp, 22, new Color(0.36f, 0.98f, 1.0f));
                    AddCallout(gp, ev.Label, new Color(0.45f, 0.98f, 1.0f));
                    break;

                case "virus_excised":
                    SpawnBurst(gp, 18, new Color(0.32f, 1.0f, 0.72f));
                    if (!string.IsNullOrEmpty(ev.Label))
                        AddCallout(gp, ev.Label, new Color(0.42f, 1.0f, 0.78f));
                    break;

                case "enzyme_collect":
                    SpawnBurst(gp, 4, new Color(1.0f, 0.88f, 0.34f));
                    break;

                case "graze":
                    SpawnBurst(gp, 8, new Color(0.45f, 0.98f, 1.0f));
                    AddCallout(gp, ev.Label, new Color(0.55f, 1.0f, 1.0f));
                    break;

                case "fever_start":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 8.0f);
                    _screenFlashAlpha = 0.24f;
                    _screenFlashColor = new Color(1.0f, 0.86f, 0.32f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.65f,
                        MaxRadiusCells = 48f,
                        Color = new Color(1.0f, 0.88f, 0.32f, 0.98f)
                    });
                    SpawnBurst(gp, 26, new Color(1.0f, 0.90f, 0.38f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.94f, 0.42f));
                    break;

                case "lysosome_bomb":
                    _shakeIntensity = 13.0f;
                    _screenFlashAlpha = 0.32f;
                    _screenFlashColor = new Color(0.36f, 1.0f, 0.82f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.75f,
                        MaxRadiusCells = 78f,
                        Color = new Color(0.36f, 1.0f, 0.82f, 0.98f)
                    });
                    SpawnBurst(gp, 36, new Color(0.42f, 1.0f, 0.84f));
                    AddCallout(gp, ev.Label, new Color(0.58f, 1.0f, 0.88f));
                    break;

                case "bionode_pickup":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 5.5f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.5f,
                        MaxRadiusCells = 24f,
                        Color = new Color(0.42f, 0.96f, 1.0f, 0.92f)
                    });
                    SpawnBurst(gp, 20, new Color(0.45f, 0.96f, 1.0f));
                    AddCallout(gp, ev.Label, new Color(0.55f, 0.98f, 1.0f));
                    break;

                case "mitosis_split":
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.42f,
                        MaxRadiusCells = 16f,
                        Color = new Color(0.72f, 0.42f, 1.0f, 0.9f)
                    });
                    SpawnBurst(gp, 16, new Color(0.76f, 0.48f, 1.0f));
                    AddCallout(gp, ev.Label, new Color(0.84f, 0.62f, 1.0f));
                    break;

                case "clot_pulse":
                case "clot_save":
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.42f,
                        MaxRadiusCells = 18f,
                        Color = new Color(0.26f, 1.0f, 0.78f, 0.9f)
                    });
                    AddCallout(gp, ev.Label, new Color(0.38f, 1.0f, 0.82f));
                    break;

                case "shield_deflect":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 4.0f);
                    SpawnBurst(gp, 12, new Color(0.36f, 0.94f, 1.0f));
                    AddCallout(gp, ev.Label, new Color(0.55f, 0.96f, 1.0f));
                    break;

                case "regrowth_warn":
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.34f, 0.62f));
                    break;

                case "regrowth_execute":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 5.0f);
                    if (!string.IsNullOrEmpty(ev.Label))
                        AddCallout(gp, ev.Label, new Color(1.0f, 0.25f, 0.45f));
                    break;

                case "player_hit":
                    _shakeIntensity = 14.0f;
                    _screenFlashAlpha = 0.32f;
                    _screenFlashColor = new Color(1.0f, 0.16f, 0.28f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.7f,
                        MaxRadiusCells = 28f,
                        Color = new Color(1.0f, 0.22f, 0.34f, 0.95f)
                    });
                    SpawnBurst(gp, 32, new Color(1.0f, 0.28f, 0.38f));
                    break;

                case "stage_clear":
                    _shakeIntensity = 10.0f;
                    _screenFlashAlpha = 0.28f;
                    _screenFlashColor = new Color(0.42f, 1.0f, 0.88f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.95f,
                        MaxRadiusCells = 72f,
                        Color = new Color(0.42f, 1.0f, 0.88f, 0.95f)
                    });
                    SpawnBurst(gp, 48, new Color(1.0f, 0.92f, 0.48f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.95f, 0.56f));
                    break;
            }
        }

        public void TickVisuals(float dt)
        {
            _timeSec += dt;

            if (_screenFlashAlpha > 0f)
                _screenFlashAlpha = MathF.Max(0f, _screenFlashAlpha - dt * 1.15f);

            if (_shakeIntensity > 0.05f)
            {
                _shakeIntensity = MathF.Max(0f, _shakeIntensity - dt * 26f);
                _shakeOffset = new Vector2(
                    ((float)_rng.NextDouble() * 2f - 1f) * _shakeIntensity,
                    ((float)_rng.NextDouble() * 2f - 1f) * _shakeIntensity);
            }
            else
            {
                _shakeOffset = Vector2.Zero;
            }

            foreach (var m in _motes)
            {
                m.NormPos += m.NormVel * dt;
                if (m.NormPos.X < 0f) m.NormPos.X += 1f;
                if (m.NormPos.X > 1f) m.NormPos.X -= 1f;
                if (m.NormPos.Y < 0f) m.NormPos.Y += 1f;
                if (m.NormPos.Y > 1f) m.NormPos.Y -= 1f;
            }

            if (_cutWaveAge < 2.0f)
                _cutWaveAge += dt;

            if (_boardMaterial != null && _sim != null)
            {
                _boardMaterial.SetShaderParameter("time_sec", _timeSec);
                _boardMaterial.SetShaderParameter("cryo_factor", _sim.IsCryoFrozen ? 1.0f : 0.0f);
                _boardMaterial.SetShaderParameter("witch_factor", _sim.IsWitchTimeActive ? 1.0f : 0.0f);
                _boardMaterial.SetShaderParameter("player_uv", new Vector2(
                    _sim.Player.VisualPos.X / _sim.Board.Width,
                    _sim.Player.VisualPos.Y / _sim.Board.Height));
                _boardMaterial.SetShaderParameter("player_cutting", _sim.Player.IsCutting ? 1.0f : 0.0f);
                _boardMaterial.SetShaderParameter("cut_wave_origin", _cutWaveOrigin);
                _boardMaterial.SetShaderParameter("cut_wave_age", _cutWaveAge);
                _boardMaterial.SetShaderParameter("cut_wave_caut", _cutWaveCaut);
            }

            // Continuous kinetic plasma sparks streaming off Nanobot while cutting!
            if (_sim != null && _sim.Phase == SimPhase.Playing && _sim.Player.IsCutting && !_sim.IsInHitFreeze)
            {
                float rate = _sim.IsFeverActive ? 44f : (_sim.Player.IsOverdriveActive ? 34f : 16f);
                _trailSparkAccum += dt * rate;
                while (_trailSparkAccum >= 1f)
                {
                    _trailSparkAccum -= 1f;
                    Color spCol = _sim.IsFeverActive
                        ? Color.FromHsv((_timeSec * 1.4f + (float)_rng.NextDouble() * 0.2f) % 1f, 0.75f, 1.0f)
                        : _sim.Player.IsOverdriveActive
                            ? new Color(1.0f, 0.88f, 0.34f)
                            : new Color(0.45f, 0.98f, 1.0f);
                    float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
                    float spd = 4f + (float)_rng.NextDouble() * 11f;
                    _particles.Add(new BioParticle
                    {
                        GridPos = new Vector2(_sim.Player.VisualPos.X, _sim.Player.VisualPos.Y),
                        GridVel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * spd,
                        Color = spCol,
                        Size = 0.42f + (float)_rng.NextDouble() * 0.38f,
                        Duration = 0.20f + (float)_rng.NextDouble() * 0.18f
                    });
                }
            }

            for (int i = _shockwaves.Count - 1; i >= 0; i--)
            {
                _shockwaves[i].Elapsed += dt;
                if (_shockwaves[i].Elapsed >= _shockwaves[i].Duration)
                    _shockwaves.RemoveAt(i);
            }

            for (int i = _callouts.Count - 1; i >= 0; i--)
            {
                _callouts[i].Elapsed += dt;
                _callouts[i].GridPos.Y -= dt * 4.2f;
                if (_callouts[i].Elapsed >= _callouts[i].Duration)
                    _callouts.RemoveAt(i);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Elapsed += dt;
                p.GridPos += p.GridVel * dt;
                p.GridVel *= MathF.Pow(0.15f, dt);
                if (p.Elapsed >= p.Duration)
                    _particles.RemoveAt(i);
            }

            UploadMaskIfDirty();
            UpdateSpriteTransform();
            QueueRedraw();
        }

        private void UpdateSpriteTransform()
        {
            if (_boardSprite == null || _sim == null) return;
            _boardSprite.Position = _arenaRect.Position + _shakeOffset;
            _boardSprite.Scale = new Vector2(
                _arenaRect.Size.X / _sim.Board.Width,
                _arenaRect.Size.Y / _sim.Board.Height);
        }

        private void UploadMaskIfDirty()
        {
            if (_sim == null || _maskImage == null || _maskTexture == null || !_sim.Board.IsDirty)
                return;

            var cells = _sim.Board.RawCells;
            var perim = _sim.Board.RawPerimeter;
            var warn = _sim.Board.RawRegrowthWarning;

            for (int i = 0; i < cells.Length; i++)
            {
                byte r = cells[i] switch
                {
                    CellState.OuterMembrane => 0,
                    CellState.Infected => 64,
                    CellState.Trail => 128,
                    CellState.Healing => 192,
                    CellState.Cauterized => 255,
                    _ => 64
                };
                int o = i * 4;
                _maskBytes[o] = r;
                _maskBytes[o + 1] = perim[i] ? (byte)255 : (byte)0;
                _maskBytes[o + 2] = warn[i] ? (byte)255 : (byte)0;
                _maskBytes[o + 3] = 255;
            }

            _maskImage.SetData(_sim.Board.Width, _sim.Board.Height, false, Image.Format.Rgba8, _maskBytes);
            _maskTexture.Update(_maskImage);
            _sim.Board.IsDirty = false;
        }

        public override void _Draw()
        {
            if (_sim == null) return;

            Vector2 vp = GetViewportRect().Size;
            foreach (var m in _motes)
            {
                DrawCircle(new Vector2(m.NormPos.X * vp.X, m.NormPos.Y * vp.Y), m.Radius,
                    new Color(m.Color.R, m.Color.G, m.Color.B, m.Alpha));
            }

            Rect2 frameRect = new Rect2(_arenaRect.Position + _shakeOffset, _arenaRect.Size);
            float cellW = _arenaRect.Size.X / _sim.Board.Width;
            float cellH = _arenaRect.Size.Y / _sim.Board.Height;
            float unit = (cellW + cellH) * 0.5f;

            Vector2 ToScreen(Vec2 g) => frameRect.Position + new Vector2(g.X * cellW, g.Y * cellH);
            Vector2 ToScreenV(Vector2 g) => frameRect.Position + new Vector2(g.X * cellW, g.Y * cellH);

            // Outer glowing microscope slide bezel (prismatic overdrive during FEVER!)
            Color bezelCol = _sim.IsInHitFreeze
                ? new Color(1.0f, 0.20f, 0.34f, 0.96f)
                : _sim.IsFeverActive
                    ? Color.FromHsv((_timeSec * 0.65f) % 1f, 0.72f, 1.0f)
                    : _sim.IsBossEnraged
                        ? new Color(1.0f, 0.34f, 0.46f, 0.85f)
                        : new Color(0.42f, 0.94f, 1.0f, 0.80f);
            DrawRect(frameRect.Grow(4f), new Color(bezelCol.R, bezelCol.G, bezelCol.B, _sim.IsFeverActive ? 0.42f : 0.25f), false, _sim.IsFeverActive ? 5.0f : 3.5f);
            DrawRect(frameRect.Grow(1f), bezelCol, false, _sim.IsFeverActive ? 2.4f : 1.6f);

            // Board-mounted Bio-Turrets
            foreach (var t in _sim.Turrets)
            {
                Vector2 tp = ToScreen(t.Position);
                float tr = unit * 2.15f;
                DrawCircle(tp, tr * 1.5f, new Color(0.24f, 0.95f, 1.0f, 0.22f));
                DrawHex(tp, tr, t.PulsePhase * 0.2f, new Color(0.08f, 0.36f, 0.48f, 0.92f), new Color(0.42f, 0.98f, 1.0f));
                Vector2 barrel = new Vector2(MathF.Cos(t.AimAngle), MathF.Sin(t.AimAngle)) * (tr * 1.45f);
                DrawLine(tp, tp + barrel, new Color(1.0f, 0.92f, 0.48f), MathF.Max(2.5f, unit * 0.46f), true);
                DrawCircle(tp, tr * 0.42f, Colors.White);
            }

            // Bio-Nodes (all 6 Volfied power-up blocks)
            foreach (var node in _sim.BioNodes)
            {
                Vector2 pos = ToScreen(node.Position);
                float pulse = 1.0f + 0.12f * MathF.Sin(node.PulsePhase);
                float r = unit * 2.55f * pulse;
                (Color col, string tag) = node.Type switch
                {
                    BioNodeType.CryoStasis => (new Color(0.32f, 0.94f, 1.0f), "CRYO"),
                    BioNodeType.HyperScalpel => (new Color(1.0f, 0.82f, 0.24f), "HYPR"),
                    BioNodeType.ClotAegis => (new Color(0.32f, 1.0f, 0.68f), "CLOT"),
                    BioNodeType.AntibodyLaser => (new Color(1.0f, 0.45f, 0.22f), "LASR"),
                    BioNodeType.LysosomeBomb => (new Color(0.88f, 0.36f, 1.0f), "BOMB"),
                    BioNodeType.BioTurret => (new Color(0.44f, 0.88f, 1.0f), "TURT"),
                    _ => (Colors.White, "NODE")
                };

                DrawCircle(pos, r * 1.55f, new Color(col.R, col.G, col.B, 0.18f));
                DrawHex(pos, r, node.PulsePhase * 0.35f, new Color(col.R, col.G, col.B, 0.38f), col);
                DrawCenteredText(pos, tag, Math.Max(10, (int)(unit * 1.25f)), Colors.White);
            }

            // Active Cutting Filament + launch anchor pin
            var trail = _sim.Player.TrailCells;
            if (trail.Count > 1)
            {
                float tension = Math.Clamp(trail.Count / 60f, 0f, 1f);
                Color filamentCol = _sim.IsInHitFreeze
                    ? new Color(1.0f, 0.22f, 0.36f, 1.0f)
                    : _sim.Player.IsFilamentShielded
                        ? new Color(0.32f, 1.0f, 0.78f, 0.98f)
                        : _sim.Player.IsOverdriveActive
                            ? new Color(1.0f, 0.86f, 0.30f, 0.98f)
                            : new Color(0.45f + tension * 0.55f, 0.98f - tension * 0.16f, 1.0f - tension * 0.55f, 0.95f);

                var pts = new Vector2[trail.Count + 1];
                pts[0] = ToScreen(new Vec2(_sim.Player.TrailOrigin.X + 0.5f, _sim.Player.TrailOrigin.Y + 0.5f));
                for (int i = 0; i < trail.Count; i++)
                    pts[i + 1] = ToScreen(new Vec2(trail[i].X + 0.5f, trail[i].Y + 0.5f));

                DrawPolyline(pts, new Color(filamentCol.R, filamentCol.G, filamentCol.B, 0.36f), MathF.Max(5.5f, unit * 1.65f), true);
                DrawPolyline(pts, filamentCol, MathF.Max(2.2f, unit * 0.68f), true);

                // Glowing perimeter launch anchor pin
                DrawCircle(pts[0], MathF.Max(4f, unit * 0.95f), filamentCol);
                DrawCircle(pts[0], MathF.Max(2f, unit * 0.45f), Colors.White);

                // Pre-fuse stall warning before the Viral Fuse ignites!
                if (_sim.Player.IsCutting && !_sim.Fuse.Active && _sim.Player.IdleWhileCuttingSec >= 0.45f)
                {
                    float warnPulse = 1f + 0.35f * MathF.Sin(_timeSec * 24f);
                    DrawArc(pts[0], unit * 2.4f * warnPulse, 0f, Mathf.Tau, 24, new Color(1.0f, 0.35f, 0.45f, 0.95f), 2.5f, true);
                    DrawCenteredText(pts[0] + new Vector2(0f, -unit * 3.4f), "KEEP MOVING!", Math.Max(11, (int)(unit * 1.55f)), new Color(1.0f, 0.42f, 0.52f));
                }
            }

            // Live Trail Danger Proximity Telegraph (BEFORE getting hit!)
            if (_sim.HasTrailThreat && !_sim.IsInHitFreeze)
            {
                Vector2 src = ToScreen(_sim.ThreatSourcePos);
                Vector2 tgt = ToScreen(_sim.ThreatTrailPos);
                float alpha = 0.25f + _sim.ThreatProximityRatio * 0.72f;
                float blink = 0.6f + 0.4f * MathF.Sin(_timeSec * 22f);
                Color warnCol = new Color(1.0f, 0.22f, 0.34f, alpha * blink);
                DrawLine(src, tgt, warnCol, MathF.Max(2f, unit * 0.42f), true);
                DrawArc(tgt, unit * (1.8f + _sim.ThreatProximityRatio * 1.4f), 0f, Mathf.Tau, 24, warnCol, 2.4f, true);
                if (_sim.ThreatProximityRatio > 0.56f)
                {
                    DrawCenteredText(tgt + new Vector2(0f, -unit * 2.8f), "!", Math.Max(15, (int)(unit * 2.2f)), new Color(1.0f, 0.32f, 0.42f, alpha));
                }
            }

            // Viral Fuse spark racing along trail
            if (_sim.Fuse.Active)
            {
                Vector2 fp = ToScreen(_sim.Fuse.Position);
                float fPulse = 1f + 0.38f * MathF.Sin(_timeSec * 32f);
                DrawCircle(fp, unit * 3.2f * fPulse, new Color(1.0f, 0.18f, 0.55f, 0.42f));
                DrawDiamond(fp, unit * 2.0f * fPulse, _timeSec * 14f, new Color(1.0f, 0.35f, 0.20f));
                DrawCircle(fp, unit * 1.15f * fPulse, Colors.White);
                DrawCenteredText(fp + new Vector2(0f, -unit * 3.2f), "FUSE!", Math.Max(11, (int)(unit * 1.4f)), new Color(1.0f, 0.48f, 0.62f));
            }

            // All 5 Articulated Dark-Field Virus Species!
            foreach (var v in _sim.Viruses)
            {
                DrawVirus(v, ToScreen(v.Position), unit, ToScreen);
            }

            // Enemy Viral Projectiles
            foreach (var pr in _sim.Projectiles)
            {
                Vector2 pp = ToScreen(pr.Position);
                float r = pr.Radius * unit * 1.35f;
                Color c = _sim.IsCryoFrozen
                    ? new Color(0.55f, 0.94f, 1.0f)
                    : pr.FromBoss
                        ? new Color(1.0f, 0.22f, 0.56f)
                        : new Color(0.58f, 1.0f, 0.22f);
                Vec2 velNorm = pr.Velocity.Normalized();
                Vector2 tail = pp - new Vector2(velNorm.X, velNorm.Y) * (r * 3.4f);
                DrawLine(tail, pp, new Color(c.R, c.G, c.B, 0.62f), MathF.Max(2.5f, r * 0.95f), true);
                DrawCircle(pp, r * 1.75f, new Color(c.R, c.G, c.B, 0.30f));
                DrawCircle(pp, r, c);
                DrawCircle(pp, r * 0.48f, Colors.White);
            }

            // Player Antibody Bolts
            foreach (var b in _sim.PlayerBolts)
            {
                Vector2 bp = ToScreen(b.Position);
                float r = b.Radius * unit * 1.2f;
                Color c = b.FromTurret ? new Color(1.0f, 0.88f, 0.36f) : new Color(0.32f, 0.98f, 1.0f);
                Vec2 dir = b.Velocity.Normalized();
                Vector2 tail = bp - new Vector2(dir.X, dir.Y) * (r * 4.0f);
                DrawLine(tail, bp, c, MathF.Max(2.6f, r * 1.0f), true);
                DrawCircle(bp, r * 0.72f, Colors.White);
            }

            // Rare Golden Mythic Bio-Core Capsule!
            if (_sim.ActiveMythicCore != null)
            {
                var mc = _sim.ActiveMythicCore;
                Vector2 mp = ToScreen(mc.Position);
                float pulse = 1f + 0.14f * MathF.Sin(mc.PulsePhase);
                float mr = unit * 3.1f * pulse;
                DrawCircle(mp, mr * 1.7f, new Color(1.0f, 0.86f, 0.28f, 0.22f));
                DrawDiamond(mp, mr, mc.PulsePhase * 0.7f, new Color(1.0f, 0.84f, 0.28f));
                DrawArc(mp, mr * 1.25f, -mc.PulsePhase, -mc.PulsePhase + Mathf.Pi * 1.5f, 28, new Color(0.45f, 0.98f, 1.0f, 0.95f), 2.4f, true);
                DrawCenteredText(mp + new Vector2(0f, -mr - 12f), "MYTHIC CORE", Math.Max(11, (int)(unit * 1.45f)), new Color(1.0f, 0.94f, 0.45f));
            }

            // Myelin Weaver Neural Laser Tripwires!
            foreach (var tw in _sim.Tripwires)
            {
                Vector2 a = ToScreen(tw.Start);
                Vector2 b = ToScreen(tw.End);
                if (tw.TelegraphTimer > 0f)
                {
                    float blink = 0.45f + 0.55f * MathF.Sin(_timeSec * 24f);
                    DrawLine(a, b, new Color(1.0f, 0.72f, 0.22f, 0.75f * blink), 2.2f, true);
                    DrawCircle(a, unit * 1.0f, new Color(1.0f, 0.82f, 0.34f));
                    DrawCircle(b, unit * 1.0f, new Color(1.0f, 0.82f, 0.34f));
                }
                else
                {
                    DrawLine(a, b, new Color(1.0f, 0.18f, 0.64f, 0.45f), MathF.Max(7f, unit * 1.8f), true);
                    DrawLine(a, b, new Color(1.0f, 0.92f, 0.96f, 0.98f), MathF.Max(2.4f, unit * 0.55f), true);
                    DrawCircle(a, unit * 1.4f, new Color(1.0f, 0.35f, 0.76f));
                    DrawCircle(b, unit * 1.4f, new Color(1.0f, 0.35f, 0.76f));
                }
            }

            // Arc Perimeter & Tesla Membrane Chain Lightning Bolts!
            foreach (var arc in _sim.ArcBolts)
            {
                Vector2 a = ToScreen(arc.From);
                Vector2 b = ToScreen(arc.To);
                Vector2 mid = (a + b) * 0.5f + new Vector2(MathF.Sin(_timeSec * 60f) * unit * 2.4f, MathF.Cos(_timeSec * 52f) * unit * 2.4f);
                var pts = new[] { a, mid, b };
                DrawPolyline(pts, new Color(0.32f, 0.96f, 1.0f, 0.55f), 5.0f, true);
                DrawPolyline(pts, Colors.White, 2.0f, true);
            }

            // Cytokine Twins Electric Tether + Bosses!
            if (_sim.TwinBoss != null)
            {
                Vector2 pA = ToScreen(_sim.Boss.Position);
                Vector2 pB = ToScreen(_sim.TwinBoss.Position);
                DrawLine(pA, pB, new Color(0.75f, 0.35f, 1.0f, 0.38f), MathF.Max(6f, unit * 1.5f), true);
                DrawLine(pA, pB, new Color(0.92f, 0.82f, 1.0f, 0.90f), 2.2f, true);
                DrawBoss(_sim.TwinBoss, pB, ToScreen(_sim.Player.VisualPos), unit);
            }
            DrawBoss(_sim.Boss, ToScreen(_sim.Boss.Position), ToScreen(_sim.Player.VisualPos), unit);

            // Mirror Nanobot Spectral Twin (Mythic Core!)
            if (_sim.HasMythic(MythicCoreId.MirrorNanobot))
            {
                Vector2 mPos = ToScreen(_sim.MirrorNanobotPos);
                float mr = unit * 1.55f;
                DrawCircle(mPos, mr * 1.45f, new Color(0.42f, 0.96f, 1.0f, 0.25f));
                DrawDiamond(mPos, mr, _timeSec * 4.5f, new Color(0.55f, 0.98f, 1.0f, 0.88f));
            }

            // Serrated Electric Perimeter Wall Phage Crawlers
            foreach (var p in _sim.Phages)
            {
                DrawWallPhage(ToScreen(p.VisualPos), unit);
            }

            // Magnetic Golden Enzyme Gems zipping to player!
            foreach (var g in _sim.EnzymeGems)
            {
                Vector2 gp = ToScreen(g.Position);
                float gr = unit * 1.15f;
                DrawCircle(gp, gr * 1.6f, new Color(1.0f, 0.85f, 0.26f, 0.26f));
                DrawDiamond(gp, gr, _timeSec * 6.5f + g.Age * 4f, new Color(1.0f, 0.88f, 0.32f));
                DrawCircle(gp, gr * 0.42f, Colors.White);
            }

            // Tapped Frame Waypoint Target Ring (when auto-driving along the frame!)
            if (_sim.Player.FrameTarget.HasValue && !_sim.Player.IsCutting)
            {
                GridPoint ft = _sim.Player.FrameTarget.Value;
                Vector2 wp = ToScreen(new Vec2(ft.X + 0.5f, ft.Y + 0.5f));
                float wpPulse = 1f + 0.22f * MathF.Sin(_timeSec * 12f);
                float wr = unit * 2.15f * wpPulse;
                DrawCircle(wp, wr * 1.25f, new Color(0.32f, 0.96f, 1.0f, 0.18f));
                DrawArc(wp, wr, 0f, Mathf.Tau, 28, new Color(0.45f, 0.98f, 1.0f, 0.95f), 2.4f, true);
                DrawCircle(wp, unit * 0.55f, Colors.White);
            }

            // Player Nanobot Scalpel
            DrawPlayer(ToScreen(_sim.Player.VisualPos), unit);

            // Shockwaves
            foreach (var sw in _shockwaves)
            {
                float t = sw.Elapsed / sw.Duration;
                float r = sw.MaxRadiusCells * unit * (1f - MathF.Pow(1f - t, 3f));
                Color c = new Color(sw.Color.R, sw.Color.G, sw.Color.B, (1f - t) * sw.Color.A);
                DrawArc(ToScreenV(sw.GridCenter), r, 0f, Mathf.Tau, 48, c, MathF.Max(2f, (1f - t) * 5.5f), true);
            }

            // Particles
            foreach (var pt in _particles)
            {
                float alpha = 1f - (pt.Elapsed / pt.Duration);
                Color c = new Color(pt.Color.R, pt.Color.G, pt.Color.B, alpha);
                DrawCircle(ToScreenV(pt.GridPos), pt.Size * unit * alpha, c);
            }

            // Floating Callouts with bouncy spring-pop entrance!
            foreach (var co in _callouts)
            {
                float alpha = Math.Clamp(1.3f - (co.Elapsed / co.Duration), 0f, 1f);
                float pop = co.Elapsed < 0.14f ? 0.7f + 0.55f * MathF.Sin((co.Elapsed / 0.14f) * MathF.PI * 0.65f) : 1.0f;
                Color c = new Color(co.Color.R, co.Color.G, co.Color.B, alpha);
                int sz = Math.Clamp((int)(unit * 2.25f * pop), 14, 28);
                DrawCenteredText(ToScreenV(co.GridPos), co.Text, sz, c);
            }

            // Dramatic Kill-Spotlight Overlay during HitFreeze!
            if (_sim.IsInHitFreeze && _sim.ActiveKillSpotlight != null)
            {
                DrawKillSpotlight(frameRect, _sim.ActiveKillSpotlight, unit, ToScreen);
            }

            // Brief impact flash inside slide frame
            if (_screenFlashAlpha > 0.005f)
            {
                DrawRect(frameRect, new Color(_screenFlashColor.R, _screenFlashColor.G, _screenFlashColor.B, _screenFlashAlpha), true);
            }
        }

        private void DrawKillSpotlight(Rect2 frameRect, KillInfo kill, float unit, Func<Vec2, Vector2> toScreen)
        {
            // Dim background so eyes snap straight to killer + impact point
            DrawRect(frameRect, new Color(0.02f, 0.0f, 0.04f, 0.48f), true);

            Vector2 killerPt = toScreen(kill.KillerPos);
            Vector2 impactPt = toScreen(kill.ImpactPos);
            float pulse = 1f + 0.16f * MathF.Sin(_timeSec * 28f);

            // Re-draw severed trail on top in blazing fractured crimson-white
            if (kill.FrozenTrailSnapshot.Count > 1)
            {
                var pts = new Vector2[kill.FrozenTrailSnapshot.Count];
                for (int i = 0; i < kill.FrozenTrailSnapshot.Count; i++)
                    pts[i] = toScreen(new Vec2(kill.FrozenTrailSnapshot[i].X + 0.5f, kill.FrozenTrailSnapshot[i].Y + 0.5f));
                DrawPolyline(pts, new Color(1.0f, 0.16f, 0.28f, 0.95f), MathF.Max(4.5f, unit * 1.1f), true);
                DrawPolyline(pts, new Color(1.0f, 0.88f, 0.90f, 0.95f), MathF.Max(1.8f, unit * 0.42f), true);
            }

            // Line linking killer -> exact sever/impact point
            if (killerPt.DistanceTo(impactPt) > 4f)
            {
                DrawLine(killerPt, impactPt, new Color(1.0f, 0.84f, 0.28f, 0.95f), 3.0f, true);
            }

            // Pulsing crimson target reticle around the KILLER
            float retR = unit * 5.2f * pulse;
            DrawCircle(killerPt, retR, new Color(1.0f, 0.15f, 0.28f, 0.16f));
            DrawArc(killerPt, retR, 0f, Mathf.Tau, 40, new Color(1.0f, 0.24f, 0.36f, 0.98f), 3.2f, true);
            DrawArc(killerPt, retR * 0.72f, _timeSec * 4f, _timeSec * 4f + Mathf.Pi * 1.4f, 28, new Color(1.0f, 0.88f, 0.36f, 0.95f), 2.2f, true);

            // Bold X crosshair on exact impact point
            float xr = unit * 2.2f * pulse;
            DrawLine(impactPt + new Vector2(-xr, -xr), impactPt + new Vector2(xr, xr), Colors.White, 3.2f, true);
            DrawLine(impactPt + new Vector2(xr, -xr), impactPt + new Vector2(-xr, xr), Colors.White, 3.2f, true);
            DrawCenteredText(killerPt + new Vector2(0f, -retR - 14f), $"KILLER: {kill.KillerName}", Math.Clamp((int)(unit * 2.2f), 14, 21), new Color(1.0f, 0.90f, 0.38f));

            // Compact Kill Stamp (short & instant readability, zero wall of text!)
            float bannerH = Math.Clamp(frameRect.Size.Y * 0.11f, 46f, 64f);
            float bannerW = Math.Clamp(frameRect.Size.X * 0.52f, 280f, 460f);
            Rect2 banner = new Rect2(frameRect.Position.X + (frameRect.Size.X - bannerW) * 0.5f, frameRect.Position.Y + 18f, bannerW, bannerH);
            DrawRect(banner, new Color(0.14f, 0.02f, 0.06f, 0.94f), true);
            DrawRect(banner, new Color(1.0f, 0.24f, 0.38f, 0.96f), false, 2.5f);

            Vector2 centerTop = new Vector2(banner.Position.X + banner.Size.X * 0.5f, banner.Position.Y + bannerH * 0.38f);
            Vector2 centerBot = new Vector2(banner.Position.X + banner.Size.X * 0.5f, banner.Position.Y + bannerH * 0.74f);
            DrawCenteredText(centerTop, kill.CauseSummary, Math.Clamp((int)(frameRect.Size.X * 0.024f), 15, 22), new Color(1.0f, 0.38f, 0.46f));
            DrawCenteredText(centerBot, kill.CounterTip, Math.Clamp((int)(frameRect.Size.X * 0.015f), 11, 14), new Color(1.0f, 0.92f, 0.64f));
        }

        private void DrawVirus(VirusEntity v, Vector2 pos, float unit, Func<Vec2, Vector2> toScreen)
        {
            if (_sim == null) return;
            float r = v.Radius * unit;
            float wob = 1f + 0.08f * MathF.Sin(v.WobblePhase);
            bool frozen = _sim.IsCryoFrozen || v.ChilledTimer > 0f;

            switch (v.Kind)
            {
                case VirusKind.SporeMite:
                {
                    // Flagella Swimming Bacterium: sleek glowing oval body + 6-segment sinusoidal whip tail + eyespot!
                    Color body = frozen ? new Color(0.50f, 0.92f, 1.0f) : new Color(1.0f, 0.28f, 0.74f);
                    Vec2 velDir = v.Velocity.Normalized();
                    float ang = MathF.Atan2(velDir.Y, velDir.X);
                    Vector2 fwd = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                    Vector2 right = new Vector2(-fwd.Y, fwd.X);

                    // Animated multi-segment swimming flagella whip
                    var tailPts = new Vector2[7];
                    for (int t = 0; t < tailPts.Length; t++)
                    {
                        float dist = r * (0.75f + t * 0.52f);
                        float wave = MathF.Sin(v.WobblePhase * 2.6f - t * 0.95f) * r * (0.18f + t * 0.10f);
                        tailPts[t] = pos - fwd * dist + right * wave;
                    }
                    DrawPolyline(tailPts, new Color(body.R, body.G, body.B, 0.45f), MathF.Max(3.2f, unit * 0.65f), true);
                    DrawPolyline(tailPts, new Color(1.0f, 0.75f, 0.92f, 0.92f), MathF.Max(1.6f, unit * 0.28f), true);

                    // Translucent elongated bacterium capsule
                    DrawCircle(pos, r * 1.55f * wob, new Color(body.R, body.G, body.B, 0.20f));
                    DrawCircle(pos - fwd * (r * 0.35f), r * 0.82f * wob, new Color(body.R * 0.55f, body.G * 0.25f, body.B * 0.65f, 0.90f));
                    DrawCircle(pos + fwd * (r * 0.28f), r * 0.92f * wob, new Color(body.R * 0.75f, body.G * 0.30f, body.B * 0.78f, 0.95f));
                    DrawArc(pos + fwd * (r * 0.22f), r * 0.94f * wob, 0f, Mathf.Tau, 24, new Color(1.0f, 0.72f, 0.92f, 0.95f), 2.0f, true);

                    // Glowing internal nucleus & forward eyespot
                    DrawCircle(pos - fwd * (r * 0.15f), r * 0.36f, new Color(1.0f, 0.82f, 0.96f, 0.85f));
                    DrawCircle(pos + fwd * (r * 0.62f), r * 0.24f, Colors.White);
                    break;
                }

                case VirusKind.PhageHunter:
                {
                    // Iconic T4 Bacteriophage (lunar-lander viral hunter!)
                    Color body = frozen ? new Color(0.50f, 0.92f, 1.0f) : new Color(1.0f, 0.46f, 0.14f);
                    Vec2 dirVec = v.TelegraphTimer > 0f ? v.TargetDir : v.Velocity.Normalized();
                    float ang = MathF.Atan2(dirVec.Y, dirVec.X);
                    Vector2 fwd = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                    Vector2 right = new Vector2(-fwd.Y, fwd.X);

                    if (v.TelegraphTimer > 0f)
                    {
                        Vector2 aim = pos + fwd * (unit * 18f);
                        DrawLine(pos, aim, new Color(1.0f, 0.24f, 0.14f, 0.85f), 2.4f, true);
                        DrawArc(pos, r * 1.95f, 0f, Mathf.Tau, 28, new Color(1.0f, 0.56f, 0.20f, 0.96f), 2.4f, true);
                    }

                    // Contractile sheath neck & baseplate behind the capsid head
                    Vector2 headCenter = pos + fwd * (r * 0.35f);
                    Vector2 basePlate = pos - fwd * (r * 0.78f);
                    DrawLine(headCenter - fwd * (r * 0.4f), basePlate, new Color(1.0f, 0.72f, 0.34f), MathF.Max(3.2f, r * 0.34f), true);

                    // 6 articulated hinged spider legs scuttling from the baseplate!
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int leg = 0; leg < 3; leg++)
                        {
                            float swing = MathF.Sin(v.WobblePhase * 1.8f + leg * 1.4f + side) * 0.22f;
                            float spread = 0.65f + leg * 0.48f;
                            Vector2 knee = basePlate + right * (side * r * (0.95f + leg * 0.18f)) - fwd * (r * (0.12f - leg * 0.28f + swing));
                            Vector2 foot = knee + right * (side * r * 0.45f) - fwd * (r * (0.65f * spread * 0.55f));
                            DrawLine(basePlate, knee, body, MathF.Max(1.8f, unit * 0.32f), true);
                            DrawLine(knee, foot, new Color(1.0f, 0.82f, 0.44f), MathF.Max(1.5f, unit * 0.26f), true);
                            DrawCircle(foot, MathF.Max(1.6f, unit * 0.24f), Colors.White);
                        }
                    }

                    // Faceted icosahedral glowing head + internal DNA helix glow
                    DrawCircle(headCenter, r * 1.35f, new Color(body.R, body.G, body.B, 0.22f));
                    DrawHex(headCenter, r * 0.88f * wob, ang, new Color(0.55f, 0.16f, 0.06f, 0.96f), new Color(1.0f, 0.82f, 0.38f));
                    DrawHex(headCenter, r * 0.48f, ang + Mathf.Pi / 6f, new Color(1.0f, 0.52f, 0.18f, 0.85f), Colors.White);
                    break;
                }

                case VirusKind.Spitter:
                {
                    // Iconic Spiked Coronavirus with 12 club-shaped S-protein spikes!
                    Color body = frozen ? new Color(0.50f, 0.92f, 1.0f) : new Color(0.46f, 1.0f, 0.24f);
                    float charge = v.TelegraphTimer > 0f ? 1.24f : 1.0f;

                    DrawCircle(pos, r * 1.65f * charge, new Color(body.R, body.G, body.B, 0.18f));

                    // 12 club-shaped S-protein spike crowns
                    int spikes = 12;
                    for (int s = 0; s < spikes; s++)
                    {
                        float a = -v.WobblePhase * 0.22f + s * (Mathf.Tau / spikes);
                        float bob = 1f + 0.08f * MathF.Sin(v.WobblePhase * 1.5f + s * 1.3f);
                        Vector2 dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                        Vector2 perp = new Vector2(-dir.Y, dir.X);
                        Vector2 stalkStart = pos + dir * (r * 0.78f * charge);
                        Vector2 stalkEnd = pos + dir * (r * 1.32f * charge * bob);
                        DrawLine(stalkStart, stalkEnd, body, MathF.Max(2.0f, unit * 0.34f), true);

                        // Wide mushroom-cap S-protein tip
                        Vector2[] cap =
                        {
                            stalkEnd - dir * (r * 0.14f),
                            stalkEnd + dir * (r * 0.16f) + perp * (r * 0.22f),
                            stalkEnd + dir * (r * 0.16f) - perp * (r * 0.22f)
                        };
                        DrawColoredPolygon(cap, v.TelegraphTimer > 0f ? Colors.White : new Color(0.76f, 1.0f, 0.45f));
                    }

                    // Double-walled dark-field translucent envelope & toxic inner RNA core
                    DrawCircle(pos, r * 0.94f * charge, new Color(0.08f, 0.34f, 0.10f, 0.96f));
                    DrawArc(pos, r * 0.94f * charge, 0f, Mathf.Tau, 32, body, 2.5f, true);
                    DrawArc(pos, r * 0.62f * charge, v.WobblePhase * 0.6f, v.WobblePhase * 0.6f + Mathf.Pi * 1.35f, 24, new Color(0.82f, 1.0f, 0.56f, 0.85f), 2.0f, true);
                    DrawCircle(pos, r * (v.TelegraphTimer > 0f ? 0.54f : 0.34f), v.TelegraphTimer > 0f ? Colors.White : new Color(0.88f, 1.0f, 0.68f));
                    break;
                }

                case VirusKind.MitosisBlob:
                {
                    // Translucent Bioluminescent Splitting Amoeba with undulating pseudopods & spindle chromosomes!
                    Color body = frozen ? new Color(0.50f, 0.92f, 1.0f) : new Color(0.72f, 0.32f, 1.0f);
                    float splitProgress = v.Generation == 0 ? Math.Clamp(1f - v.ActionTimer / 6.0f, 0f, 1f) : 0f;
                    float stretch = r * (0.20f + splitProgress * 0.52f);
                    float axisAng = v.WobblePhase * 0.35f;
                    Vector2 axis = new Vector2(MathF.Cos(axisAng), MathF.Sin(axisAng));

                    // Organic 18-point wobbling amoeba membrane polygon
                    int verts = 18;
                    var poly = new Vector2[verts];
                    var rim = new Vector2[verts + 1];
                    for (int k = 0; k < verts; k++)
                    {
                        float a = k * (Mathf.Tau / verts);
                        float lobe = 1.0f + 0.16f * MathF.Sin(a * 3f + v.WobblePhase) + 0.10f * MathF.Cos(a * 5f - v.WobblePhase * 1.4f);
                        float pinch = 1.0f + splitProgress * 0.38f * MathF.Cos(2f * (a - axisAng));
                        float rad = r * lobe * pinch;
                        poly[k] = pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rad;
                        rim[k] = poly[k];
                    }
                    rim[verts] = poly[0];

                    DrawCircle(pos, r * 1.55f, new Color(body.R, body.G, body.B, 0.18f));
                    DrawColoredPolygon(poly, new Color(body.R * 0.55f, body.G * 0.35f, body.B * 0.85f, 0.78f));
                    DrawPolyline(rim, new Color(0.88f, 0.68f, 1.0f, 0.96f), 2.4f, true);

                    // Mitotic spindle fibers & dividing dual nuclei!
                    Vector2 nucA = pos + axis * stretch;
                    Vector2 nucB = pos - axis * stretch;
                    if (v.Generation == 0)
                    {
                        DrawLine(nucA, nucB, new Color(0.86f, 0.92f, 1.0f, 0.75f), 2.0f, true);
                        DrawCircle(nucA, r * 0.36f, new Color(0.95f, 0.55f, 1.0f, 0.92f));
                        DrawCircle(nucB, r * 0.36f, new Color(0.55f, 0.92f, 1.0f, 0.92f));
                        DrawCircle(nucA, r * 0.16f, Colors.White);
                        DrawCircle(nucB, r * 0.16f, Colors.White);
                    }
                    else
                    {
                        DrawCircle(pos, r * 0.38f, new Color(0.85f, 0.68f, 1.0f, 0.95f));
                        DrawCircle(pos, r * 0.18f, Colors.White);
                    }
                    break;
                }

                case VirusKind.NecroCreeper:
                {
                    // 5-Segment Slithering Viral Parasite Worm with side cilia & glowing mandibles!
                    Color body = frozen ? new Color(0.50f, 0.92f, 1.0f) : new Color(0.98f, 0.20f, 0.36f);
                    Color accent = frozen ? new Color(0.75f, 0.96f, 1.0f) : new Color(1.0f, 0.64f, 0.20f);

                    for (int s = v.BodySegments.Count - 1; s >= 0; s--)
                    {
                        Vector2 sp = toScreen(v.BodySegments[s]);
                        float sr = r * (0.95f - s * 0.13f);
                        DrawCircle(sp, sr * 1.4f, new Color(body.R, body.G, body.B, 0.18f));
                        DrawCircle(sp, sr, s == 0 ? body : new Color(body.R * 0.82f, body.G * 0.38f, body.B * 0.45f, 0.94f));
                        DrawArc(sp, sr, 0f, Mathf.Tau, 18, accent, 1.8f, true);
                        DrawCircle(sp, sr * 0.35f, s == 0 ? Colors.White : accent);
                    }

                    // Fanged mandibles on head segment
                    Vec2 fwdV = v.Velocity.Normalized();
                    Vector2 fwd = new Vector2(fwdV.X, fwdV.Y);
                    Vector2 right = new Vector2(-fwd.Y, fwd.X);
                    float jaw = 0.26f + 0.18f * MathF.Sin(v.WobblePhase * 2.4f);
                    DrawLine(pos + right * (r * 0.45f), pos + fwd * (r * 1.35f) + right * (r * jaw), Colors.White, 2.2f, true);
                    DrawLine(pos - right * (r * 0.45f), pos + fwd * (r * 1.35f) - right * (r * jaw), Colors.White, 2.2f, true);
                    break;
                }
            }
        }

        private void DrawBoss(BossEntity boss, Vector2 pos, Vector2 playerScreenPos, float unit)
        {
            if (_sim == null) return;
            float r = boss.Radius * unit;
            float squish = boss.SquishTimer > 0f ? MathF.Sin(boss.SquishTimer * 28f) * 0.16f : 0f;
            float windup = boss.WindupProgress;

            // 3-Stage Boss Wind-Up Tells (Wyrm-Morph style: coil pullback -> converging runes -> snap lunge!)
            Vector2 drawPos = pos;
            float scaleMod = 1.0f;
            if (windup > 0f)
            {
                Vector2 lungeVec = new Vector2(boss.LungeDir.X, boss.LungeDir.Y);
                if (windup < 0.45f)
                {
                    // Stage 1: Pullback coil compression opposite lunge direction
                    float t1 = windup / 0.45f;
                    drawPos -= lungeVec * (unit * 2.6f * t1);
                    scaleMod = 1.0f - 0.14f * t1;
                }
                else
                {
                    // Stage 2: Converging crimson-gold lock-on rune rings & laser sightline!
                    float t2 = (windup - 0.45f) / 0.55f;
                    drawPos -= lungeVec * (unit * 2.6f * (1f - t2 * 0.4f));
                    scaleMod = 0.86f + 0.26f * t2;
                    float ringR = r * (2.6f - 1.35f * t2);
                    DrawArc(drawPos, ringR, 0f, Mathf.Tau, 36, new Color(1.0f, 0.86f, 0.34f, 0.95f), 2.8f, true);
                    DrawArc(drawPos, ringR * 0.72f, _timeSec * 8f, _timeSec * 8f + Mathf.Pi * 1.4f, 28, new Color(1.0f, 0.20f, 0.38f, 0.96f), 2.6f, true);
                }
                Vector2 aimEnd = drawPos + lungeVec * (unit * (18f + windup * 14f));
                DrawLine(drawPos, aimEnd, new Color(1.0f, 0.22f, 0.38f, 0.45f + windup * 0.52f), 2.4f + windup * 2.2f, true);
            }

            float pulse = (1f + 0.06f * MathF.Sin(boss.PulsePhase) + squish) * scaleMod;

            Color coreCol = _sim.IsCryoFrozen || boss.ChilledTimer > 0f
                ? new Color(0.45f, 0.92f, 1.0f)
                : boss.StunTimer > 0f
                    ? new Color(1.0f, 0.86f, 0.34f)
                    : boss.IsTwin
                        ? new Color(0.46f, 0.38f, 1.0f)
                        : boss.Kind switch
                        {
                            OrganBossKind.VascularLeech => new Color(0.95f, 0.14f, 0.32f),
                            OrganBossKind.AlveolarSpore => new Color(0.32f, 0.96f, 0.54f),
                            OrganBossKind.MyelinWeaver => new Color(0.28f, 0.76f, 1.0f),
                            OrganBossKind.CytokineTwins => new Color(0.96f, 0.26f, 0.86f),
                            OrganBossKind.PrionCrystal => new Color(1.0f, 0.74f, 0.20f),
                            _ => _sim.IsBossEnraged ? new Color(1.0f, 0.10f, 0.24f) : new Color(1.0f, 0.18f, 0.50f)
                        };

            if (boss.PhaseBlinkFlash > 0.05f)
            {
                DrawArc(drawPos, r * (1.4f + boss.PhaseBlinkFlash * 1.8f), 0f, Mathf.Tau, 32, new Color(1.0f, 0.92f, 0.48f, boss.PhaseBlinkFlash), 3.4f, true);
            }

            // Deep bioluminescent dark-field aura
            DrawCircle(drawPos, r * 1.72f * pulse, new Color(coreCol.R, coreCol.G, coreCol.B, 0.16f));
            DrawCircle(drawPos, r * 1.24f * pulse, new Color(coreCol.R, coreCol.G, coreCol.B, 0.28f));

            if (boss.Kind == OrganBossKind.PrionCrystal)
            {
                // Rotating faceted crystalline prion prism!
                DrawHex(drawPos, r * 1.22f * pulse, boss.PulsePhase * 0.55f, new Color(coreCol.R * 0.45f, coreCol.G * 0.32f, coreCol.B * 0.10f, 0.94f), new Color(1.0f, 0.94f, 0.60f));
                DrawDiamond(drawPos, r * 0.88f * pulse, -boss.PulsePhase * 0.85f, coreCol);
            }
            else
            {
                // Articulated multi-joint waving tentacles / spines!
                int tentacles = _sim.IsBossEnraged ? 10 : 8;
                for (int i = 0; i < tentacles; i++)
                {
                    float baseAng = boss.PulsePhase * 0.28f + i * (Mathf.Tau / tentacles);
                    float sway1 = MathF.Sin(boss.PulsePhase * 1.4f + i * 1.1f) * 0.24f;
                    float sway2 = MathF.Cos(boss.PulsePhase * 1.9f + i * 1.6f) * 0.34f;
                    Vector2 p0 = drawPos + new Vector2(MathF.Cos(baseAng), MathF.Sin(baseAng)) * (r * 0.72f);
                    Vector2 p1 = drawPos + new Vector2(MathF.Cos(baseAng + sway1), MathF.Sin(baseAng + sway1)) * (r * 1.22f * pulse);
                    Vector2 p2 = drawPos + new Vector2(MathF.Cos(baseAng + sway1 + sway2), MathF.Sin(baseAng + sway1 + sway2)) * (r * 1.64f * pulse);

                    DrawLine(p0, p1, coreCol, MathF.Max(3.2f, unit * 0.62f), true);
                    DrawLine(p1, p2, new Color(MathF.Min(1f, coreCol.R + 0.35f), MathF.Min(1f, coreCol.G + 0.35f), MathF.Min(1f, coreCol.B + 0.35f)), MathF.Max(2.0f, unit * 0.38f), true);
                    DrawCircle(p2, MathF.Max(2.8f, unit * 0.52f), new Color(1.0f, 0.94f, 0.96f));
                }

                // Translucent layered capsid body + counter-rotating inner rings
                DrawCircle(drawPos, r * 0.95f * pulse, new Color(coreCol.R * 0.42f, coreCol.G * 0.14f, coreCol.B * 0.52f, 0.95f));
                DrawArc(drawPos, r * 0.95f * pulse, 0f, Mathf.Tau, 40, new Color(1.0f, 0.78f, 0.90f, 0.96f), 2.8f, true);
                DrawArc(drawPos, r * 0.66f, -boss.PulsePhase * 0.8f, -boss.PulsePhase * 0.8f + Mathf.Pi * 1.4f, 28, new Color(1.0f, 0.86f, 0.42f, 0.88f), 2.4f, true);
            }

            // Wounded Glowing Heat-Crack Fissures (from Wyrm-Morph living_sprite!)
            float wound = boss.WoundRatio;
            if (wound > 0.25f)
            {
                int cracks = wound > 0.6f ? 5 : 3;
                float cpulse = 0.72f + 0.28f * MathF.Sin(_timeSec * 12f);
                Color crackCol = new Color(1.0f, 0.92f, 0.48f, wound * cpulse);
                for (int c = 0; c < cracks; c++)
                {
                    float ca = c * (Mathf.Tau / cracks) + 0.4f;
                    Vector2 cMid = drawPos + new Vector2(MathF.Cos(ca + 0.18f), MathF.Sin(ca + 0.18f)) * (r * 0.44f);
                    Vector2 cEnd = drawPos + new Vector2(MathF.Cos(ca), MathF.Sin(ca)) * (r * 0.88f);
                    DrawLine(drawPos, cMid, crackCol, 2.2f, true);
                    DrawLine(cMid, cEnd, crackCol, 1.8f, true);
                }
            }

            // Player-tracking predatory glowing eye/nucleus!
            Vector2 look = (playerScreenPos - drawPos).Normalized() * (r * 0.22f);
            DrawCircle(drawPos + look, r * 0.36f, new Color(1.0f, 0.90f, 0.95f, 0.95f));
            DrawCircle(drawPos + look * 1.35f, r * 0.17f, new Color(0.18f, 0.02f, 0.12f, 0.98f));
        }

        private void DrawWallPhage(Vector2 pos, float unit)
        {
            if (_sim == null) return;
            float r = unit * 2.1f;
            Color pc = _sim.IsCryoFrozen ? new Color(0.55f, 0.94f, 1.0f) : new Color(1.0f, 0.42f, 0.14f);
            DrawCircle(pos, r * 1.55f, new Color(pc.R, pc.G, pc.B, 0.28f));

            // Spinning saw-toothed electric wall parasite
            int teeth = 6;
            for (int i = 0; i < teeth; i++)
            {
                float a = _timeSec * 5.2f + i * (Mathf.Tau / teeth);
                Vector2 tip = pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 1.32f);
                DrawLine(pos, tip, new Color(1.0f, 0.84f, 0.34f), MathF.Max(2.0f, unit * 0.36f), true);
            }
            DrawDiamond(pos, r * 0.92f, _timeSec * 3.5f, pc);
            DrawCircle(pos, r * 0.40f, Colors.White);
        }

        private void DrawPlayer(Vector2 pos, float unit)
        {
            if (_sim == null) return;
            var p = _sim.Player;
            float r = unit * 1.85f;

            if (p.InvulnerableTimer > 0f && ((int)(_timeSec * 16f) % 2 == 0))
            {
                DrawArc(pos, r * 1.9f, 0f, Mathf.Tau, 24, new Color(1f, 1f, 1f, 0.72f), 2.2f, true);
            }

            // Perimeter Membrane Shield Ring + clear Low Shield alert!
            if (!p.IsCutting && p.Shield > 0f)
            {
                float ratio = p.Shield / _sim.Config.MaxShield;
                Color shieldCol = p.AntibodyLaserTimer > 0f
                    ? new Color(1.0f, 0.56f, 0.24f, 0.92f)
                    : ratio > 0.28f
                        ? new Color(0.28f, 0.96f, 1.0f, 0.78f)
                        : new Color(1.0f, 0.26f, 0.34f, 0.95f);
                DrawArc(pos, r * 1.65f, -Mathf.Pi * 0.5f, -Mathf.Pi * 0.5f + Mathf.Tau * ratio, 28, shieldCol, 2.8f, true);

                if (ratio <= 0.25f && !_sim.IsInHitFreeze)
                {
                    DrawCenteredText(pos + new Vector2(0f, -r * 2.1f), "SHIELD LOW!", Math.Max(10, (int)(unit * 1.35f)), new Color(1.0f, 0.42f, 0.48f));
                }
            }
            else if (!p.IsCutting && p.Shield <= 0f && !_sim.IsInHitFreeze)
            {
                DrawCenteredText(pos + new Vector2(0f, -r * 2.1f), "0% SHIELD!", Math.Max(10, (int)(unit * 1.35f)), new Color(1.0f, 0.26f, 0.36f));
            }

            if (p.IsFilamentShielded)
            {
                DrawCircle(pos, r * 1.85f, new Color(0.24f, 1.0f, 0.76f, 0.28f));
                DrawArc(pos, r * 1.85f, 0f, Mathf.Tau, 28, new Color(0.32f, 1.0f, 0.82f, 0.98f), 2.8f, true);
            }

            float rot = p.FacingDir switch
            {
                CardinalDir.Up => -Mathf.Pi * 0.5f,
                CardinalDir.Down => Mathf.Pi * 0.5f,
                CardinalDir.Left => Mathf.Pi,
                _ => 0f
            };

            Color hullCol = p.IsOverdriveActive
                ? new Color(1.0f, 0.86f, 0.32f)
                : p.AntibodyLaserTimer > 0f
                    ? new Color(1.0f, 0.54f, 0.28f)
                    : new Color(0.45f, 0.98f, 1.0f);

            Vector2[] ship =
            {
                pos + new Vector2(r * 1.28f, 0f).Rotated(rot),
                pos + new Vector2(-r * 0.88f, -r * 0.84f).Rotated(rot),
                pos + new Vector2(-r * 0.36f, 0f).Rotated(rot),
                pos + new Vector2(-r * 0.88f, r * 0.84f).Rotated(rot)
            };

            DrawCircle(pos, r * 1.3f, new Color(hullCol.R, hullCol.G, hullCol.B, 0.26f));
            DrawColoredPolygon(ship, hullCol);
            DrawCircle(pos, r * 0.38f, Colors.White);
        }

        private void DrawHex(Vector2 center, float radius, float rot, Color fill, Color stroke)
        {
            var pts = new Vector2[6];
            var closed = new Vector2[7];
            for (int i = 0; i < 6; i++)
            {
                float a = rot + i * (Mathf.Tau / 6f);
                pts[i] = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
                closed[i] = pts[i];
            }
            closed[6] = pts[0];
            DrawColoredPolygon(pts, fill);
            DrawPolyline(closed, stroke, 2.2f, true);
        }

        private void DrawDiamond(Vector2 center, float radius, float rot, Color color)
        {
            var pts = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                float a = rot + i * (Mathf.Pi * 0.5f);
                pts[i] = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
            }
            DrawColoredPolygon(pts, color);
            DrawCircle(center, radius * 0.35f, Colors.White);
        }

        private void DrawCenteredText(Vector2 pos, string text, int size, Color color)
        {
            Font font = _labelFont;
            Vector2 sz = font.GetStringSize(text, HorizontalAlignment.Center, -1, size);
            Vector2 drawPos = pos + new Vector2(-sz.X * 0.5f, sz.Y * 0.32f);
            DrawString(font, drawPos + new Vector2(1.5f, 1.5f), text, HorizontalAlignment.Left, -1, size, new Color(0f, 0f, 0f, color.A * 0.88f));
            DrawString(font, drawPos, text, HorizontalAlignment.Left, -1, size, color);
        }

        private void SpawnBurst(Vector2 center, int count, Color color)
        {
            float scale = _quality switch
            {
                GraphicsQuality.Low => 0.45f,
                GraphicsQuality.Medium => 0.75f,
                GraphicsQuality.Ultra => 1.30f,
                _ => 1.0f
            };
            int n = Math.Max(3, (int)(count * scale));
            for (int i = 0; i < n; i++)
            {
                float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float spd = 8f + (float)_rng.NextDouble() * 28f;
                _particles.Add(new BioParticle
                {
                    GridPos = center,
                    GridVel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * spd,
                    Color = color,
                    Size = 0.65f + (float)_rng.NextDouble() * 0.9f,
                    Duration = 0.38f + (float)_rng.NextDouble() * 0.45f
                });
            }
        }

        private void AddCallout(Vector2 pos, string text, Color color)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _callouts.Add(new FloatingCallout { GridPos = pos, Text = text, Color = color });
        }
    }
}

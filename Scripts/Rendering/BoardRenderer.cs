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
        public Texture2D? Icon;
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

        // Living-Shader Painted Sprite2D Layer (4-slot Multi-Boss pool + Hero Nanobot!)
        private const int MaxBossSpriteSlots = 4;
        private readonly Sprite2D?[] _bossSprites = new Sprite2D?[MaxBossSpriteSlots];
        private readonly ShaderMaterial?[] _bossLivingMats = new ShaderMaterial?[MaxBossSpriteSlots];
        private Sprite2D? _playerSprite;
        private ShaderMaterial? _playerLivingMat;
        private TopFxCanvas? _topFxLayer;

        private Font _labelFont = ThemeDB.FallbackFont;
        private GraphicsQuality _quality = GraphicsQuality.High;

        private sealed partial class TopFxCanvas : Node2D
        {
            public Action<CanvasItem>? OnDrawFx;
            public override void _Draw() => OnDrawFx?.Invoke(this);
        }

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

        private static readonly (Color Primary, Color Secondary, Color Infected, Color VoidTint, Color MoteA, Color MoteB)[] SectorPalettes =
        {
            // 0: Cardiac Chamber (Crimson / Warm Gold)
            (new Color(0.88f, 0.22f, 0.34f), new Color(1.0f, 0.72f, 0.28f), new Color(0.34f, 0.05f, 0.22f), new Color(0.032f, 0.012f, 0.028f), new Color(1.0f, 0.26f, 0.42f), new Color(1.0f, 0.76f, 0.30f)),
            // 1: Vascular Artery (Electric Teal / Coral-Amber)
            (new Color(0.10f, 0.80f, 0.78f), new Color(1.0f, 0.56f, 0.32f), new Color(0.08f, 0.24f, 0.34f), new Color(0.010f, 0.028f, 0.044f), new Color(0.24f, 0.94f, 0.92f), new Color(1.0f, 0.42f, 0.36f)),
            // 2: Pulmonary Alveoli (Bioluminescent Emerald / Seafoam)
            (new Color(0.16f, 0.86f, 0.48f), new Color(0.68f, 1.0f, 0.76f), new Color(0.06f, 0.26f, 0.20f), new Color(0.010f, 0.030f, 0.026f), new Color(0.32f, 1.0f, 0.58f), new Color(0.58f, 1.0f, 0.82f)),
            // 3: Neural Synapse (Electric Sapphire / Synaptic Gold)
            (new Color(0.20f, 0.54f, 1.0f), new Color(1.0f, 0.86f, 0.32f), new Color(0.10f, 0.14f, 0.40f), new Color(0.012f, 0.018f, 0.056f), new Color(0.36f, 0.72f, 1.0f), new Color(1.0f, 0.88f, 0.36f)),
            // 4: Lymphatic Nexus (Royal Ultraviolet / Neon Mint)
            (new Color(0.68f, 0.30f, 1.0f), new Color(0.38f, 1.0f, 0.82f), new Color(0.26f, 0.06f, 0.36f), new Color(0.024f, 0.010f, 0.048f), new Color(0.78f, 0.38f, 1.0f), new Color(0.36f, 0.98f, 0.86f)),
            // 5: Marrow Citadel (Molten Amber-Gold / Ivory-Gold)
            (new Color(0.96f, 0.62f, 0.18f), new Color(1.0f, 0.92f, 0.64f), new Color(0.32f, 0.14f, 0.06f), new Color(0.034f, 0.018f, 0.012f), new Color(1.0f, 0.72f, 0.24f), new Color(1.0f, 0.92f, 0.58f)),
            // 6: Hepatic Bio-Filter (Venomous Chartreuse / Molten Gold)
            (new Color(0.44f, 0.88f, 0.18f), new Color(1.0f, 0.84f, 0.24f), new Color(0.14f, 0.28f, 0.06f), new Color(0.018f, 0.032f, 0.010f), new Color(0.62f, 1.0f, 0.28f), new Color(1.0f, 0.82f, 0.28f)),
            // 7: Renal Core (Deep Sapphire / Iridescent Coral)
            (new Color(0.20f, 0.72f, 1.0f), new Color(1.0f, 0.56f, 0.66f), new Color(0.08f, 0.18f, 0.38f), new Color(0.010f, 0.020f, 0.052f), new Color(0.38f, 0.92f, 1.0f), new Color(1.0f, 0.60f, 0.68f))
        };

        public void Initialize(GameSimulation sim)
        {
            _sim = sim;
            BioSpriteVault.EnsureLoaded();
            BioVisualCraft.EnsureTextures();

            _labelFont = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            EnsureMaskBuffersMatchBoard();

            if (_boardSprite == null)
            {
                var shader = GD.Load<Shader>("res://Shaders/darkfield_board.gdshader");
                _boardMaterial = new ShaderMaterial { Shader = shader };
                if (_maskTexture != null) _boardMaterial.SetShaderParameter("mask_tex", _maskTexture);
                _boardMaterial.SetShaderParameter("grid_size", new Vector2(sim.Board.Width, sim.Board.Height));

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
            }
            else if (_boardMaterial != null)
            {
                if (_maskTexture != null) _boardMaterial.SetShaderParameter("mask_tex", _maskTexture);
                _boardMaterial.SetShaderParameter("grid_size", new Vector2(sim.Board.Width, sim.Board.Height));
                _boardSprite.Texture = _maskTexture;
            }

            SetupLivingEntitySprites();

            if (_motes.Count == 0)
            {
                for (int i = 0; i < 32; i++)
                {
                    _motes.Add(new AmbientMote
                    {
                        NormPos = new Vector2((float)_rng.NextDouble(), (float)_rng.NextDouble()),
                        NormVel = new Vector2(((float)_rng.NextDouble() - 0.5f) * 0.016f, ((float)_rng.NextDouble() - 0.5f) * 0.016f),
                        Radius = 8f + (float)_rng.NextDouble() * 22f,
                        Alpha = 0.07f + (float)_rng.NextDouble() * 0.12f,
                        Color = i % 3 == 0 ? new Color(0.24f, 0.88f, 1.0f) : i % 3 == 1 ? new Color(0.76f, 0.30f, 1.0f) : new Color(1.0f, 0.72f, 0.28f)
                    });
                }
            }

            ApplySectorPalette(sim.StageNumber);
            if (_worldEnv == null) SetupHdrEnvironment();
            UploadMaskIfDirty();
        }

        private void SetupLivingEntitySprites()
        {
            if (_bossSprites[0] != null) return;

            Shader? livingShader = BioSpriteVault.LivingSpriteShader;
            for (int i = 0; i < MaxBossSpriteSlots; i++)
            {
                var mat = livingShader != null ? new ShaderMaterial { Shader = livingShader } : null;
                var sp = new Sprite2D
                {
                    Centered = true,
                    Material = mat,
                    TextureFilter = TextureFilterEnum.Linear,
                    Visible = false,
                    ZIndex = 1
                };
                AddChild(sp);
                _bossLivingMats[i] = mat;
                _bossSprites[i] = sp;
            }

            _playerLivingMat = livingShader != null ? new ShaderMaterial { Shader = livingShader } : null;
            _playerSprite = new Sprite2D
            {
                Centered = true,
                Texture = BioSpriteVault.NanobotScalpel,
                Material = _playerLivingMat,
                TextureFilter = TextureFilterEnum.Linear,
                ZIndex = 2
            };
            AddChild(_playerSprite);

            _topFxLayer = new TopFxCanvas
            {
                ZIndex = 3,
                OnDrawFx = DrawTopFxOverlay
            };
            AddChild(_topFxLayer);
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
            _boardMaterial.SetShaderParameter("void_tint", new Vector3(pal.VoidTint.R, pal.VoidTint.G, pal.VoidTint.B));

            // Re-theme ambient dark-field weather motes for the new organ!
            for (int i = 0; i < _motes.Count; i++)
            {
                var m = _motes[i];
                m.Color = (i % 2 == 0) ? pal.MoteA : pal.MoteB;
                m.NormVel = idx switch
                {
                    1 => new Vector2(0.055f + (float)_rng.NextDouble() * 0.045f, ((float)_rng.NextDouble() - 0.5f) * 0.01f),
                    5 => new Vector2(((float)_rng.NextDouble() - 0.5f) * 0.012f, -0.025f - (float)_rng.NextDouble() * 0.025f),
                    _ => new Vector2(((float)_rng.NextDouble() - 0.5f) * 0.016f, ((float)_rng.NextDouble() - 0.5f) * 0.016f)
                };
            }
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
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.95f, 0.50f), BioSpriteVault.IconMythicCore);
                    break;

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
                    AddCallout(gp, ev.Label, new Color(0.58f, 1.0f, 0.88f), BioSpriteVault.IconLysosomeBomb);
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
                    Texture2D? nodeIcon = ev.Value >= 1f
                        ? BioSpriteVault.ForBioNode((BioNodeType)((int)ev.Value - 1))
                        : (ev.Label.Contains("IMMORTAL", StringComparison.OrdinalIgnoreCase) ? BioSpriteVault.IconClotShield : null);
                    AddCallout(gp, ev.Label, new Color(0.55f, 0.98f, 1.0f), nodeIcon);
                    break;

                case "life_up":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 5.0f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.65f,
                        MaxRadiusCells = 30f,
                        Color = new Color(1.0f, 0.34f, 0.58f, 0.95f)
                    });
                    SpawnBurst(gp, 24, new Color(1.0f, 0.52f, 0.68f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.88f, 0.92f), BioSpriteVault.IconVitalHeart);
                    break;

                case "cut_cancel":
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.36f,
                        MaxRadiusCells = 12f,
                        Color = new Color(0.38f, 0.96f, 1.0f, 0.72f)
                    });
                    AddCallout(gp, ev.Label, new Color(0.62f, 0.96f, 1.0f));
                    break;

                case "self_trap_block":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 2.5f);
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.84f, 0.36f));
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

                case "heartbeat_pulse":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 4.5f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = new Vector2((_sim?.Board.Width ?? 120) * 0.5f, (_sim?.Board.Height ?? 100) * 0.45f),
                        Duration = 0.95f,
                        MaxRadiusCells = 74f,
                        Color = new Color(1.0f, 0.22f, 0.36f, 0.72f)
                    });
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.56f, 0.64f));
                    break;

                case "hazard_purified":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 7.5f);
                    _screenFlashAlpha = 0.18f;
                    _screenFlashColor = new Color(0.42f, 0.98f, 0.88f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.58f,
                        MaxRadiusCells = 34f,
                        Color = new Color(1.0f, 0.90f, 0.38f, 0.94f)
                    });
                    SpawnBurst(gp, 24, new Color(1.0f, 0.90f, 0.38f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.95f, 0.48f));
                    break;

                case "gimmick_shift":
                    AddCallout(gp, ev.Label, new Color(0.42f, 0.98f, 1.0f));
                    break;

                case "trail_chase_start":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 6.5f);
                    _screenFlashAlpha = MathF.Max(_screenFlashAlpha, 0.16f);
                    _screenFlashColor = new Color(1.0f, 0.12f, 0.22f);
                    _shockwaves.Add(new ShockwaveEffect
                    {
                        GridCenter = gp,
                        Duration = 0.48f,
                        MaxRadiusCells = 20f,
                        Color = new Color(1.0f, 0.14f, 0.24f, 0.95f)
                    });
                    SpawnBurst(gp, 20, new Color(1.0f, 0.20f, 0.28f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.34f, 0.40f));
                    break;

                case "narrow_escape":
                    _shakeIntensity = MathF.Max(_shakeIntensity, 6.0f);
                    _screenFlashAlpha = MathF.Max(_screenFlashAlpha, 0.16f);
                    _screenFlashColor = new Color(1.0f, 0.88f, 0.34f);
                    SpawnBurst(gp, 26, new Color(1.0f, 0.88f, 0.36f));
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.95f, 0.45f));
                    break;

                case "chase_no_cancel":
                    AddCallout(gp, ev.Label, new Color(1.0f, 0.38f, 0.42f));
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
                if (_sim != null && _sim.ActiveBlueprint.Gimmick == OrganGimmick.ArterialCurrent)
                {
                    m.NormPos += new Vector2(MathF.Abs(m.NormVel.X) * _sim.CurrentDirX, m.NormVel.Y) * dt;
                }
                else if (_sim != null && _sim.ActiveBlueprint.Gimmick == OrganGimmick.MutagenVortex)
                {
                    Vector2 rel = m.NormPos - new Vector2(0.5f, 0.48f);
                    m.NormPos += new Vector2(-rel.Y, rel.X) * (dt * 0.22f);
                }
                else if (_sim != null && _sim.ActiveBlueprint.Gimmick == OrganGimmick.BileTide)
                {
                    m.NormPos += new Vector2(m.NormVel.X * 0.45f, MathF.Abs(m.NormVel.Y) * 1.45f + 0.012f) * dt;
                }
                else if (_sim != null && _sim.ActiveBlueprint.Gimmick == OrganGimmick.OsmoticZones)
                {
                    Vector2 rel = m.NormPos - new Vector2(0.5f, 0.5f);
                    m.NormPos += rel * (MathF.Sin(_timeSec * 0.9f) * dt * 0.08f) + m.NormVel * (dt * 0.65f);
                }
                else
                {
                    m.NormPos += m.NormVel * dt;
                }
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
                _boardMaterial.SetShaderParameter("heartbeat_amt", _sim.IsHeartbeatSurge ? Math.Clamp(_sim.HeartbeatActiveTimer / 1.25f, 0f, 1f) : 0.0f);
                _boardMaterial.SetShaderParameter("current_dir", _sim.ActiveBlueprint.Gimmick == OrganGimmick.ArterialCurrent ? (float)_sim.CurrentDirX : 0.0f);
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
            SyncLivingEntitySprites();
            QueueRedraw();
            _topFxLayer?.QueueRedraw();
        }

        private void SyncLivingEntitySprites()
        {
            if (_sim == null || _playerSprite == null) return;

            Rect2 frameRect = new Rect2(_arenaRect.Position + _shakeOffset, _arenaRect.Size);
            float cellW = _arenaRect.Size.X / _sim.Board.Width;
            float cellH = _arenaRect.Size.Y / _sim.Board.Height;
            float unit = (cellW + cellH) * 0.5f;
            Vector2 ToScreen(Vec2 g) => frameRect.Position + new Vector2(g.X * cellW, g.Y * cellH);

            // Sync all active Organ Bosses (1 to 4!) into living Sprite2D slots
            for (int i = 0; i < MaxBossSpriteSlots; i++)
            {
                var sp = _bossSprites[i];
                if (sp == null) continue;
                if (i < _sim.Bosses.Count)
                {
                    var b = _sim.Bosses[i];
                    sp.Visible = true;
                    SyncOneBossSprite(b, sp, _bossLivingMats[i], ToScreen(b.Position), unit);
                }
                else
                {
                    sp.Visible = false;
                }
            }

            // 3. Hero Nanobot Scalpel Sprite with living_sprite.gdshader!
            var p = _sim.Player;
            Texture2D? shipTex = BioSpriteVault.NanobotScalpel;
            _playerSprite.Visible = shipTex != null;
            if (shipTex != null)
            {
                _playerSprite.Texture = shipTex;
                _playerSprite.Position = ToScreen(p.VisualPos);
                float rot = p.FacingDir switch
                {
                    CardinalDir.Up => -Mathf.Pi * 0.5f,
                    CardinalDir.Down => Mathf.Pi * 0.5f,
                    CardinalDir.Left => Mathf.Pi,
                    _ => 0f
                };
                _playerSprite.Rotation = rot;
                float targetPx = unit * 6.4f * (p.IsOverdriveActive ? 1.10f : 1.0f);
                float scale = targetPx / MathF.Max(1f, shipTex.GetWidth());
                _playerSprite.Scale = new Vector2(scale, scale);

                Color shipTint = p.InvulnerableTimer > 0f && ((int)(_timeSec * 16f) % 2 == 0)
                    ? new Color(1.35f, 1.35f, 1.35f, 0.78f)
                    : p.IsOverdriveActive
                        ? new Color(1.22f, 1.12f, 0.85f)
                        : p.AntibodyLaserTimer > 0f
                            ? new Color(1.18f, 0.92f, 0.82f)
                            : Colors.White;
                _playerSprite.Modulate = shipTint;

                if (_playerLivingMat != null)
                {
                    _playerLivingMat.SetShaderParameter("u_time", _timeSec);
                    _playerLivingMat.SetShaderParameter("u_sway_amp", 0.004f);
                    _playerLivingMat.SetShaderParameter("u_breath_amp", p.IsOverdriveActive ? 0.024f : 0.012f);
                    _playerLivingMat.SetShaderParameter("u_emissive_boost", p.IsOverdriveActive ? 1.10f : 0.72f);
                    _playerLivingMat.SetShaderParameter("u_emissive_col", p.IsOverdriveActive
                        ? new Color(1.0f, 0.86f, 0.34f)
                        : new Color(0.32f, 0.98f, 1.0f));
                    _playerLivingMat.SetShaderParameter("u_rim_strength", p.IsCutting ? 0.65f : 0.30f);
                    _playerLivingMat.SetShaderParameter("u_rim_col", p.IsFilamentShielded
                        ? new Color(0.30f, 1.0f, 0.78f)
                        : new Color(0.38f, 0.96f, 1.0f));
                    _playerLivingMat.SetShaderParameter("u_wound_amt", 0.0f);
                    _playerLivingMat.SetShaderParameter("u_cryo_amt", 0.0f);
                    _playerLivingMat.SetShaderParameter("u_hit_flash", p.IsOverdriveActive ? 0.16f : 0.0f);
                }
            }
        }

        private void SyncOneBossSprite(BossEntity boss, Sprite2D sprite, ShaderMaterial? mat, Vector2 pos, float unit)
        {
            Texture2D? tex = BioSpriteVault.ForBoss(boss.Kind);
            sprite.Visible = tex != null;
            if (tex == null) return;

            sprite.Texture = tex;
            float windup = boss.WindupProgress;
            Vector2 drawPos = pos;
            float scaleMod = 1.0f;
            if (windup > 0f)
            {
                Vector2 lungeVec = new Vector2(boss.LungeDir.X, boss.LungeDir.Y);
                if (windup < 0.45f)
                {
                    float t1 = windup / 0.45f;
                    drawPos -= lungeVec * (unit * 2.6f * t1);
                    scaleMod = 1.0f - 0.12f * t1;
                }
                else
                {
                    float t2 = (windup - 0.45f) / 0.55f;
                    drawPos -= lungeVec * (unit * 2.6f * (1f - t2 * 0.4f));
                    scaleMod = 0.88f + 0.24f * t2;
                }
            }

            float squish = boss.SquishTimer > 0f ? MathF.Sin(boss.SquishTimer * 28f) * 0.14f : 0f;
            float r = boss.Radius * unit;
            float targetPx = r * 3.55f * scaleMod * (1f + squish);
            float sc = targetPx / MathF.Max(1f, tex.GetWidth());
            sprite.Position = drawPos;
            sprite.Scale = new Vector2(sc, sc);

            // Boss-specific organic rotation
            if (boss.Kind == OrganBossKind.VascularLeech)
            {
                Vec2 vd = boss.Velocity.Normalized();
                sprite.Rotation = MathF.Atan2(vd.Y, vd.X) + Mathf.Pi * 0.5f;
            }
            else if (boss.Kind == OrganBossKind.PrionCrystal || boss.Kind == OrganBossKind.CytokineTwins || boss.Kind == OrganBossKind.RenalColossus)
            {
                sprite.Rotation = boss.PulsePhase * (boss.IsTwin ? -0.28f : 0.22f);
            }
            else
            {
                sprite.Rotation = MathF.Sin(boss.PulsePhase * 0.45f) * 0.22f;
            }

            sprite.Modulate = boss.IsTwin
                ? new Color(0.75f, 0.90f, 1.25f)
                : _sim != null && _sim.IsBossEnraged
                    ? new Color(1.18f, 0.88f, 0.92f)
                    : Colors.White;

            if (mat != null)
            {
                mat.SetShaderParameter("u_time", _timeSec);
                mat.SetShaderParameter("u_sway_amp", boss.Kind == OrganBossKind.PrionCrystal ? 0.008f : 0.024f);
                mat.SetShaderParameter("u_sway_speed", _sim != null && _sim.IsBossEnraged ? 6.0f : 4.2f);
                mat.SetShaderParameter("u_breath_amp", 0.025f);
                mat.SetShaderParameter("u_emissive_boost", _sim != null && _sim.IsBossEnraged ? 1.05f : 0.72f);
                mat.SetShaderParameter("u_emissive_col", boss.StunTimer > 0f
                    ? new Color(1.0f, 0.88f, 0.34f)
                    : new Color(1.0f, 0.42f, 0.76f));
                mat.SetShaderParameter("u_rim_strength", 0.45f);
                mat.SetShaderParameter("u_rim_col", new Color(0.45f, 0.95f, 1.0f));
                mat.SetShaderParameter("u_wound_amt", boss.WoundRatio);
                mat.SetShaderParameter("u_cryo_amt", (_sim != null && _sim.IsCryoFrozen) || boss.ChilledTimer > 0f ? 1.0f : 0.0f);
                mat.SetShaderParameter("u_hit_flash", boss.StunTimer > 0f ? 0.55f : (windup > 0.45f ? 0.35f : 0.0f));
            }
        }

        private void UpdateSpriteTransform()
        {
            if (_boardSprite == null || _sim == null) return;
            _boardSprite.Position = _arenaRect.Position + _shakeOffset;
            _boardSprite.Scale = new Vector2(
                _arenaRect.Size.X / _sim.Board.Width,
                _arenaRect.Size.Y / _sim.Board.Height);
        }

        private void EnsureMaskBuffersMatchBoard()
        {
            if (_sim == null) return;
            int w = _sim.Board.Width;
            int h = _sim.Board.Height;
            if (_maskBytes.Length != w * h * 4 || _maskImage == null || _maskTexture == null ||
                _maskImage.GetWidth() != w || _maskImage.GetHeight() != h)
            {
                _maskBytes = new byte[w * h * 4];
                _maskImage = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
                _maskTexture = ImageTexture.CreateFromImage(_maskImage);
                _sim.Board.IsDirty = true;
                if (_boardMaterial != null)
                {
                    _boardMaterial.SetShaderParameter("mask_tex", _maskTexture);
                    _boardMaterial.SetShaderParameter("grid_size", new Vector2(w, h));
                }
                if (_boardSprite != null)
                {
                    _boardSprite.Texture = _maskTexture;
                }
            }
        }

        private void UploadMaskIfDirty()
        {
            if (_sim == null) return;
            EnsureMaskBuffersMatchBoard();
            if (_maskImage == null || _maskTexture == null || !_sim.Board.IsDirty)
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
                BioVisualCraft.DrawSoftGlow(this, new Vector2(m.NormPos.X * vp.X, m.NormPos.Y * vp.Y), m.Radius * 2.1f,
                    new Color(m.Color.R, m.Color.G, m.Color.B, m.Alpha));
            }

            Rect2 frameRect = new Rect2(_arenaRect.Position + _shakeOffset, _arenaRect.Size);
            float cellW = _arenaRect.Size.X / _sim.Board.Width;
            float cellH = _arenaRect.Size.Y / _sim.Board.Height;
            float unit = (cellW + cellH) * 0.5f;

            Vector2 ToScreen(Vec2 g) => frameRect.Position + new Vector2(g.X * cellW, g.Y * cellH);

            // Silky dark-field optical lens vignette inside slide frame
            DrawTextureRect(BioVisualCraft.VignetteTex, frameRect, false, new Color(1f, 1f, 1f, 0.52f));

            // Beveled metallic dark-field microscope slide rail + glowing corner optical mounts!
            bool chasePulseOn = _sim.TrailChase.Active && !_sim.IsInHitFreeze;
            float chaseBlink = chasePulseOn ? (0.55f + 0.45f * MathF.Sin(_timeSec * 24f)) : 0f;
            Color bezelCol = _sim.IsInHitFreeze
                ? new Color(1.0f, 0.20f, 0.34f, 0.96f)
                : chasePulseOn
                    ? new Color(1.0f, 0.14f + 0.18f * chaseBlink, 0.22f, 0.92f + 0.08f * chaseBlink)
                    : _sim.IsFeverActive
                        ? Color.FromHsv((_timeSec * 0.65f) % 1f, 0.72f, 1.0f)
                        : _sim.IsBossEnraged
                            ? new Color(1.0f, 0.34f, 0.46f, 0.88f)
                            : new Color(0.38f, 0.94f, 1.0f, 0.85f);
            DrawRect(frameRect.Grow(8f), new Color(0.03f, 0.08f, 0.14f, 0.78f), false, 6.0f);
            DrawRect(frameRect.Grow(5f), new Color(bezelCol.R, bezelCol.G, bezelCol.B, (_sim.IsFeverActive || chasePulseOn) ? 0.56f : 0.28f), false, (_sim.IsFeverActive || chasePulseOn) ? 5.6f : 3.4f);
            DrawRect(frameRect.Grow(1.2f), bezelCol, false, (_sim.IsFeverActive || chasePulseOn) ? 3.0f : 1.8f);

            // Corner optical slide brackets & micrometer ticks
            float cLen = MathF.Max(16f, unit * 3.2f);
            Vector2 topLeft = frameRect.Position;
            Vector2 topRight = new Vector2(frameRect.End.X, frameRect.Position.Y);
            Vector2 botLeft = new Vector2(frameRect.Position.X, frameRect.End.Y);
            Vector2 botRight = frameRect.End;
            Color cornerCol = new Color(1.0f, 0.88f, 0.42f, 0.92f);
            DrawLine(topLeft + new Vector2(-4f, cLen), topLeft + new Vector2(-4f, -4f), cornerCol, 2.6f, true);
            DrawLine(topLeft + new Vector2(-4f, -4f), topLeft + new Vector2(cLen, -4f), cornerCol, 2.6f, true);
            DrawLine(topRight + new Vector2(-cLen, -4f), topRight + new Vector2(4f, -4f), cornerCol, 2.6f, true);
            DrawLine(topRight + new Vector2(4f, -4f), topRight + new Vector2(4f, cLen), cornerCol, 2.6f, true);
            DrawLine(botLeft + new Vector2(-4f, -cLen), botLeft + new Vector2(-4f, 4f), cornerCol, 2.6f, true);
            DrawLine(botLeft + new Vector2(-4f, 4f), botLeft + new Vector2(cLen, 4f), cornerCol, 2.6f, true);
            DrawLine(botRight + new Vector2(-cLen, 4f), botRight + new Vector2(4f, 4f), cornerCol, 2.6f, true);
            DrawLine(botRight + new Vector2(4f, 4f), botRight + new Vector2(4f, -cLen), cornerCol, 2.6f, true);

            // Subtle dark-field micrometer edge graduations
            Color tickCol = new Color(bezelCol.R, bezelCol.G, bezelCol.B, 0.32f);
            for (int t = 1; t < 12; t++)
            {
                float tx = frameRect.Position.X + frameRect.Size.X * (t / 12f);
                float h = (t % 3 == 0) ? 6f : 3.5f;
                DrawLine(new Vector2(tx, frameRect.Position.Y - 2f), new Vector2(tx, frameRect.Position.Y - 2f - h), tickCol, 1.2f);
            }

            // Active Organ Gimmick Backdrops & Environmental Hazards!
            DrawOrganGimmickBackdrops(frameRect, unit, ToScreen);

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

            // Bio-Nodes (all 7 Volfied power-up blocks with crisp Nano Banana bioluminescent icons!)
            foreach (var node in _sim.BioNodes)
            {
                Vector2 pos = ToScreen(node.Position);
                float pulse = 1.0f + 0.11f * MathF.Sin(node.PulsePhase);
                float r = unit * 2.95f * pulse;
                (Color col, string tag) = node.Type switch
                {
                    BioNodeType.CryoStasis => (new Color(0.32f, 0.94f, 1.0f), "CRYO"),
                    BioNodeType.HyperScalpel => (new Color(1.0f, 0.82f, 0.24f), "HYPR"),
                    BioNodeType.ClotAegis => (new Color(0.32f, 1.0f, 0.68f), "CLOT"),
                    BioNodeType.AntibodyLaser => (new Color(1.0f, 0.45f, 0.22f), "LASR"),
                    BioNodeType.LysosomeBomb => (new Color(0.88f, 0.36f, 1.0f), "BOMB"),
                    BioNodeType.BioTurret => (new Color(0.44f, 0.88f, 1.0f), "TURT"),
                    BioNodeType.VitalCell => (new Color(1.0f, 0.28f, 0.54f), "+1 HP"),
                    _ => (Colors.White, "NODE")
                };

                BioVisualCraft.DrawDropShadow(this, pos, r * 1.15f, 0.50f);
                BioVisualCraft.DrawSoftGlow(this, pos, r * 2.25f, new Color(col.R, col.G, col.B, 0.36f));
                BioVisualCraft.DrawSoftRing(this, pos, r * 1.44f, new Color(col.R, col.G, col.B, 0.68f));
                DrawHex(pos, r * 1.04f, node.PulsePhase * 0.28f, new Color(0.02f, 0.04f, 0.09f, 0.82f), col);

                Texture2D? iconTex = BioSpriteVault.ForBioNode(node.Type);
                if (iconTex != null)
                {
                    Vector2 bob = new Vector2(0f, MathF.Sin(node.PulsePhase * 1.4f) * unit * 0.25f);
                    BioVisualCraft.DrawRotatedSprite(this, iconTex, pos + bob, r * 2.25f, 0f, Colors.White);
                }
                else
                {
                    DrawCenteredText(this, pos, tag, Math.Max(10, (int)(unit * 1.25f)), Colors.White);
                }
            }

            // Active Cutting Filament + launch anchor pin
            var trail = _sim.Player.TrailCells;
            if (trail.Count >= 1)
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

                DrawPolyline(pts, new Color(filamentCol.R, filamentCol.G, filamentCol.B, 0.22f), MathF.Max(10.0f, unit * 2.6f), true);
                DrawPolyline(pts, new Color(filamentCol.R, filamentCol.G, filamentCol.B, 0.56f), MathF.Max(5.0f, unit * 1.35f), true);
                DrawPolyline(pts, new Color(1.0f, 0.98f, 0.95f, 0.96f), MathF.Max(1.8f, unit * 0.46f), true);

                // Glowing perimeter launch anchor pin
                BioVisualCraft.DrawSoftGlow(this, pts[0], MathF.Max(10f, unit * 2.4f), new Color(filamentCol.R, filamentCol.G, filamentCol.B, 0.58f));
                DrawCircle(pts[0], MathF.Max(4f, unit * 0.95f), filamentCol);
                DrawCircle(pts[0], MathF.Max(2f, unit * 0.45f), Colors.White);

                // Pre-fuse stall warning before the Viral Fuse ignites!
                if (_sim.Player.IsCutting && !_sim.Fuse.Active && !_sim.TrailChase.Active && _sim.Player.IdleWhileCuttingSec >= 0.45f)
                {
                    float warnPulse = 1f + 0.35f * MathF.Sin(_timeSec * 24f);
                    DrawArc(pts[0], unit * 2.4f * warnPulse, 0f, Mathf.Tau, 24, new Color(1.0f, 0.35f, 0.45f, 0.95f), 2.5f, true);
                    DrawCenteredText(pts[0] + new Vector2(0f, -unit * 3.4f), "KEEP MOVING!", Math.Max(11, (int)(unit * 1.55f)), new Color(1.0f, 0.42f, 0.52f));
                }

                // Blazing Red Trail-Chase Line racing along the player's cut!
                if (_sim.TrailChase.Active)
                {
                    int startIdx = Math.Clamp(_sim.TrailChase.StartIndex, 0, trail.Count - 1);
                    int headIdx = Math.Clamp((int)_sim.TrailChase.HeadIndexFloat, startIdx, trail.Count - 1);
                    Vector2 headScreen = ToScreen(_sim.TrailChase.Position);
                    Vector2 originScreen = ToScreen(_sim.TrailChase.OriginPos);

                    int segCount = headIdx - startIdx + 2;
                    var chasePts = new Vector2[segCount];
                    for (int i = 0; i <= headIdx - startIdx; i++)
                        chasePts[i] = ToScreen(new Vec2(trail[startIdx + i].X + 0.5f, trail[startIdx + i].Y + 0.5f));
                    chasePts[segCount - 1] = headScreen;

                    float cPulse = 1f + 0.36f * MathF.Sin(_timeSec * 34f);
                    DrawPolyline(chasePts, new Color(1.0f, 0.08f, 0.18f, 0.40f), MathF.Max(12.0f, unit * 3.2f), true);
                    DrawPolyline(chasePts, new Color(1.0f, 0.16f, 0.24f, 0.96f), MathF.Max(6.0f, unit * 1.65f), true);
                    DrawPolyline(chasePts, new Color(1.0f, 0.90f, 0.90f, 0.98f), MathF.Max(2.2f, unit * 0.55f), true);

                    DrawArc(originScreen, unit * 2.1f * cPulse, 0f, Mathf.Tau, 24, new Color(1.0f, 0.22f, 0.30f, 0.85f), 2.2f, true);
                    BioVisualCraft.DrawSoftGlow(this, headScreen, MathF.Max(14f, unit * 4.2f * cPulse), new Color(1.0f, 0.12f, 0.22f, 0.68f));
                    DrawDiamond(headScreen, unit * 2.1f * cPulse, _timeSec * 16f, new Color(1.0f, 0.24f, 0.28f));
                    DrawCircle(headScreen, unit * 1.15f * cPulse, Colors.White);
                    DrawCenteredText(headScreen + new Vector2(0f, -unit * 3.3f), "RUN!", Math.Max(12, (int)(unit * 1.6f)), new Color(1.0f, 0.38f, 0.42f));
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

            // Bio-Decoy lure beacon
            if (_sim.ActiveDecoy != null)
            {
                Vector2 dp = ToScreen(_sim.ActiveDecoy.Position);
                float dr = unit * (2.6f + 0.5f * MathF.Sin(_timeSec * 16f));
                BioVisualCraft.DrawSoftGlow(this, dp, dr * 2.2f, new Color(0.28f, 1.0f, 0.88f, 0.45f));
                BioVisualCraft.DrawSoftRing(this, dp, dr * 1.45f, new Color(0.42f, 1.0f, 0.92f, 0.92f));
                DrawDiamond(dp, unit * 1.55f, _timeSec * 5f, Colors.White);
                DrawCenteredText(this, dp + new Vector2(0f, -dr * 1.8f), "DECOY", Math.Max(10, (int)(unit * 1.25f)), new Color(0.48f, 1.0f, 0.92f));
            }

            // Mid-Slide Reinforcement Portal telegraph (Stage 6+)
            if (_sim.MidWaveTelegraphTimer > 0f)
            {
                Vector2 mp = ToScreen(_sim.MidWavePortalPos);
                float mr = unit * (4.6f + 1.2f * MathF.Sin(_timeSec * 20f));
                BioVisualCraft.DrawSoftGlow(this, mp, mr * 2.1f, new Color(0.84f, 0.24f, 1.0f, 0.45f));
                DrawArc(mp, mr, _timeSec * 6f, _timeSec * 6f + Mathf.Pi * 1.5f, 32, new Color(1.0f, 0.52f, 1.0f, 0.95f), 2.8f, true);
                DrawCenteredText(this, mp + new Vector2(0f, -mr - 10f), "WAVE!", Math.Max(11, (int)(unit * 1.4f)), new Color(1.0f, 0.72f, 1.0f));
            }

            // All 8 Articulated Dark-Field Virus Species!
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
                float mr = unit * 3.35f * pulse;
                BioVisualCraft.DrawDropShadow(this, mp, mr * 1.25f, 0.52f);
                BioVisualCraft.DrawSoftGlow(this, mp, mr * 2.2f, new Color(1.0f, 0.86f, 0.28f, 0.34f));
                DrawArc(mp, mr * 1.28f, -mc.PulsePhase, -mc.PulsePhase + Mathf.Pi * 1.5f, 28, new Color(0.45f, 0.98f, 1.0f, 0.95f), 2.6f, true);
                if (BioSpriteVault.IconMythicCore != null)
                {
                    BioVisualCraft.DrawRotatedSprite(this, BioSpriteVault.IconMythicCore, mp, mr * 2.45f, 0f, Colors.White);
                }
                else
                {
                    DrawDiamond(mp, mr, mc.PulsePhase * 0.7f, new Color(1.0f, 0.84f, 0.28f));
                }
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

            // Tether between first 2 bosses (e.g. Cytokine Twins / Cycle II+) + ALL Boss under-glows & tells!
            if (_sim.ActiveBlueprint.TetherFirstTwoBosses && _sim.Bosses.Count >= 2)
            {
                Vector2 pA = ToScreen(_sim.Bosses[0].Position);
                Vector2 pB = ToScreen(_sim.Bosses[1].Position);
                DrawLine(pA, pB, new Color(0.75f, 0.35f, 1.0f, 0.38f), MathF.Max(6f, unit * 1.5f), true);
                DrawLine(pA, pB, new Color(0.92f, 0.82f, 1.0f, 0.90f), 2.2f, true);
            }
            for (int b = 0; b < _sim.Bosses.Count; b++)
            {
                var boss = _sim.Bosses[b];
                DrawBoss(boss, ToScreen(boss.Position), ToScreen(_sim.Player.VisualPos), unit);
            }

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

            // Player Nanobot Scalpel Under-Glow, Shadow & Shield Ring (Living Sprite2D renders on Z=2!)
            DrawPlayer(ToScreen(_sim.Player.VisualPos), unit);
        }

        private void DrawTopFxOverlay(CanvasItem ci)
        {
            if (_sim == null) return;
            Rect2 frameRect = new Rect2(_arenaRect.Position + _shakeOffset, _arenaRect.Size);
            float cellW = _arenaRect.Size.X / _sim.Board.Width;
            float cellH = _arenaRect.Size.Y / _sim.Board.Height;
            float unit = (cellW + cellH) * 0.5f;
            Vector2 ToScreen(Vec2 g) => frameRect.Position + new Vector2(g.X * cellW, g.Y * cellH);
            Vector2 ToScreenV(Vector2 g) => frameRect.Position + new Vector2(g.X * cellW, g.Y * cellH);

            // Volumetric Shockwaves
            foreach (var sw in _shockwaves)
            {
                float t = sw.Elapsed / sw.Duration;
                float r = sw.MaxRadiusCells * unit * (1f - MathF.Pow(1f - t, 3f));
                Color c = new Color(sw.Color.R, sw.Color.G, sw.Color.B, (1f - t) * sw.Color.A);
                BioVisualCraft.DrawSoftRing(ci, ToScreenV(sw.GridCenter), r * 1.12f, new Color(c.R, c.G, c.B, c.A * 0.55f));
                ci.DrawArc(ToScreenV(sw.GridCenter), r, 0f, Mathf.Tau, 48, c, MathF.Max(2f, (1f - t) * 5.0f), true);
            }

            // Silky Volumetric Glowing Particles
            foreach (var pt in _particles)
            {
                float alpha = 1f - (pt.Elapsed / pt.Duration);
                Vector2 sp = ToScreenV(pt.GridPos);
                float pr = pt.Size * unit * (0.65f + 0.55f * alpha);
                BioVisualCraft.DrawSoftGlow(ci, sp, pr * 2.6f, new Color(pt.Color.R, pt.Color.G, pt.Color.B, alpha * 0.68f));
                ci.DrawCircle(sp, MathF.Max(1.2f, pr * 0.55f), new Color(1f, 0.98f, 0.94f, alpha * 0.92f));
            }

            // Floating Callouts with bouncy spring-pop entrance + optional bonus icon!
            foreach (var co in _callouts)
            {
                float alpha = Math.Clamp(1.3f - (co.Elapsed / co.Duration), 0f, 1f);
                float pop = co.Elapsed < 0.14f ? 0.7f + 0.55f * MathF.Sin((co.Elapsed / 0.14f) * MathF.PI * 0.65f) : 1.0f;
                Color c = new Color(co.Color.R, co.Color.G, co.Color.B, alpha);
                int sz = Math.Clamp((int)(unit * 2.25f * pop), 14, 28);
                Vector2 screenPos = ToScreenV(co.GridPos);
                if (co.Icon != null)
                {
                    float iconPx = sz * 1.45f;
                    float gap = 5f;
                    Vector2 textSz = _labelFont.GetStringSize(co.Text, HorizontalAlignment.Left, -1, sz);
                    float totalW = iconPx + gap + textSz.X;
                    Vector2 iconCenter = screenPos + new Vector2(-totalW * 0.5f + iconPx * 0.5f, -1f);
                    BioVisualCraft.DrawRotatedSprite(ci, co.Icon, iconCenter, iconPx, 0f, new Color(1f, 1f, 1f, alpha));
                    Vector2 textPos = screenPos + new Vector2(-totalW * 0.5f + iconPx + gap, textSz.Y * 0.32f);
                    ci.DrawStringOutline(_labelFont, textPos + new Vector2(0f, 1.5f), co.Text, HorizontalAlignment.Left, -1, sz, 4, new Color(0.01f, 0.02f, 0.05f, alpha * 0.88f));
                    ci.DrawString(_labelFont, textPos, co.Text, HorizontalAlignment.Left, -1, sz, c);
                }
                else
                {
                    DrawCenteredText(ci, screenPos, co.Text, sz, c);
                }
            }

            // Dramatic Kill-Spotlight Overlay during HitFreeze!
            if (_sim.IsInHitFreeze && _sim.ActiveKillSpotlight != null)
            {
                DrawKillSpotlight(ci, frameRect, _sim.ActiveKillSpotlight, unit, ToScreen);
            }

            // Brief impact flash inside slide frame
            if (_screenFlashAlpha > 0.005f)
            {
                ci.DrawRect(frameRect, new Color(_screenFlashColor.R, _screenFlashColor.G, _screenFlashColor.B, _screenFlashAlpha), true);
            }

            // Sleek Sector Intro Banner (2.8s on stage entry!)
            if (_sim.StageBannerTimer > 0f && _sim.Phase == SimPhase.Playing && !_sim.IsInHitFreeze)
            {
                DrawSectorIntroBanner(ci, frameRect, unit);
            }
        }

        private void DrawOrganGimmickBackdrops(Rect2 frameRect, float unit, Func<Vec2, Vector2> toScreen)
        {
            if (_sim == null) return;

            if (_sim.ActiveBlueprint.Gimmick == OrganGimmick.HeartbeatPulse && _sim.IsHeartbeatSurge)
            {
                float alpha = Math.Clamp(_sim.HeartbeatActiveTimer / 1.25f, 0f, 1f) * 0.24f;
                BioVisualCraft.DrawSoftRing(this, frameRect.GetCenter(), MathF.Min(frameRect.Size.X, frameRect.Size.Y) * (0.58f - alpha * 0.4f), new Color(1.0f, 0.18f, 0.34f, alpha * 2.2f));
            }
            else if (_sim.ActiveBlueprint.Gimmick == OrganGimmick.ArterialCurrent)
            {
                string arrow = _sim.CurrentDirX > 0 ? ">>>" : "<<<";
                float scroll = (_timeSec * 0.18f * _sim.CurrentDirX) % 1f;
                if (scroll < 0f) scroll += 1f;
                Color flowCol = new Color(0.28f, 0.96f, 0.94f, 0.18f);
                for (int row = 0; row < 4; row++)
                {
                    float y = frameRect.Position.Y + frameRect.Size.Y * (0.18f + row * 0.21f);
                    for (int col = 0; col < 3; col++)
                    {
                        float x = frameRect.Position.X + frameRect.Size.X * ((scroll + col * 0.33f) % 1f);
                        DrawCenteredText(this, new Vector2(x, y), arrow, Math.Max(14, (int)(unit * 2.4f)), flowCol);
                    }
                }
            }
            else if (_sim.ActiveBlueprint.Gimmick == OrganGimmick.MutagenVortex)
            {
                Vector2 vc = toScreen(_sim.VortexCenter);
                for (int k = 1; k <= 3; k++)
                {
                    float rr = unit * (9f + k * 8.5f);
                    DrawArc(vc, rr, _timeSec * (1.2f / k) + k, _timeSec * (1.2f / k) + k + Mathf.Pi * 1.3f, 36, new Color(0.72f, 0.34f, 1.0f, 0.20f / k), 2.2f, true);
                }
            }
            else if (_sim.ActiveBlueprint.Gimmick == OrganGimmick.BileTide && (_sim.BileSweep.IsTelegraphing || _sim.BileSweep.IsActive))
            {
                var sw = _sim.BileSweep;
                float halfPx = sw.HalfWidthCells * unit;
                Rect2 lane = sw.IsHorizontal
                    ? new Rect2(frameRect.Position.X, frameRect.Position.Y + sw.BandPos * frameRect.Size.Y - halfPx, frameRect.Size.X, halfPx * 2f)
                    : new Rect2(frameRect.Position.X + sw.BandPos * frameRect.Size.X - halfPx, frameRect.Position.Y, halfPx * 2f, frameRect.Size.Y);
                if (sw.IsTelegraphing)
                {
                    float blink = 0.35f + 0.35f * MathF.Sin(_timeSec * 22f);
                    DrawRect(lane, new Color(0.72f, 1.0f, 0.16f, 0.14f * blink), true);
                    DrawRect(lane, new Color(0.84f, 1.0f, 0.22f, 0.72f * blink), false, 2.2f);
                    DrawCenteredText(this, lane.GetCenter(), "BILE INCOMING", Math.Max(12, (int)(unit * 1.6f)), new Color(0.92f, 1.0f, 0.38f, 0.90f));
                }
                else
                {
                    DrawRect(lane, new Color(0.54f, 0.96f, 0.12f, 0.32f), true);
                    DrawRect(lane, new Color(0.92f, 1.0f, 0.26f, 0.88f), false, 2.8f);
                }
            }

            // Render interactive Organ Gimmick Hazards!
            foreach (var h in _sim.Hazards)
            {
                Vector2 hp = toScreen(h.Position);
                float pulse = 1f + 0.10f * MathF.Sin(h.PulsePhase);
                float hr = h.Radius * unit * pulse;
                switch (h.Kind)
                {
                    case StageHazardKind.MiasmaCloud:
                        BioVisualCraft.DrawSoftGlow(this, hp, hr * 1.38f, new Color(0.24f, 1.0f, 0.44f, 0.34f));
                        BioVisualCraft.DrawSoftGlow(this, hp + new Vector2(hr * 0.32f, -hr * 0.18f), hr * 0.92f, new Color(0.56f, 1.0f, 0.26f, 0.24f));
                        DrawArc(hp, hr * 0.94f, _timeSec * 0.6f, _timeSec * 0.6f + Mathf.Pi * 1.6f, 28, new Color(0.45f, 1.0f, 0.56f, 0.38f), 1.8f, true);
                        DrawCenteredText(this, hp, "MIASMA", Math.Max(10, (int)(unit * 1.2f)), new Color(0.66f, 1.0f, 0.72f, 0.85f));
                        break;

                    case StageHazardKind.SynapticPylon:
                        BioVisualCraft.DrawSoftGlow(this, hp, hr * 1.9f, new Color(0.28f, 0.72f, 1.0f, 0.38f));
                        BioVisualCraft.DrawSoftRing(this, hp, hr * 1.45f, new Color(1.0f, 0.88f, 0.34f, 0.62f));
                        DrawHex(hp, hr * 0.92f, h.PulsePhase * 0.35f, new Color(0.08f, 0.26f, 0.58f, 0.92f), new Color(0.45f, 0.94f, 1.0f));
                        DrawCircle(hp, hr * 0.28f, new Color(1.0f, 0.92f, 0.46f));
                        DrawCenteredText(this, hp + new Vector2(0f, -hr * 1.25f), "RELAY", Math.Max(10, (int)(unit * 1.2f)), new Color(0.62f, 0.96f, 1.0f));
                        break;

                    case StageHazardKind.VolatileCell:
                        BioVisualCraft.DrawSoftGlow(this, hp, hr * 1.95f, new Color(1.0f, 0.44f, 0.16f, 0.42f));
                        DrawArc(hp, hr * 1.15f, -h.PulsePhase, -h.PulsePhase + Mathf.Pi * 1.4f, 24, new Color(1.0f, 0.82f, 0.28f, 0.88f), 2.2f, true);
                        DrawCircle(hp, hr * 0.72f, new Color(0.48f, 0.10f, 0.08f, 0.92f));
                        DrawDiamond(hp, hr * 0.48f, _timeSec * 2.5f, new Color(1.0f, 0.56f, 0.18f));
                        DrawCenteredText(this, hp + new Vector2(0f, -hr * 1.25f), "BLAST", Math.Max(10, (int)(unit * 1.2f)), new Color(1.0f, 0.88f, 0.40f));
                        break;

                    case StageHazardKind.MarrowCrystal:
                        BioVisualCraft.DrawSoftGlow(this, hp, hr * 2.0f, new Color(1.0f, 0.82f, 0.28f, 0.44f));
                        BioVisualCraft.DrawSoftRing(this, hp, hr * 1.42f, new Color(1.0f, 0.94f, 0.58f, 0.68f));
                        DrawDiamond(hp, hr * 0.95f, h.PulsePhase * 0.45f, new Color(1.0f, 0.78f, 0.24f, 0.94f));
                        DrawDiamond(hp, hr * 0.48f, -h.PulsePhase * 0.8f, Colors.White);
                        DrawCenteredText(this, hp + new Vector2(0f, -hr * 1.3f), "CRYSTAL", Math.Max(10, (int)(unit * 1.2f)), new Color(1.0f, 0.94f, 0.54f));
                        break;

                    case StageHazardKind.BileVent:
                        BioVisualCraft.DrawSoftGlow(this, hp, hr * 2.0f, new Color(0.66f, 1.0f, 0.16f, 0.44f));
                        BioVisualCraft.DrawSoftRing(this, hp, hr * 1.40f, new Color(0.95f, 0.88f, 0.24f, 0.78f));
                        DrawHex(hp, hr * 0.92f, h.PulsePhase * 0.3f, new Color(0.24f, 0.44f, 0.06f, 0.94f), new Color(0.78f, 1.0f, 0.22f));
                        DrawCircle(hp, hr * 0.34f, new Color(1.0f, 0.92f, 0.28f));
                        DrawCenteredText(this, hp + new Vector2(0f, -hr * 1.3f), "BILE VENT", Math.Max(10, (int)(unit * 1.2f)), new Color(0.86f, 1.0f, 0.34f));
                        break;

                    case StageHazardKind.PressureWell:
                        BioVisualCraft.DrawSoftGlow(this, hp, hr * 1.32f, new Color(0.22f, 0.78f, 1.0f, 0.26f));
                        DrawArc(hp, hr * 0.92f, _timeSec * 0.8f, _timeSec * 0.8f + Mathf.Pi * 1.6f, 36, new Color(0.45f, 0.92f, 1.0f, 0.62f), 2.2f, true);
                        DrawArc(hp, hr * 0.58f, -_timeSec * 1.2f, -_timeSec * 1.2f + Mathf.Pi * 1.4f, 28, new Color(1.0f, 0.60f, 0.70f, 0.55f), 1.8f, true);
                        DrawCenteredText(this, hp, "SLOW WELL", Math.Max(10, (int)(unit * 1.15f)), new Color(0.68f, 0.96f, 1.0f, 0.86f));
                        break;
                }
            }
        }

        private void DrawSectorIntroBanner(CanvasItem ci, Rect2 frameRect, float unit)
        {
            if (_sim == null) return;
            float t = _sim.StageBannerTimer;
            float alpha = t > 2.4f ? (2.8f - t) / 0.4f : (t < 0.55f ? t / 0.55f : 1.0f);
            alpha = Math.Clamp(alpha, 0f, 1f);

            var bp = _sim.ActiveBlueprint;
            float bw = frameRect.Size.X < 760f
                ? Math.Clamp(frameRect.Size.X * 0.90f, 300f, MathF.Max(300f, frameRect.Size.X - 20f))
                : Math.Clamp(frameRect.Size.X * 0.64f, 340f, 620f);
            float bh = Math.Clamp(frameRect.Size.Y * 0.145f, 62f, 82f);
            Rect2 box = new Rect2(frameRect.Position.X + (frameRect.Size.X - bw) * 0.5f, frameRect.Position.Y + 14f, bw, bh);

            ci.DrawRect(box, new Color(0.02f, 0.045f, 0.10f, 0.88f * alpha), true);
            ci.DrawRect(box, new Color(0.38f, 0.94f, 1.0f, 0.90f * alpha), false, 2.2f);
            ci.DrawLine(box.Position, new Vector2(box.End.X, box.Position.Y), new Color(1.0f, 0.88f, 0.36f, 0.92f * alpha), 2.8f);

            float cx = box.Position.X + bw * 0.5f;
            DrawCenteredText(ci, new Vector2(cx, box.Position.Y + bh * 0.28f), bp.SectorTitle, Math.Clamp((int)(unit * 2.5f), 16, 24), new Color(0.45f, 0.98f, 1.0f, alpha));
            string mutLabel = bp.CombinedMutatorLabel();
            string subLine = !string.IsNullOrEmpty(mutLabel)
                ? $"BOSS: {bp.BossBannerSummary()}  |  {bp.GimmickTitle}  |  {mutLabel}"
                : $"BOSS: {bp.BossBannerSummary()}  |  {bp.GimmickTitle}";
            DrawCenteredText(ci, new Vector2(cx, box.Position.Y + bh * 0.56f), subLine, Math.Clamp((int)(unit * 1.48f), 10, 15), new Color(1.0f, 0.88f, 0.38f, alpha));
            string hintLine = !string.IsNullOrEmpty(bp.SecondaryMutatorHint)
                ? $"{bp.GimmickHint} [{bp.MutatorHint} | {bp.SecondaryMutatorHint}]"
                : (bp.Mutator != StageMutator.None ? $"{bp.GimmickHint} [{bp.MutatorHint}]" : bp.GimmickHint);
            DrawCenteredText(ci, new Vector2(cx, box.Position.Y + bh * 0.82f), hintLine, Math.Clamp((int)(unit * 1.30f), 10, 14), new Color(0.88f, 0.95f, 1.0f, alpha * 0.92f));
        }

        private void DrawKillSpotlight(CanvasItem ci, Rect2 frameRect, KillInfo kill, float unit, Func<Vec2, Vector2> toScreen)
        {
            // Dim background so eyes snap straight to killer + impact point
            ci.DrawRect(frameRect, new Color(0.02f, 0.0f, 0.04f, 0.48f), true);

            Vector2 killerPt = toScreen(kill.KillerPos);
            Vector2 impactPt = toScreen(kill.ImpactPos);
            float pulse = 1f + 0.16f * MathF.Sin(_timeSec * 28f);

            // Re-draw severed trail on top in blazing fractured crimson-white
            if (kill.FrozenTrailSnapshot.Count > 1)
            {
                var pts = new Vector2[kill.FrozenTrailSnapshot.Count];
                for (int i = 0; i < kill.FrozenTrailSnapshot.Count; i++)
                    pts[i] = toScreen(new Vec2(kill.FrozenTrailSnapshot[i].X + 0.5f, kill.FrozenTrailSnapshot[i].Y + 0.5f));
                ci.DrawPolyline(pts, new Color(1.0f, 0.16f, 0.28f, 0.95f), MathF.Max(4.5f, unit * 1.1f), true);
                ci.DrawPolyline(pts, new Color(1.0f, 0.88f, 0.90f, 0.95f), MathF.Max(1.8f, unit * 0.42f), true);
            }

            // Line linking killer -> exact sever/impact point
            if (killerPt.DistanceTo(impactPt) > 4f)
            {
                ci.DrawLine(killerPt, impactPt, new Color(1.0f, 0.84f, 0.28f, 0.95f), 3.0f, true);
            }

            // Pulsing crimson target reticle around the KILLER
            float retR = unit * 5.2f * pulse;
            BioVisualCraft.DrawSoftGlow(ci, killerPt, retR * 1.4f, new Color(1.0f, 0.15f, 0.28f, 0.30f));
            ci.DrawArc(killerPt, retR, 0f, Mathf.Tau, 40, new Color(1.0f, 0.24f, 0.36f, 0.98f), 3.2f, true);
            ci.DrawArc(killerPt, retR * 0.72f, _timeSec * 4f, _timeSec * 4f + Mathf.Pi * 1.4f, 28, new Color(1.0f, 0.88f, 0.36f, 0.95f), 2.2f, true);

            // Bold X crosshair on exact impact point
            float xr = unit * 2.2f * pulse;
            ci.DrawLine(impactPt + new Vector2(-xr, -xr), impactPt + new Vector2(xr, xr), Colors.White, 3.2f, true);
            ci.DrawLine(impactPt + new Vector2(xr, -xr), impactPt + new Vector2(-xr, xr), Colors.White, 3.2f, true);
            DrawCenteredText(ci, killerPt + new Vector2(0f, -retR - 14f), $"KILLER: {kill.KillerName}", Math.Clamp((int)(unit * 2.2f), 14, 21), new Color(1.0f, 0.90f, 0.38f));

            // Compact Kill Stamp (short & instant readability, zero wall of text!)
            float bannerH = Math.Clamp(frameRect.Size.Y * 0.11f, 46f, 64f);
            float bannerW = frameRect.Size.X < 760f
                ? Math.Clamp(frameRect.Size.X * 0.90f, 280f, MathF.Max(280f, frameRect.Size.X - 20f))
                : Math.Clamp(frameRect.Size.X * 0.52f, 280f, 460f);
            Rect2 banner = new Rect2(frameRect.Position.X + (frameRect.Size.X - bannerW) * 0.5f, frameRect.Position.Y + 18f, bannerW, bannerH);
            ci.DrawRect(banner, new Color(0.14f, 0.02f, 0.06f, 0.94f), true);
            ci.DrawRect(banner, new Color(1.0f, 0.24f, 0.38f, 0.96f), false, 2.5f);

            Vector2 centerTop = new Vector2(banner.Position.X + banner.Size.X * 0.5f, banner.Position.Y + bannerH * 0.38f);
            Vector2 centerBot = new Vector2(banner.Position.X + banner.Size.X * 0.5f, banner.Position.Y + bannerH * 0.74f);
            DrawCenteredText(ci, centerTop, kill.CauseSummary, Math.Clamp((int)(frameRect.Size.X * 0.024f), 15, 22), new Color(1.0f, 0.38f, 0.46f));
            DrawCenteredText(ci, centerBot, kill.CounterTip, Math.Clamp((int)(frameRect.Size.X * 0.015f), 11, 14), new Color(1.0f, 0.92f, 0.64f));
        }

        private void DrawVirus(VirusEntity v, Vector2 pos, float unit, Func<Vec2, Vector2> toScreen)
        {
            if (_sim == null) return;
            float r = v.Radius * unit;
            float wob = 1f + 0.08f * MathF.Sin(v.WobblePhase);
            bool frozen = _sim.IsCryoFrozen || v.ChilledTimer > 0f;
            Texture2D? sprite = BioSpriteVault.ForVirus(v.Kind);

            Color glowCol = frozen
                ? new Color(0.45f, 0.94f, 1.0f)
                : v.Kind switch
                {
                    VirusKind.SporeMite      => new Color(1.0f, 0.26f, 0.76f),
                    VirusKind.PhageHunter    => new Color(1.0f, 0.48f, 0.16f),
                    VirusKind.Spitter        => new Color(0.42f, 1.0f, 0.24f),
                    VirusKind.MitosisBlob    => new Color(0.76f, 0.36f, 1.0f),
                    VirusKind.NecroCreeper   => new Color(1.0f, 0.26f, 0.34f),
                    VirusKind.CarapaceCoccus => new Color(0.32f, 0.92f, 1.0f),
                    VirusKind.PhaseLancer    => new Color(0.84f, 0.36f, 1.0f),
                    VirusKind.BroodCarrier   => new Color(1.0f, 0.56f, 0.26f),
                    VirusKind.LeechDrainer   => new Color(0.96f, 0.22f, 0.78f),
                    VirusKind.VortexMaw      => new Color(0.28f, 0.84f, 1.0f),
                    VirusKind.TrailStalker   => new Color(1.0f, 0.36f, 0.14f),
                    VirusKind.PrismWeaver    => new Color(0.86f, 0.44f, 1.0f),
                    _ => new Color(0.95f, 0.4f, 0.8f)
                };

            // Altitude drop-shadow + silky volumetric bioluminescent under-glow (Wyrm-Morph style!)
            BioVisualCraft.DrawDropShadow(this, pos, r * 1.35f, 0.48f);
            BioVisualCraft.DrawSoftGlow(this, pos, r * 2.55f * wob, new Color(glowCol.R, glowCol.G, glowCol.B, 0.34f));

            // Elite golden-crowned virus aura!
            if (v.IsElite)
            {
                BioVisualCraft.DrawSoftRing(this, pos, r * 2.05f * wob, new Color(1.0f, 0.88f, 0.30f, 0.88f));
                DrawArc(pos, r * 1.45f * wob, _timeSec * 2.2f, _timeSec * 2.2f + Mathf.Pi * 1.4f, 24, new Color(1.0f, 0.92f, 0.45f, 0.92f), 2.2f, true);
            }

            // Telegraph overlays (Phage Hunter red lock-on laser, Spitter charge halo)
            if (v.Kind == VirusKind.PhageHunter && v.TelegraphTimer > 0f)
            {
                Vector2 aim = pos + new Vector2(v.TargetDir.X, v.TargetDir.Y) * (unit * 18f);
                DrawLine(pos, aim, new Color(1.0f, 0.24f, 0.14f, 0.88f), 2.5f, true);
                BioVisualCraft.DrawSoftRing(this, pos, r * 2.2f, new Color(1.0f, 0.56f, 0.20f, 0.92f));
            }
            else if (v.Kind == VirusKind.Spitter && v.TelegraphTimer > 0f)
            {
                BioVisualCraft.DrawSoftRing(this, pos, r * 2.15f, new Color(0.74f, 1.0f, 0.38f, 0.94f));
            }
            else if (v.Kind == VirusKind.CarapaceCoccus && v.TelegraphTimer > 0f)
            {
                float charge = Math.Clamp(1f - v.TelegraphTimer / 0.85f, 0f, 1f);
                DrawArc(pos, unit * 8.2f * (0.4f + 0.6f * charge), 0f, Mathf.Tau, 36, new Color(1.0f, 0.78f, 0.22f, 0.85f), 2.6f, true);
            }
            else if (v.Kind == VirusKind.CarapaceCoccus && v.ShockRingTimer > 0f)
            {
                float alpha = Math.Clamp(v.ShockRingTimer / 0.45f, 0f, 1f);
                BioVisualCraft.DrawSoftRing(this, pos, v.ShockRingRadius * unit, new Color(1.0f, 0.62f, 0.22f, alpha));
            }
            else if (v.Kind == VirusKind.PhaseLancer && v.TelegraphTimer > 0f)
            {
                Vector2 wt = toScreen(v.WarpTarget);
                DrawLine(pos, wt, new Color(0.86f, 0.42f, 1.0f, 0.75f), 2.0f, true);
                BioVisualCraft.DrawSoftRing(this, wt, r * 1.4f, new Color(0.42f, 0.96f, 1.0f, 0.88f));
            }
            else if (v.Kind == VirusKind.BroodCarrier && v.TelegraphTimer > 0f)
            {
                BioVisualCraft.DrawSoftRing(this, pos, r * 2.25f, new Color(1.0f, 0.48f, 0.68f, 0.92f));
            }
            else if (v.Kind == VirusKind.LeechDrainer && v.IsSiphoning)
            {
                Vector2 pp = toScreen(_sim.Player.VisualPos);
                float blink = 0.65f + 0.35f * MathF.Sin(_timeSec * 22f);
                DrawLine(pos, pp, new Color(0.98f, 0.22f, 0.74f, 0.36f * blink), MathF.Max(5f, unit * 1.3f), true);
                DrawLine(pos, pp, new Color(1.0f, 0.78f, 0.94f, 0.86f * blink), 1.8f, true);
            }
            else if (v.Kind == VirusKind.VortexMaw && (v.TelegraphTimer > 0f || v.GravityPulseTimer > 0f))
            {
                bool active = v.GravityPulseTimer > 0f;
                float ringR = active ? unit * (14f + 4f * MathF.Sin(_timeSec * 10f)) : unit * (20f * Math.Clamp(v.TelegraphTimer / 0.95f, 0.2f, 1f));
                Color vc = active ? new Color(0.32f, 0.92f, 1.0f, 0.55f) : new Color(0.54f, 0.64f, 1.0f, 0.72f);
                DrawArc(pos, ringR, _timeSec * 4.5f, _timeSec * 4.5f + Mathf.Pi * 1.5f, 36, vc, 2.4f, true);
                DrawArc(pos, ringR * 0.65f, -_timeSec * 6.0f, -_timeSec * 6.0f + Mathf.Pi * 1.3f, 28, new Color(vc.R, vc.G, vc.B, vc.A * 0.85f), 2.0f, true);
            }
            else if (v.Kind == VirusKind.TrailStalker && _sim.Player.IsCutting && _sim.Player.TrailCells.Count > 0)
            {
                var midCell = _sim.Player.TrailCells[_sim.Player.TrailCells.Count / 2];
                Vector2 target = toScreen(new Vec2(midCell.X + 0.5f, midCell.Y + 0.5f));
                Vector2 aimDir = (target - pos).Normalized();
                DrawLine(pos, pos + aimDir * (r * 2.2f), new Color(1.0f, 0.34f, 0.14f, 0.68f), 2.2f, true);
            }
            else if (v.Kind == VirusKind.PrismWeaver && (v.TelegraphTimer > 0f || v.LinkVisualTimer > 0f))
            {
                Vector2 lt = toScreen(v.LinkTargetPos);
                float blink = 0.55f + 0.45f * MathF.Sin(_timeSec * 24f);
                DrawLine(pos, lt, new Color(0.92f, 0.42f, 1.0f, 0.78f * blink), 2.2f, true);
                DrawCircle(lt, unit * 1.3f, new Color(0.45f, 0.96f, 1.0f, 0.85f * blink));
            }

            // Articulated trailing glowing worm segments behind painted Necro Worm head!
            if (v.Kind == VirusKind.NecroCreeper && v.BodySegments.Count > 1)
            {
                for (int s = v.BodySegments.Count - 1; s >= 1; s--)
                {
                    Vector2 sp = toScreen(v.BodySegments[s]);
                    float sr = r * (0.86f - s * 0.12f);
                    BioVisualCraft.DrawDropShadow(this, sp, sr * 1.1f, 0.38f);
                    BioVisualCraft.DrawSoftGlow(this, sp, sr * 1.9f, new Color(glowCol.R, glowCol.G, glowCol.B, 0.30f));
                    DrawCircle(sp, sr, frozen ? new Color(0.35f, 0.82f, 0.95f, 0.95f) : new Color(0.68f, 0.14f, 0.22f, 0.96f));
                    DrawArc(sp, sr, 0f, Mathf.Tau, 18, new Color(1.0f, 0.68f, 0.24f, 0.94f), 2.0f, true);
                    DrawCircle(sp, sr * 0.36f, new Color(1.0f, 0.86f, 0.44f));
                }
            }

            if (sprite != null)
            {
                Vec2 dirVec = v.TelegraphTimer > 0f && v.Kind == VirusKind.PhageHunter ? v.TargetDir : v.Velocity.Normalized();
                float velAng = MathF.Atan2(dirVec.Y, dirVec.X);
                float rot = v.Kind switch
                {
                    VirusKind.SporeMite      => velAng,
                    VirusKind.NecroCreeper   => velAng,
                    VirusKind.PhaseLancer    => velAng,
                    VirusKind.PhageHunter    => velAng + Mathf.Pi * 0.5f,
                    VirusKind.Spitter        => -v.WobblePhase * 0.24f,
                    VirusKind.MitosisBlob    => v.WobblePhase * 0.20f,
                    VirusKind.CarapaceCoccus => v.WobblePhase * 0.16f,
                    VirusKind.BroodCarrier   => -v.WobblePhase * 0.10f,
                    VirusKind.LeechDrainer   => velAng,
                    VirusKind.VortexMaw      => _timeSec * (v.GravityPulseTimer > 0f ? 4.2f : 1.2f),
                    VirusKind.TrailStalker   => velAng,
                    VirusKind.PrismWeaver    => -v.WobblePhase * 0.25f,
                    _ => 0f
                };

                float scaleFactor = v.Kind switch
                {
                    VirusKind.SporeMite      => 3.7f,
                    VirusKind.PhageHunter    => 3.5f,
                    VirusKind.Spitter        => 3.35f * (v.TelegraphTimer > 0f ? 1.18f : 1.0f),
                    VirusKind.MitosisBlob    => 3.35f,
                    VirusKind.NecroCreeper   => 3.25f,
                    VirusKind.CarapaceCoccus => 3.35f,
                    VirusKind.PhaseLancer    => 3.85f,
                    VirusKind.BroodCarrier   => 3.25f * (v.TelegraphTimer > 0f ? 1.14f : 1.0f),
                    VirusKind.LeechDrainer   => 3.45f,
                    VirusKind.VortexMaw      => 3.40f * (v.GravityPulseTimer > 0f ? 1.12f : 1.0f),
                    VirusKind.TrailStalker   => 3.35f,
                    VirusKind.PrismWeaver    => 3.35f * (v.TelegraphTimer > 0f ? 1.12f : 1.0f),
                    _ => 3.3f
                };

                Color mod = frozen
                    ? new Color(0.58f, 0.96f, 1.15f)
                    : v.TelegraphTimer > 0f
                        ? new Color(1.25f, 1.18f, 1.08f)
                        : Colors.White;

                BioVisualCraft.DrawRotatedSprite(this, sprite, pos, r * scaleFactor * wob, rot, mod);
                return;
            }

            // Fallback silhouette if texture unavailable
            DrawCircle(pos, r, glowCol);
        }

        private void DrawBoss(BossEntity boss, Vector2 pos, Vector2 playerScreenPos, float unit)
        {
            if (_sim == null) return;
            float r = boss.Radius * unit;
            float windup = boss.WindupProgress;

            // 3-Stage Boss Wind-Up Tells (Wyrm-Morph style: coil pullback -> converging runes -> snap lunge!)
            Vector2 drawPos = pos;
            if (windup > 0f)
            {
                Vector2 lungeVec = new Vector2(boss.LungeDir.X, boss.LungeDir.Y);
                if (windup < 0.45f)
                {
                    float t1 = windup / 0.45f;
                    drawPos -= lungeVec * (unit * 2.6f * t1);
                }
                else
                {
                    float t2 = (windup - 0.45f) / 0.55f;
                    drawPos -= lungeVec * (unit * 2.6f * (1f - t2 * 0.4f));
                    float ringR = r * (2.75f - 1.45f * t2);
                    BioVisualCraft.DrawSoftRing(this, drawPos, ringR * 1.15f, new Color(1.0f, 0.86f, 0.34f, 0.85f));
                    DrawArc(drawPos, ringR, 0f, Mathf.Tau, 36, new Color(1.0f, 0.86f, 0.34f, 0.95f), 2.8f, true);
                    DrawArc(drawPos, ringR * 0.72f, _timeSec * 8f, _timeSec * 8f + Mathf.Pi * 1.4f, 28, new Color(1.0f, 0.20f, 0.38f, 0.96f), 2.6f, true);
                }
                Vector2 aimEnd = drawPos + lungeVec * (unit * (18f + windup * 15f));
                DrawLine(drawPos, aimEnd, new Color(1.0f, 0.22f, 0.38f, 0.45f + windup * 0.52f), 2.6f + windup * 2.2f, true);
            }

            Color coreCol = _sim.IsCryoFrozen || boss.ChilledTimer > 0f
                ? new Color(0.45f, 0.92f, 1.0f)
                : boss.StunTimer > 0f
                    ? new Color(1.0f, 0.86f, 0.34f)
                    : boss.IsTwin
                        ? new Color(0.46f, 0.42f, 1.0f)
                        : boss.Kind switch
                        {
                            OrganBossKind.VascularLeech => new Color(0.98f, 0.18f, 0.32f),
                            OrganBossKind.AlveolarSpore => new Color(0.32f, 0.98f, 0.56f),
                            OrganBossKind.MyelinWeaver  => new Color(0.28f, 0.78f, 1.0f),
                            OrganBossKind.CytokineTwins => new Color(0.96f, 0.28f, 0.88f),
                            OrganBossKind.PrionCrystal  => new Color(1.0f, 0.76f, 0.22f),
                            OrganBossKind.HepaticHydra  => new Color(0.56f, 1.0f, 0.22f),
                            OrganBossKind.RenalColossus => new Color(0.28f, 0.88f, 1.0f),
                            _ => _sim.IsBossEnraged ? new Color(1.0f, 0.12f, 0.28f) : new Color(1.0f, 0.20f, 0.54f)
                        };

            // Altitude drop-shadow + rich bioluminescent radial bloom pool underneath the living boss Sprite2D!
            float pulse = 1f + 0.06f * MathF.Sin(boss.PulsePhase);
            BioVisualCraft.DrawDropShadow(this, drawPos, r * 1.85f, 0.58f);
            BioVisualCraft.DrawSoftGlow(this, drawPos, r * 3.1f * pulse, new Color(coreCol.R, coreCol.G, coreCol.B, _sim.IsBossEnraged ? 0.50f : 0.36f));
            if (_sim.IsBossEnraged || boss.StunTimer > 0f)
            {
                BioVisualCraft.DrawSoftRing(this, drawPos, r * 1.95f * pulse, new Color(coreCol.R, coreCol.G, coreCol.B, 0.65f));
            }
            if (boss.PhaseBlinkFlash > 0.05f)
            {
                BioVisualCraft.DrawSoftRing(this, drawPos, r * (1.4f + boss.PhaseBlinkFlash * 2.1f), new Color(1.0f, 0.92f, 0.48f, boss.PhaseBlinkFlash));
            }
        }

        private void DrawWallPhage(Vector2 pos, float unit)
        {
            if (_sim == null) return;
            float r = unit * 2.25f;
            Color pc = _sim.IsCryoFrozen ? new Color(0.55f, 0.94f, 1.0f) : new Color(1.0f, 0.44f, 0.14f);
            BioVisualCraft.DrawDropShadow(this, pos, r * 1.3f, 0.45f);
            BioVisualCraft.DrawSoftGlow(this, pos, r * 2.5f, new Color(pc.R, pc.G, pc.B, 0.45f));

            Texture2D? saw = BioSpriteVault.WallPhageSaw;
            if (saw != null)
            {
                Color mod = _sim.IsCryoFrozen ? new Color(0.55f, 0.94f, 1.15f) : Colors.White;
                BioVisualCraft.DrawRotatedSprite(this, saw, pos, r * 3.1f, _timeSec * 5.2f, mod);
                return;
            }
            DrawDiamond(pos, r * 0.92f, _timeSec * 3.5f, pc);
        }

        private void DrawPlayer(Vector2 pos, float unit)
        {
            if (_sim == null) return;
            var p = _sim.Player;
            float r = unit * 2.0f;

            // Altitude drop-shadow + glowing thruster aura under the living Nanobot Scalpel sprite!
            Color hullCol = p.IsOverdriveActive
                ? new Color(1.0f, 0.86f, 0.32f)
                : p.AntibodyLaserTimer > 0f
                    ? new Color(1.0f, 0.54f, 0.28f)
                    : new Color(0.36f, 0.98f, 1.0f);

            BioVisualCraft.DrawDropShadow(this, pos, r * 1.65f, 0.54f);
            BioVisualCraft.DrawSoftGlow(this, pos, r * 2.95f, new Color(hullCol.R, hullCol.G, hullCol.B, p.IsOverdriveActive ? 0.58f : 0.40f));

            if (p.InvulnerableTimer > 0f && ((int)(_timeSec * 16f) % 2 == 0))
            {
                BioVisualCraft.DrawSoftRing(this, pos, r * 2.1f, new Color(1f, 1f, 1f, 0.78f));
            }

            // Perimeter Membrane Shield Ring + clear Low Shield alert!
            if (!p.IsCutting && p.Shield > 0f)
            {
                float ratio = p.Shield / _sim.Config.MaxShield;
                Color shieldCol = p.AntibodyLaserTimer > 0f
                    ? new Color(1.0f, 0.56f, 0.24f, 0.92f)
                    : ratio > 0.28f
                        ? new Color(0.28f, 0.96f, 1.0f, 0.84f)
                        : new Color(1.0f, 0.26f, 0.34f, 0.96f);
                DrawArc(pos, r * 1.88f, -Mathf.Pi * 0.5f, -Mathf.Pi * 0.5f + Mathf.Tau * ratio, 28, shieldCol, 3.0f, true);

                if (!_sim.IsPerimeterSafe && ratio <= 0.25f && !_sim.IsInHitFreeze)
                {
                    DrawCenteredText(this, pos + new Vector2(0f, -r * 2.4f), "SHIELD LOW!", Math.Max(10, (int)(unit * 1.35f)), new Color(1.0f, 0.42f, 0.48f));
                }
            }
            else if (!_sim.IsPerimeterSafe && !p.IsCutting && p.Shield <= 0f && !_sim.IsInHitFreeze)
            {
                DrawCenteredText(this, pos + new Vector2(0f, -r * 2.4f), "0% SHIELD!", Math.Max(10, (int)(unit * 1.35f)), new Color(1.0f, 0.26f, 0.36f));
            }

            if (p.IsFilamentShielded || _sim.IsPhaseDashing)
            {
                Color sCol = _sim.IsPhaseDashing ? new Color(0.76f, 0.42f, 1.0f) : new Color(0.24f, 1.0f, 0.78f);
                BioVisualCraft.DrawSoftGlow(this, pos, r * 2.5f, new Color(sCol.R, sCol.G, sCol.B, 0.48f));
                DrawArc(pos, r * 2.05f, 0f, Mathf.Tau, 28, new Color(sCol.R, sCol.G, sCol.B, 0.98f), 2.8f, true);
            }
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

        private void DrawCenteredText(CanvasItem ci, Vector2 pos, string text, int size, Color color)
        {
            Font font = _labelFont;
            Vector2 sz = font.GetStringSize(text, HorizontalAlignment.Center, -1, size);
            Vector2 drawPos = pos + new Vector2(-sz.X * 0.5f, sz.Y * 0.32f);
            ci.DrawStringOutline(font, drawPos + new Vector2(0f, 1.5f), text, HorizontalAlignment.Left, -1, size, 4, new Color(0.01f, 0.02f, 0.05f, color.A * 0.88f));
            ci.DrawString(font, drawPos, text, HorizontalAlignment.Left, -1, size, color);
        }

        private void DrawCenteredText(Vector2 pos, string text, int size, Color color) =>
            DrawCenteredText(this, pos, text, size, color);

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

        private void AddCallout(Vector2 pos, string text, Color color, Texture2D? icon = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _callouts.Add(new FloatingCallout { GridPos = pos, Text = text, Color = color, Icon = icon });
        }
    }
}

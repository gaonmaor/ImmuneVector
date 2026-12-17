using System;
using System.Collections.Generic;
using Godot;
using ImmuneVector.Audio;
using ImmuneVector.Core;
using ImmuneVector.InputSystem;
using ImmuneVector.Rendering;
using ImmuneVector.UI;

namespace ImmuneVector
{
    public enum TouchDeckVisibilityMode
    {
        Auto,
        AlwaysOn,
        Off
    }

    public enum ModalSubPage
    {
        Main,
        Settings,
        FieldGuide
    }

    public partial class Main : Node2D
    {
        public const string GameVersion = "v0.2.0";
        public const string StudioName = "Wonky Wolf Games";

        private GameSimulation _sim = null!;
        private TriInputRouter _input = null!;
        private BoardRenderer _renderer = null!;
        private BioAudioEngine _audio = null!;
        private StudioSplashOverlay _splash = null!;

        private CanvasLayer _uiLayer = null!;
        private Control _rootUi = null!;
        private TouchDeck _touchDeck = null!;

        private Font _fontBold = null!;
        private Font _fontSemi = null!;
        private Texture2D? _studioIconTex;

        // Top HUD & Side Guide
        private PanelContainer _topHudBar = null!;
        private Label _lblSector = null!;
        private Label _lblCleared = null!;
        private ClearanceBar _clearanceBar = null!;
        private Label _lblScore = null!;
        private Label _lblLives = null!;
        private Label _lblShield = null!;
        private Label _lblClot = null!;
        private Label _lblViruses = null!;
        private Label _lblBuffs = null!;
        private Label _lblPrompt = null!;
        private Button _btnPause = null!;
        private PanelContainer _sideGuidePanel = null!;

        // Polished Branded Menu Modal
        private ColorRect _modalBackdrop = null!;
        private PanelContainer _modalCard = null!;
        private TextureRect _modalStudioLogo = null!;
        private Label _modalStudioTag = null!;
        private Label _modalTitle = null!;
        private Label _modalSubtitle = null!;
        private PanelContainer _modalInfoBox = null!;
        private Label _modalBody = null!;

        // Main menu action containers
        private VBoxContainer _pageMain = null!;
        private Button _btnPrimary = null!;
        private Button _btnSecondary = null!;
        private HBoxContainer _subButtonsRow = null!;
        private Button _btnOpenSettings = null!;
        private Button _btnOpenGuide = null!;
        private Button _btnReplayIntro = null!;

        // Settings sub-page
        private VBoxContainer _pageSettings = null!;
        private Button _btnDiveMode = null!;
        private Button _btnTouchMode = null!;
        private Button _btnTouchSteer = null!;
        private Button _btnMute = null!;
        private Button _btnHaptics = null!;
        private Button _btnSettingsBack = null!;

        // Field Guide sub-page
        private VBoxContainer _pageGuide = null!;
        private Button _btnGuideBack = null!;

        private Label _modalFooter = null!;

        private TouchDeckVisibilityMode _touchVisibility = TouchDeckVisibilityMode.Auto;
        private SimPhase _lastDisplayedPhase = (SimPhase)255;
        private ModalSubPage _modalPage = ModalSubPage.Main;
        private float _hitstopTimer;
        private float _stageClearDelayTimer;
        private float _attractAnimTimer;

        // Automated visual capture queue (DEBUG only)
        private readonly Queue<(string Mode, string Path)> _captureQueue = new Queue<(string, string)>();
        private int _captureWaitFrames;
        private string _activeCapturePath = string.Empty;

        private static readonly string[] SectorNames =
        {
            "I. VASCULAR STREAM",
            "II. PULMONARY ALVEOLI",
            "III. NEURAL CORTEX",
            "IV. LYMPHATIC NEXUS",
            "V. MARROW FORGE",
            "VI. CARDIAC CORE"
        };

        public override void _Ready()
        {
            _fontBold = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            _fontSemi = GD.Load<Font>("res://Assets/Fonts/Rajdhani-SemiBold.ttf") ?? ThemeDB.FallbackFont;
            _studioIconTex = GD.Load<Texture2D>("res://Assets/Sprites/ui/wonky_wolf_logo.png");

            _sim = new GameSimulation();
            _input = new TriInputRouter();

            _audio = new BioAudioEngine();
            AddChild(_audio);

            _renderer = new BoardRenderer();
            AddChild(_renderer);
            _renderer.Initialize(_sim);

            BuildUi();
            GetViewport().SizeChanged += UpdateResponsiveLayout;
            UpdateResponsiveLayout();

            bool skipSplash = false;
            string[] args = OS.GetCmdlineUserArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].Equals("--skip-splash", StringComparison.OrdinalIgnoreCase))
                    skipSplash = true;
#if DEBUG
                if (args[i] == "--capture-store-kit" && i + 1 < args.Length)
                {
                    skipSplash = true;
                    string outDir = args[i + 1];
                    _captureQueue.Enqueue(("title", $"{outDir}/01_title_menu.png"));
                    _captureQueue.Enqueue(("gameplay", $"{outDir}/02_action_viruses.png"));
                    _captureQueue.Enqueue(("cauterize", $"{outDir}/03_cauterize_cut.png"));
                    _captureQueue.Enqueue(("splash", $"{outDir}/04_studio_splash.png"));
                }
                else if (args[i] == "--capture-preview" && i + 1 < args.Length)
                {
                    skipSplash = true;
                    _captureQueue.Enqueue(("gameplay", args[i + 1]));
                }
#endif
            }

            SyncModalForPhase(_sim.Phase);

            if (_captureQueue.Count > 0)
            {
                BeginNextCapture();
            }
            else if (!skipSplash)
            {
                _modalBackdrop.Visible = false;
                _splash.StartSplash();
            }
        }

        public override void _Input(InputEvent @event)
        {
            if (_splash.IsPlaying) return;
            _input.HandleInputEvent(@event);
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;

#if DEBUG
            if (_captureWaitFrames > 0)
            {
                _renderer.TickVisuals(0.016f);
                UpdateHud();
                _captureWaitFrames--;
                if (_captureWaitFrames == 0 && !string.IsNullOrEmpty(_activeCapturePath))
                {
                    Image img = GetViewport().GetTexture().GetImage();
                    img.SavePng(_activeCapturePath);
                    _activeCapturePath = string.Empty;
                    if (_captureQueue.Count > 0)
                        BeginNextCapture();
                    else
                        GetTree().Quit();
                }
                return;
            }
#endif

            if (_splash.IsPlaying)
            {
                _renderer.TickVisuals(dt * 0.4f);
                return;
            }

            if (_input.ConsumeToggleDiveModePressed())
                ToggleDiveMode();

            if (_input.ConsumePausePressed())
            {
                if (_sim.Phase == SimPhase.Playing)
                {
                    _modalPage = ModalSubPage.Main;
                    _sim.SetPaused(true);
                }
                else if (_sim.Phase == SimPhase.Paused)
                {
                    if (_modalPage != ModalSubPage.Main)
                    {
                        _modalPage = ModalSubPage.Main;
                        SyncModalForPhase(_sim.Phase);
                    }
                    else
                    {
                        _sim.SetPaused(false);
                    }
                }
            }

            if (_sim.Phase != SimPhase.Playing)
            {
                // Gentle attract animation on Title screen so viruses & boss pulse live behind the glass menu!
                if (_sim.Phase == SimPhase.Title)
                {
                    _attractAnimTimer += dt;
                    _sim.Boss.PulsePhase += dt * 3.5f;
                    foreach (var v in _sim.Viruses) v.WobblePhase += dt * 4.5f;
                    foreach (var n in _sim.BioNodes) n.PulsePhase += dt * 3.0f;
                }

                if (_input.ConsumeBackPressed())
                {
                    if (_modalPage != ModalSubPage.Main)
                    {
                        _modalPage = ModalSubPage.Main;
                        SyncModalForPhase(_sim.Phase);
                    }
                    else if (_sim.Phase == SimPhase.Paused)
                    {
                        _sim.SetPaused(false);
                    }
                }
                else if (_input.ConsumeConfirmPressed() && _stageClearDelayTimer <= 0f && _modalPage == ModalSubPage.Main)
                {
                    // Allow gamepad A / Enter on non-focused state or quick confirm on StageClear/GameOver
                    if (_sim.Phase == SimPhase.StageClear)
                        AdvanceStage();
                }
            }

            if (_touchDeck.Visible && _sim.Phase == SimPhase.Playing)
            {
                _input.SetTouchState(
                    _touchDeck.CurrentDir,
                    _touchDeck.OverdriveHeld,
                    _touchDeck.ConsumeAbilityJustPressed());
            }
            else
            {
                _touchDeck.ResetTouches();
                _input.SetTouchState(CardinalDir.None, false, false);
            }

            if (_stageClearDelayTimer > 0f)
            {
                _stageClearDelayTimer = MathF.Max(0f, _stageClearDelayTimer - dt);
                _renderer.TickVisuals(dt * 0.45f);
                UpdateHud();
                if (_stageClearDelayTimer <= 0f)
                    SyncModalForPhase(_sim.Phase);
                return;
            }

            if (_hitstopTimer > 0f)
            {
                _hitstopTimer = MathF.Max(0f, _hitstopTimer - dt);
                _renderer.TickVisuals(dt * 0.25f);
                return;
            }

            if (_sim.Phase == SimPhase.Playing)
            {
                InputSnapshot snap = _input.PollGameplayInput();
                _sim.Update(dt, snap);
                DispatchFrameEvents();
            }

            _renderer.TickVisuals(dt);
            UpdateHud();

            if (_sim.Phase != _lastDisplayedPhase)
            {
                if (_sim.Phase == SimPhase.StageClear)
                {
                    _stageClearDelayTimer = 0.72f;
                    _lastDisplayedPhase = SimPhase.StageClear;
                }
                else
                {
                    _modalPage = ModalSubPage.Main;
                    SyncModalForPhase(_sim.Phase);
                }
            }
        }

#if DEBUG
        private void BeginNextCapture()
        {
            if (_captureQueue.Count == 0) return;
            var (mode, path) = _captureQueue.Dequeue();
            _activeCapturePath = path;

            if (mode == "title")
            {
                _splash.Skip();
                _sim.SetupStage(1, resetRun: true);
                _renderer.ApplySectorPalette(1);
                _modalPage = ModalSubPage.Main;
                SyncModalForPhase(SimPhase.Title);
                _captureWaitFrames = 4;
            }
            else if (mode == "gameplay")
            {
                _splash.Skip();
                StartNewGame();
                for (int s = 0; s < 35; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Right });
                for (int s = 0; s < 26; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                _captureWaitFrames = 4;
            }
            else if (mode == "cauterize")
            {
                _splash.Skip();
                StartNewGame();
                // Keep viruses clear of the left-corner demo slice so the screenshot showcases Cauterized golden-hex tissue!
                _sim.Boss.Position = new Vec2(88f, 36f);
                foreach (var v in _sim.Viruses)
                    v.Position = new Vec2(MathF.Max(v.Position.X, 55f), MathF.Min(v.Position.Y, 68f));
                for (int s = 0; s < 35; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Left });
                for (int s = 0; s < 48; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                for (int s = 0; s < 55; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = true });
                DispatchFrameEvents();
                _captureWaitFrames = 4;
            }
            else if (mode == "splash")
            {
                _modalBackdrop.Visible = false;
                _splash.Size = GetViewportRect().Size;
                _splash.StartSplash();
                for (int i = 0; i < 66; i++)
                    _splash._Process(0.05);
                _captureWaitFrames = 3;
            }
        }
#endif

        private void DispatchFrameEvents()
        {
            foreach (var ev in _sim.FrameEvents)
            {
                _renderer.TriggerEventFx(ev);

                switch (ev.Kind)
                {
                    case "turn_snap":
                        _audio.Play("turn_snap", -14f, 0.96f + (float)GD.RandRange(0.0, 0.08));
                        break;
                    case "healing_cut":
                        _audio.Play("healing_cut", -6f);
                        _input.TriggerHaptic(0.28f, 32);
                        break;
                    case "cauterize_cut":
                        _hitstopTimer = 0.055f;
                        _audio.Play("cauterize_cut", -3f);
                        _input.TriggerHaptic(0.75f, 95);
                        break;
                    case "virus_excised":
                        _audio.Play("virus_excised", -7f, 0.95f + (float)GD.RandRange(0.0, 0.2));
                        break;
                    case "lysosome_bomb":
                        _hitstopTimer = 0.075f;
                        _audio.Play("lysosome_bomb", -2f);
                        _input.TriggerHaptic(0.85f, 100);
                        break;
                    case "bionode_pickup":
                        _audio.Play("bionode_pickup", -5f);
                        _input.TriggerHaptic(0.5f, 60);
                        break;
                    case "laser_shot":
                        _audio.Play("laser_shot", -11f, 0.94f + (float)GD.RandRange(0.0, 0.14));
                        break;
                    case "turret_fire":
                        _audio.Play("turret_fire", -12f, 0.96f + (float)GD.RandRange(0.0, 0.10));
                        break;
                    case "boss_shot":
                        _audio.Play("boss_shot", -10f);
                        break;
                    case "mitosis_split":
                        _audio.Play("mitosis_split", -6f);
                        break;
                    case "clot_pulse":
                    case "clot_save":
                        _audio.Play("clot_pulse", -5f);
                        _input.TriggerHaptic(0.45f, 50);
                        break;
                    case "shield_deflect":
                        _audio.Play("shield_deflect", -6f);
                        _input.TriggerHaptic(0.4f, 45);
                        break;
                    case "regrowth_warn":
                        _audio.Play("regrowth_warn", -7f);
                        break;
                    case "fuse_ignite":
                        _audio.Play("fuse_ignite", -8f);
                        break;
                    case "player_hit":
                        _audio.Play("player_hit", -3f);
                        _input.TriggerHaptic(0.95f, 120);
                        break;
                    case "stage_clear":
                        _audio.Play("stage_clear", -3f);
                        _input.TriggerHaptic(0.8f, 110);
                        break;
                }
            }
        }

        private void StartNewGame()
        {
            _stageClearDelayTimer = 0f;
            _modalPage = ModalSubPage.Main;
            _sim.StartNewRun();
            _renderer.ApplySectorPalette(_sim.StageNumber);
            SyncModalForPhase(_sim.Phase);
        }

        private void AdvanceStage()
        {
            _stageClearDelayTimer = 0f;
            _modalPage = ModalSubPage.Main;
            _sim.NextStage();
            _renderer.ApplySectorPalette(_sim.StageNumber);
            SyncModalForPhase(_sim.Phase);
        }

        private void ToggleDiveMode()
        {
            _sim.Config.DiveMode = _sim.Config.DiveMode == DiveMode.ModernPushToDive
                ? DiveMode.ClassicHoldToDive
                : DiveMode.ModernPushToDive;
            RefreshSettingsButtonLabels();
        }

        private void CycleTouchDeckVisibility()
        {
            _touchVisibility = _touchVisibility switch
            {
                TouchDeckVisibilityMode.Auto => TouchDeckVisibilityMode.AlwaysOn,
                TouchDeckVisibilityMode.AlwaysOn => TouchDeckVisibilityMode.Off,
                _ => TouchDeckVisibilityMode.Auto
            };
            RefreshSettingsButtonLabels();
            UpdateResponsiveLayout();
        }

        private void ToggleTouchSteeringMode()
        {
            _touchDeck.SteeringMode = _touchDeck.SteeringMode == TouchSteeringMode.CardinalPad
                ? TouchSteeringMode.SwipeTrackpad
                : TouchSteeringMode.CardinalPad;
            RefreshSettingsButtonLabels();
        }

        private void ToggleMute()
        {
            _audio.Muted = !_audio.Muted;
            RefreshSettingsButtonLabels();
        }

        private void ToggleHaptics()
        {
            _input.HapticsEnabled = !_input.HapticsEnabled;
            RefreshSettingsButtonLabels();
        }

        private bool ShouldShowTouchDeck(Vector2 viewportSize)
        {
            return _touchVisibility switch
            {
                TouchDeckVisibilityMode.AlwaysOn => true,
                TouchDeckVisibilityMode.Off => false,
                _ => _input.IsTouchPlatform || viewportSize.Y > viewportSize.X * 1.15f
            };
        }

        private void UpdateResponsiveLayout()
        {
            Vector2 vp = GetViewportRect().Size;
            if (vp.X <= 1f || vp.Y <= 1f) return;

            bool isPortrait = vp.Y > vp.X;
            bool showTouch = ShouldShowTouchDeck(vp);
            _touchDeck.Visible = showTouch;

            float topBarHeight = isPortrait ? 84f : 72f;
            float promptHeight = showTouch ? 0f : 30f;
            float touchHeight = showTouch ? (isPortrait ? Math.Clamp(vp.Y * 0.24f, 165f, 240f) : Math.Clamp(vp.Y * 0.27f, 150f, 200f)) : 0f;

            _topHudBar.Position = Vector2.Zero;
            _topHudBar.Size = new Vector2(vp.X, topBarHeight);

            _touchDeck.Position = new Vector2(0f, vp.Y - touchHeight);
            _touchDeck.Size = new Vector2(vp.X, touchHeight);

            _lblPrompt.Visible = !showTouch;
            _lblPrompt.Position = new Vector2(12f, vp.Y - promptHeight);
            _lblPrompt.Size = new Vector2(vp.X - 24f, promptHeight);

            float padX = isPortrait ? 12f : 28f;
            float padY = 12f;
            float availW = MathF.Max(120f, vp.X - padX * 2f);
            float availH = MathF.Max(120f, vp.Y - topBarHeight - touchHeight - promptHeight - padY * 2f);

            float targetAspect = (float)_sim.Board.Width / _sim.Board.Height;
            float arenaW = availW;
            float arenaH = arenaW / targetAspect;
            if (arenaH > availH)
            {
                arenaH = availH;
                arenaW = arenaH * targetAspect;
            }

            float arenaX = (vp.X - arenaW) * 0.5f;
            float arenaY = topBarHeight + padY + (availH - arenaH) * 0.5f;

            float rightMargin = vp.X - (arenaX + arenaW);
            bool showSideGuide = !isPortrait && !showTouch && rightMargin >= 210f;
            _sideGuidePanel.Visible = showSideGuide;
            if (showSideGuide)
            {
                float guideW = Math.Clamp(rightMargin * 1.45f, 220f, 268f);
                float totalW = arenaW + 18f + guideW;
                if (totalW <= vp.X - 32f)
                {
                    arenaX = (vp.X - totalW) * 0.5f;
                    _sideGuidePanel.Position = new Vector2(arenaX + arenaW + 18f, arenaY);
                    _sideGuidePanel.Size = new Vector2(guideW, Math.Min(arenaH, 510f));
                }
                else
                {
                    _sideGuidePanel.Visible = false;
                }
            }

            _renderer.SetArenaRect(new Rect2(arenaX, arenaY, arenaW, arenaH));

            _modalBackdrop.Position = Vector2.Zero;
            _modalBackdrop.Size = vp;
            _splash.Position = Vector2.Zero;
            _splash.Size = vp;
            float cardW = Math.Clamp(vp.X * (isPortrait ? 0.92f : 0.52f), 330f, 640f);
            float cardH = Math.Clamp(vp.Y * (isPortrait ? 0.78f : 0.80f), 420f, 610f);
            _modalCard.Position = new Vector2((vp.X - cardW) * 0.5f, (vp.Y - cardH) * 0.5f);
            _modalCard.Size = new Vector2(cardW, cardH);
        }

        private void UpdateHud()
        {
            int sectorIdx = Math.Max(0, (_sim.StageNumber - 1) / 2) % SectorNames.Length;
            int subStage = ((_sim.StageNumber - 1) % 2) + 1;
            _lblSector.Text = $"{SectorNames[sectorIdx]}  [{subStage}/2]";

            float cleared = _sim.Board.ClearedPercent;
            float caut = _sim.Board.CauterizedPercent;
            _lblCleared.Text = $"PURIFIED {cleared:0.0}% / {_sim.Config.ClearTargetPercent:0}%   •   SEALED {caut:0.0}%";
            _lblCleared.AddThemeColorOverride("font_color",
                cleared >= 65f ? new Color(0.42f, 1.0f, 0.78f) : new Color(0.48f, 0.96f, 1.0f));
            _clearanceBar.SetProgress(cleared, caut, _sim.Config.ClearTargetPercent);

            _lblScore.Text = $"SCORE {_sim.Score:N0}   •   ENZYMES {_sim.Enzymes}";
            _lblLives.Text = $"HULL {_sim.Lives}";
            _lblViruses.Text = $"VIRUSES {_sim.Viruses.Count}";

            int shieldPct = (int)MathF.Round(_sim.Player.Shield);
            _lblShield.Text = $"SHIELD {shieldPct}%";
            _lblShield.AddThemeColorOverride("font_color",
                shieldPct <= 25 ? new Color(1.0f, 0.36f, 0.42f) : new Color(0.38f, 0.95f, 1.0f));

            bool clotReady = _sim.Player.ClotPulseCooldownTimer <= 0.05f;
            _lblClot.Text = _sim.Player.ClotPulseTimer > 0f
                ? "CLOT: ACTIVE"
                : clotReady
                    ? "CLOT: READY"
                    : $"CLOT: {_sim.Player.ClotPulseCooldownTimer:0.0}s";
            _lblClot.AddThemeColorOverride("font_color",
                clotReady || _sim.Player.ClotPulseTimer > 0f
                    ? new Color(0.32f, 1.0f, 0.78f)
                    : new Color(0.65f, 0.72f, 0.78f));

            var chips = new List<string>(5);
            if (_sim.IsCryoFrozen) chips.Add($"CRYO {_sim.CryoStasisTimer:0.0}s");
            if (_sim.Player.AntibodyLaserTimer > 0f) chips.Add($"LASER {_sim.Player.AntibodyLaserTimer:0.0}s");
            if (_sim.Player.HyperScalpelTimer > 0f) chips.Add($"HYPER {_sim.Player.HyperScalpelTimer:0.0}s");
            if (_sim.Player.HasClotAegis) chips.Add("AEGIS ARMOR");
            if (_sim.ComboChain >= 2) chips.Add($"COMBO x{_sim.ComboChain}");
            if (_sim.IsBossEnraged) chips.Add("BOSS ENRAGED!");
            _lblBuffs.Text = chips.Count > 0 ? string.Join("  •  ", chips) : "BOLD ≥15% CUTS CAUTERIZE TISSUE & STUN THE BOSS";
            _lblBuffs.AddThemeColorOverride("font_color",
                _sim.IsBossEnraged ? new Color(1.0f, 0.45f, 0.56f) : new Color(1.0f, 0.88f, 0.42f));

            _lblPrompt.Text = _input.GetPromptHint(_sim.Config.DiveMode);

            float cdRatio = _sim.Config.ClotPulseCooldown > 0f
                ? _sim.Player.ClotPulseCooldownTimer / _sim.Config.ClotPulseCooldown
                : 0f;
            _touchDeck.SyncState(cdRatio, _sim.Player.ClotPulseTimer > 0f, _sim.Config.DiveMode);
        }

        private void SyncModalForPhase(SimPhase phase)
        {
            _lastDisplayedPhase = phase;
            bool showModal = phase != SimPhase.Playing && !_splash.IsPlaying;
            _modalBackdrop.Visible = showModal;
            _btnPause.Visible = phase == SimPhase.Playing && !_splash.IsPlaying;

            if (!showModal) return;

            RefreshSettingsButtonLabels();

            _pageMain.Visible = _modalPage == ModalSubPage.Main;
            _pageSettings.Visible = _modalPage == ModalSubPage.Settings;
            _pageGuide.Visible = _modalPage == ModalSubPage.FieldGuide;
            _modalInfoBox.Visible = _modalPage == ModalSubPage.Main;

            if (_modalPage == ModalSubPage.Settings)
            {
                _modalTitle.Text = "CONTROLS & SETTINGS";
                _modalTitle.AddThemeColorOverride("font_color", new Color(0.45f, 0.98f, 1.0f));
                _modalSubtitle.Text = "KEYBOARD  •  CONTROLLER  •  PHONE TOUCH";
                _btnDiveMode.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }

            if (_modalPage == ModalSubPage.FieldGuide)
            {
                _modalTitle.Text = "MICROSCOPY FIELD GUIDE";
                _modalTitle.AddThemeColorOverride("font_color", new Color(0.45f, 0.98f, 1.0f));
                _modalSubtitle.Text = "VIRUS ARCHETYPES, BIO-NODES & SURVIVAL RULES";
                _btnGuideBack.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }

            // Main modal content per phase
            bool canOpenSubmenus = phase == SimPhase.Title || phase == SimPhase.Paused;
            _subButtonsRow.Visible = canOpenSubmenus;
            _btnReplayIntro.Visible = phase == SimPhase.Title;

            switch (phase)
            {
                case SimPhase.Title:
                    _modalTitle.Text = "IMMUNE VECTOR";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(0.42f, 0.98f, 1.0f));
                    _modalSubtitle.Text = $"BIOLUMINESCENT NANOBOT VOLFIED  •  {GameVersion}";
                    _modalBody.Text =
                        "Slice through infected organs to purify 80% of each microscope slide.\n" +
                        "• Small cuts (<15%) leave fragile Healing tissue that pathogens can regrow.\n" +
                        "• Bold cuts (≥15%) permanently CAUTERIZE tissue & unleash a boss-stunning shockwave!\n" +
                        "• Trap 5 distinct virus species & 6 Bio-Node power-ups inside your slices.";
                    _btnPrimary.Text = "▶   DEPLOY NANOBOT";
                    _btnSecondary.Visible = false;
                    break;

                case SimPhase.Paused:
                    _modalTitle.Text = "SIMULATION PAUSED";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.42f));
                    _modalSubtitle.Text = $"STAGE {_sim.StageNumber}  •  {_sim.Board.ClearedPercent:0.0}% PURIFIED  •  SCORE {_sim.Score:N0}";
                    _modalBody.Text = "Your nanobot is held in stasis. Adjust controls, inspect virus species, or resume.";
                    _btnPrimary.Text = "▶   RESUME MISSION";
                    _btnSecondary.Text = "↺   RESTART FROM STAGE 1";
                    _btnSecondary.Visible = true;
                    break;

                case SimPhase.StageClear:
                    string rank = _sim.Board.ClearedPercent >= 90f ? "S-RANK STERILIZATION!" : "SECTOR PURIFIED!";
                    _modalTitle.Text = rank;
                    _modalTitle.AddThemeColorOverride("font_color", new Color(0.36f, 1.0f, 0.78f));
                    _modalSubtitle.Text = $"STAGE {_sim.StageNumber} COMPLETE  •  {_sim.Board.ClearedPercent:0.1}% RECLAIMED";
                    _modalBody.Text =
                        $"Total Score: {_sim.Score:N0}   •   Harvested Enzymes: {_sim.Enzymes}\n" +
                        $"Permanently Cauterized: {_sim.Board.CauterizedPercent:0.1}%   •   Active Bio-Turrets: {_sim.Turrets.Count}\n" +
                        "Prepare for the next deeper organ sector!";
                    _btnPrimary.Text = $"▶   ENTER STAGE {_sim.StageNumber + 1}";
                    _btnSecondary.Text = "↺   NEW RUN (STAGE 1)";
                    _btnSecondary.Visible = true;
                    break;

                case SimPhase.GameOver:
                    _modalTitle.Text = "NANOBOT LOST";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.34f, 0.44f));
                    _modalSubtitle.Text = $"STAGE {_sim.StageNumber}  •  {_sim.Board.ClearedPercent:0.1}% PURIFIED";
                    string killLine = _sim.LastKillInfo != null
                        ? $"FATAL HIT: {_sim.LastKillInfo.CauseSummary}\nTIP: {_sim.LastKillInfo.CounterTip}\n\n"
                        : string.Empty;
                    _modalBody.Text =
                        killLine +
                        $"Final Score: {_sim.Score:N0}   •   Enzymes Collected: {_sim.Enzymes}";
                    _btnPrimary.Text = "▶   DEPLOY NEW RUN";
                    _btnSecondary.Visible = false;
                    break;
            }

            _btnPrimary.CallDeferred(Control.MethodName.GrabFocus);
        }

        private void RefreshSettingsButtonLabels()
        {
            _btnDiveMode.Text = _sim.Config.DiveMode == DiveMode.ModernPushToDive
                ? "Dive Mode: MODERN (Push Into Infected Zone)"
                : "Dive Mode: CLASSIC (Hold Button to Cut)";

            _btnTouchMode.Text = _touchVisibility switch
            {
                TouchDeckVisibilityMode.Auto => "Phone Touch Deck: AUTO (Mobile / Portrait)",
                TouchDeckVisibilityMode.AlwaysOn => "Phone Touch Deck: ALWAYS ON (Preview)",
                _ => "Phone Touch Deck: OFF"
            };

            _btnTouchSteer.Text = _touchDeck.SteeringMode == TouchSteeringMode.CardinalPad
                ? "Touch Steering: 4-WAY CARDINAL PAD"
                : "Touch Steering: SWIPE TRACKPAD";

            _btnMute.Text = _audio.Muted ? "Audio SFX: MUTED" : "Audio SFX: ENABLED";
            _btnHaptics.Text = _input.HapticsEnabled ? "Rumble & Haptics: ON" : "Rumble & Haptics: OFF";
        }

        private void BuildUi()
        {
            _uiLayer = new CanvasLayer { Layer = 10 };
            AddChild(_uiLayer);

            _rootUi = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _rootUi.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _uiLayer.AddChild(_rootUi);

            // Top telemetry bar
            _topHudBar = new PanelContainer();
            _topHudBar.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.025f, 0.055f, 0.105f, 0.94f), new Color(0.20f, 0.74f, 0.90f, 0.50f), radius: 0));
            _rootUi.AddChild(_topHudBar);

            var topMargin = new MarginContainer();
            topMargin.AddThemeConstantOverride("margin_left", 16);
            topMargin.AddThemeConstantOverride("margin_right", 16);
            topMargin.AddThemeConstantOverride("margin_top", 6);
            topMargin.AddThemeConstantOverride("margin_bottom", 6);
            _topHudBar.AddChild(topMargin);

            var topHBox = new HBoxContainer();
            topHBox.AddThemeConstantOverride("separation", 16);
            topMargin.AddChild(topHBox);

            var leftCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            leftCol.AddThemeConstantOverride("separation", 3);
            _lblSector = CreateHudLabel("I. VASCULAR STREAM", 14, new Color(1.0f, 0.88f, 0.44f), bold: true);
            _lblCleared = CreateHudLabel("PURIFIED 0.0% / 80%", 15, new Color(0.45f, 0.96f, 1.0f), bold: true);
            _clearanceBar = new ClearanceBar { CustomMinimumSize = new Vector2(180, 10) };
            leftCol.AddChild(_lblSector);
            leftCol.AddChild(_lblCleared);
            leftCol.AddChild(_clearanceBar);
            topHBox.AddChild(leftCol);

            var midCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            midCol.AddThemeConstantOverride("separation", 2);
            _lblScore = CreateHudLabel("SCORE 0   •   ENZYMES 0", 15, Colors.White, bold: true);
            _lblScore.HorizontalAlignment = HorizontalAlignment.Center;
            var statusRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            statusRow.AddThemeConstantOverride("separation", 16);
            _lblLives = CreateHudLabel("HULL 3", 13, new Color(1.0f, 0.56f, 0.64f), bold: true);
            _lblShield = CreateHudLabel("SHIELD 100%", 13, new Color(0.38f, 0.95f, 1.0f), bold: true);
            _lblClot = CreateHudLabel("CLOT: READY", 13, new Color(0.32f, 1.0f, 0.78f), bold: true);
            _lblViruses = CreateHudLabel("VIRUSES 0", 13, new Color(1.0f, 0.68f, 0.38f), bold: true);
            statusRow.AddChild(_lblLives);
            statusRow.AddChild(_lblShield);
            statusRow.AddChild(_lblClot);
            statusRow.AddChild(_lblViruses);
            _lblBuffs = CreateHudLabel(string.Empty, 12, new Color(1.0f, 0.88f, 0.42f));
            _lblBuffs.HorizontalAlignment = HorizontalAlignment.Center;
            midCol.AddChild(_lblScore);
            midCol.AddChild(statusRow);
            midCol.AddChild(_lblBuffs);
            topHBox.AddChild(midCol);

            _btnPause = CreateGlassButton("PAUSE", 40);
            _btnPause.CustomMinimumSize = new Vector2(92, 40);
            _btnPause.Pressed += () => _input.QueuePauseFromUi();
            topHBox.AddChild(_btnPause);

            _lblPrompt = CreateHudLabel(string.Empty, 13, new Color(0.74f, 0.88f, 0.96f, 0.88f));
            _lblPrompt.HorizontalAlignment = HorizontalAlignment.Center;
            _lblPrompt.VerticalAlignment = VerticalAlignment.Center;
            _rootUi.AddChild(_lblPrompt);

            BuildSideGuidePanel();

            _touchDeck = new TouchDeck();
            _touchDeck.OnTouchTurn += _ => _input.TriggerHaptic(0.14f, 12);
            _rootUi.AddChild(_touchDeck);

            BuildBrandedModal();

            // Studio Opening Splash on top of all UI
            _splash = new StudioSplashOverlay();
            _splash.OnHowlCue += () => _audio.Play("wolf_howl", -3f);
            _splash.OnNosePlopCue += () => _audio.Play("nose_plop", -2f);
            _splash.OnFinished += () => SyncModalForPhase(_sim.Phase);
            _rootUi.AddChild(_splash);
        }

        private void BuildBrandedModal()
        {
            _modalBackdrop = new ColorRect { Color = new Color(0.01f, 0.02f, 0.05f, 0.72f) };
            _rootUi.AddChild(_modalBackdrop);

            _modalCard = new PanelContainer();
            _modalCard.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.03f, 0.065f, 0.125f, 0.95f), new Color(0.32f, 0.92f, 1.0f, 0.82f), radius: 14));
            _modalBackdrop.AddChild(_modalCard);

            var cardMargin = new MarginContainer();
            cardMargin.AddThemeConstantOverride("margin_left", 26);
            cardMargin.AddThemeConstantOverride("margin_right", 26);
            cardMargin.AddThemeConstantOverride("margin_top", 18);
            cardMargin.AddThemeConstantOverride("margin_bottom", 16);
            _modalCard.AddChild(cardMargin);

            var rootVBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            rootVBox.AddThemeConstantOverride("separation", 10);
            cardMargin.AddChild(rootVBox);

            // Studio Brand Header Row (Wonky Wolf Logo + Tag)
            var brandRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            brandRow.AddThemeConstantOverride("separation", 10);
            _modalStudioLogo = new TextureRect
            {
                Texture = _studioIconTex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(52, 52)
            };
            _modalStudioTag = CreateHudLabel("WONKY WOLF GAMES  •  PRESENTS", 13, new Color(1.0f, 0.88f, 0.44f), bold: true);
            brandRow.AddChild(_modalStudioLogo);
            brandRow.AddChild(_modalStudioTag);
            rootVBox.AddChild(brandRow);

            _modalTitle = CreateHudLabel("IMMUNE VECTOR", 40, new Color(0.42f, 0.98f, 1.0f), bold: true);
            _modalTitle.HorizontalAlignment = HorizontalAlignment.Center;
            rootVBox.AddChild(_modalTitle);

            _modalSubtitle = CreateHudLabel(string.Empty, 14, new Color(1.0f, 0.86f, 0.40f), bold: true);
            _modalSubtitle.HorizontalAlignment = HorizontalAlignment.Center;
            rootVBox.AddChild(_modalSubtitle);

            // Frosted Info Box
            _modalInfoBox = new PanelContainer();
            _modalInfoBox.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.02f, 0.045f, 0.09f, 0.88f), new Color(0.20f, 0.65f, 0.82f, 0.45f), radius: 10));
            var infoMargin = new MarginContainer();
            infoMargin.AddThemeConstantOverride("margin_left", 14);
            infoMargin.AddThemeConstantOverride("margin_right", 14);
            infoMargin.AddThemeConstantOverride("margin_top", 10);
            infoMargin.AddThemeConstantOverride("margin_bottom", 10);
            _modalBody = CreateHudLabel(string.Empty, 14, new Color(0.88f, 0.95f, 0.99f));
            _modalBody.HorizontalAlignment = HorizontalAlignment.Center;
            _modalBody.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            infoMargin.AddChild(_modalBody);
            _modalInfoBox.AddChild(infoMargin);
            rootVBox.AddChild(_modalInfoBox);

            // Page 1: Main Actions
            _pageMain = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _pageMain.AddThemeConstantOverride("separation", 10);
            rootVBox.AddChild(_pageMain);

            _btnPrimary = CreateGlassButton("▶   DEPLOY NANOBOT", 52, primary: true);
            _btnPrimary.Pressed += () =>
            {
                if (_sim.Phase == SimPhase.Paused)
                    _sim.SetPaused(false);
                else if (_sim.Phase == SimPhase.StageClear)
                    AdvanceStage();
                else
                    StartNewGame();
            };
            _pageMain.AddChild(_btnPrimary);

            _btnSecondary = CreateGlassButton("RESTART RUN", 42);
            _btnSecondary.Pressed += StartNewGame;
            _pageMain.AddChild(_btnSecondary);

            _subButtonsRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _subButtonsRow.AddThemeConstantOverride("separation", 10);
            _btnOpenSettings = CreateGlassButton("CONTROLS & SETTINGS", 42);
            _btnOpenSettings.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnOpenSettings.Pressed += () => { _modalPage = ModalSubPage.Settings; SyncModalForPhase(_sim.Phase); };
            _btnOpenGuide = CreateGlassButton("VIRUS FIELD GUIDE", 42);
            _btnOpenGuide.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnOpenGuide.Pressed += () => { _modalPage = ModalSubPage.FieldGuide; SyncModalForPhase(_sim.Phase); };
            _subButtonsRow.AddChild(_btnOpenSettings);
            _subButtonsRow.AddChild(_btnOpenGuide);
            _pageMain.AddChild(_subButtonsRow);

            _btnReplayIntro = CreateGlassButton("REPLAY WONKY WOLF OPENING", 36);
            _btnReplayIntro.Pressed += () =>
            {
                _modalBackdrop.Visible = false;
                _splash.StartSplash();
            };
            _pageMain.AddChild(_btnReplayIntro);

            // Page 2: Settings
            _pageSettings = new VBoxContainer { Visible = false };
            _pageSettings.AddThemeConstantOverride("separation", 8);
            rootVBox.AddChild(_pageSettings);

            _btnDiveMode = CreateGlassButton(string.Empty, 40);
            _btnDiveMode.Pressed += ToggleDiveMode;
            _btnTouchMode = CreateGlassButton(string.Empty, 40);
            _btnTouchMode.Pressed += CycleTouchDeckVisibility;
            _btnTouchSteer = CreateGlassButton(string.Empty, 40);
            _btnTouchSteer.Pressed += ToggleTouchSteeringMode;
            _btnMute = CreateGlassButton(string.Empty, 40);
            _btnMute.Pressed += ToggleMute;
            _btnHaptics = CreateGlassButton(string.Empty, 40);
            _btnHaptics.Pressed += ToggleHaptics;
            _btnSettingsBack = CreateGlassButton("←   BACK", 44, primary: true);
            _btnSettingsBack.Pressed += () => { _modalPage = ModalSubPage.Main; SyncModalForPhase(_sim.Phase); };

            _pageSettings.AddChild(_btnDiveMode);
            _pageSettings.AddChild(_btnTouchMode);
            _pageSettings.AddChild(_btnTouchSteer);
            _pageSettings.AddChild(_btnMute);
            _pageSettings.AddChild(_btnHaptics);
            _pageSettings.AddChild(_btnSettingsBack);

            // Page 3: Field Guide
            _pageGuide = new VBoxContainer { Visible = false };
            _pageGuide.AddThemeConstantOverride("separation", 8);
            rootVBox.AddChild(_pageGuide);

            var guideBox = new PanelContainer();
            guideBox.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.02f, 0.045f, 0.09f, 0.90f), new Color(0.24f, 0.72f, 0.88f, 0.45f), radius: 10));
            var gMargin = new MarginContainer();
            gMargin.AddThemeConstantOverride("margin_left", 14);
            gMargin.AddThemeConstantOverride("margin_right", 14);
            gMargin.AddThemeConstantOverride("margin_top", 10);
            gMargin.AddThemeConstantOverride("margin_bottom", 10);
            var gCols = new HBoxContainer();
            gCols.AddThemeConstantOverride("separation", 18);

            var colViruses = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            colViruses.AddThemeConstantOverride("separation", 4);
            colViruses.AddChild(CreateHudLabel("VIRUS SPECIES (AVOID & TRAP)", 13, new Color(0.45f, 0.98f, 1.0f), bold: true));
            AddGuideRow(colViruses, "● Flagella Mite", "Fast magenta swimmer.", new Color(1.0f, 0.44f, 0.82f));
            AddGuideRow(colViruses, "● T4 Phage Hunter", "6-legged hunter that lunges at your trail.", new Color(1.0f, 0.58f, 0.28f));
            AddGuideRow(colViruses, "● Corona Spitter", "Spiked lime virus firing spore bolts.", new Color(0.58f, 1.0f, 0.36f));
            AddGuideRow(colViruses, "● Mitosis Amoeba", "Violet jelly cell that splits in two.", new Color(0.82f, 0.54f, 1.0f));
            AddGuideRow(colViruses, "● Necro Worm", "Segmented worm gnawing Healing walls.", new Color(1.0f, 0.36f, 0.46f));

            var colNodes = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            colNodes.AddThemeConstantOverride("separation", 4);
            colNodes.AddChild(CreateHudLabel("BIO-NODES (ENCLOSE TO TRIGGER)", 13, new Color(1.0f, 0.88f, 0.42f), bold: true));
            AddGuideRow(colNodes, "⬡ CRYO — Cryo-Stasis", "Freezes all threats for 5.5s.", new Color(0.38f, 0.94f, 1.0f));
            AddGuideRow(colNodes, "⬡ LASR — Antibody Laser", "Auto-fires purifying bolts from walls.", new Color(1.0f, 0.52f, 0.28f));
            AddGuideRow(colNodes, "⬡ HYPR — Hyper-Scalpel", "Turbo speed + guaranteed Cauterize.", new Color(1.0f, 0.86f, 0.30f));
            AddGuideRow(colNodes, "⬡ CLOT — Clot-Aegis", "Absorbs 1 fatal filament hit.", new Color(0.36f, 1.0f, 0.72f));
            AddGuideRow(colNodes, "⬡ BOMB / TURT", "Purges all viruses / deploys turret.", new Color(0.86f, 0.52f, 1.0f));

            gCols.AddChild(colViruses);
            gCols.AddChild(colNodes);
            gMargin.AddChild(gCols);
            guideBox.AddChild(gMargin);
            _pageGuide.AddChild(guideBox);

            _btnGuideBack = CreateGlassButton("←   BACK", 44, primary: true);
            _btnGuideBack.Pressed += () => { _modalPage = ModalSubPage.Main; SyncModalForPhase(_sim.Phase); };
            _pageGuide.AddChild(_btnGuideBack);

            _modalFooter = CreateHudLabel($"© 2026 {StudioName}   •   Controller, Keyboard & Phone Ready", 12, new Color(0.58f, 0.74f, 0.86f, 0.85f));
            _modalFooter.HorizontalAlignment = HorizontalAlignment.Center;
            rootVBox.AddChild(_modalFooter);
        }

        private void BuildSideGuidePanel()
        {
            _sideGuidePanel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            _sideGuidePanel.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.03f, 0.06f, 0.11f, 0.90f), new Color(0.20f, 0.68f, 0.84f, 0.44f), radius: 10));
            _rootUi.AddChild(_sideGuidePanel);

            var margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 13);
            margin.AddThemeConstantOverride("margin_right", 13);
            margin.AddThemeConstantOverride("margin_top", 12);
            margin.AddThemeConstantOverride("margin_bottom", 12);
            _sideGuidePanel.AddChild(margin);

            var vbox = new VBoxContainer();
            vbox.AddThemeConstantOverride("separation", 5);
            margin.AddChild(vbox);

            vbox.AddChild(CreateHudLabel("WHAT KILLS YOU", 14, new Color(1.0f, 0.42f, 0.50f), bold: true));
            AddGuideRow(vbox, "Trail Severed", "Any virus, boss, or bolt touching your active glowing cut line.", new Color(1.0f, 0.70f, 0.74f));
            AddGuideRow(vbox, "Viral Fuse", "Pausing mid-cut ignites a fuse chasing your trail.", new Color(1.0f, 0.70f, 0.74f));
            AddGuideRow(vbox, "0% Wall Shield", "Orange saw-toothed Wall Phages kill if Shield reaches 0%.", new Color(1.0f, 0.70f, 0.74f));

            vbox.AddChild(new HSeparator());
            vbox.AddChild(CreateHudLabel("VIRUS SPECIES", 14, new Color(0.45f, 0.98f, 1.0f), bold: true));
            AddGuideRow(vbox, "● Flagella Mite", "Fast magenta swimmer.", new Color(1.0f, 0.44f, 0.82f));
            AddGuideRow(vbox, "● T4 Phage Hunter", "6-legged hunter that lunges at your trail.", new Color(1.0f, 0.58f, 0.28f));
            AddGuideRow(vbox, "● Corona Spitter", "Spiked lime virus firing spore bolts.", new Color(0.58f, 1.0f, 0.36f));
            AddGuideRow(vbox, "● Mitosis Amoeba", "Violet jelly cell that splits in two!", new Color(0.82f, 0.54f, 1.0f));
            AddGuideRow(vbox, "● Necro Worm", "Segmented worm gnawing Healing walls.", new Color(1.0f, 0.36f, 0.46f));
        }

        private void AddGuideRow(VBoxContainer parent, string title, string desc, Color titleCol)
        {
            var t = CreateHudLabel(title, 13, titleCol, bold: true);
            var d = CreateHudLabel(desc, 12, new Color(0.78f, 0.88f, 0.94f, 0.90f));
            d.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            parent.AddChild(t);
            parent.AddChild(d);
        }

        private Label CreateHudLabel(string text, int fontSize, Color color, bool bold = false)
        {
            var lbl = new Label { Text = text };
            lbl.AddThemeFontOverride("font", bold ? _fontBold : _fontSemi);
            lbl.AddThemeFontSizeOverride("font_size", fontSize);
            lbl.AddThemeColorOverride("font_color", color);
            return lbl;
        }

        private static StyleBoxFlat CreateGlassPanel(Color bg, Color border, int radius = 10)
        {
            return new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = border,
                BorderWidthLeft = 2,
                BorderWidthRight = 2,
                BorderWidthTop = 2,
                BorderWidthBottom = 2,
                CornerRadiusTopLeft = radius,
                CornerRadiusTopRight = radius,
                CornerRadiusBottomLeft = radius,
                CornerRadiusBottomRight = radius
            };
        }

        private Button CreateGlassButton(string text, float minHeight, bool primary = false)
        {
            var btn = new Button
            {
                Text = text,
                CustomMinimumSize = new Vector2(180, minHeight),
                FocusMode = Control.FocusModeEnum.All
            };
            btn.AddThemeFontOverride("font", _fontBold);
            btn.AddThemeFontSizeOverride("font_size", primary ? 18 : 14);
            Color bg = primary ? new Color(0.08f, 0.40f, 0.48f, 0.96f) : new Color(0.055f, 0.125f, 0.215f, 0.92f);
            Color hover = primary ? new Color(0.14f, 0.56f, 0.64f, 0.99f) : new Color(0.10f, 0.23f, 0.36f, 0.98f);
            Color border = primary ? new Color(0.45f, 0.98f, 1.0f, 0.98f) : new Color(0.28f, 0.74f, 0.90f, 0.70f);
            btn.AddThemeStyleboxOverride("normal", CreateGlassPanel(bg, border, radius: 9));
            btn.AddThemeStyleboxOverride("hover", CreateGlassPanel(hover, new Color(0.62f, 1.0f, 1.0f, 1.0f), radius: 9));
            btn.AddThemeStyleboxOverride("pressed", CreateGlassPanel(hover, new Color(1.0f, 0.88f, 0.42f, 1.0f), radius: 9));
            btn.AddThemeStyleboxOverride("focus", CreateGlassPanel(hover, new Color(1.0f, 0.88f, 0.38f, 1.0f), radius: 9));
            return btn;
        }
    }
}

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
        public const string GameVersion = "v0.4.0";
        public const string StudioName = "Wonky Wolf Games";
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");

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

        // Clean minimalist Top HUD
        private PanelContainer _topHudBar = null!;
        private Label _lblSector = null!;
        private Label _lblCleared = null!;
        private ClearanceBar _clearanceBar = null!;
        private Label _lblScore = null!;
        private Label _lblLives = null!;
        private Label _lblShield = null!;
        private Label _lblClot = null!;
        private Label _lblBuffs = null!;
        private Label _lblPrompt = null!;
        private Button _btnFullscreen = null!;
        private Button _btnPause = null!;

        // Branded Modal (sleek, low-text!)
        private ColorRect _modalBackdrop = null!;
        private PanelContainer _modalCard = null!;
        private TextureRect _modalStudioLogo = null!;
        private Label _modalStudioTag = null!;
        private Label _modalTitle = null!;
        private Label _modalSubtitle = null!;
        private PanelContainer _modalInfoBox = null!;
        private Label _modalBody = null!;

        private VBoxContainer _pageMain = null!;
        private Button _btnPrimary = null!;
        private Button _btnSecondary = null!;
        private HBoxContainer _subButtonsRow = null!;
        private Button _btnOpenSettings = null!;
        private Button _btnOpenGuide = null!;
        private Button _btnReplayIntro = null!;

        private VBoxContainer _pageSettings = null!;
        private Button _btnMusic = null!;
        private Button _btnSfx = null!;
        private Button _btnDiveMode = null!;
        private Button _btnTouchMode = null!;
        private Button _btnFullscreenSetting = null!;
        private Button _btnHaptics = null!;
        private Button _btnSettingsBack = null!;

        private VBoxContainer _pageGuide = null!;
        private Button _btnGuideBack = null!;
        private Label _modalFooter = null!;

        private TouchDeckVisibilityMode _touchVisibility = TouchDeckVisibilityMode.Auto;
        private SimPhase _lastDisplayedPhase = (SimPhase)255;
        private ModalSubPage _modalPage = ModalSubPage.Main;
        private float _hitstopTimer;
        private float _stageClearDelayTimer;

        private readonly Queue<(string Mode, string Path)> _captureQueue = new Queue<(string, string)>();
        private int _captureWaitFrames;
        private string _activeCapturePath = string.Empty;

        private static readonly string[] SectorNames =
        {
            "I · VASCULAR",
            "II · PULMONARY",
            "III · NEURAL",
            "IV · LYMPHATIC",
            "V · MARROW",
            "VI · CARDIAC"
        };

        public override void _Ready()
        {
            if (IsWeb)
            {
                // Unlock native browser requestAnimationFrame pacing (smooth 60/120Hz with zero stutter)
                Engine.MaxFps = 0;
            }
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

#if DEBUG
            if (_captureQueue.Count > 0)
            {
                BeginNextCapture();
            }
            else
#endif
            if (!skipSplash)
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

            // Drive adaptive synthwave music every frame!
            _audio.SetMusicState(
                inGameplay: _sim.Phase == SimPhase.Playing || _sim.Phase == SimPhase.Paused,
                paused: _sim.Phase == SimPhase.Paused,
                fever: _sim.IsFeverActive,
                enraged: _sim.IsBossEnraged,
                splashActive: _splash.IsPlaying);

            if (_splash.IsPlaying)
            {
                _renderer.TickVisuals(dt * 0.4f);
                return;
            }

            if (_input.ConsumeToggleDiveModePressed())
                ToggleDiveMode();

            if (_input.ConsumeToggleFullscreenPressed())
                ToggleFullscreen();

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
                if (_sim.Phase == SimPhase.Title)
                {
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
                _sim.Boss.Position = new Vec2(88f, 36f);
                foreach (var v in _sim.Viruses)
                    v.Position = new Vec2(MathF.Max(v.Position.X, 55f), MathF.Min(v.Position.Y, 68f));
                for (int s = 0; s < 30; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Left });
                for (int s = 0; s < 58; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                for (int s = 0; s < 62; s++)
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
                    case "fever_start":
                        _audio.Play("fever_start", -3f);
                        _input.TriggerHaptic(0.65f, 80);
                        break;
                    case "enzyme_collect":
                        _audio.Play("enzyme_collect", -9f, 0.92f + ev.Value * 0.065f);
                        break;
                    case "graze":
                        _audio.Play("graze", -8f, 1.0f + (float)GD.RandRange(0.0, 0.14));
                        _input.TriggerHaptic(0.18f, 18);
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

        private void ToggleMusic()
        {
            _audio.MusicMuted = !_audio.MusicMuted;
            RefreshSettingsButtonLabels();
        }

        private void ToggleSfx()
        {
            _audio.SfxMuted = !_audio.SfxMuted;
            RefreshSettingsButtonLabels();
        }

        private void ToggleHaptics()
        {
            _input.HapticsEnabled = !_input.HapticsEnabled;
            RefreshSettingsButtonLabels();
        }

        private void ToggleFullscreen()
        {
            if (IsWeb)
            {
                JavaScriptBridge.Eval("window.__ivToggleFullscreen && window.__ivToggleFullscreen();");
                return;
            }
            var mode = DisplayServer.WindowGetMode();
            DisplayServer.WindowSetMode(
                mode == DisplayServer.WindowMode.Fullscreen || mode == DisplayServer.WindowMode.ExclusiveFullscreen
                    ? DisplayServer.WindowMode.Windowed
                    : DisplayServer.WindowMode.Fullscreen);
            RefreshSettingsButtonLabels();
        }

        private bool ShouldShowTouchPills(Vector2 viewportSize)
        {
            return _touchVisibility switch
            {
                TouchDeckVisibilityMode.AlwaysOn => true,
                TouchDeckVisibilityMode.Off => false,
                _ => _input.IsTouchPlatform || _input.ActiveScheme == ActiveInputScheme.Touch || viewportSize.Y > viewportSize.X * 1.15f
            };
        }

        private void UpdateResponsiveLayout()
        {
            Vector2 vp = GetViewportRect().Size;
            if (vp.X <= 1f || vp.Y <= 1f) return;

            bool isPortrait = vp.Y > vp.X;
            bool showPills = ShouldShowTouchPills(vp);

            // Sleek, minimized HUD bar & zero bottom arrow pad -> maximum playfield size on EVERY platform!
            float topBarHeight = isPortrait ? 56f : 48f;
            float promptHeight = showPills ? 18f : 22f;

            _topHudBar.Position = Vector2.Zero;
            _topHudBar.Size = new Vector2(vp.X, topBarHeight);

            // Fullscreen transparent direct-touch overlay (active during gameplay only)
            _touchDeck.Visible = _sim.Phase == SimPhase.Playing && !_splash.IsPlaying;
            _touchDeck.ShowActionPills = showPills;
            _touchDeck.Position = Vector2.Zero;
            _touchDeck.Size = vp;

            _lblPrompt.Visible = true;
            _lblPrompt.Position = new Vector2(8f, vp.Y - promptHeight);
            _lblPrompt.Size = new Vector2(vp.X - 16f, promptHeight);

            // Maximize the 6:5 microscope slide edge-to-edge inside available viewport
            float padX = isPortrait ? 6f : 12f;
            float padY = 5f;
            float availW = MathF.Max(120f, vp.X - padX * 2f);
            float availH = MathF.Max(120f, vp.Y - topBarHeight - promptHeight - padY * 2f);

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
            var arenaRect = new Rect2(arenaX, arenaY, arenaW, arenaH);
            _renderer.SetArenaRect(arenaRect);
            _touchDeck.ConfigureArena(arenaRect, topBarHeight, _sim.Board);

            _modalBackdrop.Position = Vector2.Zero;
            _modalBackdrop.Size = vp;
            _splash.Position = Vector2.Zero;
            _splash.Size = vp;

            float cardW = Math.Clamp(vp.X * (isPortrait ? 0.90f : 0.44f), 320f, 560f);
            float cardH = _modalPage == ModalSubPage.Main && _sim.Phase == SimPhase.Title
                ? Math.Clamp(vp.Y * 0.58f, 360f, 440f)
                : Math.Clamp(vp.Y * 0.72f, 380f, 540f);
            _modalCard.Position = new Vector2((vp.X - cardW) * 0.5f, (vp.Y - cardH) * 0.5f);
            _modalCard.Size = new Vector2(cardW, cardH);
        }

        private void UpdateHud()
        {
            int sectorIdx = Math.Max(0, (_sim.StageNumber - 1) / 2) % SectorNames.Length;
            int subStage = ((_sim.StageNumber - 1) % 2) + 1;
            _lblSector.Text = $"{SectorNames[sectorIdx]} {subStage}/2";

            float cleared = _sim.Board.ClearedPercent;
            float caut = _sim.Board.CauterizedPercent;
            _lblCleared.Text = $"{cleared:0}% / {_sim.Config.ClearTargetPercent:0}%";
            _lblCleared.AddThemeColorOverride("font_color",
                cleared >= 65f ? new Color(0.42f, 1.0f, 0.78f) : new Color(0.48f, 0.96f, 1.0f));
            _clearanceBar.SetProgress(cleared, caut, _sim.Config.ClearTargetPercent);

            _lblScore.Text = $"{_sim.Score:N0}   ENZ {_sim.Enzymes}";

            _lblLives.Text = $"HP {_sim.Lives}";

            int shieldPct = (int)MathF.Round(_sim.Player.Shield);
            _lblShield.Text = $"SHD {shieldPct}%";
            _lblShield.AddThemeColorOverride("font_color",
                shieldPct <= 25 ? new Color(1.0f, 0.36f, 0.42f) : new Color(0.38f, 0.95f, 1.0f));

            bool clotReady = _sim.Player.ClotPulseCooldownTimer <= 0.05f;
            _lblClot.Text = _sim.Player.ClotPulseTimer > 0f
                ? "CLOT ON"
                : clotReady ? "CLOT RDY" : $"CLOT {_sim.Player.ClotPulseCooldownTimer:0}s";
            _lblClot.AddThemeColorOverride("font_color",
                clotReady || _sim.Player.ClotPulseTimer > 0f
                    ? new Color(0.32f, 1.0f, 0.78f)
                    : new Color(0.60f, 0.68f, 0.75f));

            var chips = new List<string>(5);
            if (_sim.IsFeverActive) chips.Add($"FEVER x2 {_sim.FeverTimer:0.0}s");
            if (_sim.ComboChain >= 2) chips.Add($"x{_sim.ComboChain}");
            if (_sim.IsCryoFrozen) chips.Add($"CRYO {_sim.CryoStasisTimer:0.0}s");
            if (_sim.Player.AntibodyLaserTimer > 0f) chips.Add($"LASR {_sim.Player.AntibodyLaserTimer:0.0}s");
            if (_sim.Player.HyperScalpelTimer > 0f) chips.Add($"HYPR {_sim.Player.HyperScalpelTimer:0.0}s");
            if (_sim.Player.HasClotAegis) chips.Add("AEGIS");
            if (_sim.IsBossEnraged) chips.Add("ENRAGED");

            _lblBuffs.Visible = chips.Count > 0;
            _lblBuffs.Text = string.Join("  |  ", chips);
            _lblBuffs.AddThemeColorOverride("font_color",
                _sim.IsFeverActive ? new Color(1.0f, 0.92f, 0.32f)
                : _sim.IsBossEnraged ? new Color(1.0f, 0.42f, 0.52f)
                : new Color(0.45f, 0.98f, 1.0f));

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
            _touchDeck.Visible = phase == SimPhase.Playing && !_splash.IsPlaying;

            if (!showModal) return;

            RefreshSettingsButtonLabels();
            UpdateResponsiveLayout();

            _pageMain.Visible = _modalPage == ModalSubPage.Main;
            _pageSettings.Visible = _modalPage == ModalSubPage.Settings;
            _pageGuide.Visible = _modalPage == ModalSubPage.FieldGuide;

            if (_modalPage == ModalSubPage.Settings)
            {
                _modalInfoBox.Visible = false;
                _modalTitle.Text = "SETTINGS";
                _modalTitle.AddThemeColorOverride("font_color", new Color(0.45f, 0.98f, 1.0f));
                _modalSubtitle.Text = "AUDIO · CONTROLS · TOUCH";
                _btnMusic.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }

            if (_modalPage == ModalSubPage.FieldGuide)
            {
                _modalInfoBox.Visible = false;
                _modalTitle.Text = "FIELD GUIDE";
                _modalTitle.AddThemeColorOverride("font_color", new Color(0.45f, 0.98f, 1.0f));
                _modalSubtitle.Text = "VIRUSES · BIO-NODES";
                _btnGuideBack.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }

            bool canOpenSubmenus = phase == SimPhase.Title || phase == SimPhase.Paused;
            _subButtonsRow.Visible = canOpenSubmenus;
            _btnReplayIntro.Visible = phase == SimPhase.Title;

            switch (phase)
            {
                case SimPhase.Title:
                    _modalInfoBox.Visible = false;
                    _modalTitle.Text = "IMMUNE VECTOR";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(0.42f, 0.98f, 1.0f));
                    _modalSubtitle.Text = $"SLICE - CAUTERIZE - PURIFY  ({GameVersion})";
                    _btnPrimary.Text = "PLAY";
                    _btnSecondary.Visible = false;
                    break;

                case SimPhase.Paused:
                    _modalInfoBox.Visible = false;
                    _modalTitle.Text = "PAUSED";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.42f));
                    _modalSubtitle.Text = $"STAGE {_sim.StageNumber}  |  {_sim.Board.ClearedPercent:0}%  |  {_sim.Score:N0} PTS";
                    _btnPrimary.Text = "RESUME";
                    _btnSecondary.Text = "RESTART";
                    _btnSecondary.Visible = true;
                    break;

                case SimPhase.StageClear:
                    _modalInfoBox.Visible = true;
                    string rank = _sim.Board.ClearedPercent >= 90f ? "S-RANK PURIFIED!" : "SECTOR CLEAR!";
                    _modalTitle.Text = rank;
                    _modalTitle.AddThemeColorOverride("font_color", new Color(0.36f, 1.0f, 0.78f));
                    _modalSubtitle.Text = $"STAGE {_sim.StageNumber}  |  {_sim.Board.ClearedPercent:0.0}% RECLAIMED";
                    _modalBody.Text = $"SCORE {_sim.Score:N0}   |   ENZ {_sim.Enzymes}   |   SEALED {_sim.Board.CauterizedPercent:0}%";
                    _btnPrimary.Text = $"NEXT STAGE ({_sim.StageNumber + 1})";
                    _btnSecondary.Text = "NEW RUN";
                    _btnSecondary.Visible = true;
                    break;

                case SimPhase.GameOver:
                    _modalInfoBox.Visible = true;
                    _modalTitle.Text = "NANOBOT LOST";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.34f, 0.44f));
                    _modalSubtitle.Text = _sim.LastKillInfo != null ? _sim.LastKillInfo.CauseSummary : $"STAGE {_sim.StageNumber}";
                    _modalBody.Text = $"SCORE {_sim.Score:N0}   |   ENZ {_sim.Enzymes}   |   {_sim.Board.ClearedPercent:0}% CLEARED";
                    _btnPrimary.Text = "PLAY AGAIN";
                    _btnSecondary.Visible = false;
                    break;
            }

            _btnPrimary.CallDeferred(Control.MethodName.GrabFocus);
        }

        private void RefreshSettingsButtonLabels()
        {
            _btnMusic.Text = _audio.MusicMuted ? "Music: OFF" : "Music: ON";
            _btnSfx.Text = _audio.SfxMuted ? "SFX: OFF" : "SFX: ON";
            _btnDiveMode.Text = _sim.Config.DiveMode == DiveMode.ModernPushToDive
                ? "Cut Mode: PUSH TO CUT"
                : "Cut Mode: HOLD BUTTON";
            _btnTouchMode.Text = _touchVisibility switch
            {
                TouchDeckVisibilityMode.Auto => "Touch Pills (CLOT/BOOST): AUTO",
                TouchDeckVisibilityMode.AlwaysOn => "Touch Pills (CLOT/BOOST): ON",
                _ => "Touch Pills (CLOT/BOOST): OFF"
            };
            _btnFullscreenSetting.Text = IsWeb ? "Toggle Fullscreen (Web)" : "Toggle Fullscreen (F11)";
            _btnHaptics.Text = _input.HapticsEnabled ? "Haptics: ON" : "Haptics: OFF";
        }

        private void BuildUi()
        {
            _uiLayer = new CanvasLayer { Layer = 10 };
            AddChild(_uiLayer);

            _rootUi = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _rootUi.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _uiLayer.AddChild(_rootUi);

            _topHudBar = new PanelContainer();
            _topHudBar.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.025f, 0.055f, 0.105f, 0.92f), new Color(0.20f, 0.74f, 0.90f, 0.46f), radius: 0));
            _rootUi.AddChild(_topHudBar);

            var topMargin = new MarginContainer();
            topMargin.AddThemeConstantOverride("margin_left", 16);
            topMargin.AddThemeConstantOverride("margin_right", 16);
            topMargin.AddThemeConstantOverride("margin_top", 5);
            topMargin.AddThemeConstantOverride("margin_bottom", 5);
            _topHudBar.AddChild(topMargin);

            var topHBox = new HBoxContainer();
            topHBox.AddThemeConstantOverride("separation", 18);
            topMargin.AddChild(topHBox);

            var leftCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            leftCol.AddThemeConstantOverride("separation", 3);
            var leftTop = new HBoxContainer();
            leftTop.AddThemeConstantOverride("separation", 12);
            _lblSector = CreateHudLabel("I · VASCULAR 1/2", 14, new Color(1.0f, 0.88f, 0.44f), bold: true);
            _lblCleared = CreateHudLabel("0% / 80%", 15, new Color(0.45f, 0.96f, 1.0f), bold: true);
            leftTop.AddChild(_lblSector);
            leftTop.AddChild(_lblCleared);
            _clearanceBar = new ClearanceBar { CustomMinimumSize = new Vector2(180, 11) };
            leftCol.AddChild(leftTop);
            leftCol.AddChild(_clearanceBar);
            topHBox.AddChild(leftCol);

            var midCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
            midCol.AddThemeConstantOverride("separation", 2);
            var statusRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            statusRow.AddThemeConstantOverride("separation", 16);
            _lblScore = CreateHudLabel("0   ENZ 0", 16, Colors.White, bold: true);
            _lblLives = CreateHudLabel("HP 3", 16, new Color(1.0f, 0.36f, 0.50f), bold: true);
            _lblShield = CreateHudLabel("SHD 100%", 13, new Color(0.38f, 0.95f, 1.0f), bold: true);
            _lblClot = CreateHudLabel("CLOT RDY", 13, new Color(0.32f, 1.0f, 0.78f), bold: true);
            statusRow.AddChild(_lblScore);
            statusRow.AddChild(_lblLives);
            statusRow.AddChild(_lblShield);
            statusRow.AddChild(_lblClot);
            _lblBuffs = CreateHudLabel(string.Empty, 12, new Color(1.0f, 0.92f, 0.38f), bold: true);
            _lblBuffs.HorizontalAlignment = HorizontalAlignment.Center;
            midCol.AddChild(statusRow);
            midCol.AddChild(_lblBuffs);
            topHBox.AddChild(midCol);

            _btnFullscreen = CreateGlassButton("FULL", 34);
            _btnFullscreen.CustomMinimumSize = new Vector2(68, 34);
            _btnFullscreen.Pressed += ToggleFullscreen;
            topHBox.AddChild(_btnFullscreen);

            _btnPause = CreateGlassButton("PAUSE", 34);
            _btnPause.CustomMinimumSize = new Vector2(76, 34);
            _btnPause.Pressed += () => _input.QueuePauseFromUi();
            topHBox.AddChild(_btnPause);

            _lblPrompt = CreateHudLabel(string.Empty, 12, new Color(0.70f, 0.86f, 0.96f, 0.82f));
            _lblPrompt.HorizontalAlignment = HorizontalAlignment.Center;
            _lblPrompt.VerticalAlignment = VerticalAlignment.Center;
            _rootUi.AddChild(_lblPrompt);

            _touchDeck = new TouchDeck();
            _touchDeck.OnTouchTurn += _ => _input.TriggerHaptic(0.14f, 12);
            _touchDeck.OnFrameTapped += target =>
            {
                if (_sim.Phase == SimPhase.Playing && !_sim.Player.IsCutting)
                {
                    _sim.Player.SetFrameTarget(target, _sim.Board);
                    _audio.Play("turn_snap", -14f, 1.15f);
                }
            };
            _rootUi.AddChild(_touchDeck);

            BuildBrandedModal();

            _splash = new StudioSplashOverlay();
            _splash.OnHowlCue += () => _audio.Play("wolf_howl", -3f);
            _splash.OnNosePlopCue += () => _audio.Play("nose_plop", -2f);
            _splash.OnFinished += () => SyncModalForPhase(_sim.Phase);
            _rootUi.AddChild(_splash);
        }

        private void BuildBrandedModal()
        {
            _modalBackdrop = new ColorRect { Color = new Color(0.01f, 0.02f, 0.05f, 0.68f) };
            _rootUi.AddChild(_modalBackdrop);

            _modalCard = new PanelContainer();
            _modalCard.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.03f, 0.065f, 0.125f, 0.94f), new Color(0.32f, 0.92f, 1.0f, 0.85f), radius: 16));
            _modalBackdrop.AddChild(_modalCard);

            var cardMargin = new MarginContainer();
            cardMargin.AddThemeConstantOverride("margin_left", 28);
            cardMargin.AddThemeConstantOverride("margin_right", 28);
            cardMargin.AddThemeConstantOverride("margin_top", 20);
            cardMargin.AddThemeConstantOverride("margin_bottom", 18);
            _modalCard.AddChild(cardMargin);

            var rootVBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            rootVBox.AddThemeConstantOverride("separation", 12);
            cardMargin.AddChild(rootVBox);

            var brandRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            brandRow.AddThemeConstantOverride("separation", 10);
            _modalStudioLogo = new TextureRect
            {
                Texture = _studioIconTex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(54, 54)
            };
            _modalStudioTag = CreateHudLabel("WONKY WOLF GAMES", 14, new Color(1.0f, 0.88f, 0.44f), bold: true);
            brandRow.AddChild(_modalStudioLogo);
            brandRow.AddChild(_modalStudioTag);
            rootVBox.AddChild(brandRow);

            _modalTitle = CreateHudLabel("IMMUNE VECTOR", 46, new Color(0.42f, 0.98f, 1.0f), bold: true);
            _modalTitle.HorizontalAlignment = HorizontalAlignment.Center;
            rootVBox.AddChild(_modalTitle);

            _modalSubtitle = CreateHudLabel(string.Empty, 14, new Color(1.0f, 0.86f, 0.40f), bold: true);
            _modalSubtitle.HorizontalAlignment = HorizontalAlignment.Center;
            rootVBox.AddChild(_modalSubtitle);

            _modalInfoBox = new PanelContainer { Visible = false };
            _modalInfoBox.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.02f, 0.045f, 0.09f, 0.88f), new Color(0.20f, 0.65f, 0.82f, 0.45f), radius: 10));
            var infoMargin = new MarginContainer();
            infoMargin.AddThemeConstantOverride("margin_left", 14);
            infoMargin.AddThemeConstantOverride("margin_right", 14);
            infoMargin.AddThemeConstantOverride("margin_top", 10);
            infoMargin.AddThemeConstantOverride("margin_bottom", 10);
            _modalBody = CreateHudLabel(string.Empty, 15, new Color(0.90f, 0.96f, 1.0f), bold: true);
            _modalBody.HorizontalAlignment = HorizontalAlignment.Center;
            _modalBody.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            infoMargin.AddChild(_modalBody);
            _modalInfoBox.AddChild(infoMargin);
            rootVBox.AddChild(_modalInfoBox);

            // Page 1: Main Actions
            _pageMain = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _pageMain.AddThemeConstantOverride("separation", 10);
            rootVBox.AddChild(_pageMain);

            _btnPrimary = CreateGlassButton("▶   PLAY", 54, primary: true);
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

            _btnSecondary = CreateGlassButton("↺   RESTART", 42);
            _btnSecondary.Pressed += StartNewGame;
            _pageMain.AddChild(_btnSecondary);

            _subButtonsRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _subButtonsRow.AddThemeConstantOverride("separation", 10);
            _btnOpenSettings = CreateGlassButton("SETTINGS", 42);
            _btnOpenSettings.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnOpenSettings.Pressed += () => { _modalPage = ModalSubPage.Settings; SyncModalForPhase(_sim.Phase); };
            _btnOpenGuide = CreateGlassButton("GUIDE", 42);
            _btnOpenGuide.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnOpenGuide.Pressed += () => { _modalPage = ModalSubPage.FieldGuide; SyncModalForPhase(_sim.Phase); };
            _subButtonsRow.AddChild(_btnOpenSettings);
            _subButtonsRow.AddChild(_btnOpenGuide);
            _pageMain.AddChild(_subButtonsRow);

            _btnReplayIntro = CreateGlassButton("REPLAY INTRO", 34);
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

            var audioRow = new HBoxContainer();
            audioRow.AddThemeConstantOverride("separation", 8);
            _btnMusic = CreateGlassButton(string.Empty, 40);
            _btnMusic.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnMusic.Pressed += ToggleMusic;
            _btnSfx = CreateGlassButton(string.Empty, 40);
            _btnSfx.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnSfx.Pressed += ToggleSfx;
            audioRow.AddChild(_btnMusic);
            audioRow.AddChild(_btnSfx);

            _btnDiveMode = CreateGlassButton(string.Empty, 40);
            _btnDiveMode.Pressed += ToggleDiveMode;
            _btnTouchMode = CreateGlassButton(string.Empty, 40);
            _btnTouchMode.Pressed += CycleTouchDeckVisibility;
            _btnFullscreenSetting = CreateGlassButton(string.Empty, 40);
            _btnFullscreenSetting.Pressed += ToggleFullscreen;
            _btnHaptics = CreateGlassButton(string.Empty, 40);
            _btnHaptics.Pressed += ToggleHaptics;
            _btnSettingsBack = CreateGlassButton("BACK", 44, primary: true);
            _btnSettingsBack.Pressed += () => { _modalPage = ModalSubPage.Main; SyncModalForPhase(_sim.Phase); };

            _pageSettings.AddChild(audioRow);
            _pageSettings.AddChild(_btnDiveMode);
            _pageSettings.AddChild(_btnTouchMode);
            _pageSettings.AddChild(_btnFullscreenSetting);
            _pageSettings.AddChild(_btnHaptics);
            _pageSettings.AddChild(_btnSettingsBack);

            // Page 3: Compact Field Guide
            _pageGuide = new VBoxContainer { Visible = false };
            _pageGuide.AddThemeConstantOverride("separation", 10);
            rootVBox.AddChild(_pageGuide);

            var guideBox = new PanelContainer();
            guideBox.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.02f, 0.045f, 0.09f, 0.90f), new Color(0.24f, 0.72f, 0.88f, 0.45f), radius: 10));
            var gMargin = new MarginContainer();
            gMargin.AddThemeConstantOverride("margin_left", 14);
            gMargin.AddThemeConstantOverride("margin_right", 14);
            gMargin.AddThemeConstantOverride("margin_top", 10);
            gMargin.AddThemeConstantOverride("margin_bottom", 10);
            var gCols = new HBoxContainer();
            gCols.AddThemeConstantOverride("separation", 16);

            var colViruses = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            colViruses.AddThemeConstantOverride("separation", 4);
            colViruses.AddChild(CreateHudLabel("VIRUSES", 13, new Color(0.45f, 0.98f, 1.0f), bold: true));
            AddCompactRow(colViruses, "* Flagella Mite - Fast swimmer", new Color(1.0f, 0.44f, 0.82f));
            AddCompactRow(colViruses, "* T4 Phage - Trail lunger", new Color(1.0f, 0.58f, 0.28f));
            AddCompactRow(colViruses, "* Corona - Spore spitter", new Color(0.58f, 1.0f, 0.36f));
            AddCompactRow(colViruses, "* Mitosis - Splits in 2", new Color(0.82f, 0.54f, 1.0f));
            AddCompactRow(colViruses, "* Necro Worm - Gnaws walls", new Color(1.0f, 0.36f, 0.46f));

            var colNodes = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            colNodes.AddThemeConstantOverride("separation", 4);
            colNodes.AddChild(CreateHudLabel("BIO-NODES", 13, new Color(1.0f, 0.88f, 0.42f), bold: true));
            AddCompactRow(colNodes, "[CRYO] Freeze all threats", new Color(0.38f, 0.94f, 1.0f));
            AddCompactRow(colNodes, "[LASR] Wall auto-laser", new Color(1.0f, 0.52f, 0.28f));
            AddCompactRow(colNodes, "[HYPR] Turbo + Auto-Seal", new Color(1.0f, 0.86f, 0.30f));
            AddCompactRow(colNodes, "[CLOT] 1-hit trail shield", new Color(0.36f, 1.0f, 0.72f));
            AddCompactRow(colNodes, "[BOMB / TURT] Purge / Turret", new Color(0.86f, 0.52f, 1.0f));

            gCols.AddChild(colViruses);
            gCols.AddChild(colNodes);
            gMargin.AddChild(gCols);
            guideBox.AddChild(gMargin);
            _pageGuide.AddChild(guideBox);

            _btnGuideBack = CreateGlassButton("BACK", 44, primary: true);
            _btnGuideBack.Pressed += () => { _modalPage = ModalSubPage.Main; SyncModalForPhase(_sim.Phase); };
            _pageGuide.AddChild(_btnGuideBack);

            _modalFooter = CreateHudLabel(">=15% CUTS SEAL PERMANENTLY  |  3x COMBO = FEVER x2", 12, new Color(0.60f, 0.78f, 0.90f, 0.85f));
            _modalFooter.HorizontalAlignment = HorizontalAlignment.Center;
            rootVBox.AddChild(_modalFooter);
        }

        private void AddCompactRow(VBoxContainer parent, string text, Color color)
        {
            var lbl = CreateHudLabel(text, 13, color, bold: true);
            lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            parent.AddChild(lbl);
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
                CustomMinimumSize = new Vector2(140, minHeight),
                FocusMode = Control.FocusModeEnum.All
            };
            btn.AddThemeFontOverride("font", _fontBold);
            btn.AddThemeFontSizeOverride("font_size", primary ? 20 : 14);
            Color bg = primary ? new Color(0.08f, 0.42f, 0.50f, 0.96f) : new Color(0.055f, 0.125f, 0.215f, 0.92f);
            Color hover = primary ? new Color(0.14f, 0.58f, 0.66f, 0.99f) : new Color(0.10f, 0.23f, 0.36f, 0.98f);
            Color border = primary ? new Color(0.45f, 0.98f, 1.0f, 0.98f) : new Color(0.28f, 0.74f, 0.90f, 0.70f);
            btn.AddThemeStyleboxOverride("normal", CreateGlassPanel(bg, border, radius: 10));
            btn.AddThemeStyleboxOverride("hover", CreateGlassPanel(hover, new Color(0.62f, 1.0f, 1.0f, 1.0f), radius: 10));
            btn.AddThemeStyleboxOverride("pressed", CreateGlassPanel(hover, new Color(1.0f, 0.88f, 0.42f, 1.0f), radius: 10));
            btn.AddThemeStyleboxOverride("focus", CreateGlassPanel(hover, new Color(1.0f, 0.88f, 0.38f, 1.0f), radius: 10));
            return btn;
        }
    }
}

using System;
using System.Collections.Generic;
using Godot;
using ImmuneVector.Audio;
using ImmuneVector.Core;
using ImmuneVector.InputSystem;
using ImmuneVector.Persistence;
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
        BioLab,
        Settings,
        FieldGuide,
        Leaderboard
    }

    public partial class Main : Node2D
    {
        public const string GameVersion = "v0.12.0";
        public const string StudioName = "Wonky Wolf Games";
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");
        private static bool IsMobile => OperatingSystem.IsAndroid() || OS.HasFeature("mobile");

        private GameSimulation _sim = null!;
        private BioProfileStore _profile = null!;
        private TriInputRouter _input = null!;
        private BoardRenderer _renderer = null!;
        private BioAudioEngine _audio = null!;
        private StudioSplashOverlay _splash = null!;
        private Shader? _prismFoilShader;

        private CanvasLayer _uiLayer = null!;
        private Control _rootUi = null!;
        private TouchDeck _touchDeck = null!;

        private Font _fontBold = null!;
        private Font _fontSemi = null!;
        private Texture2D? _studioIconTex;

        // Clean minimalist Top HUD
        private PanelContainer _topHudBar = null!;
        private MarginContainer _topHudMargin = null!;
        private HBoxContainer _hudTopRow = null!;
        private HBoxContainer _hudSecondRow = null!;
        private VBoxContainer _hudMidCol = null!;
        private bool _hudInPortraitMode;
        private Label _lblSector = null!;
        private Label _lblCleared = null!;
        private ClearanceBar _clearanceBar = null!;
        private Label _lblScore = null!;
        private Label _lblLives = null!;
        private Label _lblShield = null!;
        private Label _lblClot = null!;
        private TextureRect _icoLives = null!;
        private TextureRect _icoShield = null!;
        private TextureRect _icoClot = null!;
        private HBoxContainer _buffIconRow = null!;
        private HBoxContainer _chipCryo = null!;
        private Label _lblChipCryo = null!;
        private HBoxContainer _chipLaser = null!;
        private Label _lblChipLaser = null!;
        private HBoxContainer _chipHyper = null!;
        private Label _lblChipHyper = null!;
        private HBoxContainer _chipAegis = null!;
        private Label _lblChipAegis = null!;
        private HBoxContainer _chipMythic = null!;
        private Label _lblChipMythic = null!;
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
        private Button _btnContinue = null!;
        private Button _btnPrimary = null!;
        private Button _btnDaily = null!;
        private Button _btnSecondary = null!;
        private HBoxContainer _subButtonsRow = null!;
        private Button _btnOpenLab = null!;
        private Button _btnOpenLeaderboard = null!;
        private Button _btnOpenSettings = null!;
        private Button _btnOpenGuide = null!;
        private HBoxContainer _gameOverSubmitRow = null!;
        private LineEdit _txtPilotName = null!;
        private Button _btnSubmitScore = null!;
        private Label _lblSubmitStatus = null!;
        private HBoxContainer _footerActionsRow = null!;
        private Button _btnReplayIntro = null!;
        private Button _btnExitGame = null!;

        // Bio-Lab Hangar Page
        private VBoxContainer _pageLab = null!;
        private Label _lblLabHeader = null!;
        private Label _lblLabDetail = null!;
        private readonly Button[] _btnChassis = new Button[RoguelikeCatalog.ChassisCount];
        private readonly Button[] _btnUpgrades = new Button[4];
        private readonly Button[] _btnPacts = new Button[4];
        private Button _btnLabBack = null!;

        // Settings Page
        private VBoxContainer _pageSettings = null!;
        private Button _btnMusic = null!;
        private Button _btnSfx = null!;
        private Button _btnQuality = null!;
        private Button _btnDiveMode = null!;
        private Button _btnTouchMode = null!;
        private Button _btnFullscreenSetting = null!;
        private Button _btnHaptics = null!;
        private Button _btnSettingsBack = null!;

        // Field Guide Page
        private VBoxContainer _pageGuide = null!;
        private BoxContainer _guideCols = null!;
        private Button _btnGuideBack = null!;

        // Hall of Vectors Leaderboard Page
        private VBoxContainer _pageLeaderboard = null!;
        private Button _btnLbAllTime = null!;
        private Button _btnLbDaily = null!;
        private VBoxContainer _lbRowsContainer = null!;
        private Button _btnLbBack = null!;
        private bool _leaderboardShowDaily;
        private bool _runScoreSubmitted;
        private int _lastSubmittedRank = -1;

        private Label _modalFooter = null!;

        // Between-Stage Holographic Mutation Draft Overlay
        private ColorRect _draftBackdrop = null!;
        private PanelContainer _draftPanel = null!;
        private Label _draftSubtitle = null!;
        private BoxContainer _draftCardsRow = null!;
        private readonly PanelContainer[] _draftCards = new PanelContainer[3];
        private readonly ColorRect[] _draftFoils = new ColorRect[3];
        private readonly ShaderMaterial?[] _draftFoilMats = new ShaderMaterial?[3];
        private readonly Label[] _draftTags = new Label[3];
        private readonly MutationEmblemArt[] _draftArts = new MutationEmblemArt[3];
        private readonly Label[] _draftTitles = new Label[3];
        private readonly Label[] _draftDescs = new Label[3];
        private readonly Label[] _draftSpliceBadges = new Label[3];
        private readonly Button[] _draftPickBtns = new Button[3];

        // Achievement Toast Banner
        private PanelContainer _toastPanel = null!;
        private Label _toastTitle = null!;
        private Label _toastSub = null!;
        private float _toastTimer;
        private readonly Queue<(string Title, string Sub)> _toastQueue = new Queue<(string, string)>();

        private TouchDeckVisibilityMode _touchVisibility = TouchDeckVisibilityMode.Auto;
        private SimPhase _lastDisplayedPhase = (SimPhase)255;
        private ModalSubPage _modalPage = ModalSubPage.Main;
        private float _hitstopTimer;
        private float _stageClearDelayTimer;
        private float _foilTime;
        private int _bankedEnzymesThisRun;

        private Vector2 _lastViewportSize;
        private Vector2I _lastWindowSize;
        private Rect2I _lastSafeArea;
        private bool _layoutDirty = true;
        private bool _isUpdatingScale;
        private float _orientationSettleTimer;
        private float _webFocusPollTimer;

        private readonly Queue<(string Mode, string Path)> _captureQueue = new Queue<(string, string)>();
        private int _captureWaitFrames;
        private string _activeCapturePath = string.Empty;
        private bool _trailerMode;
        private float _trailerTime;
        private int _trailerStageIdx = -1;

        public override void _Ready()
        {
            // Disable unused Godot physics servers (all collisions use deterministic swept C# core!)
            PhysicsServer2D.SetActive(false);
            PhysicsServer3D.SetActive(false);

            if (IsWeb)
            {
                Engine.MaxFps = 0;
            }

            _fontBold = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            _fontSemi = GD.Load<Font>("res://Assets/Fonts/Rajdhani-SemiBold.ttf") ?? ThemeDB.FallbackFont;
            _studioIconTex = GD.Load<Texture2D>("res://Assets/Sprites/ui/wonky_wolf_logo.png");
            _prismFoilShader = GD.Load<Shader>("res://Shaders/prism_foil.gdshader");

            _profile = new BioProfileStore();
            _profile.Load();

            _sim = new GameSimulation();
            _sim.Config.DiveMode = (DiveMode)_profile.Data.DiveMode;
            _touchVisibility = (TouchDeckVisibilityMode)_profile.Data.TouchVisibility;

            _input = new TriInputRouter
            {
                HapticsEnabled = _profile.Data.HapticsEnabled
            };

            _audio = new BioAudioEngine();
            AddChild(_audio);
            _audio.MusicMuted = _profile.Data.MusicMuted;
            _audio.SfxMuted = _profile.Data.SfxMuted;

            _renderer = new BoardRenderer();
            AddChild(_renderer);
            _renderer.Initialize(_sim);
            _renderer.SetQuality(_profile.EffectiveQuality);

            BuildUi();
            GetViewport().SizeChanged += OnViewportSizeChanged;
            SyncViewportScaleAndLayout(force: true);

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
                    _captureQueue.Enqueue(("draft", $"{outDir}/04_mutation_draft.png"));
                    _captureQueue.Enqueue(("pulmonary", $"{outDir}/06_stage3_pulmonary.png"));
                    _captureQueue.Enqueue(("citadel", $"{outDir}/05_stage6_multiboss.png"));
                    _captureQueue.Enqueue(("hepatic", $"{outDir}/07_stage7_hepatic.png"));
                    _captureQueue.Enqueue(("renal", $"{outDir}/08_stage8_renal.png"));
                    _captureQueue.Enqueue(("leaderboard", $"{outDir}/09_leaderboard.png"));
                    _captureQueue.Enqueue(("guide", $"{outDir}/10_field_guide_icons.png"));
                }
                else if (args[i] == "--capture-trailer")
                {
                    skipSplash = true;
                    _trailerMode = true;
                    _trailerTime = 0f;
                    _trailerStageIdx = -1;
                }
                else if (args[i] == "--capture-preview" && i + 1 < args.Length)
                {
                    skipSplash = true;
                    _captureQueue.Enqueue(("gameplay", args[i + 1]));
                }
#endif
            }

            SyncModalForPhase(_sim.Phase);
            ApplyPowerProfile();

#if DEBUG
            if (_captureQueue.Count > 0)
            {
                BeginNextCapture();
            }
            else if (_trailerMode)
            {
                _splash.Skip();
                StartNewGame();
                SeedShowcaseBioNodes();
            }
            else
#endif
            if (!skipSplash)
            {
                _modalBackdrop.Visible = false;
                _splash.StartSplash();
            }
        }

        private static bool IsWebTabHidden()
        {
            if (!IsWeb) return false;
            var res = JavaScriptBridge.Eval("Boolean(window.__ivIsTabHidden && window.__ivIsTabHidden());");
            return res.VariantType == Variant.Type.Bool && res.AsBool();
        }

        private static bool ConsumeWebPauseRequest()
        {
            if (!IsWeb) return false;
            var res = JavaScriptBridge.Eval("Boolean(window.__ivConsumePauseRequest && window.__ivConsumePauseRequest());");
            return res.VariantType == Variant.Type.Bool && res.AsBool();
        }

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationFocusOut || what == NotificationApplicationPaused)
            {
                if (_sim != null && _sim.Phase == SimPhase.Playing)
                {
                    _modalPage = ModalSubPage.Main;
                    _sim.SetPaused(true);
                    BankRunProgress(saveSession: true);
                    _touchDeck?.ResetTouches();
                    _input?.ClearHeldInputs();
                    SyncModalForPhase(_sim.Phase);
                }
                _audio?.SetSuspended(true);
                if (IsMobile)
                {
                    DisplayServer.ScreenSetKeepOn(false);
                    Engine.MaxFps = 15;
                }
            }
            else if (what == NotificationApplicationFocusIn || what == NotificationApplicationResumed)
            {
                if (!IsWeb || !IsWebTabHidden())
                    _audio?.SetSuspended(false);
                ApplyPowerProfile();
            }
            else if (what == NotificationWMGoBackRequest)
            {
                // Android system Back gesture opens/closes menu cleanly!
                _input?.QueuePauseFromUi();
            }
            else if (what == NotificationWMCloseRequest)
            {
                if (_sim != null && (_sim.Phase == SimPhase.Playing || _sim.Phase == SimPhase.Paused || _sim.Phase == SimPhase.StageClear || _sim.Phase == SimPhase.MutationDraft))
                    BankRunProgress(saveSession: true);
            }
        }

        private void ApplyPowerProfile()
        {
            if (IsWeb) return;
            if (!IsMobile) return;
            bool playing = _sim != null && _sim.Phase == SimPhase.Playing && !_splash.IsPlaying;
            DisplayServer.ScreenSetKeepOn(playing);
            Engine.MaxFps = playing ? 60 : 30;
        }

        public override void _Input(InputEvent @event)
        {
            if (_splash.IsPlaying) return;
            if (@event is InputEventKey key && key.Pressed && !key.Echo)
            {
                if (_txtPilotName != null && _txtPilotName.HasFocus())
                    return;
                if (key.Keycode == Key.Escape)
                {
                    _input.QueuePauseFromUi();
                    GetViewport().SetInputAsHandled();
                    return;
                }
                if (_sim.Phase == SimPhase.MutationDraft && !_modalBackdrop.Visible)
                {
                    if (key.Keycode == Key.Key1) { ChooseDraftMutation(0); GetViewport().SetInputAsHandled(); return; }
                    if (key.Keycode == Key.Key2) { ChooseDraftMutation(1); GetViewport().SetInputAsHandled(); return; }
                    if (key.Keycode == Key.Key3) { ChooseDraftMutation(2); GetViewport().SetInputAsHandled(); return; }
                }
            }
            _input.HandleInputEvent(@event);
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;
            if (IsWeb)
            {
                _webFocusPollTimer -= dt;
                if (_webFocusPollTimer <= 0f || dt > 0.25f)
                {
                    _webFocusPollTimer = 0.12f;
                    bool tabHidden = IsWebTabHidden();
                    bool pauseRequested = ConsumeWebPauseRequest();
                    if ((pauseRequested || tabHidden) && _sim.Phase == SimPhase.Playing && !_splash.IsPlaying)
                    {
                        _modalPage = ModalSubPage.Main;
                        _sim.SetPaused(true);
                        BankRunProgress(saveSession: true);
                        _touchDeck.ResetTouches();
                        _input.ClearHeldInputs();
                        SyncModalForPhase(_sim.Phase);
                    }
                    _audio.SetSuspended(tabHidden);
                    if (tabHidden)
                        return;
                }
            }
            if (_orientationSettleTimer > 0f)
                _orientationSettleTimer = MathF.Max(0f, _orientationSettleTimer - dt);
            Vector2 vpNow = GetViewportRect().Size;
            bool needLayout = _layoutDirty || vpNow != _lastViewportSize;
            if (!needLayout && IsMobile)
            {
                Vector2I winNow = DisplayServer.WindowGetSize();
                if (winNow != _lastWindowSize || (_orientationSettleTimer > 0f && DisplayServer.GetDisplaySafeArea() != _lastSafeArea))
                    needLayout = true;
            }
            if (needLayout)
                SyncViewportScaleAndLayout(force: false);

            _foilTime += dt;
            for (int i = 0; i < 3; i++)
                _draftFoilMats[i]?.SetShaderParameter("u_time", _foilTime + i * 0.7f);

            UpdateAchievementToast(dt);

#if DEBUG
            if (_trailerMode)
            {
                TickTrailerChoreography(dt);
                return;
            }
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
                paused: _sim.Phase == SimPhase.Paused || _sim.Phase == SimPhase.MutationDraft,
                fever: _sim.IsFeverActive,
                enraged: _sim.IsBossEnraged,
                splashActive: _splash.IsPlaying,
                stagePitch: _sim.ActiveBlueprint.MusicPitch);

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
                    BankRunProgress(saveSession: true);
                    SyncModalForPhase(_sim.Phase);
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
                        SyncModalForPhase(_sim.Phase);
                    }
                }
                else if (_sim.Phase == SimPhase.Title)
                {
                    if (_modalPage != ModalSubPage.Main)
                    {
                        _modalPage = ModalSubPage.Main;
                        SyncModalForPhase(_sim.Phase);
                    }
                }
                else if (_sim.Phase == SimPhase.MutationDraft)
                {
                    // Toggle menu over Mutation Draft so Escape ALWAYS lets you reach Settings / Exit!
                    if (_modalBackdrop.Visible)
                    {
                        if (_modalPage != ModalSubPage.Main)
                        {
                            _modalPage = ModalSubPage.Main;
                            SyncModalForPhase(SimPhase.Paused);
                        }
                        else
                        {
                            SyncModalForPhase(SimPhase.MutationDraft);
                        }
                    }
                    else
                    {
                        _modalPage = ModalSubPage.Main;
                        _draftBackdrop.Visible = false;
                        _modalBackdrop.Visible = true;
                        SyncPauseOverlayDuringDraft();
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
                        OpenMutationDraft();
                }
            }

            if (_touchDeck.Visible && _sim.Phase == SimPhase.Playing)
            {
                _input.SetTouchState(
                    _touchDeck.CurrentDir,
                    _touchDeck.OverdriveHeld,
                    _touchDeck.ConsumeAbilityJustPressed(),
                    _touchDeck.ConsumeCancelCutRequested());
            }
            else
            {
                _touchDeck.ResetTouches();
                _input.SetTouchState(CardinalDir.None, false, false, false);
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
                    BankRunProgress(saveSession: true);
                    EnqueueToast("CHECKPOINT SAVED", $"STAGE {_sim.StageNumber} CLEAR - HP {_sim.Lives}/{_sim.RunMaxLives}");
                    _stageClearDelayTimer = 0.85f;
                    _lastDisplayedPhase = SimPhase.StageClear;
                }
                else
                {
                    if (_sim.Phase == SimPhase.GameOver)
                    {
                        BankRunProgress(saveSession: false);
                        _profile.ClearSession();
                    }
                    _modalPage = ModalSubPage.Main;
                    SyncModalForPhase(_sim.Phase);
                }
                ApplyPowerProfile();
            }
        }

#if DEBUG
        private void BeginNextCapture()
        {
            if (_captureQueue.Count == 0) return;
            SyncViewportScaleAndLayout(force: true);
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
                SeedShowcaseBioNodes();
                _sim.GrantCryoStasis(4.2f);
                _sim.Player.GrantHyperScalpel(6.0f);
                _sim.Player.GrantAntibodyLaser(8.0f);
                _sim.Player.GrantClotAegis();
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
                _sim.Boss.Position = new Vec2(_sim.Board.Width * 0.72f, _sim.Board.Height * 0.36f);
                foreach (var v in _sim.Viruses)
                    v.Position = new Vec2(MathF.Max(v.Position.X, _sim.Board.Width * 0.46f), MathF.Min(v.Position.Y, _sim.Board.Height * 0.68f));
                for (int s = 0; s < 30; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Left });
                for (int s = 0; s < 58; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                for (int s = 0; s < 62; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = true });
                DispatchFrameEvents();
                _captureWaitFrames = 4;
            }
            else if (mode == "draft")
            {
                _splash.Skip();
                StartNewGame();
                _sim.GrantMutationDirectly(MutationId.CryoWake);
                _sim.BeginMutationDraft();
                SyncModalForPhase(_sim.Phase);
                _captureWaitFrames = 4;
            }
            else if (mode == "pulmonary")
            {
                _splash.Skip();
                StartNewGame();
                _sim.SetupStage(3, resetRun: false);
                _renderer.ApplySectorPalette(_sim.StageNumber);
                for (int s = 0; s < 25; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Right });
                for (int s = 0; s < 16; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                _captureWaitFrames = 4;
            }
            else if (mode == "citadel")
            {
                _splash.Skip();
                StartNewGame();
                _sim.SetupStage(6, resetRun: false);
                _renderer.ApplySectorPalette(_sim.StageNumber);
                for (int s = 0; s < 18; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Left });
                for (int s = 0; s < 14; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                _captureWaitFrames = 4;
            }
            else if (mode == "hepatic")
            {
                _splash.Skip();
                StartNewGame();
                _sim.SetupStage(7, resetRun: false);
                _renderer.ApplySectorPalette(_sim.StageNumber);
                for (int s = 0; s < 20; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Right });
                for (int s = 0; s < 15; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                _captureWaitFrames = 4;
            }
            else if (mode == "renal")
            {
                _splash.Skip();
                StartNewGame();
                _sim.SetupStage(8, resetRun: false);
                _renderer.ApplySectorPalette(_sim.StageNumber);
                for (int s = 0; s < 20; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Left });
                for (int s = 0; s < 15; s++)
                    _sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                _captureWaitFrames = 4;
            }
            else if (mode == "leaderboard")
            {
                _splash.Skip();
                _sim.SetupStage(1, resetRun: true);
                _renderer.ApplySectorPalette(1);
                _leaderboardShowDaily = false;
                _lastSubmittedRank = 0;
                _modalPage = ModalSubPage.Leaderboard;
                SyncModalForPhase(SimPhase.Title);
                _captureWaitFrames = 4;
            }
            else if (mode == "guide")
            {
                _splash.Skip();
                _sim.SetupStage(1, resetRun: true);
                _renderer.ApplySectorPalette(1);
                _modalPage = ModalSubPage.FieldGuide;
                SyncModalForPhase(SimPhase.Title);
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
                    case "life_up":
                        _audio.Play("life_up", -4f);
                        _input.TriggerHaptic(0.60f, 70);
                        break;
                    case "cut_cancel":
                        _audio.Play("turn_snap", -11f, 0.78f);
                        _input.TriggerHaptic(0.16f, 16);
                        break;
                    case "self_trap_block":
                        _audio.Play("shield_deflect", -10f, 0.72f);
                        _input.TriggerHaptic(0.22f, 20);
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
                    case "phase_dash":
                        _audio.Play("gimmick_shift", -4f, 1.35f);
                        _input.TriggerHaptic(0.42f, 45);
                        break;
                    case "bile_sweep":
                        _audio.Play("heartbeat_pulse", -3f, 0.72f);
                        _input.TriggerHaptic(0.50f, 65);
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
                    case "trail_chase_start":
                        _audio.Play("trail_chase_start", -4f);
                        _input.TriggerHaptic(0.55f, 55);
                        break;
                    case "narrow_escape":
                        _audio.Play("narrow_escape", -4f);
                        _input.TriggerHaptic(0.50f, 50);
                        break;
                    case "player_hit":
                        _audio.Play("player_hit", -3f);
                        _input.TriggerHaptic(0.95f, 120);
                        break;
                    case "stage_clear":
                        _audio.Play("stage_clear", -3f);
                        _input.TriggerHaptic(0.8f, 110);
                        break;
                    case "mutation_pick":
                        _audio.Play("mutation_pick", -4f);
                        _input.TriggerHaptic(0.45f, 55);
                        break;
                    case "apex_splice":
                        _hitstopTimer = 0.06f;
                        _audio.Play("apex_splice", -2f);
                        _input.TriggerHaptic(0.85f, 100);
                        UnlockAchievementWithToast(AchievementId.ApexSpliceAwakened);
                        break;
                    case "bio_reaction":
                        _hitstopTimer = 0.05f;
                        _audio.Play("bio_reaction", -3f);
                        _input.TriggerHaptic(0.65f, 80);
                        break;
                    case "witch_time":
                        _audio.Play("witch_time", -5f);
                        _input.TriggerHaptic(0.28f, 30);
                        break;
                    case "mythic_core":
                        _hitstopTimer = 0.065f;
                        _audio.Play("mythic_core", -2f);
                        _input.TriggerHaptic(0.9f, 110);
                        break;
                    case "twin_sever":
                        _hitstopTimer = 0.07f;
                        _audio.Play("twin_sever", -2f);
                        _input.TriggerHaptic(0.9f, 110);
                        break;
                    case "heartbeat_pulse":
                        _audio.Play("heartbeat_pulse", -4f);
                        _input.TriggerHaptic(0.35f, 45);
                        break;
                    case "hazard_purified":
                        _hitstopTimer = 0.045f;
                        _audio.Play("hazard_purified", -4f);
                        _input.TriggerHaptic(0.60f, 75);
                        break;
                    case "gimmick_shift":
                        _audio.Play("gimmick_shift", -7f);
                        break;
                    case "achievement":
                        UnlockAchievementWithToast((AchievementId)(int)ev.Value);
                        break;
                }
            }
        }

        private void EnqueueToast(string title, string sub)
        {
            _toastQueue.Enqueue((title, sub));
        }

        private void UnlockAchievementWithToast(AchievementId id)
        {
            if (_profile.UnlockAchievement(id))
            {
                EnqueueToast($"TROPHY: {RoguelikeCatalog.AchievementTitle(id)}",
                    $"{_profile.UnlockedAchievementCount()}/{RoguelikeCatalog.AchievementCount} UNLOCKED");
                _audio.Play("achievement_unlock", -4f);
            }
        }

        private void UpdateAchievementToast(float dt)
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f)
                {
                    _toastPanel.Visible = false;
                }
            }
            if (_toastTimer <= 0f && _toastQueue.Count > 0)
            {
                var (title, sub) = _toastQueue.Dequeue();
                _toastTitle.Text = title;
                _toastSub.Text = sub;
                _toastPanel.Visible = true;
                _toastTimer = 3.2f;
            }
        }

        private void BankRunProgress(bool saveSession)
        {
            int delta = Math.Max(0, _sim.Enzymes - _bankedEnzymesThisRun);
            _bankedEnzymesThisRun = Math.Max(_bankedEnzymesThisRun, _sim.Enzymes);
            _profile.RecordRunRewards(_sim.Score, delta, _sim.StageNumber, _sim.ActiveSetup.IsDailyOutbreak, _sim.ActiveSetup.DailySeed);
            if (saveSession && _sim.Lives > 0 && _sim.Phase != SimPhase.Title && _sim.Phase != SimPhase.GameOver)
                _profile.SaveSession(_sim.ExportSession());
        }

        private void SubmitCurrentRunScore(bool silentIfAuto = false)
        {
            if (_runScoreSubmitted || _sim.Score <= 0) return;
            _runScoreSubmitted = true;
            string pilot = _txtPilotName != null && !string.IsNullOrWhiteSpace(_txtPilotName.Text)
                ? _txtPilotName.Text
                : _profile.Data.PilotName;
            string chassisName = RoguelikeCatalog.GetChassis(_sim.ActiveSetup.Chassis).Name;
            string sectorName = RoguelikeCatalog.OrganSectorName(_sim.StageNumber);
            _lastSubmittedRank = _profile.RecordLeaderboardRun(
                pilot,
                _sim.Score,
                _sim.StageNumber,
                sectorName,
                chassisName,
                _sim.ActiveMutations.Count,
                _sim.ActiveSetup.IsDailyOutbreak);
            RefreshLeaderboardUi();

            if (!silentIfAuto)
            {
                if (_lblSubmitStatus != null)
                {
                    _lblSubmitStatus.Visible = true;
                    _lblSubmitStatus.Text = _lastSubmittedRank >= 0
                        ? $"RANK #{_lastSubmittedRank + 1} RECORDED!"
                        : "RUN LOGGED";
                }
                if (_gameOverSubmitRow != null)
                    _gameOverSubmitRow.Visible = false;
                if (_lastSubmittedRank >= 0)
                    _audio.Play("achievement_unlock", -4f);
            }
        }

        private void StartNewGame()
        {
            _stageClearDelayTimer = 0f;
            _modalPage = ModalSubPage.Main;
            _runScoreSubmitted = false;
            _lastSubmittedRank = -1;
            _bankedEnzymesThisRun = 0;
            _profile.ClearSession();
            _sim.StartNewRun(_profile.BuildStandardRunSetup());
            _renderer.ApplySectorPalette(_sim.StageNumber);
            SyncModalForPhase(_sim.Phase);
            ApplyPowerProfile();
        }

        private void StartDailyGame()
        {
            _stageClearDelayTimer = 0f;
            _modalPage = ModalSubPage.Main;
            _runScoreSubmitted = false;
            _lastSubmittedRank = -1;
            _bankedEnzymesThisRun = 0;
            _profile.ClearSession();
            _sim.StartNewRun(_profile.BuildDailyRunSetup());
            _renderer.ApplySectorPalette(_sim.StageNumber);
            SyncModalForPhase(_sim.Phase);
            ApplyPowerProfile();
        }

        private void ContinueSavedGame()
        {
            if (_profile.SavedSession == null)
            {
                StartNewGame();
                return;
            }
            _stageClearDelayTimer = 0f;
            _modalPage = ModalSubPage.Main;
            _runScoreSubmitted = false;
            _lastSubmittedRank = -1;
            _sim.RestoreSession(_profile.SavedSession);
            _bankedEnzymesThisRun = _sim.Enzymes;
            _renderer.ApplySectorPalette(_sim.StageNumber);
            SyncModalForPhase(_sim.Phase);
            ApplyPowerProfile();
        }

        private void OpenMutationDraft()
        {
            _stageClearDelayTimer = 0f;
            _modalPage = ModalSubPage.Main;
            _sim.BeginMutationDraft();
            BankRunProgress(saveSession: true);
            SyncModalForPhase(_sim.Phase);
        }

        private void ChooseDraftMutation(int idx)
        {
            if (_sim.Phase != SimPhase.MutationDraft) return;
            _sim.PickMutation(idx);
            DispatchFrameEvents();
            _renderer.ApplySectorPalette(_sim.StageNumber);
            BankRunProgress(saveSession: true);
            EnqueueToast("CHECKPOINT SAVED", $"STAGE {_sim.StageNumber} READY - HP {_sim.Lives}/{_sim.RunMaxLives}");
            SyncModalForPhase(_sim.Phase);
            ApplyPowerProfile();
        }

        private void QuitGameSafely()
        {
            if (_sim != null && (_sim.Phase == SimPhase.Playing || _sim.Phase == SimPhase.Paused || _sim.Phase == SimPhase.StageClear || _sim.Phase == SimPhase.MutationDraft))
                BankRunProgress(saveSession: true);
            else
                _profile?.SaveProfile();
            GetTree().Quit();
        }

        private void ReturnToTitle()
        {
            if (_sim.Phase == SimPhase.Paused || _sim.Phase == SimPhase.Playing || _sim.Phase == SimPhase.StageClear || _sim.Phase == SimPhase.MutationDraft)
                BankRunProgress(saveSession: true);
            else if (_sim.Phase == SimPhase.GameOver)
                SubmitCurrentRunScore(silentIfAuto: true);
            _sim.SetupStage(1, resetRun: true);
            _sim.SetPaused(false);
            _modalPage = ModalSubPage.Main;
            // Force back to Title phase cleanly
            var fresh = new GameSimulation();
            fresh.Config.DiveMode = _sim.Config.DiveMode;
            _sim = fresh;
            _renderer.Initialize(_sim);
            _renderer.SetQuality(_profile.EffectiveQuality);
            UpdateResponsiveLayout();
            SyncModalForPhase(SimPhase.Title);
            ApplyPowerProfile();
        }
        private void ToggleDiveMode()
        {
            _sim.Config.DiveMode = _sim.Config.DiveMode == DiveMode.ModernPushToDive
                ? DiveMode.ClassicHoldToDive
                : DiveMode.ModernPushToDive;
            _profile.Data.DiveMode = (int)_sim.Config.DiveMode;
            _profile.SaveProfile();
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
            _profile.Data.TouchVisibility = (int)_touchVisibility;
            _profile.SaveProfile();
            RefreshSettingsButtonLabels();
            UpdateResponsiveLayout();
        }

        private void CycleQuality()
        {
            GraphicsQuality next = (GraphicsQuality)(((int)_profile.EffectiveQuality + 1) % 4);
            _profile.EffectiveQuality = next;
            _profile.SaveProfile();
            _renderer.SetQuality(next);
            RefreshSettingsButtonLabels();
        }

        private void ToggleMusic()
        {
            _audio.MusicMuted = !_audio.MusicMuted;
            _profile.Data.MusicMuted = _audio.MusicMuted;
            _profile.SaveProfile();
            RefreshSettingsButtonLabels();
        }

        private void ToggleSfx()
        {
            _audio.SfxMuted = !_audio.SfxMuted;
            _profile.Data.SfxMuted = _audio.SfxMuted;
            _profile.SaveProfile();
            RefreshSettingsButtonLabels();
        }

        private void ToggleHaptics()
        {
            _input.HapticsEnabled = !_input.HapticsEnabled;
            _profile.Data.HapticsEnabled = _input.HapticsEnabled;
            _profile.SaveProfile();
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

        private void OnViewportSizeChanged()
        {
            if (_isUpdatingScale) return;
            _layoutDirty = true;
            _orientationSettleTimer = IsMobile ? 1.2f : 0.25f;
        }

        private void SyncViewportScaleAndLayout(bool force)
        {
            if (_isUpdatingScale) return;
            _isUpdatingScale = true;
            try
            {
                var root = GetTree().Root;
                Vector2I winSize = DisplayServer.WindowGetSize();
                if (IsMobile && (winSize.X <= 0 || winSize.Y <= 0))
                    winSize = DisplayServer.ScreenGetSize();

                bool winChanged = winSize != _lastWindowSize;
                bool wantPortrait = (winSize.X > 0 && winSize.Y > 0)
                    ? winSize.Y > winSize.X
                    : GetViewportRect().Size.Y > GetViewportRect().Size.X;
                Vector2I targetScale = wantPortrait ? new Vector2I(720, 1280) : new Vector2I(1280, 720);

                if (IsMobile)
                {
                    if (winSize.X > 0 && winSize.Y > 0 && root.Size != winSize)
                        root.Size = winSize;
                    root.ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;
                    root.ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
                    if (winChanged || root.ContentScaleSize != targetScale)
                    {
                        root.ContentScaleSize = new Vector2I(targetScale.X + 1, targetScale.Y);
                        root.ContentScaleSize = targetScale;
                    }
                    if (winSize.X > 0 && winSize.Y > 0)
                    {
                        RenderingServer.ViewportAttachToScreen(
                            root.GetViewportRid(),
                            new Rect2(0, 0, winSize.X, winSize.Y),
                            (int)DisplayServer.MainWindowId);
                    }
                }
                else if (root.ContentScaleSize != targetScale)
                {
                    root.ContentScaleSize = targetScale;
                }

                _lastWindowSize = winSize;
                _layoutDirty = false;
                if (IsMobile)
                    _lastSafeArea = DisplayServer.GetDisplaySafeArea();
                UpdateResponsiveLayout();
                _lastViewportSize = GetViewportRect().Size;
            }
            finally
            {
                _isUpdatingScale = false;
            }
        }

        private void UpdateHudOrientationLayout(bool isPortrait, float safeLeft, float safeTop, float safeRight)
        {
            int padL = (int)MathF.Ceiling(safeLeft) + (isPortrait ? 10 : 12);
            int padR = (int)MathF.Ceiling(safeRight) + (isPortrait ? 10 : 12);
            int padT = (int)MathF.Ceiling(safeTop) + 3;
            _topHudMargin.AddThemeConstantOverride("margin_left", padL);
            _topHudMargin.AddThemeConstantOverride("margin_right", padR);
            _topHudMargin.AddThemeConstantOverride("margin_top", padT);
            _topHudMargin.AddThemeConstantOverride("margin_bottom", 3);

            if (isPortrait != _hudInPortraitMode)
            {
                _hudInPortraitMode = isPortrait;
                if (isPortrait)
                {
                    _hudTopRow.RemoveChild(_hudMidCol);
                    _hudSecondRow.AddChild(_hudMidCol);
                    _hudSecondRow.Visible = true;
                }
                else
                {
                    _hudSecondRow.RemoveChild(_hudMidCol);
                    _hudTopRow.AddChild(_hudMidCol);
                    _hudTopRow.MoveChild(_hudMidCol, 1);
                    _hudSecondRow.Visible = false;
                }
            }
        }

        private void UpdateResponsiveLayout()
        {
            Vector2 vp = GetViewportRect().Size;
            if (vp.X <= 1f || vp.Y <= 1f) return;

            bool isPortrait = vp.Y > vp.X;
            bool showPills = ShouldShowTouchPills(vp);

            float safeLeft = 0f, safeTop = 0f, safeRight = 0f, safeBottom = 0f;
            if (IsMobile)
            {
                Vector2I winSize = DisplayServer.WindowGetSize();
                if (winSize.X <= 0 || winSize.Y <= 0) winSize = DisplayServer.ScreenGetSize();
                if (winSize.X > 0 && winSize.Y > 0)
                {
                    Rect2I safe = DisplayServer.GetDisplaySafeArea();
                    if (safe.Size.X > 0 && safe.Size.Y > 0 && safe.Size.X <= winSize.X && safe.Size.Y <= winSize.Y)
                    {
                        float scaleX = vp.X / winSize.X;
                        float scaleY = vp.Y / winSize.Y;
                        safeLeft = Math.Clamp(safe.Position.X * scaleX, 0f, 72f);
                        safeTop = Math.Clamp(safe.Position.Y * scaleY, 0f, 72f);
                        safeRight = Math.Clamp((winSize.X - (safe.Position.X + safe.Size.X)) * scaleX, 0f, 72f);
                        safeBottom = Math.Clamp((winSize.Y - (safe.Position.Y + safe.Size.Y)) * scaleY, 0f, 64f);
                    }
                }
            }

            // Sleek, minimized HUD bar & zero bottom arrow pad -> maximum playfield size on EVERY platform!
            float hudContentH = isPortrait ? 68f : 44f;
            UpdateHudOrientationLayout(isPortrait, safeLeft, safeTop, safeRight);
            float topBarTotalH = MathF.Max(safeTop + hudContentH, _topHudBar.GetCombinedMinimumSize().Y);

            _topHudBar.Position = Vector2.Zero;
            _topHudBar.Size = new Vector2(vp.X, topBarTotalH);

            // Fullscreen transparent direct-touch overlay (active during gameplay only)
            _touchDeck.Visible = _sim.Phase == SimPhase.Playing && !_splash.IsPlaying;
            _touchDeck.ShowActionPills = showPills;
            _touchDeck.Position = Vector2.Zero;
            _touchDeck.Size = vp;

            bool showPrompt = !IsMobile && !isPortrait;
            float promptHeight = showPrompt ? 16f : 0f;
            _lblPrompt.Visible = showPrompt;
            if (showPrompt)
            {
                _lblPrompt.Position = new Vector2(safeLeft + 8f, vp.Y - safeBottom - promptHeight);
                _lblPrompt.Size = new Vector2(MathF.Max(80f, vp.X - safeLeft - safeRight - 16f), promptHeight);
            }

            // Maximize viewport-adaptive microscope slide edge-to-edge inside safe area
            float padX = isPortrait ? 6f : 8f;
            float padY = 5f;
            float availLeft = safeLeft + padX;
            float availRight = vp.X - safeRight - padX;
            float availTop = topBarTotalH + padY;
            float availBottom = vp.Y - safeBottom - promptHeight - padY;
            float availW = MathF.Max(120f, availRight - availLeft);
            float availH = MathF.Max(120f, availBottom - availTop);

            var (prefW, prefH) = GameSimulation.ComputeResponsiveGridSize(availW / availH);
            if (_sim.SetPreferredBoardSize(prefW, prefH))
                _renderer.ApplySectorPalette(_sim.StageNumber);

            float targetAspect = (float)_sim.Board.Width / _sim.Board.Height;
            float arenaW = availW;
            float arenaH = arenaW / targetAspect;
            if (arenaH > availH)
            {
                arenaH = availH;
                arenaW = arenaH * targetAspect;
            }

            float arenaX = availLeft + (availW - arenaW) * 0.5f;
            float arenaY = availTop + (availH - arenaH) * 0.5f;
            var arenaRect = new Rect2(arenaX, arenaY, arenaW, arenaH);
            _renderer.SetArenaRect(arenaRect);
            _touchDeck.ConfigureArena(arenaRect, topBarTotalH, _sim.Board, safeRight, safeBottom);

            _modalBackdrop.Position = Vector2.Zero;
            _modalBackdrop.Size = vp;
            _draftBackdrop.Position = Vector2.Zero;
            _draftBackdrop.Size = vp;
            _splash.Position = Vector2.Zero;
            _splash.Size = vp;

            _guideCols.Vertical = isPortrait;

            float cardW = _modalPage == ModalSubPage.BioLab || _modalPage == ModalSubPage.FieldGuide || _modalPage == ModalSubPage.Leaderboard
                ? Math.Clamp(vp.X * (isPortrait ? 0.94f : 0.62f), 340f, isPortrait ? 680f : 760f)
                : Math.Clamp(vp.X * (isPortrait ? 0.92f : 0.46f), 330f, isPortrait ? 680f : 590f);
            float cardH = isPortrait
                ? (_modalPage == ModalSubPage.BioLab || _modalPage == ModalSubPage.FieldGuide || _modalPage == ModalSubPage.Leaderboard
                    ? Math.Clamp(vp.Y * 0.72f, 480f, 860f)
                    : Math.Clamp(vp.Y * 0.56f, 460f, 760f))
                : (_modalPage == ModalSubPage.BioLab
                    ? Math.Clamp(vp.Y * 0.84f, 440f, 610f)
                    : _modalPage == ModalSubPage.Main && _sim.Phase == SimPhase.Title
                        ? Math.Clamp(vp.Y * 0.72f, 420f, 540f)
                        : Math.Clamp(vp.Y * 0.76f, 400f, 560f));
            _modalCard.Position = new Vector2((vp.X - cardW) * 0.5f, (vp.Y - cardH) * 0.5f);
            _modalCard.Size = new Vector2(cardW, cardH);

            _draftCardsRow.Vertical = isPortrait;
            _draftCardsRow.CustomMinimumSize = isPortrait ? new Vector2(0, 420) : new Vector2(0, 220);
            for (int i = 0; i < 3; i++)
            {
                _draftArts[i].CustomMinimumSize = isPortrait ? new Vector2(120, 82) : new Vector2(180, 128);
                _draftDescs[i].CustomMinimumSize = isPortrait ? new Vector2(0, 28) : new Vector2(0, 42);
            }

            float draftW = isPortrait
                ? Math.Clamp(vp.X * 0.94f, 340f, 680f)
                : Math.Clamp(vp.X * 0.82f, 640f, 960f);
            float draftH = isPortrait
                ? Math.Clamp(vp.Y * 0.80f, 620f, 1140f)
                : Math.Clamp(vp.Y * 0.72f, 390f, 510f);
            _draftPanel.CustomMinimumSize = new Vector2(draftW, draftH);
            _draftPanel.Size = new Vector2(draftW, draftH);
            _draftPanel.Position = new Vector2((vp.X - draftW) * 0.5f, (vp.Y - draftH) * 0.5f);

            float toastW = Math.Clamp(vp.X * (isPortrait ? 0.62f : 0.28f), 240f, 380f);
            _toastPanel.Position = new Vector2(vp.X - safeRight - toastW - 14f, topBarTotalH + 10f);
            _toastPanel.Size = new Vector2(toastW, 56f);
        }

        private void UpdateHud()
        {
            string dailyTag = _sim.ActiveSetup.IsDailyOutbreak ? "[DAILY] " : string.Empty;
            _lblSector.Text = $"{dailyTag}{_sim.ActiveBlueprint.SectorTitle}";

            float cleared = _sim.Board.ClearedPercent;
            float caut = _sim.Board.CauterizedPercent;
            float targetPct = _sim.ActiveBlueprint.ClearTargetPercent > 0f ? _sim.ActiveBlueprint.ClearTargetPercent : _sim.Config.ClearTargetPercent;
            _lblCleared.Text = $"{cleared:0}% / {targetPct:0}%";
            _lblCleared.AddThemeColorOverride("font_color",
                cleared >= targetPct - 15f ? new Color(0.42f, 1.0f, 0.78f) : new Color(0.48f, 0.96f, 1.0f));
            _clearanceBar.SetProgress(cleared, caut, targetPct);

            _lblScore.Text = $"{_sim.Score:N0}   ENZ {_sim.Enzymes}";

            _lblLives.Text = $"{_sim.Lives}/{_sim.RunMaxLives}";

            int shieldPct = (int)MathF.Round(_sim.Player.Shield);
            if (_sim.IsPerimeterSafe)
            {
                _lblShield.Text = "SAFE";
                _lblShield.AddThemeColorOverride("font_color", new Color(0.32f, 1.0f, 0.78f));
                _icoShield.Modulate = new Color(0.55f, 1.0f, 0.85f);
            }
            else
            {
                _lblShield.Text = $"{shieldPct}%";
                bool low = shieldPct <= 25;
                _lblShield.AddThemeColorOverride("font_color",
                    low ? new Color(1.0f, 0.36f, 0.42f) : new Color(0.38f, 0.95f, 1.0f));
                _icoShield.Modulate = low ? new Color(1.0f, 0.40f, 0.45f) : new Color(0.65f, 0.95f, 1.0f);
            }

            bool clotReady = _sim.Player.ClotPulseCooldownTimer <= 0.05f;
            _lblClot.Text = _sim.Player.ClotPulseTimer > 0f
                ? "ON"
                : clotReady ? "RDY" : $"{_sim.Player.ClotPulseCooldownTimer:0}s";
            _lblClot.AddThemeColorOverride("font_color",
                clotReady || _sim.Player.ClotPulseTimer > 0f
                    ? new Color(0.32f, 1.0f, 0.78f)
                    : new Color(0.60f, 0.68f, 0.75f));
            _icoClot.Modulate = clotReady || _sim.Player.ClotPulseTimer > 0f
                ? Colors.White
                : new Color(0.55f, 0.62f, 0.68f, 0.65f);

            // Active timed bonus icon chips (zero allocation, high-contrast mobile clarity!)
            bool anyIconChip = false;
            bool showCryo = _sim.IsCryoFrozen;
            _chipCryo.Visible = showCryo;
            if (showCryo) { _lblChipCryo.Text = $"{_sim.CryoStasisTimer:0.0}s"; anyIconChip = true; }

            bool showLaser = _sim.Player.AntibodyLaserTimer > 0f;
            _chipLaser.Visible = showLaser;
            if (showLaser) { _lblChipLaser.Text = $"{_sim.Player.AntibodyLaserTimer:0.0}s"; anyIconChip = true; }

            bool showHyper = _sim.Player.HyperScalpelTimer > 0f;
            _chipHyper.Visible = showHyper;
            if (showHyper) { _lblChipHyper.Text = $"{_sim.Player.HyperScalpelTimer:0.0}s"; anyIconChip = true; }

            bool showAegis = _sim.Player.HasClotAegis;
            _chipAegis.Visible = showAegis;
            if (showAegis) { _lblChipAegis.Text = "1x"; anyIconChip = true; }

            bool showMythic = _sim.ActiveMythicCores.Count > 0;
            _chipMythic.Visible = showMythic;
            if (showMythic) { _lblChipMythic.Text = $"x{_sim.ActiveMythicCores.Count}"; anyIconChip = true; }

            _buffIconRow.Visible = anyIconChip;

            var chips = new List<string>(10);
            if (_sim.Bosses.Count > 1) chips.Add($"BOSS x{_sim.Bosses.Count}");
            string gimmickChip = _sim.ActiveBlueprint.Gimmick switch
            {
                OrganGimmick.HeartbeatPulse => _sim.IsHeartbeatSurge ? "PULSE!" : "SYSTOLE",
                OrganGimmick.ArterialCurrent => _sim.CurrentDirX >= 0f ? "FLOW >>" : "FLOW <<",
                OrganGimmick.ToxicMiasma => "MIASMA",
                OrganGimmick.SynapticNodes => "RELAYS",
                OrganGimmick.MutagenVortex => "VORTEX",
                OrganGimmick.MarrowCrystals => "CRYSTALS",
                OrganGimmick.BileTide => _sim.BileSweep.IsActive ? "BILE!" : "BILE TIDE",
                OrganGimmick.OsmoticZones => "OSMOTIC",
                _ => string.Empty
            };
            if (!string.IsNullOrEmpty(gimmickChip)) chips.Add(gimmickChip);
            if (_sim.ActiveBlueprint.Mutator != StageMutator.None) chips.Add(_sim.ActiveBlueprint.CombinedMutatorLabel());
            if (_sim.IsApexOverdriveActive) chips.Add("APEX");
            if (_sim.IsPhaseDashing) chips.Add("PHASE");
            if (_sim.HasMutation(MutationId.StaticWeb) && _sim.Player.IsCutting) chips.Add("WEB");
            if (_sim.IsFeverActive) chips.Add($"FEVER x2 {_sim.FeverTimer:0.0}s");
            if (_sim.IsWitchTimeActive) chips.Add($"WITCH {_sim.WitchTimeTimer:0.0}s");
            if (_sim.ComboChain >= 2) chips.Add($"x{_sim.ComboChain}");
            if (_sim.ActiveSplices.Count > 0) chips.Add($"SPLICE:{_sim.ActiveSplices.Count}");
            if (_sim.IsBossEnraged) chips.Add("ENRAGED");

            _lblBuffs.Visible = chips.Count > 0;
            _lblBuffs.Text = string.Join(" | ", chips);
            _lblBuffs.AddThemeColorOverride("font_color",
                _sim.IsFeverActive ? new Color(1.0f, 0.92f, 0.32f)
                : _sim.IsWitchTimeActive ? new Color(0.84f, 0.62f, 1.0f)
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
            bool isDraft = phase == SimPhase.MutationDraft && _modalPage == ModalSubPage.Main && !_splash.IsPlaying;
            bool showModal = phase != SimPhase.Playing && !isDraft && !_splash.IsPlaying;
            _draftBackdrop.Visible = isDraft;
            _modalBackdrop.Visible = showModal;
            _btnPause.Visible = phase == SimPhase.Playing && !_splash.IsPlaying;
            _touchDeck.Visible = phase == SimPhase.Playing && !_splash.IsPlaying;

            if (isDraft)
            {
                UpdateResponsiveLayout();
                SyncDraftOverlay();
                return;
            }

            if (!showModal)
            {
                UpdateResponsiveLayout();
                return;
            }

            RefreshSettingsButtonLabels();
            RefreshLabUi();
            UpdateResponsiveLayout();

            _pageMain.Visible = _modalPage == ModalSubPage.Main;
            _pageLab.Visible = _modalPage == ModalSubPage.BioLab;
            _pageSettings.Visible = _modalPage == ModalSubPage.Settings;
            _pageGuide.Visible = _modalPage == ModalSubPage.FieldGuide;
            _pageLeaderboard.Visible = _modalPage == ModalSubPage.Leaderboard;

            if (_modalPage == ModalSubPage.Leaderboard)
            {
                _modalInfoBox.Visible = false;
                _modalTitle.Text = "HALL OF VECTORS";
                _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.36f));
                _modalSubtitle.Text = _leaderboardShowDaily ? "DAILY OUTBREAK - TOP 10" : "ALL-TIME RECORDS - TOP 10";
                RefreshLeaderboardUi();
                _btnLbBack.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }

            if (_modalPage == ModalSubPage.BioLab)
            {
                _modalInfoBox.Visible = false;
                _modalTitle.Text = "NANOBOT BIO-LAB";
                _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.38f));
                _modalSubtitle.Text = "CHASSIS - UPGRADES - BIO-HAZARD PACTS";
                _btnLabBack.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }

            if (_modalPage == ModalSubPage.Settings)
            {
                _modalInfoBox.Visible = false;
                _modalTitle.Text = "SETTINGS";
                _modalTitle.AddThemeColorOverride("font_color", new Color(0.45f, 0.98f, 1.0f));
                _modalSubtitle.Text = "AUDIO - GRAPHICS - CONTROLS - TOUCH";
                _btnMusic.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }

            if (_modalPage == ModalSubPage.FieldGuide)
            {
                _modalInfoBox.Visible = false;
                _modalTitle.Text = "FIELD GUIDE";
                _modalTitle.AddThemeColorOverride("font_color", new Color(0.45f, 0.98f, 1.0f));
                _modalSubtitle.Text = "VIRUSES - 8 ORGAN BOSSES - BIO-REACTIONS";
                _btnGuideBack.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }

            bool canOpenSubmenus = phase == SimPhase.Title || phase == SimPhase.Paused || phase == SimPhase.GameOver;
            _subButtonsRow.Visible = canOpenSubmenus;
            _btnOpenLab.Visible = phase == SimPhase.Title;
            _btnOpenLeaderboard.Visible = canOpenSubmenus;
            _btnReplayIntro.Visible = phase == SimPhase.Title;
            _btnExitGame.Visible = !IsWeb && (phase == SimPhase.Title || phase == SimPhase.Paused || phase == SimPhase.GameOver);
            _btnExitGame.Text = phase == SimPhase.Title ? "EXIT GAME" : "QUIT TO DESKTOP";
            _footerActionsRow.Visible = _btnReplayIntro.Visible || _btnExitGame.Visible;
            _btnContinue.Visible = phase == SimPhase.Title && _profile.HasSavedSession;
            _btnDaily.Visible = phase == SimPhase.Title;
            bool showSubmit = phase == SimPhase.GameOver && !_runScoreSubmitted && _sim.Score > 0;
            _gameOverSubmitRow.Visible = showSubmit;
            _lblSubmitStatus.Visible = phase == SimPhase.GameOver && _runScoreSubmitted;

            switch (phase)
            {
                case SimPhase.Title:
                {
                    _modalInfoBox.Visible = false;
                    _modalTitle.Text = "IMMUNE VECTOR";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(0.42f, 0.98f, 1.0f));
                    var ch = RoguelikeCatalog.GetChassis((NanobotChassisId)_profile.Data.SelectedChassis);
                    float pactMult = RoguelikeCatalog.PactMultiplier((BioHazardPact)_profile.Data.ActivePactMask);
                    _modalSubtitle.Text = $"{ch.Name}  |  ENZ {_profile.Data.BankedEnzymes}  |  BEST {_profile.Data.HighScore:N0}  ({GameVersion})";
                    if (_profile.SavedSession != null)
                    {
                        var s = _profile.SavedSession;
                        _btnContinue.Text = s.PendingDraft
                            ? $"CONTINUE CHECKPOINT (DRAFT -> STG {s.StageNumber + 1} | HP {s.Lives}/{s.RunMaxLives} | {s.Score:N0})"
                            : $"CONTINUE CHECKPOINT (STAGE {s.StageNumber} | HP {s.Lives}/{s.RunMaxLives} | {s.Score:N0})";
                    }
                    _btnPrimary.Text = pactMult > 1.01f ? $"PLAY ({pactMult:0.00}x PACT)" : "PLAY";
                    var dailyPreview = RoguelikeCatalog.CreateDailyOutbreak(DateTime.UtcNow);
                    _btnDaily.Text = $"DAILY OUTBREAK - {dailyPreview.DailyLabel}";
                    _btnSecondary.Visible = false;
                    break;
                }

                case SimPhase.Paused:
                    _modalInfoBox.Visible = false;
                    _modalTitle.Text = "PAUSED";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.42f));
                    _modalSubtitle.Text = $"STAGE {_sim.StageNumber}  |  {_sim.Board.ClearedPercent:0}%  |  {_sim.Score:N0} PTS";
                    _btnPrimary.Text = "RESUME";
                    _btnSecondary.Text = "SAVE & EXIT TO TITLE";
                    _btnSecondary.Visible = true;
                    break;

                case SimPhase.StageClear:
                {
                    _modalInfoBox.Visible = true;
                    string rank = _sim.Board.ClearedPercent >= 90f ? "S-RANK PURIFIED!" : "SECTOR CLEAR!";
                    _modalTitle.Text = rank;
                    _modalTitle.AddThemeColorOverride("font_color", new Color(0.36f, 1.0f, 0.78f));
                    var nextBp = StageDirector.BuildBlueprint(_sim.StageNumber + 1);
                    _modalSubtitle.Text = $"STAGE {_sim.StageNumber}  |  {_sim.Board.ClearedPercent:0.0}%  |  NEXT: {nextBp.BossBannerSummary()}";
                    _modalBody.Text = $"CHECKPOINT SAVED  |  HP {_sim.Lives}/{_sim.RunMaxLives} CARRIED  |  SCORE {_sim.Score:N0}  |  ENZ {_sim.Enzymes}";
                    _btnPrimary.Text = $"MUTATION LAB -> STAGE {_sim.StageNumber + 1}";
                    _btnSecondary.Text = "SAVE & EXIT TO TITLE";
                    _btnSecondary.Visible = true;
                    break;
                }

                case SimPhase.GameOver:
                {
                    _modalInfoBox.Visible = true;
                    _modalTitle.Text = "NANOBOT LOST";
                    _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.34f, 0.44f));
                    _modalSubtitle.Text = _sim.LastKillInfo != null ? _sim.LastKillInfo.CauseSummary : $"STAGE {_sim.StageNumber}";
                    _modalBody.Text = $"SCORE {_sim.Score:N0} (BEST {_profile.Data.HighScore:N0})   |   BANK {_profile.Data.BankedEnzymes} ENZ";
                    if (showSubmit)
                    {
                        _txtPilotName.Text = _profile.Data.PilotName;
                        int qualRank = _profile.Leaderboard.QualifiesRank(_sim.Score, _sim.ActiveSetup.IsDailyOutbreak);
                        _btnSubmitScore.Text = qualRank >= 0 ? $"SAVE #{qualRank + 1}" : "SAVE LOG";
                    }
                    _btnPrimary.Text = "PLAY AGAIN";
                    _btnSecondary.Text = "TITLE / BIO-LAB";
                    _btnSecondary.Visible = true;
                    break;
                }
            }

            (_btnContinue.Visible ? _btnContinue : _btnPrimary).CallDeferred(Control.MethodName.GrabFocus);
        }

        private void SyncPauseOverlayDuringDraft()
        {
            RefreshSettingsButtonLabels();
            UpdateResponsiveLayout();
            _pageMain.Visible = _modalPage == ModalSubPage.Main;
            _pageLab.Visible = false;
            _pageSettings.Visible = _modalPage == ModalSubPage.Settings;
            _pageGuide.Visible = _modalPage == ModalSubPage.FieldGuide;
            _pageLeaderboard.Visible = false;
            _modalInfoBox.Visible = false;
            _subButtonsRow.Visible = true;
            _btnOpenLab.Visible = false;
            _btnOpenLeaderboard.Visible = false;
            _gameOverSubmitRow.Visible = false;
            _lblSubmitStatus.Visible = false;
            _btnContinue.Visible = false;
            _btnDaily.Visible = false;
            _btnReplayIntro.Visible = false;
            _btnExitGame.Visible = !IsWeb;
            _btnExitGame.Text = "QUIT TO DESKTOP";
            _footerActionsRow.Visible = _btnExitGame.Visible;
            _modalTitle.Text = "PAUSED";
            _modalTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.42f));
            _modalSubtitle.Text = $"STAGE {_sim.StageNumber} CLEAR  |  MUTATION DRAFT READY";
            _btnPrimary.Text = "RESUME DRAFT";
            _btnSecondary.Text = "SAVE & EXIT TO TITLE";
            _btnSecondary.Visible = true;
            _btnPrimary.CallDeferred(Control.MethodName.GrabFocus);
        }

        private void SyncDraftOverlay()
        {
            var opts = _sim.PendingDraftOptions;
            int totalRanks = 0;
            foreach (var kv in _sim.MutationRanks) totalRanks += kv.Value;
            int totalOC = _sim.OverclockVelocity + _sim.OverclockArsenal + _sim.OverclockAegis;
            string ocTxt = totalOC > 0 ? $", {totalOC} OC" : string.Empty;
            _draftSubtitle.Text = $"STAGE {_sim.StageNumber} CLEAR  |  PICK 1 EVOLUTION (1/2/3 | ESC)  |  {totalRanks} RANKS, {_sim.ActiveSplices.Count} SPLICE{ocTxt}";

            for (int i = 0; i < 3; i++)
            {
                bool hasOpt = i < opts.Count;
                _draftCards[i].Visible = hasOpt;
                if (!hasOpt) continue;
                var o = opts[i];
                _draftTags[i].Text = $"[{i + 1}]  {o.Tag}";
                bool isSplice = o.CompletesSplice.HasValue;
                bool isOverclock = o.OverclockKind != OverclockProtocolKind.None;
                bool isRankUp = !isOverclock && o.TargetRank > 1;
                _draftArts[i].Mutation = o.Id;
                _draftArts[i].IsApexSplice = isSplice || isOverclock;
                _draftArts[i].TargetRank = o.TargetRank;
                _draftArts[i].OverclockKind = o.OverclockKind;
                _draftArts[i].QueueRedraw();
                _draftTitles[i].Text = o.Title;
                _draftDescs[i].Text = o.Desc;
                _draftSpliceBadges[i].Visible = isSplice || isOverclock;
                _draftSpliceBadges[i].Text = isSplice ? o.SpliceHint : (isOverclock ? "ENDLESS PROTOCOL - STACKS FOREVER" : string.Empty);
                _draftPickBtns[i].Text = isSplice ? "AWAKEN SPLICE" : (isOverclock ? "OVERCLOCK" : (isRankUp ? $"UPGRADE LV.{o.TargetRank}" : "SELECT"));
                Color bgCol = isSplice || isOverclock
                    ? new Color(0.11f, 0.08f, 0.03f, 0.96f)
                    : isRankUp
                        ? new Color(0.03f, 0.095f, 0.115f, 0.96f)
                        : new Color(0.03f, 0.075f, 0.145f, 0.96f);
                Color borderCol = isSplice || isOverclock
                    ? new Color(1.0f, 0.86f, 0.32f, 0.98f)
                    : isRankUp
                        ? new Color(0.36f, 1.0f, 0.72f, 0.92f)
                        : new Color(0.32f, 0.94f, 1.0f, 0.88f);
                _draftCards[i].AddThemeStyleboxOverride("panel", CreateGlassPanel(bgCol, borderCol, radius: 14));
                _draftFoilMats[i]?.SetShaderParameter("u_accent", borderCol);
                _draftFoilMats[i]?.SetShaderParameter("u_intensity", isSplice || isOverclock ? 0.62f : (isRankUp ? 0.48f : 0.36f));
            }
            if (opts.Count > 0)
                _draftPickBtns[0].CallDeferred(Control.MethodName.GrabFocus);
        }

        private void RefreshLabUi()
        {
            if (_lblLabHeader == null) return;
            float pactMult = RoguelikeCatalog.PactMultiplier((BioHazardPact)_profile.Data.ActivePactMask);
            _lblLabHeader.Text = $"BANKED ENZYMES: {_profile.Data.BankedEnzymes}   |   TROPHIES: {_profile.UnlockedAchievementCount()}/{RoguelikeCatalog.AchievementCount}   |   PACT MULT: {pactMult:0.00}x";

            var selChassis = RoguelikeCatalog.GetChassis((NanobotChassisId)_profile.Data.SelectedChassis);
            _lblLabDetail.Text = $"EQUIPPED: {selChassis.Name} - {selChassis.Tagline}";

            for (int i = 0; i < RoguelikeCatalog.ChassisCount; i++)
            {
                var id = (NanobotChassisId)i;
                var def = RoguelikeCatalog.GetChassis(id);
                bool unlocked = _profile.IsChassisUnlocked(id);
                bool selected = _profile.Data.SelectedChassis == i;
                _btnChassis[i].Text = selected
                    ? $"[ON] {def.Name}"
                    : unlocked ? def.Name : $"{def.Name} ({def.UnlockCost})";
            }

            string[] upgNames = { "SPEED", "CLOT CD", "FEVER", "NODE LUCK" };
            int[] upgLvs = { _profile.Data.UpgradeSpeedLv, _profile.Data.UpgradeClotLv, _profile.Data.UpgradeFeverLv, _profile.Data.UpgradeNodeLuckLv };
            for (int i = 0; i < 4; i++)
            {
                int lv = upgLvs[i];
                _btnUpgrades[i].Text = lv >= 4
                    ? $"{upgNames[i]} MAX"
                    : $"{upgNames[i]} Lv.{lv} ({BioProfileStore.UpgradeCost(lv)})";
            }

            BioHazardPact[] pacts = { BioHazardPact.HyperRegrowth, BioHazardPact.DoublePhages, BioHazardPact.EnragedStart, BioHazardPact.FragileFilament };
            string[] pLabels = { "REGROWTH", "2x PHAGES", "ENRAGED", "FRAGILE" };
            for (int i = 0; i < 4; i++)
            {
                bool on = (_profile.Data.ActivePactMask & (int)pacts[i]) != 0;
                _btnPacts[i].Text = on ? $"[ON] {pLabels[i]} +25%" : $"{pLabels[i]} +25%";
            }
        }

        private void RefreshSettingsButtonLabels()
        {
            _btnMusic.Text = _audio.MusicMuted ? "Music: OFF" : "Music: ON";
            _btnSfx.Text = _audio.SfxMuted ? "SFX: OFF" : "SFX: ON";
            _btnQuality.Text = _profile.EffectiveQuality switch
            {
                GraphicsQuality.Low => "Graphics: LOW (Fastest)",
                GraphicsQuality.Medium => "Graphics: MED (Balanced)",
                GraphicsQuality.High => "Graphics: HIGH (HDR Bloom)",
                _ => "Graphics: ULTRA (Max Bloom)"
            };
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
            var topStyle = CreateGlassPanel(new Color(0.025f, 0.055f, 0.105f, 0.92f), new Color(0.20f, 0.74f, 0.90f, 0.46f), radius: 0);
            topStyle.BorderWidthLeft = 0;
            topStyle.BorderWidthRight = 0;
            topStyle.BorderWidthTop = 0;
            topStyle.BorderWidthBottom = 2;
            _topHudBar.AddThemeStyleboxOverride("panel", topStyle);
            _rootUi.AddChild(_topHudBar);

            _topHudMargin = new MarginContainer();
            _topHudMargin.AddThemeConstantOverride("margin_left", 12);
            _topHudMargin.AddThemeConstantOverride("margin_right", 12);
            _topHudMargin.AddThemeConstantOverride("margin_top", 3);
            _topHudMargin.AddThemeConstantOverride("margin_bottom", 3);
            _topHudBar.AddChild(_topHudMargin);

            var hudVBox = new VBoxContainer();
            hudVBox.AddThemeConstantOverride("separation", 3);
            _topHudMargin.AddChild(hudVBox);

            _hudTopRow = new HBoxContainer();
            _hudTopRow.AddThemeConstantOverride("separation", 12);
            hudVBox.AddChild(_hudTopRow);

            _hudSecondRow = new HBoxContainer { Visible = false, Alignment = BoxContainer.AlignmentMode.Center };
            _hudSecondRow.AddThemeConstantOverride("separation", 10);
            hudVBox.AddChild(_hudSecondRow);

            var leftCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            leftCol.AddThemeConstantOverride("separation", 2);
            var leftTop = new HBoxContainer();
            leftTop.AddThemeConstantOverride("separation", 10);
            _lblSector = CreateHudLabel("I - CARDIAC (STG 1)", 14, new Color(1.0f, 0.88f, 0.44f), bold: true);
            _lblCleared = CreateHudLabel("0% / 80%", 14, new Color(0.45f, 0.96f, 1.0f), bold: true);
            leftTop.AddChild(_lblSector);
            leftTop.AddChild(_lblCleared);
            _clearanceBar = new ClearanceBar { CustomMinimumSize = new Vector2(140, 9) };
            leftCol.AddChild(leftTop);
            leftCol.AddChild(_clearanceBar);
            _hudTopRow.AddChild(leftCol);

            _hudMidCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
            _hudMidCol.AddThemeConstantOverride("separation", 1);
            var statusRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            statusRow.AddThemeConstantOverride("separation", 12);
            BioSpriteVault.EnsureLoaded();
            float hudIcoSz = IsMobile ? 22f : 20f;
            _lblScore = CreateHudLabel("0   ENZ 0", 15, Colors.White, bold: true);
            statusRow.AddChild(_lblScore);
            var livesChip = CreateIconChip(BioSpriteVault.IconVitalHeart, "5/5", 16, new Color(1.0f, 0.44f, 0.58f), hudIcoSz, out _icoLives, out _lblLives);
            var shieldChip = CreateIconChip(BioSpriteVault.IconClotShield, "100%", 14, new Color(0.38f, 0.95f, 1.0f), hudIcoSz, out _icoShield, out _lblShield);
            var clotChip = CreateIconChip(BioSpriteVault.IconClotShield, "RDY", 14, new Color(0.32f, 1.0f, 0.78f), hudIcoSz, out _icoClot, out _lblClot);
            statusRow.AddChild(livesChip);
            statusRow.AddChild(shieldChip);
            statusRow.AddChild(clotChip);

            var buffRowWrap = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            buffRowWrap.AddThemeConstantOverride("separation", 10);
            _buffIconRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Visible = false };
            _buffIconRow.AddThemeConstantOverride("separation", 8);
            _chipCryo = CreateIconChip(BioSpriteVault.IconCryoFreeze, "5s", 12, new Color(0.45f, 0.96f, 1.0f), 17f, out _, out _lblChipCryo);
            _chipLaser = CreateIconChip(BioSpriteVault.IconLaserBeam, "8s", 12, new Color(1.0f, 0.56f, 0.28f), 17f, out _, out _lblChipLaser);
            _chipHyper = CreateIconChip(BioSpriteVault.IconHyperBolt, "6s", 12, new Color(1.0f, 0.88f, 0.32f), 17f, out _, out _lblChipHyper);
            _chipAegis = CreateIconChip(BioSpriteVault.IconClotShield, "1x", 12, new Color(0.36f, 1.0f, 0.76f), 17f, out _, out _lblChipAegis);
            _chipMythic = CreateIconChip(BioSpriteVault.IconMythicCore, "x1", 12, new Color(1.0f, 0.94f, 0.44f), 17f, out _, out _lblChipMythic);
            _buffIconRow.AddChild(_chipCryo);
            _buffIconRow.AddChild(_chipLaser);
            _buffIconRow.AddChild(_chipHyper);
            _buffIconRow.AddChild(_chipAegis);
            _buffIconRow.AddChild(_chipMythic);

            _lblBuffs = CreateHudLabel(string.Empty, 12, new Color(1.0f, 0.92f, 0.38f), bold: true);
            _lblBuffs.HorizontalAlignment = HorizontalAlignment.Center;
            buffRowWrap.AddChild(_buffIconRow);
            buffRowWrap.AddChild(_lblBuffs);
            _hudMidCol.AddChild(statusRow);
            _hudMidCol.AddChild(buffRowWrap);
            _hudTopRow.AddChild(_hudMidCol);

            _btnFullscreen = CreateGlassButton("FULL", 28);
            _btnFullscreen.CustomMinimumSize = new Vector2(60, 28);
            _btnFullscreen.AddThemeFontSizeOverride("font_size", 13);
            _btnFullscreen.Visible = !IsMobile;
            _btnFullscreen.Pressed += ToggleFullscreen;
            _hudTopRow.AddChild(_btnFullscreen);

            _btnPause = CreateGlassButton("PAUSE", 28);
            _btnPause.CustomMinimumSize = new Vector2(68, 28);
            _btnPause.AddThemeFontSizeOverride("font_size", 13);
            _btnPause.Pressed += () => _input.QueuePauseFromUi();
            _hudTopRow.AddChild(_btnPause);

            _lblPrompt = CreateHudLabel(string.Empty, 11, new Color(0.70f, 0.86f, 0.96f, 0.82f));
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
            BuildMutationDraftOverlay();
            BuildAchievementToast();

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
            _pageMain.AddThemeConstantOverride("separation", 8);
            rootVBox.AddChild(_pageMain);

            _btnContinue = CreateGlassButton("CONTINUE RUN", 44, primary: true);
            _btnContinue.Visible = false;
            _btnContinue.Pressed += ContinueSavedGame;
            _pageMain.AddChild(_btnContinue);

            _btnPrimary = CreateGlassButton("PLAY", 48, primary: true);
            _btnPrimary.Pressed += () =>
            {
                if (_sim.Phase == SimPhase.Paused)
                    _sim.SetPaused(false);
                else if (_sim.Phase == SimPhase.MutationDraft)
                    SyncModalForPhase(SimPhase.MutationDraft);
                else if (_sim.Phase == SimPhase.StageClear)
                    OpenMutationDraft();
                else
                {
                    if (_sim.Phase == SimPhase.GameOver)
                        SubmitCurrentRunScore(silentIfAuto: true);
                    StartNewGame();
                }
            };
            _pageMain.AddChild(_btnPrimary);

            _gameOverSubmitRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Visible = false };
            _gameOverSubmitRow.AddThemeConstantOverride("separation", 8);
            _txtPilotName = new LineEdit
            {
                MaxLength = 12,
                PlaceholderText = "CALLSIGN",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(140, 38)
            };
            _txtPilotName.AddThemeFontOverride("font", _fontBold);
            _txtPilotName.AddThemeFontSizeOverride("font_size", 15);
            _txtPilotName.TextSubmitted += _ => SubmitCurrentRunScore();
            _btnSubmitScore = CreateGlassButton("SAVE SCORE", 38);
            _btnSubmitScore.CustomMinimumSize = new Vector2(120, 38);
            _btnSubmitScore.Pressed += () => SubmitCurrentRunScore();
            _gameOverSubmitRow.AddChild(_txtPilotName);
            _gameOverSubmitRow.AddChild(_btnSubmitScore);
            _pageMain.AddChild(_gameOverSubmitRow);

            _lblSubmitStatus = CreateHudLabel(string.Empty, 13, new Color(0.38f, 1.0f, 0.78f), bold: true);
            _lblSubmitStatus.HorizontalAlignment = HorizontalAlignment.Center;
            _lblSubmitStatus.Visible = false;
            _pageMain.AddChild(_lblSubmitStatus);

            _btnDaily = CreateGlassButton("DAILY OUTBREAK (+30% ENZ)", 38);
            _btnDaily.Pressed += StartDailyGame;
            _pageMain.AddChild(_btnDaily);

            _btnSecondary = CreateGlassButton("RESTART", 38);
            _btnSecondary.Pressed += () =>
            {
                if (_sim.Phase == SimPhase.Paused || _sim.Phase == SimPhase.StageClear || _sim.Phase == SimPhase.MutationDraft || _sim.Phase == SimPhase.GameOver)
                {
                    ReturnToTitle();
                }
                else
                {
                    StartNewGame();
                }
            };
            _pageMain.AddChild(_btnSecondary);

            _subButtonsRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _subButtonsRow.AddThemeConstantOverride("separation", 8);
            _btnOpenLab = CreateGlassButton("BIO-LAB", 40);
            _btnOpenLab.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnOpenLab.Pressed += () => { _modalPage = ModalSubPage.BioLab; SyncModalForPhase(_sim.Phase); };
            _btnOpenLeaderboard = CreateGlassButton("SCORES", 40);
            _btnOpenLeaderboard.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnOpenLeaderboard.Pressed += () => { _modalPage = ModalSubPage.Leaderboard; SyncModalForPhase(_sim.Phase); };
            _btnOpenSettings = CreateGlassButton("SETTINGS", 40);
            _btnOpenSettings.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnOpenSettings.Pressed += () => { _modalPage = ModalSubPage.Settings; SyncModalForPhase(_sim.Phase); };
            _btnOpenGuide = CreateGlassButton("GUIDE", 40);
            _btnOpenGuide.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnOpenGuide.Pressed += () => { _modalPage = ModalSubPage.FieldGuide; SyncModalForPhase(_sim.Phase); };
            _subButtonsRow.AddChild(_btnOpenLab);
            _subButtonsRow.AddChild(_btnOpenLeaderboard);
            _subButtonsRow.AddChild(_btnOpenSettings);
            _subButtonsRow.AddChild(_btnOpenGuide);
            _pageMain.AddChild(_subButtonsRow);

            _footerActionsRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _footerActionsRow.AddThemeConstantOverride("separation", 8);
            _btnReplayIntro = CreateGlassButton("REPLAY INTRO", 34);
            _btnReplayIntro.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnReplayIntro.Pressed += () =>
            {
                _modalBackdrop.Visible = false;
                _splash.StartSplash();
            };
            _btnExitGame = CreateGlassButton("EXIT GAME", 34);
            _btnExitGame.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnExitGame.AddThemeStyleboxOverride("normal", CreateGlassPanel(new Color(0.24f, 0.05f, 0.08f, 0.94f), new Color(1.0f, 0.32f, 0.42f, 0.78f), radius: 10));
            _btnExitGame.AddThemeStyleboxOverride("hover", CreateGlassPanel(new Color(0.36f, 0.08f, 0.12f, 0.98f), new Color(1.0f, 0.48f, 0.56f, 1.0f), radius: 10));
            _btnExitGame.Pressed += QuitGameSafely;
            _footerActionsRow.AddChild(_btnReplayIntro);
            _footerActionsRow.AddChild(_btnExitGame);
            _pageMain.AddChild(_footerActionsRow);

            // Page 2: Nanobot Bio-Lab Hangar
            _pageLab = new VBoxContainer { Visible = false };
            _pageLab.AddThemeConstantOverride("separation", 8);
            rootVBox.AddChild(_pageLab);

            _lblLabHeader = CreateHudLabel("BANKED ENZYMES: 0", 14, new Color(1.0f, 0.90f, 0.40f), bold: true);
            _lblLabHeader.HorizontalAlignment = HorizontalAlignment.Center;
            _pageLab.AddChild(_lblLabHeader);

            _lblLabDetail = CreateHudLabel("EQUIPPED: VECTOR-01", 13, new Color(0.60f, 0.94f, 1.0f), bold: true);
            _lblLabDetail.HorizontalAlignment = HorizontalAlignment.Center;
            _pageLab.AddChild(_lblLabDetail);

            _pageLab.AddChild(CreateHudLabel("NANOBOT CHASSIS (CLICK TO UNLOCK / EQUIP)", 12, new Color(0.45f, 0.98f, 1.0f), bold: true));
            var chassisRow = new HBoxContainer();
            chassisRow.AddThemeConstantOverride("separation", 6);
            for (int i = 0; i < RoguelikeCatalog.ChassisCount; i++)
            {
                int captured = i;
                var b = CreateGlassButton(string.Empty, 36);
                b.CustomMinimumSize = new Vector2(80, 36);
                b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                b.Pressed += () =>
                {
                    if (_profile.TryUnlockOrSelectChassis((NanobotChassisId)captured))
                        _audio.Play("mutation_pick", -5f);
                    else
                        _audio.Play("shield_deflect", -8f, 0.75f);
                    RefreshLabUi();
                };
                _btnChassis[i] = b;
                chassisRow.AddChild(b);
            }
            _pageLab.AddChild(chassisRow);

            _pageLab.AddChild(CreateHudLabel("PERMANENT LAB UPGRADES", 12, new Color(1.0f, 0.88f, 0.42f), bold: true));
            var upgRow = new HBoxContainer();
            upgRow.AddThemeConstantOverride("separation", 6);
            for (int i = 0; i < 4; i++)
            {
                int captured = i;
                var b = CreateGlassButton(string.Empty, 36);
                b.CustomMinimumSize = new Vector2(80, 36);
                b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                b.Pressed += () =>
                {
                    if (_profile.TryBuyUpgrade(captured))
                        _audio.Play("bionode_pickup", -5f);
                    else
                        _audio.Play("shield_deflect", -8f, 0.75f);
                    RefreshLabUi();
                };
                _btnUpgrades[i] = b;
                upgRow.AddChild(b);
            }
            _pageLab.AddChild(upgRow);

            _pageLab.AddChild(CreateHudLabel("BIO-HAZARD PACTS (HEAT MODIFIERS FOR BONUS REWARDS)", 12, new Color(1.0f, 0.42f, 0.54f), bold: true));
            var pactRow = new HBoxContainer();
            pactRow.AddThemeConstantOverride("separation", 6);
            BioHazardPact[] pactFlags = { BioHazardPact.HyperRegrowth, BioHazardPact.DoublePhages, BioHazardPact.EnragedStart, BioHazardPact.FragileFilament };
            for (int i = 0; i < 4; i++)
            {
                BioHazardPact pFlag = pactFlags[i];
                var b = CreateGlassButton(string.Empty, 36);
                b.CustomMinimumSize = new Vector2(80, 36);
                b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                b.Pressed += () =>
                {
                    _profile.TogglePact(pFlag);
                    _audio.Play("turn_snap", -9f);
                    RefreshLabUi();
                };
                _btnPacts[i] = b;
                pactRow.AddChild(b);
            }
            _pageLab.AddChild(pactRow);

            _btnLabBack = CreateGlassButton("BACK", 42, primary: true);
            _btnLabBack.Pressed += () => { _modalPage = ModalSubPage.Main; SyncModalForPhase(_sim.Phase); };
            _pageLab.AddChild(_btnLabBack);

            // Page 3: Settings
            _pageSettings = new VBoxContainer { Visible = false };
            _pageSettings.AddThemeConstantOverride("separation", 7);
            rootVBox.AddChild(_pageSettings);

            var audioRow = new HBoxContainer();
            audioRow.AddThemeConstantOverride("separation", 8);
            _btnMusic = CreateGlassButton(string.Empty, 38);
            _btnMusic.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnMusic.Pressed += ToggleMusic;
            _btnSfx = CreateGlassButton(string.Empty, 38);
            _btnSfx.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnSfx.Pressed += ToggleSfx;
            audioRow.AddChild(_btnMusic);
            audioRow.AddChild(_btnSfx);

            _btnQuality = CreateGlassButton(string.Empty, 38);
            _btnQuality.Pressed += CycleQuality;
            _btnDiveMode = CreateGlassButton(string.Empty, 38);
            _btnDiveMode.Pressed += ToggleDiveMode;
            _btnTouchMode = CreateGlassButton(string.Empty, 38);
            _btnTouchMode.Pressed += CycleTouchDeckVisibility;
            _btnFullscreenSetting = CreateGlassButton(string.Empty, 38);
            _btnFullscreenSetting.Pressed += ToggleFullscreen;
            _btnHaptics = CreateGlassButton(string.Empty, 38);
            _btnHaptics.Pressed += ToggleHaptics;
            _btnSettingsBack = CreateGlassButton("BACK", 42, primary: true);
            _btnSettingsBack.Pressed += () => { _modalPage = ModalSubPage.Main; SyncModalForPhase(_sim.Phase); };

            _pageSettings.AddChild(audioRow);
            _pageSettings.AddChild(_btnQuality);
            _pageSettings.AddChild(_btnDiveMode);
            _pageSettings.AddChild(_btnTouchMode);
            _pageSettings.AddChild(_btnFullscreenSetting);
            _pageSettings.AddChild(_btnHaptics);
            _pageSettings.AddChild(_btnSettingsBack);

            // Page 4: Compact Field Guide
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
            _guideCols = new BoxContainer { Vertical = false };
            _guideCols.AddThemeConstantOverride("separation", 14);

            var colViruses = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            colViruses.AddThemeConstantOverride("separation", 3);
            colViruses.AddChild(CreateHudLabel("12 VIRUS SPECIES", 13, new Color(0.45f, 0.98f, 1.0f), bold: true));
            AddCompactRow(colViruses, "* Flagella Mite - Fast swimmer", new Color(1.0f, 0.44f, 0.82f));
            AddCompactRow(colViruses, "* T4 Phage - Trail lunger", new Color(1.0f, 0.58f, 0.28f));
            AddCompactRow(colViruses, "* Corona - Spore spitter", new Color(0.58f, 1.0f, 0.36f));
            AddCompactRow(colViruses, "* Mitosis - Splits in 2", new Color(0.82f, 0.54f, 1.0f));
            AddCompactRow(colViruses, "* Necro Worm - Gnaws walls", new Color(1.0f, 0.36f, 0.46f));
            AddCompactRow(colViruses, "* Carapace - 2HP Shock-ring", new Color(0.36f, 0.94f, 1.0f));
            AddCompactRow(colViruses, "* Phase Lancer - Warp dart", new Color(0.86f, 0.48f, 1.0f));
            AddCompactRow(colViruses, "* Brood Carrier - 3HP Spawner", new Color(1.0f, 0.62f, 0.34f));
            AddCompactRow(colViruses, "* Siphon Leech - Drains SHD", new Color(0.96f, 0.36f, 0.82f));
            AddCompactRow(colViruses, "* Gravity Maw - Pulls & bursts", new Color(0.36f, 0.86f, 1.0f));
            AddCompactRow(colViruses, "* Scarab Slicer - Fast chase", new Color(1.0f, 0.44f, 0.22f));
            AddCompactRow(colViruses, "* Mirror Prism - Links wires", new Color(0.88f, 0.52f, 1.0f));

            var colBosses = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            colBosses.AddThemeConstantOverride("separation", 3);
            colBosses.AddChild(CreateHudLabel("8 ORGAN BOSSES", 13, new Color(1.0f, 0.52f, 0.64f), bold: true));
            AddCompactRow(colBosses, "I. Cardiac Apex - Coiling lunger", new Color(1.0f, 0.45f, 0.62f));
            AddCompactRow(colBosses, "II. Vascular Leech - Fast regrowth", new Color(1.0f, 0.36f, 0.46f));
            AddCompactRow(colBosses, "III. Alveolar Spore - 8-way rings", new Color(0.42f, 1.0f, 0.64f));
            AddCompactRow(colBosses, "IV. Myelin Weaver - Laser wires", new Color(0.42f, 0.84f, 1.0f));
            AddCompactRow(colBosses, "V. Cytokine Twins - Slice to sever!", new Color(0.96f, 0.52f, 1.0f));
            AddCompactRow(colBosses, "VI. Prion Crystal - Phase-blinks", new Color(1.0f, 0.82f, 0.36f));
            AddCompactRow(colBosses, "VII. Hepatic Hydra - Acid fan", new Color(0.62f, 1.0f, 0.28f));
            AddCompactRow(colBosses, "VIII. Renal Colossus - Prism cross", new Color(0.38f, 0.90f, 1.0f));

            var colNodes = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            colNodes.AddThemeConstantOverride("separation", 4);
            colNodes.AddChild(CreateHudLabel("BONUS ICONS & CORES", 13, new Color(1.0f, 0.88f, 0.42f), bold: true));
            BioSpriteVault.EnsureLoaded();
            AddIconGuideRow(colNodes, BioSpriteVault.IconVitalHeart, "Renew +1 Life / Max HP Bonus", new Color(1.0f, 0.44f, 0.64f));
            AddIconGuideRow(colNodes, BioSpriteVault.IconCryoFreeze, "Freeze all threats & chase", new Color(0.38f, 0.94f, 1.0f));
            AddIconGuideRow(colNodes, BioSpriteVault.IconHyperBolt, "Turbo speed + Auto-Cauterize", new Color(1.0f, 0.88f, 0.32f));
            AddIconGuideRow(colNodes, BioSpriteVault.IconClotShield, "1-hit trail & chase shield", new Color(0.36f, 1.0f, 0.74f));
            AddIconGuideRow(colNodes, BioSpriteVault.IconLaserBeam, "Wall auto-laser bolts", new Color(1.0f, 0.54f, 0.30f));
            AddIconGuideRow(colNodes, BioSpriteVault.IconLysosomeBomb, "Purge viruses into Enzymes", new Color(0.88f, 0.52f, 1.0f));
            AddIconGuideRow(colNodes, BioSpriteVault.IconBioTurret, "Deploy allied auto-turret", new Color(0.42f, 0.90f, 1.0f));
            AddIconGuideRow(colNodes, BioSpriteVault.IconMythicCore, "Rare passive Mythic relic", new Color(1.0f, 0.94f, 0.48f));

            _guideCols.AddChild(colViruses);
            _guideCols.AddChild(colBosses);
            _guideCols.AddChild(colNodes);
            gMargin.AddChild(_guideCols);
            guideBox.AddChild(gMargin);
            _pageGuide.AddChild(guideBox);

            _btnGuideBack = CreateGlassButton("BACK", 42, primary: true);
            _btnGuideBack.Pressed += () => { _modalPage = ModalSubPage.Main; SyncModalForPhase(_sim.Phase); };
            _pageGuide.AddChild(_btnGuideBack);

            // Page 5: Hall of Vectors Leaderboard
            _pageLeaderboard = new VBoxContainer { Visible = false };
            _pageLeaderboard.AddThemeConstantOverride("separation", 8);
            rootVBox.AddChild(_pageLeaderboard);

            var lbTabs = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            lbTabs.AddThemeConstantOverride("separation", 8);
            _btnLbAllTime = CreateGlassButton("ALL-TIME TOP 10", 36, primary: true);
            _btnLbAllTime.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnLbAllTime.Pressed += () => { _leaderboardShowDaily = false; RefreshLeaderboardUi(); };
            _btnLbDaily = CreateGlassButton("DAILY OUTBREAK", 36);
            _btnLbDaily.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _btnLbDaily.Pressed += () => { _leaderboardShowDaily = true; RefreshLeaderboardUi(); };
            lbTabs.AddChild(_btnLbAllTime);
            lbTabs.AddChild(_btnLbDaily);
            _pageLeaderboard.AddChild(lbTabs);

            var lbBox = new PanelContainer();
            lbBox.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.018f, 0.042f, 0.088f, 0.92f), new Color(0.24f, 0.72f, 0.90f, 0.50f), radius: 10));
            var lbMargin = new MarginContainer();
            lbMargin.AddThemeConstantOverride("margin_left", 14);
            lbMargin.AddThemeConstantOverride("margin_right", 14);
            lbMargin.AddThemeConstantOverride("margin_top", 10);
            lbMargin.AddThemeConstantOverride("margin_bottom", 10);
            _lbRowsContainer = new VBoxContainer();
            _lbRowsContainer.AddThemeConstantOverride("separation", 4);
            lbMargin.AddChild(_lbRowsContainer);
            lbBox.AddChild(lbMargin);
            _pageLeaderboard.AddChild(lbBox);

            _btnLbBack = CreateGlassButton("BACK", 42, primary: true);
            _btnLbBack.Pressed += () => { _modalPage = ModalSubPage.Main; SyncModalForPhase(_sim.Phase); };
            _pageLeaderboard.AddChild(_btnLbBack);

            _modalFooter = CreateHudLabel(">=15% CUTS SEAL PERMANENTLY  |  AUTO-SAVED BETWEEN LEVELS", 12, new Color(0.60f, 0.78f, 0.90f, 0.85f));
            _modalFooter.HorizontalAlignment = HorizontalAlignment.Center;
            rootVBox.AddChild(_modalFooter);
        }

        private void RefreshLeaderboardUi()
        {
            if (_lbRowsContainer == null) return;
            _modalSubtitle.Text = _leaderboardShowDaily ? "DAILY OUTBREAK - TOP 10" : "ALL-TIME RECORDS - TOP 10";
            foreach (Node child in _lbRowsContainer.GetChildren())
                child.QueueFree();

            var hdr = new HBoxContainer();
            hdr.AddChild(CreateLbCell("#", 38, new Color(0.62f, 0.82f, 0.95f), HorizontalAlignment.Left));
            hdr.AddChild(CreateLbCell("PILOT", 136, new Color(0.62f, 0.82f, 0.95f), HorizontalAlignment.Left));
            hdr.AddChild(CreateLbCell("SCORE", 108, new Color(0.62f, 0.82f, 0.95f), HorizontalAlignment.Right));
            hdr.AddChild(CreateLbCell("STAGE", 76, new Color(0.62f, 0.82f, 0.95f), HorizontalAlignment.Center));
            hdr.AddChild(CreateLbCell("CHASSIS", 128, new Color(0.62f, 0.82f, 0.95f), HorizontalAlignment.Left));
            hdr.AddChild(CreateLbCell("MUT", 48, new Color(0.62f, 0.82f, 0.95f), HorizontalAlignment.Right));
            _lbRowsContainer.AddChild(hdr);

            var list = _leaderboardShowDaily ? _profile.Leaderboard.Daily : _profile.Leaderboard.AllTime;
            if (list.Count == 0)
            {
                var empty = CreateHudLabel("NO DAILY OUTBREAK RUNS RECORDED YET", 14, new Color(0.66f, 0.78f, 0.88f));
                empty.HorizontalAlignment = HorizontalAlignment.Center;
                _lbRowsContainer.AddChild(empty);
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                bool isNew = i == _lastSubmittedRank && (!_leaderboardShowDaily || e.IsDaily);
                Color rowCol = isNew
                    ? new Color(0.36f, 1.0f, 0.78f)
                    : i == 0 ? new Color(1.0f, 0.88f, 0.34f)
                    : i == 1 ? new Color(0.84f, 0.90f, 0.98f)
                    : i == 2 ? new Color(1.0f, 0.66f, 0.38f)
                    : new Color(0.76f, 0.92f, 1.0f);

                var row = new HBoxContainer();
                row.AddChild(CreateLbCell($"#{i + 1}", 38, rowCol, HorizontalAlignment.Left));
                row.AddChild(CreateLbCell(e.Name, 136, rowCol, HorizontalAlignment.Left));
                row.AddChild(CreateLbCell($"{e.Score:N0}", 108, rowCol, HorizontalAlignment.Right));
                row.AddChild(CreateLbCell($"STG {e.Stage}", 76, rowCol, HorizontalAlignment.Center));
                row.AddChild(CreateLbCell(e.Chassis, 128, rowCol, HorizontalAlignment.Left));
                row.AddChild(CreateLbCell($"{e.Mutations}", 48, rowCol, HorizontalAlignment.Right));
                _lbRowsContainer.AddChild(row);
            }
        }

        private Label CreateLbCell(string text, float minWidth, Color color, HorizontalAlignment align)
        {
            var l = CreateHudLabel(text, 13, color, bold: true);
            l.CustomMinimumSize = new Vector2(minWidth, 20f);
            l.HorizontalAlignment = align;
            l.ClipText = true;
            l.SizeFlagsHorizontal = minWidth >= 100f ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill;
            return l;
        }

        private void BuildMutationDraftOverlay()
        {
            _draftBackdrop = new ColorRect { Color = new Color(0.01f, 0.02f, 0.05f, 0.78f), Visible = false };
            _rootUi.AddChild(_draftBackdrop);

            _draftPanel = new PanelContainer { ClipContents = true };
            _draftPanel.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.025f, 0.055f, 0.115f, 0.96f), new Color(0.38f, 0.94f, 1.0f, 0.88f), radius: 16));
            _draftBackdrop.AddChild(_draftPanel);

            var margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 22);
            margin.AddThemeConstantOverride("margin_right", 22);
            margin.AddThemeConstantOverride("margin_top", 18);
            margin.AddThemeConstantOverride("margin_bottom", 18);
            _draftPanel.AddChild(margin);

            var vbox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            vbox.AddThemeConstantOverride("separation", 12);
            margin.AddChild(vbox);

            var title = CreateHudLabel("MUTATION LAB - CHOOSE 1 EVOLUTION", 28, new Color(0.45f, 0.98f, 1.0f), bold: true);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            vbox.AddChild(title);

            _draftSubtitle = CreateHudLabel(string.Empty, 13, new Color(1.0f, 0.88f, 0.42f), bold: true);
            _draftSubtitle.HorizontalAlignment = HorizontalAlignment.Center;
            vbox.AddChild(_draftSubtitle);

            _draftCardsRow = new BoxContainer { Vertical = false, SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 220) };
            _draftCardsRow.AddThemeConstantOverride("separation", 14);
            vbox.AddChild(_draftCardsRow);

            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                var card = new PanelContainer
                {
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                    SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                    ClipContents = true
                };
                card.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.03f, 0.075f, 0.145f, 0.96f), new Color(0.32f, 0.94f, 1.0f, 0.88f), radius: 14));

                // Holographic Prism-Foil Shader Overlay (ported from Wyrm-Morph!)
                var foil = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore };
                if (_prismFoilShader != null)
                {
                    var mat = new ShaderMaterial { Shader = _prismFoilShader };
                    mat.SetShaderParameter("u_intensity", 0.36f);
                    foil.Material = mat;
                    _draftFoilMats[i] = mat;
                }
                else
                {
                    foil.Color = new Color(0f, 0f, 0f, 0f);
                }
                card.AddChild(foil);
                _draftFoils[i] = foil;

                var cMargin = new MarginContainer();
                cMargin.AddThemeConstantOverride("margin_left", 14);
                cMargin.AddThemeConstantOverride("margin_right", 14);
                cMargin.AddThemeConstantOverride("margin_top", 12);
                cMargin.AddThemeConstantOverride("margin_bottom", 12);
                card.AddChild(cMargin);

                var cv = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
                cv.AddThemeConstantOverride("separation", 6);
                cMargin.AddChild(cv);

                var tag = CreateHudLabel("[1] TAG", 12, new Color(0.50f, 0.96f, 1.0f), bold: true);
                tag.HorizontalAlignment = HorizontalAlignment.Center;

                var emblemArt = new MutationEmblemArt
                {
                    CustomMinimumSize = new Vector2(180, 128),
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
                };

                var cTitle = CreateHudLabel("MUTATION", 19, Colors.White, bold: true);
                cTitle.HorizontalAlignment = HorizontalAlignment.Center;
                cTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                var desc = CreateHudLabel("Effect", 13, new Color(0.86f, 0.94f, 1.0f));
                desc.HorizontalAlignment = HorizontalAlignment.Center;
                desc.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                desc.CustomMinimumSize = new Vector2(0, 42);

                var splice = CreateHudLabel(string.Empty, 12, new Color(1.0f, 0.90f, 0.34f), bold: true);
                splice.HorizontalAlignment = HorizontalAlignment.Center;
                splice.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                splice.Visible = false;

                var pickBtn = CreateGlassButton("SELECT", 38, primary: true);
                pickBtn.Pressed += () => ChooseDraftMutation(captured);

                cv.AddChild(tag);
                cv.AddChild(emblemArt);
                cv.AddChild(cTitle);
                cv.AddChild(desc);
                cv.AddChild(splice);
                cv.AddChild(pickBtn);

                _draftCards[i] = card;
                _draftTags[i] = tag;
                _draftArts[i] = emblemArt;
                _draftTitles[i] = cTitle;
                _draftDescs[i] = desc;
                _draftSpliceBadges[i] = splice;
                _draftPickBtns[i] = pickBtn;
                _draftCardsRow.AddChild(card);
            }
        }

        private void BuildAchievementToast()
        {
            _toastPanel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _toastPanel.AddThemeStyleboxOverride("panel", CreateGlassPanel(new Color(0.11f, 0.085f, 0.025f, 0.96f), new Color(1.0f, 0.88f, 0.34f, 0.96f), radius: 10));
            _rootUi.AddChild(_toastPanel);

            var tm = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            tm.AddThemeConstantOverride("margin_left", 12);
            tm.AddThemeConstantOverride("margin_right", 12);
            tm.AddThemeConstantOverride("margin_top", 6);
            tm.AddThemeConstantOverride("margin_bottom", 6);
            _toastPanel.AddChild(tm);

            var tv = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            tv.AddThemeConstantOverride("separation", 1);
            _toastTitle = CreateHudLabel("TROPHY UNLOCKED", 14, new Color(1.0f, 0.94f, 0.42f), bold: true);
            _toastSub = CreateHudLabel("1/8 UNLOCKED", 11, new Color(0.84f, 0.92f, 1.0f));
            tv.AddChild(_toastTitle);
            tv.AddChild(_toastSub);
            tm.AddChild(tv);
        }

        private void AddCompactRow(VBoxContainer parent, string text, Color color)
        {
            var lbl = CreateHudLabel(text, 13, color, bold: true);
            lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            parent.AddChild(lbl);
        }

        private HBoxContainer CreateIconChip(Texture2D? tex, string text, int fontSize, Color color, float iconSize, out TextureRect ico, out Label lbl)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            row.AddThemeConstantOverride("separation", 3);
            ico = new TextureRect
            {
                Texture = tex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(iconSize, iconSize),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            lbl = CreateHudLabel(text, fontSize, color, bold: true);
            row.AddChild(ico);
            row.AddChild(lbl);
            return row;
        }

        private void AddIconGuideRow(VBoxContainer parent, Texture2D? tex, string text, Color color)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
            row.AddThemeConstantOverride("separation", 7);
            var ico = new TextureRect
            {
                Texture = tex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(22, 22)
            };
            var lbl = CreateHudLabel(text, 13, color, bold: true);
            lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            lbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(ico);
            row.AddChild(lbl);
            parent.AddChild(row);
        }

#if DEBUG
        private void SeedShowcaseBioNodes()
        {
            float w = _sim.Board.Width;
            float h = _sim.Board.Height;
            _sim.BioNodes.Clear();
            var list = new (BioNodeType Type, float Nx, float Ny)[]
            {
                (BioNodeType.VitalCell, 0.24f, 0.30f),
                (BioNodeType.CryoStasis, 0.38f, 0.72f),
                (BioNodeType.HyperScalpel, 0.56f, 0.26f),
                (BioNodeType.ClotAegis, 0.76f, 0.68f),
                (BioNodeType.AntibodyLaser, 0.68f, 0.28f),
                (BioNodeType.LysosomeBomb, 0.22f, 0.66f),
                (BioNodeType.BioTurret, 0.84f, 0.34f)
            };
            foreach (var item in list)
            {
                int gx = Math.Clamp((int)(w * item.Nx), 4, _sim.Board.Width - 5);
                int gy = Math.Clamp((int)(h * item.Ny), 4, _sim.Board.Height - 5);
                _sim.BioNodes.Add(new BioNodeEntity
                {
                    Type = item.Type,
                    Cell = new GridPoint(gx, gy),
                    Position = new Vec2(gx + 0.5f, gy + 0.5f)
                });
            }
        }

        private void TickTrailerChoreography(float dt)
        {
            // Keep trailer deterministic, silky-smooth, zero hitstop stalls during cuts
            float step = Math.Clamp(dt, 1f / 120f, 1f / 30f);
            _trailerTime += step;
            float t = _trailerTime;
            InputSnapshot snap = default;

            if (t < 4.5f)
            {
                // Act 1: Stage 1 Cardiac Chamber showcasing ALL 7 Nano Banana bonus icons + Cauterize cut!
                if (_trailerStageIdx != 0)
                {
                    _trailerStageIdx = 0;
                    _sim.Boss.Position = new Vec2(_sim.Board.Width * 0.72f, _sim.Board.Height * 0.44f);
                    _sim.Boss.Velocity = new Vec2(-8f, 6f);
                    _sim.Player.GrantClotAegis();
                    SeedShowcaseBioNodes();
                }
                if (t < 1.1f) snap = new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = false };
                else if (t < 2.25f) snap = new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true };
                else if (t < 3.45f) snap = new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = true };
                else snap = new InputSnapshot { MoveDir = CardinalDir.Down, OverdriveHeld = true };
            }
            else if (t < 8.5f)
            {
                // Act 2: Dramatic Red Trail-Chase escape + Fever sparks!
                if (_trailerStageIdx != 1)
                {
                    _trailerStageIdx = 1;
                    _sim.SetupStage(2, resetRun: false);
                    _renderer.ApplySectorPalette(2);
                    _sim.Phages.Clear();
                    _sim.Player.GrantHyperScalpel(5.0f);
                    SeedShowcaseBioNodes();
                }
                if (t < 5.3f) snap = new InputSnapshot { MoveDir = CardinalDir.Right };
                else if (t < 6.4f) snap = new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true };
                else if (t < 7.1f)
                {
                    snap = new InputSnapshot { MoveDir = CardinalDir.Right, OverdriveHeld = true };
                    if (!_sim.TrailChase.Active && _sim.Player.TrailCells.Count >= 8)
                    {
                        var originCell = _sim.Player.TrailCells[2];
                        var originPos = new Vec2(originCell.X + 0.5f, originCell.Y + 0.5f);
                        _sim.TrailChase.Active = true;
                        _sim.TrailChase.StartIndex = 2;
                        _sim.TrailChase.HeadIndexFloat = 2f;
                        _sim.TrailChase.Position = originPos;
                        _sim.TrailChase.OriginPos = originPos;
                        _sim.TrailChase.SpeedCellsPerSec = 26f;
                        _sim.TrailChase.KillerName = "T4 PHAGE";
                        _sim.TrailChase.CauseSummary = "RED CHASE CAUGHT YOUR TRAIL";
                        _sim.TrailChase.CounterTip = "Hold BOOST to reach safety!";
                        _sim.FrameEvents.Add(new SimEvent { Kind = "trail_chase_start", Position = originPos, Label = "RUN!" });
                    }
                }
                else snap = new InputSnapshot { MoveDir = CardinalDir.Down, OverdriveHeld = true };
            }
            else if (t < 12.2f)
            {
                // Act 3: Stage 7 Hepatic Bio-Filter (Hepatic Hydra, Siphon Leech, Gravity Maw, Bile Vents, active Laser!)
                if (_trailerStageIdx != 2)
                {
                    _trailerStageIdx = 2;
                    _sim.SetupStage(7, resetRun: false);
                    _renderer.ApplySectorPalette(7);
                    _sim.Player.GrantAntibodyLaser(9.0f);
                    _sim.GrantCryoStasis(0f);
                    SeedShowcaseBioNodes();
                }
                if (t < 9.6f) snap = new InputSnapshot { MoveDir = CardinalDir.Right };
                else if (t < 10.9f) snap = new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true };
                else snap = new InputSnapshot { MoveDir = CardinalDir.Right, OverdriveHeld = true };
            }
            else if (t < 16.0f)
            {
                // Act 4: Stage 6 Marrow Citadel (3-Boss arena + Mythic Core icon + Marrow Crystals!)
                if (_trailerStageIdx != 3)
                {
                    _trailerStageIdx = 3;
                    _sim.SetupStage(6, resetRun: false);
                    _renderer.ApplySectorPalette(6);
                    _sim.Player.GrantHyperScalpel(6.0f);
                    _sim.Player.GrantClotAegis();
                    SeedShowcaseBioNodes();
                }
                if (t < 13.3f) snap = new InputSnapshot { MoveDir = CardinalDir.Left };
                else if (t < 14.5f) snap = new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true };
                else snap = new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = true };
            }
            else if (t < 19.5f)
            {
                // Act 5: Stage 8 Renal Core (Renal Colossus prism cross + Osmotic Zones!)
                if (_trailerStageIdx != 4)
                {
                    _trailerStageIdx = 4;
                    _sim.SetupStage(8, resetRun: false);
                    _renderer.ApplySectorPalette(8);
                    _sim.Player.GrantAntibodyLaser(7.0f);
                    _sim.GrantCryoStasis(3.5f);
                    SeedShowcaseBioNodes();
                }
                if (t < 17.1f) snap = new InputSnapshot { MoveDir = CardinalDir.Right };
                else if (t < 18.2f) snap = new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true };
                else snap = new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = true };
            }
            else if (t < 22.0f)
            {
                // Act 6: Holographic Mutation Lab Draft
                if (_trailerStageIdx != 5)
                {
                    _trailerStageIdx = 5;
                    _sim.GrantMutationDirectly(MutationId.CryoWake);
                    _sim.BeginMutationDraft();
                    SyncModalForPhase(_sim.Phase);
                }
                _renderer.TickVisuals(step * 0.6f);
                return;
            }
            else if (t < 24.4f)
            {
                // Act 7: Clean v0.12.0 Title Screen finale
                if (_trailerStageIdx != 6)
                {
                    _trailerStageIdx = 6;
                    _sim.SetupStage(1, resetRun: true);
                    _renderer.ApplySectorPalette(1);
                    _modalPage = ModalSubPage.Main;
                    SyncModalForPhase(SimPhase.Title);
                }
                _renderer.TickVisuals(step * 0.5f);
                return;
            }
            else
            {
                GetTree().Quit();
                return;
            }

            if (_sim.Phase == SimPhase.Playing)
            {
                _sim.Update(step, snap);
                // Keep trailer alive if a random hazard grazes the player
                if (_sim.Lives < 3) _sim.SetLivesForPreview(4);
                DispatchFrameEvents();
            }
            _renderer.TickVisuals(step);
            UpdateHud();
        }
#endif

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

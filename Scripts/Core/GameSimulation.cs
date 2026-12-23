using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public sealed class GameSimulation
    {
        public GameConfig Config { get; }
        public BoardGrid Board { get; private set; }
        public PlayerController Player { get; }
        public List<BossEntity> Bosses { get; } = new List<BossEntity>(4);
        public BossEntity Boss => Bosses[0];
        public BossEntity? TwinBoss => Bosses.Count > 1 ? Bosses[1] : null;
        public List<VirusEntity> Viruses { get; } = new List<VirusEntity>();
        public List<VirusProjectile> Projectiles { get; } = new List<VirusProjectile>();
        public List<PlayerBolt> PlayerBolts { get; } = new List<PlayerBolt>();
        public List<BioTurretEntity> Turrets { get; } = new List<BioTurretEntity>();
        public List<PhageCrawler> Phages { get; } = new List<PhageCrawler>();
        public List<BioNodeEntity> BioNodes { get; } = new List<BioNodeEntity>();
        public List<EnzymeGem> EnzymeGems { get; } = new List<EnzymeGem>();
        public List<StageHazardEntity> Hazards { get; } = new List<StageHazardEntity>();
        public List<BossTripwire> Tripwires { get; } = new List<BossTripwire>();
        public List<ArcBoltVisual> ArcBolts { get; } = new List<ArcBoltVisual>();
        public bool TwinTetherBroken { get; private set; }
        public MythicCoreEntity? ActiveMythicCore { get; private set; }
        public ViralFuse Fuse { get; } = new ViralFuse();
        public TrailChaseState TrailChase { get; } = new TrailChaseState();
        public RegrowthController Regrowth { get; } = new RegrowthController();
        public List<SimEvent> FrameEvents { get; } = new List<SimEvent>(32);

        public StageBlueprint ActiveBlueprint { get; private set; } = StageDirector.BuildBlueprint(1);
        public float StageBannerTimer { get; private set; }
        public float HeartbeatTimer { get; private set; } = 3.6f;
        public float HeartbeatActiveTimer { get; private set; }
        public bool IsHeartbeatSurge => HeartbeatActiveTimer > 0f;
        public int CurrentDirX { get; private set; } = 1;
        public float CurrentSwapTimer { get; private set; } = 9.0f;
        public Vec2 VortexCenter { get; private set; }

        public RunSetup ActiveSetup { get; private set; } = new RunSetup();
        public HashSet<MutationId> ActiveMutations { get; } = new HashSet<MutationId>();
        public Dictionary<MutationId, int> MutationRanks { get; } = new Dictionary<MutationId, int>();
        public HashSet<ApexSpliceId> ActiveSplices { get; } = new HashSet<ApexSpliceId>();
        public HashSet<MythicCoreId> ActiveMythicCores { get; } = new HashSet<MythicCoreId>();
        public List<DraftOption> PendingDraftOptions { get; } = new List<DraftOption>(3);
        public int OverclockVelocity { get; private set; }
        public int OverclockArsenal { get; private set; }
        public int OverclockAegis { get; private set; }
        public bool IsApexOverdriveActive { get; private set; }

        public const int MaxLives = 5;
        public const float PlayerBodyRadius = 1.20f;
        public const float TrailHalfWidth = 0.55f;
        public const float WallPhageCollisionRadius = 2.25f;
        public int RunMaxLives { get; private set; } = MaxLives;

        public static float GetBossCollisionRadius(BossEntity boss) => boss.Kind switch
        {
            OrganBossKind.CardiacApex => boss.Radius * 1.44f,
            OrganBossKind.MyelinWeaver => boss.Radius * 1.46f,
            OrganBossKind.HepaticHydra => boss.Radius * 1.38f,
            OrganBossKind.PrionCrystal => boss.Radius * 1.34f,
            OrganBossKind.AlveolarSpore => boss.Radius * 1.26f,
            _ => boss.Radius * 1.20f
        };

        public static float GetVirusCollisionRadius(VirusEntity v) => v.Kind switch
        {
            VirusKind.PhageHunter => v.Radius * 1.22f,
            VirusKind.MitosisBlob => v.Radius * 1.22f,
            VirusKind.Spitter => v.Radius * 1.18f,
            VirusKind.BroodCarrier => v.Radius * 1.15f,
            VirusKind.CarapaceCoccus => v.Radius * 1.14f,
            VirusKind.LeechDrainer => v.Radius * 1.14f,
            VirusKind.VortexMaw => v.Radius * 1.16f,
            VirusKind.TrailStalker => v.Radius * 1.15f,
            VirusKind.PrismWeaver => v.Radius * 1.15f,
            _ => v.Radius * 1.12f
        };

        public static float GetProjectileCollisionRadius(VirusProjectile p) => p.Radius * 1.35f;
        public SimPhase Phase { get; private set; } = SimPhase.Title;
        public int StageNumber { get; private set; } = 1;
        public int Lives { get; private set; } = MaxLives;
        public int Score { get; private set; }
        public int Enzymes { get; private set; }
        public int ComboChain { get; private set; }
        public float ComboTimer { get; private set; }
        public float FeverTimer { get; private set; }
        public float CryoStasisTimer { get; private set; }
        public float WitchTimeTimer { get; private set; }
        public float PhaseDashTimer { get; private set; }
        public bool IsPhaseDashing => PhaseDashTimer > 0f;
        public BioDecoyEntity? ActiveDecoy { get; private set; }
        public BileSweepState BileSweep { get; } = new BileSweepState();
        public float MidWaveTelegraphTimer { get; private set; }
        public Vec2 MidWavePortalPos { get; private set; }
        private int _midWavesTriggered;
        private bool _apexOverdriveAnnounced;
        private int _cauterizedCutsThisStage;
        private int _staticWebChargesLeft = 1;
        private float _thermalBurnCooldown;
        private float _decoyCooldown;
        private bool _wasCuttingLastFrame;
        public float StageTimeSec { get; private set; }
        public float BioNodeSpawnTimer { get; private set; }
        public CutResult? LastCut { get; private set; }
        public int GrazeCount { get; private set; }
        public bool PhoenixUsed { get; private set; }
        public bool TookHitThisStage { get; private set; }
        private float _grazeCooldown;
        private int _gemPitchStep;
        private float _gemPitchResetTimer;
        private float _mirrorFireCooldown;
        private float _arcZapCooldown;
        private int _symbiosisNextLifeEnzymes = 450;
        private int _lifePickupsThisStage;
        private float _selfTrapWarnCooldown;

        // Kill-spotlight freeze state so the player ALWAYS sees exactly what killed them and where!
        public float HitFreezeTimer { get; private set; }
        public KillInfo? ActiveKillSpotlight { get; private set; }
        public KillInfo? LastKillInfo { get; private set; }

        // Live trail-danger proximity indicator BEFORE a hit happens
        public bool HasTrailThreat { get; private set; }
        public Vec2 ThreatSourcePos { get; private set; }
        public Vec2 ThreatTrailPos { get; private set; }
        public float ThreatProximityRatio { get; private set; } // 0 = far, 1 = imminent

        private FloodFillSolver _solver;
        private int _preferredGridWidth;
        private int _preferredGridHeight;
        private Random _rng;
        private readonly List<GridPoint> _bossSeeds = new List<GridPoint>(4);

        public bool IsCryoFrozen => CryoStasisTimer > 0f;
        public bool IsWitchTimeActive => WitchTimeTimer > 0f;
        public bool IsPerimeterSafe => StageNumber < 5 && (ActiveSetup.Pacts & BioHazardPact.DoublePhages) == 0;
        public bool IsBossEnraged => Board.ClearedPercent >= 50f || (ActiveSetup.Pacts & BioHazardPact.EnragedStart) != 0;
        public bool IsFeverActive => FeverTimer > 0f;
        public bool IsInHitFreeze => HitFreezeTimer > 0f && ActiveKillSpotlight != null;
        public Vec2 MirrorNanobotPos => new Vec2(Board.Width - Player.VisualPos.X, Board.Height - Player.VisualPos.Y);

        public int GetMutationRank(MutationId id) => MutationRanks.TryGetValue(id, out int r) ? r : (ActiveMutations.Contains(id) ? 1 : 0);
        public bool HasMutation(MutationId id) => GetMutationRank(id) > 0;
        public bool HasSplice(ApexSpliceId id) => ActiveSplices.Contains(id);
        public bool HasMythic(MythicCoreId id) => ActiveMythicCores.Contains(id);

        private int TotalMutationRanks
        {
            get
            {
                int total = 0;
                foreach (var kv in MutationRanks) total += kv.Value;
                return total;
            }
        }

        private float RewardMultiplier
        {
            get
            {
                float mult = RoguelikeCatalog.GetChassis(ActiveSetup.Chassis).RewardMult;
                mult *= RoguelikeCatalog.PactMultiplier(ActiveSetup.Pacts);
                if (ActiveSetup.IsDailyOutbreak) mult *= 1.30f;
                if (OverclockVelocity > 0) mult *= 1.0f + OverclockVelocity * 0.15f;
                return mult;
            }
        }

        private float EnzymeMultiplier
        {
            get
            {
                int siphonRank = GetMutationRank(MutationId.EnzymeSiphon);
                float siphonMult = siphonRank > 0 ? (1.45f + (siphonRank - 1) * 0.25f) : 1.0f;
                return RewardMultiplier * siphonMult;
            }
        }

        public GameSimulation(GameConfig? config = null, int seed = 1337)
        {
            Config = config ?? new GameConfig();
            _preferredGridWidth = Config.GridWidth;
            _preferredGridHeight = Config.GridHeight;
            Board = new BoardGrid(Config.GridWidth, Config.GridHeight);
            Player = new PlayerController();
            Bosses.Add(new BossEntity());
            _solver = new FloodFillSolver(Config.GridWidth, Config.GridHeight);
            _rng = new Random(seed);
            SetupStage(1, resetRun: true);
            Phase = SimPhase.Title;
        }

        public static (int Width, int Height) ComputeResponsiveGridSize(float availableAspect, int targetArea = 12000)
        {
            float clampedAspect = Math.Clamp(availableAspect, 0.48f, 2.15f);
            int w = (int)MathF.Round(MathF.Sqrt(targetArea * clampedAspect) * 0.5f) * 2;
            int h = (int)MathF.Round(MathF.Sqrt(targetArea / clampedAspect) * 0.5f) * 2;
            w = Math.Clamp(w, 68, 176);
            h = Math.Clamp(h, 68, 176);
            return (w, h);
        }

        public bool SetPreferredBoardSize(int width, int height)
        {
            _preferredGridWidth = Math.Clamp(width, 40, 240);
            _preferredGridHeight = Math.Clamp(height, 40, 240);

            if (Phase == SimPhase.Title && (Board.Width != _preferredGridWidth || Board.Height != _preferredGridHeight))
            {
                ApplyPreferredBoardSize();
                SetupStage(1, resetRun: true);
                Phase = SimPhase.Title;
                return true;
            }
            return false;
        }

        private void ApplyPreferredBoardSize()
        {
            if (Board.Width == _preferredGridWidth && Board.Height == _preferredGridHeight)
                return;
            Config.GridWidth = _preferredGridWidth;
            Config.GridHeight = _preferredGridHeight;
            Board = new BoardGrid(Config.GridWidth, Config.GridHeight);
            _solver = new FloodFillSolver(Config.GridWidth, Config.GridHeight);
        }

        public void StartNewRun(RunSetup? setup = null)
        {
            ActiveSetup = setup ?? new RunSetup();
            if (ActiveSetup.IsDailyOutbreak && ActiveSetup.DailySeed != 0)
                _rng = new Random(ActiveSetup.DailySeed);

            ActiveMutations.Clear();
            MutationRanks.Clear();
            ActiveSplices.Clear();
            ActiveMythicCores.Clear();
            PendingDraftOptions.Clear();
            OverclockVelocity = 0;
            OverclockArsenal = 0;
            OverclockAegis = 0;
            PhoenixUsed = false;
            _symbiosisNextLifeEnzymes = 450;

            var chassis = RoguelikeCatalog.GetChassis(ActiveSetup.Chassis);
            if (chassis.StarterMutation.HasValue)
                AddOrUpgradeMutation(chassis.StarterMutation.Value);
            if (ActiveSetup.DailyStarterMutation.HasValue)
                AddOrUpgradeMutation(ActiveSetup.DailyStarterMutation.Value);
            CheckApexSplices(emitEvents: false);

            SetupStage(1, resetRun: true);
            Phase = SimPhase.Playing;
        }

        private int AddOrUpgradeMutation(MutationId id)
        {
            int cur = GetMutationRank(id);
            int next = Math.Clamp(cur + 1, 1, RoguelikeCatalog.MaxMutationRank);
            MutationRanks[id] = next;
            ActiveMutations.Add(id);
            return next;
        }

        public void NextStage()
        {
            SetupStage(StageNumber + 1, resetRun: false);
            Phase = SimPhase.Playing;
        }

        public void BeginMutationDraft()
        {
            GenerateMutationDraft();
            Phase = SimPhase.MutationDraft;
        }

        public void GenerateMutationDraft()
        {
            PendingDraftOptions.Clear();
            var unowned = new List<MutationDef>(RoguelikeCatalog.MutationCount);
            var splicePriority = new List<MutationDef>(6);
            var rankUps = new List<MutationDef>(RoguelikeCatalog.MutationCount);

            for (int i = 0; i < RoguelikeCatalog.Mutations.Length; i++)
            {
                var def = RoguelikeCatalog.Mutations[i];
                int curRank = GetMutationRank(def.Id);
                if (curRank == 0)
                {
                    if (def.SplicePartner.HasValue && HasMutation(def.SplicePartner.Value))
                        splicePriority.Add(def);
                    else
                        unowned.Add(def);
                }
                else if (curRank < RoguelikeCatalog.MaxMutationRank)
                {
                    rankUps.Add(def);
                }
            }

            ShuffleList(splicePriority);
            ShuffleList(unowned);
            ShuffleList(rankUps);

            var chosen = new List<(MutationDef Def, int TargetRank)>(3);
            if (splicePriority.Count > 0)
                chosen.Add((splicePriority[0], 1));

            // From Stage 3+ onward, weave a juicy Rank-Up (LV.2/LV.3) card into slot 3 when available!
            bool reserveRankSlot = StageNumber >= 3 && rankUps.Count >= 2;
            int unownedBudget = reserveRankSlot ? 2 : 3;

            for (int i = 0; i < unowned.Count && chosen.Count < unownedBudget; i++)
                chosen.Add((unowned[i], 1));
            for (int i = 1; i < splicePriority.Count && chosen.Count < unownedBudget; i++)
                chosen.Add((splicePriority[i], 1));

            for (int i = 0; i < rankUps.Count && chosen.Count < 3; i++)
                chosen.Add((rankUps[i], GetMutationRank(rankUps[i].Id) + 1));

            // If unowned + rankUps still < 3, top up from remaining unowned/splices before Endless Overclocks
            for (int i = 0; i < unowned.Count && chosen.Count < 3; i++)
            {
                bool dup = false;
                for (int c = 0; c < chosen.Count; c++)
                    if (chosen[c].Def.Id == unowned[i].Id) { dup = true; break; }
                if (!dup) chosen.Add((unowned[i], 1));
            }

            for (int i = 0; i < chosen.Count; i++)
            {
                var def = chosen[i].Def;
                int targetRank = chosen[i].TargetRank;
                ApexSpliceId? completes = (targetRank == 1 && def.SplicePartner.HasValue && HasMutation(def.SplicePartner.Value))
                    ? def.SpliceResult
                    : null;
                PendingDraftOptions.Add(new DraftOption
                {
                    Id = def.Id,
                    Title = targetRank > 1 ? $"{def.Title} LV.{targetRank}" : def.Title,
                    Tag = targetRank > 1 ? $"RANK {targetRank}" : def.Tag,
                    Desc = RoguelikeCatalog.MutationRankDesc(def.Id, targetRank),
                    TargetRank = targetRank,
                    CompletesSplice = completes,
                    SpliceHint = completes.HasValue ? $"APEX SPLICE: {RoguelikeCatalog.SpliceTitle(completes.Value)}" : string.Empty
                });
            }

            // Endless Overclock Protocols guarantee the post-level draft NEVER runs out!
            OverclockProtocolKind[] ocPool =
            {
                OverclockProtocolKind.Velocity,
                OverclockProtocolKind.Vitality,
                OverclockProtocolKind.Arsenal,
                OverclockProtocolKind.Aegis
            };
            int ocOffset = _rng.Next(ocPool.Length);
            for (int k = 0; k < ocPool.Length && PendingDraftOptions.Count < 3; k++)
            {
                var oc = ocPool[(ocOffset + k) % ocPool.Length];
                PendingDraftOptions.Add(new DraftOption
                {
                    Id = MutationId.HyperFilament,
                    Title = RoguelikeCatalog.OverclockTitle(oc),
                    Tag = "OVERCLOCK",
                    Desc = RoguelikeCatalog.OverclockDesc(oc),
                    TargetRank = 1,
                    OverclockKind = oc
                });
            }
        }

        public ApexSpliceId? PickMutation(int optionIndex)
        {
            if (PendingDraftOptions.Count == 0)
            {
                NextStage();
                return null;
            }
            int idx = Math.Clamp(optionIndex, 0, PendingDraftOptions.Count - 1);
            var chosen = PendingDraftOptions[idx];
            PendingDraftOptions.Clear();

            if (chosen.OverclockKind != OverclockProtocolKind.None)
            {
                switch (chosen.OverclockKind)
                {
                    case OverclockProtocolKind.Velocity:
                        OverclockVelocity++;
                        break;
                    case OverclockProtocolKind.Vitality:
                        RunMaxLives = Math.Min(9, RunMaxLives + 1);
                        Lives = Math.Min(RunMaxLives, Lives + 1);
                        break;
                    case OverclockProtocolKind.Arsenal:
                        OverclockArsenal++;
                        break;
                    case OverclockProtocolKind.Aegis:
                        OverclockAegis++;
                        break;
                }
                NextStage();
                FrameEvents.Add(new SimEvent
                {
                    Kind = "mutation_pick",
                    Position = Player.VisualPos,
                    Label = chosen.Title
                });
                return null;
            }

            AddOrUpgradeMutation(chosen.Id);
            if (chosen.Id == MutationId.AdaptivePlating)
            {
                RunMaxLives = Math.Min(9, RunMaxLives + 1);
                Lives = Math.Min(RunMaxLives, Lives + 1);
            }

            ApexSpliceId? awakened = CheckApexSplices(emitEvents: false);
            NextStage();

            FrameEvents.Add(new SimEvent
            {
                Kind = "mutation_pick",
                Position = Player.VisualPos,
                Label = chosen.Title
            });

            if (awakened.HasValue)
            {
                FrameEvents.Add(new SimEvent
                {
                    Kind = "apex_splice",
                    Position = Player.VisualPos,
                    Value = (int)awakened.Value,
                    Label = $"APEX SPLICE: {RoguelikeCatalog.SpliceTitle(awakened.Value)}!"
                });
            }

            return awakened;
        }

        public ApexSpliceId? GrantMutationDirectly(MutationId id)
        {
            AddOrUpgradeMutation(id);
            if (id == MutationId.AdaptivePlating)
            {
                RunMaxLives = Math.Min(9, RunMaxLives + 1);
                Lives = Math.Min(RunMaxLives, Lives + 1);
            }
            return CheckApexSplices(emitEvents: true);
        }

        private ApexSpliceId? CheckApexSplices(bool emitEvents)
        {
            ApexSpliceId? newlyAwakened = null;
            TryUnlockSplice(MutationId.CryoWake, MutationId.VolatileSeam, ApexSpliceId.AbsoluteZeroShatter, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.WitchTimeGraze, MutationId.HyperFilament, ApexSpliceId.ChronoScalpel, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.ArcPerimeter, MutationId.OverclockClot, ApexSpliceId.TeslaMembrane, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.EnzymeSiphon, MutationId.LeechShield, ApexSpliceId.GoldenSymbiosis, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.StemRepair, MutationId.MicroCauterize, ApexSpliceId.ImmortalShell, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.PhaseDash, MutationId.LaserMatrix, ApexSpliceId.PrismOverdrive, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.ChainLysis, MutationId.TurretAmplifier, ApexSpliceId.CytokineStorm, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.BioDecoy, MutationId.BackfireFuse, ApexSpliceId.PhantomCauterize, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.BioMagnet, MutationId.NanoSwarm, ApexSpliceId.SwarmSingularity, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.ReaperEdge, MutationId.ThermalSurge, ApexSpliceId.SolarScalpel, emitEvents, ref newlyAwakened);
            TryUnlockSplice(MutationId.StaticWeb, MutationId.AdaptivePlating, ApexSpliceId.BastionCore, emitEvents, ref newlyAwakened);
            return newlyAwakened;
        }

        private void TryUnlockSplice(MutationId a, MutationId b, ApexSpliceId splice, bool emitEvents, ref ApexSpliceId? newlyAwakened)
        {
            if (ActiveSplices.Contains(splice)) return;
            if (!ActiveMutations.Contains(a) || !ActiveMutations.Contains(b)) return;
            ActiveSplices.Add(splice);
            newlyAwakened = splice;
            if (emitEvents)
            {
                FrameEvents.Add(new SimEvent
                {
                    Kind = "apex_splice",
                    Position = Player.VisualPos,
                    Value = (int)splice,
                    Label = $"APEX SPLICE: {RoguelikeCatalog.SpliceTitle(splice)}!"
                });
            }
        }

        private void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        public RunSessionSnapshot ExportSession()
        {
            var snap = new RunSessionSnapshot
            {
                StageNumber = StageNumber,
                Score = Score,
                Enzymes = Enzymes,
                Lives = Lives,
                RunMaxLives = RunMaxLives,
                Chassis = (int)ActiveSetup.Chassis,
                Pacts = (int)ActiveSetup.Pacts,
                UpgradeSpeedLv = ActiveSetup.UpgradeSpeedLv,
                UpgradeClotLv = ActiveSetup.UpgradeClotLv,
                UpgradeFeverLv = ActiveSetup.UpgradeFeverLv,
                UpgradeNodeLuckLv = ActiveSetup.UpgradeNodeLuckLv,
                IsDailyOutbreak = ActiveSetup.IsDailyOutbreak,
                DailySeed = ActiveSetup.DailySeed,
                DailyLabel = ActiveSetup.DailyLabel,
                OverclockVelocity = OverclockVelocity,
                OverclockArsenal = OverclockArsenal,
                OverclockAegis = OverclockAegis,
                PhoenixUsed = PhoenixUsed,
                PendingDraft = Phase == SimPhase.MutationDraft || Phase == SimPhase.StageClear,
                SavedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
                ClearedStages = Phase == SimPhase.StageClear || Phase == SimPhase.MutationDraft ? StageNumber : Math.Max(0, StageNumber - 1)
            };
            foreach (var m in ActiveMutations) snap.Mutations.Add((int)m);
            foreach (var kv in MutationRanks) snap.MutationRanks[(int)kv.Key] = kv.Value;
            foreach (var s in ActiveSplices) snap.ApexSplices.Add((int)s);
            foreach (var c in ActiveMythicCores) snap.MythicCores.Add((int)c);
            return snap;
        }

        public void RestoreSession(RunSessionSnapshot snap)
        {
            ActiveSetup = new RunSetup
            {
                Chassis = (NanobotChassisId)Math.Clamp(snap.Chassis, 0, RoguelikeCatalog.ChassisCount - 1),
                Pacts = (BioHazardPact)snap.Pacts,
                UpgradeSpeedLv = Math.Clamp(snap.UpgradeSpeedLv, 0, 4),
                UpgradeClotLv = Math.Clamp(snap.UpgradeClotLv, 0, 4),
                UpgradeFeverLv = Math.Clamp(snap.UpgradeFeverLv, 0, 4),
                UpgradeNodeLuckLv = Math.Clamp(snap.UpgradeNodeLuckLv, 0, 4),
                IsDailyOutbreak = snap.IsDailyOutbreak,
                DailySeed = snap.DailySeed,
                DailyLabel = snap.DailyLabel ?? string.Empty
            };
            ActiveMutations.Clear();
            MutationRanks.Clear();
            foreach (int m in snap.Mutations)
            {
                if (m >= 0 && m < RoguelikeCatalog.MutationCount)
                {
                    var id = (MutationId)m;
                    ActiveMutations.Add(id);
                    MutationRanks[id] = 1;
                }
            }
            if (snap.MutationRanks != null)
            {
                foreach (var kv in snap.MutationRanks)
                {
                    if (kv.Key >= 0 && kv.Key < RoguelikeCatalog.MutationCount)
                    {
                        var id = (MutationId)kv.Key;
                        int rk = Math.Clamp(kv.Value, 1, RoguelikeCatalog.MaxMutationRank);
                        MutationRanks[id] = rk;
                        ActiveMutations.Add(id);
                    }
                }
            }
            OverclockVelocity = Math.Max(0, snap.OverclockVelocity);
            OverclockArsenal = Math.Max(0, snap.OverclockArsenal);
            OverclockAegis = Math.Max(0, snap.OverclockAegis);
            ActiveSplices.Clear();
            foreach (int s in snap.ApexSplices)
                if (s >= 0 && s < RoguelikeCatalog.ApexSpliceCount) ActiveSplices.Add((ApexSpliceId)s);
            ActiveMythicCores.Clear();
            foreach (int c in snap.MythicCores)
                if (c >= 0 && c < RoguelikeCatalog.MythicCoreCount) ActiveMythicCores.Add((MythicCoreId)c);

            var chSnap = RoguelikeCatalog.GetChassis(ActiveSetup.Chassis);
            int fallbackMax = Math.Clamp(chSnap.BaseLives - ((ActiveSetup.Pacts & BioHazardPact.FragileFilament) != 0 ? 1 : 0), 1, MaxLives);
            RunMaxLives = snap.RunMaxLives >= 1 ? Math.Clamp(snap.RunMaxLives, 1, 9) : fallbackMax;
            PhoenixUsed = snap.PhoenixUsed;
            Score = Math.Max(0, snap.Score);
            Enzymes = Math.Max(0, snap.Enzymes);
            Lives = Math.Clamp(snap.Lives, 1, RunMaxLives);
            _symbiosisNextLifeEnzymes = ((Enzymes / 450) + 1) * 450;

            SetupStage(Math.Max(1, snap.StageNumber), resetRun: false);
            if (snap.PendingDraft)
                BeginMutationDraft();
            else
                Phase = SimPhase.Playing;
        }

        public void SetPaused(bool paused)
        {
            if (paused && Phase == SimPhase.Playing)
                Phase = SimPhase.Paused;
            else if (!paused && Phase == SimPhase.Paused)
                Phase = SimPhase.Playing;
        }

        public void SetupStage(int stageNumber, bool resetRun)
        {
            ApplyPreferredBoardSize();
            StageNumber = Math.Max(1, stageNumber);
            if (resetRun)
            {
                var chassis = RoguelikeCatalog.GetChassis(ActiveSetup.Chassis);
                int baseLives = chassis.BaseLives - ((ActiveSetup.Pacts & BioHazardPact.FragileFilament) != 0 ? 1 : 0);
                RunMaxLives = Math.Clamp(baseLives, 1, MaxLives);
                Lives = RunMaxLives;
                Score = 0;
                Enzymes = 0;
                LastKillInfo = null;
                PhoenixUsed = false;
                _symbiosisNextLifeEnzymes = 450;
            }
            else
            {
                // Health STRICTLY persists between levels (never refilled back to 5!)
                Lives = Math.Clamp(Lives, 1, Math.Max(1, RunMaxLives));
            }

            ComboChain = 0;
            ComboTimer = 0f;
            FeverTimer = 0f;
            CryoStasisTimer = 0f;
            WitchTimeTimer = 0f;
            PhaseDashTimer = 0f;
            ActiveDecoy = null;
            _decoyCooldown = 0f;
            _wasCuttingLastFrame = false;
            _cauterizedCutsThisStage = 0;
            _staticWebChargesLeft = 1;
            _thermalBurnCooldown = 0f;
            _midWavesTriggered = 0;
            _apexOverdriveAnnounced = false;
            IsApexOverdriveActive = false;
            MidWaveTelegraphTimer = 0f;
            BileSweep.TelegraphTimer = 0f;
            BileSweep.ActiveTimer = 0f;
            BileSweep.CooldownTimer = 6.2f;
            BileSweep.IsHorizontal = (StageNumber % 2) == 1;
            BileSweep.BandPos = 0.48f;
            StageTimeSec = 0f;
            BioNodeSpawnTimer = MathF.Max(5.5f, 11.0f - ActiveSetup.UpgradeNodeLuckLv * 1.1f - (HasMutation(MutationId.BioMagnet) ? 2.5f : 0f));
            GrazeCount = 0;
            TookHitThisStage = false;
            _grazeCooldown = 0f;
            _gemPitchStep = 0;
            _mirrorFireCooldown = 0.85f;
            _arcZapCooldown = 0.9f;
            _lifePickupsThisStage = 0;
            _selfTrapWarnCooldown = 0f;
            LastCut = null;
            HitFreezeTimer = 0f;
            ActiveKillSpotlight = null;
            HasTrailThreat = false;
            Fuse.Active = false;
            Fuse.TrailIndexFloat = 0f;
            TrailChase.Reset();

            Projectiles.Clear();
            PlayerBolts.Clear();
            Turrets.Clear();
            Viruses.Clear();
            EnzymeGems.Clear();
            Hazards.Clear();
            Tripwires.Clear();
            ArcBolts.Clear();
            TwinTetherBroken = false;
            ActiveMythicCore = null;

            ActiveBlueprint = StageDirector.BuildBlueprint(StageNumber);
            StageBannerTimer = 2.8f;
            HeartbeatTimer = 3.6f;
            HeartbeatActiveTimer = 0f;
            CurrentDirX = 1;
            CurrentSwapTimer = 9.0f;
            VortexCenter = new Vec2(Board.Width * 0.5f, Board.Height * 0.48f);

            Board.Reset();
            Player.Reset(Board, Config);

            // Apply Chassis, Mutation, Overclock & Mythic Core start-of-stage perks
            if (RoguelikeCatalog.GetChassis(ActiveSetup.Chassis).StartsWithClotAegis
                || HasMythic(MythicCoreId.AegisReactor)
                || HasSplice(ApexSpliceId.BastionCore)
                || OverclockAegis > 0)
                Player.GrantClotAegis();
            if (HasMutation(MutationId.LaserMatrix))
                Player.GrantAntibodyLaser(11.0f + (GetMutationRank(MutationId.LaserMatrix) - 1) * 6.0f);
            int startTurrets = (HasMythic(MythicCoreId.AegisReactor) ? 1 : 0) + Math.Min(3, OverclockArsenal);
            for (int ti = 0; ti < startTurrets; ti++)
            {
                int tx = Math.Clamp(Board.Width / 2 + (ti - startTurrets / 2) * 8, 2, Board.Width - 3);
                var tCell = new GridPoint(tx, Board.Height - 1);
                Turrets.Add(new BioTurretEntity { Cell = tCell, Position = new Vec2(tCell.X + 0.5f, tCell.Y + 0.5f), FireCooldown = 0.45f + ti * 0.12f });
            }

            Regrowth.Reset(Config);
            if ((ActiveSetup.Pacts & BioHazardPact.HyperRegrowth) != 0)
                Regrowth.CooldownTimer *= 0.65f;

            // Spawn ALL Organ Bosses from StageBlueprint (1 to 3 bosses!)
            Bosses.Clear();
            int bossCount = Math.Max(1, ActiveBlueprint.BossRoster.Count);
            float baseSpeed = (14.5f + MathF.Min(StageNumber - 1, 12) * 0.75f) * ActiveBlueprint.DifficultyScale;
            float baseRadius = bossCount >= 3 ? 3.9f : (bossCount == 2 ? 4.3f : 4.8f);
            float bossSpecialMult = ActiveBlueprint.HasMutator(StageMutator.OverclockBosses) ? 0.80f : 1.0f;
            for (int i = 0; i < bossCount; i++)
            {
                OrganBossKind kind = ActiveBlueprint.BossRoster[i];
                float fracX = bossCount == 1 ? 0.5f : (0.28f + 0.44f * i / (bossCount - 1));
                float fracY = bossCount >= 3 && i == 1 ? 0.30f : (0.38f + (i % 2) * 0.08f);
                float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float bSpd = kind == OrganBossKind.CytokineTwins ? baseSpeed * 0.92f : baseSpeed;
                Bosses.Add(new BossEntity
                {
                    Kind = kind,
                    SlotIndex = i,
                    IsTwin = i > 0,
                    Position = new Vec2(Board.Width * fracX, Board.Height * fracY),
                    BaseSpeed = bSpd,
                    Velocity = new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * bSpd,
                    Radius = baseRadius,
                    LungeCooldown = MathF.Max(2.5f, 4.8f / ActiveBlueprint.DifficultyScale) + i * 1.15f,
                    LungeTelegraphMax = 0.78f,
                    SporeBurstCooldown = ((kind == OrganBossKind.AlveolarSpore ? 4.8f : 6.5f) + i * 1.1f) * bossSpecialMult,
                    SpecialCooldown = (5.0f + i * 1.25f) * bossSpecialMult,
                    Integrity = 100f
                });
            }

            // Spawn organ-curated virus ecosystem & elite golden-crowned promotions!
            SpawnStageViruses(ActiveBlueprint);

            // Spawn signature organ gimmick hazards
            SpawnOrganHazards(ActiveBlueprint.Gimmick);

            // Perimeter Phage Crawlers (0 on safe Stages 1-4 unless DoublePhages pact is enabled!)
            Phages.Clear();
            int maxPhages = ActiveBlueprint.Cycle >= 3 ? 6 : 4;
            int phageTotal = IsPerimeterSafe ? 0 : Math.Min(maxPhages, ActiveBlueprint.PhageCount + ((ActiveSetup.Pacts & BioHazardPact.DoublePhages) != 0 ? 2 : 0));
            float phageSpdMult = ActiveBlueprint.HasMutator(StageMutator.TurboPhages) ? 1.25f : 1.0f;
            float phageScale = 15.5f + MathF.Min(StageNumber, 18) * 0.65f;
            var phageSpawns = new (GridPoint Cell, CardinalDir Dir, bool CW, float Spd)[]
            {
                (new GridPoint(0, 0), CardinalDir.Right, true, phageScale * phageSpdMult),
                (new GridPoint(Board.Width - 1, 0), CardinalDir.Left, false, (phageScale - 1.2f) * phageSpdMult),
                (new GridPoint(0, Board.Height / 2), CardinalDir.Up, true, (phageScale + 0.5f) * phageSpdMult),
                (new GridPoint(Board.Width - 1, Board.Height / 2), CardinalDir.Up, false, (phageScale + 0.5f) * phageSpdMult),
                (new GridPoint(Board.Width / 4, 0), CardinalDir.Right, false, (phageScale - 0.5f) * phageSpdMult),
                (new GridPoint(Board.Width * 3 / 4, 0), CardinalDir.Left, true, (phageScale - 0.5f) * phageSpdMult)
            };
            for (int p = 0; p < Math.Min(phageTotal, phageSpawns.Length); p++)
            {
                var sp = phageSpawns[p];
                Phages.Add(new PhageCrawler
                {
                    Cell = sp.Cell,
                    VisualPos = new Vec2(sp.Cell.X + 0.5f, sp.Cell.Y + 0.5f),
                    Dir = sp.Dir,
                    Clockwise = sp.CW,
                    SpeedCellsPerSec = sp.Spd
                });
            }

            // 4-5 Bio-Nodes drawn from the full 6-node arsenal
            BioNodes.Clear();
            BioNodeType[] pool =
            {
                BioNodeType.CryoStasis,
                BioNodeType.AntibodyLaser,
                BioNodeType.HyperScalpel,
                BioNodeType.ClotAegis,
                BioNodeType.LysosomeBomb,
                BioNodeType.BioTurret
            };
            int nodeCount = 4 + (HasMutation(MutationId.BioMagnet) ? 1 : 0) + (ActiveSetup.UpgradeNodeLuckLv >= 3 ? 1 : 0);
            int startIdx = (StageNumber - 1) % pool.Length;
            for (int i = 0; i < nodeCount; i++)
            {
                SpawnBioNode(pool[(startIdx + i) % pool.Length], i * 1.7f);
            }
            // Emergency VitalCell ONLY if entering a level at critical 1 HP (health is never freely topped up!)
            if (Lives == 1)
            {
                SpawnBioNode(BioNodeType.VitalCell, 2.5f);
            }

            // Rare golden Mythic Bio-Core spawns on every even stage (or stage 1 if high luck!) when uncollected cores remain
            if ((StageNumber % 2 == 0 || (StageNumber == 1 && ActiveSetup.UpgradeNodeLuckLv >= 2)) && ActiveMythicCores.Count < RoguelikeCatalog.MythicCoreCount)
            {
                TrySpawnMythicCore();
            }

            FrameEvents.Clear();
        }

        private void TrySpawnMythicCore()
        {
            var available = new List<MythicCoreId>(3);
            for (int i = 0; i < RoguelikeCatalog.MythicCoreCount; i++)
            {
                var id = (MythicCoreId)i;
                if (!ActiveMythicCores.Contains(id)) available.Add(id);
            }
            if (available.Count == 0) return;

            var chosen = available[_rng.Next(available.Count)];
            int nx = Board.Width / 4 + _rng.Next(Board.Width / 2);
            int ny = Board.Height / 4 + _rng.Next(Board.Height / 2);
            if (!Board.IsInfected(nx, ny)) return;

            ActiveMythicCore = new MythicCoreEntity
            {
                Id = chosen,
                Cell = new GridPoint(nx, ny),
                Position = new Vec2(nx + 0.5f, ny + 0.5f),
                PulsePhase = 0f
            };
        }

        private void SpawnStageViruses(StageBlueprint bp)
        {
            int startCount = Viruses.Count;
            for (int i = 0; i < bp.Mites; i++) SpawnVirus(VirusKind.SporeMite);
            for (int i = 0; i < bp.Hunters; i++) SpawnVirus(VirusKind.PhageHunter);
            for (int i = 0; i < bp.Spitters; i++) SpawnVirus(VirusKind.Spitter);
            for (int i = 0; i < bp.Mitosis; i++) SpawnVirus(VirusKind.MitosisBlob);
            for (int i = 0; i < bp.Creepers; i++) SpawnVirus(VirusKind.NecroCreeper);
            for (int i = 0; i < bp.Carapaces; i++) SpawnVirus(VirusKind.CarapaceCoccus);
            for (int i = 0; i < bp.Lancers; i++) SpawnVirus(VirusKind.PhaseLancer);
            for (int i = 0; i < bp.Broods; i++) SpawnVirus(VirusKind.BroodCarrier);
            for (int i = 0; i < bp.Leeches; i++) SpawnVirus(VirusKind.LeechDrainer);
            for (int i = 0; i < bp.Maws; i++) SpawnVirus(VirusKind.VortexMaw);
            for (int i = 0; i < bp.Stalkers; i++) SpawnVirus(VirusKind.TrailStalker);
            for (int i = 0; i < bp.Prisms; i++) SpawnVirus(VirusKind.PrismWeaver);

            // Promote golden-crowned Elite viruses on higher organs & cycles!
            int elitesLeft = bp.EliteCount;
            for (int i = Viruses.Count - 1; i >= startCount && elitesLeft > 0; i--)
            {
                var v = Viruses[i];
                if (v.IsElite) continue;
                v.IsElite = true;
                v.Radius *= 1.18f;
                v.Speed *= 1.15f;
                v.Velocity = v.Velocity.Normalized() * v.Speed;
                v.Hp = Math.Max(2, v.Hp);
                elitesLeft--;
            }
        }

        private void SpawnOrganHazards(OrganGimmick gimmick)
        {
            StageHazardKind? kind = gimmick switch
            {
                OrganGimmick.ToxicMiasma => StageHazardKind.MiasmaCloud,
                OrganGimmick.SynapticNodes => StageHazardKind.SynapticPylon,
                OrganGimmick.MutagenVortex => StageHazardKind.VolatileCell,
                OrganGimmick.MarrowCrystals => StageHazardKind.MarrowCrystal,
                OrganGimmick.BileTide => StageHazardKind.BileVent,
                OrganGimmick.OsmoticZones => StageHazardKind.PressureWell,
                _ => null
            };
            if (!kind.HasValue) return;

            float radius = kind.Value switch
            {
                StageHazardKind.MiasmaCloud => 7.0f,
                StageHazardKind.SynapticPylon => 3.4f,
                StageHazardKind.VolatileCell => 3.2f,
                StageHazardKind.MarrowCrystal => 3.6f,
                StageHazardKind.BileVent => 3.5f,
                StageHazardKind.PressureWell => 8.2f,
                _ => 3.5f
            };
            var baseSlots = new (float Fx, float Fy)[] { (0.26f, 0.34f), (0.74f, 0.34f), (0.50f, 0.66f), (0.34f, 0.62f), (0.66f, 0.62f) };
            int count = kind.Value == StageHazardKind.PressureWell ? 2 : 3;
            if (ActiveBlueprint.HasMutator(StageMutator.TwinHazards) && count < 4) count++;
            for (int i = 0; i < count && i < baseSlots.Length; i++)
            {
                float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float driftSpd = kind.Value switch
                {
                    StageHazardKind.MiasmaCloud => 6.5f,
                    StageHazardKind.PressureWell => 5.2f,
                    _ => 0f
                };
                Hazards.Add(new StageHazardEntity
                {
                    Kind = kind.Value,
                    Position = new Vec2(Board.Width * baseSlots[i].Fx, Board.Height * baseSlots[i].Fy),
                    Velocity = new Vec2(MathF.Cos(ang), MathF.Sin(ang)) * driftSpd,
                    Radius = radius,
                    PulsePhase = i * 1.8f,
                    ActionTimer = kind.Value == StageHazardKind.MarrowCrystal ? 5.5f + i * 1.2f : 4.2f + i * 0.9f
                });
            }
        }

        public VirusEntity SpawnVirus(VirusKind kind, Vec2? customPos = null, int generation = 0)
        {
            float marginX = MathF.Min(16f, Board.Width * 0.2f);
            float marginY = MathF.Min(14f, Board.Height * 0.2f);
            Vec2 pos = customPos ?? new Vec2(
                marginX + (float)_rng.NextDouble() * MathF.Max(2f, Board.Width - marginX * 2f),
                marginY + (float)_rng.NextDouble() * MathF.Max(2f, Board.Height - marginY * 2.6f));

            float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
            float speed = kind switch
            {
                VirusKind.SporeMite => 14.5f + (float)_rng.NextDouble() * 3.5f,
                VirusKind.PhageHunter => 11.5f + (float)_rng.NextDouble() * 2.0f,
                VirusKind.Spitter => 9.0f + (float)_rng.NextDouble() * 1.8f,
                VirusKind.MitosisBlob => generation == 0 ? 9.5f : 14.0f,
                VirusKind.NecroCreeper => 12.0f,
                VirusKind.CarapaceCoccus => 8.8f,
                VirusKind.PhaseLancer => 13.5f,
                VirusKind.BroodCarrier => 6.8f,
                VirusKind.LeechDrainer => 11.2f,
                VirusKind.VortexMaw => 7.4f,
                VirusKind.TrailStalker => 14.0f,
                VirusKind.PrismWeaver => 9.8f,
                _ => 12.0f
            } * ActiveBlueprint.DifficultyScale;
            // Large, unmistakable dark-field silhouettes!
            float radius = kind switch
            {
                VirusKind.SporeMite => 2.15f,
                VirusKind.PhageHunter => 2.65f,
                VirusKind.Spitter => 2.75f,
                VirusKind.MitosisBlob => generation == 0 ? 3.15f : 2.05f,
                VirusKind.NecroCreeper => 2.35f,
                VirusKind.CarapaceCoccus => 2.85f,
                VirusKind.PhaseLancer => 2.35f,
                VirusKind.BroodCarrier => 3.35f,
                VirusKind.LeechDrainer => 2.45f,
                VirusKind.VortexMaw => 3.05f,
                VirusKind.TrailStalker => 2.55f,
                VirusKind.PrismWeaver => 2.70f,
                _ => 2.3f
            };

            var v = new VirusEntity
            {
                Kind = kind,
                Position = pos,
                Velocity = new Vec2(MathF.Cos(ang), MathF.Sin(ang)) * speed,
                Speed = speed,
                Radius = radius,
                WobblePhase = (float)_rng.NextDouble() * 6.28f,
                ActionTimer = kind switch
                {
                    VirusKind.Spitter => (3.4f / ActiveBlueprint.DifficultyScale) + (float)_rng.NextDouble() * 2.0f,
                    VirusKind.PhageHunter => 2.2f + (float)_rng.NextDouble() * 2.0f,
                    VirusKind.MitosisBlob => 11.0f + (float)_rng.NextDouble() * 4.0f,
                    VirusKind.NecroCreeper => 3.6f,
                    VirusKind.CarapaceCoccus => 4.2f + (float)_rng.NextDouble() * 1.5f,
                    VirusKind.PhaseLancer => 3.8f + (float)_rng.NextDouble() * 1.4f,
                    VirusKind.BroodCarrier => 6.2f + (float)_rng.NextDouble() * 1.5f,
                    VirusKind.LeechDrainer => 2.0f,
                    VirusKind.VortexMaw => 4.6f + (float)_rng.NextDouble() * 1.5f,
                    VirusKind.TrailStalker => 1.5f,
                    VirusKind.PrismWeaver => 4.8f + (float)_rng.NextDouble() * 1.6f,
                    _ => 1.6f
                },
                Generation = generation,
                Hp = kind switch
                {
                    VirusKind.MitosisBlob when generation == 0 => 2,
                    VirusKind.CarapaceCoccus => 2,
                    VirusKind.BroodCarrier => 3,
                    VirusKind.VortexMaw => 2,
                    VirusKind.PrismWeaver => 2,
                    _ => 1
                }
            };

            if (kind == VirusKind.NecroCreeper)
            {
                for (int s = 0; s < 5; s++)
                    v.BodySegments.Add(pos - new Vec2(MathF.Cos(ang), MathF.Sin(ang)) * (s * 1.7f));
            }

            Viruses.Add(v);
            return v;
        }

        private void SpawnBioNode(BioNodeType type, float phaseOffset)
        {
            int marginX = Math.Min(16, Board.Width / 4);
            int marginY = Math.Min(14, Board.Height / 4);
            for (int attempt = 0; attempt < 24; attempt++)
            {
                int nx = marginX + _rng.Next(Math.Max(1, Board.Width - marginX * 2));
                int ny = marginY + _rng.Next(Math.Max(1, Board.Height - marginY * 2));
                if (!Board.IsInfected(nx, ny)) continue;

                BioNodes.Add(new BioNodeEntity
                {
                    Type = type,
                    Cell = new GridPoint(nx, ny),
                    Position = new Vec2(nx + 0.5f, ny + 0.5f),
                    PulsePhase = phaseOffset
                });
                return;
            }
        }

        public void Update(float dt, InputSnapshot input)
        {
            FrameEvents.Clear();
            if (Phase != SimPhase.Playing) return;

            dt = Math.Clamp(dt, 0f, 0.05f);

            // Handle Kill-Spotlight freeze beat so player clearly sees WHAT killed them & WHERE!
            if (HitFreezeTimer > 0f)
            {
                HitFreezeTimer -= dt;
                if (HitFreezeTimer <= 0f)
                {
                    FinishHitFreeze();
                }
                return;
            }

            StageTimeSec += dt;

            if (StageBannerTimer > 0f)
                StageBannerTimer = MathF.Max(0f, StageBannerTimer - dt);

            if (CryoStasisTimer > 0f)
                CryoStasisTimer = MathF.Max(0f, CryoStasisTimer - dt);

            if (WitchTimeTimer > 0f)
                WitchTimeTimer = MathF.Max(0f, WitchTimeTimer - dt);

            if (PhaseDashTimer > 0f)
                PhaseDashTimer = MathF.Max(0f, PhaseDashTimer - dt);

            if (_decoyCooldown > 0f)
                _decoyCooldown = MathF.Max(0f, _decoyCooldown - dt);

            if (ActiveDecoy != null)
            {
                ActiveDecoy.LifeTimer -= dt;
                if (ActiveDecoy.LifeTimer <= 0f) ActiveDecoy = null;
            }

            if (FeverTimer > 0f)
                FeverTimer = MathF.Max(0f, FeverTimer - dt);

            if (_grazeCooldown > 0f)
                _grazeCooldown = MathF.Max(0f, _grazeCooldown - dt);

            if (_selfTrapWarnCooldown > 0f)
                _selfTrapWarnCooldown = MathF.Max(0f, _selfTrapWarnCooldown - dt);

            if (_gemPitchResetTimer > 0f)
            {
                _gemPitchResetTimer = MathF.Max(0f, _gemPitchResetTimer - dt);
                if (_gemPitchResetTimer <= 0f) _gemPitchStep = 0;
            }

            if (ComboTimer > 0f)
            {
                ComboTimer = MathF.Max(0f, ComboTimer - dt);
                if (ComboTimer <= 0f) ComboChain = 0;
            }

            for (int i = ArcBolts.Count - 1; i >= 0; i--)
            {
                ArcBolts[i].LifeTimer -= dt;
                if (ArcBolts[i].LifeTimer <= 0f) ArcBolts.RemoveAt(i);
            }

            if (BioNodes.Count < (HasMutation(MutationId.BioMagnet) ? 3 : 2))
            {
                BioNodeSpawnTimer -= dt;
                if (BioNodeSpawnTimer <= 0f)
                {
                    BioNodeSpawnTimer = MathF.Max(6.0f, 12.0f - ActiveSetup.UpgradeNodeLuckLv * 1.1f);
                    bool hasVital = false;
                    for (int i = 0; i < BioNodes.Count; i++)
                        if (BioNodes[i].Type == BioNodeType.VitalCell) { hasVital = true; break; }
                    if (Lives < RunMaxLives && _lifePickupsThisStage < 1 && !hasVital && _rng.NextDouble() < 0.22)
                        SpawnBioNode(BioNodeType.VitalCell, 0f);
                    else
                        SpawnBioNode((BioNodeType)_rng.Next(6), 0f);
                }
            }

            if (input.CancelCutPressed && Player.IsCutting)
            {
                if (TrailChase.Active)
                {
                    FrameEvents.Add(new SimEvent
                    {
                        Kind = "chase_no_cancel",
                        Position = Player.VisualPos,
                        Label = "OUTRUN THE RED LINE!"
                    });
                }
                else
                {
                    Player.CancelCutToSafety(Board);
                    Fuse.Active = false;
                    Fuse.TrailIndexFloat = 0f;
                    TrailChase.Reset();
                    HasTrailThreat = false;
                    FrameEvents.Add(new SimEvent
                    {
                        Kind = "cut_cancel",
                        Position = Player.VisualPos,
                        Label = "CUT UNDONE"
                    });
                }
            }

            var chassis = RoguelikeCatalog.GetChassis(ActiveSetup.Chassis);
            float speedMult = chassis.SpeedMult * (1.0f + ActiveSetup.UpgradeSpeedLv * 0.045f + OverclockVelocity * 0.06f);
            int hyperRank = GetMutationRank(MutationId.HyperFilament);
            if (hyperRank > 0) speedMult *= 1.18f + (hyperRank - 1) * 0.08f;
            int thermalRank = GetMutationRank(MutationId.ThermalSurge);
            if (thermalRank > 0 && Player.IsCutting && input.OverdriveHeld)
                speedMult *= 1.10f + (thermalRank - 1) * 0.08f;
            if (ActiveBlueprint.Gimmick == OrganGimmick.HeartbeatPulse && IsHeartbeatSurge) speedMult *= 1.20f;
            if (ActiveBlueprint.Gimmick == OrganGimmick.ArterialCurrent && Player.IsCutting)
            {
                bool withCurrent = (CurrentDirX > 0 && input.MoveDir == CardinalDir.Right)
                    || (CurrentDirX < 0 && input.MoveDir == CardinalDir.Left);
                if (withCurrent) speedMult *= 1.18f;
            }
            int plateRank = GetMutationRank(MutationId.AdaptivePlating);
            float plateDrainMult = plateRank > 0 ? MathF.Max(0.45f, 1.0f - (0.15f + (plateRank - 1) * 0.12f)) : 1.0f;
            float shieldDrainMult = IsPerimeterSafe
                ? 0f
                : chassis.ShieldDrainMult * plateDrainMult * (ActiveBlueprint.HasMutator(StageMutator.ShieldSiphon) ? 1.25f : 1.0f);
            int overclockClotRank = GetMutationRank(MutationId.OverclockClot);
            float clotBonus = overclockClotRank > 0 ? (0.42f + (overclockClotRank - 1) * 0.35f) : 0f;
            float clotCdMult = MathF.Max(0.35f,
                (1.0f - ActiveSetup.UpgradeClotLv * 0.08f)
                * (overclockClotRank > 0 ? MathF.Max(0.45f, 0.65f - (overclockClotRank - 1) * 0.10f) : 1.0f)
                * MathF.Max(0.55f, 1.0f - OverclockAegis * 0.10f));

            int prevTrailCount = Player.TrailCells.Count;
            Player.Step(dt, input, Board, Config, out bool cutCompleted, out bool turnedCorner, out bool abilityActivated,
                IsFeverActive, speedMult, shieldDrainMult, clotBonus, clotCdMult);

            if (IsPerimeterSafe && !Player.IsCutting)
                Player.RestoreShield(Config.MaxShield, Config);

            if (Player.BlockedBySelfTrap && _selfTrapWarnCooldown <= 0f)
            {
                _selfTrapWarnCooldown = 0.75f;
                FrameEvents.Add(new SimEvent
                {
                    Kind = "self_trap_block",
                    Position = Player.VisualPos,
                    Label = "PATH BLOCKED!"
                });
            }

            if (turnedCorner)
                FrameEvents.Add(new SimEvent { Kind = "turn_snap", Position = Player.VisualPos });

            if (abilityActivated)
            {
                FrameEvents.Add(new SimEvent
                {
                    Kind = "clot_pulse",
                    Position = Player.VisualPos,
                    Label = "CLOT PULSE"
                });

                // Phase Dash Mutation: Clot Pulse grants brief intangibility against bolts/Miasma/Bile/Tripwires!
                int phaseRank = GetMutationRank(MutationId.PhaseDash);
                if (phaseRank > 0)
                {
                    PhaseDashTimer = 0.65f + (phaseRank - 1) * 0.30f;
                    FrameEvents.Add(new SimEvent { Kind = "phase_dash", Position = Player.VisualPos, Label = "PHASE DASH!" });
                }

                // Pulse Nova Mutation: Clot Pulse repels nearby viruses & clears projectiles!
                int novaRank = GetMutationRank(MutationId.PulseNova);
                if (novaRank > 0)
                {
                    float novaR = 16f + (novaRank - 1) * 6f;
                    float novaRSq = novaR * novaR;
                    for (int pr = Projectiles.Count - 1; pr >= 0; pr--)
                        if (Vec2.DistanceSquared(Projectiles[pr].Position, Player.VisualPos) <= novaRSq)
                            Projectiles.RemoveAt(pr);
                    for (int v = 0; v < Viruses.Count; v++)
                    {
                        Vec2 away = Viruses[v].Position - Player.VisualPos;
                        if (away.LengthSquared <= novaRSq)
                        {
                            Vec2 dir = away.Normalized();
                            Viruses[v].Velocity = dir * MathF.Max(Viruses[v].Speed * 1.4f, 18f);
                            Viruses[v].ChilledTimer = MathF.Max(Viruses[v].ChilledTimer, 1.4f);
                        }
                    }
                    FrameEvents.Add(new SimEvent { Kind = "bio_reaction", Position = Player.VisualPos, Label = "PULSE NOVA!" });
                }

                // Prism Overdrive Apex Splice: Clot Pulse unleashes 8-way bolt nova, clears nearby bolts & stuns bosses!
                if (HasSplice(ApexSpliceId.PrismOverdrive))
                {
                    for (int s = 0; s < 8; s++)
                    {
                        float a = s * (MathF.PI * 0.25f);
                        Vec2 d = new Vec2(MathF.Cos(a), MathF.Sin(a));
                        PlayerBolts.Add(new PlayerBolt { Position = Player.VisualPos + d * 1.4f, Velocity = d * 54f, FromTurret = false });
                    }
                    for (int pr = Projectiles.Count - 1; pr >= 0; pr--)
                        if (Vec2.DistanceSquared(Projectiles[pr].Position, Player.VisualPos) <= 24f * 24f)
                            Projectiles.RemoveAt(pr);
                    for (int b = 0; b < Bosses.Count; b++)
                        Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 1.2f);
                    FrameEvents.Add(new SimEvent { Kind = "bio_reaction", Position = Player.VisualPos, Label = "PRISM OVERDRIVE!" });
                }

                // Tesla Membrane Apex Splice: Clot Pulse blasts ALL rim Phage crawlers!
                if (HasSplice(ApexSpliceId.TeslaMembrane))
                {
                    for (int p = 0; p < Phages.Count; p++)
                    {
                        Phages[p].Clockwise = !Phages[p].Clockwise;
                        Phages[p].Dir = GridPoint.Opposite(Phages[p].Dir);
                        ArcBolts.Add(new ArcBoltVisual { From = Player.VisualPos, To = Phages[p].VisualPos, LifeTimer = 0.34f });
                    }
                    Score += Phages.Count * 150;
                    FrameEvents.Add(new SimEvent { Kind = "bio_reaction", Position = Player.VisualPos, Label = "TESLA MEMBRANE!" });
                }
            }

            // Bio-Decoy Mutation: launching a cut drops a decoy lure for Hunters & Boss lunges!
            if (Player.IsCutting && !_wasCuttingLastFrame)
            {
                _staticWebChargesLeft = Math.Max(1, GetMutationRank(MutationId.StaticWeb)) + (HasSplice(ApexSpliceId.BastionCore) ? 1 : 0);
                int decoyRank = GetMutationRank(MutationId.BioDecoy);
                if (decoyRank > 0 && _decoyCooldown <= 0f)
                {
                    _decoyCooldown = MathF.Max(3.2f, 7.0f - (decoyRank - 1) * 1.6f);
                    float dLife = 2.4f + (decoyRank - 1) * 0.9f;
                    ActiveDecoy = new BioDecoyEntity { Position = Player.VisualPos, LifeTimer = dLife, MaxLife = dLife };
                    FrameEvents.Add(new SimEvent { Kind = "bionode_pickup", Position = Player.VisualPos, Label = "DECOY!" });
                }
            }
            _wasCuttingLastFrame = Player.IsCutting;

            // Thermal Surge Mutation: cutting in Overdrive/Fever scorches nearby viruses!
            if (_thermalBurnCooldown > 0f) _thermalBurnCooldown = MathF.Max(0f, _thermalBurnCooldown - dt);
            if (thermalRank > 0 && Player.IsCutting && (Player.IsOverdriveActive || IsFeverActive) && _thermalBurnCooldown <= 0f)
            {
                _thermalBurnCooldown = MathF.Max(0.28f, 0.58f - (thermalRank - 1) * 0.12f);
                for (int i = Viruses.Count - 1; i >= 0; i--)
                {
                    if (Vec2.DistanceSquared(Player.VisualPos, Viruses[i].Position) <= 6.5f * 6.5f)
                    {
                        Viruses[i].Hp--;
                        if (Viruses[i].Hp <= 0)
                        {
                            Vec2 vp = Viruses[i].Position;
                            SpawnEnzymeBurst(vp, 2, valueEach: 3);
                            Score += (int)(220 * RewardMultiplier);
                            FrameEvents.Add(new SimEvent { Kind = "virus_excised", Position = vp, Label = "SCORCHED!" });
                            Viruses.RemoveAt(i);
                        }
                    }
                }
            }

            if (cutCompleted)
            {
                if (CheckCutCompletionBodyTunneling(prevTrailCount))
                {
                    if (IsInHitFreeze || Phase != SimPhase.Playing || !Player.IsCutting || Player.TrailCells.Count == 0)
                        return;
                }
                HandleCutCompleted();
                if (Phase != SimPhase.Playing) return;
            }

            if (Player.TryFireAntibodyLaser(dt))
                FireAntibodyLaserBolt(Player.VisualPos);

            // Mirror Nanobot Mythic Core: spectral twin fires purifying bolts from opposite wall!
            if (HasMythic(MythicCoreId.MirrorNanobot))
            {
                _mirrorFireCooldown -= dt;
                if (_mirrorFireCooldown <= 0f)
                {
                    _mirrorFireCooldown = 0.95f;
                    FireAntibodyLaserBolt(MirrorNanobotPos);
                }
            }

            // Cryo-Wake Mutation: cutting trail chills nearby viruses & boss!
            int cryoRank = GetMutationRank(MutationId.CryoWake);
            if (cryoRank > 0 && Player.IsCutting)
            {
                float cryoR = 13f + (cryoRank - 1) * 3.5f;
                float cryoDur = 2.2f + (cryoRank - 1) * 0.8f;
                for (int i = 0; i < Viruses.Count; i++)
                {
                    if (Vec2.DistanceSquared(Player.VisualPos, Viruses[i].Position) <= cryoR * cryoR)
                        Viruses[i].ChilledTimer = MathF.Max(Viruses[i].ChilledTimer, cryoDur);
                }
                float bossR = 16f + (cryoRank - 1) * 3.5f;
                for (int b = 0; b < Bosses.Count; b++)
                {
                    if (Vec2.DistanceSquared(Player.VisualPos, Bosses[b].Position) <= bossR * bossR)
                        Bosses[b].ChilledTimer = MathF.Max(Bosses[b].ChilledTimer, cryoDur);
                }
            }

            // Arc Perimeter Mutation: riding wall zaps nearby Wall Phage crawlers!
            int arcRank = GetMutationRank(MutationId.ArcPerimeter);
            if (arcRank > 0 && !Player.IsCutting)
            {
                _arcZapCooldown -= dt;
                if (_arcZapCooldown <= 0f)
                {
                    for (int p = 0; p < Phages.Count; p++)
                    {
                        if (Vec2.DistanceSquared(Player.VisualPos, Phages[p].VisualPos) <= (14f + (arcRank - 1) * 3f) * (14f + (arcRank - 1) * 3f))
                        {
                            Phages[p].Clockwise = !Phages[p].Clockwise;
                            Phages[p].Dir = GridPoint.Opposite(Phages[p].Dir);
                            ArcBolts.Add(new ArcBoltVisual { From = Player.VisualPos, To = Phages[p].VisualPos, LifeTimer = 0.28f });
                            Score += 120 * arcRank;
                            _arcZapCooldown = MathF.Max(0.75f, 1.65f - (arcRank - 1) * 0.35f);
                            FrameEvents.Add(new SimEvent { Kind = "shield_deflect", Position = Phages[p].VisualPos, Label = "ARC ZAP!" });
                            break;
                        }
                    }
                }
            }

            float enemyDt = IsWitchTimeActive ? dt * 0.38f : dt;

            UpdateOrganGimmick(dt, enemyDt);

            UpdateViralFuse(enemyDt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateTrailChase(enemyDt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            for (int b = 0; b < Bosses.Count; b++)
            {
                UpdateBossEntity(Bosses[b], enemyDt);
                if (IsInHitFreeze || Phase != SimPhase.Playing) return;
            }

            UpdateTripwires(enemyDt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateViruses(enemyDt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateProjectiles(enemyDt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateTurrets(dt);
            UpdatePlayerBolts(dt);
            UpdatePhages(enemyDt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateEnzymeGems(dt);
            UpdateNearMissGraze();

            // Golden Symbiosis Apex Splice: +1 Life per 450 Enzymes earned in a run!
            if (HasSplice(ApexSpliceId.GoldenSymbiosis) && Enzymes >= _symbiosisNextLifeEnzymes)
            {
                _symbiosisNextLifeEnzymes += 450;
                if (Lives < RunMaxLives)
                {
                    Lives++;
                    FrameEvents.Add(new SimEvent { Kind = "life_up", Position = Player.VisualPos, Label = "SYMBIOSIS +1 LIFE!" });
                }
            }

            // Apex Overdrive (Stage 8+ at >=70% clearance): thrilling final push!
            if (StageNumber >= 8 && !_apexOverdriveAnnounced && Board.ClearedPercent >= 70f)
            {
                _apexOverdriveAnnounced = true;
                IsApexOverdriveActive = true;
                FrameEvents.Add(new SimEvent { Kind = "heartbeat_pulse", Position = Boss.Position, Label = "APEX OVERDRIVE!" });
            }

            // Mid-Slide Reinforcement Waves (1 wave Stage 4+, 2 waves Stage 17+ or PhantomSwarm!)
            float nextWaveThreshold = ActiveBlueprint.MidWaveCount >= 2
                ? (_midWavesTriggered == 0 ? 35f : 65f)
                : 50f;
            if (_midWavesTriggered < ActiveBlueprint.MidWaveCount && Board.ClearedPercent >= nextWaveThreshold)
            {
                _midWavesTriggered++;
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    int px = 12 + _rng.Next(Math.Max(1, Board.Width - 24));
                    int py = 12 + _rng.Next(Math.Max(1, Board.Height - 24));
                    if (!Board.IsInfected(px, py)) continue;
                    Vec2 cand = new Vec2(px + 0.5f, py + 0.5f);
                    if (Vec2.DistanceSquared(cand, Player.VisualPos) < 18f * 18f) continue;
                    MidWavePortalPos = cand;
                    MidWaveTelegraphTimer = 1.4f;
                    FrameEvents.Add(new SimEvent { Kind = "gimmick_shift", Position = cand, Label = _midWavesTriggered >= 2 ? "WAVE II!" : "REINFORCEMENT!" });
                    break;
                }
            }
            if (MidWaveTelegraphTimer > 0f)
            {
                MidWaveTelegraphTimer -= dt;
                if (MidWaveTelegraphTimer <= 0f)
                {
                    MidWaveTelegraphTimer = 0f;
                    int waveCap = Math.Min(17, 11 + (ActiveBlueprint.Cycle - 1) * 2);
                    if (Viruses.Count < waveCap)
                    {
                        var kind = StageNumber >= 11 ? VirusKind.PrismWeaver
                            : StageNumber >= 9 ? VirusKind.TrailStalker
                            : StageNumber >= 6 ? VirusKind.PhaseLancer
                            : VirusKind.PhageHunter;
                        var spawned = SpawnVirus(kind, MidWavePortalPos);
                        spawned.IsElite = true;
                        spawned.Radius *= 1.15f;
                        spawned.Speed *= 1.12f;
                        spawned.Velocity = spawned.Velocity.Normalized() * spawned.Speed;
                        spawned.Hp = Math.Max(2, spawned.Hp);
                    }
                    SpawnBioNode((BioNodeType)_rng.Next(6), 0f);
                }
            }

            for (int i = 0; i < BioNodes.Count; i++)
                BioNodes[i].PulsePhase += dt * 3.4f;
            if (ActiveMythicCore != null)
                ActiveMythicCore.PulsePhase += dt * 4.2f;

            float regrowthRate = ((ActiveSetup.Pacts & BioHazardPact.HyperRegrowth) != 0 ? 1.35f : 1.0f)
                * (ActiveBlueprint.HasMutator(StageMutator.BlightRegen) ? 1.30f : 1.0f)
                * Math.Clamp(ActiveBlueprint.DifficultyScale, 0.60f, 1.55f);
            for (int b = 0; b < Bosses.Count; b++)
            {
                if (Bosses[b].Kind == OrganBossKind.VascularLeech)
                {
                    regrowthRate *= 1.35f;
                    break;
                }
            }
            if (Regrowth.Update(enemyDt * regrowthRate, Board, Boss, Config, FrameEvents, IsCryoFrozen))
                Player.SnapToSafePerimeter(Board);

            UpdateTrailThreatTelemetry();
        }

        private void UpdateOrganGimmick(float dt, float enemyDt)
        {
            for (int i = 0; i < Hazards.Count; i++)
                Hazards[i].PulsePhase += dt * 3.4f;

            switch (ActiveBlueprint.Gimmick)
            {
                case OrganGimmick.HeartbeatPulse:
                    if (HeartbeatActiveTimer > 0f)
                        HeartbeatActiveTimer = MathF.Max(0f, HeartbeatActiveTimer - dt);
                    HeartbeatTimer -= dt;
                    if (HeartbeatTimer <= 0f)
                    {
                        HeartbeatTimer = 4.8f;
                        HeartbeatActiveTimer = 1.25f;
                        FrameEvents.Add(new SimEvent
                        {
                            Kind = "heartbeat_pulse",
                            Position = Boss.Position,
                            Label = "PULSE +35%!"
                        });
                    }
                    break;

                case OrganGimmick.ArterialCurrent:
                    CurrentSwapTimer -= dt;
                    if (CurrentSwapTimer <= 0f)
                    {
                        CurrentSwapTimer = 9.0f;
                        CurrentDirX = -CurrentDirX;
                        FrameEvents.Add(new SimEvent
                        {
                            Kind = "gimmick_shift",
                            Position = new Vec2(Board.Width * 0.5f, Board.Height * 0.5f),
                            Label = CurrentDirX > 0 ? "FLOW >>" : "FLOW <<"
                        });
                    }
                    if (!IsCryoFrozen)
                    {
                        float driftV = 3.6f * CurrentDirX * enemyDt;
                        for (int i = 0; i < Viruses.Count; i++)
                        {
                            var v = Viruses[i];
                            Vec2 cand = new Vec2(Math.Clamp(v.Position.X + driftV, 2f, Board.Width - 2f), v.Position.Y);
                            if (Board.IsInfected((int)cand.X, (int)cand.Y))
                                v.Position = cand;
                        }
                        float driftP = 5.5f * CurrentDirX * enemyDt;
                        for (int i = 0; i < Projectiles.Count; i++)
                        {
                            var pr = Projectiles[i];
                            pr.Position = new Vec2(pr.Position.X + driftP, pr.Position.Y);
                        }
                    }
                    break;

                case OrganGimmick.ToxicMiasma:
                    if (!IsCryoFrozen)
                    {
                        for (int i = 0; i < Hazards.Count; i++)
                        {
                            var h = Hazards[i];
                            if (h.Kind != StageHazardKind.MiasmaCloud) continue;
                            MoveAndBounceInInfected(ref h.Position, ref h.Velocity, h.Radius * 0.55f, enemyDt);
                            if (Player.IsCutting && Vec2.DistanceSquared(Player.VisualPos, h.Position) <= h.Radius * h.Radius)
                            {
                                Player.DrainPerimeterShield(18f * dt);
                                Fuse.TrailIndexFloat += 1.6f * dt;
                            }
                        }
                    }
                    break;

                case OrganGimmick.SynapticNodes:
                    if (!IsCryoFrozen && Hazards.Count >= 2 && Tripwires.Count < 2)
                    {
                        var pylon = Hazards[0];
                        pylon.ActionTimer -= enemyDt;
                        if (pylon.ActionTimer <= 0f)
                        {
                            pylon.ActionTimer = 4.8f;
                            var other = Hazards[1];
                            Tripwires.Add(new BossTripwire
                            {
                                Start = pylon.Position,
                                End = other.Position,
                                TelegraphTimer = 1.2f,
                                ActiveTimer = 2.2f
                            });
                            FrameEvents.Add(new SimEvent { Kind = "boss_telegraph", Position = pylon.Position, Label = "SYNAPTIC ARC!" });
                        }
                    }
                    break;

                case OrganGimmick.MutagenVortex:
                    if (!IsCryoFrozen)
                    {
                        for (int i = 0; i < Projectiles.Count; i++)
                        {
                            var pr = Projectiles[i];
                            Vec2 rel = pr.Position - VortexCenter;
                            float len = rel.Length;
                            if (len > 2.5f)
                            {
                                Vec2 tangent = new Vec2(-rel.Y / len, rel.X / len);
                                pr.Velocity += tangent * (16f * enemyDt);
                                float spd = pr.Velocity.Length;
                                if (spd > 28f) pr.Velocity = pr.Velocity.Normalized() * 28f;
                            }
                        }
                        for (int i = 0; i < EnzymeGems.Count; i++)
                        {
                            var g = EnzymeGems[i];
                            if (g.Age < 0.22f)
                            {
                                Vec2 rel = g.Position - VortexCenter;
                                float len = rel.Length;
                                if (len > 1.5f)
                                    g.Position += new Vec2(-rel.Y / len, rel.X / len) * (8f * dt);
                            }
                        }
                    }
                    break;

                case OrganGimmick.MarrowCrystals:
                    if (!IsCryoFrozen && Projectiles.Count < 16)
                    {
                        for (int i = 0; i < Hazards.Count; i++)
                        {
                            var h = Hazards[i];
                            if (h.Kind != StageHazardKind.MarrowCrystal) continue;
                            h.ActionTimer -= enemyDt;
                            if (h.ActionTimer <= 0f)
                            {
                                h.ActionTimer = 6.8f;
                                for (int s = 0; s < 4; s++)
                                {
                                    float a = h.PulsePhase * 0.4f + s * (MathF.PI * 0.5f);
                                    Projectiles.Add(new VirusProjectile
                                    {
                                        Position = h.Position + new Vec2(MathF.Cos(a), MathF.Sin(a)) * 2.4f,
                                        Velocity = new Vec2(MathF.Cos(a), MathF.Sin(a)) * 15f,
                                        FromBoss = false
                                    });
                                }
                                FrameEvents.Add(new SimEvent { Kind = "boss_shot", Position = h.Position });
                            }
                        }
                    }
                    break;

                case OrganGimmick.BileTide:
                    if (!IsCryoFrozen)
                    {
                        if (BileSweep.TelegraphTimer > 0f)
                        {
                            BileSweep.TelegraphTimer = MathF.Max(0f, BileSweep.TelegraphTimer - enemyDt);
                            if (BileSweep.TelegraphTimer <= 0f)
                            {
                                BileSweep.ActiveTimer = 2.6f;
                                FrameEvents.Add(new SimEvent { Kind = "bile_sweep", Position = new Vec2(Board.Width * 0.5f, Board.Height * 0.5f), Label = "BILE TIDE!" });
                            }
                        }
                        else if (BileSweep.ActiveTimer > 0f)
                        {
                            BileSweep.ActiveTimer = MathF.Max(0f, BileSweep.ActiveTimer - enemyDt);
                            // Dissolve exposed Healing cells inside the active acid lane & drain player shield if cutting inside!
                            float centerCoord = BileSweep.IsHorizontal ? BileSweep.BandPos * Board.Height : BileSweep.BandPos * Board.Width;
                            bool insideLane = Player.IsCutting && !IsPhaseDashing &&
                                MathF.Abs((BileSweep.IsHorizontal ? Player.VisualPos.Y : Player.VisualPos.X) - centerCoord) <= BileSweep.HalfWidthCells;
                            if (insideLane)
                                Player.DrainPerimeterShield(22f * dt);

                            if (BileSweep.ActiveTimer <= 0f)
                            {
                                BileSweep.CooldownTimer = 8.5f;
                                bool changed = false;
                                int minC = Math.Max(1, (int)(centerCoord - BileSweep.HalfWidthCells));
                                int maxC = Math.Min((BileSweep.IsHorizontal ? Board.Height : Board.Width) - 2, (int)(centerCoord + BileSweep.HalfWidthCells));
                                for (int step = 0; step < 32; step++)
                                {
                                    int gx = BileSweep.IsHorizontal ? 1 + _rng.Next(Math.Max(1, Board.Width - 2)) : minC + _rng.Next(Math.Max(1, maxC - minC + 1));
                                    int gy = BileSweep.IsHorizontal ? minC + _rng.Next(Math.Max(1, maxC - minC + 1)) : 1 + _rng.Next(Math.Max(1, Board.Height - 2));
                                    if (Board.InBounds(gx, gy) && Board.Get(gx, gy) == CellState.Healing && RegrowthController.TouchesInfected4Way(Board, gx, gy))
                                    {
                                        Board.SetRaw(gx, gy, CellState.Infected);
                                        changed = true;
                                    }
                                }
                                if (changed)
                                {
                                    Board.RecountAndRebuildPerimeter();
                                    Player.SnapToSafePerimeter(Board);
                                }
                            }
                        }
                        else
                        {
                            BileSweep.CooldownTimer -= enemyDt;
                            if (BileSweep.CooldownTimer <= 0f)
                            {
                                BileSweep.IsHorizontal = !BileSweep.IsHorizontal;
                                BileSweep.BandPos = 0.25f + (float)_rng.NextDouble() * 0.50f;
                                BileSweep.TelegraphTimer = 1.6f;
                                FrameEvents.Add(new SimEvent { Kind = "gimmick_shift", Position = new Vec2(Board.Width * 0.5f, Board.Height * 0.5f), Label = "BILE WARNING!" });
                            }
                        }
                    }
                    break;

                case OrganGimmick.OsmoticZones:
                    if (!IsCryoFrozen)
                    {
                        for (int i = 0; i < Hazards.Count; i++)
                        {
                            var h = Hazards[i];
                            if (h.Kind != StageHazardKind.PressureWell) continue;
                            MoveAndBounceInInfected(ref h.Position, ref h.Velocity, h.Radius * 0.45f, enemyDt);
                        }
                    }
                    break;
            }
        }

        private void SpawnEnzymeBurst(Vec2 origin, int count, int valueEach = 3)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float spd = 12f + (float)_rng.NextDouble() * 18f;
                EnzymeGems.Add(new EnzymeGem
                {
                    Position = origin,
                    Velocity = new Vec2(MathF.Cos(a), MathF.Sin(a)) * spd,
                    Value = valueEach
                });
            }
        }

        private void UpdateEnzymeGems(float dt)
        {
            for (int i = EnzymeGems.Count - 1; i >= 0; i--)
            {
                var g = EnzymeGems[i];
                g.Age += dt;

                // Brief radial scatter (0.22s), then snappy magnetic zip straight into Nanobot!
                if (g.Age < 0.22f)
                {
                    g.Position += g.Velocity * dt;
                    g.Velocity *= MathF.Pow(0.20f, dt);
                }
                else
                {
                    Vec2 toPlayer = Player.VisualPos - g.Position;
                    float dist = toPlayer.Length;
                    float pullSpd = 58f + g.Age * 55f;
                    if (dist <= 2.4f || g.Age > 2.5f)
                    {
                        int mult = IsFeverActive ? 2 : 1;
                        Enzymes += Math.Max(1, (int)MathF.Round(g.Value * mult * EnzymeMultiplier));
                        Score += (int)(g.Value * 35 * mult * RewardMultiplier);
                        _gemPitchStep = Math.Min(10, _gemPitchStep + 1);
                        _gemPitchResetTimer = 0.65f;
                        FrameEvents.Add(new SimEvent
                        {
                            Kind = "enzyme_collect",
                            Position = Player.VisualPos,
                            Value = _gemPitchStep
                        });
                        EnzymeGems.RemoveAt(i);
                        continue;
                    }
                    g.Position += toPlayer.Normalized() * (pullSpd * dt);
                }
            }
        }

        private void UpdateNearMissGraze()
        {
            if (!Player.IsCutting || _grazeCooldown > 0f || Player.InvulnerableTimer > 0f) return;

            for (int i = 0; i < Viruses.Count; i++)
            {
                var v = Viruses[i];
                float d = MathF.Sqrt(Vec2.DistanceSquared(Player.VisualPos, v.Position));
                float hitR = GetVirusCollisionRadius(v) + PlayerBodyRadius;
                if (d > hitR + 0.12f && d <= hitR + 4.2f)
                {
                    TriggerGraze(Player.VisualPos);
                    return;
                }
            }

            for (int b = 0; b < Bosses.Count; b++)
            {
                float bd = MathF.Sqrt(Vec2.DistanceSquared(Player.VisualPos, Bosses[b].Position));
                float bossHit = GetBossCollisionRadius(Bosses[b]) + PlayerBodyRadius;
                if (bd > bossHit + 0.25f && bd <= bossHit + 5.0f)
                {
                    TriggerGraze(Player.VisualPos);
                    return;
                }
            }
        }

        private void TriggerGraze(Vec2 pos)
        {
            _grazeCooldown = 0.55f;
            GrazeCount++;
            int pts = (int)((IsFeverActive ? 300 : 150) * RewardMultiplier);
            Score += pts;
            Player.RestoreShield(8f, Config);

            if (HasMutation(MutationId.WitchTimeGraze))
            {
                WitchTimeTimer = MathF.Max(WitchTimeTimer, 1.35f);
                if (HasSplice(ApexSpliceId.ChronoScalpel))
                    Player.GrantHyperScalpel(2.0f);
                FrameEvents.Add(new SimEvent
                {
                    Kind = "witch_time",
                    Position = pos,
                    Value = pts,
                    Label = HasSplice(ApexSpliceId.ChronoScalpel) ? "CHRONO SCALPEL!" : "WITCH-TIME!"
                });
                return;
            }

            FrameEvents.Add(new SimEvent
            {
                Kind = "graze",
                Position = pos,
                Value = pts,
                Label = $"GRAZE +{pts}"
            });
        }

        private void FinishHitFreeze()
        {
            HitFreezeTimer = 0f;
            var info = ActiveKillSpotlight;
            ActiveKillSpotlight = null;
            HasTrailThreat = false;
            TrailChase.Reset();

            if (info != null && info.IsFatalGameOver)
            {
                Board.ClearTrailToInfected(Player.TrailCells);
                Phase = SimPhase.GameOver;
            }
            else
            {
                Player.RespawnOnPerimeter(Board, Config);
                // Push nearby projectiles away from respawn point so respawn is 100% fair
                for (int i = Projectiles.Count - 1; i >= 0; i--)
                {
                    if (Vec2.DistanceSquared(Projectiles[i].Position, Player.VisualPos) <= 22f * 22f)
                        Projectiles.RemoveAt(i);
                }
            }
        }

        private void UpdateTrailThreatTelemetry()
        {
            HasTrailThreat = false;
            ThreatProximityRatio = 0f;
            if (!Player.IsCutting || Player.TrailCells.Count == 0) return;

            float warnRadius = 15f;
            float bestDist = warnRadius;
            Vec2 bestSource = default;
            Vec2 bestTrail = default;

            for (int b = 0; b < Bosses.Count; b++)
                CheckThreatSource(Bosses[b].Position, GetBossCollisionRadius(Bosses[b]), ref bestDist, ref bestSource, ref bestTrail);
            for (int i = 0; i < Viruses.Count; i++)
                CheckThreatSource(Viruses[i].Position, GetVirusCollisionRadius(Viruses[i]), ref bestDist, ref bestSource, ref bestTrail);
            for (int i = 0; i < Projectiles.Count; i++)
                CheckThreatSource(Projectiles[i].Position, GetProjectileCollisionRadius(Projectiles[i]), ref bestDist, ref bestSource, ref bestTrail);

            if (bestDist < warnRadius)
            {
                HasTrailThreat = true;
                ThreatSourcePos = bestSource;
                ThreatTrailPos = bestTrail;
                ThreatProximityRatio = Math.Clamp(1f - (bestDist / warnRadius), 0f, 1f);
            }
        }

        private void CheckThreatSource(Vec2 source, float sourceRadius, ref float bestDist, ref Vec2 bestSource, ref Vec2 bestTrail)
        {
            var trail = Player.TrailCells;
            int stride = Math.Max(1, trail.Count / 28);
            for (int i = 0; i < trail.Count; i += stride)
            {
                Vec2 tp = new Vec2(trail[i].X + 0.5f, trail[i].Y + 0.5f);
                float d = MathF.Sqrt(Vec2.DistanceSquared(source, tp)) - sourceRadius;
                if (d < bestDist)
                {
                    bestDist = MathF.Max(0f, d);
                    bestSource = source;
                    bestTrail = tp;
                }
            }
        }

        private void HandleCutCompleted()
        {
            Fuse.Active = false;
            Fuse.TrailIndexFloat = 0f;
            bool escapedRedChase = TrailChase.Active;
            TrailChase.Reset();
            HasTrailThreat = false;

            _bossSeeds.Clear();
            for (int b = 0; b < Bosses.Count; b++)
                _bossSeeds.Add(new GridPoint((int)Bosses[b].Position.X, (int)Bosses[b].Position.Y));
            if (_bossSeeds.Count > 1)
            {
                GridPoint keepSeed = _solver.SelectLargestBossPocketSeed(Board, _bossSeeds);
                _bossSeeds.Clear();
                _bossSeeds.Add(keepSeed);
            }

            int microRank = GetMutationRank(MutationId.MicroCauterize);
            float baseThreshold = microRank > 0 ? (microRank == 1 ? 11.0f : (microRank == 2 ? 9.5f : 8.0f)) : Config.BaseCauterizeThreshold;
            float fastThreshold = microRank > 0 ? (microRank == 1 ? 8.5f : (microRank == 2 ? 7.5f : 6.5f)) : Config.OverdriveCauterizeThreshold;
            float threshold = IsFeverActive
                ? MathF.Min(10.0f, fastThreshold)
                : Player.IsOverdriveActive
                    ? fastThreshold
                    : baseThreshold;
            bool forceCauterize = Player.HyperScalpelTimer > 0f || (escapedRedChase && HasSplice(ApexSpliceId.PhantomCauterize));

            CutResult cut = _solver.ResolveCut(Board, Player.TrailCells, _bossSeeds, threshold, forceCauterize);
            Player.TrailCells.Clear();
            Player.SnapToSafePerimeter(Board);
            Player.RestoreShield(38f + cut.PercentClaimed * 2.4f, Config);

            // Multi-Boss Isolation Kill: any boss isolated outside the largest pocket is EXCISED!
            for (int b = Bosses.Count - 1; b >= 0; b--)
            {
                if (Bosses.Count <= 1) break;
                var boss = Bosses[b];
                int bx = Math.Clamp((int)boss.Position.X, 0, Board.Width - 1);
                int by = Math.Clamp((int)boss.Position.Y, 0, Board.Height - 1);
                if (!Board.IsInfected(bx, by))
                {
                    Vec2 bossPos = boss.Position;
                    Bosses.RemoveAt(b);
                    if (ActiveBlueprint.TetherFirstTwoBosses)
                        TwinTetherBroken = true;
                    for (int s = 0; s < Bosses.Count; s++)
                    {
                        Bosses[s].StunTimer = MathF.Max(Bosses[s].StunTimer, 3.5f);
                        Bosses[s].Integrity = MathF.Max(0f, Bosses[s].Integrity - 32f);
                    }
                    int bountyRank = GetMutationRank(MutationId.BountyGenome);
                    float bountyMult = bountyRank > 0 ? (1.45f + (bountyRank - 1) * 0.35f) : 1.0f;
                    FeverTimer = MathF.Max(FeverTimer, 6.5f + ActiveSetup.UpgradeFeverLv * 1.0f);
                    Score += (int)(3500 * RewardMultiplier * bountyMult);
                    SpawnEnzymeBurst(bossPos, (int)MathF.Round(10 * bountyMult), valueEach: 3);
                    FrameEvents.Add(new SimEvent
                    {
                        Kind = "twin_sever",
                        Position = bossPos,
                        Value = 3500,
                        Label = ActiveBlueprint.TetherFirstTwoBosses ? "TWIN TETHER SEVERED!" : "BOSS EXCISED!"
                    });
                    FrameEvents.Add(new SimEvent
                    {
                        Kind = "achievement",
                        Position = bossPos,
                        Value = (int)AchievementId.TwinSever
                    });
                }
            }

            // Enclose Organ Gimmick Hazards for signature tactical payoffs!
            bool crystalUpgradeCauterize = false;
            for (int h = Hazards.Count - 1; h >= 0; h--)
            {
                var haz = Hazards[h];
                int hx = Math.Clamp((int)haz.Position.X, 0, Board.Width - 1);
                int hy = Math.Clamp((int)haz.Position.Y, 0, Board.Height - 1);
                if (Board.IsInfected(hx, hy)) continue;

                Hazards.RemoveAt(h);
                switch (haz.Kind)
                {
                    case StageHazardKind.MiasmaCloud:
                        Score += (int)(750 * RewardMultiplier);
                        SpawnEnzymeBurst(haz.Position, 5, valueEach: 3);
                        FrameEvents.Add(new SimEvent { Kind = "hazard_purified", Position = haz.Position, Label = "MIASMA PURIFIED!" });
                        break;

                    case StageHazardKind.SynapticPylon:
                        Turrets.Add(new BioTurretEntity
                        {
                            Cell = new GridPoint(hx, hy),
                            Position = haz.Position,
                            FireCooldown = 0.4f
                        });
                        for (int b = 0; b < Bosses.Count; b++)
                            Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 1.8f);
                        Score += (int)(900 * RewardMultiplier);
                        FrameEvents.Add(new SimEvent { Kind = "hazard_purified", Position = haz.Position, Label = "SYNAPSE HIJACKED!" });
                        break;

                    case StageHazardKind.VolatileCell:
                        for (int p = Projectiles.Count - 1; p >= 0; p--)
                        {
                            if (Vec2.DistanceSquared(Projectiles[p].Position, haz.Position) <= 30f * 30f)
                                Projectiles.RemoveAt(p);
                        }
                        for (int v = Viruses.Count - 1; v >= 0; v--)
                        {
                            if (Vec2.DistanceSquared(Viruses[v].Position, haz.Position) <= 30f * 30f)
                            {
                                SpawnEnzymeBurst(Viruses[v].Position, 3, valueEach: 3);
                                Score += (int)(360 * RewardMultiplier);
                                FrameEvents.Add(new SimEvent { Kind = "virus_excised", Position = Viruses[v].Position, Label = "BLAST!" });
                                Viruses.RemoveAt(v);
                            }
                        }
                        Score += (int)(1000 * RewardMultiplier);
                        FrameEvents.Add(new SimEvent { Kind = "lysosome_bomb", Position = haz.Position, Label = "VOLATILE BLAST!" });
                        break;

                    case StageHazardKind.MarrowCrystal:
                        crystalUpgradeCauterize = true;
                        for (int b = 0; b < Bosses.Count; b++)
                            Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 2.0f);
                        Score += (int)(1200 * RewardMultiplier);
                        SpawnEnzymeBurst(haz.Position, 7, valueEach: 3);
                        FrameEvents.Add(new SimEvent { Kind = "hazard_purified", Position = haz.Position, Label = "CRYSTAL SHATTER!" });
                        break;

                    case StageHazardKind.BileVent:
                        FeverTimer = MathF.Max(FeverTimer, 6.0f + ActiveSetup.UpgradeFeverLv * 0.9f);
                        Score += (int)(1100 * RewardMultiplier);
                        SpawnEnzymeBurst(haz.Position, 6, valueEach: 3);
                        FrameEvents.Add(new SimEvent { Kind = "hazard_purified", Position = haz.Position, Label = "BILE VENT CAPPED!" });
                        break;

                    case StageHazardKind.PressureWell:
                        CryoStasisTimer = MathF.Max(CryoStasisTimer, 2.2f);
                        for (int b = 0; b < Bosses.Count; b++)
                            Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 2.0f);
                        Score += (int)(1250 * RewardMultiplier);
                        SpawnEnzymeBurst(haz.Position, 6, valueEach: 3);
                        FrameEvents.Add(new SimEvent { Kind = "hazard_purified", Position = haz.Position, Label = "OSMOTIC SURGE!" });
                        break;
                }
            }

            if (crystalUpgradeCauterize && !cut.IsCauterized)
            {
                cut.IsCauterized = true;
                for (int c = 0; c < cut.ClaimedCells.Count; c++)
                {
                    GridPoint cp = cut.ClaimedCells[c];
                    if (Board.InBounds(cp) && Board.Get(cp) == CellState.Healing)
                        Board.SetRaw(cp, CellState.Cauterized);
                }
                Board.RecountAndRebuildPerimeter();
            }

            int excised = 0;
            int speciesMask = 0;
            int distinctSpecies = 0;
            for (int i = Viruses.Count - 1; i >= 0; i--)
            {
                var v = Viruses[i];
                int vx = Math.Clamp((int)v.Position.X, 0, Board.Width - 1);
                int vy = Math.Clamp((int)v.Position.Y, 0, Board.Height - 1);
                if (!Board.IsInfected(vx, vy))
                {
                    excised++;
                    int bit = 1 << (int)v.Kind;
                    if ((speciesMask & bit) == 0)
                    {
                        speciesMask |= bit;
                        distinctSpecies++;
                    }
                    int gems = v.Kind switch
                    {
                        VirusKind.MitosisBlob => 4,
                        VirusKind.CarapaceCoccus => 5,
                        VirusKind.BroodCarrier => 6,
                        VirusKind.LeechDrainer => 5,
                        VirusKind.VortexMaw => 5,
                        VirusKind.TrailStalker => 4,
                        VirusKind.PrismWeaver => 5,
                        _ => 3
                    } * (v.IsElite ? 2 : 1);
                    int bountyRankV = GetMutationRank(MutationId.BountyGenome);
                    float eliteBountyMult = (v.IsElite && bountyRankV > 0) ? (1.45f + (bountyRankV - 1) * 0.35f) : 1.0f;
                    SpawnEnzymeBurst(v.Position, gems, valueEach: 3);
                    int magnetRank = GetMutationRank(MutationId.BioMagnet);
                    float magnetMult = magnetRank > 0 ? (1.30f + (magnetRank - 1) * 0.20f) : 1.0f;
                    float trapMult = RewardMultiplier * magnetMult * (v.IsElite ? 2.5f : 1.0f) * eliteBountyMult;
                    Score += (int)(gems * 140 * trapMult);
                    if (v.IsElite && bountyRankV > 0)
                        FeverTimer = MathF.Max(FeverTimer, FeverTimer + 1.8f);
                    int leechShdRank = GetMutationRank(MutationId.LeechShield);
                    if (leechShdRank > 0)
                        Player.RestoreShield(25f + (leechShdRank - 1) * 15f, Config);
                    if (v.Kind == VirusKind.LeechDrainer)
                        Player.RestoreShield(30f, Config);
                    if (v.Kind == VirusKind.CarapaceCoccus)
                    {
                        for (int pr = Projectiles.Count - 1; pr >= 0; pr--)
                            if (Vec2.DistanceSquared(Projectiles[pr].Position, v.Position) <= 22f * 22f)
                                Projectiles.RemoveAt(pr);
                    }
                    TriggerChainLysis(v.Position);
                    FrameEvents.Add(new SimEvent
                    {
                        Kind = "virus_excised",
                        Position = v.Position,
                        Value = gems * 3,
                        Label = v.IsElite ? "ELITE POPPED!" : (v.Kind == VirusKind.BroodCarrier ? "BROOD PURGE!" : (v.Kind == VirusKind.LeechDrainer ? "SIPHON BROKEN!" : "POPPED!"))
                    });
                    Viruses.RemoveAt(i);
                }
            }
            cut.ExcisedViruses = excised;

            // Multi-Species Bio-Reaction when 2+ distinct virus species are excised in one cut!
            if (distinctSpecies >= 2)
            {
                string reactionName = (speciesMask & (1 << (int)VirusKind.Spitter)) != 0
                    ? "LYTIC CASCADE!"
                    : (speciesMask & (1 << (int)VirusKind.MitosisBlob)) != 0
                        ? "ANTIBODY NOVA!"
                        : "THERMAL PURGE!";
                cut.BioReactionName = reactionName;
                Score += (int)(1200 * RewardMultiplier);
                Enzymes += Math.Max(1, (int)MathF.Round(12 * EnzymeMultiplier));
                FeverTimer = MathF.Max(FeverTimer, 6.5f + ActiveSetup.UpgradeFeverLv * 0.9f);
                for (int i = Projectiles.Count - 1; i >= 0; i--)
                {
                    if (Vec2.DistanceSquared(Projectiles[i].Position, cut.CenterOfMass) <= 44f * 44f)
                        Projectiles.RemoveAt(i);
                }
                FrameEvents.Add(new SimEvent
                {
                    Kind = "bio_reaction",
                    Position = cut.CenterOfMass,
                    Value = distinctSpecies,
                    Label = $"BIO-REACTION: {reactionName}"
                });
                FrameEvents.Add(new SimEvent
                {
                    Kind = "achievement",
                    Position = cut.CenterOfMass,
                    Value = (int)AchievementId.BioReactionMaster
                });
            }

            // Volatile Seam Mutation: closing any cut blasts nearby enemy projectiles!
            int seamRank = GetMutationRank(MutationId.VolatileSeam);
            if (seamRank > 0)
            {
                float blastR = (cut.IsCauterized ? 44f : 26f) + (seamRank - 1) * 10f;
                for (int i = Projectiles.Count - 1; i >= 0; i--)
                {
                    if (Vec2.DistanceSquared(Projectiles[i].Position, cut.CenterOfMass) <= blastR * blastR)
                        Projectiles.RemoveAt(i);
                }
            }

            // Nano Swarm Mutation: completed cuts launch homing drone bolts at threats!
            int swarmRank = GetMutationRank(MutationId.NanoSwarm);
            if (swarmRank > 0)
            {
                int drones = 2 * swarmRank * (HasSplice(ApexSpliceId.SwarmSingularity) ? 2 : 1);
                for (int d = 0; d < drones; d++)
                {
                    Vec2 target = Bosses[d % Bosses.Count].Position;
                    if (Viruses.Count > 0)
                        target = Viruses[d % Viruses.Count].Position;
                    Vec2 dir = (target - Player.VisualPos).Normalized();
                    PlayerBolts.Add(new PlayerBolt { Position = Player.VisualPos + dir * 1.4f, Velocity = dir * 56f, FromTurret = true });
                }
            }

            // Absolute Zero Shatter Apex Splice: Cauterized cuts shatter ALL chilled minor viruses!
            if (cut.IsCauterized && HasSplice(ApexSpliceId.AbsoluteZeroShatter))
            {
                int shattered = 0;
                for (int i = Viruses.Count - 1; i >= 0; i--)
                {
                    if (Viruses[i].ChilledTimer > 0f || IsCryoFrozen)
                    {
                        SpawnEnzymeBurst(Viruses[i].Position, 3, valueEach: 3);
                        Score += (int)(320 * RewardMultiplier);
                        FrameEvents.Add(new SimEvent { Kind = "virus_excised", Position = Viruses[i].Position, Label = "SHATTER!" });
                        Viruses.RemoveAt(i);
                        shattered++;
                    }
                }
                if (shattered > 0)
                {
                    FrameEvents.Add(new SimEvent { Kind = "bio_reaction", Position = cut.CenterOfMass, Label = $"ZERO SHATTER x{shattered}!" });
                }
            }

            // Singularity Pulse Mythic Core: >=12% cuts vacuum nearby viruses inward & stun!
            if (cut.PercentClaimed >= 12f && HasMythic(MythicCoreId.SingularityPulse))
            {
                for (int i = 0; i < Viruses.Count; i++)
                {
                    var v = Viruses[i];
                    Vec2 toCenter = cut.CenterOfMass - v.Position;
                    if (toCenter.LengthSquared <= 36f * 36f)
                    {
                        v.ChilledTimer = MathF.Max(v.ChilledTimer, 2.5f);
                        v.Velocity = toCenter.Normalized() * 6f;
                    }
                }
                Boss.StunTimer = MathF.Max(Boss.StunTimer, 1.4f);
            }

            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var pr = Projectiles[i];
                int px = Math.Clamp((int)pr.Position.X, 0, Board.Width - 1);
                int py = Math.Clamp((int)pr.Position.Y, 0, Board.Height - 1);
                if (!Board.IsInfected(px, py))
                    Projectiles.RemoveAt(i);
            }

            for (int i = BioNodes.Count - 1; i >= 0; i--)
            {
                var node = BioNodes[i];
                if (!Board.IsInfected(node.Cell))
                {
                    cut.CollectedNodes.Add(node.Type);
                    ApplyBioNode(node);
                    BioNodes.RemoveAt(i);
                }
            }

            // Collect rare golden Mythic Bio-Core if enclosed!
            if (ActiveMythicCore != null && !Board.IsInfected(ActiveMythicCore.Cell))
            {
                var core = ActiveMythicCore;
                ActiveMythicCore = null;
                ActiveMythicCores.Add(core.Id);
                Score += (int)(2000 * RewardMultiplier);
                SpawnEnzymeBurst(core.Position, 8, valueEach: 3);
                FrameEvents.Add(new SimEvent
                {
                    Kind = "mythic_core",
                    Position = core.Position,
                    Value = (int)core.Id,
                    Label = $"MYTHIC: {RoguelikeCatalog.MythicTitle(core.Id)}!"
                });
                FrameEvents.Add(new SimEvent
                {
                    Kind = "achievement",
                    Position = core.Position,
                    Value = (int)AchievementId.MythicCoreClaimed
                });
            }

            ComboChain = ComboTimer > 0f ? ComboChain + 1 : 1;
            ComboTimer = 7.2f;

            // Trigger IMMUNE FEVER on 3+ Combo (2+ with Enzyme Siphon) OR >=20% Mega Slice!
            int feverComboNeed = HasMutation(MutationId.EnzymeSiphon) ? 2 : 3;
            float feverDur = 6.5f + ActiveSetup.UpgradeFeverLv * 1.0f + (HasSplice(ApexSpliceId.GoldenSymbiosis) ? 4.0f : 0f);
            bool triggeredFever = false;
            if ((ComboChain >= feverComboNeed || cut.PercentClaimed >= 20f) && FeverTimer < feverDur * 0.7f)
            {
                FeverTimer = feverDur;
                triggeredFever = true;
            }

            int basePts = (int)MathF.Round(cut.PercentClaimed * 125f);
            float cautMult = cut.IsCauterized
                ? ((ActiveSetup.Pacts & BioHazardPact.FragileFilament) != 0 ? 2.40f : 1.85f)
                : 1.0f;
            float comboMult = 1f + (ComboChain - 1) * 0.25f;
            float feverMult = IsFeverActive ? 2.0f : 1.0f;
            float heartbeatMult = (ActiveBlueprint.Gimmick == OrganGimmick.HeartbeatPulse && IsHeartbeatSurge) ? 1.35f : 1.0f;
            float osmoticMult = ActiveBlueprint.Gimmick == OrganGimmick.OsmoticZones && IsCryoFrozen ? 1.50f : 1.0f;
            float reaperEnzMult = (HasMutation(MutationId.ReaperEdge) && cut.PercentClaimed >= 22f) ? 1.40f : 1.0f;
            Score += (int)(basePts * cautMult * comboMult * feverMult * heartbeatMult * osmoticMult * RewardMultiplier);
            Enzymes += Math.Max(1, (int)MathF.Round(cut.PercentClaimed * (cut.IsCauterized ? 1.0f : 0.4f) * EnzymeMultiplier * reaperEnzMult));
            LastCut = cut;

            if (escapedRedChase)
            {
                int backfireRank = GetMutationRank(MutationId.BackfireFuse);
                int baseBonus = backfireRank > 0 ? 1000 : 500;
                int bonus = (int)(baseBonus * RewardMultiplier);
                Score += bonus;
                FeverTimer = MathF.Max(FeverTimer, backfireRank > 0 ? 3.5f : 2.5f);
                if (backfireRank > 0)
                {
                    float stunDur = 1.4f + (backfireRank - 1) * 0.6f;
                    for (int b = 0; b < Bosses.Count; b++)
                        Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, stunDur);
                    for (int v = 0; v < Viruses.Count; v++)
                        Viruses[v].ChilledTimer = MathF.Max(Viruses[v].ChilledTimer, 2.2f);
                }
                FrameEvents.Add(new SimEvent
                {
                    Kind = "narrow_escape",
                    Position = Player.VisualPos,
                    Value = baseBonus,
                    Label = backfireRank > 0 ? $"BACKFIRE! +{baseBonus}" : "NARROW ESCAPE! +500"
                });
            }

            if (cut.PercentClaimed >= 40f)
            {
                FrameEvents.Add(new SimEvent
                {
                    Kind = "achievement",
                    Position = cut.CenterOfMass,
                    Value = (int)AchievementId.Surgical40
                });
            }

            if (cut.IsCauterized)
            {
                _cauterizedCutsThisStage++;
                int reaperRank = GetMutationRank(MutationId.ReaperEdge);
                bool solar = HasSplice(ApexSpliceId.SolarScalpel);
                float bossDmgMult = (solar && cut.PercentClaimed >= 18f)
                    ? 2.4f
                    : (reaperRank > 0 && cut.PercentClaimed >= 22f)
                        ? (2.0f + (reaperRank - 1) * 0.5f)
                        : 1.0f;
                float extraStun = (solar && cut.PercentClaimed >= 18f) ? 1.0f : 0f;
                for (int b = 0; b < Bosses.Count; b++)
                {
                    Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 2.4f + extraStun);
                    Bosses[b].SquishTimer = 0.45f;
                    Bosses[b].Integrity = MathF.Max(0f, Bosses[b].Integrity - cut.PercentClaimed * 1.15f * bossDmgMult);
                }
                int stemRank = GetMutationRank(MutationId.StemRepair);
                if (stemRank > 0)
                    Player.RestoreShield(30f + (stemRank - 1) * 15f, Config);
                if (HasSplice(ApexSpliceId.ImmortalShell) && (_cauterizedCutsThisStage % 2) == 0)
                {
                    Player.GrantClotAegis();
                    Player.RestoreShield(20f, Config);
                    FrameEvents.Add(new SimEvent { Kind = "bionode_pickup", Position = Player.VisualPos, Label = "IMMORTAL SHELL!" });
                }
                Regrowth.Cancel(Board);

                // Boss pinata enzyme burst + slice gem shower!
                SpawnEnzymeBurst(Boss.Position, 5, valueEach: 3);
                SpawnEnzymeBurst(cut.CenterOfMass, 4, valueEach: 2);

                for (int i = Projectiles.Count - 1; i >= 0; i--)
                {
                    if (Vec2.DistanceSquared(Projectiles[i].Position, cut.CenterOfMass) <= 38f * 38f)
                        Projectiles.RemoveAt(i);
                }

                string cautTag = cut.PercentClaimed >= 20f
                    ? $"+{cut.PercentClaimed:0}% MEGA!"
                    : $"+{cut.PercentClaimed:0}% SEALED!";

                FrameEvents.Add(new SimEvent
                {
                    Kind = "cauterize_cut",
                    Position = cut.CenterOfMass,
                    Value = cut.PercentClaimed,
                    Flag = true,
                    Label = cautTag
                });

                if (triggeredFever)
                {
                    FrameEvents.Add(new SimEvent
                    {
                        Kind = "fever_start",
                        Position = Player.VisualPos,
                        Label = "FEVER x2!"
                    });
                }
            }
            else
            {
                if (cut.PercentClaimed >= 4f)
                    SpawnEnzymeBurst(cut.CenterOfMass, 2, valueEach: 2);

                FrameEvents.Add(new SimEvent
                {
                    Kind = "healing_cut",
                    Position = cut.CenterOfMass,
                    Value = cut.PercentClaimed,
                    Flag = false,
                    Label = ComboChain >= 2 ? $"+{cut.PercentClaimed:0}% x{ComboChain}" : $"+{cut.PercentClaimed:0}%"
                });

                if (triggeredFever)
                {
                    FrameEvents.Add(new SimEvent
                    {
                        Kind = "fever_start",
                        Position = Player.VisualPos,
                        Label = "FEVER x2!"
                    });
                }
            }

            float clearTarget = ActiveBlueprint.ClearTargetPercent > 0f ? ActiveBlueprint.ClearTargetPercent : Config.ClearTargetPercent;
            if (Board.ClearedPercent >= clearTarget)
            {
                int bonus = (int)((Board.ClearedPercent - clearTarget) * 500f);
                Score += (int)((2500 + Math.Max(0, bonus)) * RewardMultiplier);
                Enzymes += Math.Max(1, (int)MathF.Round((25 + StageNumber * 6) * EnzymeMultiplier));

                // Stage-Clear Dissolve Fountain: vaporize remaining viruses & ALL bosses into golden Enzymes!
                for (int i = 0; i < Viruses.Count; i++)
                    SpawnEnzymeBurst(Viruses[i].Position, 2, valueEach: 2);
                for (int b = 0; b < Bosses.Count; b++)
                    SpawnEnzymeBurst(Bosses[b].Position, 8, valueEach: 3);
                Viruses.Clear();
                Hazards.Clear();
                Projectiles.Clear();
                Tripwires.Clear();

                Phase = SimPhase.StageClear;
                FrameEvents.Add(new SimEvent
                {
                    Kind = "stage_clear",
                    Position = cut.CenterOfMass,
                    Value = Board.ClearedPercent,
                    Label = Board.ClearedPercent >= 90f ? "S-RANK STERILIZED!" : "SECTOR PURIFIED!"
                });
                FrameEvents.Add(new SimEvent { Kind = "achievement", Position = cut.CenterOfMass, Value = (int)AchievementId.FirstPurify });
                if (!TookHitThisStage)
                {
                    FrameEvents.Add(new SimEvent { Kind = "achievement", Position = cut.CenterOfMass, Value = (int)AchievementId.UntouchedOrgan });
                    if (HasMutation(MutationId.StemRepair) && Lives < RunMaxLives)
                    {
                        Lives++;
                        FrameEvents.Add(new SimEvent { Kind = "life_up", Position = Player.VisualPos, Label = "STEM REPAIR +1 HP!" });
                    }
                }
                if (ActiveSetup.IsDailyOutbreak)
                    FrameEvents.Add(new SimEvent { Kind = "achievement", Position = cut.CenterOfMass, Value = (int)AchievementId.DailyChampion });
            }
        }

        public void GrantCryoStasis(float seconds) => CryoStasisTimer = seconds;

#if DEBUG
        public void SetLivesForPreview(int lives) => Lives = Math.Clamp(lives, 1, Math.Max(lives, RunMaxLives));
#endif

        private void ApplyBioNode(BioNodeEntity node)
        {
            string label = node.Type switch
            {
                BioNodeType.CryoStasis => "CRYO-STASIS!",
                BioNodeType.HyperScalpel => "HYPER-SCALPEL!",
                BioNodeType.ClotAegis => "CLOT-AEGIS!",
                BioNodeType.AntibodyLaser => "ANTIBODY LASER!",
                BioNodeType.LysosomeBomb => "LYSOSOME PURGE!",
                BioNodeType.BioTurret => "BIO-TURRET DEPLOYED!",
                BioNodeType.VitalCell => Lives < RunMaxLives ? "+1 LIFE!" : "MAX HP BONUS!",
                _ => "BIO-NODE!"
            };

            switch (node.Type)
            {
                case BioNodeType.CryoStasis:
                    CryoStasisTimer = MathF.Max(CryoStasisTimer, 5.5f);
                    break;
                case BioNodeType.HyperScalpel:
                    Player.GrantHyperScalpel(7.5f);
                    break;
                case BioNodeType.ClotAegis:
                    Player.GrantClotAegis();
                    break;
                case BioNodeType.AntibodyLaser:
                    Player.GrantAntibodyLaser(9.0f);
                    break;
                case BioNodeType.LysosomeBomb:
                    TriggerLysosomeBomb();
                    break;
                case BioNodeType.BioTurret:
                    Turrets.Add(new BioTurretEntity
                    {
                        Cell = node.Cell,
                        Position = node.Position,
                        FireCooldown = 0.4f
                    });
                    break;
                case BioNodeType.VitalCell:
                    if (Lives < RunMaxLives)
                    {
                        Lives++;
                        _lifePickupsThisStage++;
                        Player.RestoreShield(40f, Config);
                    }
                    else
                    {
                        Score += (int)(1000 * RewardMultiplier);
                        Enzymes += 10;
                        Player.RestoreShield(Config.MaxShield, Config);
                    }
                    break;
            }

            Score += 650;
            FrameEvents.Add(new SimEvent
            {
                Kind = node.Type == BioNodeType.LysosomeBomb
                    ? "lysosome_bomb"
                    : node.Type == BioNodeType.VitalCell
                        ? "life_up"
                        : "bionode_pickup",
                Position = node.Position,
                Value = (int)node.Type + 1,
                Label = label
            });
        }

        private void TriggerLysosomeBomb()
        {
            int popped = Viruses.Count;
            for (int i = 0; i < Viruses.Count; i++)
            {
                FrameEvents.Add(new SimEvent
                {
                    Kind = "virus_excised",
                    Position = Viruses[i].Position,
                    Value = 6
                });
            }
            Viruses.Clear();
            Projectiles.Clear();
            Enzymes += popped * 6;
            Score += popped * 250;
            for (int b = 0; b < Bosses.Count; b++)
            {
                Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 2.8f);
                Bosses[b].Integrity = MathF.Max(0f, Bosses[b].Integrity - 18f);
            }
            Regrowth.Cancel(Board);
        }

        private void FireAntibodyLaserBolt(Vec2 origin)
        {
            Vec2 target = Boss.Position;
            float bestDistSq = Vec2.DistanceSquared(origin, Boss.Position);

            for (int b = 1; b < Bosses.Count; b++)
            {
                float td = Vec2.DistanceSquared(origin, Bosses[b].Position);
                if (td < bestDistSq)
                {
                    bestDistSq = td;
                    target = Bosses[b].Position;
                }
            }

            for (int i = 0; i < Viruses.Count; i++)
            {
                float dSq = Vec2.DistanceSquared(origin, Viruses[i].Position);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    target = Viruses[i].Position;
                }
            }

            Vec2 dir = (target - origin).Normalized();
            PlayerBolts.Add(new PlayerBolt
            {
                Position = origin + dir * 1.4f,
                Velocity = dir * 56f,
                FromTurret = false
            });
            FrameEvents.Add(new SimEvent { Kind = "laser_shot", Position = origin });
        }

        private void UpdateTurrets(float dt)
        {
            int ampRank = GetMutationRank(MutationId.TurretAmplifier);
            float arsenalRateMult = MathF.Max(0.35f, 1.0f / (1.0f + OverclockArsenal * 0.18f));
            for (int i = 0; i < Turrets.Count; i++)
            {
                var t = Turrets[i];
                t.PulsePhase += dt * 3.8f;

                Vec2 target = Boss.Position;
                float bestDistSq = Vec2.DistanceSquared(t.Position, Boss.Position);
                for (int v = 0; v < Viruses.Count; v++)
                {
                    float dSq = Vec2.DistanceSquared(t.Position, Viruses[v].Position);
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        target = Viruses[v].Position;
                    }
                }

                Vec2 dir = (target - t.Position).Normalized();
                t.AimAngle = MathF.Atan2(dir.Y, dir.X);

                t.FireCooldown -= dt;
                if (t.FireCooldown <= 0f)
                {
                    t.FireCooldown = (ampRank > 0 ? MathF.Max(0.55f, 0.88f - (ampRank - 1) * 0.12f) : 1.45f) * arsenalRateMult;
                    int bolts = ampRank >= 3 ? 4 : (ampRank == 2 ? 3 : (ampRank == 1 ? 2 : 1));
                    for (int b = 0; b < bolts; b++)
                    {
                        float spread = bolts == 1 ? 0f : (b - (bolts - 1) * 0.5f) * 0.14f;
                        float a = t.AimAngle + spread;
                        Vec2 d2 = new Vec2(MathF.Cos(a), MathF.Sin(a));
                        PlayerBolts.Add(new PlayerBolt
                        {
                            Position = t.Position + d2 * 1.5f,
                            Velocity = d2 * 48f,
                            FromTurret = true
                        });
                    }
                    FrameEvents.Add(new SimEvent { Kind = "turret_fire", Position = t.Position });
                }
            }
        }

        private void TriggerChainLysis(Vec2 origin)
        {
            if (!HasMutation(MutationId.ChainLysis)) return;
            for (int j = Viruses.Count - 1; j >= 0; j--)
            {
                var other = Viruses[j];
                if (Vec2.DistanceSquared(origin, other.Position) <= 16f * 16f)
                {
                    other.ChilledTimer = MathF.Max(other.ChilledTimer, 2.2f);
                    other.Hp--;
                    if (other.Hp <= 0)
                    {
                        SpawnEnzymeBurst(other.Position, 2, valueEach: 3);
                        Score += (int)(220 * RewardMultiplier);
                        FrameEvents.Add(new SimEvent { Kind = "virus_excised", Position = other.Position, Label = "LYSIS!" });
                        Viruses.RemoveAt(j);
                    }
                }
            }
            for (int p = Projectiles.Count - 1; p >= 0; p--)
            {
                if (Vec2.DistanceSquared(origin, Projectiles[p].Position) <= 16f * 16f)
                    Projectiles.RemoveAt(p);
            }
            if (HasSplice(ApexSpliceId.CytokineStorm))
            {
                for (int s = 0; s < 2; s++)
                {
                    Vec2 target = Bosses[s % Bosses.Count].Position;
                    float bestD = float.MaxValue;
                    for (int v = 0; v < Viruses.Count; v++)
                    {
                        float dSq = Vec2.DistanceSquared(origin, Viruses[v].Position);
                        if (dSq > 1f && dSq < bestD) { bestD = dSq; target = Viruses[v].Position; }
                    }
                    Vec2 d = (target - origin).Normalized();
                    PlayerBolts.Add(new PlayerBolt { Position = origin + d * 1.2f, Velocity = d * 54f, FromTurret = true });
                }
            }
        }

        private void UpdatePlayerBolts(float dt)
        {
            for (int i = PlayerBolts.Count - 1; i >= 0; i--)
            {
                var b = PlayerBolts[i];
                b.LifeTimer -= dt;
                b.Position += b.Velocity * dt;

                if (b.LifeTimer <= 0f || b.Position.X < 0f || b.Position.Y < 0f ||
                    b.Position.X >= Board.Width || b.Position.Y >= Board.Height)
                {
                    PlayerBolts.RemoveAt(i);
                    continue;
                }

                bool consumed = false;
                for (int v = Viruses.Count - 1; v >= 0; v--)
                {
                    var virus = Viruses[v];
                    float r = GetVirusCollisionRadius(virus) + b.Radius;
                    if (Vec2.DistanceSquared(b.Position, virus.Position) <= r * r)
                    {
                        virus.Hp--;
                        consumed = true;
                        if (virus.Hp <= 0)
                        {
                            Vec2 vPos = virus.Position;
                            Enzymes += 6;
                            Score += 280;
                            FrameEvents.Add(new SimEvent
                            {
                                Kind = "virus_excised",
                                Position = vPos,
                                Value = 6
                            });
                            Viruses.RemoveAt(v);
                            TriggerChainLysis(vPos);
                        }
                        break;
                    }
                }
                if (consumed)
                {
                    PlayerBolts.RemoveAt(i);
                    continue;
                }

                for (int p = Projectiles.Count - 1; p >= 0; p--)
                {
                    float r = Projectiles[p].Radius + b.Radius + 0.5f;
                    if (Vec2.DistanceSquared(b.Position, Projectiles[p].Position) <= r * r)
                    {
                        Projectiles.RemoveAt(p);
                        consumed = true;
                        break;
                    }
                }
                if (consumed)
                {
                    PlayerBolts.RemoveAt(i);
                    continue;
                }

                for (int bs = 0; bs < Bosses.Count; bs++)
                {
                    float br = GetBossCollisionRadius(Bosses[bs]) + b.Radius;
                    if (Vec2.DistanceSquared(b.Position, Bosses[bs].Position) <= br * br)
                    {
                        Bosses[bs].StunTimer = MathF.Max(Bosses[bs].StunTimer, 0.35f);
                        Bosses[bs].Integrity = MathF.Max(0f, Bosses[bs].Integrity - 3.5f);
                        Score += 75;
                        PlayerBolts.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        private void UpdateViralFuse(float dt)
        {
            if (!Player.IsCutting || Player.TrailCells.Count == 0)
            {
                Fuse.Active = false;
                Fuse.TrailIndexFloat = 0f;
                return;
            }

            if (!Fuse.Active && Player.IdleWhileCuttingSec >= 1.15f)
            {
                Fuse.Active = true;
                Fuse.TrailIndexFloat = 0f;
                GridPoint p0 = Player.TrailCells[0];
                Fuse.Position = new Vec2(p0.X + 0.5f, p0.Y + 0.5f);
                FrameEvents.Add(new SimEvent { Kind = "fuse_ignite", Position = Fuse.Position, Label = "VIRAL FUSE IGNITED!" });
            }

            if (!Fuse.Active || IsCryoFrozen) return;

            Fuse.TrailIndexFloat += Fuse.SpeedCellsPerSec * dt;
            int idx = (int)Fuse.TrailIndexFloat;
            if (idx >= Player.TrailCells.Count - 1)
            {
                TriggerPlayerDamage(
                    killerName: "VIRAL FUSE",
                    causeSummary: "VIRAL FUSE!",
                    counterTip: "Keep moving mid-cut!",
                    impactPos: Player.VisualPos,
                    killerPos: Fuse.Position,
                    wasTrailSever: true);
                return;
            }

            GridPoint a = Player.TrailCells[idx];
            GridPoint b = Player.TrailCells[idx + 1];
            float frac = Fuse.TrailIndexFloat - idx;
            Fuse.Position = new Vec2(a.X + (b.X - a.X) * frac + 0.5f, a.Y + (b.Y - a.Y) * frac + 0.5f);
        }

        private void UpdateTrailChase(float dt)
        {
            if (!TrailChase.Active) return;

            if (!Player.IsCutting || Player.TrailCells.Count == 0)
            {
                TrailChase.Reset();
                return;
            }

            if (IsCryoFrozen) return;

            TrailChase.HeadIndexFloat += TrailChase.SpeedCellsPerSec * dt;
            int lastIdx = Player.TrailCells.Count - 1;
            if (TrailChase.HeadIndexFloat >= lastIdx)
            {
                string killerName = TrailChase.KillerName;
                string causeSummary = TrailChase.CauseSummary;
                string counterTip = TrailChase.CounterTip;
                Vec2 chasePos = TrailChase.Position;
                TriggerPlayerDamage(
                    killerName: killerName,
                    causeSummary: causeSummary,
                    counterTip: counterTip,
                    impactPos: Player.VisualPos,
                    killerPos: chasePos,
                    wasTrailSever: true);
                return;
            }

            int idx = Math.Clamp((int)TrailChase.HeadIndexFloat, 0, Math.Max(0, lastIdx - 1));
            GridPoint a = Player.TrailCells[idx];
            GridPoint b = Player.TrailCells[Math.Min(lastIdx, idx + 1)];
            float frac = Math.Clamp(TrailChase.HeadIndexFloat - idx, 0f, 1f);
            TrailChase.Position = new Vec2(a.X + (b.X - a.X) * frac + 0.5f, a.Y + (b.Y - a.Y) * frac + 0.5f);
        }

        private void IgniteTrailChase(int hitTrailIndex, Vec2 impactPos, string killerName, string causeSummary, string counterTip, float extraSpeedMult = 1.0f)
        {
            float baseMult = Math.Clamp(1.22f + (StageNumber - 1) * 0.035f, 1.22f, 1.65f);
            if (ActiveBlueprint.HasMutator(StageMutator.CrimsonChase)) baseMult *= 1.20f;
            int backfireRank = GetMutationRank(MutationId.BackfireFuse);
            if (backfireRank > 0) baseMult *= MathF.Max(0.45f, 1.0f - (0.11f + 0.11f * backfireRank));
            for (int i = 0; i < Viruses.Count; i++)
                if (Viruses[i].Kind == VirusKind.LeechDrainer && Viruses[i].IsSiphoning) { baseMult *= 1.25f; break; }
            float chaseSpeed = Config.CutSpeedCellsPerSec * baseMult * extraSpeedMult;
            if (!TrailChase.Active)
            {
                TrailChase.Active = true;
                TrailChase.StartIndex = hitTrailIndex;
                TrailChase.HeadIndexFloat = hitTrailIndex;
                TrailChase.Position = impactPos;
                TrailChase.OriginPos = impactPos;
                TrailChase.SpeedCellsPerSec = chaseSpeed;
                TrailChase.KillerName = killerName;
                TrailChase.CauseSummary = causeSummary;
                TrailChase.CounterTip = counterTip;
                FrameEvents.Add(new SimEvent
                {
                    Kind = "trail_chase_start",
                    Position = impactPos,
                    Label = "RED CHASE! REACH EDGE!"
                });
            }
            else if (hitTrailIndex > TrailChase.HeadIndexFloat)
            {
                float prevHead = TrailChase.HeadIndexFloat;
                TrailChase.HeadIndexFloat = hitTrailIndex;
                TrailChase.Position = impactPos;
                TrailChase.StartIndex = Math.Min(TrailChase.StartIndex, hitTrailIndex);
                if (hitTrailIndex - prevHead >= 2f)
                {
                    TrailChase.KillerName = killerName;
                    TrailChase.CauseSummary = causeSummary;
                    TrailChase.CounterTip = counterTip;
                    TrailChase.OriginPos = impactPos;
                }
            }
        }

        private void HandleTrailOrPlayerImpact(
            bool hitPlayerBody,
            int hitTrailIndex,
            string killerName,
            string causeSummary,
            string counterTip,
            Vec2 impactPos,
            Vec2 killerPos,
            float extraChaseSpeedMult = 1.0f)
        {
            if (hitPlayerBody)
            {
                TriggerPlayerDamage(
                    killerName: killerName,
                    causeSummary: causeSummary,
                    counterTip: counterTip,
                    impactPos: impactPos,
                    killerPos: killerPos,
                    wasTrailSever: true);
                return;
            }

            if (Player.InvulnerableTimer > 0f) return;

            if (Player.IsCutting && Player.TryConsumeFilamentShield())
            {
                TrailChase.Reset();
                for (int b = 0; b < Bosses.Count; b++)
                    Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 1.0f);
                FrameEvents.Add(new SimEvent
                {
                    Kind = "clot_save",
                    Position = impactPos,
                    Label = "CLOT SHIELD SAVED!"
                });
                return;
            }

            IgniteTrailChase(hitTrailIndex, impactPos, killerName, causeSummary, counterTip, extraChaseSpeedMult);
        }

        private bool CheckCutCompletionBodyTunneling(int prevTrailCount)
        {
            // Fast multi-step cuts can step straight through an enemy's body into the safe wall on one frame.
            // Check ONLY direct body overlap along the newly-traversed cells from THIS frame + final VisualPos.
            var trail = Player.TrailCells;
            int start = Math.Clamp(prevTrailCount, 0, trail.Count);

            for (int b = 0; b < Bosses.Count; b++)
            {
                var boss = Bosses[b];
                float hitR = GetBossCollisionRadius(boss) + PlayerBodyRadius;
                float hitRSq = hitR * hitR;
                if (PointOrNewTrailHits(boss.Position, hitRSq, start, out Vec2 hitPos))
                {
                    string bName = RoguelikeCatalog.BossName(boss.Kind);
                    TriggerPlayerDamage(bName, $"SEVERED: {bName}", "Watch the 3-stage coil & aim line!", hitPos, boss.Position, wasTrailSever: true);
                    return true;
                }
            }

            for (int i = 0; i < Viruses.Count; i++)
            {
                var v = Viruses[i];
                float hitR = GetVirusCollisionRadius(v) + PlayerBodyRadius;
                if (PointOrNewTrailHits(v.Position, hitR * hitR, start, out Vec2 hitPos))
                {
                    string displayName = GetVirusDisplayName(v.Kind);
                    TriggerPlayerDamage(displayName, $"SEVERED: {displayName}", "Protect your active cut trail!", hitPos, v.Position, wasTrailSever: true);
                    return true;
                }

                if (v.Kind == VirusKind.NecroCreeper && v.BodySegments.Count > 1)
                {
                    for (int s = 1; s < v.BodySegments.Count; s++)
                    {
                        float segR = v.Radius * MathF.Max(0.42f, 0.86f - s * 0.12f) + PlayerBodyRadius;
                        if (PointOrNewTrailHits(v.BodySegments[s], segR * segR, start, out Vec2 segHit))
                        {
                            string displayName = GetVirusDisplayName(v.Kind);
                            TriggerPlayerDamage(displayName, $"SEVERED: {displayName}", "Avoid the entire Necro Worm body!", segHit, v.BodySegments[s], wasTrailSever: true);
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private bool PointOrNewTrailHits(Vec2 enemyPos, float hitRSq, int newTrailStart, out Vec2 hitPos)
        {
            if (Vec2.DistanceSquared(enemyPos, Player.VisualPos) <= hitRSq)
            {
                hitPos = Player.VisualPos;
                return true;
            }
            var trail = Player.TrailCells;
            for (int i = newTrailStart; i < trail.Count; i++)
            {
                Vec2 tp = new Vec2(trail[i].X + 0.5f, trail[i].Y + 0.5f);
                if (Vec2.DistanceSquared(enemyPos, tp) <= hitRSq)
                {
                    hitPos = tp;
                    return true;
                }
            }
            hitPos = default;
            return false;
        }

        private bool CheckBossCollision(BossEntity boss)
        {
            if (Player.IsCutting && TryHitTrailOrPlayer(boss.Position, GetBossCollisionRadius(boss), out Vec2 impactPos, out bool hitPlayerBody, out int hitTrailIndex))
            {
                string bName = RoguelikeCatalog.BossName(boss.Kind);
                HandleTrailOrPlayerImpact(
                    hitPlayerBody: hitPlayerBody,
                    hitTrailIndex: hitTrailIndex,
                    killerName: bName,
                    causeSummary: $"SEVERED: {bName}",
                    counterTip: "Watch the 3-stage coil & aim line!",
                    impactPos: impactPos,
                    killerPos: boss.Position);
                return IsInHitFreeze || Phase != SimPhase.Playing;
            }
            return false;
        }

        private bool CheckVirusCollision(VirusEntity v)
        {
            if (!Player.IsCutting) return false;

            if (TryHitTrailOrPlayer(v.Position, GetVirusCollisionRadius(v), out Vec2 impactPos, out bool hitPlayerBody, out int hitTrailIndex))
            {
                string displayName = GetVirusDisplayName(v.Kind);
                HandleTrailOrPlayerImpact(
                    hitPlayerBody: hitPlayerBody,
                    hitTrailIndex: hitTrailIndex,
                    killerName: displayName,
                    causeSummary: $"SEVERED: {displayName}",
                    counterTip: "Protect your active cut trail!",
                    impactPos: impactPos,
                    killerPos: v.Position,
                    extraChaseSpeedMult: v.Kind == VirusKind.TrailStalker ? 1.22f : 1.0f);
                return true;
            }

            if (v.Kind == VirusKind.NecroCreeper && v.BodySegments.Count > 1)
            {
                for (int s = 1; s < v.BodySegments.Count; s++)
                {
                    float segR = v.Radius * MathF.Max(0.42f, 0.86f - s * 0.12f);
                    if (TryHitTrailOrPlayer(v.BodySegments[s], segR, out Vec2 segImpact, out bool segHitBody, out int segTrailIdx))
                    {
                        string displayName = GetVirusDisplayName(v.Kind);
                        HandleTrailOrPlayerImpact(
                            hitPlayerBody: segHitBody,
                            hitTrailIndex: segTrailIdx,
                            killerName: displayName,
                            causeSummary: $"SEVERED: {displayName}",
                            counterTip: "Avoid the entire Necro Worm body!",
                            impactPos: segImpact,
                            killerPos: v.BodySegments[s]);
                        return true;
                    }
                }
            }

            return false;
        }

        private void UpdateBossEntity(BossEntity boss, float dt)
        {
            boss.PulsePhase += dt * (IsBossEnraged ? 5.6f : 4.0f);
            if (boss.PhaseBlinkFlash > 0f)
                boss.PhaseBlinkFlash = MathF.Max(0f, boss.PhaseBlinkFlash - dt * 2.2f);
            if (boss.ChilledTimer > 0f)
                boss.ChilledTimer = MathF.Max(0f, boss.ChilledTimer - dt);
            if (IsCryoFrozen)
            {
                CheckBossCollision(boss);
                return;
            }

            float chillMult = boss.ChilledTimer > 0f ? 0.62f : 1.0f;
            float bdt = dt * chillMult * (IsApexOverdriveActive ? 1.18f : 1.0f);

            if (boss.StunTimer > 0f)
            {
                boss.StunTimer = MathF.Max(0f, boss.StunTimer - dt);
                CheckBossCollision(boss);
                return;
            }

            // Organ-specific signature boss behavior!
            boss.SpecialCooldown -= bdt;
            if (boss.SpecialCooldown <= 0f)
            {
                switch (boss.Kind)
                {
                    case OrganBossKind.AlveolarSpore:
                        boss.SpecialCooldown = IsBossEnraged ? 5.2f : 7.0f;
                        if (Viruses.Count < 9)
                            SpawnVirus(VirusKind.SporeMite, boss.Position + new Vec2(2f, -2f));
                        break;

                    case OrganBossKind.MyelinWeaver:
                        boss.SpecialCooldown = IsBossEnraged ? 4.4f : 5.8f;
                        if (Tripwires.Count < 2)
                        {
                            float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
                            Vec2 dir = new Vec2(MathF.Cos(ang), MathF.Sin(ang));
                            Tripwires.Add(new BossTripwire
                            {
                                Start = boss.Position - dir * 18f,
                                End = boss.Position + dir * 18f,
                                TelegraphTimer = 1.15f,
                                ActiveTimer = 2.6f
                            });
                            FrameEvents.Add(new SimEvent { Kind = "boss_telegraph", Position = boss.Position, Label = "NEURAL TRIPWIRE!" });
                        }
                        break;

                    case OrganBossKind.PrionCrystal:
                        boss.SpecialCooldown = IsBossEnraged ? 4.5f : 6.0f;
                        if (boss.ChilledTimer <= 0f)
                        {
                            // Phase-blink to a distant infected pocket!
                            for (int attempt = 0; attempt < 20; attempt++)
                            {
                                int bx = 12 + _rng.Next(Math.Max(1, Board.Width - 24));
                                int by = 12 + _rng.Next(Math.Max(1, Board.Height - 24));
                                if (!Board.IsInfected(bx, by)) continue;
                                Vec2 cand = new Vec2(bx + 0.5f, by + 0.5f);
                                if (Vec2.DistanceSquared(cand, Player.VisualPos) < 22f * 22f) continue;
                                boss.Position = cand;
                                boss.PhaseBlinkFlash = 1.0f;
                                FrameEvents.Add(new SimEvent { Kind = "boss_telegraph", Position = cand, Label = "PRION BLINK!" });
                                break;
                            }
                        }
                        break;

                    case OrganBossKind.VascularLeech:
                        boss.SpecialCooldown = 4.5f;
                        TryGnawAdjacentHealing(boss.Position);
                        break;

                    case OrganBossKind.HepaticHydra:
                        boss.SpecialCooldown = IsBossEnraged ? 4.2f : 5.6f;
                        TryGnawAdjacentHealing(boss.Position);
                        if (Projectiles.Count < 18)
                        {
                            Vec2 baseDir = (Player.VisualPos - boss.Position).Normalized();
                            float baseA = MathF.Atan2(baseDir.Y, baseDir.X);
                            float spd = 19.5f * Math.Clamp(ActiveBlueprint.DifficultyScale, 0.8f, 1.35f) * (ActiveBlueprint.HasMutator(StageMutator.VolatileSpores) ? 1.25f : 1.0f);
                            for (int f = -2; f <= 2; f++)
                            {
                                float a = baseA + f * 0.22f;
                                Projectiles.Add(new VirusProjectile
                                {
                                    Position = boss.Position + new Vec2(MathF.Cos(a), MathF.Sin(a)) * (boss.Radius * 0.85f),
                                    Velocity = new Vec2(MathF.Cos(a), MathF.Sin(a)) * spd,
                                    FromBoss = true
                                });
                            }
                            FrameEvents.Add(new SimEvent { Kind = "boss_shot", Position = boss.Position, Label = "ACID FAN!" });
                        }
                        break;

                    case OrganBossKind.RenalColossus:
                        boss.SpecialCooldown = IsBossEnraged ? 4.8f : 6.4f;
                        if (Tripwires.Count < 4)
                        {
                            float span = 18f;
                            Tripwires.Add(new BossTripwire
                            {
                                Start = boss.Position - new Vec2(span, 0f),
                                End = boss.Position + new Vec2(span, 0f),
                                TelegraphTimer = 1.25f,
                                ActiveTimer = 2.4f
                            });
                            Tripwires.Add(new BossTripwire
                            {
                                Start = boss.Position - new Vec2(0f, span),
                                End = boss.Position + new Vec2(0f, span),
                                TelegraphTimer = 1.25f,
                                ActiveTimer = 2.4f
                            });
                            FrameEvents.Add(new SimEvent { Kind = "boss_telegraph", Position = boss.Position, Label = "PRISM CROSS!" });
                        }
                        break;

                    default:
                        boss.SpecialCooldown = 6.0f;
                        break;
                }
            }

            if (IsBossEnraged || StageNumber >= 3 || boss.Kind == OrganBossKind.AlveolarSpore)
            {
                boss.SporeBurstCooldown -= bdt;
                if (boss.SporeBurstCooldown <= 0f && Projectiles.Count < 18)
                {
                    boss.SporeBurstCooldown = boss.Kind == OrganBossKind.AlveolarSpore
                        ? (IsBossEnraged ? 3.8f : 5.0f)
                        : (IsBossEnraged ? 4.4f : 6.4f);
                    int shots = boss.Kind == OrganBossKind.AlveolarSpore ? 8 : (IsBossEnraged ? 6 : 4);
                    float baseAng = boss.PulsePhase * 0.5f;
                    float shotSpd = 20f * Math.Clamp(ActiveBlueprint.DifficultyScale, 0.75f, 1.25f);
                    for (int s = 0; s < shots; s++)
                    {
                        float a = baseAng + s * (MathF.PI * 2f / shots);
                        Projectiles.Add(new VirusProjectile
                        {
                            Position = boss.Position + new Vec2(MathF.Cos(a), MathF.Sin(a)) * (boss.Radius * 0.8f),
                            Velocity = new Vec2(MathF.Cos(a), MathF.Sin(a)) * shotSpd,
                            FromBoss = true
                        });
                    }
                    FrameEvents.Add(new SimEvent { Kind = "boss_shot", Position = boss.Position });
                }
            }

            if (boss.LungeTelegraphTimer > 0f)
            {
                boss.LungeTelegraphTimer -= bdt;
                if (boss.LungeTelegraphTimer <= 0f)
                {
                    boss.LungeActiveTimer = 0.72f;
                    boss.Velocity = boss.LungeDir * (boss.BaseSpeed * (IsBossEnraged ? 2.1f : 1.85f));
                    FrameEvents.Add(new SimEvent { Kind = "boss_lunge", Position = boss.Position });
                }
                CheckBossCollision(boss);
                return;
            }

            if (boss.LungeActiveTimer > 0f)
            {
                boss.LungeActiveTimer -= bdt;
                if (boss.LungeActiveTimer <= 0f)
                {
                    boss.Velocity = boss.Velocity.Normalized() * (boss.BaseSpeed * (IsBossEnraged ? 1.15f : 1.0f));
                    boss.LungeCooldown = MathF.Max(2.5f, (4.8f / ActiveBlueprint.DifficultyScale) - MathF.Max(0, StageNumber - 2) * 0.14f);
                }
            }
            else
            {
                boss.LungeCooldown -= bdt;
                if (boss.LungeCooldown <= 0f && Player.IsCutting)
                {
                    boss.LungeTelegraphMax = 0.78f;
                    boss.LungeTelegraphTimer = boss.LungeTelegraphMax;
                    Vec2 lungeTarget = ActiveDecoy != null ? ActiveDecoy.Position : Player.VisualPos;
                    boss.LungeDir = (lungeTarget - boss.Position).Normalized();
                    FrameEvents.Add(new SimEvent { Kind = "boss_telegraph", Position = boss.Position });
                    CheckBossCollision(boss);
                    return;
                }
            }

            if (boss.SquishTimer > 0f)
                boss.SquishTimer = MathF.Max(0f, boss.SquishTimer - dt);

            Vec2 prevVel = boss.Velocity;
            MoveAndBounceInInfected(ref boss.Position, ref boss.Velocity, GetBossCollisionRadius(boss), bdt);
            if (MathF.Sign(prevVel.X) != MathF.Sign(boss.Velocity.X) || MathF.Sign(prevVel.Y) != MathF.Sign(boss.Velocity.Y))
                boss.SquishTimer = 0.24f;

            CheckBossCollision(boss);
        }

        private void UpdateTripwires(float dt)
        {
            for (int i = Tripwires.Count - 1; i >= 0; i--)
            {
                var tw = Tripwires[i];
                if (!IsCryoFrozen)
                {
                    if (tw.TelegraphTimer > 0f)
                    {
                        tw.TelegraphTimer -= dt;
                        continue;
                    }
                    tw.ActiveTimer -= dt;
                    if (tw.ActiveTimer <= 0f)
                    {
                        Tripwires.RemoveAt(i);
                        continue;
                    }
                }
                else if (!tw.IsLive)
                {
                    continue;
                }
                if (Player.IsCutting && !IsPhaseDashing && TryHitSegmentWithTrail(tw.Start, tw.End, 1.15f, out Vec2 hitPt, out bool hitPlayerBody, out int hitTrailIndex))
                {
                    HandleTrailOrPlayerImpact(
                        hitPlayerBody: hitPlayerBody,
                        hitTrailIndex: hitTrailIndex,
                        killerName: "NEURAL TRIPWIRE",
                        causeSummary: "SEVERED: TRIPWIRE",
                        counterTip: "Wait for crackling laser wire to fade!",
                        impactPos: hitPt,
                        killerPos: (tw.Start + tw.End) * 0.5f);
                    return;
                }
            }
        }

        private bool TryHitSegmentWithTrail(Vec2 a, Vec2 b, float radius, out Vec2 hitPt, out bool hitPlayerBody, out int hitTrailIndex)
        {
            float bodyR = radius + PlayerBodyRadius;
            if (PointToSegmentDistSq(Player.VisualPos, a, b) <= bodyR * bodyR)
            {
                hitPt = Player.VisualPos;
                hitPlayerBody = true;
                hitTrailIndex = -1;
                return true;
            }
            float trailR = radius + TrailHalfWidth;
            float trailRSq = trailR * trailR;
            for (int i = Player.TrailCells.Count - 1; i >= 0; i--)
            {
                Vec2 p = new Vec2(Player.TrailCells[i].X + 0.5f, Player.TrailCells[i].Y + 0.5f);
                if (PointToSegmentDistSq(p, a, b) <= trailRSq)
                {
                    hitPt = p;
                    hitPlayerBody = false;
                    hitTrailIndex = i;
                    return true;
                }
            }
            hitPt = default;
            hitPlayerBody = false;
            hitTrailIndex = -1;
            return false;
        }

        private static float PointToSegmentDistSq(Vec2 p, Vec2 a, Vec2 b)
        {
            Vec2 ab = b - a;
            float lenSq = ab.LengthSquared;
            if (lenSq < 0.0001f) return Vec2.DistanceSquared(p, a);
            float t = Math.Clamp(((p.X - a.X) * ab.X + (p.Y - a.Y) * ab.Y) / lenSq, 0f, 1f);
            Vec2 proj = new Vec2(a.X + ab.X * t, a.Y + ab.Y * t);
            return Vec2.DistanceSquared(p, proj);
        }

        private void UpdateViruses(float dt)
        {
            for (int i = Viruses.Count - 1; i >= 0; i--)
            {
                VirusEntity v = Viruses[i];
                v.WobblePhase += dt * 5.2f;
                if (v.ChilledTimer > 0f) v.ChilledTimer = MathF.Max(0f, v.ChilledTimer - dt);
                if (IsCryoFrozen)
                {
                    if (CheckVirusCollision(v)) return;
                    continue;
                }
                float vdt = v.ChilledTimer > 0f ? dt * 0.58f : dt;
                if (ActiveBlueprint.Gimmick == OrganGimmick.HeartbeatPulse && IsHeartbeatSurge)
                    vdt *= 1.22f;
                if (ActiveBlueprint.Gimmick == OrganGimmick.OsmoticZones && IsInsidePressureWell(v.Position))
                    vdt *= 0.60f;
                if (v.ShockRingTimer > 0f)
                    v.ShockRingTimer = MathF.Max(0f, v.ShockRingTimer - dt);

                if (v.LinkVisualTimer > 0f)
                    v.LinkVisualTimer = MathF.Max(0f, v.LinkVisualTimer - dt);
                if (v.GravityPulseTimer > 0f)
                    v.GravityPulseTimer = MathF.Max(0f, v.GravityPulseTimer - dt);

                bool skipMove = false;
                switch (v.Kind)
                {
                    case VirusKind.SporeMite:
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f)
                        {
                            v.ActionTimer = 1.4f + (float)_rng.NextDouble() * 1.4f;
                            float jitter = ((float)_rng.NextDouble() - 0.5f) * 1.4f;
                            float curAng = MathF.Atan2(v.Velocity.Y, v.Velocity.X) + jitter;
                            v.Velocity = new Vec2(MathF.Cos(curAng), MathF.Sin(curAng)) * v.Speed;
                        }
                        break;

                    case VirusKind.PhageHunter:
                        if (v.TelegraphTimer > 0f)
                        {
                            v.TelegraphTimer -= dt;
                            if (v.TelegraphTimer <= 0f)
                            {
                                v.Velocity = v.TargetDir * (v.Speed * 2.05f);
                                v.ActionTimer = 3.4f;
                            }
                            skipMove = true;
                            break;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f && Player.IsCutting && Player.TrailCells.Count > 0)
                        {
                            Vec2 aim;
                            if (ActiveDecoy != null)
                            {
                                aim = ActiveDecoy.Position;
                            }
                            else
                            {
                                GridPoint targetCell = Player.TrailCells[Player.TrailCells.Count / 2];
                                aim = new Vec2(targetCell.X + 0.5f, targetCell.Y + 0.5f);
                            }
                            v.TargetDir = (aim - v.Position).Normalized();
                            v.TelegraphTimer = 0.65f;
                            skipMove = true;
                            break;
                        }
                        float curSpd = v.Velocity.Length;
                        if (curSpd > v.Speed)
                            v.Velocity = v.Velocity.Normalized() * MathF.Max(v.Speed, curSpd - dt * 16f);
                        break;

                    case VirusKind.Spitter:
                        if (v.TelegraphTimer > 0f)
                        {
                            v.TelegraphTimer -= dt;
                            if (v.TelegraphTimer <= 0f)
                            {
                                Vec2 shotDir = (Player.VisualPos - v.Position).Normalized();
                                float spitSpd = 21.0f * Math.Clamp(ActiveBlueprint.DifficultyScale, 0.72f, 1.35f) * (ActiveBlueprint.HasMutator(StageMutator.VolatileSpores) ? 1.25f : 1.0f);
                                Projectiles.Add(new VirusProjectile
                                {
                                    Position = v.Position + shotDir * (v.Radius * 0.9f),
                                    Velocity = shotDir * spitSpd,
                                    FromBoss = false
                                });
                                v.ActionTimer = (4.2f / ActiveBlueprint.DifficultyScale) + (float)_rng.NextDouble() * 1.8f;
                                FrameEvents.Add(new SimEvent { Kind = "boss_shot", Position = v.Position });
                            }
                            skipMove = true;
                            break;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f && Projectiles.Count < 14)
                        {
                            v.TelegraphTimer = 0.75f;
                            skipMove = true;
                            break;
                        }
                        break;

                    case VirusKind.MitosisBlob:
                        if (v.Generation == 0 && Viruses.Count < 12)
                        {
                            v.ActionTimer -= dt;
                            if (v.ActionTimer <= 0f)
                            {
                                v.Generation = 1;
                                v.Radius = 2.05f;
                                v.Speed = 14.0f;
                                v.Hp = 1;
                                v.Velocity = v.Velocity.Normalized() * v.Speed;
                                SpawnVirus(VirusKind.MitosisBlob, v.Position + new Vec2(1.4f, -1.4f), generation: 1);
                                FrameEvents.Add(new SimEvent
                                {
                                    Kind = "mitosis_split",
                                    Position = v.Position,
                                    Label = "MITOSIS SPLIT!"
                                });
                            }
                        }
                        break;

                    case VirusKind.NecroCreeper:
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f)
                        {
                            v.ActionTimer = 2.8f;
                            TryGnawAdjacentHealing(v.Position);
                        }
                        break;

                    case VirusKind.CarapaceCoccus:
                        if (v.TelegraphTimer > 0f)
                        {
                            v.TelegraphTimer -= dt;
                            if (v.TelegraphTimer <= 0f)
                            {
                                v.ShockRingRadius = 8.2f;
                                v.ShockRingTimer = 0.45f;
                                v.ActionTimer = 5.2f;
                                if (Player.IsCutting && !IsPhaseDashing && TryHitTrailOrPlayer(v.Position, v.ShockRingRadius, out Vec2 ringHit, out bool ringHitBody, out int ringTrailIdx))
                                {
                                    HandleTrailOrPlayerImpact(
                                        hitPlayerBody: ringHitBody,
                                        hitTrailIndex: ringTrailIdx,
                                        killerName: "CARAPACE COCCUS",
                                        causeSummary: "SEVERED: SHOCK-RING",
                                        counterTip: "Back away or Clot during golden ring charge!",
                                        impactPos: ringHit,
                                        killerPos: v.Position);
                                    return;
                                }
                            }
                            skipMove = true;
                            break;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f && Player.IsCutting)
                        {
                            v.TelegraphTimer = 0.85f;
                            skipMove = true;
                            break;
                        }
                        break;

                    case VirusKind.PhaseLancer:
                        if (v.TelegraphTimer > 0f)
                        {
                            v.TelegraphTimer -= dt;
                            if (v.TelegraphTimer <= 0f)
                            {
                                v.Position = v.WarpTarget;
                                v.Velocity = (Player.VisualPos - v.Position).Normalized() * (v.Speed * 1.15f);
                                v.ActionTimer = 4.6f;
                            }
                            skipMove = true;
                            break;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f)
                        {
                            for (int attempt = 0; attempt < 20; attempt++)
                            {
                                int wx = 10 + _rng.Next(Math.Max(1, Board.Width - 20));
                                int wy = 10 + _rng.Next(Math.Max(1, Board.Height - 20));
                                if (!Board.IsInfected(wx, wy)) continue;
                                Vec2 cand = new Vec2(wx + 0.5f, wy + 0.5f);
                                if (Vec2.DistanceSquared(cand, Player.VisualPos) < 14f * 14f) continue;
                                v.WarpTarget = cand;
                                v.TelegraphTimer = 0.95f;
                                break;
                            }
                            if (v.TelegraphTimer <= 0f) v.ActionTimer = 2.5f;
                            skipMove = true;
                            break;
                        }
                        break;

                    case VirusKind.BroodCarrier:
                        if (v.TelegraphTimer > 0f)
                        {
                            v.TelegraphTimer -= dt;
                            if (v.TelegraphTimer <= 0f)
                            {
                                int spawnCap = Math.Min(17, 11 + (ActiveBlueprint.Cycle - 1) * 2);
                                if (Viruses.Count < spawnCap)
                                    SpawnVirus(VirusKind.SporeMite, v.Position + new Vec2(1.8f, 1.2f));
                                v.ActionTimer = 7.2f;
                                FrameEvents.Add(new SimEvent { Kind = "mitosis_split", Position = v.Position, Label = "BROOD SPAWN!" });
                            }
                            skipMove = true;
                            break;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f && Viruses.Count < Math.Min(17, 11 + (ActiveBlueprint.Cycle - 1) * 2))
                        {
                            v.TelegraphTimer = 0.90f;
                            skipMove = true;
                            break;
                        }
                        break;

                    case VirusKind.LeechDrainer:
                        v.IsSiphoning = Player.IsCutting && Vec2.DistanceSquared(v.Position, Player.VisualPos) <= 20f * 20f;
                        if (v.IsSiphoning)
                        {
                            Player.DrainPerimeterShield(12f * dt);
                            Vec2 toPlayer = (Player.VisualPos - v.Position).Normalized();
                            v.Velocity = toPlayer * (v.Speed * 1.15f);
                        }
                        break;

                    case VirusKind.VortexMaw:
                        if (v.GravityPulseTimer > 0f)
                        {
                            for (int oi = 0; oi < Viruses.Count; oi++)
                            {
                                if (oi == i) continue;
                                Vec2 diff = v.Position - Viruses[oi].Position;
                                float dSq = diff.LengthSquared;
                                if (dSq > 6f && dSq <= 22f * 22f)
                                    Viruses[oi].Position += diff.Normalized() * (4.5f * dt);
                            }
                            for (int pr = 0; pr < Projectiles.Count; pr++)
                            {
                                Vec2 diff = v.Position - Projectiles[pr].Position;
                                if (diff.LengthSquared > 4f && diff.LengthSquared <= 22f * 22f)
                                    Projectiles[pr].Velocity += diff.Normalized() * (14f * dt);
                            }
                            if (v.GravityPulseTimer <= dt * 1.2f && Projectiles.Count < 18)
                            {
                                float baseA = v.WobblePhase * 0.4f;
                                for (int s = 0; s < 3; s++)
                                {
                                    float a = baseA + s * (MathF.PI * 2f / 3f);
                                    Vec2 d = new Vec2(MathF.Cos(a), MathF.Sin(a));
                                    Projectiles.Add(new VirusProjectile { Position = v.Position + d * (v.Radius * 0.9f), Velocity = d * 19f, FromBoss = false });
                                }
                                FrameEvents.Add(new SimEvent { Kind = "boss_shot", Position = v.Position });
                            }
                            skipMove = true;
                            break;
                        }
                        if (v.TelegraphTimer > 0f)
                        {
                            v.TelegraphTimer -= dt;
                            if (v.TelegraphTimer <= 0f)
                            {
                                v.GravityPulseTimer = 2.0f;
                                v.ActionTimer = 6.2f;
                            }
                            skipMove = true;
                            break;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f)
                        {
                            v.TelegraphTimer = 0.95f;
                            skipMove = true;
                            break;
                        }
                        break;

                    case VirusKind.TrailStalker:
                        if (Player.IsCutting && Player.TrailCells.Count > 0)
                        {
                            Vec2 stalkTarget = ActiveDecoy != null
                                ? ActiveDecoy.Position
                                : new Vec2(Player.TrailCells[Player.TrailCells.Count / 2].X + 0.5f, Player.TrailCells[Player.TrailCells.Count / 2].Y + 0.5f);
                            Vec2 desired = (stalkTarget - v.Position).Normalized() * (v.Speed * 1.15f);
                            v.Velocity = v.Velocity + (desired - v.Velocity) * Math.Clamp(dt * 3.4f, 0f, 1f);
                        }
                        break;

                    case VirusKind.PrismWeaver:
                        if (v.TelegraphTimer > 0f)
                        {
                            v.TelegraphTimer -= dt;
                            if (v.TelegraphTimer <= 0f && Tripwires.Count < 4)
                            {
                                Tripwires.Add(new BossTripwire
                                {
                                    Start = v.Position,
                                    End = v.LinkTargetPos,
                                    TelegraphTimer = 0.15f,
                                    ActiveTimer = 2.0f
                                });
                                v.LinkVisualTimer = 0.35f;
                                v.ActionTimer = 6.8f;
                                FrameEvents.Add(new SimEvent { Kind = "boss_telegraph", Position = v.Position, Label = "PRISM LINK!" });
                            }
                            skipMove = true;
                            break;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f && Viruses.Count >= 2 && Tripwires.Count < 4)
                        {
                            float bestD = 34f * 34f;
                            bool found = false;
                            for (int oi = 0; oi < Viruses.Count; oi++)
                            {
                                if (oi == i) continue;
                                float dSq = Vec2.DistanceSquared(v.Position, Viruses[oi].Position);
                                if (dSq > 16f && dSq <= bestD)
                                {
                                    bestD = dSq;
                                    v.LinkTargetPos = Viruses[oi].Position;
                                    found = true;
                                }
                            }
                            if (found)
                            {
                                v.TelegraphTimer = 1.15f;
                                skipMove = true;
                                break;
                            }
                            v.ActionTimer = 2.4f;
                        }
                        break;
                }

                if (!skipMove)
                    MoveAndBounceInInfected(ref v.Position, ref v.Velocity, GetVirusCollisionRadius(v), vdt);

                // Smoothly drag articulated trailing body segments for NecroCreeper
                if (v.Kind == VirusKind.NecroCreeper && v.BodySegments.Count > 0)
                {
                    v.BodySegments[0] = v.Position;
                    for (int s = 1; s < v.BodySegments.Count; s++)
                    {
                        Vec2 prev = v.BodySegments[s - 1];
                        Vec2 curr = v.BodySegments[s];
                        Vec2 diff = curr - prev;
                        float dist = diff.Length;
                        float segLen = 1.65f;
                        if (dist > segLen)
                            v.BodySegments[s] = prev + diff.Normalized() * segLen;
                    }
                }

                if (CheckVirusCollision(v))
                    return;
            }
        }

        private static string GetVirusDisplayName(VirusKind kind) => kind switch
        {
            VirusKind.SporeMite => "FLAGELLA MITE",
            VirusKind.PhageHunter => "T4 PHAGE HUNTER",
            VirusKind.Spitter => "CORONA SPITTER",
            VirusKind.MitosisBlob => "MITOSIS AMOEBA",
            VirusKind.NecroCreeper => "NECRO WORM",
            VirusKind.CarapaceCoccus => "CARAPACE COCCUS",
            VirusKind.PhaseLancer => "PHASE LANCER",
            VirusKind.BroodCarrier => "BROOD CARRIER",
            VirusKind.LeechDrainer => "SIPHON LEECH",
            VirusKind.VortexMaw => "GRAVITY MAW",
            VirusKind.TrailStalker => "SCARAB SLICER",
            VirusKind.PrismWeaver => "MIRROR PRISM",
            _ => "VIRUS"
        };

        private bool IsInsidePressureWell(Vec2 pos)
        {
            for (int i = 0; i < Hazards.Count; i++)
            {
                var h = Hazards[i];
                if (h.Kind == StageHazardKind.PressureWell && Vec2.DistanceSquared(pos, h.Position) <= h.Radius * h.Radius)
                    return true;
            }
            return false;
        }

        private void TryGnawAdjacentHealing(Vec2 pos)
        {
            int cx = Math.Clamp((int)pos.X, 1, Board.Width - 2);
            int cy = Math.Clamp((int)pos.Y, 1, Board.Height - 2);
            bool changed = false;

            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    int gx = cx + dx;
                    int gy = cy + dy;
                    if (Board.InBounds(gx, gy) && Board.Get(gx, gy) == CellState.Healing)
                    {
                        Board.SetRaw(gx, gy, CellState.Infected);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                Board.RecountAndRebuildPerimeter();
                Player.SnapToSafePerimeter(Board);
                FrameEvents.Add(new SimEvent { Kind = "regrowth_execute", Position = pos });
            }
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                if (!IsCryoFrozen)
                {
                    p.LifeTimer -= dt;
                    float projDt = dt;
                    if (ActiveBlueprint.Gimmick == OrganGimmick.OsmoticZones && IsInsidePressureWell(p.Position))
                        projDt *= 0.60f;
                    if (HasMutation(MutationId.StaticWeb) && Player.IsCutting && Vec2.DistanceSquared(p.Position, Player.VisualPos) <= 18f * 18f)
                        projDt *= 0.55f;
                    p.Position += p.Velocity * projDt;
                }

                int gx = (int)p.Position.X;
                int gy = (int)p.Position.Y;

                if (p.LifeTimer <= 0f || !Board.InBounds(gx, gy))
                {
                    Projectiles.RemoveAt(i);
                    continue;
                }

                float projR = GetProjectileCollisionRadius(p);
                if (Player.IsCutting && TryHitTrailOrPlayer(p.Position, projR, out Vec2 impactPos, out bool hitPlayerBody, out int hitTrailIndex))
                {
                    Vec2 projPos = p.Position;
                    bool fromBoss = p.FromBoss;
                    Projectiles.RemoveAt(i);
                    if (IsPhaseDashing)
                        continue;
                    if (HasMutation(MutationId.StaticWeb) && _staticWebChargesLeft > 0)
                    {
                        _staticWebChargesLeft--;
                        FrameEvents.Add(new SimEvent { Kind = "shield_deflect", Position = impactPos, Label = "WEB BLOCKED!" });
                        continue;
                    }
                    HandleTrailOrPlayerImpact(
                        hitPlayerBody: hitPlayerBody,
                        hitTrailIndex: hitTrailIndex,
                        killerName: fromBoss ? "BOSS SPORE" : "CORONA SPIT",
                        causeSummary: fromBoss ? "HIT: BOSS SPORE" : "HIT: CORONA SPIT",
                        counterTip: ">=15% cuts shatter nearby bolts!",
                        impactPos: impactPos,
                        killerPos: projPos);
                    return;
                }

                float dSq = Vec2.DistanceSquared(p.Position, Player.VisualPos);
                float perimHitR = projR + PlayerBodyRadius;
                if (!Player.IsCutting && dSq <= perimHitR * perimHitR)
                {
                    Vec2 projPos = p.Position;
                    Projectiles.RemoveAt(i);
                    if (IsPerimeterSafe)
                    {
                        FrameEvents.Add(new SimEvent
                        {
                            Kind = "shield_deflect",
                            Position = Player.VisualPos,
                            Label = "SAFE EDGE"
                        });
                    }
                    else if (Player.DrainPerimeterShield(24f))
                    {
                        FrameEvents.Add(new SimEvent
                        {
                            Kind = "shield_deflect",
                            Position = Player.VisualPos,
                            Label = "SPORE BLOCKED"
                        });
                    }
                    else
                    {
                        TriggerPlayerDamage(
                            killerName: "SPORE BOLT",
                            causeSummary: "0% SHIELD HIT!",
                            counterTip: "Complete cuts to refill Shield!",
                            impactPos: Player.VisualPos,
                            killerPos: projPos,
                            wasTrailSever: false);
                        return;
                    }
                    continue;
                }

                if (Board.IsSafe(gx, gy))
                {
                    Projectiles.RemoveAt(i);
                }
            }
        }

        private void UpdatePhages(float dt)
        {
            for (int i = 0; i < Phages.Count; i++)
            {
                PhageCrawler phage = Phages[i];
                if (!Board.IsPerimeter(phage.Cell))
                    phage.Cell = Board.FindNearestPerimeterCell(phage.Cell);

                if (!IsCryoFrozen)
                {
                    float speedMult = Board.Get(phage.Cell) == CellState.Cauterized ? 0.62f : 1.0f;
                    phage.StepAccumulator += phage.SpeedCellsPerSec * speedMult * dt;
                    int guard = 4;
                    while (phage.StepAccumulator >= 1f && guard-- > 0)
                    {
                        phage.StepAccumulator -= 1f;
                        CardinalDir nextDir = PickPerimeterStep(phage.Cell, phage.Dir, phage.Clockwise);
                        if (nextDir != CardinalDir.None)
                        {
                            phage.Dir = nextDir;
                            phage.Cell = phage.Cell.Step(nextDir);
                        }
                    }
                }

                phage.VisualPos = new Vec2(phage.Cell.X + 0.5f, phage.Cell.Y + 0.5f);

                float dx = phage.VisualPos.X - Player.VisualPos.X;
                float dy = phage.VisualPos.Y - Player.VisualPos.Y;
                float phageHitR = WallPhageCollisionRadius + PlayerBodyRadius;
                if (dx * dx + dy * dy <= phageHitR * phageHitR)
                {
                    if (!Player.IsCutting && Player.DrainPerimeterShield(34f))
                    {
                        phage.Clockwise = !phage.Clockwise;
                        phage.Dir = GridPoint.Opposite(phage.Dir);
                        FrameEvents.Add(new SimEvent
                        {
                            Kind = "shield_deflect",
                            Position = Player.VisualPos,
                            Label = "WALL PHAGE DEFLECTED"
                        });
                    }
                    else if (Player.InvulnerableTimer <= 0f)
                    {
                        TriggerPlayerDamage(
                            killerName: "WALL PHAGE",
                            causeSummary: Player.IsCutting ? "HIT: WALL PHAGE" : "WALL PHAGE (0% SHIELD)",
                            counterTip: "Avoid orange rim parasites!",
                            impactPos: Player.VisualPos,
                            killerPos: phage.VisualPos,
                            wasTrailSever: Player.IsCutting);
                        return;
                    }
                }
            }
        }

        private CardinalDir PickPerimeterStep(GridPoint cell, CardinalDir currentDir, bool clockwise)
        {
            CardinalDir[] order = clockwise
                ? new[] { TurnRight(currentDir), currentDir, TurnLeft(currentDir), GridPoint.Opposite(currentDir) }
                : new[] { TurnLeft(currentDir), currentDir, TurnRight(currentDir), GridPoint.Opposite(currentDir) };

            for (int i = 0; i < order.Length; i++)
            {
                GridPoint n = cell.Step(order[i]);
                if (Board.IsPerimeter(n))
                    return order[i];
            }
            return CardinalDir.None;
        }

        private static CardinalDir TurnRight(CardinalDir d) => d switch
        {
            CardinalDir.Up => CardinalDir.Right,
            CardinalDir.Right => CardinalDir.Down,
            CardinalDir.Down => CardinalDir.Left,
            CardinalDir.Left => CardinalDir.Up,
            _ => CardinalDir.Right
        };

        private static CardinalDir TurnLeft(CardinalDir d) => d switch
        {
            CardinalDir.Up => CardinalDir.Left,
            CardinalDir.Left => CardinalDir.Down,
            CardinalDir.Down => CardinalDir.Right,
            CardinalDir.Right => CardinalDir.Up,
            _ => CardinalDir.Left
        };

        private void MoveAndBounceInInfected(ref Vec2 pos, ref Vec2 vel, float radius, float dt)
        {
            // Anti-wedge guard: if a fresh cut just squeezed a safe wall inside the enemy's full body,
            // temporarily use a smaller bounce radius so the enemy can glide clear instead of vibrating in place.
            float effectiveR = HitsSafeWall(pos.X, pos.Y, radius) ? MathF.Min(radius * 0.45f, 1.4f) : radius;

            float nextX = pos.X + vel.X * dt;
            float nextY = pos.Y + vel.Y * dt;

            if (HitsSafeWall(nextX, pos.Y, effectiveR))
            {
                vel = new Vec2(-vel.X, vel.Y);
                nextX = pos.X;
            }

            if (HitsSafeWall(nextX, nextY, effectiveR))
            {
                vel = new Vec2(vel.X, -vel.Y);
                nextY = pos.Y;
            }

            nextX = Math.Clamp(nextX, 1.5f, Board.Width - 1.5f);
            nextY = Math.Clamp(nextY, 1.5f, Board.Height - 1.5f);

            int cx = (int)nextX;
            int cy = (int)nextY;
            if (!Board.IsInfected(cx, cy) && !Board.IsTrail(cx, cy))
            {
                GridPoint safeInfected = Board.FindNearestInfectedCell(new GridPoint(cx, cy));
                pos = new Vec2(safeInfected.X + 0.5f, safeInfected.Y + 0.5f);
                return;
            }

            pos = new Vec2(nextX, nextY);
        }

        private bool HitsSafeWall(float x, float y, float radius)
        {
            int span = (int)MathF.Ceiling(radius);
            int minX = Math.Clamp((int)MathF.Floor(x) - span, 0, Board.Width - 1);
            int maxX = Math.Clamp((int)MathF.Floor(x) + span, 0, Board.Width - 1);
            int minY = Math.Clamp((int)MathF.Floor(y) - span, 0, Board.Height - 1);
            int maxY = Math.Clamp((int)MathF.Floor(y) + span, 0, Board.Height - 1);
            float rSq = radius * radius;

            for (int gy = minY; gy <= maxY; gy++)
            {
                for (int gx = minX; gx <= maxX; gx++)
                {
                    if (!Board.IsSafe(gx, gy)) continue;
                    float closestX = Math.Clamp(x, gx, gx + 1f);
                    float closestY = Math.Clamp(y, gy, gy + 1f);
                    float dx = x - closestX;
                    float dy = y - closestY;
                    if (dx * dx + dy * dy <= rSq)
                        return true;
                }
            }
            return false;
        }

        private bool TryHitTrailOrPlayer(Vec2 center, float enemyRadius, out Vec2 impactPos, out bool hitPlayerBody, out int hitTrailIndex)
        {
            float bodyR = enemyRadius + PlayerBodyRadius;
            float pdx = center.X - Player.VisualPos.X;
            float pdy = center.Y - Player.VisualPos.Y;
            if (pdx * pdx + pdy * pdy <= bodyR * bodyR)
            {
                impactPos = Player.VisualPos;
                hitPlayerBody = true;
                hitTrailIndex = -1;
                return true;
            }

            float trailR = enemyRadius + TrailHalfWidth;
            float trailRSq = trailR * trailR;
            var trail = Player.TrailCells;
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                Vec2 tp = new Vec2(trail[i].X + 0.5f, trail[i].Y + 0.5f);
                float dx = center.X - tp.X;
                float dy = center.Y - tp.Y;
                if (dx * dx + dy * dy <= trailRSq)
                {
                    impactPos = tp;
                    hitPlayerBody = false;
                    hitTrailIndex = i;
                    return true;
                }
            }

            impactPos = default;
            hitPlayerBody = false;
            hitTrailIndex = -1;
            return false;
        }

        private void TriggerPlayerDamage(
            string killerName,
            string causeSummary,
            string counterTip,
            Vec2 impactPos,
            Vec2 killerPos,
            bool wasTrailSever)
        {
            if (Player.InvulnerableTimer > 0f) return;

            if (Player.IsCutting && Player.TryConsumeFilamentShield())
            {
                TrailChase.Reset();
                for (int b = 0; b < Bosses.Count; b++)
                    Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 1.0f);
                FrameEvents.Add(new SimEvent
                {
                    Kind = "clot_save",
                    Position = impactPos,
                    Label = "CLOT SHIELD SAVED!"
                });
                return;
            }

            // Phoenix Membrane Mythic Core: converts 1 fatal trail sever per run into a Cauterize nova!
            if (wasTrailSever && !PhoenixUsed && HasMythic(MythicCoreId.PhoenixMembrane))
            {
                PhoenixUsed = true;
                TrailChase.Reset();
                for (int b = 0; b < Bosses.Count; b++)
                    Bosses[b].StunTimer = MathF.Max(Bosses[b].StunTimer, 3.0f);
                Projectiles.Clear();
                Player.GrantClotAegis();
                Player.RespawnOnPerimeter(Board, Config);
                FrameEvents.Add(new SimEvent
                {
                    Kind = "mythic_core",
                    Position = impactPos,
                    Label = "PHOENIX MEMBRANE SAVED!"
                });
                return;
            }

            TookHitThisStage = true;
            Lives--;
            ComboChain = 0;
            ComboTimer = 0f;
            Fuse.Active = false;
            TrailChase.Reset();

            var kill = new KillInfo
            {
                KillerName = killerName,
                CauseSummary = causeSummary,
                CounterTip = counterTip,
                ImpactPos = impactPos,
                KillerPos = killerPos,
                WasTrailSever = wasTrailSever,
                IsFatalGameOver = Lives <= 0
            };
            kill.FrozenTrailSnapshot.AddRange(Player.TrailCells);

            ActiveKillSpotlight = kill;
            LastKillInfo = kill;
            HitFreezeTimer = Config.HitFreezeDurationSec;

            FrameEvents.Add(new SimEvent
            {
                Kind = "player_hit",
                Position = impactPos,
                Label = causeSummary
            });
        }
    }
}

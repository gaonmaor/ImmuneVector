using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public sealed class GameSimulation
    {
        public GameConfig Config { get; }
        public BoardGrid Board { get; }
        public PlayerController Player { get; }
        public BossEntity Boss { get; }
        public List<VirusEntity> Viruses { get; } = new List<VirusEntity>();
        public List<VirusProjectile> Projectiles { get; } = new List<VirusProjectile>();
        public List<PlayerBolt> PlayerBolts { get; } = new List<PlayerBolt>();
        public List<BioTurretEntity> Turrets { get; } = new List<BioTurretEntity>();
        public List<PhageCrawler> Phages { get; } = new List<PhageCrawler>();
        public List<BioNodeEntity> BioNodes { get; } = new List<BioNodeEntity>();
        public List<EnzymeGem> EnzymeGems { get; } = new List<EnzymeGem>();
        public ViralFuse Fuse { get; } = new ViralFuse();
        public RegrowthController Regrowth { get; } = new RegrowthController();
        public List<SimEvent> FrameEvents { get; } = new List<SimEvent>(24);

        public SimPhase Phase { get; private set; } = SimPhase.Title;
        public int StageNumber { get; private set; } = 1;
        public int Lives { get; private set; } = 3;
        public int Score { get; private set; }
        public int Enzymes { get; private set; }
        public int ComboChain { get; private set; }
        public float ComboTimer { get; private set; }
        public float FeverTimer { get; private set; }
        public float CryoStasisTimer { get; private set; }
        public float StageTimeSec { get; private set; }
        public float BioNodeSpawnTimer { get; private set; }
        public CutResult? LastCut { get; private set; }
        public int GrazeCount { get; private set; }
        private float _grazeCooldown;
        private int _gemPitchStep;
        private float _gemPitchResetTimer;

        // Kill-spotlight freeze state so the player ALWAYS sees exactly what killed them and where!
        public float HitFreezeTimer { get; private set; }
        public KillInfo? ActiveKillSpotlight { get; private set; }
        public KillInfo? LastKillInfo { get; private set; }

        // Live trail-danger proximity indicator BEFORE a hit happens
        public bool HasTrailThreat { get; private set; }
        public Vec2 ThreatSourcePos { get; private set; }
        public Vec2 ThreatTrailPos { get; private set; }
        public float ThreatProximityRatio { get; private set; } // 0 = far, 1 = imminent

        private readonly FloodFillSolver _solver;
        private readonly Random _rng;
        private readonly List<GridPoint> _bossSeeds = new List<GridPoint>(4);

        public bool IsCryoFrozen => CryoStasisTimer > 0f;
        public bool IsBossEnraged => Board.ClearedPercent >= 50f;
        public bool IsFeverActive => FeverTimer > 0f;
        public bool IsInHitFreeze => HitFreezeTimer > 0f && ActiveKillSpotlight != null;

        public GameSimulation(GameConfig? config = null, int seed = 1337)
        {
            Config = config ?? new GameConfig();
            Board = new BoardGrid(Config.GridWidth, Config.GridHeight);
            Player = new PlayerController();
            Boss = new BossEntity();
            _solver = new FloodFillSolver(Config.GridWidth, Config.GridHeight);
            _rng = new Random(seed);
            SetupStage(1, resetRun: true);
            Phase = SimPhase.Title;
        }

        public void StartNewRun()
        {
            SetupStage(1, resetRun: true);
            Phase = SimPhase.Playing;
        }

        public void NextStage()
        {
            SetupStage(StageNumber + 1, resetRun: false);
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
            StageNumber = Math.Max(1, stageNumber);
            if (resetRun)
            {
                Lives = 3;
                Score = 0;
                Enzymes = 0;
                LastKillInfo = null;
            }

            ComboChain = 0;
            ComboTimer = 0f;
            FeverTimer = 0f;
            CryoStasisTimer = 0f;
            StageTimeSec = 0f;
            BioNodeSpawnTimer = 11.0f;
            GrazeCount = 0;
            _grazeCooldown = 0f;
            _gemPitchStep = 0;
            LastCut = null;
            HitFreezeTimer = 0f;
            ActiveKillSpotlight = null;
            HasTrailThreat = false;
            Fuse.Active = false;
            Fuse.TrailIndexFloat = 0f;

            Projectiles.Clear();
            PlayerBolts.Clear();
            Turrets.Clear();
            Viruses.Clear();
            EnzymeGems.Clear();

            Board.Reset();
            Player.Reset(Board, Config);
            Regrowth.Reset(Config);

            // Commanding Apex Pathogen Boss in center-upper arena
            Boss.Position = new Vec2(Board.Width * 0.5f, Board.Height * 0.38f);
            float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
            Boss.BaseSpeed = 15.5f + MathF.Min(StageNumber - 1, 10) * 1.25f;
            Boss.Velocity = new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * Boss.BaseSpeed;
            Boss.Radius = 4.8f;
            Boss.StunTimer = 0f;
            Boss.LungeCooldown = 4.8f;
            Boss.LungeTelegraphTimer = 0f;
            Boss.LungeActiveTimer = 0f;
            Boss.SporeBurstCooldown = 6.5f;
            Boss.Integrity = 100f;
            Boss.PulsePhase = 0f;

            // Spawn an immediately recognizable, vibrant cast of cool viruses!
            SpawnStageViruses(StageNumber);

            // Perimeter Phage Crawlers (spawn far from player at top corners)
            Phages.Clear();
            Phages.Add(new PhageCrawler
            {
                Cell = new GridPoint(0, 0),
                VisualPos = new Vec2(0.5f, 0.5f),
                Dir = CardinalDir.Right,
                Clockwise = true,
                SpeedCellsPerSec = 15.5f + MathF.Min(StageNumber, 8) * 0.9f
            });
            Phages.Add(new PhageCrawler
            {
                Cell = new GridPoint(Board.Width - 1, 0),
                VisualPos = new Vec2(Board.Width - 0.5f, 0.5f),
                Dir = CardinalDir.Left,
                Clockwise = false,
                SpeedCellsPerSec = 14.0f + MathF.Min(StageNumber, 8) * 0.85f
            });

            // 4 Bio-Nodes drawn from the full 6-node arsenal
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
            int startIdx = (StageNumber - 1) % pool.Length;
            for (int i = 0; i < 4; i++)
            {
                SpawnBioNode(pool[(startIdx + i) % pool.Length], i * 1.7f);
            }

            FrameEvents.Clear();
        }

        private void SpawnStageViruses(int stage)
        {
            // Showcase ALL 5 cool virus archetypes right from Stage 1 so the arena feels alive!
            int mites = 2 + Math.Min(stage - 1, 2);
            int hunters = 1 + (stage >= 2 ? 1 : 0);
            int spitters = 1 + (stage >= 3 ? 1 : 0);
            int mitosis = 1 + (stage >= 4 ? 1 : 0);
            int creepers = 1 + (stage >= 5 ? 1 : 0);

            for (int i = 0; i < mites; i++) SpawnVirus(VirusKind.SporeMite);
            for (int i = 0; i < hunters; i++) SpawnVirus(VirusKind.PhageHunter);
            for (int i = 0; i < spitters; i++) SpawnVirus(VirusKind.Spitter);
            for (int i = 0; i < mitosis; i++) SpawnVirus(VirusKind.MitosisBlob);
            for (int i = 0; i < creepers; i++) SpawnVirus(VirusKind.NecroCreeper);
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
                _ => 12.0f
            };
            // Large, unmistakable dark-field silhouettes!
            float radius = kind switch
            {
                VirusKind.SporeMite => 2.15f,
                VirusKind.PhageHunter => 2.65f,
                VirusKind.Spitter => 2.75f,
                VirusKind.MitosisBlob => generation == 0 ? 3.15f : 2.05f,
                VirusKind.NecroCreeper => 2.35f,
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
                    VirusKind.Spitter => 2.8f + (float)_rng.NextDouble() * 2.4f,
                    VirusKind.PhageHunter => 2.2f + (float)_rng.NextDouble() * 2.0f,
                    VirusKind.MitosisBlob => 11.0f + (float)_rng.NextDouble() * 4.0f,
                    VirusKind.NecroCreeper => 3.6f,
                    _ => 1.6f
                },
                Generation = generation,
                Hp = kind == VirusKind.MitosisBlob && generation == 0 ? 2 : 1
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

            if (CryoStasisTimer > 0f)
                CryoStasisTimer = MathF.Max(0f, CryoStasisTimer - dt);

            if (FeverTimer > 0f)
                FeverTimer = MathF.Max(0f, FeverTimer - dt);

            if (_grazeCooldown > 0f)
                _grazeCooldown = MathF.Max(0f, _grazeCooldown - dt);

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

            if (BioNodes.Count < 2)
            {
                BioNodeSpawnTimer -= dt;
                if (BioNodeSpawnTimer <= 0f)
                {
                    BioNodeSpawnTimer = 12.0f;
                    SpawnBioNode((BioNodeType)_rng.Next(6), 0f);
                }
            }

            Player.Step(dt, input, Board, Config, out bool cutCompleted, out bool turnedCorner, out bool abilityActivated, IsFeverActive);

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
            }

            if (cutCompleted)
            {
                HandleCutCompleted();
                if (Phase != SimPhase.Playing) return;
            }

            if (Player.TryFireAntibodyLaser(dt))
                FireAntibodyLaserBolt();

            UpdateViralFuse(dt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateBoss(dt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateViruses(dt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateProjectiles(dt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateTurrets(dt);
            UpdatePlayerBolts(dt);
            UpdatePhages(dt);
            if (IsInHitFreeze || Phase != SimPhase.Playing) return;

            UpdateEnzymeGems(dt);
            UpdateNearMissGraze();

            for (int i = 0; i < BioNodes.Count; i++)
                BioNodes[i].PulsePhase += dt * 3.4f;

            if (Regrowth.Update(dt, Board, Boss, Config, FrameEvents, IsCryoFrozen))
                Player.SnapToSafePerimeter(Board);

            UpdateTrailThreatTelemetry();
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
                        Enzymes += g.Value * mult;
                        Score += g.Value * 35 * mult;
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
                float hitR = v.Radius * 0.68f;
                if (d > hitR + 0.5f && d <= hitR + 4.4f)
                {
                    TriggerGraze(Player.VisualPos);
                    return;
                }
            }

            float bd = MathF.Sqrt(Vec2.DistanceSquared(Player.VisualPos, Boss.Position));
            float bossHit = Boss.Radius * 0.70f;
            if (bd > bossHit + 0.6f && bd <= bossHit + 5.2f)
            {
                TriggerGraze(Player.VisualPos);
            }
        }

        private void TriggerGraze(Vec2 pos)
        {
            _grazeCooldown = 0.55f;
            GrazeCount++;
            int pts = IsFeverActive ? 300 : 150;
            Score += pts;
            Player.RestoreShield(8f, Config);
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

            CheckThreatSource(Boss.Position, Boss.Radius * 0.72f, ref bestDist, ref bestSource, ref bestTrail);
            for (int i = 0; i < Viruses.Count; i++)
                CheckThreatSource(Viruses[i].Position, Viruses[i].Radius * 0.68f, ref bestDist, ref bestSource, ref bestTrail);
            for (int i = 0; i < Projectiles.Count; i++)
                CheckThreatSource(Projectiles[i].Position, Projectiles[i].Radius, ref bestDist, ref bestSource, ref bestTrail);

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
            HasTrailThreat = false;

            _bossSeeds.Clear();
            _bossSeeds.Add(new GridPoint((int)Boss.Position.X, (int)Boss.Position.Y));

            float threshold = IsFeverActive
                ? 10.0f
                : Player.IsOverdriveActive
                    ? Config.OverdriveCauterizeThreshold
                    : Config.BaseCauterizeThreshold;
            bool forceCauterize = Player.HyperScalpelTimer > 0f;

            CutResult cut = _solver.ResolveCut(Board, Player.TrailCells, _bossSeeds, threshold, forceCauterize);
            Player.TrailCells.Clear();
            Player.SnapToSafePerimeter(Board);
            Player.RestoreShield(38f + cut.PercentClaimed * 2.4f, Config);

            int excised = 0;
            for (int i = Viruses.Count - 1; i >= 0; i--)
            {
                var v = Viruses[i];
                int vx = Math.Clamp((int)v.Position.X, 0, Board.Width - 1);
                int vy = Math.Clamp((int)v.Position.Y, 0, Board.Height - 1);
                if (!Board.IsInfected(vx, vy))
                {
                    excised++;
                    int gems = v.Kind == VirusKind.MitosisBlob ? 4 : 3;
                    SpawnEnzymeBurst(v.Position, gems, valueEach: 3);
                    Score += gems * 140;
                    FrameEvents.Add(new SimEvent
                    {
                        Kind = "virus_excised",
                        Position = v.Position,
                        Value = gems * 3,
                        Label = "POPPED!"
                    });
                    Viruses.RemoveAt(i);
                }
            }
            cut.ExcisedViruses = excised;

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

            ComboChain = ComboTimer > 0f ? ComboChain + 1 : 1;
            ComboTimer = 7.2f;

            // Trigger IMMUNE FEVER on 3+ Combo OR >=20% Mega Slice!
            bool triggeredFever = false;
            if ((ComboChain >= 3 || cut.PercentClaimed >= 20f) && FeverTimer < 4.5f)
            {
                FeverTimer = 6.5f;
                triggeredFever = true;
            }

            int basePts = (int)MathF.Round(cut.PercentClaimed * 125f);
            float cautMult = cut.IsCauterized ? 1.85f : 1.0f;
            float comboMult = 1f + (ComboChain - 1) * 0.25f;
            float feverMult = IsFeverActive ? 2.0f : 1.0f;
            Score += (int)(basePts * cautMult * comboMult * feverMult);
            Enzymes += Math.Max(1, (int)(cut.PercentClaimed * (cut.IsCauterized ? 1.0f : 0.4f)));
            LastCut = cut;

            if (cut.IsCauterized)
            {
                Boss.StunTimer = MathF.Max(Boss.StunTimer, 2.4f);
                Boss.SquishTimer = 0.45f;
                Boss.Integrity = MathF.Max(0f, Boss.Integrity - cut.PercentClaimed * 1.15f);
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

            if (Board.ClearedPercent >= Config.ClearTargetPercent)
            {
                int bonus = (int)((Board.ClearedPercent - Config.ClearTargetPercent) * 500f);
                Score += 2500 + Math.Max(0, bonus);
                Enzymes += 25 + StageNumber * 5;
                Phase = SimPhase.StageClear;
                FrameEvents.Add(new SimEvent
                {
                    Kind = "stage_clear",
                    Position = cut.CenterOfMass,
                    Value = Board.ClearedPercent,
                    Label = Board.ClearedPercent >= 90f ? "S-RANK STERILIZED!" : "SECTOR PURIFIED!"
                });
            }
        }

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
            }

            Score += 650;
            FrameEvents.Add(new SimEvent
            {
                Kind = node.Type == BioNodeType.LysosomeBomb ? "lysosome_bomb" : "bionode_pickup",
                Position = node.Position,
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
            Boss.StunTimer = MathF.Max(Boss.StunTimer, 2.8f);
            Boss.Integrity = MathF.Max(0f, Boss.Integrity - 18f);
            Regrowth.Cancel(Board);
        }

        private void FireAntibodyLaserBolt()
        {
            Vec2 target = Boss.Position;
            float bestDistSq = Vec2.DistanceSquared(Player.VisualPos, Boss.Position);

            for (int i = 0; i < Viruses.Count; i++)
            {
                float dSq = Vec2.DistanceSquared(Player.VisualPos, Viruses[i].Position);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    target = Viruses[i].Position;
                }
            }

            Vec2 dir = (target - Player.VisualPos).Normalized();
            PlayerBolts.Add(new PlayerBolt
            {
                Position = Player.VisualPos + dir * 1.4f,
                Velocity = dir * 56f,
                FromTurret = false
            });
            FrameEvents.Add(new SimEvent { Kind = "laser_shot", Position = Player.VisualPos });
        }

        private void UpdateTurrets(float dt)
        {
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
                    t.FireCooldown = 1.45f;
                    PlayerBolts.Add(new PlayerBolt
                    {
                        Position = t.Position + dir * 1.5f,
                        Velocity = dir * 48f,
                        FromTurret = true
                    });
                    FrameEvents.Add(new SimEvent { Kind = "turret_fire", Position = t.Position });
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
                    float r = virus.Radius + b.Radius;
                    if (Vec2.DistanceSquared(b.Position, virus.Position) <= r * r)
                    {
                        virus.Hp--;
                        consumed = true;
                        if (virus.Hp <= 0)
                        {
                            Enzymes += 6;
                            Score += 280;
                            FrameEvents.Add(new SimEvent
                            {
                                Kind = "virus_excised",
                                Position = virus.Position,
                                Value = 6
                            });
                            Viruses.RemoveAt(v);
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

                float br = Boss.Radius + b.Radius;
                if (Vec2.DistanceSquared(b.Position, Boss.Position) <= br * br)
                {
                    Boss.StunTimer = MathF.Max(Boss.StunTimer, 0.35f);
                    Boss.Integrity = MathF.Max(0f, Boss.Integrity - 3.5f);
                    Score += 75;
                    PlayerBolts.RemoveAt(i);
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

        private void UpdateBoss(float dt)
        {
            Boss.PulsePhase += dt * (IsBossEnraged ? 5.6f : 4.0f);
            if (IsCryoFrozen) return;

            if (Boss.StunTimer > 0f)
            {
                Boss.StunTimer = MathF.Max(0f, Boss.StunTimer - dt);
                return;
            }

            if (IsBossEnraged || StageNumber >= 2)
            {
                Boss.SporeBurstCooldown -= dt;
                if (Boss.SporeBurstCooldown <= 0f)
                {
                    Boss.SporeBurstCooldown = IsBossEnraged ? 4.4f : 6.4f;
                    int shots = IsBossEnraged ? 6 : 4;
                    float baseAng = Boss.PulsePhase * 0.5f;
                    for (int s = 0; s < shots; s++)
                    {
                        float a = baseAng + s * (MathF.PI * 2f / shots);
                        Projectiles.Add(new VirusProjectile
                        {
                            Position = Boss.Position + new Vec2(MathF.Cos(a), MathF.Sin(a)) * (Boss.Radius * 0.8f),
                            Velocity = new Vec2(MathF.Cos(a), MathF.Sin(a)) * 20f,
                            FromBoss = true
                        });
                    }
                    FrameEvents.Add(new SimEvent { Kind = "boss_shot", Position = Boss.Position });
                }
            }

            if (Boss.LungeTelegraphTimer > 0f)
            {
                Boss.LungeTelegraphTimer -= dt;
                if (Boss.LungeTelegraphTimer <= 0f)
                {
                    Boss.LungeActiveTimer = 0.72f;
                    Boss.Velocity = Boss.LungeDir * (Boss.BaseSpeed * (IsBossEnraged ? 2.1f : 1.85f));
                    FrameEvents.Add(new SimEvent { Kind = "boss_lunge", Position = Boss.Position });
                }
                return;
            }

            if (Boss.LungeActiveTimer > 0f)
            {
                Boss.LungeActiveTimer -= dt;
                if (Boss.LungeActiveTimer <= 0f)
                {
                    Boss.Velocity = Boss.Velocity.Normalized() * (Boss.BaseSpeed * (IsBossEnraged ? 1.15f : 1.0f));
                    Boss.LungeCooldown = MathF.Max(2.5f, 4.8f - StageNumber * 0.22f);
                }
            }
            else
            {
                Boss.LungeCooldown -= dt;
                if (Boss.LungeCooldown <= 0f && Player.IsCutting)
                {
                    Boss.LungeTelegraphTimer = 0.72f;
                    Boss.LungeDir = (Player.VisualPos - Boss.Position).Normalized();
                    FrameEvents.Add(new SimEvent { Kind = "boss_telegraph", Position = Boss.Position });
                    return;
                }
            }

            if (Boss.SquishTimer > 0f)
                Boss.SquishTimer = MathF.Max(0f, Boss.SquishTimer - dt);

            Vec2 prevVel = Boss.Velocity;
            MoveAndBounceInInfected(ref Boss.Position, ref Boss.Velocity, Boss.Radius * 0.78f, dt);
            if (MathF.Sign(prevVel.X) != MathF.Sign(Boss.Velocity.X) || MathF.Sign(prevVel.Y) != MathF.Sign(Boss.Velocity.Y))
                Boss.SquishTimer = 0.24f;

            // Forgiving hitbox (0.70x visual radius) + exact impact point reporting!
            if (Player.IsCutting && TryHitTrailOrPlayer(Boss.Position, Boss.Radius * 0.70f, out Vec2 impactPos))
            {
                TriggerPlayerDamage(
                    killerName: "APEX BOSS",
                    causeSummary: "SEVERED: APEX BOSS",
                    counterTip: "Dodge the red aim line!",
                    impactPos: impactPos,
                    killerPos: Boss.Position,
                    wasTrailSever: true);
            }
        }

        private void UpdateViruses(float dt)
        {
            for (int i = Viruses.Count - 1; i >= 0; i--)
            {
                VirusEntity v = Viruses[i];
                v.WobblePhase += dt * 5.2f;
                if (IsCryoFrozen) continue;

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
                            continue;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f && Player.IsCutting && Player.TrailCells.Count > 0)
                        {
                            GridPoint targetCell = Player.TrailCells[Player.TrailCells.Count / 2];
                            Vec2 aim = new Vec2(targetCell.X + 0.5f, targetCell.Y + 0.5f);
                            v.TargetDir = (aim - v.Position).Normalized();
                            v.TelegraphTimer = 0.65f;
                            continue;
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
                                Projectiles.Add(new VirusProjectile
                                {
                                    Position = v.Position + shotDir * (v.Radius * 0.9f),
                                    Velocity = shotDir * 22.0f,
                                    FromBoss = false
                                });
                                v.ActionTimer = 4.0f + (float)_rng.NextDouble() * 1.8f;
                                FrameEvents.Add(new SimEvent { Kind = "boss_shot", Position = v.Position });
                            }
                            continue;
                        }
                        v.ActionTimer -= dt;
                        if (v.ActionTimer <= 0f && Projectiles.Count < 14)
                        {
                            v.TelegraphTimer = 0.75f;
                            continue;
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
                }

                MoveAndBounceInInfected(ref v.Position, ref v.Velocity, v.Radius * 0.72f, dt);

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

                if (Player.IsCutting && TryHitTrailOrPlayer(v.Position, v.Radius * 0.68f, out Vec2 impactPos))
                {
                    string displayName = GetVirusDisplayName(v.Kind);
                    TriggerPlayerDamage(
                        killerName: displayName,
                        causeSummary: $"SEVERED: {displayName}",
                        counterTip: "Protect your active cut trail!",
                        impactPos: impactPos,
                        killerPos: v.Position,
                        wasTrailSever: true);
                    return;
                }
            }
        }

        private static string GetVirusDisplayName(VirusKind kind) => kind switch
        {
            VirusKind.SporeMite => "FLAGELLA MITE",
            VirusKind.PhageHunter => "T4 PHAGE HUNTER",
            VirusKind.Spitter => "CORONA SPITTER",
            VirusKind.MitosisBlob => "MITOSIS AMOEBA",
            VirusKind.NecroCreeper => "NECRO WORM",
            _ => "VIRUS"
        };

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
            if (IsCryoFrozen) return;

            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                p.LifeTimer -= dt;
                p.Position += p.Velocity * dt;

                int gx = (int)p.Position.X;
                int gy = (int)p.Position.Y;

                if (p.LifeTimer <= 0f || !Board.InBounds(gx, gy))
                {
                    Projectiles.RemoveAt(i);
                    continue;
                }

                if (Player.IsCutting && TryHitTrailOrPlayer(p.Position, p.Radius + 0.45f, out Vec2 impactPos))
                {
                    Vec2 projPos = p.Position;
                    bool fromBoss = p.FromBoss;
                    Projectiles.RemoveAt(i);
                    TriggerPlayerDamage(
                        killerName: fromBoss ? "BOSS SPORE" : "CORONA SPIT",
                        causeSummary: fromBoss ? "HIT: BOSS SPORE" : "HIT: CORONA SPIT",
                        counterTip: ">=15% cuts shatter nearby bolts!",
                        impactPos: impactPos,
                        killerPos: projPos,
                        wasTrailSever: true);
                    return;
                }

                float dSq = Vec2.DistanceSquared(p.Position, Player.VisualPos);
                if (!Player.IsCutting && dSq <= (p.Radius + 1.1f) * (p.Radius + 1.1f))
                {
                    Vec2 projPos = p.Position;
                    Projectiles.RemoveAt(i);
                    if (Player.DrainPerimeterShield(24f))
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
            if (IsCryoFrozen) return;

            for (int i = 0; i < Phages.Count; i++)
            {
                PhageCrawler phage = Phages[i];
                if (!Board.IsPerimeter(phage.Cell))
                    phage.Cell = Board.FindNearestPerimeterCell(phage.Cell);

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

                phage.VisualPos = new Vec2(phage.Cell.X + 0.5f, phage.Cell.Y + 0.5f);

                float dx = phage.VisualPos.X - Player.VisualPos.X;
                float dy = phage.VisualPos.Y - Player.VisualPos.Y;
                if (dx * dx + dy * dy <= 2.35f)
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
            float nextX = pos.X + vel.X * dt;
            float nextY = pos.Y + vel.Y * dt;

            if (HitsSafeWall(nextX, pos.Y, radius))
            {
                vel = new Vec2(-vel.X, vel.Y);
                nextX = pos.X;
            }

            if (HitsSafeWall(nextX, nextY, radius))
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
            int minX = Math.Clamp((int)MathF.Floor(x - radius * 0.7f), 0, Board.Width - 1);
            int maxX = Math.Clamp((int)MathF.Floor(x + radius * 0.7f), 0, Board.Width - 1);
            int minY = Math.Clamp((int)MathF.Floor(y - radius * 0.7f), 0, Board.Height - 1);
            int maxY = Math.Clamp((int)MathF.Floor(y + radius * 0.7f), 0, Board.Height - 1);

            for (int gy = minY; gy <= maxY; gy++)
            {
                for (int gx = minX; gx <= maxX; gx++)
                {
                    if (Board.IsSafe(gx, gy))
                        return true;
                }
            }
            return false;
        }

        private bool TryHitTrailOrPlayer(Vec2 center, float hitRadius, out Vec2 impactPos)
        {
            float rSq = hitRadius * hitRadius;
            float pdx = center.X - Player.VisualPos.X;
            float pdy = center.Y - Player.VisualPos.Y;
            if (pdx * pdx + pdy * pdy <= rSq)
            {
                impactPos = Player.VisualPos;
                return true;
            }

            var trail = Player.TrailCells;
            for (int i = 0; i < trail.Count; i++)
            {
                Vec2 tp = new Vec2(trail[i].X + 0.5f, trail[i].Y + 0.5f);
                float dx = center.X - tp.X;
                float dy = center.Y - tp.Y;
                if (dx * dx + dy * dy <= rSq)
                {
                    impactPos = tp;
                    return true;
                }
            }

            impactPos = default;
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
                Boss.StunTimer = MathF.Max(Boss.StunTimer, 1.0f);
                FrameEvents.Add(new SimEvent
                {
                    Kind = "clot_save",
                    Position = impactPos,
                    Label = "CLOT SHIELD SAVED!"
                });
                return;
            }

            Lives--;
            ComboChain = 0;
            ComboTimer = 0f;
            Fuse.Active = false;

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

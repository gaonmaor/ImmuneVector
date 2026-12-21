using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public sealed class BossEntity
    {
        public OrganBossKind Kind = OrganBossKind.CardiacApex;
        public int SlotIndex;
        public bool IsTwin;
        public Vec2 Position;
        public Vec2 Velocity;
        public float Radius = 4.8f;
        public float BaseSpeed = 16.5f;
        public float StunTimer;
        public float LungeCooldown = 4.8f;
        public float LungeTelegraphTimer;
        public float LungeTelegraphMax = 0.72f;
        public float LungeActiveTimer;
        public float SporeBurstCooldown = 6.5f;
        public float SpecialCooldown = 5.5f;
        public float PhaseBlinkFlash;
        public Vec2 LungeDir;
        public float Integrity = 100f;
        public float PulsePhase;
        public float SquishTimer;
        public float ChilledTimer;

        /// <summary>0 = idle, 0..1 = wind-up progression (0..0.45 coil pullback, 0.45..1.0 rune lock).</summary>
        public float WindupProgress => LungeTelegraphTimer > 0f && LungeTelegraphMax > 0.01f
            ? Math.Clamp(1f - (LungeTelegraphTimer / LungeTelegraphMax), 0f, 1f)
            : 0f;

        public float WoundRatio => Math.Clamp(1f - (Integrity / 100f), 0f, 1f);
    }

    public sealed class BossTripwire
    {
        public Vec2 Start;
        public Vec2 End;
        public float TelegraphTimer;
        public float ActiveTimer;
        public bool IsLive => TelegraphTimer <= 0f && ActiveTimer > 0f;
    }

    public sealed class MythicCoreEntity
    {
        public MythicCoreId Id;
        public GridPoint Cell;
        public Vec2 Position;
        public float PulsePhase;
    }

    public sealed class StageHazardEntity
    {
        public StageHazardKind Kind;
        public Vec2 Position;
        public Vec2 Velocity;
        public float Radius = 4.2f;
        public float PulsePhase;
        public float ActionTimer = 3.5f;
    }

    public sealed class ArcBoltVisual
    {
        public Vec2 From;
        public Vec2 To;
        public float LifeTimer = 0.24f;
    }

    public sealed class EnzymeGem
    {
        public Vec2 Position;
        public Vec2 Velocity;
        public int Value = 4;
        public float Age;
    }

    public sealed class VirusEntity
    {
        public VirusKind Kind;
        public Vec2 Position;
        public Vec2 Velocity;
        public float Radius = 2.4f;
        public float Speed = 13.0f;
        public float WobblePhase;
        public float ActionTimer;
        public float TelegraphTimer;
        public Vec2 TargetDir;
        public Vec2 WarpTarget;
        public float ShockRingTimer;
        public float ShockRingRadius;
        public int Generation; // For MitosisBlob (0 = can split once, 1 = daughter)
        public int Hp = 1;
        public bool IsElite;
        public float ChilledTimer; // Chilled by Cryo-Wake trail mutation!
        public bool IsSiphoning; // LeechDrainer actively siphoning player shield
        public float GravityPulseTimer; // VortexMaw active pull pulse timer
        public Vec2 LinkTargetPos; // PrismWeaver target virus link position
        public float LinkVisualTimer; // PrismWeaver visual link telegraph fade
        public List<Vec2> BodySegments { get; } = new List<Vec2>(6); // For NecroCreeper segmented worm
    }

    public sealed class VirusProjectile
    {
        public Vec2 Position;
        public Vec2 Velocity;
        public float Radius = 0.85f;
        public float LifeTimer = 5.5f;
        public bool FromBoss;
    }

    public sealed class PlayerBolt
    {
        public Vec2 Position;
        public Vec2 Velocity;
        public float Radius = 0.9f;
        public float LifeTimer = 3.2f;
        public bool FromTurret;
    }

    public sealed class BioTurretEntity
    {
        public GridPoint Cell;
        public Vec2 Position;
        public float FireCooldown = 0.6f;
        public float AimAngle;
        public float PulsePhase;
    }

    public sealed class PhageCrawler
    {
        public GridPoint Cell;
        public Vec2 VisualPos;
        public CardinalDir Dir;
        public bool Clockwise;
        public float SpeedCellsPerSec = 17.0f;
        public float StepAccumulator;
    }

    public sealed class BioNodeEntity
    {
        public BioNodeType Type;
        public GridPoint Cell;
        public Vec2 Position;
        public float PulsePhase;
    }

    public sealed class BioDecoyEntity
    {
        public Vec2 Position;
        public float LifeTimer = 2.4f;
        public float MaxLife = 2.4f;
    }

    public sealed class BileSweepState
    {
        public bool IsHorizontal;
        public float BandPos;       // Normalized 0..1 position across board
        public float HalfWidthCells = 5.5f;
        public float CooldownTimer = 6.5f;
        public float TelegraphTimer;
        public float ActiveTimer;
        public bool IsTelegraphing => TelegraphTimer > 0f;
        public bool IsActive => TelegraphTimer <= 0f && ActiveTimer > 0f;
    }

    public sealed class ViralFuse
    {
        public bool Active;
        public float TrailIndexFloat;
        public Vec2 Position;
        public float SpeedCellsPerSec = 40.0f;
    }

    public sealed class TrailChaseState
    {
        public bool Active;
        public int StartIndex;
        public float HeadIndexFloat;
        public Vec2 Position;
        public Vec2 OriginPos;
        public float SpeedCellsPerSec = 42.0f;
        public string KillerName = string.Empty;
        public string CauseSummary = string.Empty;
        public string CounterTip = string.Empty;

        public void Reset()
        {
            Active = false;
            StartIndex = 0;
            HeadIndexFloat = 0f;
            Position = default;
            OriginPos = default;
            KillerName = string.Empty;
            CauseSummary = string.Empty;
            CounterTip = string.Empty;
        }
    }

    public sealed class RegrowthController
    {
        public float CooldownTimer;
        public float TelegraphTimer;
        public bool IsTelegraphing => TelegraphTimer > 0f;
        public List<GridPoint> PendingCells { get; } = new List<GridPoint>(64);

        public void Reset(GameConfig config)
        {
            CooldownTimer = config.RegrowthIntervalSec;
            TelegraphTimer = 0f;
            PendingCells.Clear();
        }

        public void Cancel(BoardGrid board)
        {
            if (PendingCells.Count > 0)
            {
                board.ClearRegrowthWarnings();
                PendingCells.Clear();
            }
            TelegraphTimer = 0f;
        }

        public bool Update(float dt, BoardGrid board, BossEntity boss, GameConfig config, List<SimEvent> events, bool frozen)
        {
            if (frozen) return false;

            if (TelegraphTimer > 0f)
            {
                TelegraphTimer -= dt;
                if (TelegraphTimer <= 0f)
                {
                    int regrown = 0;
                    for (int i = 0; i < PendingCells.Count; i++)
                    {
                        GridPoint p = PendingCells[i];
                        if (board.InBounds(p) && board.Get(p) == CellState.Healing)
                        {
                            board.SetRaw(p, CellState.Infected);
                            regrown++;
                        }
                    }

                    board.ClearRegrowthWarnings();
                    PendingCells.Clear();
                    CooldownTimer = config.RegrowthIntervalSec;

                    if (regrown > 0)
                    {
                        board.RecountAndRebuildPerimeter();
                        events.Add(new SimEvent
                        {
                            Kind = "regrowth_execute",
                            Position = boss.Position,
                            Value = regrown,
                            Label = "TISSUE RE-INFECTED!"
                        });
                        return true;
                    }
                }
                return false;
            }

            CooldownTimer -= dt;
            if (CooldownTimer <= 0f)
            {
                if (TrySelectRegrowthCluster(board, boss.Position, config.RegrowthMaxCells))
                {
                    TelegraphTimer = config.RegrowthTelegraphSec;
                    events.Add(new SimEvent
                    {
                        Kind = "regrowth_warn",
                        Position = new Vec2(PendingCells[0].X + 0.5f, PendingCells[0].Y + 0.5f),
                        Value = PendingCells.Count,
                        Label = "REGROWTH DETECTED"
                    });
                }
                else
                {
                    CooldownTimer = 3.0f;
                }
            }

            return false;
        }

        public bool TrySelectRegrowthCluster(BoardGrid board, Vec2 origin, int maxCells)
        {
            PendingCells.Clear();
            GridPoint bestSeed = default;
            float bestDistSq = float.MaxValue;
            bool found = false;

            for (int y = 1; y < board.Height - 1; y++)
            {
                for (int x = 1; x < board.Width - 1; x++)
                {
                    if (board.Get(x, y) != CellState.Healing) continue;
                    if (!TouchesInfected4Way(board, x, y)) continue;

                    float dx = x + 0.5f - origin.X;
                    float dy = y + 0.5f - origin.Y;
                    float dSq = dx * dx + dy * dy;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestSeed = new GridPoint(x, y);
                        found = true;
                    }
                }
            }

            if (!found) return false;

            var visited = new HashSet<GridPoint> { bestSeed };
            var queue = new Queue<GridPoint>();
            queue.Enqueue(bestSeed);

            while (queue.Count > 0 && PendingCells.Count < maxCells)
            {
                GridPoint curr = queue.Dequeue();
                PendingCells.Add(curr);
                board.SetRegrowthWarning(curr.X, curr.Y, true);

                TryAddHealing(board, curr.Step(CardinalDir.Up), visited, queue);
                TryAddHealing(board, curr.Step(CardinalDir.Down), visited, queue);
                TryAddHealing(board, curr.Step(CardinalDir.Left), visited, queue);
                TryAddHealing(board, curr.Step(CardinalDir.Right), visited, queue);
            }

            return PendingCells.Count > 0;
        }

        public static bool TouchesInfected4Way(BoardGrid board, int x, int y) =>
            board.IsInfected(x + 1, y) ||
            board.IsInfected(x - 1, y) ||
            board.IsInfected(x, y + 1) ||
            board.IsInfected(x, y - 1);

        private static void TryAddHealing(BoardGrid board, GridPoint p, HashSet<GridPoint> visited, Queue<GridPoint> queue)
        {
            if (!board.InBounds(p) || visited.Contains(p)) return;
            if (board.Get(p) != CellState.Healing) return;
            visited.Add(p);
            queue.Enqueue(p);
        }
    }
}

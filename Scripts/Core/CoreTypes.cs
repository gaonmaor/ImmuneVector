using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public enum CellState : byte
    {
        OuterMembrane = 0,
        Infected = 1,
        Trail = 2,
        Healing = 3,
        Cauterized = 4
    }

    public enum CardinalDir : byte
    {
        None = 0,
        Up = 1,
        Down = 2,
        Left = 3,
        Right = 4
    }

    public enum DiveMode : byte
    {
        ModernPushToDive = 0,
        ClassicHoldToDive = 1
    }

    public enum BioNodeType : byte
    {
        CryoStasis = 0,
        HyperScalpel = 1,
        ClotAegis = 2,
        AntibodyLaser = 3,
        LysosomeBomb = 4,
        BioTurret = 5,
        VitalCell = 6
    }

    public enum VirusKind : byte
    {
        SporeMite = 0,      // Flagella swimming bacterium
        PhageHunter = 1,    // T4 Bacteriophage trail hunter
        Spitter = 2,        // Spiked Coronavirus projectile shooter
        MitosisBlob = 3,    // Translucent splitting amoeba
        NecroCreeper = 4,   // Segmented viral worm that gnaws Healing walls
        CarapaceCoccus = 5, // Armored chitin coccus emitting telegraphed Shock-Rings (Stage 3+)
        PhaseLancer = 6,    // Electric-violet plasma dart that telegraphs & warps (Stage 4+)
        BroodCarrier = 7,   // Heavy mother-sac birthing Spore Mites (Stage 6+)
        LeechDrainer = 8,   // Siphon Leech draining shield & accelerating red chase (Stage 5+)
        VortexMaw = 9,      // Gravity Maw pulsing pull field & firing radial bolts (Stage 7+)
        TrailStalker = 10,  // Scarab Slicer steering into active trail for fast red chase (Stage 9+)
        PrismWeaver = 11    // Mirror Prism linking nearby viruses with live laser wire (Stage 11+)
    }

    public enum SimPhase : byte
    {
        Title = 0,
        Playing = 1,
        Paused = 2,
        StageClear = 3,
        GameOver = 4,
        MutationDraft = 5
    }

    public sealed class KillInfo
    {
        public string KillerName { get; init; } = string.Empty;
        public string CauseSummary { get; init; } = string.Empty;
        public string CounterTip { get; init; } = string.Empty;
        public Vec2 ImpactPos { get; init; }
        public Vec2 KillerPos { get; init; }
        public bool WasTrailSever { get; init; }
        public bool IsFatalGameOver { get; init; }
        public List<GridPoint> FrozenTrailSnapshot { get; } = new List<GridPoint>();
    }

    public readonly struct GridPoint : IEquatable<GridPoint>
    {
        public readonly int X;
        public readonly int Y;

        public GridPoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        public GridPoint Step(CardinalDir dir) => dir switch
        {
            CardinalDir.Up => new GridPoint(X, Y - 1),
            CardinalDir.Down => new GridPoint(X, Y + 1),
            CardinalDir.Left => new GridPoint(X - 1, Y),
            CardinalDir.Right => new GridPoint(X + 1, Y),
            _ => this
        };

        public static CardinalDir Opposite(CardinalDir dir) => dir switch
        {
            CardinalDir.Up => CardinalDir.Down,
            CardinalDir.Down => CardinalDir.Up,
            CardinalDir.Left => CardinalDir.Right,
            CardinalDir.Right => CardinalDir.Left,
            _ => CardinalDir.None
        };

        public bool Equals(GridPoint other) => X == other.X && Y == other.Y;
        public override bool Equals(object? obj) => obj is GridPoint other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public static bool operator ==(GridPoint a, GridPoint b) => a.Equals(b);
        public static bool operator !=(GridPoint a, GridPoint b) => !a.Equals(b);
        public override string ToString() => $"({X},{Y})";
    }

    public readonly struct Vec2
    {
        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float LengthSquared => X * X + Y * Y;
        public float Length => MathF.Sqrt(LengthSquared);

        public Vec2 Normalized()
        {
            float len = Length;
            return len > 0.0001f ? new Vec2(X / len, Y / len) : new Vec2(1f, 0f);
        }

        public static float DistanceSquared(Vec2 a, Vec2 b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);
    }

    public struct InputSnapshot
    {
        public CardinalDir MoveDir;
        public bool OverdriveHeld;
        public bool AbilityPressed;
        public bool CancelCutPressed;
    }

    public sealed class CutResult
    {
        public int CellsClaimed;
        public float PercentClaimed;
        public bool IsCauterized;
        public Vec2 CenterOfMass;
        public int ExcisedViruses;
        public string BioReactionName { get; set; } = string.Empty;
        public List<BioNodeType> CollectedNodes { get; } = new List<BioNodeType>();
        public List<GridPoint> ClaimedCells { get; } = new List<GridPoint>();
    }

    public sealed class SimEvent
    {
        public required string Kind { get; init; }
        public Vec2 Position { get; init; }
        public float Value { get; init; }
        public bool Flag { get; init; }
        public string Label { get; init; } = string.Empty;
    }

    public sealed class GameConfig
    {
        public int GridWidth { get; set; } = 120;
        public int GridHeight { get; set; } = 100;
        public float ClearTargetPercent { get; set; } = 80.0f;
        public float BaseCauterizeThreshold { get; set; } = 15.0f;
        public float OverdriveCauterizeThreshold { get; set; } = 11.0f;
        public float PerimeterSpeedCellsPerSec { get; set; } = 44.0f;
        public float CutSpeedCellsPerSec { get; set; } = 35.0f;
        public float OverdriveMultiplier { get; set; } = 1.38f;
        public float TurnSnapWindowSec { get; set; } = 0.18f;
        public float MaxShield { get; set; } = 100.0f;
        public float ShieldDrainPerSec { get; set; } = 4.2f;
        public float ClotPulseDuration { get; set; } = 1.25f;
        public float ClotPulseCooldown { get; set; } = 6.5f;
        public float RegrowthIntervalSec { get; set; } = 8.5f;
        public float RegrowthTelegraphSec { get; set; } = 2.4f;
        public int RegrowthMaxCells { get; set; } = 30;
        public float HitFreezeDurationSec { get; set; } = 1.05f;
        public DiveMode DiveMode { get; set; } = DiveMode.ModernPushToDive;
    }
}

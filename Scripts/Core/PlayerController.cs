using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public sealed class PlayerController
    {
        public GridPoint GridPos { get; private set; }
        public Vec2 VisualPos { get; private set; }
        public CardinalDir FacingDir { get; private set; } = CardinalDir.Right;
        public CardinalDir ActiveMoveDir { get; private set; } = CardinalDir.None;
        public bool IsCutting { get; private set; }
        public bool IsOverdriveActive { get; private set; }
        public bool BlockedBySelfTrap { get; private set; }
        public float Shield { get; private set; }
        public float InvulnerableTimer { get; private set; }
        public float ClotPulseTimer { get; private set; }
        public float ClotPulseCooldownTimer { get; private set; }
        public float HyperScalpelTimer { get; private set; }
        public float AntibodyLaserTimer { get; private set; }
        public float LaserFireCooldown { get; private set; }
        public bool HasClotAegis { get; private set; }
        public float IdleWhileCuttingSec { get; private set; }
        public GridPoint TrailOrigin { get; private set; }
        public GridPoint? FrameTarget { get; private set; }

        public List<GridPoint> TrailCells { get; } = new List<GridPoint>(512);

        private CardinalDir _bufferedDir = CardinalDir.None;
        private float _bufferTimer;
        private float _stepAccumulator;
        private GridPoint _prevGridPos;
        private float _stepProgress = 1f;

        public bool IsFilamentShielded => ClotPulseTimer > 0f || HasClotAegis;

        public void Reset(BoardGrid board, GameConfig config)
        {
            GridPos = new GridPoint(board.Width / 2, board.Height - 1);
            _prevGridPos = GridPos;
            VisualPos = new Vec2(GridPos.X + 0.5f, GridPos.Y + 0.5f);
            FacingDir = CardinalDir.Right;
            ActiveMoveDir = CardinalDir.None;
            IsCutting = false;
            IsOverdriveActive = false;
            BlockedBySelfTrap = false;
            Shield = config.MaxShield;
            InvulnerableTimer = 1.5f;
            ClotPulseTimer = 0f;
            ClotPulseCooldownTimer = 0f;
            HyperScalpelTimer = 0f;
            AntibodyLaserTimer = 0f;
            LaserFireCooldown = 0f;
            HasClotAegis = false;
            IdleWhileCuttingSec = 0f;
            FrameTarget = null;
            _bufferedDir = CardinalDir.None;
            _bufferTimer = 0f;
            _stepAccumulator = 0f;
            _stepProgress = 1f;
            TrailCells.Clear();
        }

        public void RespawnOnPerimeter(BoardGrid board, GameConfig config)
        {
            board.ClearTrailToInfected(TrailCells);
            GridPos = board.FindNearestPerimeterCell(TrailOrigin);
            _prevGridPos = GridPos;
            VisualPos = new Vec2(GridPos.X + 0.5f, GridPos.Y + 0.5f);
            IsCutting = false;
            BlockedBySelfTrap = false;
            IdleWhileCuttingSec = 0f;
            FrameTarget = null;
            ActiveMoveDir = CardinalDir.None;
            _bufferedDir = CardinalDir.None;
            _bufferTimer = 0f;
            _stepAccumulator = 0f;
            _stepProgress = 1f;
            Shield = config.MaxShield;
            InvulnerableTimer = 2.0f;
        }

        public void CancelCutToSafety(BoardGrid board)
        {
            if (!IsCutting) return;
            board.ClearTrailToInfected(TrailCells);
            GridPos = board.FindNearestPerimeterCell(TrailOrigin);
            _prevGridPos = GridPos;
            VisualPos = new Vec2(GridPos.X + 0.5f, GridPos.Y + 0.5f);
            IsCutting = false;
            IsOverdriveActive = false;
            BlockedBySelfTrap = false;
            IdleWhileCuttingSec = 0f;
            FrameTarget = null;
            ActiveMoveDir = CardinalDir.None;
            _bufferedDir = CardinalDir.None;
            _bufferTimer = 0f;
            _stepAccumulator = 0f;
            _stepProgress = 1f;
            InvulnerableTimer = MathF.Max(InvulnerableTimer, 0.30f);
        }

        public void SnapToSafePerimeter(BoardGrid board)
        {
            if (IsCutting) return;
            if (!board.IsPerimeter(GridPos))
            {
                GridPos = board.FindNearestPerimeterCell(GridPos);
                _prevGridPos = GridPos;
                VisualPos = new Vec2(GridPos.X + 0.5f, GridPos.Y + 0.5f);
            }
        }

        public void GrantHyperScalpel(float durationSec) => HyperScalpelTimer = MathF.Max(HyperScalpelTimer, durationSec);
        public void GrantAntibodyLaser(float durationSec) => AntibodyLaserTimer = MathF.Max(AntibodyLaserTimer, durationSec);
        public void GrantClotAegis() => HasClotAegis = true;

        public void SetFrameTarget(GridPoint target, BoardGrid board)
        {
            if (IsCutting) return;
            GridPoint snapped = board.FindNearestPerimeterCell(target);
            if (snapped == GridPos)
            {
                FrameTarget = null;
                return;
            }
            FrameTarget = snapped;
            _bufferedDir = CardinalDir.None;
            _bufferTimer = 0f;
        }

        public void ClearFrameTarget()
        {
            FrameTarget = null;
        }

        public bool TryFireAntibodyLaser(float dt)
        {
            if (LaserFireCooldown > 0f)
                LaserFireCooldown = MathF.Max(0f, LaserFireCooldown - dt);

            if (AntibodyLaserTimer <= 0f || IsCutting || LaserFireCooldown > 0f)
                return false;

            LaserFireCooldown = 0.24f;
            return true;
        }

        public bool TryConsumeFilamentShield()
        {
            if (ClotPulseTimer > 0f)
                return true;

            if (HasClotAegis)
            {
                HasClotAegis = false;
                InvulnerableTimer = MathF.Max(InvulnerableTimer, 0.7f);
                return true;
            }

            return false;
        }

        public bool DrainPerimeterShield(float amount)
        {
            if (InvulnerableTimer > 0f) return true;
            if (Shield > 0f)
            {
                Shield = MathF.Max(0f, Shield - amount);
                InvulnerableTimer = 0.65f;
                return true;
            }
            return false;
        }

        public void RestoreShield(float amount, GameConfig config)
        {
            Shield = MathF.Min(config.MaxShield, Shield + amount);
        }

        public bool Step(
            float dt,
            InputSnapshot input,
            BoardGrid board,
            GameConfig config,
            out bool cutCompleted,
            out bool turnedCorner,
            out bool abilityActivated,
            bool feverActive = false,
            float speedMult = 1.0f,
            float shieldDrainMult = 1.0f,
            float clotDurationBonus = 0f,
            float clotCooldownMult = 1.0f)
        {
            cutCompleted = false;
            turnedCorner = false;
            abilityActivated = false;
            BlockedBySelfTrap = false;

            if (InvulnerableTimer > 0f) InvulnerableTimer = MathF.Max(0f, InvulnerableTimer - dt);
            if (ClotPulseTimer > 0f) ClotPulseTimer = MathF.Max(0f, ClotPulseTimer - dt);
            if (ClotPulseCooldownTimer > 0f) ClotPulseCooldownTimer = MathF.Max(0f, ClotPulseCooldownTimer - dt);
            if (HyperScalpelTimer > 0f) HyperScalpelTimer = MathF.Max(0f, HyperScalpelTimer - dt);
            if (AntibodyLaserTimer > 0f) AntibodyLaserTimer = MathF.Max(0f, AntibodyLaserTimer - dt);

            if (input.AbilityPressed && ClotPulseCooldownTimer <= 0f)
            {
                ClotPulseTimer = config.ClotPulseDuration + clotDurationBonus;
                ClotPulseCooldownTimer = MathF.Max(1.5f, config.ClotPulseCooldown * clotCooldownMult);
                abilityActivated = true;
            }

            if (input.MoveDir != CardinalDir.None)
            {
                // Manual steering immediately overrides any tapped frame waypoint!
                FrameTarget = null;
                _bufferedDir = input.MoveDir;
                _bufferTimer = config.TurnSnapWindowSec;
            }
            else if (_bufferTimer > 0f)
            {
                _bufferTimer = MathF.Max(0f, _bufferTimer - dt);
                if (_bufferTimer <= 0f) _bufferedDir = CardinalDir.None;
            }

            if (IsCutting)
                FrameTarget = null;

            IsOverdriveActive = IsCutting && (input.OverdriveHeld || HyperScalpelTimer > 0f);

            if (!IsCutting)
            {
                Shield = MathF.Max(0f, Shield - config.ShieldDrainPerSec * shieldDrainMult * dt);
            }

            float baseSpeed = (IsCutting ? config.CutSpeedCellsPerSec : config.PerimeterSpeedCellsPerSec) * speedMult;
            if (IsCutting && input.OverdriveHeld)
                baseSpeed *= config.OverdriveMultiplier;
            if (HyperScalpelTimer > 0f)
                baseSpeed *= 1.32f;
            if (feverActive)
                baseSpeed *= 1.18f;

            _stepAccumulator += baseSpeed * dt;
            bool movedAnyStep = false;

            // Cap substeps per frame so physics stays deterministic even on hitch frames.
            int maxSubSteps = 4;
            while (_stepAccumulator >= 1f && maxSubSteps-- > 0)
            {
                CardinalDir chosen = ChooseNextDirection(input, board, config);
                if (chosen == CardinalDir.None)
                {
                    _stepAccumulator = 0f;
                    _stepProgress = 1f;
                    break;
                }

                _stepAccumulator -= 1f;
                if (ActiveMoveDir != CardinalDir.None && chosen != ActiveMoveDir)
                    turnedCorner = true;

                GridPoint next = GridPos.Step(chosen);
                _prevGridPos = GridPos;
                ActiveMoveDir = chosen;
                FacingDir = chosen;

                if (!IsCutting)
                {
                    if (board.IsInfected(next))
                    {
                        TrailOrigin = GridPos;
                        IsCutting = true;
                        InvulnerableTimer = 0f; // Spawn/respawn protection ends immediately upon launching a cut!
                        IdleWhileCuttingSec = 0f;
                        TrailCells.Clear();
                        GridPos = next;
                        board.SetRaw(next, CellState.Trail);
                        TrailCells.Add(next);
                        movedAnyStep = true;
                    }
                    else if (board.IsPerimeter(next))
                    {
                        GridPos = next;
                        if (FrameTarget.HasValue && GridPos == FrameTarget.Value)
                            FrameTarget = null;
                        movedAnyStep = true;
                    }
                }
                else
                {
                    if (board.IsInfected(next))
                    {
                        GridPos = next;
                        board.SetRaw(next, CellState.Trail);
                        TrailCells.Add(next);
                        IdleWhileCuttingSec = 0f;
                        movedAnyStep = true;
                    }
                    else if (board.IsSafe(next))
                    {
                        GridPos = next;
                        IsCutting = false;
                        IdleWhileCuttingSec = 0f;
                        cutCompleted = true;
                        movedAnyStep = true;
                        _stepAccumulator = 0f;
                        break;
                    }
                }

                if (chosen == _bufferedDir)
                {
                    _bufferedDir = CardinalDir.None;
                    _bufferTimer = 0f;
                }
            }

            if (IsCutting && !movedAnyStep)
            {
                IdleWhileCuttingSec += dt;
                CardinalDir intended = _bufferedDir != CardinalDir.None ? _bufferedDir : input.MoveDir;
                if (intended != CardinalDir.None && intended != GridPoint.Opposite(ActiveMoveDir))
                {
                    GridPoint next = GridPos.Step(intended);
                    if (board.IsInfected(next) && !board.CanReachSafeAfterStepping(GridPos, next))
                        BlockedBySelfTrap = true;
                }
            }
            else if (!IsCutting)
            {
                IdleWhileCuttingSec = 0f;
            }

            _stepProgress = movedAnyStep ? Math.Clamp(_stepAccumulator, 0f, 1f) : 1f;
            float vx = _prevGridPos.X + (GridPos.X - _prevGridPos.X) * _stepProgress + 0.5f;
            float vy = _prevGridPos.Y + (GridPos.Y - _prevGridPos.Y) * _stepProgress + 0.5f;
            VisualPos = new Vec2(vx, vy);

            return movedAnyStep;
        }

        private CardinalDir ChooseNextDirection(InputSnapshot input, BoardGrid board, GameConfig config)
        {
            // Priority 1: Buffered Turn-Snap direction if valid right now.
            if (_bufferedDir != CardinalDir.None && CanStepInDirection(_bufferedDir, input.OverdriveHeld, board, config))
                return _bufferedDir;

            // Priority 2: Direct currently held direction.
            if (input.MoveDir != CardinalDir.None && CanStepInDirection(input.MoveDir, input.OverdriveHeld, board, config))
                return input.MoveDir;

            // Priority 3: While holding a perpendicular buffered turn on the perimeter,
            // keep gliding along the current wall until the corner arrives (Turn-Snap!).
            if (!IsCutting && _bufferedDir != CardinalDir.None && ActiveMoveDir != CardinalDir.None &&
                _bufferedDir != GridPoint.Opposite(ActiveMoveDir) &&
                CanStepInDirection(ActiveMoveDir, input.OverdriveHeld, board, config))
            {
                return ActiveMoveDir;
            }

            // Priority 4: Auto-drive smoothly along the safe perimeter toward tapped FrameTarget!
            if (!IsCutting && FrameTarget.HasValue)
            {
                if (GridPos == FrameTarget.Value)
                {
                    FrameTarget = null;
                    return CardinalDir.None;
                }
                CardinalDir autoDir = board.GetNextPerimeterStepToward(GridPos, FrameTarget.Value);
                if (autoDir != CardinalDir.None && board.IsPerimeter(GridPos.Step(autoDir)))
                    return autoDir;
                FrameTarget = null;
            }

            return CardinalDir.None;
        }

        private bool CanStepInDirection(CardinalDir dir, bool diveHeld, BoardGrid board, GameConfig config)
        {
            if (dir == CardinalDir.None) return false;
            GridPoint next = GridPos.Step(dir);
            if (!board.InBounds(next)) return false;

            if (!IsCutting)
            {
                if (board.IsPerimeter(next)) return true;
                if (board.IsInfected(next))
                {
                    return config.DiveMode == DiveMode.ModernPushToDive || diveHeld;
                }
                return false;
            }

            // While cutting: anti-180° self-reversal guard so stick/thumb jitter never kills you.
            if (ActiveMoveDir != CardinalDir.None && dir == GridPoint.Opposite(ActiveMoveDir))
                return false;

            if (board.IsInfected(next)) return board.CanReachSafeAfterStepping(GridPos, next);
            if (board.IsSafe(next)) return true;

            // Cannot walk onto own trail.
            return false;
        }
    }
}

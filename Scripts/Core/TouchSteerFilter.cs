using System;

namespace ImmuneVector.Core
{
    /// <summary>
    /// Calm, hysteresis-stabilized Direct Finger-Follow steering filter for touch controls.
    /// Prevents tiny resting-thumb jitters, diagonal wobbles, curved-thumb drift, and rapid
    /// 1-cell zig-zags while keeping intentional swipes and crisp 90-degree turns responsive.
    /// </summary>
    public sealed class TouchSteerFilter
    {
        public CardinalDir CurrentDir { get; private set; } = CardinalDir.None;
        public Vec2 AnchorPos { get; private set; }
        public Vec2 FingerPos { get; private set; }
        public bool HasDragged { get; private set; }
        public bool IsDragging { get; private set; }
        public float TurnCooldownRemaining { get; private set; }
        public float ViewportMinDim { get; private set; } = 680f;

        private Vec2 _prevPos;

        public float Scale => Math.Clamp(ViewportMinDim / 680f, 1.0f, 1.45f);
        public float InitialDeadzonePx => 46f * Scale;
        public float TurnThresholdPx => 52f * Scale;
        public float SameDirTrailPx => 18f * Scale;
        public const float InitialAxisDominance = 1.45f;
        public const float TurnAxisDominance = 1.70f;
        public const float TurnCooldownSec = 0.16f;
        public const float MicroNoisePx = 2.5f;

        public void BeginTouch(Vec2 pos, float viewportMinDim = 680f)
        {
            ViewportMinDim = viewportMinDim > 1f ? viewportMinDim : 680f;
            CurrentDir = CardinalDir.None;
            AnchorPos = pos;
            FingerPos = pos;
            _prevPos = pos;
            HasDragged = false;
            IsDragging = false;
            TurnCooldownRemaining = 0f;
        }

        public void Tick(float dt)
        {
            if (dt > 0f && TurnCooldownRemaining > 0f)
                TurnCooldownRemaining = MathF.Max(0f, TurnCooldownRemaining - dt);
        }

        public void EndTouch()
        {
            Reset();
        }

        public void Reset()
        {
            CurrentDir = CardinalDir.None;
            HasDragged = false;
            IsDragging = false;
            TurnCooldownRemaining = 0f;
        }

        public bool UpdateDrag(Vec2 pos, out CardinalDir turnedTo)
        {
            turnedTo = CardinalDir.None;

            Vec2 step = pos - _prevPos;
            if (step.Length < MicroNoisePx)
                return false;

            _prevPos = pos;
            FingerPos = pos;

            Vec2 delta = pos - AnchorPos;
            float dist = delta.Length;

            if (CurrentDir == CardinalDir.None)
            {
                if (dist < InitialDeadzonePx)
                    return false;

                float ax = MathF.Abs(delta.X);
                float ay = MathF.Abs(delta.Y);
                float major = MathF.Max(ax, ay);
                float minor = MathF.Min(ax, ay);

                // Ignore ambiguous ~45-degree micro-wobbles unless dragged well past the deadzone.
                if (major < minor * InitialAxisDominance && dist < InitialDeadzonePx * 1.55f)
                    return false;

                CardinalDir next = ax >= ay
                    ? (delta.X >= 0f ? CardinalDir.Right : CardinalDir.Left)
                    : (delta.Y >= 0f ? CardinalDir.Down : CardinalDir.Up);

                CurrentDir = next;
                HasDragged = true;
                IsDragging = true;
                AnchorPos = pos;
                TurnCooldownRemaining = TurnCooldownSec;
                turnedTo = next;
                return true;
            }

            // Moving along an already-active cardinal direction:
            // When the finger keeps moving forward faster than sideways (even along a natural
            // curved thumb arc), re-center the perpendicular anchor so slight drift never
            // accumulates into an accidental 90-degree turn.
            Vec2 fwd = DirToVec(CurrentDir);
            float stepFwd = step.X * fwd.X + step.Y * fwd.Y;
            float stepPerp = (step - fwd * stepFwd).Length;

            float forwardProj = delta.X * fwd.X + delta.Y * fwd.Y;
            Vec2 perpVec = delta - fwd * forwardProj;

            if (stepFwd > 0f && stepFwd >= stepPerp * 1.15f)
            {
                float newFwdProj = MathF.Min(forwardProj, SameDirTrailPx);
                AnchorPos = forwardProj > SameDirTrailPx
                    ? pos - fwd * newFwdProj
                    : AnchorPos + perpVec;
            }

            if (TurnCooldownRemaining > 0f)
                return false;

            delta = pos - AnchorPos;
            float tax = MathF.Abs(delta.X);
            float tay = MathF.Abs(delta.Y);
            float tMajor = MathF.Max(tax, tay);
            float tMinor = MathF.Min(tax, tay);

            CardinalDir cand = tax >= tay
                ? (delta.X >= 0f ? CardinalDir.Right : CardinalDir.Left)
                : (delta.Y >= 0f ? CardinalDir.Down : CardinalDir.Up);

            if (cand == CurrentDir)
                return false;

            bool farEnough = tMajor >= TurnThresholdPx;
            bool clearAxis = tMajor >= tMinor * TurnAxisDominance || tMajor >= TurnThresholdPx * 1.65f;
            if (!farEnough || !clearAxis)
                return false;

            CurrentDir = cand;
            AnchorPos = pos;
            TurnCooldownRemaining = TurnCooldownSec;
            turnedTo = cand;
            return true;
        }

        private static Vec2 DirToVec(CardinalDir dir) => dir switch
        {
            CardinalDir.Up => new Vec2(0f, -1f),
            CardinalDir.Down => new Vec2(0f, 1f),
            CardinalDir.Left => new Vec2(-1f, 0f),
            CardinalDir.Right => new Vec2(1f, 0f),
            _ => new Vec2(0f, 0f)
        };
    }
}

using System;
using Godot;
using ImmuneVector.Core;

namespace ImmuneVector.InputSystem
{
    /// <summary>
    /// Direct Finger-Follow & Frame-Tap touch controller (zero directional arrow buttons!).
    /// - Drag anywhere on the screen: the Nanobot immediately follows your finger's movement direction.
    /// - Press/tap on the arena frame (or any walkable perimeter edge): the Nanobot auto-drives around
    ///   the frame to that exact point!
    /// - Optional sleek floating corner pills (CLOT / BOOST) on touch devices take zero layout space
    ///   from the maximized arena; holding a 2nd finger anywhere also engages Overdrive Boost.
    /// </summary>
    public partial class TouchDeck : Control
    {
        public bool ShowActionPills { get; set; }
        public CardinalDir CurrentDir { get; private set; } = CardinalDir.None;
        public bool OverdriveHeld { get; private set; }

        private int _moveTouchId = -1;
        private int _boostTouchId = -1;
        private int _abilityTouchId = -1;
        private Vector2 _touchStartPos;
        private Vector2 _dragAnchorPos;
        private Vector2 _fingerPos;
        private bool _hasDragged;
        private bool _isDraggingNow;
        private bool _abilityJustPressed;
        private bool _cancelCutRequested;
        private float _abilityCooldownRatio;
        private bool _abilityActive;
        private DiveMode _diveMode = DiveMode.ModernPushToDive;

        private Rect2 _arenaRect;
        private float _topHudHeight = 54f;
        private float _safeRight;
        private float _safeBottom;
        private BoardGrid? _board;
        private Vector2 _boostCenter;
        private float _boostRadius = 32f;
        private Vector2 _abilityCenter;
        private float _abilityRadius = 30f;
        private Font _labelFont = ThemeDB.FallbackFont;

        private const float DragActivatePx = 12f;
        private const float DragFollowTrailPx = 10f;
        private const float FrameTapMarginPx = 46f;

        public event Action<CardinalDir>? OnTouchTurn;
        public event Action<GridPoint>? OnFrameTapped;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            _labelFont = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
        }

        public void ConfigureArena(Rect2 arenaRect, float topHudHeight, BoardGrid board, float safeRight = 0f, float safeBottom = 0f)
        {
            _arenaRect = arenaRect;
            _topHudHeight = topHudHeight;
            _board = board;
            _safeRight = safeRight;
            _safeBottom = safeBottom;
            UpdatePillGeometry();
        }

        public void SyncState(float abilityCooldownRatio, bool abilityActive, DiveMode diveMode)
        {
            _abilityCooldownRatio = abilityCooldownRatio;
            _abilityActive = abilityActive;
            _diveMode = diveMode;
            QueueRedraw();
        }

        public bool ConsumeAbilityJustPressed()
        {
            bool v = _abilityJustPressed;
            _abilityJustPressed = false;
            return v;
        }

        public bool ConsumeCancelCutRequested()
        {
            bool v = _cancelCutRequested;
            _cancelCutRequested = false;
            return v;
        }

        public void ResetTouches()
        {
            _moveTouchId = -1;
            _boostTouchId = -1;
            _abilityTouchId = -1;
            CurrentDir = CardinalDir.None;
            OverdriveHeld = false;
            _hasDragged = false;
            _isDraggingNow = false;
            _abilityJustPressed = false;
            _cancelCutRequested = false;
            QueueRedraw();
        }

        public override void _Notification(int what)
        {
            if (what == NotificationResized)
                UpdatePillGeometry();
        }

        private void UpdatePillGeometry()
        {
            Vector2 sz = Size;
            if (sz.X <= 1f || sz.Y <= 1f) return;

            float minDim = MathF.Min(sz.X, sz.Y);
            _boostRadius = Math.Clamp(minDim * 0.058f, 30f, 44f);
            _abilityRadius = _boostRadius * 0.92f;
            float pad = 18f;
            _boostCenter = new Vector2(sz.X - _boostRadius - pad - _safeRight, sz.Y - _boostRadius - pad - _safeBottom);
            _abilityCenter = new Vector2(_boostCenter.X - _boostRadius * 2.35f, _boostCenter.Y);
        }

        public override void _Input(InputEvent @event)
        {
            if (!Visible) return;

            if (@event is InputEventScreenTouch touch)
            {
                Vector2 local = GetGlobalTransformWithCanvas().AffineInverse() * touch.Position;
                HandleTouch(touch.Index, local, touch.Pressed);
            }
            else if (@event is InputEventScreenDrag drag)
            {
                Vector2 local = GetGlobalTransformWithCanvas().AffineInverse() * drag.Position;
                HandleDrag(drag.Index, local);
            }
            else if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
            {
                // Also let desktop/browser mouse users click the frame to drive straight to that point!
                Vector2 local = GetGlobalTransformWithCanvas().AffineInverse() * mb.Position;
                if (local.Y > _topHudHeight + 4f && TryPickFrameTarget(local, out GridPoint target))
                {
                    OnFrameTapped?.Invoke(target);
                }
            }
        }

        private void HandleTouch(int id, Vector2 pos, bool pressed)
        {
            if (pressed)
            {
                // Ignore touches on the top HUD bar (Pause / Fullscreen buttons live there)
                if (pos.Y <= _topHudHeight + 2f)
                    return;

                if (ShowActionPills && _abilityTouchId == -1 && pos.DistanceTo(_abilityCenter) <= _abilityRadius * 1.35f)
                {
                    _abilityTouchId = id;
                    _abilityJustPressed = true;
                    QueueRedraw();
                    return;
                }

                if (ShowActionPills && _boostTouchId == -1 && pos.DistanceTo(_boostCenter) <= _boostRadius * 1.35f)
                {
                    _boostTouchId = id;
                    OverdriveHeld = true;
                    QueueRedraw();
                    return;
                }

                if (_moveTouchId == -1)
                {
                    _moveTouchId = id;
                    _touchStartPos = pos;
                    _dragAnchorPos = pos;
                    _fingerPos = pos;
                    _hasDragged = false;
                    _isDraggingNow = false;
                    CurrentDir = CardinalDir.None;

                    // Immediate frame-tap response: pressing directly on the frame starts driving there right away!
                    if (TryPickFrameTarget(pos, out GridPoint target))
                    {
                        OnFrameTapped?.Invoke(target);
                    }
                    QueueRedraw();
                }
                else if (_boostTouchId == -1)
                {
                    // Holding a second finger anywhere on the screen smoothly engages Overdrive Boost!
                    _boostTouchId = id;
                    OverdriveHeld = true;
                    QueueRedraw();
                }
            }
            else
            {
                if (id == _moveTouchId)
                {
                    if (!_hasDragged && TryPickFrameTarget(pos, out GridPoint target))
                    {
                        OnFrameTapped?.Invoke(target);
                    }
                    _cancelCutRequested = true;
                    _moveTouchId = -1;
                    CurrentDir = CardinalDir.None;
                    _hasDragged = false;
                    _isDraggingNow = false;
                    QueueRedraw();
                }
                else if (id == _boostTouchId)
                {
                    _boostTouchId = -1;
                    OverdriveHeld = false;
                    QueueRedraw();
                }
                else if (id == _abilityTouchId)
                {
                    _abilityTouchId = -1;
                    QueueRedraw();
                }
            }
        }

        private void HandleDrag(int id, Vector2 pos)
        {
            if (id != _moveTouchId) return;
            _fingerPos = pos;

            Vector2 delta = pos - _dragAnchorPos;
            float dist = delta.Length();
            if (dist >= DragActivatePx)
            {
                _hasDragged = true;
                _isDraggingNow = true;

                CardinalDir next = MathF.Abs(delta.X) >= MathF.Abs(delta.Y)
                    ? (delta.X >= 0f ? CardinalDir.Right : CardinalDir.Left)
                    : (delta.Y >= 0f ? CardinalDir.Down : CardinalDir.Up);

                if (next != CurrentDir)
                {
                    CurrentDir = next;
                    OnTouchTurn?.Invoke(next);
                }

                // Pull anchor smoothly behind finger so instant 90° turns need only a tiny ~12px motion!
                _dragAnchorPos = pos - delta.Normalized() * DragFollowTrailPx;
                QueueRedraw();
            }
        }

        private bool TryPickFrameTarget(Vector2 screenPos, out GridPoint target)
        {
            target = default;
            if (_board == null || _arenaRect.Size.X <= 1f || _arenaRect.Size.Y <= 1f)
                return false;

            // Check distance to the outer frame rectangle
            Rect2 outerExpanded = _arenaRect.Grow(FrameTapMarginPx);
            if (!outerExpanded.HasPoint(screenPos))
                return false;

            float fx = (screenPos.X - _arenaRect.Position.X) / _arenaRect.Size.X * _board.Width;
            float fy = (screenPos.Y - _arenaRect.Position.Y) / _arenaRect.Size.Y * _board.Height;
            int gx = Math.Clamp((int)MathF.Floor(fx), 0, _board.Width - 1);
            int gy = Math.Clamp((int)MathF.Floor(fy), 0, _board.Height - 1);

            GridPoint candidate = new GridPoint(gx, gy);
            GridPoint nearestPerim = _board.FindNearestPerimeterCell(candidate);

            // Convert nearest perimeter cell back to screen pixels to verify the tap was actually on/near the frame!
            float cellW = _arenaRect.Size.X / _board.Width;
            float cellH = _arenaRect.Size.Y / _board.Height;
            Vector2 perimScreen = _arenaRect.Position + new Vector2((nearestPerim.X + 0.5f) * cellW, (nearestPerim.Y + 0.5f) * cellH);

            bool tappedOutsideBorder = !_arenaRect.HasPoint(screenPos);
            if (tappedOutsideBorder || screenPos.DistanceTo(perimScreen) <= FrameTapMarginPx)
            {
                target = nearestPerim;
                return true;
            }

            return false;
        }

        public override void _Draw()
        {
            UpdatePillGeometry();

            // Subtle bioluminescent fingertip indicator while actively finger-dragging
            if (_isDraggingNow && CurrentDir != CardinalDir.None)
            {
                Color glow = OverdriveHeld
                    ? new Color(1.0f, 0.86f, 0.30f, 0.55f)
                    : new Color(0.36f, 0.96f, 1.0f, 0.45f);
                DrawArc(_fingerPos, 24f, 0f, Mathf.Tau, 28, glow, 2.2f, true);
                Vector2 dirVec = CurrentDir switch
                {
                    CardinalDir.Up => new Vector2(0, -1),
                    CardinalDir.Down => new Vector2(0, 1),
                    CardinalDir.Left => new Vector2(-1, 0),
                    CardinalDir.Right => new Vector2(1, 0),
                    _ => Vector2.Zero
                };
                DrawLine(_fingerPos, _fingerPos + dirVec * 32f, glow, 3.0f, true);
            }

            if (!ShowActionPills) return;

            // Sleek translucent bottom-right BOOST & CLOT pills (zero layout space stolen from arena!)
            Color boostFill = OverdriveHeld
                ? new Color(1.0f, 0.78f, 0.18f, 0.46f)
                : new Color(0.05f, 0.12f, 0.20f, 0.62f);
            Color boostRing = OverdriveHeld
                ? new Color(1.0f, 0.90f, 0.36f, 0.95f)
                : new Color(0.95f, 0.72f, 0.26f, 0.68f);
            DrawCircle(_boostCenter, _boostRadius, boostFill);
            DrawArc(_boostCenter, _boostRadius, 0f, Mathf.Tau, 32, boostRing, 2.4f, true);
            DrawCenteredLabel(_boostCenter, _diveMode == DiveMode.ModernPushToDive ? "BOOST" : "CUT", 12, Colors.White);

            bool ready = _abilityCooldownRatio <= 0.01f;
            Color pulseFill = _abilityActive
                ? new Color(0.24f, 0.96f, 0.78f, 0.48f)
                : ready
                    ? new Color(0.05f, 0.18f, 0.24f, 0.66f)
                    : new Color(0.04f, 0.07f, 0.12f, 0.52f);
            Color pulseRing = ready || _abilityActive
                ? new Color(0.28f, 0.98f, 0.84f, 0.88f)
                : new Color(0.36f, 0.48f, 0.56f, 0.40f);
            DrawCircle(_abilityCenter, _abilityRadius, pulseFill);
            DrawArc(_abilityCenter, _abilityRadius, 0f, Mathf.Tau, 32, pulseRing, 2.2f, true);
            if (!ready)
            {
                float sweep = Mathf.Tau * (1f - _abilityCooldownRatio);
                DrawArc(_abilityCenter, _abilityRadius - 3.5f, -Mathf.Pi * 0.5f, -Mathf.Pi * 0.5f + sweep, 28, new Color(0.28f, 0.98f, 0.84f, 0.72f), 2.5f, true);
            }
            DrawCenteredLabel(_abilityCenter, "CLOT", 12, ready ? Colors.White : new Color(0.7f, 0.78f, 0.84f, 0.68f));
        }

        private void DrawCenteredLabel(Vector2 center, string text, int size, Color color)
        {
            Font font = _labelFont;
            Vector2 textSize = font.GetStringSize(text, HorizontalAlignment.Center, -1, size);
            DrawString(font, center + new Vector2(-textSize.X * 0.5f, textSize.Y * 0.32f), text, HorizontalAlignment.Left, -1, size, color);
        }
    }
}

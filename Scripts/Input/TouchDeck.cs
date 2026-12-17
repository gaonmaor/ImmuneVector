using System;
using Godot;
using ImmuneVector.Core;

namespace ImmuneVector.InputSystem
{
    /// <summary>
    /// Dedicated bioluminescent touch thumb-deck supporting both 4-Way Cardinal Pad
    /// and Swipe Trackpad steering with simultaneous Overdrive & Clot Pulse multi-touch.
    /// Designed to sit cleanly below the microscope slide in portrait phone layout
    /// or in safe side margins in landscape touch mode without ever blocking playfield corners.
    /// </summary>
    public partial class TouchDeck : Control
    {
        public TouchSteeringMode SteeringMode { get; set; } = TouchSteeringMode.CardinalPad;
        public CardinalDir CurrentDir { get; private set; } = CardinalDir.None;
        public bool OverdriveHeld { get; private set; }

        private int _moveTouchId = -1;
        private int _overdriveTouchId = -1;
        private int _abilityTouchId = -1;
        private Vector2 _swipeAnchor;
        private bool _abilityJustPressed;
        private float _abilityCooldownRatio;
        private bool _abilityActive;
        private DiveMode _diveMode = DiveMode.ModernPushToDive;

        private Rect2 _padRect;
        private Vector2 _padCenter;
        private float _padRadius;
        private Vector2 _overdriveCenter;
        private float _overdriveRadius;
        private Vector2 _abilityCenter;
        private float _abilityRadius;
        private Font _labelFont = ThemeDB.FallbackFont;

        public event Action<CardinalDir>? OnTouchTurn;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            _labelFont = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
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

        public void ResetTouches()
        {
            _moveTouchId = -1;
            _overdriveTouchId = -1;
            _abilityTouchId = -1;
            CurrentDir = CardinalDir.None;
            OverdriveHeld = false;
            _abilityJustPressed = false;
            QueueRedraw();
        }

        public override void _Notification(int what)
        {
            if (what == NotificationResized)
                UpdateLayoutGeometry();
        }

        private void UpdateLayoutGeometry()
        {
            Vector2 sz = Size;
            if (sz.X <= 1f || sz.Y <= 1f) return;

            bool wideDeck = sz.X > sz.Y * 2.1f;
            float baseScale = wideDeck ? MathF.Min(sz.Y * 0.42f, 92f) : MathF.Min(sz.Y * 0.36f, sz.X * 0.22f);
            _padRadius = Math.Clamp(baseScale, 52f, 96f);
            _padCenter = new Vector2(_padRadius + 28f, sz.Y * 0.52f);
            _padRect = new Rect2(_padCenter - new Vector2(_padRadius * 1.45f, _padRadius * 1.45f), new Vector2(_padRadius * 2.9f, _padRadius * 2.9f));

            _overdriveRadius = _padRadius * 0.68f;
            _abilityRadius = _padRadius * 0.54f;

            _overdriveCenter = new Vector2(sz.X - _overdriveRadius - 28f, sz.Y * 0.58f);
            _abilityCenter = new Vector2(_overdriveCenter.X - _overdriveRadius * 1.55f, sz.Y * 0.36f);
        }

        public override void _Input(InputEvent @event)
        {
            if (!Visible) return;
            UpdateLayoutGeometry();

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
        }

        private void HandleTouch(int id, Vector2 pos, bool pressed)
        {
            if (pressed)
            {
                if (_overdriveTouchId == -1 && pos.DistanceTo(_overdriveCenter) <= _overdriveRadius * 1.25f)
                {
                    _overdriveTouchId = id;
                    OverdriveHeld = true;
                    QueueRedraw();
                    return;
                }

                if (_abilityTouchId == -1 && pos.DistanceTo(_abilityCenter) <= _abilityRadius * 1.3f)
                {
                    _abilityTouchId = id;
                    _abilityJustPressed = true;
                    QueueRedraw();
                    return;
                }

                if (_moveTouchId == -1 && (_padRect.HasPoint(pos) || (pos.Y >= 0f && pos.X < Size.X * 0.52f)))
                {
                    _moveTouchId = id;
                    _swipeAnchor = pos;
                    if (SteeringMode == TouchSteeringMode.CardinalPad)
                    {
                        UpdateDirectionFromOffset(pos - _padCenter, _padRadius * 0.22f);
                    }
                    QueueRedraw();
                }
            }
            else
            {
                if (id == _moveTouchId)
                {
                    _moveTouchId = -1;
                    CurrentDir = CardinalDir.None;
                    QueueRedraw();
                }
                else if (id == _overdriveTouchId)
                {
                    _overdriveTouchId = -1;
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

            if (SteeringMode == TouchSteeringMode.CardinalPad)
            {
                UpdateDirectionFromOffset(pos - _padCenter, _padRadius * 0.20f);
            }
            else
            {
                Vector2 delta = pos - _swipeAnchor;
                if (delta.Length() >= 22f)
                {
                    UpdateDirectionFromOffset(delta, 12f);
                    _swipeAnchor = pos;
                }
            }

            QueueRedraw();
        }

        private void UpdateDirectionFromOffset(Vector2 offset, float deadzone)
        {
            if (offset.Length() < deadzone)
            {
                if (SteeringMode == TouchSteeringMode.CardinalPad)
                    CurrentDir = CardinalDir.None;
                return;
            }

            CardinalDir next = MathF.Abs(offset.X) >= MathF.Abs(offset.Y)
                ? (offset.X >= 0f ? CardinalDir.Right : CardinalDir.Left)
                : (offset.Y >= 0f ? CardinalDir.Down : CardinalDir.Up);

            if (next != CurrentDir)
            {
                CurrentDir = next;
                OnTouchTurn?.Invoke(next);
            }
        }

        public override void _Draw()
        {
            UpdateLayoutGeometry();
            if (_padRadius <= 1f) return;

            // Subtle dark-field glass deck backdrop
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.02f, 0.04f, 0.08f, 0.86f), true);
            DrawLine(new Vector2(0, 0), new Vector2(Size.X, 0), new Color(0.16f, 0.62f, 0.78f, 0.45f), 2f);

            // Left 4-Way Cardinal Pad
            DrawCircle(_padCenter, _padRadius, new Color(0.05f, 0.11f, 0.19f, 0.85f));
            DrawArc(_padCenter, _padRadius, 0f, Mathf.Tau, 48, new Color(0.22f, 0.82f, 0.94f, 0.55f), 2.5f, true);
            DrawArc(_padCenter, _padRadius * 0.34f, 0f, Mathf.Tau, 24, new Color(0.22f, 0.82f, 0.94f, 0.28f), 1.5f, true);

            DrawPadArrow(_padCenter + new Vector2(0, -_padRadius * 0.64f), 0f, CurrentDir == CardinalDir.Up);
            DrawPadArrow(_padCenter + new Vector2(0, _padRadius * 0.64f), Mathf.Pi, CurrentDir == CardinalDir.Down);
            DrawPadArrow(_padCenter + new Vector2(-_padRadius * 0.64f, 0), -Mathf.Pi * 0.5f, CurrentDir == CardinalDir.Left);
            DrawPadArrow(_padCenter + new Vector2(_padRadius * 0.64f, 0), Mathf.Pi * 0.5f, CurrentDir == CardinalDir.Right);

            // Right Overdrive / Cut Button
            Color boostFill = OverdriveHeld
                ? new Color(0.98f, 0.72f, 0.16f, 0.48f)
                : new Color(0.08f, 0.16f, 0.24f, 0.86f);
            Color boostRing = OverdriveHeld
                ? new Color(1.0f, 0.88f, 0.32f, 0.98f)
                : new Color(0.95f, 0.68f, 0.22f, 0.72f);
            DrawCircle(_overdriveCenter, _overdriveRadius, boostFill);
            DrawArc(_overdriveCenter, _overdriveRadius, 0f, Mathf.Tau, 40, boostRing, 3f, true);
            string boostText = _diveMode == DiveMode.ModernPushToDive ? "BOOST" : "CUT";
            DrawCenteredLabel(_overdriveCenter, boostText, 15, Colors.White);

            // Secondary Clot Pulse Ability Button
            bool ready = _abilityCooldownRatio <= 0.01f;
            Color pulseFill = _abilityActive
                ? new Color(0.22f, 0.96f, 0.76f, 0.52f)
                : ready
                    ? new Color(0.07f, 0.22f, 0.28f, 0.88f)
                    : new Color(0.05f, 0.08f, 0.12f, 0.75f);
            Color pulseRing = ready || _abilityActive
                ? new Color(0.24f, 0.96f, 0.82f, 0.92f)
                : new Color(0.32f, 0.44f, 0.52f, 0.45f);
            DrawCircle(_abilityCenter, _abilityRadius, pulseFill);
            DrawArc(_abilityCenter, _abilityRadius, 0f, Mathf.Tau, 36, pulseRing, 2.5f, true);
            if (!ready)
            {
                float sweep = Mathf.Tau * (1f - _abilityCooldownRatio);
                DrawArc(_abilityCenter, _abilityRadius - 4f, -Mathf.Pi * 0.5f, -Mathf.Pi * 0.5f + sweep, 32, new Color(0.24f, 0.96f, 0.82f, 0.75f), 3f, true);
            }
            DrawCenteredLabel(_abilityCenter, "CLOT", 13, ready ? Colors.White : new Color(0.7f, 0.78f, 0.84f, 0.7f));
        }

        private void DrawPadArrow(Vector2 center, float rotation, bool active)
        {
            float s = _padRadius * 0.18f;
            Vector2[] pts =
            {
                center + new Vector2(0, -s).Rotated(rotation),
                center + new Vector2(s * 0.95f, s * 0.75f).Rotated(rotation),
                center + new Vector2(-s * 0.95f, s * 0.75f).Rotated(rotation)
            };
            Color col = active
                ? new Color(0.45f, 1.0f, 0.96f, 1.0f)
                : new Color(0.42f, 0.72f, 0.86f, 0.50f);
            DrawColoredPolygon(pts, col);
        }

        private void DrawCenteredLabel(Vector2 center, string text, int size, Color color)
        {
            Font font = _labelFont;
            Vector2 textSize = font.GetStringSize(text, HorizontalAlignment.Center, -1, size);
            DrawString(font, center + new Vector2(-textSize.X * 0.5f, textSize.Y * 0.32f), text, HorizontalAlignment.Left, -1, size, color);
        }
    }
}

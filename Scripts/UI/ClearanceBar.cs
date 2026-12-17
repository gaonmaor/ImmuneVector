using System;
using Godot;

namespace ImmuneVector.UI
{
    /// <summary>
    /// Crisp bioluminescent clearance progress bar displaying Healing (cyan),
    /// permanently Cauterized (gold), and the 80% target sterilization notch.
    /// </summary>
    public partial class ClearanceBar : Control
    {
        private float _clearedPercent;
        private float _cauterizedPercent;
        private float _targetPercent = 80f;

        public void SetProgress(float clearedPercent, float cauterizedPercent, float targetPercent)
        {
            _clearedPercent = Math.Clamp(clearedPercent, 0f, 100f);
            _cauterizedPercent = Math.Clamp(cauterizedPercent, 0f, _clearedPercent);
            _targetPercent = Math.Clamp(targetPercent, 10f, 100f);
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 sz = Size;
            if (sz.X <= 2f || sz.Y <= 2f) return;

            // Background trough
            DrawRect(new Rect2(Vector2.Zero, sz), new Color(0.04f, 0.08f, 0.14f, 0.95f), true);

            // Healing fill (cyan-teal)
            float clearedW = sz.X * (_clearedPercent / 100f);
            if (clearedW > 0.5f)
                DrawRect(new Rect2(0f, 0f, clearedW, sz.Y), new Color(0.22f, 0.88f, 0.96f, 0.88f), true);

            // Cauterized permanent armor overlay (radiant gold)
            float cautW = sz.X * (_cauterizedPercent / 100f);
            if (cautW > 0.5f)
                DrawRect(new Rect2(0f, 0f, cautW, sz.Y), new Color(1.0f, 0.82f, 0.30f, 0.95f), true);

            // Target 80% sterilization notch
            float notchX = sz.X * (_targetPercent / 100f);
            DrawLine(new Vector2(notchX, -2f), new Vector2(notchX, sz.Y + 2f), Colors.White, 2.0f);

            // Outer glowing frame
            DrawRect(new Rect2(Vector2.Zero, sz), new Color(0.32f, 0.85f, 0.96f, 0.65f), false, 1.5f);
        }
    }
}

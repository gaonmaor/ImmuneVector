using System;
using Godot;

namespace ImmuneVector.Rendering
{
    /// <summary>
    /// Shared Wyrm-Morph-grade volumetric visual craft library for Immune Vector:
    /// silky Gaussian radial glows, volumetric aura rings, feathered altitude drop-shadows,
    /// additive blending helpers, and carved beveled display text (100% Forward+ & GLES3/WebGL2 safe).
    /// </summary>
    public static class BioVisualCraft
    {
        private static ImageTexture? _softGlowTex;
        private static ImageTexture? _softRingGlowTex;
        private static ImageTexture? _softShadowTex;
        private static ImageTexture? _vignetteTex;
        private static CanvasItemMaterial? _additiveMat;

        public static ImageTexture SoftGlowTex { get { EnsureTextures(); return _softGlowTex!; } }
        public static ImageTexture SoftRingGlowTex { get { EnsureTextures(); return _softRingGlowTex!; } }
        public static ImageTexture SoftShadowTex { get { EnsureTextures(); return _softShadowTex!; } }
        public static ImageTexture VignetteTex { get { EnsureTextures(); return _vignetteTex!; } }

        public static CanvasItemMaterial AdditiveMaterial =>
            _additiveMat ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

        public static void EnsureTextures()
        {
            if (_softGlowTex != null) return;

            // 1. Silky Gaussian Radial Glow (128x128 RGBA8 — zero hard circle seam!)
            {
                const int sz = 128;
                byte[] data = new byte[sz * sz * 4];
                int idx = 0;
                float inv = 1f / (sz * 0.5f);
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y + 0.5f - sz * 0.5f) * inv;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - sz * 0.5f) * inv;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        float fall = Math.Clamp(1f - d, 0f, 1f);
                        float a = fall * fall * (0.45f + 0.55f * fall) * MathF.Exp(-d * d * 1.45f);
                        data[idx++] = 255;
                        data[idx++] = 255;
                        data[idx++] = 255;
                        data[idx++] = (byte)Math.Clamp((int)(a * 255f), 0, 255);
                    }
                }
                using var img = Image.CreateFromData(sz, sz, false, Image.Format.Rgba8, data);
                _softGlowTex = ImageTexture.CreateFromImage(img);
            }

            // 2. Volumetric Halo Ring Glow (128x128 RGBA8)
            {
                const int sz = 128;
                byte[] data = new byte[sz * sz * 4];
                int idx = 0;
                float inv = 1f / (sz * 0.5f);
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y + 0.5f - sz * 0.5f) * inv;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - sz * 0.5f) * inv;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        float ring = MathF.Exp(-MathF.Pow((d - 0.74f) / 0.14f, 2f));
                        float edgeFade = Math.Clamp((1f - d) * 4.5f, 0f, 1f);
                        float a = ring * edgeFade;
                        data[idx++] = 255;
                        data[idx++] = 255;
                        data[idx++] = 255;
                        data[idx++] = (byte)Math.Clamp((int)(a * 255f), 0, 255);
                    }
                }
                using var img = Image.CreateFromData(sz, sz, false, Image.Format.Rgba8, data);
                _softRingGlowTex = ImageTexture.CreateFromImage(img);
            }

            // 3. Soft Feathered Altitude Drop Shadow (96x96 RGBA8)
            {
                const int sz = 96;
                byte[] data = new byte[sz * sz * 4];
                int idx = 0;
                float inv = 1f / (sz * 0.5f);
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y + 0.5f - sz * 0.5f) * inv;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - sz * 0.5f) * inv;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        float t = Math.Clamp(1f - d, 0f, 1f);
                        float a = t * t * (3f - 2f * t);
                        data[idx++] = 2;
                        data[idx++] = 4;
                        data[idx++] = 14;
                        data[idx++] = (byte)Math.Clamp((int)(a * 255f), 0, 255);
                    }
                }
                using var img = Image.CreateFromData(sz, sz, false, Image.Format.Rgba8, data);
                _softShadowTex = ImageTexture.CreateFromImage(img);
            }

            // 4. Silky Radial Vignette (256x256 RGBA8)
            {
                const int sz = 256;
                byte[] data = new byte[sz * sz * 4];
                int idx = 0;
                float inv = 1f / (sz * 0.5f);
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y + 0.5f - sz * 0.5f) * inv;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - sz * 0.5f) * inv;
                        float d = MathF.Sqrt(dx * dx * 0.88f + dy * dy * 0.88f);
                        float v = Math.Clamp((d - 0.58f) / 0.72f, 0f, 1f);
                        float a = v * v * (3f - 2f * v) * 0.58f;
                        data[idx++] = 3;
                        data[idx++] = 5;
                        data[idx++] = 15;
                        data[idx++] = (byte)Math.Clamp((int)(a * 255f), 0, 255);
                    }
                }
                using var img = Image.CreateFromData(sz, sz, false, Image.Format.Rgba8, data);
                _vignetteTex = ImageTexture.CreateFromImage(img);
            }
        }

        public static void DrawSoftGlow(CanvasItem ci, Vector2 center, float radius, Color col)
        {
            if (radius <= 0.5f || col.A <= 0.004f) return;
            var rect = new Rect2(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
            ci.DrawTextureRect(SoftGlowTex, rect, false, col);
        }

        public static void DrawSoftRing(CanvasItem ci, Vector2 center, float radius, Color col)
        {
            if (radius <= 0.5f || col.A <= 0.004f) return;
            var rect = new Rect2(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
            ci.DrawTextureRect(SoftRingGlowTex, rect, false, col);
        }

        public static void DrawDropShadow(CanvasItem ci, Vector2 center, float radius, float alpha = 0.52f, Vector2? offset = null)
        {
            Vector2 off = offset ?? new Vector2(radius * 0.22f, radius * 0.28f);
            var rect = new Rect2(center.X + off.X - radius, center.Y + off.Y - radius, radius * 2f, radius * 2f);
            ci.DrawTextureRect(SoftShadowTex, rect, false, new Color(1f, 1f, 1f, alpha));
        }

        public static void DrawRotatedSprite(CanvasItem ci, Texture2D tex, Vector2 center, float size, float angleRad, Color modulate)
        {
            ci.DrawSetTransform(center, angleRad, Vector2.One);
            var rect = new Rect2(-size * 0.5f, -size * 0.5f, size, size);
            ci.DrawTextureRect(tex, rect, false, modulate);
            ci.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }
    }
}

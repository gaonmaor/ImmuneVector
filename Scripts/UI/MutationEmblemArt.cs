using System;
using Godot;
using ImmuneVector.Core;
using ImmuneVector.Rendering;

namespace ImmuneVector.UI
{
    /// <summary>
    /// Animated dark-field bioluminescent illustration canvas for all 12 end-of-level
    /// Mutation Upgrade cards (inspired by Wyrm-Morph's illustrated Elder Boon cards).
    /// Renders crisp volumetric glows, custom geometric/organic emblems, and miniature
    /// painted sprites with zero per-frame allocations.
    /// </summary>
    public partial class MutationEmblemArt : Control
    {
        public MutationId Mutation { get; set; }
        public bool IsApexSplice { get; set; }
        public int TargetRank { get; set; } = 1;
        public OverclockProtocolKind OverclockKind { get; set; } = OverclockProtocolKind.None;

        private float _time;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            ClipContents = true;
            BioVisualCraft.EnsureTextures();
            BioSpriteVault.EnsureLoaded();
        }

        public override void _Process(double delta)
        {
            if (!IsVisibleInTree()) return;
            _time += (float)delta;
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 sz = Size;
            if (sz.X < 10f || sz.Y < 10f) return;

            Vector2 c = sz * 0.5f;
            float r = MathF.Min(sz.X, sz.Y) * 0.36f;
            Color accent = OverclockKind != OverclockProtocolKind.None
                ? new Color(1.0f, 0.86f, 0.28f)
                : AccentFor(Mutation);

            // Recessed dark-field microscope circular aperture backdrop
            Rect2 box = new Rect2(Vector2.Zero, sz);
            DrawRect(box, new Color(0.015f, 0.032f, 0.072f, 0.92f), true);
            BioVisualCraft.DrawSoftGlow(this, c, r * 2.15f, new Color(accent.R, accent.G, accent.B, IsApexSplice ? 0.42f : 0.28f));

            // Rotating holographic golden crown halo when card awakens an Apex Splice!
            if (IsApexSplice)
            {
                BioVisualCraft.DrawSoftRing(this, c, r * 1.65f, new Color(1.0f, 0.88f, 0.34f, 0.72f));
                for (int i = 0; i < 8; i++)
                {
                    float a = _time * 0.9f + i * (Mathf.Tau / 8f);
                    Vector2 p0 = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 1.15f);
                    Vector2 p1 = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 1.48f);
                    DrawLine(p0, p1, new Color(1.0f, 0.90f, 0.40f, 0.75f), 2.0f, true);
                }
            }
            else
            {
                DrawArc(c, r * 1.24f, _time * 0.5f, _time * 0.5f + Mathf.Pi * 1.55f, 32, new Color(accent.R, accent.G, accent.B, 0.48f), 1.8f, true);
            }

            // Subtle corner microscope reticle hairlines
            Color hair = new Color(accent.R, accent.G, accent.B, 0.24f);
            DrawLine(new Vector2(8, c.Y), new Vector2(c.X - r * 1.32f, c.Y), hair, 1.2f);
            DrawLine(new Vector2(c.X + r * 1.32f, c.Y), new Vector2(sz.X - 8, c.Y), hair, 1.2f);

            if (OverclockKind != OverclockProtocolKind.None)
            {
                DrawOverclockEmblem(c, r, OverclockKind);
            }
            else
            {
                switch (Mutation)
                {
                    case MutationId.CryoWake:
                        DrawCryoWake(c, r);
                        break;
                    case MutationId.MicroCauterize:
                        DrawMicroCauterize(c, r);
                        break;
                    case MutationId.WitchTimeGraze:
                        DrawWitchTime(c, r);
                        break;
                    case MutationId.VolatileSeam:
                        DrawVolatileSeam(c, r);
                        break;
                    case MutationId.ArcPerimeter:
                        DrawArcPerimeter(c, r);
                        break;
                    case MutationId.EnzymeSiphon:
                        DrawEnzymeSiphon(c, r);
                        break;
                    case MutationId.HyperFilament:
                        DrawHyperFilament(c, r);
                        break;
                    case MutationId.OverclockClot:
                        DrawOverclockClot(c, r);
                        break;
                    case MutationId.TurretAmplifier:
                        DrawTurretAmp(c, r);
                        break;
                    case MutationId.LeechShield:
                        DrawLeechShield(c, r);
                        break;
                    case MutationId.LaserMatrix:
                        DrawLaserMatrix(c, r);
                        break;
                    case MutationId.BioMagnet:
                        DrawBioMagnet(c, r);
                        break;
                    case MutationId.StemRepair:
                        DrawStemRepair(c, r);
                        break;
                    case MutationId.PhaseDash:
                        DrawPhaseDash(c, r);
                        break;
                    case MutationId.ChainLysis:
                        DrawChainLysis(c, r);
                        break;
                    case MutationId.BioDecoy:
                        DrawBioDecoy(c, r);
                        break;
                    case MutationId.ReaperEdge:
                        DrawReaperEdge(c, r);
                        break;
                    case MutationId.StaticWeb:
                        DrawStaticWeb(c, r);
                        break;
                    case MutationId.BackfireFuse:
                        DrawBackfireFuse(c, r);
                        break;
                    case MutationId.NanoSwarm:
                        DrawNanoSwarm(c, r);
                        break;
                    case MutationId.ThermalSurge:
                        DrawThermalSurge(c, r);
                        break;
                    case MutationId.AdaptivePlating:
                        DrawAdaptivePlating(c, r);
                        break;
                    case MutationId.PulseNova:
                        DrawPulseNova(c, r);
                        break;
                    case MutationId.BountyGenome:
                        DrawBountyGenome(c, r);
                        break;
                }
            }

            // Crisp glowing rank-up chevrons on LV.2 / LV.3 upgrade cards!
            if (OverclockKind == OverclockProtocolKind.None && TargetRank > 1)
            {
                Color rkCol = TargetRank >= 3 ? new Color(1.0f, 0.88f, 0.34f) : new Color(0.36f, 1.0f, 0.72f);
                for (int s = 0; s < TargetRank; s++)
                {
                    Vector2 sp = new Vector2(sz.X - 16f - s * 14f, 14f);
                    DrawDiamond(sp, 5.2f, 0f, rkCol);
                }
            }

            // Crisp beveled inner frame border
            DrawRect(box.Grow(-1f), new Color(accent.R, accent.G, accent.B, IsApexSplice ? 0.85f : 0.45f), false, 1.8f);
        }

        private void DrawCryoWake(Vector2 c, float r)
        {
            // Crystalline 6-arm glowing snowflake + frost trailing ribbons!
            Color ice = new Color(0.42f, 0.96f, 1.0f);
            float rot = _time * 0.45f;
            for (int i = 0; i < 6; i++)
            {
                float a = rot + i * (Mathf.Tau / 6f);
                Vector2 dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                Vector2 perp = new Vector2(-dir.Y, dir.X);
                Vector2 tip = c + dir * (r * 1.05f);
                DrawLine(c, tip, ice, 2.8f, true);
                Vector2 mid = c + dir * (r * 0.62f);
                DrawLine(mid, mid + (dir * 0.45f + perp * 0.55f) * (r * 0.42f), Colors.White, 1.9f, true);
                DrawLine(mid, mid + (dir * 0.45f - perp * 0.55f) * (r * 0.42f), Colors.White, 1.9f, true);
                DrawCircle(tip, 2.8f, Colors.White);
            }
            DrawHex(c, r * 0.36f, -rot, new Color(0.18f, 0.68f, 0.88f, 0.88f), Colors.White);
        }

        private void DrawMicroCauterize(Vector2 c, float r)
        {
            // Golden hexagonal armor honeycomb with glowing plasma cauterize core!
            Color gold = new Color(1.0f, 0.86f, 0.32f);
            float pulse = 1f + 0.08f * MathF.Sin(_time * 4.5f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * (Mathf.Tau / 6f) + Mathf.Pi / 6f;
                Vector2 hc = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 0.68f);
                DrawHex(hc, r * 0.36f, 0f, new Color(0.24f, 0.16f, 0.04f, 0.85f), new Color(gold.R, gold.G, gold.B, 0.78f));
            }
            DrawHex(c, r * 0.48f * pulse, 0f, new Color(0.95f, 0.72f, 0.18f, 0.92f), Colors.White);
            BioVisualCraft.DrawSoftGlow(this, c, r * 0.9f * pulse, new Color(1.0f, 0.92f, 0.45f, 0.55f));
        }

        private void DrawWitchTime(Vector2 c, float r)
        {
            // Violet-gold chrono hourglass + orbiting clock dial sparks!
            Color vio = new Color(0.76f, 0.46f, 1.0f);
            Color gold = new Color(1.0f, 0.88f, 0.42f);
            DrawArc(c, r * 0.98f, 0f, Mathf.Tau, 36, vio, 2.4f, true);

            // Hourglass glass bulbs
            Vector2[] topTri = { c + new Vector2(-r * 0.52f, -r * 0.68f), c + new Vector2(r * 0.52f, -r * 0.68f), c };
            Vector2[] botTri = { c + new Vector2(-r * 0.52f, r * 0.68f), c + new Vector2(r * 0.52f, r * 0.68f), c };
            DrawColoredPolygon(topTri, new Color(0.45f, 0.20f, 0.78f, 0.85f));
            DrawColoredPolygon(botTri, new Color(0.88f, 0.68f, 0.24f, 0.85f));
            DrawLine(topTri[0], topTri[1], gold, 3.0f, true);
            DrawLine(botTri[0], botTri[1], gold, 3.0f, true);
            DrawLine(topTri[0], botTri[1], Colors.White, 1.6f, true);
            DrawLine(topTri[1], botTri[0], Colors.White, 1.6f, true);

            // Rotating chrono hand
            float handA = -_time * 1.4f;
            DrawLine(c, c + new Vector2(MathF.Cos(handA), MathF.Sin(handA)) * (r * 0.88f), Colors.White, 2.2f, true);
            DrawCircle(c, 3.2f, gold);
        }

        private void DrawVolatileSeam(Vector2 c, float r)
        {
            // Blazing radial shockwave starburst shattering spore bolts!
            Color hot = new Color(1.0f, 0.36f, 0.24f);
            Color gold = new Color(1.0f, 0.88f, 0.34f);
            float expand = 0.72f + 0.28f * MathF.Sin(_time * 5.2f);
            BioVisualCraft.DrawSoftRing(this, c, r * 1.25f * expand, new Color(1.0f, 0.48f, 0.22f, 0.85f));

            int rays = 10;
            var poly = new Vector2[rays * 2];
            for (int i = 0; i < rays * 2; i++)
            {
                float a = _time * 0.6f + i * (Mathf.Tau / (rays * 2));
                float rad = (i % 2 == 0) ? r * 1.05f : r * 0.42f;
                poly[i] = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rad;
            }
            DrawColoredPolygon(poly, new Color(hot.R, hot.G, hot.B, 0.85f));
            DrawCircle(c, r * 0.36f, gold);
            DrawCircle(c, r * 0.18f, Colors.White);
        }

        private void DrawArcPerimeter(Vector2 c, float r)
        {
            // Crackling cyan Tesla lightning zapping a miniature spinning painted Wall Phage!
            Vector2 left = c + new Vector2(-r * 0.88f, r * 0.28f);
            Vector2 right = c + new Vector2(r * 0.56f, -r * 0.14f);

            if (BioSpriteVault.WallPhageSaw != null)
                BioVisualCraft.DrawRotatedSprite(this, BioSpriteVault.WallPhageSaw, right, r * 1.15f, _time * 4.2f, Colors.White);

            float j = MathF.Sin(_time * 24f) * r * 0.18f;
            var bolt = new[]
            {
                left,
                left.Lerp(right, 0.33f) + new Vector2(0, -r * 0.26f + j),
                left.Lerp(right, 0.66f) + new Vector2(0, r * 0.22f - j),
                right
            };
            DrawPolyline(bolt, new Color(0.28f, 0.94f, 1.0f, 0.55f), 7.0f, true);
            DrawPolyline(bolt, Colors.White, 2.4f, true);
            BioVisualCraft.DrawSoftGlow(this, left, r * 0.6f, new Color(0.32f, 0.98f, 1.0f, 0.72f));
            DrawCircle(left, 4.5f, Colors.White);
        }

        private void DrawEnzymeSiphon(Vector2 c, float r)
        {
            // Swirling golden vortex pulling sparkling diamond Enzyme gems inward!
            Color gold = new Color(1.0f, 0.86f, 0.28f);
            for (int arm = 0; arm < 3; arm++)
            {
                var pts = new Vector2[10];
                for (int k = 0; k < 10; k++)
                {
                    float t = k / 9f;
                    float a = _time * 2.2f + arm * (Mathf.Tau / 3f) + t * 2.8f;
                    float rad = r * (0.18f + t * 0.95f);
                    pts[k] = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rad;
                }
                DrawPolyline(pts, new Color(gold.R, gold.G, gold.B, 0.65f), 2.2f, true);
            }
            for (int g = 0; g < 4; g++)
            {
                float a = _time * 1.8f + g * (Mathf.Tau / 4f);
                Vector2 gp = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 0.66f);
                DrawDiamond(gp, r * 0.24f, a, gold);
            }
            DrawDiamond(c, r * 0.36f, -_time * 2f, Colors.White);
        }

        private void DrawHyperFilament(Vector2 c, float r)
        {
            // Painted Nanobot Scalpel streaking diagonally through golden-cyan plasma speed lines!
            Color cyan = new Color(0.36f, 0.98f, 1.0f);
            Color gold = new Color(1.0f, 0.86f, 0.30f);
            for (int i = -2; i <= 2; i++)
            {
                float off = i * r * 0.26f;
                Vector2 p0 = c + new Vector2(-r * 1.1f, r * 0.45f + off * 0.6f);
                Vector2 p1 = c + new Vector2(r * 0.95f, -r * 0.35f + off * 0.6f);
                DrawLine(p0, p1, i == 0 ? gold : new Color(cyan.R, cyan.G, cyan.B, 0.55f), i == 0 ? 3.2f : 1.6f, true);
            }
            if (BioSpriteVault.NanobotScalpel != null)
            {
                float bob = MathF.Sin(_time * 6f) * 3.0f;
                BioVisualCraft.DrawRotatedSprite(this, BioSpriteVault.NanobotScalpel, c + new Vector2(bob, -bob * 0.4f), r * 1.85f, -0.38f, new Color(1.18f, 1.12f, 0.92f));
            }
        }

        private void DrawOverclockClot(Vector2 c, float r)
        {
            // Emerald-cyan interlocking hexagonal filament shield dome!
            Color em = new Color(0.28f, 1.0f, 0.74f);
            float p = 1f + 0.08f * MathF.Sin(_time * 4.8f);
            BioVisualCraft.DrawSoftRing(this, c, r * 1.30f * p, new Color(em.R, em.G, em.B, 0.82f));
            DrawHex(c, r * 0.94f * p, _time * 0.35f, new Color(0.06f, 0.34f, 0.28f, 0.76f), em);
            DrawHex(c, r * 0.62f, -_time * 0.55f, new Color(0.14f, 0.64f, 0.50f, 0.82f), Colors.White);
            DrawCircle(c, r * 0.22f, Colors.White);
        }

        private void DrawTurretAmp(Vector2 c, float r)
        {
            // Twin-barreled glowing bio-turret firing dual parallel golden-cyan plasma beams!
            Color cyan = new Color(0.36f, 0.96f, 1.0f);
            Color gold = new Color(1.0f, 0.88f, 0.36f);
            Vector2 basePos = c + new Vector2(-r * 0.34f, r * 0.22f);
            Vector2 dir = new Vector2(0.86f, -0.50f).Normalized();
            Vector2 perp = new Vector2(-dir.Y, dir.X);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 b0 = basePos + perp * (side * r * 0.22f);
                Vector2 b1 = b0 + dir * (r * 0.68f);
                Vector2 beamEnd = b0 + dir * (r * 1.55f);
                DrawLine(b1, beamEnd, new Color(gold.R, gold.G, gold.B, 0.45f), 5.0f, true);
                DrawLine(b1, beamEnd, Colors.White, 2.0f, true);
                DrawLine(b0, b1, gold, 4.2f, true);
            }
            DrawHex(basePos, r * 0.58f, _time * 0.4f, new Color(0.08f, 0.36f, 0.48f, 0.95f), cyan);
            DrawCircle(basePos, r * 0.22f, Colors.White);
        }

        private void DrawLeechShield(Vector2 c, float r)
        {
            // Glowing teal shield crest siphoning magenta viral energy orbs!
            Color teal = new Color(0.30f, 0.98f, 0.86f);
            Color mag = new Color(1.0f, 0.32f, 0.74f);
            Vector2[] shield =
            {
                c + new Vector2(0, -r * 0.92f),
                c + new Vector2(r * 0.76f, -r * 0.48f),
                c + new Vector2(r * 0.62f, r * 0.42f),
                c + new Vector2(0, r * 0.96f),
                c + new Vector2(-r * 0.62f, r * 0.42f),
                c + new Vector2(-r * 0.76f, -r * 0.48f)
            };
            DrawColoredPolygon(shield, new Color(0.08f, 0.38f, 0.42f, 0.86f));
            var rim = new Vector2[7];
            Array.Copy(shield, rim, 6);
            rim[6] = shield[0];
            DrawPolyline(rim, teal, 2.6f, true);

            for (int i = 0; i < 3; i++)
            {
                float t = (_time * 0.85f + i * 0.33f) % 1f;
                float a = i * (Mathf.Tau / 3f) + 0.5f;
                Vector2 orb = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * (1.28f - t * 1.1f));
                BioVisualCraft.DrawSoftGlow(this, orb, r * 0.34f, new Color(mag.R, mag.G, mag.B, 0.75f));
                DrawCircle(orb, 3.0f, Colors.White);
            }
            // Crisp plus medical cross in center
            DrawLine(c + new Vector2(-r * 0.26f, 0), c + new Vector2(r * 0.26f, 0), Colors.White, 3.2f);
            DrawLine(c + new Vector2(0, -r * 0.26f), c + new Vector2(0, r * 0.26f), Colors.White, 3.2f);
        }

        private void DrawLaserMatrix(Vector2 c, float r)
        {
            // Crisscrossing orange-cyan purifying antibody lasers locked onto a glowing reticle!
            Color org = new Color(1.0f, 0.52f, 0.22f);
            Color cyan = new Color(0.36f, 0.98f, 1.0f);
            for (int i = 0; i < 4; i++)
            {
                float a = _time * 0.55f + i * (Mathf.Pi * 0.5f) + 0.35f;
                Vector2 p0 = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 1.25f);
                DrawLine(p0, c, i % 2 == 0 ? new Color(org.R, org.G, org.B, 0.60f) : new Color(cyan.R, cyan.G, cyan.B, 0.60f), 5.0f, true);
                DrawLine(p0, c, Colors.White, 1.8f, true);
            }
            DrawArc(c, r * 0.64f, 0f, Mathf.Tau, 28, org, 2.2f, true);
            BioVisualCraft.DrawSoftGlow(this, c, r * 0.68f, new Color(1.0f, 0.82f, 0.38f, 0.78f));
            DrawCircle(c, 4.2f, Colors.White);
        }

        private void DrawBioMagnet(Vector2 c, float r)
        {
            // Glowing magnetic U-arc + orbiting golden & cyan hexagonal Bio-Nodes!
            Color cyan = new Color(0.36f, 0.96f, 1.0f);
            Color gold = new Color(1.0f, 0.86f, 0.32f);
            DrawArc(c + new Vector2(0, r * 0.1f), r * 0.66f, 0f, Mathf.Pi, 24, cyan, 5.2f, true);
            DrawLine(c + new Vector2(-r * 0.66f, r * 0.1f), c + new Vector2(-r * 0.66f, -r * 0.56f), cyan, 5.2f, true);
            DrawLine(c + new Vector2(r * 0.66f, r * 0.1f), c + new Vector2(r * 0.66f, -r * 0.56f), cyan, 5.2f, true);
            DrawCircle(c + new Vector2(-r * 0.66f, -r * 0.56f), 4.5f, gold);
            DrawCircle(c + new Vector2(r * 0.66f, -r * 0.56f), 4.5f, gold);

            float wave = 0.5f + 0.5f * MathF.Sin(_time * 5.0f);
            DrawHex(c + new Vector2(0, -r * (0.48f - wave * 0.22f)), r * 0.32f, _time, new Color(gold.R, gold.G, gold.B, 0.88f), Colors.White);
        }

        private void DrawStemRepair(Vector2 c, float r)
        {
            Color col = new Color(0.34f, 1.0f, 0.68f);
            float p = 1f + 0.08f * MathF.Sin(_time * 4f);
            DrawHex(c, r * 0.92f * p, _time * 0.25f, new Color(0.06f, 0.28f, 0.20f, 0.92f), col);
            DrawRect(new Rect2(c.X - r * 0.16f, c.Y - r * 0.52f, r * 0.32f, r * 1.04f), col, true);
            DrawRect(new Rect2(c.X - r * 0.52f, c.Y - r * 0.16f, r * 1.04f, r * 0.32f), col, true);
            DrawCircle(c, r * 0.14f, Colors.White);
        }

        private void DrawPhaseDash(Vector2 c, float r)
        {
            Color col = new Color(0.78f, 0.44f, 1.0f);
            for (int i = 2; i >= 0; i--)
            {
                Vector2 off = new Vector2(-i * r * 0.42f + r * 0.25f, 0f);
                DrawDiamond(c + off, r * (0.68f - i * 0.14f), 0f, new Color(col.R, col.G, col.B, 0.92f - i * 0.26f));
            }
            DrawLine(c + new Vector2(-r * 1.15f, -r * 0.3f), c + new Vector2(r * 0.6f, -r * 0.3f), new Color(0.45f, 0.96f, 1.0f, 0.8f), 2.2f);
            DrawLine(c + new Vector2(-r * 1.15f, r * 0.3f), c + new Vector2(r * 0.6f, r * 0.3f), new Color(0.45f, 0.96f, 1.0f, 0.8f), 2.2f);
        }

        private void DrawChainLysis(Vector2 c, float r)
        {
            Color col = new Color(1.0f, 0.58f, 0.24f);
            Vector2[] nodes = { c + new Vector2(-r * 0.72f, -r * 0.48f), c + new Vector2(r * 0.72f, -r * 0.42f), c + new Vector2(0f, r * 0.76f) };
            for (int i = 0; i < nodes.Length; i++)
            {
                DrawLine(c, nodes[i], new Color(0.45f, 0.96f, 1.0f, 0.86f), 2.2f);
                DrawCircle(nodes[i], r * 0.24f, col);
            }
            DrawCircle(c, r * 0.38f * (1f + 0.1f * MathF.Sin(_time * 6f)), Colors.White);
        }

        private void DrawBioDecoy(Vector2 c, float r)
        {
            Color col = new Color(0.32f, 1.0f, 0.88f);
            float pulse = (MathF.Sin(_time * 5f) * 0.5f + 0.5f);
            DrawArc(c, r * (0.55f + pulse * 0.65f), 0f, Mathf.Tau, 28, new Color(col.R, col.G, col.B, 0.85f - pulse * 0.55f), 2.4f, true);
            DrawDiamond(c, r * 0.56f, _time * 1.8f, col);
            DrawDiamond(c, r * 0.26f, -_time * 2.5f, Colors.White);
        }

        private void DrawReaperEdge(Vector2 c, float r)
        {
            Color col = new Color(1.0f, 0.32f, 0.48f);
            DrawArc(c + new Vector2(0f, r * 0.15f), r * 0.95f, Mathf.Pi * 1.05f, Mathf.Pi * 1.95f, 32, col, 6.0f, true);
            DrawArc(c + new Vector2(0f, r * 0.15f), r * 0.95f, Mathf.Pi * 1.08f, Mathf.Pi * 1.92f, 32, new Color(1.0f, 0.88f, 0.42f), 2.2f, true);
            DrawLine(c + new Vector2(-r * 0.8f, r * 0.72f), c + new Vector2(r * 0.68f, -r * 0.68f), Colors.White, 2.5f);
        }

        private void DrawStaticWeb(Vector2 c, float r)
        {
            Color col = new Color(0.45f, 0.94f, 1.0f);
            DrawHex(c, r * 0.98f, _time * 0.15f, new Color(0.05f, 0.16f, 0.34f, 0.7f), col);
            DrawHex(c, r * 0.56f, -_time * 0.2f, new Color(0.05f, 0.16f, 0.34f, 0.4f), new Color(1.0f, 0.88f, 0.38f, 0.85f));
            for (int i = 0; i < 6; i++)
            {
                float a = _time * 0.15f + i * (Mathf.Tau / 6f);
                DrawLine(c, c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 0.98f), new Color(col.R, col.G, col.B, 0.55f), 1.5f);
            }
            DrawCircle(c, r * 0.18f, Colors.White);
        }

        private void DrawBackfireFuse(Vector2 c, float r)
        {
            Color red = new Color(1.0f, 0.24f, 0.34f);
            Color gold = new Color(1.0f, 0.88f, 0.36f);
            DrawArc(c, r * 0.88f, _time * 1.4f, _time * 1.4f + Mathf.Pi * 1.4f, 28, red, 3.0f, true);
            DrawDiamond(c, r * 0.45f, -_time * 2.2f, gold);
            DrawCircle(c, r * 0.18f, Colors.White);
        }

        private void DrawNanoSwarm(Vector2 c, float r)
        {
            Color col = new Color(0.32f, 0.98f, 0.86f);
            DrawCircle(c, r * 0.24f, Colors.White);
            for (int i = 0; i < 4; i++)
            {
                float a = _time * 2.6f + i * (Mathf.Pi * 0.5f);
                Vector2 dp = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 0.72f);
                DrawLine(c, dp, new Color(col.R, col.G, col.B, 0.45f), 1.6f, true);
                DrawDiamond(dp, r * 0.24f, a, col);
            }
        }

        private void DrawThermalSurge(Vector2 c, float r)
        {
            Color hot = new Color(1.0f, 0.48f, 0.14f);
            float p = 1f + 0.10f * MathF.Sin(_time * 8f);
            DrawHex(c, r * 0.82f * p, _time * 0.4f, new Color(0.45f, 0.10f, 0.04f, 0.86f), hot);
            DrawDiamond(c, r * 0.48f * p, -_time * 1.5f, new Color(1.0f, 0.88f, 0.34f));
            DrawCircle(c, r * 0.18f, Colors.White);
        }

        private void DrawAdaptivePlating(Vector2 c, float r)
        {
            Color col = new Color(0.38f, 1.0f, 0.74f);
            DrawHex(c, r * 0.96f, 0f, new Color(0.06f, 0.22f, 0.16f, 0.88f), col);
            DrawHex(c, r * 0.58f, Mathf.Pi / 6f, new Color(0.14f, 0.48f, 0.34f, 0.88f), Colors.White);
            DrawLine(c + new Vector2(-r * 0.28f, 0f), c + new Vector2(r * 0.28f, 0f), Colors.White, 2.4f);
            DrawLine(c + new Vector2(0f, -r * 0.28f), c + new Vector2(0f, r * 0.28f), Colors.White, 2.4f);
        }

        private void DrawPulseNova(Vector2 c, float r)
        {
            Color col = new Color(0.42f, 0.94f, 1.0f);
            float wave = (_time * 0.8f) % 1f;
            DrawArc(c, r * (0.28f + wave * 0.82f), 0f, Mathf.Tau, 32, new Color(col.R, col.G, col.B, 1f - wave), 2.8f, true);
            DrawArc(c, r * 0.58f, 0f, Mathf.Tau, 28, new Color(1.0f, 0.88f, 0.36f, 0.8f), 1.8f, true);
            DrawCircle(c, r * 0.22f, Colors.White);
        }

        private void DrawBountyGenome(Vector2 c, float r)
        {
            Color gold = new Color(1.0f, 0.86f, 0.28f);
            DrawDiamond(c, r * 0.86f, _time * 0.35f, new Color(0.32f, 0.20f, 0.04f, 0.86f));
            DrawArc(c, r * 0.82f, -_time * 0.8f, -_time * 0.8f + Mathf.Pi * 1.5f, 32, gold, 2.6f, true);
            DrawDiamond(c, r * 0.44f, 0f, gold);
            DrawCircle(c, r * 0.16f, Colors.White);
        }

        private void DrawOverclockEmblem(Vector2 c, float r, OverclockProtocolKind kind)
        {
            Color col = kind switch
            {
                OverclockProtocolKind.Vitality => new Color(1.0f, 0.34f, 0.58f),
                OverclockProtocolKind.Arsenal => new Color(1.0f, 0.58f, 0.22f),
                OverclockProtocolKind.Aegis => new Color(0.32f, 1.0f, 0.78f),
                _ => new Color(1.0f, 0.88f, 0.30f)
            };
            float pulse = 1f + 0.08f * MathF.Sin(_time * 6f);
            BioVisualCraft.DrawSoftRing(this, c, r * 1.38f * pulse, new Color(col.R, col.G, col.B, 0.82f));
            DrawHex(c, r * 0.82f, _time * 0.5f, new Color(col.R * 0.3f, col.G * 0.3f, col.B * 0.3f, 0.9f), col);
            DrawDiamond(c, r * 0.46f * pulse, -_time * 1.2f, Colors.White);
        }

        private void DrawHex(Vector2 center, float radius, float rot, Color fill, Color stroke)
        {
            var pts = new Vector2[6];
            var closed = new Vector2[7];
            for (int i = 0; i < 6; i++)
            {
                float a = rot + i * (Mathf.Tau / 6f);
                pts[i] = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
                closed[i] = pts[i];
            }
            closed[6] = pts[0];
            DrawColoredPolygon(pts, fill);
            DrawPolyline(closed, stroke, 2.0f, true);
        }

        private void DrawDiamond(Vector2 center, float radius, float rot, Color color)
        {
            var pts = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                float a = rot + i * (Mathf.Pi * 0.5f);
                pts[i] = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
            }
            DrawColoredPolygon(pts, color);
        }

        private static Color AccentFor(MutationId id) => id switch
        {
            MutationId.CryoWake        => new Color(0.36f, 0.96f, 1.0f),
            MutationId.MicroCauterize  => new Color(1.0f, 0.86f, 0.32f),
            MutationId.WitchTimeGraze  => new Color(0.76f, 0.46f, 1.0f),
            MutationId.VolatileSeam    => new Color(1.0f, 0.38f, 0.24f),
            MutationId.ArcPerimeter    => new Color(0.30f, 0.92f, 1.0f),
            MutationId.EnzymeSiphon    => new Color(1.0f, 0.84f, 0.28f),
            MutationId.HyperFilament   => new Color(0.38f, 0.98f, 1.0f),
            MutationId.OverclockClot   => new Color(0.28f, 1.0f, 0.74f),
            MutationId.TurretAmplifier => new Color(1.0f, 0.86f, 0.36f),
            MutationId.LeechShield     => new Color(0.32f, 0.98f, 0.86f),
            MutationId.LaserMatrix     => new Color(1.0f, 0.52f, 0.22f),
            MutationId.BioMagnet       => new Color(0.45f, 0.94f, 1.0f),
            MutationId.StemRepair      => new Color(0.34f, 1.0f, 0.68f),
            MutationId.PhaseDash       => new Color(0.78f, 0.44f, 1.0f),
            MutationId.ChainLysis      => new Color(1.0f, 0.58f, 0.24f),
            MutationId.BioDecoy        => new Color(0.32f, 1.0f, 0.88f),
            MutationId.ReaperEdge      => new Color(1.0f, 0.32f, 0.48f),
            MutationId.StaticWeb       => new Color(0.45f, 0.94f, 1.0f),
            MutationId.BackfireFuse    => new Color(1.0f, 0.28f, 0.36f),
            MutationId.NanoSwarm       => new Color(0.32f, 0.98f, 0.86f),
            MutationId.ThermalSurge    => new Color(1.0f, 0.50f, 0.16f),
            MutationId.AdaptivePlating => new Color(0.38f, 1.0f, 0.74f),
            MutationId.PulseNova       => new Color(0.42f, 0.94f, 1.0f),
            MutationId.BountyGenome    => new Color(1.0f, 0.86f, 0.28f),
            _ => new Color(0.42f, 0.96f, 1.0f)
        };
    }
}

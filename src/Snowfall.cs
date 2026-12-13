using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace KisMasali
{
    internal sealed class Snowfall : IDisposable
    {
        struct Flake
        {
            public float X, Y, Rate, Phase, Speed, Drift;
            public int Type;
        }

        struct Puff
        {
            public float X, Y, Vx, Vy, Life;
            public int Type;
        }

        readonly Rectangle area;
        readonly float scale;
        readonly Random rng;
        readonly Flake[] flakes;
        readonly Puff[] puffs = new Puff[190];
        int next;
        readonly Bitmap[,] sprites = new Bitmap[7,12];
        readonly int[] dimensions = new int[7];
        readonly Bitmap atlas;
        readonly int cell;
        GpuCanvas owner;
        readonly float[] diameters = { 2, 3, 3.6f, 4.75f, 6, 10, 13 };
        readonly int[] alpha = { 128, 162, 211, 235, 245, 216, 245 };

        internal Snowfall(Rectangle area, float scale, int density, Random rng)
        {
            this.area = area;
            this.rng = rng;
            this.scale = scale;
            flakes = new Flake[Math.Max(24, (int)(area.Width * (double)area.Height / (scale * scale)
                * (density == 0 ? .000036 : density == 1 ? .000079 : .000152)))];
            for (int i = 0; i < flakes.Length; ++i)
            {
                Reset(ref flakes[i]);
                flakes[i].Y = area.Top + Random(0, area.Height);
            }
            for (int i = 0; i < diameters.Length; ++i)
            {
                for (int frame = 0; frame < (i > 4 ? 12 : 1); ++frame)
                    sprites[i, frame] = Sprite(i, frame);
                dimensions[i] = sprites[i, 0].Width;
            }
            // Keep consecutive DrawBitmap calls on one GPU texture. The
            // transparent border inside each sprite protects linear sampling.
            cell = dimensions[6];
            atlas = new Bitmap(cell * 12, cell * 7, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(atlas))
                for (int i = 0; i < diameters.Length; ++i)
                    for (int frame = 0; frame < (i > 4 ? 12 : 1); ++frame)
                        g.DrawImageUnscaled(sprites[i, frame], cell * frame, cell * i);
        }

        float Random(float min, float max) { return min + (float)rng.NextDouble() * (max - min); }

        void Reset(ref Flake f)
        {
            f.X = area.Left + Random(0, area.Width);
            f.Y = area.Top - Random(8, 34) * scale;
            f.Phase = Random(0, 6.2832f);
            f.Rate = Random(.62f, 1.74f);
            int roll = rng.Next(100);
            f.Type = roll < 21 ? 0 : roll < 41 ? 1 : roll < 62 ? 2 : roll < 79 ? 3 :
                roll < 89 ? 4 : roll < 96 ? 5 : 6;
            f.Speed = (Random(34, 66) + f.Type * 10) * scale;
            f.Drift = Random(9, 28) * scale;
        }

        internal void Spray(float x, float y, int amount, int direction, float carry = 0)
        {
            for (int i = 0; i < Math.Min(amount, 48); i++)
            {
                var p = new Puff();
                p.X = x + Random(-7, 7) * scale;
                p.Y = y;
                p.Vx = Random(-82, 82) * scale + direction * (carry * .87f + Random(25, 116) * scale);
                p.Vy = -Random(48, direction == 0 ? 189 : 144) * scale;
                p.Type = rng.Next(1, 5);
                p.Life = direction == 0 ? Random(.29f, .72f) : Random(.25f, .56f);
                puffs[next] = p;
                next = (next + 1) % puffs.Length;
            }
        }

        internal void Step(float dt, float time, List<Drift> shelves)
        {
            float wind = scale * (float)(14 * Math.Sin(time * .37) + 8 * Math.Sin(time * .91));
            for (int i = 0; i < flakes.Length; ++i)
            {
                Flake f = flakes[i];
                float y = f.Y;
                f.X += dt * (wind + (float)Math.Sin(f.Phase + time * f.Rate) * f.Drift);
                if (f.X > area.Right + 8) f.X = area.Left - 8;
                if (f.X < area.Left - 8) f.X = area.Right + 8;
                f.Y += dt * f.Speed;
                bool landed = false;
                foreach (var d in shelves)
                {
                    // A few small distant flakes pass behind the window ledges.
                    if (!d.Ground && f.Type == 0) continue;
                    if (d.Land(f.X, y, f.Y, .82f + .135f * f.Type))
                    {
                        landed = true;
                        break;
                    }
                }
                if (landed || f.Y > area.Bottom + 8) Reset(ref f);
                flakes[i] = f;
            }
            for (int i = 0; i < puffs.Length; ++i)
            {
                if (puffs[i].Life <= 0) continue;
                puffs[i].Life -= dt;
                puffs[i].X += dt * puffs[i].Vx;
                puffs[i].Y += dt * puffs[i].Vy;
                puffs[i].Vy += dt * 460 * scale;
            }
        }

        internal void Paint(Graphics g, float time, GpuCanvas gpu)
        {
            owner = gpu;
            foreach (Flake f in flakes)
            {
                int frame = f.Type < 5 ? 0 : (int)(f.Phase * 8 + time * f.Rate * 5) % 12;
                Draw(g, f.Type, frame, f.X, f.Y);
            }
            foreach (Puff p in puffs)
            {
                if (p.Life <= 0) continue;
                Draw(g, p.Life < .09f ? 0 : p.Type, 0, p.X, p.Y);
            }
        }

        void Draw(Graphics g, int type, int frame, float x, float y)
        {
            int side = dimensions[type];
            if (owner != null)
                owner.Draw(atlas, x - side / 2, y - side / 2, cell * frame, cell * type, side, side, false);
            else
                g.DrawImageUnscaled(sprites[type, frame], (int)Math.Round(x) - side / 2, (int)Math.Round(y) - side / 2);
        }

        Bitmap Sprite(int type, int frame)
        {
            float r = diameters[type] * scale / 2;
            int n = (int)Math.Ceiling(r + 3 * scale);
            var b = new Bitmap(2 * n, 2 * n, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b))
            using (var core = new SolidBrush(Color.FromArgb(alpha[type], 249, 254, 255)))
            using (var shadow = new SolidBrush(Color.FromArgb(50, 76, 140, 189)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(n, n);
                if (type < 5)
                {
                    float halo = r + .78f * scale;
                    g.FillEllipse(shadow, -halo, -halo + .42f * scale, 2 * halo, 2 * halo);
                    g.FillEllipse(core, -r, -r, 2 * r, 2 * r);
                }
                else
                {
                    g.RotateTransform(frame * 5);
                    using (var pen = new Pen(core, 1.08f * scale))
                    using (var outline = new Pen(Color.FromArgb(86, 82, 150, 206), 2.5f * scale))
                    {
                        pen.StartCap = pen.EndCap = outline.StartCap = outline.EndCap = LineCap.Round;
                        foreach (Pen p in new[] { outline, pen })
                            for (int arm = 0; arm < 6; ++arm)
                            {
                                g.DrawLine(p, 0, 0, 0, -r);
                                if (p == pen)
                                {
                                    g.DrawLine(p, 0, -.53f*r, -.24f*r, -.73f*r);
                                    g.DrawLine(p, 0, -.53f*r, .24f*r, -.73f*r);
                                }
                                g.RotateTransform(60);
                            }
                    }
                }
            }
            return b;
        }

        public void Dispose()
        {
            if (owner != null) owner.Forget(atlas);
            atlas.Dispose();
            foreach (var b in sprites) if (b != null) b.Dispose();
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace KisMasali
{
    // Coordinates follow the cutting edge. X points ahead of the truck, Y up.
    // All dynamics use logical pixels so the same drift behaves alike at any DPI.
    internal sealed class PlowedSnow : IDisposable
    {
        struct Grain
        {
            internal float X, Y, OldX, OldY, Vx, Vy, Radius, Size, Spin;
            internal int Link;
        }

        const double Step = 1.0 / 144;
        const float Dt = (float)Step;
        const float Packing = .37f; // Loose snow compacts as it enters the blade.
        const int Cell = 24;
        const int Shades = 6;
        readonly int[] buckets = new int[64 * 64];
        readonly Random rng;
        readonly float scale;
        Grain[] grains = new Grain[128];
        float[] crest = new float[80];
        Bitmap atlas;
        GpuCanvas owner;
        double remainder;
        float feed, radius, powder;
        int count;
        internal int Count { get { return count; } }
        internal float Height { get; private set; }
        internal float Width { get; private set; }
        internal float Collected { get; private set; }

        internal PlowedSnow(float scale, Random rng)
        {
            this.scale = scale;
            this.rng = rng;
            radius = NextRadius();
        }

        float NextRadius() { return 3.1f + (float)rng.NextDouble() * 2.15f; }

        internal void Clear()
        {
            count = 0;
            remainder = 0;
            Height = Width = Collected = feed = powder = 0;
        }

        internal void Collect(float area)
        {
            Collected += area;
            feed += area * Packing / (scale * scale);
        }

        // Insert the swept material at the foot of the blade, beneath older
        // grains. Growing contacts over several solves avoids a pressure spike.
        void Feed(float speed)
        {
            for (int n = 0; n < 3; n++)
            {
                float cost = (float)Math.PI * radius * radius;
                if (feed < cost) break;
                feed -= cost;
                if (count == grains.Length) Array.Resize(ref grains, count * 2);
                float x = 1 + (float)rng.NextDouble() * 10;
                float y = 2 + (float)rng.NextDouble() * 5;
                grains[count++] = new Grain {
                    X = x, OldX = x, Y = y, OldY = y, Size = radius, Radius = 1,
                    Spin = (float)rng.NextDouble() * 8,
                    Vx = -speed * .24f, Vy = 28 + speed * (.09f + .21f * (float)rng.NextDouble())
                };
                radius = NextRadius();
            }
        }

        internal void Advance(double seconds, float speed, float edge)
        {
            // The renderer interpolates between fixed steps even on 280 Hz displays.
            remainder += seconds;
            while (remainder >= Step)
            {
                remainder -= Step;
                float distance = edge / scale + (float)remainder * speed / scale;
                if (distance > 0) Feed(Math.Min(speed / scale, 470));
                Simulate(Math.Min(speed / scale, 470), distance);
            }
        }

        void Simulate(float speed, float edge)
        {
            // Friction carries the bottom layer back toward the scoop. The
            // displaced snow rises along its curved face and rolls down the front.
            for (int i = 0; i < count; ++i)
            {
                Grain p = grains[i];
                p.OldX = p.X;
                p.OldY = p.Y;
                p.Radius = Math.Min(p.Size, p.Radius + .65f);
                p.Vy -= 1590 * Dt;
                if (p.Y < p.Radius + 2) p.Vx -= (p.Vx + speed) * .026f;
                if (p.X + p.Radius > edge - 20)
                    p.Vx = Math.Max(p.Vx, 180 + speed * .38f);
                p.X += p.Vx * Dt;
                p.Y += p.Vy * Dt;
                grains[i] = p;
            }
            for (int pass = 0; pass < 4; pass++)
            {
                Array.Clear(buckets, 0, buckets.Length);
                for (int i = 0; i < count; ++i)
                {
                    // A cell is wider than the largest contact diameter. Only
                    // pairs in this cell and its eight neighbours can touch.
                    Grain p = grains[i];
                    int cx = (int)((p.X + 24) / 12), cy = (int)(p.Y / 12);
                    for (int y = cy - 1; y <= cy + 1; y++)
                    {
                        int row = (y & 63) * 64;
                        for (int x = cx - 1; x <= cx + 1; x++)
                            for (int k = buckets[row + (x & 63)] - 1; k >= 0; k = grains[k].Link)
                                Contact(ref p, ref grains[k]);
                    }
                    Constrain(ref p, speed);
                    int key = (cy & 63) * 64 + (cx & 63);
                    p.Link = buckets[key] - 1;
                    buckets[key] = i + 1;
                    grains[i] = p;
                }
            }
            Height = Width = 0;
            for (int i = count - 1; i >= 0; i--)
            {
                Grain p = grains[i];
                Constrain(ref p, speed);
                if (p.X - p.Radius > edge + 4)
                {
                    grains[i] = grains[--count];
                    continue;
                }
                float dx = p.X - p.OldX, dy = p.Y - p.OldY;
                p.Vx = Math.Max(-250, Math.Min(360, dx * (.96f / Dt)));
                p.Vy = Math.Max(-380, Math.Min(185, dy * (.968f / Dt)));
                p.Spin += (dx - (p.X < 6 ? dy : 0)) * 1.27f / p.Radius;
                Width = Math.Max(Width, p.X + p.Radius);
                Height = Math.Max(Height, p.Y + p.Radius);
                grains[i] = p;
            }
        }

        static void Contact(ref Grain p, ref Grain q)
        {
            float dx = p.X - q.X, dy = p.Y - q.Y;
            float gap = p.Radius + q.Radius, d2 = dx * dx + dy * dy;
            if (d2 >= gap * gap || d2 < .000001f) return;
            float length = (float)Math.Sqrt(d2);
            float nx = dx / length, ny = dy / length;
            float push = (gap - length) * .49f;
            // Opposing tangential impulses give the packed grains friction.
            float slide = ((p.OldX - q.OldX) * ny - (p.OldY - q.OldY) * nx) * .12f;
            slide = Math.Max(-push * .23f, Math.Min(push * .23f, slide));
            float x = push * nx + slide * ny, y = push * ny - slide * nx;
            p.X += x; p.Y += y;
            q.X -= x; q.Y -= y;
        }

        static void Constrain(ref Grain p, float speed)
        {
            if (p.Y < p.Radius) p.Y = p.Radius;
            float face = p.Y < 14 ? -2 - p.Y * .5f : -9 + (p.Y - 14) * .26f;
            float overlap = face + p.Radius - p.X;
            if (overlap <= 0) return;
            p.X += overlap;
            if (p.Y < 14) p.Y += overlap * Math.Min(.21f, speed / 1350);
        }

        // Powder is shed from the moving surface, proportional to the volume
        // cut this frame, independently of the display's refresh rate.
        internal void Spray(Snowfall weather, float snow, float front, float bottom, int direction, float speed)
        {
            powder += snow / (scale * scale);
            if (count == 0 || powder < 72) return;
            int flakes = Math.Min(8, (int)(powder / 72));
            powder -= flakes * 72;
            Grain p = grains[rng.Next(count)];
            for (int n = 0; n < 7; n++)
            {
                Grain q = grains[rng.Next(count)];
                if (q.Y > p.Y) p = q;
            }
            weather.Spray(front + direction * p.X * scale, bottom - (p.Y + p.Radius) * scale,
                          flakes, direction, speed);
        }

        internal void Paint(Graphics g, GpuCanvas gpu, float front, float bottom, int direction)
        {
            if (count == 0) return;
            if (atlas == null) atlas = MakeAtlas();
            owner = gpu;
            int columns = 12 + (int)(Width / 6);
            if (columns > crest.Length) Array.Resize(ref crest, columns * 2);
            Array.Clear(crest, 0, columns);
            for (int i = 0; i < count; i++)
            {
                Grain p = grains[i];
                int col = (int)((p.X + 24) / 6);
                crest[col] = Math.Max(crest[col], p.Y + p.Radius);
            }
            float t = (float)(remainder / Step);
            for (int i = 0; i < count; i++)
            {
                Grain p = grains[i];
                float x = p.OldX + (p.X - p.OldX) * t, y = p.OldY + (p.Y - p.OldY) * t;
                int col = (int)((p.X + 24) / 6);
                float higher = Math.Max(crest[col], Math.Max(crest[col - 1], crest[col + 1]));
                int depth = Math.Min(Shades - 1, (int)((higher - p.Y) / 6));
                int frame = ((int)Math.Floor(p.Spin * direction) & 7) * Cell;
                float radius = p.Radius * 1.86f * scale;
                float left = front + direction * x * scale - radius;
                float top = bottom - y * scale - radius;
                float size = 2 * radius;
                // Clip the bottom to the taskbar in the same transparent layer.
                if (gpu != null) gpu.Draw(atlas, left, top, frame, depth * Cell, Cell, Cell, false, size, size);
                else g.DrawImage(atlas, new RectangleF(left, top, size, size),
                                 new RectangleF(frame, depth * Cell, Cell, Cell), GraphicsUnit.Pixel);
            }
        }

        static Bitmap MakeAtlas()
        {
            // Each grain has a soft irregular edge and a sunlit fleck. Light
            // stays above the pile while the fleck follows the rolling grain.
            var image = new Bitmap(8 * Cell, Shades * Cell, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(image))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int depth = 0; depth < Shades; ++depth)
                for (int frame = 0; frame < 8; ++frame)
                {
                    int x = frame * Cell + 12, y = depth * Cell + 12;
                    int d = depth;
                    Color hi = Color.FromArgb(255 - d * 13, 255 - d * 6, 255 - d * 2);
                    Color lo = Color.FromArgb(243 - d * 14, 251 - d * 6, 255 - d * 3);
                    using (var shade = new LinearGradientBrush(new Point(x, y - 10), new Point(x, y + 11), hi, lo))
                    {
                        g.FillEllipse(shade, x - 9.8f, y - 9.8f, 19.6f, 19.6f);
                        float a = (float)(frame * Math.PI / 4);
                        float dx = (float)Math.Sin(a), dy = -(float)Math.Cos(a);
                        g.FillEllipse(shade, x + 6 * dx - 4.7f, y + 6 * dy - 4.7f, 9.4f, 9.4f);
                        using (var glint = new SolidBrush(Color.FromArgb(182 - d * 22, Color.White)))
                            g.FillEllipse(glint, x + 5 * dx - 2, y + 5 * dy - 2, 4, 4);
                    }
                }
            }
            return image;
        }

        public void Dispose()
        {
            if (atlas != null && owner != null) owner.Forget(atlas);
            if (atlas != null) atlas.Dispose();
            atlas = null;
        }
    }
}

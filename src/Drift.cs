using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace KisMasali
{
    // Snow is stored relative to its supporting window so occlusion, movement
    // and resizing never replace it with a new drift.
    internal sealed class Drift : IDisposable
    {
        internal readonly IntPtr Handle;
        internal bool Ground { get { return Handle == IntPtr.Zero; } }
        internal int Left, Top, Width;
        internal float LastSeen;
        internal List<Rectangle> Spans;
        readonly float scale, step, phase;
        float[] height, capacity;
        Bitmap cache;
        GpuCanvas owner;
        bool dirty = true;

        internal Drift(WindowEdges.Edge edge, float scale, float phase)
        {
            Handle = edge.Handle;
            this.scale = scale;
            this.phase = phase;
            step = 4.5f * scale;
            Move(edge);
        }

        internal void Move(WindowEdges.Edge edge)
        {
            Left = edge.Left;
            Top = edge.Top;
            Spans = edge.Visible;
            if (Width == edge.Width) return;
            Width = edge.Width;
            int count = (int)Math.Ceiling(Width / step) + 1;
            int existing = height == null ? 0 : height.Length;
            Array.Resize(ref height, count);
            Array.Resize(ref capacity, count);
            for (int i = 0; i < count; ++i)
            {
                double x = i * 4.5 + phase;
                float roll = (float)(Math.Sin(x * .041) * .53 + Math.Sin(x * .094) * .24
                    + Math.Cos(x * .018) * .65 + Math.Sin(x * .25) * .12);
                capacity[i] = scale * (Ground ? 19 + 4.2f * roll : 12 + 2.8f * roll);
                if (i >= existing) height[i] = scale * (Ground ? 7 + 2.65f * roll : 4 + 1.6f * roll);
            }
            Dispose();
            dirty = true;
        }

        internal float Depth(float x)
        {
            float f = Math.Max(0, Math.Min(height.Length - 1.001f, (x - Left) / step));
            int i = (int)f;
            return height[i] + (height[i + 1] - height[i]) * (f - i);
        }

        internal bool Land(float x, float oldY, float y, float weight)
        {
            if (y < Top - 32 * scale || oldY > Top || x < Left || x >= Left + Width) return false;
            foreach (Rectangle span in Spans)
            {
                if (x < span.Left || x >= span.Right) continue;
                float surface = Top - Math.Min(span.Height, Depth(x));
                if (y < surface || oldY < Top - span.Height && surface == Top - span.Height) return false;
                Deposit(x, weight);
                return true;
            }
            return false;
        }

        internal void Deposit(float x, float amount)
        {
            float center = (x - Left) / step;
            for (int i = Math.Max(0, (int)center - 4); i <= (int)center + 4 && i < height.Length; i++)
            {
                float delta = (center - i) * .24f;
                if (Math.Abs(delta) >= 1 || height[i] >= capacity[i]) continue;
                float falloff = 1 - delta * delta;
                height[i] = Math.Min(capacity[i], height[i] + amount * scale * falloff * falloff);
                dirty = true;
            }
        }

        internal bool Gather(float x, bool take)
        {
            float total = 0;
            int center = (int)Math.Round((x - Left) / step);
            int start = Math.Max(0, center - 12);
            int end = Math.Min(height.Length - 1, center + 12);
            for (int i = start; i <= end; ++i) total += height[i];
            if (total < 46 * scale) return false;
            if (take)
            {
                for (int i = start; i <= end; ++i)
                {
                    float d = (i - center) / 13f;
                    height[i] = Math.Max(0, height[i] - (1 - d * d) * 10 * scale);
                }
                dirty = true;
            }
            return true;
        }

        internal float Plow(float from, float to)
        {
            float collected = 0;
            int end = Math.Min(height.Length - 1, (int)Math.Ceiling((Math.Max(from, to) - Left) / step));
            for (int i = Math.Max(0, (int)((Math.Min(from, to) - Left) / step)); i <= end; ++i)
            {
                collected += height[i];
                height[i] = 0;
            }
            if (collected > 0) dirty = true;
            // Integrate the removed profile in screen pixels squared.
            return collected * step;
        }

        internal void Paint(Graphics g, GpuCanvas gpu = null, int clipLeft = int.MinValue, int clipRight = int.MaxValue)
        {
            if (Spans.Count == 0) return;
            owner = gpu;
            // While plowing, reveal the cleared ground by cropping at the blade.
            // The full profile needs rasterizing only once, at the end of the pass.
            bool changed = dirty && (cache == null || (clipLeft == int.MinValue && clipRight == int.MaxValue));
            if (changed) Repaint();
            foreach (Rectangle span in Spans)
            {
                int x = Math.Max(clipLeft, span.Left);
                int width = Math.Min(clipRight, span.Right) - x;
                if (width <= 0) continue;
                int h = Math.Min(span.Height, cache.Height);
                var target = new Rectangle(x, Top - h, width, h);
                if (gpu != null)
                {
                    gpu.Draw(cache, x, target.Y, x - Left, cache.Height - h, width, h, changed);
                    changed = false;
                }
                else g.DrawImage(cache, target, x - Left, cache.Height - h, width, h, GraphicsUnit.Pixel);
            }
        }

        void Repaint()
        {
            if (cache == null) cache = new Bitmap(Width, (int)Math.Ceiling(33 * scale), PixelFormat.Format32bppPArgb);
            dirty = false;
            int bottom = cache.Height;
            using (var g = Graphics.FromImage(cache))
            using (var body = new LinearGradientBrush(new PointF(0, bottom - (Ground ? 16 : 10) * scale),
                                new PointF(0, bottom + 1), Color.FromArgb(245, 250, 254, 255), Color.FromArgb(223, 150, 203, 238)))
            using (var rim = new Pen(Color.FromArgb(250, 253, 255), 2.6f * scale))
            using (var shade = new Pen(Color.FromArgb(75, 53, 114, 161), 4 * scale))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                body.WrapMode = WrapMode.TileFlipXY;
                var ridge = new PointF[height.Length];
                float max = 0;
                for (int i = 0; i < height.Length; i++)
                {
                    max = Math.Max(max, height[i]);
                    ridge[i] = new PointF(i * step, bottom - height[i] + (height[i] == 0 ? 2.3f * scale : .55f * scale));
                }
                if (max == 0) return;
                using (var path = new GraphicsPath())
                {
                    path.AddCurve(ridge, .38f);
                    g.DrawPath(shade, path);
                    path.AddLine(ridge[ridge.Length - 1].X, bottom + 4, 0, bottom + 4);
                    path.CloseFigure();
                    g.FillPath(body, path);
                }
                g.DrawCurve(rim, ridge, .38f);
                for (int i = 2; i < ridge.Length; i += 5)
                {
                    if (height[i] < 6 * scale) continue;
                    float y = ridge[i].Y + (2.3f + i % 3) * scale;
                    g.FillEllipse(Brushes.White, ridge[i].X, y, 1.7f * scale, 1.4f * scale);
                }
            }
        }

        public void Dispose()
        {
            if (owner != null && cache != null) owner.Forget(cache);
            if (cache != null) cache.Dispose();
            cache = null;
        }
    }
}

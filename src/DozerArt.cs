using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace KisMasali
{
    // Facing right in a 108 x 72 frame. Travel is measured in design pixels.
    internal static class DozerArt
    {
        private const int Ink = 0x132640, Steel = 0x536F8C, Ice = 0xB8E8FF;
        private const int Gold = 0xFFB41B, Sun = 0xFFE577, Amber = 0xE37713;
        private const int White = 0xFFFFFF, Red = 0xED3646;

        internal static void Draw(Graphics g, float travel, float lift, bool hover)
        {
            DrawBody(g, lift, hover);
            DrawTracks(g, travel);
        }

        internal static void DrawBody(Graphics g, float lift, bool hover)
        {
            GraphicsState saved = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float drop = 3.5f * (Math.Max(0, Math.Min(1, lift)) - 1);
                Cab(g, hover);
                Chassis(g, drop, hover);
                Plow(g, drop);
            }
            finally { g.Restore(saved); }
        }

        private static void Cab(Graphics g, bool hover)
        {
            // Beacon, steel base and a snow-covered visor.
            Box(g, 27, 2, 11, 11, 4, hover ? Sun : 0xFF7022, 2);
            Line(g, 0xFFFFBB, 2.3f, 30.5f, 5, 30.5f, 8);
            if (hover)
            {
                Line(g, Sun, 2.5f, 19, 3, 22, 5);
                Line(g, Sun, 2.5f, 43, 5, 46, 3);
            }
            Box(g, 24, 9, 17, 5, 2, Steel, 2);
            Poly(g, Gold, 2.4f, 11, 39, 14, 13, 47, 13, 56, 39);
            Poly(g, 0x2587B9, 1.8f, 17, 34, 19, 17, 44, 17, 50, 34);
            Poly(g, 0x75D7F2, 0, 19.5f, 18, 35, 18, 23, 33, 18, 33);
            Poly(g, Ice, 0, 24, 18, 28, 18, 18.5f, 30, 19, 24);

            // A small polar bear at the wheel.
            Oval(g, 23, 20, 6, 6, White, 1.6f);
            Oval(g, 33, 20, 5, 5, White, 1.6f);
            Oval(g, 23, 21, 16, 15, White, 1.6f);
            Oval(g, 33, 27, 7, 5, 0xDFEEFB, 0);
            Oval(g, 37, 26, 4, 3.5f, Ink, 0);
            Oval(g, 31, 25, 2.8f, 3.4f, Ink, 0);
            Oval(g, 26, 28, 4, 2.6f, 0xFFA69A, 0);
            Box(g, 22, 31, 17, 5, 2.5f, Red, 1.4f);
            Line(g, Ink, 2.5f, 42, 30, 45, 34);
            Line(g, Ink, 2, 17, 34, 50, 34);
            Box(g, 9, 11, 43, 6, 3, Amber, 2.2f);
            using (GraphicsPath snow = new GraphicsPath())
            {
                snow.AddBezier(9, 13, 9, 7, 18, 7, 22, 10);
                snow.AddBezier(22, 10, 25, 8, 30, 8, 33, 10);
                snow.AddBezier(33, 10, 39, 7, 51, 7, 52, 13);
                snow.AddBezier(52, 13, 51, 16, 46, 13, 43, 14);
                snow.AddBezier(43, 14, 40, 18, 37, 13, 32, 14);
                snow.AddLine(32, 14, 22, 14);
                snow.AddBezier(22, 14, 19, 15, 17, 19, 14, 14);
                snow.CloseFigure();
                Paint(g, snow, White, 1.7f);
            }
        }

        private static void Chassis(Graphics g, float drop, bool hover)
        {
            // Exhaust and lift cylinder behind the engine.
            Line(g, Ink, 7, 64, 35, 64, 21, 60, 19);
            Line(g, Steel, 2.4f, 64, 34, 64, 21, 60, 19);
            Box(g, 59.5f, 25, 9, 12, 2, Steel, 2);
            Line(g, Ink, 7, 72, 41, 91, 50 + drop);
            Line(g, Ice, 3, 72, 41, 91, 50 + drop);
            Box(g, 5, 36, 69, 17, 4, Amber, 2.4f);
            Box(g, 5, 36, 69, 11, 3, Gold, 1.8f);
            Box(g, 2, 39, 7, 12, 2, Steel, 2);
            Box(g, 2, 39, 7, 5, 2, Red, 1.5f);
            Line(g, Sun, 2, 12, 38.5f, 48, 38.5f);
            Box(g, 34, 40, 10, 3, 1.5f, Ink, 0);
            // The driver's scarf trails outside the window.
            Poly(g, Red, 1.5f, 23, 32, 29, 32, 24, 39, 16, 42, 16, 39, 13, 37, 20, 36);
            Line(g, White, 1.7f, 19, 37.3f, 20, 39.4f);
            Box(g, 52, 32, 29, 20, 4, Gold, 2.5f);
            Line(g, Sun, 2.4f, 55, 36, 77, 36);
            for (int x = 60; x <= 70; x += 5)
                Line(g, Ink, 2.8f, x, 39, x - 2, 45);
            Box(g, 74, 37, 9, 10, 3, hover ? White : Sun, 2);
            Line(g, White, 2, 77, 40, 77, 43);
            Box(g, 8, 46, 66, 7, 3, Amber, 2);
            Line(g, Sun, 2, 11, 48, 68, 48);
            Line(g, Ink, 10, 66, 58, 93, 61 + drop);
            Line(g, Gold, 6, 66, 58, 93, 61 + drop);
        }

        const float Straight = 52, Radius = 9.5f, HalfTurn = (float)Math.PI * Radius;
        const int Links = 24;
        // Two marked shoes are opposite each other. Each roller makes two
        // complete turns per half lap, so the whole assembly repeats here.
        internal const float TrackPeriod = Straight + HalfTurn;

        internal static PointF TrackPoint(float travel, out float tx, out float ty)
        {
            float s = travel % (2 * TrackPeriod);
            if (s < 0) s += 2 * TrackPeriod;
            bool lower = s >= TrackPeriod;
            if (lower) s -= TrackPeriod;
            float x, y;
            if (s < Straight)
            {
                x = 15 + s; y = 49.5f;
                tx = 1; ty = 0;
            }
            else
            {
                float angle = (s - Straight) / Radius;
                tx = (float)Math.Cos(angle);
                ty = (float)Math.Sin(angle);
                x = 67 + Radius * ty; y = 59 - Radius * tx;
            }
            if (!lower) return new PointF(x, y);
            tx = -tx; ty = -ty;
            return new PointF(82 - x, 118 - y);
        }

        internal static void DrawTracks(Graphics g, float travel)
        {
            var saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Box(g, 3, 47, 76, 24, 12, Ink, 0);
            for (int i = 0; i < Links; i++)
            {
                float tx, ty;
                PointF p = TrackPoint(travel + (2 * TrackPeriod / Links) * i, out tx, out ty);
                bool mark = i % 12 == 0;
                int shoe = mark ? Gold : (i % 3 == 0 ? 0x9EC4D9 : 0x567691);
                Line(g, shoe, 3.6f, p.X - 1.05f * tx, p.Y - 1.05f * ty,
                                   p.X + 1.05f * tx, p.Y + 1.05f * ty);
                Line(g, mark ? Sun : Ice, 1.05f, p.X + ty - 1.1f * tx, p.Y - tx - 1.1f * ty,
                                              p.X + ty + 1.1f * tx, p.Y - tx + 1.1f * ty);
            }
            float angle = travel * (float)(4 * Math.PI) / TrackPeriod;
            for (int i = 0; i < 4; i++)
            {
                bool end = i == 0 || i == 3;
                float x = 15 + i * Straight / 3, r = end ? 6.6f : 5.8f;
                Oval(g, x - r, 59 - r, r * 2, r * 2, end ? Gold : 0x8CB8D1, 0);
                for (int j = 0; j < 3; j++)
                {
                    double a = angle + i * .8 + j * (2 * Math.PI / 3);
                    float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                    Line(g, j == 0 ? White : (end ? 0xA54D0E : 0x29435F), 2.1f,
                         x + 2 * dx, 59 + 2 * dy, x + (r - 1.4f) * dx, 59 + (r - 1.4f) * dy);
                }
                Oval(g, x - 2.15f, 56.85f, 4.3f, 4.3f, Ink, 0);
            }
            g.Restore(saved);
        }

        private static void Plow(Graphics g, float drop)
        {
            g.TranslateTransform(0, drop);
            using (GraphicsPath blade = new GraphicsPath())
            {
                blade.AddLine(82, 36, 99, 36);
                blade.AddBezier(99, 36, 94, 48, 96, 58, 106, 66);
                blade.AddLine(106, 66, 105, 69);
                blade.AddLine(105, 69, 90, 69);
                blade.AddBezier(90, 69, 81, 62, 79, 49, 82, 36);
                blade.CloseFigure();
                Paint(g, blade, 0xA0BDD7, 2.5f);
            }
            using (GraphicsPath face = new GraphicsPath())
            {
                face.AddLine(88, 37, 97, 37);
                face.AddBezier(97, 37, 92, 50, 97, 60, 102, 65);
                face.AddLine(102, 65, 94, 65);
                face.AddBezier(94, 65, 88, 59, 85, 46, 88, 37);
                face.CloseFigure();
                Paint(g, face, 0xE2F5FF, 0);
            }
            Box(g, 80, 35, 21, 8, 2, Red, 2);
            for (int x = 82; x < 95; x += 8)
                Poly(g, White, 0, x, 42, x + 4, 36, x + 8, 36, x + 4, 42);
            Line(g, Ink, 2, 88, 65, 104, 65);
            Oval(g, 82, 53, 8, 8, Steel, 1.8f);
            Oval(g, 84.5f, 55.5f, 3, 3, Ice, 0);
        }

        private static Color Rgb(int color)
        {
            return Color.FromArgb(unchecked((int)0xFF000000) | color);
        }

        private static void Paint(Graphics g, GraphicsPath path, int color, float outline)
        {
            using (Brush fill = new SolidBrush(Rgb(color))) g.FillPath(fill, path);
            if (outline > 0)
                using (Pen pen = new Pen(Rgb(Ink), outline) { LineJoin = LineJoin.Round })
                    g.DrawPath(pen, path);
        }

        private static PointF[] Points(float[] coords)
        {
            PointF[] points = new PointF[coords.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new PointF(coords[2 * i], coords[2 * i + 1]);
            return points;
        }

        private static void Poly(Graphics g, int color, float outline, params float[] coords)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(Points(coords));
                Paint(g, path, color, outline);
            }
        }

        private static void Line(Graphics g, int color, float width, params float[] coords)
        {
            using (Pen pen = new Pen(Rgb(color), width))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, Points(coords));
            }
        }

        private static void Oval(Graphics g, float x, float y, float w, float h, int color, float outline)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(x, y, w, h);
                Paint(g, path, color, outline);
            }
        }

        private static void Box(Graphics g, float x, float y, float w, float h, float r, int color, float outline)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                float d = r * 2;
                path.AddArc(x, y, d, d, 180, 90);
                path.AddArc(x + w - d, y, d, d, 270, 90);
                path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                path.AddArc(x, y + h - d, d, d, 90, 90);
                path.CloseFigure();
                Paint(g, path, color, outline);
            }
        }
    }
}

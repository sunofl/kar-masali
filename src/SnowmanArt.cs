using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace KisMasali
{
    internal static class SnowmanArt
    {
        private static Color Rgb(int color)
        {
            return Color.FromArgb(unchecked((int)0xff000000) | color);
        }

        private static readonly Color Ink = Rgb(0x183351);
        private static readonly Color Ice = Rgb(0x9ac8e9);
        private static readonly Color Cream = Rgb(0xffedc8);
        private static readonly Color[] Light = { Rgb(0xff6552), Rgb(0x38dbbf), Rgb(0xe988e5) };
        private static readonly Color[] Dark = { Rgb(0xc3193e), Rgb(0x017385), Rgb(0x7a3798) };

        private static void Oval(Graphics g, Color color, float x, float y, float w, float h)
        {
            using (Brush brush = new SolidBrush(color))
                g.FillEllipse(brush, x, y, w, h);
        }

        private static Pen Stroke(Color color, float width)
        {
            return new Pen(color, width) {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
            };
        }

        // A sequence of cubic curves sharing the end of each previous segment.
        private static GraphicsPath Curves(float x, float y, params float[] p)
        {
            GraphicsPath path = new GraphicsPath();
            for (int i = 0; i < p.Length; i += 6)
            {
                path.AddBezier(x, y, p[i], p[i+1], p[i+2], p[i+3], p[i+4], p[i+5]);
                x = p[i+4];
                y = p[i+5];
            }
            path.CloseFigure();
            return path;
        }

        private static void Shade(Graphics g, GraphicsPath shape, Color light, Color dark, float width)
        {
            RectangleF area = shape.GetBounds();
            area.Inflate(1, 1);
            using (Brush fill = new LinearGradientBrush(area, light, dark, 60f))
                g.FillPath(fill, shape);
            if (width > 0)
                using (Pen edge = Stroke(Ink, width))
                    g.DrawPath(edge, shape);
        }

        private static void Pivot(Graphics g, float x, float y, float angle)
        {
            g.TranslateTransform(x, y);
            g.RotateTransform(angle);
            g.TranslateTransform(-x, -y);
        }

        private static void Arm(Graphics g, bool right, float wave)
        {
            GraphicsState state = g.Save();
            if (!right)
            {
                g.TranslateTransform(88, 0);
                g.ScaleTransform(-1, 1);
            }
            using (GraphicsPath twigs = new GraphicsPath())
            {
                twigs.AddLine(75, 66, 79, 54);
                twigs.StartFigure();
                twigs.AddLine(77, 60, 73, 56);
                twigs.StartFigure();
                twigs.AddLine(76, 63, 84, 60);
                if (wave != 0)
                    using (Matrix wrist = new Matrix())
                    {
                        wrist.RotateAt(wave, new PointF(75, 66));
                        twigs.Transform(wrist);
                    }
                twigs.StartFigure();
                twigs.AddLine(62, 75, 75, 66);
                using (Pen outline = Stroke(Ink, 5))
                using (Pen wood = Stroke(Rgb(0xb66939), 2.1f))
                {
                    g.DrawPath(outline, twigs);
                    g.DrawPath(wood, twigs);
                }
            }
            g.Restore(state);
        }

        private static void Body(Graphics g)
        {
            using (GraphicsPath body = Curves(44, 56,
                75,56, 83,106, 44,106, 5,106, 13,56, 44,56))
                Shade(g, body, Color.White, Ice, 2.4f);
            using (GraphicsPath light = Curves(40, 60,
                67,58, 75,98, 43,100, 12,102, 20,61, 40,60))
                Shade(g, light, Color.White, Rgb(0xe5f6ff), 0);
            Oval(g, Rgb(0xb6d9f2), 25, 59, 38, 12);
            Oval(g, Color.White, 26, 83, 4.5f, 5.6f);
            Oval(g, Color.White, 31, 90, 2.5f, 2.5f);
            for (int i = 0; i < 3; i++)
            {
                float x = i == 1 ? 46 : 45;
                float y = 72 + 10 * i;
                Oval(g, Ice, x-.2f, y+1.1f, 6.7f, 6.2f);
                Oval(g, Ink, x, y, 5.9f, 5.9f);
                Oval(g, Rgb(0x89b3d1), x+1, y+1, 2.1f, 1.7f);
            }
        }

        private static void Eye(Graphics g, int x, bool smile, bool blink)
        {
            if (smile || blink)
            {
                int top = smile ? 40 : 44;
                using (Pen pen = Stroke(Ink, 2.5f))
                    g.DrawBezier(pen, x-2.7f, 44, x-2, top, x+2, top, x+2.7f, 44);
                return;
            }
            Oval(g, Ink, x-2.4f, 40.3f, 4.8f, 6.3f);
            Oval(g, Color.White, x-1.6f, 41.1f, 1.9f, 2.1f);
        }

        private static void Face(Graphics g, bool hover, bool blink)
        {
            using (GraphicsPath head = new GraphicsPath())
            {
                head.AddEllipse(22, 23, 44, 39);
                Shade(g, head, Color.White, Ice, 2.3f);
            }
            Oval(g, Rgb(0xf7fcff), 24, 27, 39, 31);
            Oval(g, Rgb(0xffb3aa), 27, 46, 9.5f, 5.6f);
            Oval(g, Rgb(0xffb3aa), 54, 46, 8.1f, 5.6f);
            Eye(g, 36, hover, blink);
            Eye(g, 56, hover, blink);
            using (Pen smile = Stroke(Ink, 1.9f))
                g.DrawBezier(smile, 40, 51.6f, 42, hover ? 57 : 55, 49, hover ? 57 : 55, 51, 51.6f);
            using (GraphicsPath nose = Curves(43, 44.5f,
                44,42, 49,44, 52,46, 54,47, 50,49, 46,49.5f, 43,50, 42,47, 43,44.5f))
                Shade(g, nose, Rgb(0xffc33c), Rgb(0xff6727), 1.45f);
            Oval(g, Cream, 44, 44.6f, 2.8f, 1.4f);
        }

        private static void Hat(Graphics g, int style)
        {
            GraphicsState state = g.Save();
            Pivot(g, 43, 31, -7f);
            using (GraphicsPath cap = Curves(23, 30,
                23,16, 29,8, 40,8, 54,8, 62,14, 63,30, 53,28, 35,28, 23,30))
                Shade(g, cap, Light[style], Dark[style], 2.4f);
            using (Pen yarn = Stroke(Cream, 2.4f))
            {
                for (int i = 0; i < 4; i++)
                {
                    int x = 28 + 8*i;
                    float y = i == 0 || i == 3 ? 19 : 18;
                    g.DrawLine(yarn, x, y, x+3, y+3);
                    g.DrawLine(yarn, x+3, y+3, x+6, y-.5f);
                }
            }
            using (GraphicsPath brim = Curves(21, 29,
                21,23, 61,21, 65,27, 68,31, 66,37, 62,36,
                54,34, 35,35, 25,37, 21,38, 19,33, 21,29))
                Shade(g, brim, Light[style], Dark[style], 2.2f);
            using (Pen rib = Stroke(Color.FromArgb(98, Cream), 1.8f))
                for (int x = 25; x < 64; x += 5)
                {
                    float y = 27.7f + .005f*(x-46)*(x-46);
                    g.DrawLine(rib, x, y, x-.6f, y+4);
                }
            using (GraphicsPath pom = Curves(29, 9,
                27,6, 30,2, 33,2, 35,-1, 41,0, 41,3, 46,4, 46,10, 43,11,
                42,15, 38,16, 36,14, 32,16, 28,13, 29,9))
                Shade(g, pom, Color.White, Rgb(0xb9e1f5), 2.1f);
            Oval(g, Color.White, 31, 3, 9, 7);
            g.Restore(state);
        }

        private static void Scarf(Graphics g, int style, float flutter)
        {
            GraphicsState state = g.Save();
            Pivot(g, 32, 64, flutter);
            using (Pen fringe = Stroke(Dark[style], 2.5f))
                for (int i = 0; i < 3; i++)
                    g.DrawLine(fringe, 7+2*i, 74+3*i, 3+2*i, 77+3*i);
            using (GraphicsPath tail = Curves(33, 60,
                22,76, 15,64, 5,74, 7,77, 9,80, 11,83,
                17,75, 29,87, 38,65))
                Shade(g, tail, Light[style], Dark[style], 2.25f);
            using (Pen stripe = Stroke(Cream, 3.7f))
            {
                g.DrawLine(stripe, 13, 72.6f, 16, 77);
                g.DrawLine(stripe, 22, 72, 24, 76.5f);
            }
            g.Restore(state);
            using (GraphicsPath wrap = Curves(24, 56,
                27,54, 36,61, 59,56, 66,54, 67,63, 61,66,
                53,70, 34,69, 25,66, 21,65, 20,59, 24,56))
                Shade(g, wrap, Light[style], Dark[style], 2.25f);
            using (Pen stripe = Stroke(Cream, 4))
                for (int x = 39; x <= 59; x += 10)
                {
                    float y = x == 59 ? 59 : 60.8f;
                    g.DrawLine(stripe, x, y, x-2, y+4.3f);
                }
            using (GraphicsPath knot = new GraphicsPath())
            {
                knot.AddEllipse(23, 56, 12, 13);
                Shade(g, knot, Light[style], Dark[style], 1.8f);
            }
        }

        internal static void Draw(Graphics g, float age, bool hover, int style)
        {
            GraphicsState state = g.Save();
            try
            {
                style = Math.Max(0, Math.Min(2, style));
                float flutter = (float)Math.Sin(age * 2.9 + style);
                float wave = hover ? -17 + 22*(float)Math.Sin(age * 10) : 2*flutter;
                Arm(g, false, 0);
                Arm(g, true, wave);
                Body(g);
                Face(g, hover, (age + style*.9f) % 4.6f > 4.43f);
                Hat(g, style);
                Scarf(g, style, flutter * (hover ? 7 : 3));
            }
            finally { g.Restore(state); }
        }
    }
}

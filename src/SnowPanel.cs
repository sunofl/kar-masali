using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace KisMasali
{
    internal sealed class SnowPanel : Form
    {
        internal const int W = 344, H = 552;
        private const int Navy = 0x0D2338, White = 0xF4FCFF, Ice = 0x7DE4E1,
            Gold = 0xFFBC50, Soft = 0xBED5E5, Ink = 0x10283D;
        private readonly float scale;
        private readonly Action<string, int> onAction;
        private readonly Bitmap banner;
        private int density, hz, limit, fps = -1;
        private bool windows, ground, paused, autoPlow;
        private int interval, remaining;

        // The three segments act as one tab stop. Arrow keys choose a level.
        private const int WindowsRow = 3, GroundRow = 4, Rate = 5, AutoPlow = 6, Interval = 7,
            Build = 8, Plow = 9, Pause = 10, Quit = 11, Dismiss = 12, PreviousRate = 13, Shorter = 14;
        private int hover = -1, pressed = -1, focus = -1;
        private static readonly int[] Limits = { 0, 60, 120, 144, 165, 240 };
        internal static bool IsLimit(int value) { return Array.IndexOf(Limits, value) >= 0; }
        private static readonly Rectangle[] Targets = {
            new Rectangle(21, 165, 101, 39), new Rectangle(122, 165, 100, 39),
            new Rectangle(222, 165, 101, 39), new Rectangle(14, 214, 316, 41),
            new Rectangle(14, 255, 316, 41), new Rectangle(141, 303, 183, 41),
            new Rectangle(14, 351, 316, 45), new Rectangle(170, 353, 103, 41),
            new Rectangle(20, 412, 304, 46), new Rectangle(10, 498, 116, 46),
            new Rectangle(128, 498, 112, 46), new Rectangle(242, 498, 92, 46),
            new Rectangle(299, 9, 34, 34)
        };

        internal SnowPanel(float scale, Settings settings, bool paused, Action<string, int> onAction, int hz)
        {
            this.scale = scale;
            density = settings.Density;
            windows = settings.Windows;
            ground = settings.Ground;
            autoPlow = settings.AutoPlow;
            interval = remaining = settings.PlowSeconds;
            this.paused = paused;
            this.onAction = onAction;
            this.hz = hz;
            limit = settings.Limit;
            Text = AccessibleName = Strings.Title;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Rgb(Navy);
            ClientSize = new Size((int)Math.Round(W * scale), (int)Math.Round(H * scale));
            using (GraphicsPath outline = Round(0, 0, ClientSize.Width, ClientSize.Height, 14 * scale))
                Region = new Region(outline);

            banner = new Bitmap(ClientSize.Width, (int)Math.Ceiling(127 * scale),
                                PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(banner))
            {
                g.Clear(Rgb(Navy));
                Prepare(g);
                Village(g);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && banner != null) banner.Dispose();
            base.Dispose(disposing);
        }

        internal void ShowRate(int hz, int fps)
        {
            if (this.hz == hz && this.fps == fps) return;
            this.hz = hz;
            this.fps = fps;
            Invalidate(Rectangle.Ceiling(new RectangleF(16 * scale, 298 * scale, 312 * scale, 52 * scale)));
        }

        internal void ShowPlowTime(int seconds, bool driving)
        {
            int value = driving ? -1 : seconds;
            if (remaining == value) return;
            remaining = value;
            if (autoPlow)
                Invalidate(Rectangle.Ceiling(new RectangleF(44 * scale, 374 * scale, 124 * scale, 23 * scale)));
        }

        // Auto uses the monitor's native refresh. Only offer lower fixed caps.
        private int RateIndex
        {
            get { return limit < hz ? Math.Max(0, Array.IndexOf(Limits, limit)) : 0; }
        }

        private void Act(int id)
        {
            string command;
            int value = 0;
            switch (id)
            {
                case 0: case 1: case 2:
                    command = "density"; value = density = id; break;
                case WindowsRow:
                    command = "windows"; windows = !windows; value = windows ? 1 : 0; break;
                case GroundRow:
                    command = "ground"; ground = !ground; value = ground ? 1 : 0; break;
                case AutoPlow:
                    command = "autoPlow"; autoPlow = !autoPlow; value = autoPlow ? 1 : 0; break;
                case Interval: case Shorter:
                    int[] options = Settings.PlowIntervals;
                    int next = (Array.IndexOf(options, interval) + options.Length + (id == Interval ? 1 : -1)) % options.Length;
                    command = "plowSeconds"; value = interval = options[next]; break;
                case Rate: case PreviousRate:
                    int count = Array.FindLastIndex(Limits, v => v < hz) + 1;
                    if (count < 2) return;
                    int index = (RateIndex + count + (id == Rate ? 1 : -1)) % count;
                    command = "limit"; value = limit = Limits[index]; break;
                case Build: command = "build"; break;
                case Plow: command = "plow"; break;
                case Pause:
                    command = "pause"; paused = !paused; value = paused ? 1 : 0; break;
                case Quit: command = "exit"; break;
                case Dismiss: Close(); return;
                default: return;
            }
            Invalidate();
            onAction(command, value);
        }

        private int Hit(MouseEventArgs e)
        {
            Point p = new Point((int)(e.X / scale), (int)(e.Y / scale));
            // The interval picker sits inside the toggle row.
            if (Targets[Interval].Contains(p))
                return p.X < Targets[Interval].Left + 31 ? Shorter : Interval;
            for (int i = 0; i < Targets.Length; i++)
            {
                if (!Targets[i].Contains(p)) continue;
                if (i != Rate) return i;
                if (hz <= Limits[1]) return -1;
                return p.X < Targets[Rate].X + 32 ? PreviousRate : Rate;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int id = Hit(e);
            if (hover == id) return;
            hover = id;
            Cursor = id < 0 ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            pressed = Hit(e);
            focus = -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            int id = pressed;
            pressed = -1;
            Invalidate();
            if (id >= 0 && id == Hit(e)) Act(id);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Escape) { Close(); return true; }
            if (key == Keys.Space || key == Keys.Enter)
            {
                if (focus < 0) { focus = density; Invalidate(); }
                else Act(focus);
                return true;
            }
            bool horizontal = key == Keys.Left || key == Keys.Right;
            if (!horizontal && key != Keys.Tab && key != Keys.Up && key != Keys.Down)
                return base.ProcessCmdKey(ref msg, keyData);
            bool back = key == Keys.Left || key == Keys.Up || keyData == (Keys.Shift | Keys.Tab);
            if (horizontal && focus < WindowsRow)
            {
                focus = (density + (back ? 2 : 1)) % 3;
                Act(focus);
                return true;
            }
            if (horizontal && focus == Rate)
            {
                Act(back ? PreviousRate : Rate);
                return true;
            }
            if (horizontal && focus == Interval)
            {
                Act(back ? Shorter : Interval);
                return true;
            }
            if (focus < 0) focus = back ? Dismiss : density;
            else if (focus < WindowsRow) focus = back ? Dismiss : WindowsRow;
            else if (back) focus = focus == WindowsRow ? density : focus - 1;
            else focus = focus == Dismiss ? density : focus + 1;
            if (focus == Rate && hz <= Limits[1]) focus = back ? GroundRow : AutoPlow;
            Invalidate();
            return true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            PaintPreview(e.Graphics);
        }

        private void Prepare(Graphics g)
        {
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        internal void PaintPreview(Graphics g)
        {
            GraphicsState state = g.Save();
            using (GraphicsPath clip = Round(0, 0, ClientSize.Width, ClientSize.Height, 14 * scale))
                g.SetClip(clip, CombineMode.Intersect);
            using (Brush paper = new SolidBrush(Rgb(Navy)))
                g.FillRectangle(paper, ClientRectangle);
            g.DrawImageUnscaled(banner, 0, 0);
            Prepare(g);
            if (hover == Dismiss)
                Box(g, 301, 11, 30, 30, 15, Down(Dismiss) ? 0x0C2540 : 0x2C5475);
            Line(g, White, 1.9f, 311, 21, 321, 31);
            Line(g, White, 1.9f, 321, 21, 311, 31);

            Snowflake(g, 30, 145);
            Label(g, Strings.Snowfall, 48, 145, 15, White, true);
            Box(g, 20, 164, 304, 41, 10, 0x1E3C55);
            for (int i = 0; i < 3; ++i)
            {
                Rectangle r = Targets[i];
                if (i == density || hover == i)
                {
                    int fill = i == density ? (Down(i) ? 0x5BBCBB : Ice) : 0x30546E;
                    Box(g, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4, 8, fill);
                }
                Label(g, Strings.Level(i), r.X + r.Width * .5f, 184, 14, i == density ? Ink : White,
                      i == density, true, 88);
            }
            Option(g, WindowsRow, windows, Strings.Windows);
            Option(g, GroundRow, ground, Strings.Ground);
            DrawRate(g);
            DrawAutoPlow(g);

            Box(g, 20, 412, 304, 46, 10, Down(Build) ? 0xF49A31 : hover == Build ? 0xFFCF77 : Gold);
            float snowman = ActionLabel(g, Build, Strings.Build, 32, 15, 434, Ink);
            GraphicsState sprite = g.Save();
            g.TranslateTransform(snowman, 420);
            g.ScaleTransform(.27f, .27f);
            SnowmanArt.Draw(g, .35f, hover == Build, 0);
            g.Restore(sprite);
            Label(g, Strings.BuildHint, W / 2, 475, 13, Soft, false, true, 300);

            Line(g, 0x2A465D, 1, 20, 497, 324, 497);
            for (int i = Plow; i <= Quit; i++)
            {
                Rectangle r = Targets[i];
                if (hover == i)
                    Box(g, r.X, r.Y + 5, r.Width, r.Height - 10, 8,
                        Down(i) ? 0x152F46 : i == Quit ? 0x643343 : 0x23475F);
            }
            float dozer = ActionLabel(g, Plow, Strings.Plow, 34, 13.5f, 521, White);
            sprite = g.Save();
            g.TranslateTransform(dozer, 512);
            g.ScaleTransform(.255f, .255f);
            DozerArt.Draw(g, 0, 0, hover == Plow);
            g.Restore(sprite);
            float pause = ActionLabel(g, Pause, paused ? Strings.Resume : Strings.Pause, 21, 13.5f, 521, White);
            if (paused)
                Polygon(g, Ice, pause, 514, pause + 11, 521, pause, 528);
            else
            {
                Box(g, pause, 514, 4, 14, 1.5f, Ice);
                Box(g, pause + 8, 514, 4, 14, 1.5f, Ice);
            }
            float exit = ActionLabel(g, Quit, Strings.Exit, 23, 13.5f, 521, White);
            using (Pen pen = Stroke(0xFF9C91, 1.9f))
                g.DrawArc(pen, exit, 514, 14, 14, -49, 278);
            Line(g, 0xFF9C91, 2, exit + 7, 513, exit + 7, 520);

            if (focus >= 0)
            {
                Rectangle r = Targets[focus];
                r.Inflate(1, 1);
                Outline(g, r.X, r.Y, r.Width, r.Height, 10, White, 1.5f);
            }
            Outline(g, .65f, .65f, W - 1.3f, H - 1.3f, 13, 0x355670, 1.3f);
            g.Restore(state);
        }

        private bool Down(int id) { return hover == id && pressed == id; }

        private void DrawRate(Graphics g)
        {
            using (Pen dial = Stroke(Ice, 1.6f))
                g.DrawArc(dial, 22, 307, 17, 17, 147, 246);
            Line(g, Ice, 1.6f, 30.5f, 316, 34.5f, 312);
            Dot(g, Ice, 30.5f, 316, 1.7f);
            Label(g, Strings.Rate, 48, 313, 15, White, false, false, 85);
            string live = paused ? Strings.Paused : Strings.LiveRate(fps);
            Label(g, live, 48, 333.5f, 12.5f, Soft, false, false, 85);

            Rectangle r = Targets[Rate];
            Box(g, r.X, r.Y, r.Width, r.Height, 10, 0x1E3C55);
            if (hz > Limits[1])
            {
                if (hover == Rate || hover == PreviousRate)
                    Box(g, hover == Rate ? 293 : 145, 307, 27, 33, 7, Down(hover) ? 0x37617F : 0x30546E);
                Line(g, Ice, 2, 160, 319, 155.5f, 323.5f, 160, 328);
                Line(g, Ice, 2, 305, 319, 309.5f, 323.5f, 305, 328);
            }
            string choice = Strings.TargetRate(Limits[RateIndex], hz);
            Label(g, choice, 232.5f, 323, 13, White, true, true, 118);
        }

        private void DrawAutoPlow(Graphics g)
        {
            Rectangle row = Targets[AutoPlow];
            if (hover == AutoPlow)
                Box(g, row.X, row.Y, row.Width, row.Height, 9, Down(AutoPlow) ? 0x1E435F : 0x16334C);
            using (Pen clock = Stroke(Ice, 1.6f))
                g.DrawEllipse(clock, 22, 355, 17, 17);
            Line(g, Ice, 1.6f, 30.5f, 358.5f, 30.5f, 363.5f, 34, 365.5f);
            Label(g, Strings.AutoPlow, 48, 363, 15, White, false, false, 116);
            string status = Strings.PlowStatus(autoPlow, ground, paused, remaining);
            Label(g, status, 48, 383.5f, 12.5f, autoPlow && ground && !paused ? Ice : Soft, false, false, 116);
            Rectangle r = Targets[Interval];
            Box(g, r.X, r.Y, r.Width, r.Height, 10, 0x1E3C55);
            if (hover == Shorter || hover == Interval)
                Box(g, hover == Shorter ? 174 : 245, 357, 24, 33, 7, Down(hover) ? 0x37617F : 0x30546E);
            Line(g, Ice, 2, 188, 369, 183.5f, 373.5f, 188, 378);
            Line(g, Ice, 2, 255, 369, 259.5f, 373.5f, 255, 378);
            Label(g, Strings.PlowInterval(interval), 221.5f, 373, 13, White, true, true, 48);
            Toggle(g, 373, autoPlow);
        }

        private void Option(Graphics g, int id, bool enabled, string title)
        {
            Rectangle r = Targets[id];
            int y = r.Y + 20;
            if (hover == id)
                Box(g, r.X, r.Y, r.Width, r.Height, 9, Down(id) ? 0x1E435F : 0x16334C);
            Outline(g, 22, y - 7, 17, 14, 2, Ice, 1.55f);
            if (id == WindowsRow)
            {
                Line(g, Ice, 1.55f, 22, y - 3, 39, y - 3);
                Line(g, Ice, 1.55f, 29, y - 3, 29, y + 7);
            }
            else
            {
                Line(g, Ice, 1.55f, 22, y + 2, 39, y + 2);
                Line(g, Ice, 1.55f, 25, y + 4.5f, 27, y + 4.5f);
            }
            Label(g, title, 48, y - .5f, 15, White, false, false, 225);
            Toggle(g, y, enabled);
        }

        private static void Toggle(Graphics g, int y, bool enabled)
        {
            Box(g, 284, y - 11, 40, 22, 11, enabled ? Ice : 0x45617B);
            Dot(g, enabled ? Ink : White, enabled ? 313 : 295, y, 8);
        }

        private static void Snowflake(Graphics g, int x, int y)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(x, y);
            for (int n = 0; n < 6; ++n)
            {
                Line(g, Ice, 1.6f, 0, 0, 0, -9);
                Line(g, Ice, 1.5f, -2.6f, -6.7f, 0, -4.5f, 2.6f, -6.7f);
                g.RotateTransform(60);
            }
            g.Restore(state);
        }

        // A miniature winter landscape, drawn only once at the monitor's DPI.
        private static void Village(Graphics g)
        {
            using (Brush sky = new LinearGradientBrush(new Rectangle(0, -1, W, 120),
                                                       Rgb(0x09203C), Rgb(0x2D92AA), 90))
                g.FillRectangle(sky, 0, 0, W, 119);
            Random random = new Random(1225);
            for (int i = 0; i < 93; i++)
            {
                int x = random.Next(W), y = random.Next(97);
                if ((x < 169 && y > 25 && y < 72) || (x > 294 && y < 46)) continue;
                Dot(g, i % 4 == 0 ? White : 0x86C5DB, x, y, i % 6 == 0 ? 1.4f : .72f);
            }
            Glow(g, 212, 32, 33, 0xFFE07F, 80);
            Dot(g, 0xFFF1AC, 212, 32, 13);
            Dot(g, 0xFFE492, 207, 35, 2);
            Dot(g, 0xFFE492, 213, 39, 1.3f);
            foreach (Point p in new[] { new Point(27, 19), new Point(175, 40), new Point(272, 21) })
                Polygon(g, 0xFFEA9B, p.X, p.Y-4, p.X+1, p.Y-1, p.X+4, p.Y,
                    p.X+1, p.Y+1, p.X, p.Y+4, p.X-1, p.Y+1, p.X-4, p.Y, p.X-1, p.Y-1);

            Polygon(g, 0x35748F, 0, 86, 55, 66, 98, 78, 144, 69, 175, 73, 221, 55,
                    252, 69, 296, 51, 344, 69, 344, 117, 0, 117);
            for (int x = -5; x < W; x += random.Next(4, 10))
            {
                float y = 86 - 6 * (float)Math.Cos(x / 31.0);
                Polygon(g, 0x1B526C, x-7, y+8, x, y-random.Next(4, 19), x+7, y+8);
            }
            Bank(g, 0x8BC6DF, 84, 108, 62, 83);
            Fir(g, 202, 89, 40);
            Fir(g, 303, 87, 49);
            Cottage(g);
            Bank(g, 0xDEFAFF, 104, 129, 76, 91);
            Fir(g, 178, 103, 51);
            Fir(g, 157, 108, 33);
            Fir(g, 325, 103, 66);
            Fir(g, 301, 106, 36);
            Fir(g, 7, 111, 40);
            Bank(g, 0xA7D8ED, 104, 102, 125, 97);
            Bank(g, Navy, 108, 105, 139, 101);
            for (int i = 0; i < 15; ++i)
                Dot(g, White, random.Next(W), random.Next(76, 108), .7f + i % 3 * .35f);
            Label(g, Strings.Title, 20, 47, 29, White, true, false, 145);
        }

        private static void Fir(Graphics g, float x, float y, float height)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(x, y - height);
            g.ScaleTransform(height / 60, height / 60);
            Box(g, -2, 42, 4, 18, 1, 0x17374B);
            for (int i = 2; i >= 0; --i)
            {
                float w = 10 + 4.5f * i, h = 21 + 6.5f * i, a = 11 * i;
                Polygon(g, 0x0C4055, 0, a, -w, a+h, 0, a+h-3, w, a+h);
                Polygon(g, 0x176577, 0, a, 0, a+h-3, w, a+h);
                Polygon(g, 0xEEFDFF, 0, a-1, -w, a+h-6, -w*.5f, a+h-8,
                        -w*.45f, a+h-6, w*.12f, a+h-11, w*.56f, a+h-7, w, a+h-6);
            }
            g.Restore(state);
        }

        private static void Cottage(Graphics g)
        {
            Line(g, 0x85C4D8, 3, 266, 46, 264, 41, 270, 40, 273, 36);
            Box(g, 262, 48, 8, 17, 1, 0x783743);
            Box(g, 260, 46, 12, 5, 2, White);
            Polygon(g, 0x864038, 215, 68, 236, 50, 258, 68, 258, 94, 215, 94);
            Box(g, 256, 68, 24, 26, 1, 0x602F37);
            Polygon(g, 0xBF5143, 236, 51, 262, 51, 286, 71, 257, 71);
            Line(g, 0xFAFFFF, 6, 211, 71, 236, 50, 262, 50, 285, 70);
            Line(g, 0xD2F5FF, 5, 236, 50, 258, 70, 285, 70);
            foreach (int x in new[] { 226, 246, 268 })
            {
                Glow(g, x, 80, 13, Gold, 150);
                Box(g, x - 4, 75, 8, 10, 1, 0xFFDD73);
                Line(g, 0xB36037, 1, x, 75, x, 85);
                Line(g, 0xB36037, 1, x - 4, 80, x + 4, 80);
                Line(g, White, 2, x - 5, 86, x + 5, 86);
            }
            Dot(g, 0xFFDE7E, 236, 65, 3.5f);
            Box(g, 232, 78, 8, 16, 1, 0x44283A);
            Dot(g, Gold, 238, 85, .8f);
        }

        private static void Bank(Graphics g, int color, float a, float b, float c, float d)
        {
            using (GraphicsPath p = new GraphicsPath())
            using (Brush fill = new SolidBrush(Rgb(color)))
            {
                p.AddBezier(0, a, 98, b, 232, c, W, d);
                p.AddLine(W, d, W, 130);
                p.AddLine(W, 130, 0, 130);
                p.CloseFigure();
                g.FillPath(fill, p);
            }
        }

        private static void Glow(Graphics g, int x, int y, int radius, int color, int alpha)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(x-radius, y-radius, 2*radius, 2*radius);
                using (PathGradientBrush brush = new PathGradientBrush(p))
                {
                    brush.CenterColor = Color.FromArgb(alpha, Rgb(color));
                    brush.SurroundColors = new[] { Color.FromArgb(0, Rgb(color)) };
                    g.FillPath(brush, p);
                }
            }
        }

        private static Color Rgb(int hex) { return Color.FromArgb(hex | unchecked((int)0xFF000000)); }

        // Center the icon and the translated caption as one unit.
        private static float ActionLabel(Graphics g, int id, string text, float icon, float size,
                                         int y, int color)
        {
            Rectangle r = Targets[id];
            float width;
            using (Font font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat format = StringFormat.GenericTypographic)
                width = g.MeasureString(text, font, PointF.Empty, format).Width;
            float available = r.Width - icon - 14;
            float x = r.Left + (r.Width - icon - Math.Min(available, width)) * .5f;
            Label(g, text, x + icon, y, size, color, true, false, available);
            return x;
        }

        private static void Label(Graphics g, string text, float x, float y, float size, int color,
                                  bool bold, bool centered = false, float maxWidth = 0)
        {
            using (Font font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular,
                                        GraphicsUnit.Pixel))
            using (Brush ink = new SolidBrush(Rgb(color)))
            using (StringFormat format = StringFormat.GenericTypographic)
            {
                format.LineAlignment = StringAlignment.Center;
                format.Alignment = centered ? StringAlignment.Center : StringAlignment.Near;
                float width = maxWidth > 0 ? g.MeasureString(text, font, PointF.Empty, format).Width : 0;
                if (width <= maxWidth)
                    g.DrawString(text, font, ink, new PointF(x, y), format);
                else
                    using (Font fit = new Font(font.FontFamily, size * maxWidth / width,
                                               font.Style, GraphicsUnit.Pixel))
                        g.DrawString(text, fit, ink, new PointF(x, y), format);
            }
        }

        private static GraphicsPath Round(float x, float y, float w, float h, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void Box(Graphics g, float x, float y, float w, float h, float r, int color)
        {
            using (GraphicsPath p = Round(x, y, w, h, r))
            using (Brush fill = new SolidBrush(Rgb(color))) g.FillPath(fill, p);
        }

        private static void Outline(Graphics g, float x, float y, float w, float h, float r,
                                    int color, float size)
        {
            using (GraphicsPath p = Round(x, y, w, h, r))
            using (Pen pen = Stroke(color, size)) g.DrawPath(pen, p);
        }

        private static void Dot(Graphics g, int color, float x, float y, float r)
        {
            using (Brush brush = new SolidBrush(Rgb(color)))
                g.FillEllipse(brush, x-r, y-r, r*2, r*2);
        }

        private static Pen Stroke(int color, float width)
        {
            return new Pen(Rgb(color), width) {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
            };
        }

        private static PointF[] Points(float[] coordinates)
        {
            PointF[] p = new PointF[coordinates.Length / 2];
            for (int i = 0; i < p.Length; i++)
                p[i] = new PointF(coordinates[2*i], coordinates[2*i+1]);
            return p;
        }

        private static void Line(Graphics g, int color, float width, params float[] coordinates)
        {
            using (Pen pen = Stroke(color, width)) g.DrawLines(pen, Points(coordinates));
        }

        private static void Polygon(Graphics g, int color, params float[] coordinates)
        {
            using (Brush fill = new SolidBrush(Rgb(color))) g.FillPolygon(fill, Points(coordinates));
        }
    }
}

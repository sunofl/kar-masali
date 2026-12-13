using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KisMasali
{
    internal static class Tests
    {
        static int checks;
        static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            checks++;
        }

        static T Read<T>(object obj, string name)
        {
            return (T)obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
        }

        [STAThread]
        static int Main()
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                RefreshRates();
                PlowOptions();
                TrackMotion();
                SnowPhysics();
                Profile();
                RunScene(1);
                RunScene(1.5f);
                Console.WriteLine("OK - {0} checks", checks);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        static void RefreshRates()
        {
            Check(DisplayRate.Read() > 1, "monitor rate unavailable");
            foreach (var hz in new[] { 60, 75, 120, 144, 165, 240, 280, 360, 500 })
            {
                Check(DisplayRate.Target(hz, 0) == hz, "auto should follow monitor");
                foreach (var limit in new[] { 60, 120, 144, 165, 240 })
                {
                    Check(SnowPanel.IsLimit(limit), "missing limit");
                    Check(DisplayRate.Target(hz, limit) == Math.Min(hz, limit), "invalid cap");
                }
            }
            Check(DisplayRate.Target(0, 0) == 60, "unknown refresh fallback");
            Check(SnowPanel.IsLimit(0) && !SnowPanel.IsLimit(-1), "invalid persisted rate");
            int selected = -1;
            using (var panel = new SnowPanel(1, new Settings(), false,
                delegate(string action, int value) { if (action == "limit") selected = value; }, 280))
            {
                var next = new IntPtr(324 * 65536 + 307);
                var prev = new IntPtr(324 * 65536 + 160);
                foreach (int limit in new[] { 60, 120, 144, 165, 240, 0 })
                {
                    SendMessage(panel.Handle, 0x201, (IntPtr)1, next);
                    SendMessage(panel.Handle, 0x202, IntPtr.Zero, next);
                    Check(selected == limit, "cap selection");
                }
                panel.ShowRate(144, 143);
                SendMessage(panel.Handle, 0x201, (IntPtr)1, prev);
                SendMessage(panel.Handle, 0x202, IntPtr.Zero, prev);
                Check(selected == 120, "refresh change did not update options");
            }
        }

        static void PlowOptions()
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllLines(path, new[] { "2", "0", "1", "144" });
                Settings saved = Settings.Load(path);
                Check(!saved.AutoPlow && saved.PlowSeconds == 300, "old settings enabled automatic plowing");
                Check(saved.Density == 2 && !saved.Windows && saved.Ground && saved.Limit == 144, "old settings changed");
                foreach (int seconds in Settings.PlowIntervals)
                {
                    saved.PlowSeconds = seconds;
                    saved.AutoPlow = true;
                    saved.Save(path);
                    var loaded = Settings.Load(path);
                    Check(loaded.AutoPlow && loaded.PlowSeconds == seconds, "interval not saved");
                    loaded.AutoPlow = false;
                    loaded.Save(path);
                    loaded = Settings.Load(path);
                    Check(!loaded.AutoPlow && loaded.PlowSeconds == seconds, "disabling forgot interval");
                }
                foreach (string value in new[] { "0", "-1", "bad", "2147483647" })
                {
                    File.WriteAllLines(path, new[] { "1", "1", "1", "60", "1", value });
                    var loaded = Settings.Load(path);
                    Check(!loaded.AutoPlow && loaded.PlowSeconds == 300, "bad interval accepted");
                }
            }
            finally { File.Delete(path); }

            foreach (float scale in new[] { 1f, 1.5f })
            {
                var settings = new Settings { PlowSeconds = 30 };
                string command = null;
                int selected = -1;
                using (var panel = new SnowPanel(scale, settings, false,
                    delegate(string action, int value) { command = action; selected = value; }, 60))
                {
                    Action<int, int> tap = delegate(int x, int y) {
                        var pos = new IntPtr((int)(y * scale) * 65536 + (int)(x * scale));
                        SendMessage(panel.Handle, 0x201, (IntPtr)1, pos);
                        SendMessage(panel.Handle, 0x202, IntPtr.Zero, pos);
                    };
                    tap(304, 373);
                    Check(command == "autoPlow" && selected == 1, "automatic plow switch");
                    foreach (int seconds in new[] { 60, 120, 300, 600, 900, 1800, 30 })
                    {
                        tap(257, 373);
                        Check(command == "plowSeconds" && selected == seconds, "interval picker");
                    }
                    tap(186, 373);
                    Check(selected == 1800, "previous interval");
                    tap(70, 363);
                    Check(command == "autoPlow" && selected == 0, "automatic plow off");
                    tap(120, 435);
                    Check(command == "build", "snowman button shifted");
                    tap(70, 521);
                    Check(command == "plow", "manual plow button shifted");
                }
            }
        }

        static void TrackMotion()
        {
            float tx, ty;
            float half = DozerArt.TrackPeriod;
            PointF top = DozerArt.TrackPoint(10, out tx, out ty);
            PointF basePoint = DozerArt.TrackPoint(half + 10, out tx, out ty);
            Check(top.Y < basePoint.Y && tx == -1 && ty == 0, "tread orientation");
            for (int i = 1; i <= 40; i++)
            {
                PointF bottom = DozerArt.TrackPoint(half + 10 + i, out tx, out ty);
                PointF upper = DozerArt.TrackPoint(10 + i, out tx, out ty);
                Check(Math.Abs(bottom.X + i - basePoint.X) < .001, "bottom shoe slides on the road");
                Check(Math.Abs(upper.X - i - top.X) < .001, "return run speed");
            }
            PointF last = top;
            for (int k = 1; k <= 360; k++)
            {
                PointF next = DozerArt.TrackPoint(10 + k * (2 * half / 360), out tx, out ty);
                float x = next.X - last.X, y = next.Y - last.Y;
                Check(Math.Abs(Math.Sqrt(x * x + y * y) - 2 * half / 360) < .001, "non-uniform track speed");
                Check(Math.Abs(tx * tx + ty * ty - 1) < .001, "invalid track tangent");
                last = next;
            }
            Check(Math.Abs(last.X - top.X) < .001 && Math.Abs(last.Y - top.Y) < .001, "open track");
        }

        static void SnowPhysics()
        {
            float reference = 0;
            foreach (int hz in new[] { 60, 144, 280 })
            using (var load = new PlowedSnow(1, new Random(27)))
            {
                load.Advance(.5, 300, 1500);
                Check(load.Count == 0 && load.Height == 0, "empty blade produced a mound");
                load.Collect(13000);
                for (int i = 0; i < hz; i++) load.Advance(1.0 / hz, 300, 1500);
                Check(load.Count > 40 && load.Width > 0 && load.Height > 0, "missing collected grains");
                if (hz == 60) reference = load.Width;
                Check(Math.Abs(load.Width - reference) < 1, "simulation depends on display rate");
                int initial = load.Count;
                float peak = load.Height;
                load.Advance(.8, 0, 1500);
                Check(load.Count == initial && Math.Abs(load.Height - peak) > .1, "load did not settle at rest");
                load.Collect(18000);
                load.Advance(.65, 300, 1500);
                Check(load.Count > initial * 2 && load.Width > reference, "collection was capped");
                int full = load.Count;
                load.Advance(.1, 300, 80);
                Check(load.Count > 0 && load.Count < full, "snow should leave the edge progressively");
                load.Advance(.45, 0, 12);
                Check(load.Count == 0 && load.Height == 0, "last grains stuck to blade");
                load.Clear();
                Check(load.Collected == 0, "snow carried into next pass");
            }
        }

        static void Profile()
        {
            var edge = new WindowEdges.Edge { Handle = (IntPtr)2, Left = 50, Top = 180, Width = 540 };
            edge.Visible.Add(new Rectangle(70, 180, 140, 75));
            edge.Visible.Add(new Rectangle(300, 180, 260, 2));
            using (var d = new Drift(edge, 1, 4))
            using (var image = new Bitmap(640, 360, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(image))
            {
                float before = d.Depth(140);
                Check(d.Land(140, 130, 180, 1), "impact missed");
                Check(d.Depth(140) > before, "depth did not increase");
                Check(!d.Land(270, 130, 180, 1), "hidden impact");
                for (int i = 0; i < 24; i++) d.Deposit(140, 1);
                Check(d.Depth(140) < 20, "unbounded snow");
                d.Paint(g);
                Check(image.GetPixel(140, 179).A > 120, "missing edge");
                Check(image.GetPixel(140, 180).A == 0, "covered title");
                Check(image.GetPixel(220, 179).A == 0, "covered foreground");
                Check(image.GetPixel(350, 177).A == 0, "overdraw above gap");
                float depth = d.Depth(140);
                edge.Left += 20; edge.Top += 40; edge.Width += 200;
                d.Move(edge);
                Check(Math.Abs(d.Depth(160) - depth) < .01, "snow moved relative to window");
                Check(d.Gather(160, true) && d.Depth(160) < depth, "snowman did not consume snow");
                d.Plow(d.Left, d.Left + d.Width);
                Check(!d.Gather(160, true) && d.Depth(160) == 0, "empty drift accepted");
            }
        }

        static void RunScene(float scale)
        {
            // Real layered windows, positioned entirely outside the virtual desktop.
            Rectangle screen = SystemInformation.VirtualScreen;
            var area = new Rectangle(screen.Right + 60, screen.Top + 10, 1920, 1040);
            var settings = new Settings { Windows = false };
            int opened = 0;
            using (var s = new Scene(area, scale, settings, delegate { opened++; }, false))
            {
                var point = new Point(area.Left + 950, area.Bottom - 4);
                var floor = Read<Drift>(s, "floor");
                var sky = Read<Layer>(s, "sky");
                var machine = Read<Layer>(s, "machine");
                s.Tick(.03f, point);
                Check(sky.Visible && machine.Visible && IsWindowVisible(machine.Handle), "overlay did not show");
                Check((GetWindowLong(sky.Handle, -20) & 32) != 0, "snow intercepts clicks");
                Check((GetWindowLong(machine.Handle, -20) & 32) == 0, "truck not clickable");
                Click(machine, true, 40, 30);
                Check(opened == 1, "menu action");
                s.AdvancePlowTimer(3600);
                Check(!s.Driving, "default started a pass");
                settings.PlowSeconds = 30;
                settings.AutoPlow = true;
                s.ResetPlowTimer();
                settings.Ground = false;
                s.AdvancePlowTimer(31);
                Check(!s.Driving && s.PlowTimeLeft == 30, "taskbar is disabled");
                settings.Ground = true;
                s.AdvancePlowTimer(25);
                s.BeginBuild();
                Check(s.Building, "build not started");
                s.AdvancePlowTimer(10);
                Check(s.Building && !s.Driving && s.PlowTimeLeft == 5, "timer interrupted snowman placement");
                var selector = Read<Layer>(s, "placement");
                Click(selector, true, 30, 30);
                Check(!s.Building, "cannot cancel");
                s.BeginBuild();
                float original = floor.Depth(point.X);
                Click(Read<Layer>(s, "placement"), false, 950, 1036);
                Check(s.Count == 1 && !s.Building, "snowman placement");
                Check(floor.Depth(point.X) < original, "snow not consumed");
                s.Tick(.03f, point);
                s.BeginBuild();
                Check(!s.BuildAt(point), "stacked snowmen");
                s.EndBuild();
                for (int turn = 0; turn < 2; turn++)
                {
                    // Make the return pass cover a fresh, continuous layer as well.
                    if (turn == 1)
                        for (int x = area.Left; x < area.Right; x += 15) floor.Deposit(x, 5);
                    Click(machine, false, 40, 30);
                    Check(s.Driving, "plow did not start");
                    s.AdvancePlowTimer(31);
                    Check(s.PlowTimeLeft == 30, "manual pass did not restart countdown");
                    float start = Read<float>(s, "truckX");
                    int frames = 0;
                    float previousArea = 0, middle = 0, later = 0;
                    while (s.Driving && frames++ < 100)
                    {
                        s.Tick(.10f, point);
                        if (!s.Driving) break;
                        // A rolling pile settles and breaks apart. The total
                        // collected area, not its peak height, is monotone.
                        Check(s.SweptArea >= previousArea, "lost collected snow");
                        previousArea = s.SweptArea;
                        if (frames == 22) middle = s.SweptArea;
                        if (frames == 45) later = s.SweptArea;
                    }
                    Check(middle > 0 && later > middle * 1.4f, "collection stopped early");
                    Check(s.PileHeight == 0, "pile not emptied at edge");
                    Check(!s.Driving && s.Count == 1, "plow did not finish or removed snowman");
                    Check((Read<float>(s, "truckX") > start) == (turn == 0), "incorrect direction");
                    for (int i = 0; i <= area.Width; i += 10)
                        Check(floor.Depth(area.Left + i) == 0, "plow left snow");
                    s.BeginBuild();
                    Check(!s.Building, "empty ground captured clicks");
                    floor.Deposit(area.Left + 540, 2);
                }
                var w = Read<Snowfall>(s, "weather");
                for (int i = 0; i < 200; ++i) w.Step(.1f, i / 10f, new List<Drift> {floor});
                float total = 0;
                for (int i = 0; i < area.Width; i += 10) total += floor.Depth(area.Left + i);
                Check(total > 80, "snow did not return");
                s.AdvancePlowTimer(29.98);
                Check(!s.Driving && s.PlowTimeLeft == 1, "automatic pass started early");
                s.Tick(.03f, point);
                Check(s.Driving && s.PlowTimeLeft == 30, "automatic pass did not start");
                for (int i = 0; i < 70 && s.Driving; i++) s.Tick(.1f, point);
                Check(!s.Driving && s.PlowTimeLeft == 30, "no full countdown after parking");
                s.AdvancePlowTimer(30);
                Check(s.Driving, "timer did not repeat");
                settings.AutoPlow = false;
                for (int i = 0; i < 70 && s.Driving; i++) s.Tick(.1f, point);
                s.AdvancePlowTimer(300);
                Check(!s.Driving && s.Count == 1, "disabling affected active pass or snowman");
                var timer = Stopwatch.StartNew();
                int count = 100;
                for (int i = 0; i < count; i++) s.Tick(.031f, point);
                Console.WriteLine("Scale {0}, 1920x1040, mean tick {1:0.00} ms", scale, timer.Elapsed.TotalMilliseconds / count);
                s.Hide();
                Check(!sky.Visible && !machine.Visible, "pause left visible layers");
                s.Tick(.03f, point);
                Check(sky.Visible && machine.Visible, "resume failed");
                settings.Ground = false;
                s.Refresh();
                s.BeginBuild();
                Check(!s.Building, "build started with no surface");
            }
        }

        static void Click(Layer widget, bool right, int x, int y)
        {
            int down = right ? 0x204 : 0x201;
            IntPtr pos = new IntPtr(y * 65536 + x);
            SendMessage(widget.Handle, down, IntPtr.Zero, pos);
            SendMessage(widget.Handle, down + 1, IntPtr.Zero, pos);
        }

        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    }
}

using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Kar Masalı")]
[assembly: System.Reflection.AssemblyProduct("Kar Masalı")]
[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]

namespace KisMasali
{
    internal sealed class Settings
    {
        internal int Density = 1;
        internal int Limit;
        internal bool Windows = true, Ground = true;
        internal static readonly int[] PlowIntervals = { 30, 60, 120, 300, 600, 900, 1800 };
        internal bool AutoPlow;
        internal int PlowSeconds = 300;
        static readonly string FileName = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KarMasali", "ayarlar.txt");

        internal static Settings Load(string path = null)
        {
            var s = new Settings();
            try
            {
                string[] v = File.ReadAllLines(path ?? FileName);
                int level;
                if (v.Length >= 3 && int.TryParse(v[0], out level) && level >= 0 && level <= 2)
                {
                    s.Density = level;
                    s.Windows = v[1] != "0";
                    s.Ground = v[2] != "0";
                    int limit;
                    if (v.Length > 3 && int.TryParse(v[3], out limit) && SnowPanel.IsLimit(limit)) s.Limit = limit;
                    int seconds;
                    if (v.Length > 5 && int.TryParse(v[5], out seconds) && Array.IndexOf(PlowIntervals, seconds) >= 0)
                    {
                        s.AutoPlow = v[4] == "1";
                        s.PlowSeconds = seconds;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return s;
        }

        internal void Save(string path = null)
        {
            try
            {
                path = path ?? FileName;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, new[] {
                    Density.ToString(), Windows ? "1" : "0", Ground ? "1" : "0", Limit.ToString(),
                    AutoPlow ? "1" : "0", PlowSeconds.ToString()
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    internal sealed class SnowApp : ApplicationContext
    {
        readonly Settings settings = Settings.Load();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly EventWaitHandle wake;
        readonly NotifyIcon tray;
        readonly Icon icon;
        readonly FrameClock clock = new FrameClock();
        Rectangle area;
        float scale;
        Scene scene;
        SnowPanel panel;
        bool paused;
        int hz, polls;

        internal SnowApp(EventWaitHandle wake)
        {
            this.wake = wake;
            icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray = new NotifyIcon { Text = Strings.Title + " • " + Strings.Settings, Icon = icon, Visible = true };
            tray.MouseClick += delegate { ShowPanel(); };
            CheckDesktop();
            scene.Tell(Strings.Intro, 8);
            timer.Interval = 200;
            timer.Tick += Poll;
            timer.Start();
            Application.Idle += Animate;
        }

        void CheckDesktop()
        {
            int current = DisplayRate.Read();
            if (hz != current)
            {
                hz = current;
                clock.Reset();
                if (panel != null) panel.ShowRate(hz, paused ? 0 : -1);
            }
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            float dpi = GetDpiForSystem() / 96f;
            float ratio = Math.Max(.75f, Math.Min(dpi, Math.Min((work.Height - 16f) / SnowPanel.H, (work.Width - 16f) / SnowPanel.W)));
            if (scene != null && work == area && Math.Abs(scale - ratio) < .001f) return;
            ClosePanel();
            if (scene != null) scene.Dispose();
            area = work;
            scale = ratio;
            scene = new Scene(area, scale, settings, ShowPanel);
            clock.Reset();
        }

        void Poll(object sender, EventArgs args)
        {
            if (++polls >= 5) { polls = 0; CheckDesktop(); }
            if (wake.WaitOne(0)) ShowPanel();
            if (panel != null) panel.ShowPlowTime(scene.PlowTimeLeft, scene.Driving);
        }

        void Animate(object sender, EventArgs args)
        {
            while (!paused && !FrameClock.PendingMessages())
            {
                if (!clock.Wait(scene.FrameReady, hz, settings.Limit)) continue;
                scene.Tick(clock.Delta, Cursor.Position);
                if (clock.Presented() && panel != null) panel.ShowRate(hz, clock.Fps);
            }
        }

        void ShowPanel()
        {
            scene.EndBuild();
            if (panel != null) { panel.Activate(); return; }
            var window = new SnowPanel(scale, settings, paused, Action, hz);
            window.ShowRate(hz, paused ? 0 : clock.Fps);
            window.ShowPlowTime(scene.PlowTimeLeft, scene.Driving);
            panel = window;
            int gap = (int)(10 * scale);
            window.Location = new Point(Math.Max(area.Left + gap, Math.Min(Cursor.Position.X - window.Width / 2,
                area.Right - window.Width - gap)), area.Bottom - window.Height - gap);
            scene.PanelOpen = true;
            window.FormClosed += delegate { scene.PanelOpen = false; panel = null; };
            window.Deactivate += delegate {
                if (!window.IsDisposed && window.Visible)
                    window.BeginInvoke(new MethodInvoker(delegate {
                        if (!window.IsDisposed && !window.ContainsFocus) window.Close();
                    }));
            };
            window.Show();
            SetForegroundWindow(window.Handle);
            window.Activate();
        }

        void ClosePanel()
        {
            if (panel != null) panel.Close();
        }

        void Pause(bool value)
        {
            paused = value;
            clock.Reset();
            tray.Text = Strings.Title + " • " + (value ? Strings.Paused : Strings.Settings);
            if (value) scene.Hide();
            else scene.Refresh();
        }

        void Action(string command, int value)
        {
            switch (command)
            {
                case "limit":
                    settings.Limit = value;
                    clock.Reset();
                    if (panel != null) panel.ShowRate(hz, paused ? 0 : -1);
                    break;
                case "density":
                    settings.Density = value;
                    scene.ChangeDensity();
                    break;
                case "windows": settings.Windows = value != 0; break;
                case "ground": settings.Ground = value != 0; break;
                case "autoPlow":
                case "plowSeconds":
                    if (command == "autoPlow") settings.AutoPlow = value != 0;
                    else settings.PlowSeconds = value;
                    scene.ResetPlowTimer();
                    if (panel != null) panel.ShowPlowTime(scene.PlowTimeLeft, scene.Driving);
                    break;
                case "pause": ClosePanel(); Pause(value != 0); return;
                case "build":
                    ClosePanel();
                    if (paused) Pause(false);
                    scene.BeginBuild();
                    return;
                case "plow":
                    ClosePanel();
                    if (paused) Pause(false);
                    scene.StartPlow();
                    return;
                case "exit": ClosePanel(); ExitThread(); return;
                default: return;
            }
            settings.Save();
            scene.Refresh();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Application.Idle -= Animate;
                timer.Dispose();
                clock.Dispose();
                ClosePanel();
                tray.Visible = false;
                tray.Dispose();
                icon.Dispose();
                scene.Dispose();
            }
            base.Dispose(disposing);
        }

        [DllImport("user32.dll")] static extern uint GetDpiForSystem();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    }

    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            bool first;
            using (var wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\KarMasali.Desktop.Open.1", out first))
            {
                if (!first) { wake.Set(); return; }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using (var app = new SnowApp(wake)) Application.Run(app);
            }
        }
    }
}

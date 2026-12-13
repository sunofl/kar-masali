using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KisMasali
{
    // Run with .\build.ps1 -Benchmark. No changes to the live application's settings.
    static class Performance
    {
        [DllImport("kernel32.dll")] static extern bool QueryProcessCycleTime(IntPtr process, out ulong cycles);
        [STAThread]
        static int Main()
        {
            Application.EnableVisualStyles();
            int hz = DisplayRate.Read();
            var work = Screen.PrimaryScreen.WorkingArea;
            var area = new Rectangle(SystemInformation.VirtualScreen.Right + 25, 0, work.Width, work.Height);
            var settings = new Settings { Windows = false };
            Console.WriteLine("{0}x{1}, {2} Hz", work.Width, work.Height, hz);
            using (var s = new Scene(area, 1, settings, delegate { }))
            using (var process = Process.GetCurrentProcess())
            using (var clock = new FrameClock())
            {
                if (s.FrameReady == IntPtr.Zero) { Console.Error.WriteLine("GPU unavailable"); return 2; }
                var center = new Point(area.Left + area.Width / 2, area.Bottom - 6);
                var times = new List<double>();
                var draws = new List<double>();
                var sw = new Stopwatch();
                foreach (int cap in new int[] { 0, 60, 120, 144, 165, 240, 0, 0 })
                {
                    int target = DisplayRate.Target(hz, cap);
                    if (cap == 0 && s.Count == 0)
                    {
                        s.BeginBuild();
                        if (!s.BuildAt(center)) return 3;
                    }
                    times.Clear();
                    draws.Clear();
                    clock.Reset();
                    int n = 0;
                    double previous = 0;
                    ulong start, end;
                    QueryProcessCycleTime(process.Handle, out start);
                    TimeSpan cpu = process.TotalProcessorTime;
                    bool plowing = s.Driving;
                    sw.Restart();
                    // Include the dense final metres and the last roll off screen.
                    while (plowing ? s.Driving && sw.Elapsed.TotalSeconds < 10 :
                                     sw.Elapsed.TotalSeconds < (cap == 0 ? 3 : 1.6))
                    {
                        if (FrameClock.PendingMessages()) Application.DoEvents();
                        if (!clock.Wait(s.FrameReady, hz, cap)) continue;
                        double tickStart = sw.Elapsed.TotalMilliseconds;
                        s.Tick(clock.Delta, Point.Empty);
                        clock.Presented();
                        double now = sw.Elapsed.TotalMilliseconds;
                        if (n > 0) times.Add(now - previous);
                        draws.Add(now - tickStart);
                        previous = now;
                        n++;
                    }
                    sw.Stop();
                    if (plowing && s.Driving) return 5;
                    QueryProcessCycleTime(process.Handle, out end);
                    if (s.FrameReady == IntPtr.Zero) return 4;
                    times.Sort();
                    draws.Sort();
                    Console.WriteLine("Render median {0:F3} ms, p95 {1:F3}, p99 {2:F3}", draws[n/2], draws[(int)(n*.95)], draws[(int)(n*.99)]);
                    double real = n / sw.Elapsed.TotalSeconds;
                    Console.WriteLine("density {0}, plow {1}, goal {2}, measured {3:F1} FPS, median {4:F2} ms, p95 {5:F2} ms, avg CPU {6:F2}%, {7:F2} M cycles/frame",
                        settings.Density, plowing, target, real, times[times.Count/2], times[(int)(times.Count*.95)],
                        (process.TotalProcessorTime - cpu).TotalSeconds * 100 / sw.Elapsed.TotalSeconds / Environment.ProcessorCount,
                        (end - start) / 1e6 / n);
                    if (cap == 240) { settings.Density = 2; s.ChangeDensity(); }
                    else if (settings.Density == 2 && !plowing) s.StartPlow();
                }
            }
            return 0;
        }
    }
}

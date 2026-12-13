using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace KisMasali
{
    // Wait for the swap chain or Windows input. A one-shot timer is needed
    // only for an explicit lower cap or the software rendering path.
    internal sealed class FrameClock : IDisposable
    {
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly IntPtr timer;
        double last, next, sampleStart;
        int samples;
        internal int Fps { get; private set; }
        internal float Delta { get; private set; }

        internal FrameClock()
        {
            timer = CreateWaitableTimerEx(IntPtr.Zero, null, 2, 0x1F0003);
            if (timer == IntPtr.Zero) timer = CreateWaitableTimerEx(IntPtr.Zero, null, 0, 0x1F0003);
            Reset();
        }

        internal void Reset()
        {
            last = next = sampleStart = clock.Elapsed.TotalSeconds;
            // The first completed frame establishes a baseline. Count only
            // elapsed frame intervals so the first second isn't one FPS high.
            samples = -1;
            Fps = -1;
        }

        internal bool Wait(IntPtr ready, int hz, int preference)
        {
            int rate = DisplayRate.Target(hz, preference);
            bool software = ready == IntPtr.Zero;
            double period = 1.0 / rate;
            double remaining = next - clock.Elapsed.TotalSeconds;
            if (remaining > .00005)
            {
                long due = -(long)(remaining * 10000000);
                if (timer != IntPtr.Zero && SetWaitableTimer(timer, ref due, 0, IntPtr.Zero, IntPtr.Zero, false))
                {
                    if (WaitOrMessage(timer, 300) == 1) return false;
                }
                else if (MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, (uint)Math.Ceiling(remaining * 1000), 0x4ff, 4) == 0)
                    return false;
            }
            // A timeout permits a Present attempt to detect a lost device.
            if (!software && WaitOrMessage(ready, 250) == 1) return false;

            double now = clock.Elapsed.TotalSeconds;
            Delta = (float)Math.Max(0, Math.Min(.11, now - last));
            last = now;
            if (software || rate < hz)
            {
                next += period;
                if (next <= now) next = now + period;
            }
            else
            {
                // DXGI normally signals once per refresh. Bound the rate if the
                // output is detached or the desktop compositor stops throttling.
                next = Math.Max(now - period * 2, next + period * .88);
            }
            return true;
        }

        internal bool Presented()
        {
            samples++;
            double now = clock.Elapsed.TotalSeconds;
            if (samples == 0) { sampleStart = now; return false; }
            double elapsed = now - sampleStart;
            if (elapsed < 1) return false;
            Fps = (int)Math.Round(samples / elapsed);
            samples = 0;
            sampleStart = now;
            return true;
        }

        internal static bool PendingMessages()
        {
            Msg message;
            return PeekMessage(out message, IntPtr.Zero, 0, 0, 0);
        }

        static uint WaitOrMessage(IntPtr handle, uint timeout)
        {
            return MsgWaitForMultipleObjectsEx(1, ref handle, timeout, 0x4ff, 4);
        }

        public void Dispose()
        {
            if (timer != IntPtr.Zero) CloseHandle(timer);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Msg
        {
            public IntPtr Window;
            public uint Id;
            public IntPtr WParam, LParam;
            public uint Time;
            public Point Point;
            public uint Private;
        }

        [DllImport("user32.dll")] static extern bool PeekMessage(out Msg msg, IntPtr window, uint first, uint last, uint flags);
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjectsEx(uint count, ref IntPtr handle, uint timeout, uint mask, uint flags);
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjectsEx(uint count, IntPtr handles, uint timeout, uint mask, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWaitableTimerEx(
            IntPtr security, string name, uint flags, uint access);
        [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr timer, ref long due, int period,
            IntPtr completion, IntPtr context, bool resume);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    }
}

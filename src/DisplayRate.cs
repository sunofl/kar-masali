using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KisMasali
{
    internal static class DisplayRate
    {
        const int CurrentSettings = -1, VRefresh = 116, DefaultHz = 60;

        internal static int Read()
        {
            var screen = Screen.PrimaryScreen;
            var mode = new DevMode { Size = (ushort)Marshal.SizeOf(typeof(DevMode)) };
            if (EnumDisplaySettings(screen == null ? null : screen.DeviceName, CurrentSettings, ref mode)
                && mode.Frequency > 1)
                return mode.Frequency;

            // Windows can report 0 or 1 for a driver-defined default frequency.
            IntPtr dc = GetDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return DefaultHz;
            try
            {
                int hz = GetDeviceCaps(dc, VRefresh);
                return hz > 1 ? hz : DefaultHz;
            }
            finally { ReleaseDC(IntPtr.Zero, dc); }
        }

        internal static int Target(int hz, int limit)
        {
            if (hz <= 1) hz = DefaultHz;
            return limit > 0 ? Math.Min(hz, limit) : hz;
        }

        // DEVMODEW has the same fixed layout on x86 and x64. Only these fields
        // are needed for the current mode. All other fields start at zero.
        [StructLayout(LayoutKind.Explicit, Size = 220)]
        struct DevMode
        {
            [FieldOffset(68)] public ushort Size;
            [FieldOffset(184)] public int Frequency;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplaySettings(string device, int mode, ref DevMode settings);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc, int index);
    }
}

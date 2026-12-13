using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace KisMasali
{
    internal static class WindowEdges
    {
        internal sealed class Edge
        {
            internal IntPtr Handle;
            internal int Left, Top, Width;

            // Each span covers [X, Right) and has room for snow in [Y - Height, Y).
            internal readonly List<Rectangle> Visible = new List<Rectangle>();
        }

        private const int GwlStyle = -16, GwlExStyle = -20;
        private const int Caption = 0x00C00000, ThickFrame = 0x00040000, Child = 0x40000000;
        private const int ToolWindow = 0x80, NoActivate = 0x08000000, AppWindow = 0x40000;
        private const int Layered = 0x80000, Transparent = 0x20, LwaAlpha = 2;
        private const int ExtendedFrameBounds = 9, Cloaked = 14;
        private static readonly uint OwnProcess = GetCurrentProcessId();

        internal static List<Edge> Scan(Rectangle workArea, float scale)
        {
            var edges = new List<Edge>();
            var inFront = new List<Rectangle>();
            var name = new StringBuilder(256);
            int corner = Math.Max(2, (int)Math.Round(6 * scale));

            // EnumWindows visits the front of the Z order first. Even a window that
            // cannot collect snow (e.g. a dialog's popup menu) can hide one behind it.
            EnumWindows(delegate(IntPtr hwnd, IntPtr unused)
            {
                uint process;
                if (!IsWindowVisible(hwnd) || IsIconic(hwnd) ||
                    GetWindowThreadProcessId(hwnd, out process) == 0 || process == OwnProcess)
                    return true;

                int ex = GetWindowLong(hwnd, GwlExStyle);
                if ((ex & Layered) != 0)
                {
                    uint color, flags;
                    byte alpha;
                    if ((ex & Transparent) != 0 ||
                        (GetLayeredWindowAttributes(hwnd, out color, out alpha, out flags) &&
                         (flags & LwaAlpha) != 0 && alpha == 0))
                        return true;
                }

                int cloaked;
                if (DwmGetWindowAttribute(hwnd, Cloaked, out cloaked, 4) == 0 && cloaked != 0)
                    return true;

                // DWM excludes invisible resize borders. The caller is DPI aware,
                // so GetWindowRect's fallback is in the same physical coordinates.
                Rect r;
                if (DwmGetWindowAttribute(hwnd, ExtendedFrameBounds, out r, 16) != 0 &&
                    !GetWindowRect(hwnd, out r))
                    return true;
                var frame = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                if (frame.Width <= 0 || frame.Height <= 0 || !frame.IntersectsWith(workArea))
                    return true;

                if (GetClassName(hwnd, name, name.Capacity) == 0)
                    return true;
                switch (name.ToString())
                {
                    case "Progman":
                    case "WorkerW":
                    case "Shell_TrayWnd":
                    case "Shell_SecondaryTrayWnd":
                    case "SysShadow":
                        return true;
                }

                // No lower window is visible on this monitor.
                if (frame.Contains(workArea))
                    return false;

                int style = GetWindowLong(hwnd, GwlStyle);
                if ((ex & (ToolWindow | NoActivate)) == 0 && (style & Child) == 0 &&
                    ((style & (Caption | ThickFrame)) != 0 || (ex & AppWindow) != 0) &&
                    frame.Width >= 64 * scale && frame.Height >= 28 * scale &&
                    frame.Top > workArea.Top && !IsZoomed(hwnd))
                {
                    var edge = new Edge { Handle = hwnd, Left = frame.Left, Top = frame.Top, Width = frame.Width };
                    int left = Math.Max(workArea.Left, frame.Left + corner);
                    int right = Math.Min(workArea.Right, frame.Right - corner);
                    Clip(edge, left, right, workArea.Top, inFront);
                    if (edge.Visible.Count != 0)
                        edges.Add(edge);
                }

                inFront.Add(Rectangle.Intersect(frame, workArea));
                return true;
            }, IntPtr.Zero);
            return edges;
        }

        private static void Clip(Edge edge, int x, int right, int ceiling, List<Rectangle> inFront)
        {
            // Walk only the X coordinates where the available height can change.
            while (x < right)
            {
                int next = right, limit = ceiling;
                foreach (Rectangle front in inFront)
                {
                    if (front.Top > edge.Top || front.Right <= x)
                        continue;
                    if (front.Left > x)
                        next = Math.Min(next, front.Left);
                    else
                    {
                        next = Math.Min(next, front.Right);
                        limit = Math.Max(limit, front.Bottom);
                    }
                }

                int height = edge.Top - limit;
                if (height > 0)
                {
                    var spans = edge.Visible;
                    int last = spans.Count - 1;
                    if (last >= 0 && spans[last].Right == x && spans[last].Height == height)
                        spans[last] = new Rectangle(spans[last].X, edge.Top, next - spans[last].X, height);
                    else
                        spans.Add(new Rectangle(x, edge.Top, next - x, height));
                }
                x = next;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }
        private delegate bool EnumProc(IntPtr hwnd, IntPtr state);

        [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessId();
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, IntPtr state);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")]
        private static extern bool GetLayeredWindowAttributes(IntPtr hwnd, out uint color, out byte alpha, out uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int capacity);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int key, out int value, int size);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int key, out Rect value, int size);
    }
}

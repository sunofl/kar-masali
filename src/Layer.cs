using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KisMasali
{
    // A retained 32-bit premultiplied DIB. No per-frame bitmap conversion,
    // screen capture, global input hook or focus change is needed.
    internal sealed class Layer : NativeWindow, IDisposable
    {
        const int WS_POPUP = unchecked((int)0x80000000);
        const int LAYERED = 0x80000, TRANSPARENT = 0x20, NOACTIVATE = 0x8000000, TOOLWINDOW = 0x80;
        static readonly IntPtr Topmost = new IntPtr(-1);
        readonly Size size;
        readonly IntPtr dc, dib, original;
        readonly Bitmap surface;
        internal readonly Graphics Canvas;
        internal Action<MouseButtons, Point> OnPress;
        int pressed;
        internal bool Visible { get; private set; }

        internal Layer(Size size, bool clickable)
        {
            this.size = size;
            var info = new Header { Size = 40, Width = size.Width, Height = -size.Height, Planes = 1, Bits = 32 };
            dc = CreateCompatibleDC(IntPtr.Zero);
            IntPtr pixels;
            dib = CreateDIBSection(dc, ref info, 0, out pixels, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || dc == IntPtr.Zero)
            {
                if (dib != IntPtr.Zero) DeleteObject(dib);
                if (dc != IntPtr.Zero) DeleteDC(dc);
                throw new Win32Exception();
            }
            original = SelectObject(dc, dib);
            surface = new Bitmap(size.Width, size.Height, 4 * size.Width, PixelFormat.Format32bppPArgb, pixels);
            Canvas = Graphics.FromImage(surface);
            Canvas.SmoothingMode = SmoothingMode.AntiAlias;
            Canvas.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            CreateHandle(new CreateParams {
                Caption = Strings.Title, Style = WS_POPUP,
                ExStyle = LAYERED | TOOLWINDOW | NOACTIVATE | 8 | (clickable ? 0 : TRANSPARENT),
                Width = size.Width, Height = size.Height
            });
        }

        internal void Present(Point target, byte opacity)
        {
            Canvas.Flush(FlushIntention.Sync);
            var blend = new Blend { Alpha = opacity, Format = 1 };
            var origin = Point.Empty;
            Size dimensions = size;
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref target, ref dimensions, dc,
                ref origin, 0, ref blend, 2)) return;  // A locked desktop can be temporarily unavailable.
            if (!Visible)
            {
                SetWindowPos(Handle, Topmost, 0, 0, 0, 0, 0x53); // Show without activating
                Visible = true;
            }
        }

        internal void Hide()
        {
            if (Visible) ShowWindow(Handle, 0);
            Visible = false;
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x21: m.Result = (IntPtr)3; return; // MA_NOACTIVATE
                case 0x20:
                    Cursor.Current = Cursors.Hand;
                    m.Result = (IntPtr)1;
                    return;
                case 0x201:
                case 0x204:
                    pressed = m.Msg;
                    SetCapture(Handle);
                    return;
                case 0x215:
                    pressed = 0;
                    return;
                case 0x202:
                case 0x205:
                    bool match = m.Msg == pressed + 1;
                    pressed = 0;
                    if (GetCapture() == Handle) ReleaseCapture();
                    var pos = new Point(unchecked((int)m.LParam.ToInt64()));
                    if (match && OnPress != null && new Rectangle(Point.Empty, size).Contains(pos)
                        && ClientToScreen(Handle, ref pos))
                        OnPress(m.Msg == 0x202 ? MouseButtons.Left : MouseButtons.Right, pos);
                    return;
                case 0x14: m.Result = (IntPtr)1; return;
                case 0x10: Application.Exit(); return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle == IntPtr.Zero) return;
            DestroyHandle();
            Canvas.Dispose();
            surface.Dispose();
            SelectObject(dc, original);
            DeleteObject(dib);
            DeleteDC(dc);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            public int Size, Width, Height;
            public short Planes, Bits;
            public int Compression, Bytes, X, Y, Used, Important;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Blend { public byte Operation, Flags, Alpha, Format; }

        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll", SetLastError = true)] static extern IntPtr CreateDIBSection(
            IntPtr dc, ref Header header, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int cmd);
        [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetCapture();
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref Point pt);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, int flags);
        [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr dest, ref Point position, ref Size size, IntPtr source,
            ref Point sourcePosition, int key, ref Blend blend, int flags);
    }
}

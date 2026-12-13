using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace KisMasali
{
    // Direct2D draws all particles into a single transparent DirectComposition
    // surface. Only changed images cross the CPU/GPU boundary. All COM objects
    // belong to the UI thread and are released before the owning HWND.
    internal sealed class GpuCanvas : IDisposable
    {
        readonly List<IntPtr> resources = new List<IntPtr>();
        readonly Dictionary<Bitmap, IntPtr> textures = new Dictionary<Bitmap, IntPtr>();
        readonly Point origin;
        IntPtr context, swap;
        internal IntPtr Ready { get; private set; }

        BeginDraw begin;
        ClearTarget clear;
        DrawBitmap draw;
        EndDraw end;
        PresentSwap present;
        CreateBitmap upload;
        CopyPixels copy;

        static void Check(int hr)
        {
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
        }

        IntPtr Own(int hr, IntPtr obj)
        {
            Check(hr);
            if (obj == IntPtr.Zero) throw new COMException("DirectX nesnesi oluşturulamadı.");
            resources.Add(obj);
            return obj;
        }

        IntPtr Query(IntPtr obj, string guid)
        {
            var iid = new Guid(guid);
            IntPtr result;
            return Own(Marshal.QueryInterface(obj, ref iid, out result), result);
        }

        // Bind only the Win32 methods used below, using their fixed SDK interface
        // slots (including IUnknown). No generated interop DLL is needed at runtime.
        static T Method<T>(IntPtr obj, int slot) where T : class
        {
            var fn = Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), slot * IntPtr.Size);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(fn, typeof(T));
        }

        internal GpuCanvas(IntPtr window, Rectangle area)
        {
            origin = area.Location;
            try { Initialize(window, area.Size); }
            catch { Dispose(); throw; }
        }

        void Initialize(IntPtr window, Size size)
        {
            IntPtr d3d, factory, comp, visual, target, chain, surface;
            Own(D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0,
                7, out d3d, IntPtr.Zero, IntPtr.Zero), d3d);
            var dxgi = Query(d3d, "54ec77fa-1377-44e6-8c32-88fd5f44c84c"); // IDXGIDevice
            var factoryId = new Guid("50c83a1c-e072-4c48-87b0-3630fa36a6d0");
            Own(CreateDXGIFactory2(0, ref factoryId, out factory), factory);

            var desc = new ChainDesc {
                Width = size.Width, Height = size.Height, Format = 87, // BGRA8
                Samples = 1, Usage = 0x20, Count = 3, Effect = 3, // flip sequential
                Alpha = 1, Flags = 0x40 // premultiplied, frame-latency waitable object
            };
            Own(Method<CreateChain>(factory, 24)(factory, d3d, ref desc, IntPtr.Zero, out chain), chain);
            swap = Query(chain, "a8be2ac4-199f-4946-b331-79599fb98de7"); // IDXGISwapChain2
            Check(Method<SetLatency>(swap, 31)(swap, 2));
            Ready = Method<LatencyEvent>(swap, 33)(swap);
            if (Ready == IntPtr.Zero) throw new COMException("DXGI zamanlama desteği yok.");
            var surfaceId = new Guid("cafcb56c-6ac3-4889-bf47-9e23bbd260ec");
            Own(Method<GetBuffer>(swap, 9)(swap, 0, ref surfaceId, out surface), surface);
            Own(D2D1CreateDeviceContext(surface, IntPtr.Zero, out context), context);
            Method<SetDpi>(context, 51)(context, 96, 96);
            begin = Method<BeginDraw>(context, 48);
            clear = Method<ClearTarget>(context, 47);
            end = Method<EndDraw>(context, 49);
            upload = Method<CreateBitmap>(context, 4);
            draw = Method<DrawBitmap>(context, 26);
            present = Method<PresentSwap>(swap, 8);

            var compId = new Guid("c37ea93a-e7aa-450d-b16f-9746cb0407f3");
            Own(DCompositionCreateDevice(dxgi, ref compId, out comp), comp);
            Own(Method<CreateTarget>(comp, 6)(comp, window, 1, out target), target);
            Own(Method<CreateVisual>(comp, 7)(comp, out visual), visual);
            Check(Method<SetObject>(visual, 15)(visual, chain)); // SetContent
            Check(Method<SetObject>(target, 3)(target, visual)); // SetRoot
            Check(Method<Commit>(comp, 3)(comp));
        }

        internal void Begin()
        {
            begin(context);
            clear(context, IntPtr.Zero);
        }

        internal void Finish()
        {
            Check(end(context, IntPtr.Zero, IntPtr.Zero));
            Check(present(swap, 1, 0));
        }

        internal void Draw(Bitmap image, float x, float y, int srcX, int srcY, int w, int h, bool changed,
            float displayWidth = 0, float displayHeight = 0)
        {
            IntPtr texture;
            bool known = textures.TryGetValue(image, out texture);
            if (!known || changed)
            {
                var size = image.Size;
                var data = image.LockBits(new Rectangle(Point.Empty, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                try
                {
                    if (known) Check(copy(texture, IntPtr.Zero, data.Scan0, data.Stride));
                    else
                    {
                        var props = new ImageProperties { Format = 87, Alpha = 1, DpiX = 96, DpiY = 96 };
                        Check(upload(context, size, data.Scan0, data.Stride, ref props, out texture));
                        textures.Add(image, texture);
                        if (copy == null) copy = Method<CopyPixels>(texture, 10); // ID2D1Bitmap::CopyFromMemory
                    }
                }
                finally { image.UnlockBits(data); }
            }
            var dest = new Box(x - origin.X, y - origin.Y, displayWidth > 0 ? displayWidth : w,
                displayHeight > 0 ? displayHeight : h);
            var src = new Box(srcX, srcY, w, h);
            draw(context, texture, ref dest, 1, 1, ref src); // Linear subpixel sampling
        }

        internal void Forget(Bitmap image)
        {
            IntPtr texture;
            if (!textures.TryGetValue(image, out texture)) return;
            textures.Remove(image);
            Marshal.Release(texture);
        }

        public void Dispose()
        {
            if (Ready != IntPtr.Zero) { CloseHandle(Ready); Ready = IntPtr.Zero; }
            foreach (var texture in textures.Values) Marshal.Release(texture);
            textures.Clear();
            for (int i = resources.Count - 1; i >= 0; i--) Marshal.Release(resources[i]);
            resources.Clear();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ChainDesc
        {
            public int Width, Height, Format, Stereo, Samples, Quality, Usage, Count, Scaling, Effect, Alpha, Flags;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Box
        {
            public float Left, Top, Right, Bottom;
            public Box(float x, float y, float w, float h) { Left = x; Top = y; Right = x + w; Bottom = y + h; }
        }
        [StructLayout(LayoutKind.Sequential)]
        struct ImageProperties { public int Format, Alpha; public float DpiX, DpiY; }

        delegate int CreateChain(IntPtr self, IntPtr device, ref ChainDesc desc, IntPtr restrict, out IntPtr chain);
        delegate int SetLatency(IntPtr self, int count);
        delegate IntPtr LatencyEvent(IntPtr self);
        delegate int GetBuffer(IntPtr self, int index, ref Guid iid, out IntPtr surface);
        delegate int CreateTarget(IntPtr self, IntPtr window, int top, out IntPtr target);
        delegate int CreateVisual(IntPtr self, out IntPtr visual);
        delegate int SetObject(IntPtr self, IntPtr obj);
        delegate int Commit(IntPtr self);
        delegate int PresentSwap(IntPtr self, int interval, int flags);
        delegate void BeginDraw(IntPtr self);
        delegate void SetDpi(IntPtr self, float x, float y);
        delegate void ClearTarget(IntPtr self, IntPtr transparent);
        delegate int EndDraw(IntPtr self, IntPtr tag1, IntPtr tag2);
        delegate int CreateBitmap(IntPtr self, Size size, IntPtr data, int pitch, ref ImageProperties props, out IntPtr image);
        delegate int CopyPixels(IntPtr self, IntPtr box, IntPtr data, int pitch);
        delegate void DrawBitmap(IntPtr self, IntPtr image, ref Box dest, float opacity, int filter, ref Box src);

        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter, int driverType, IntPtr software,
            int flags, IntPtr levels, int count, int version, out IntPtr device, IntPtr level, IntPtr context);
        [DllImport("dxgi.dll")] static extern int CreateDXGIFactory2(int flags, ref Guid iid, out IntPtr factory);
        [DllImport("dcomp.dll")] static extern int DCompositionCreateDevice(IntPtr device, ref Guid iid, out IntPtr result);
        [DllImport("d2d1.dll")] static extern int D2D1CreateDeviceContext(IntPtr surface, IntPtr properties, out IntPtr context);
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KisMasali
{
    internal sealed class Scene : IDisposable
    {
        readonly Rectangle area;
        readonly float scale;
        readonly Random random = new Random();
        readonly Settings settings;
        readonly Dictionary<IntPtr, Drift> saved = new Dictionary<IntPtr, Drift>();
        readonly List<Drift> active = new List<Drift>();
        readonly List<Friend> friends = new List<Friend>();
        readonly List<Spot> spots = new List<Spot>();
        readonly Layer sky, machine;
        readonly Drift floor;
        readonly Action menu;
        readonly Size truckSize, friendSize;
        Snowfall weather;
        Layer placement;
        GpuCanvas gpu;
        readonly Bitmap[] waves = new Bitmap[2];
        float sweptArea;
        internal float PileHeight { get { return (float)Math.Sqrt(sweptArea) * .49f; } }
        readonly Bitmap[] treads = new Bitmap[24];
        Point shownAt, lastCursor;
        string shownHint;
        float lastPlacement;
        internal IntPtr FrameReady { get { return gpu == null ? IntPtr.Zero : gpu.Ready; } }
        float time, nextScan, placeUntil, noticeUntil;
        string notice;
        int nextStyle;
        int direction = 1;
        float truckX, distance;
        double plowTimeLeft;
        internal int PlowTimeLeft { get { return (int)Math.Ceiling(plowTimeLeft); } }
        bool hovered, wasDriving, parkDirty = true;
        internal bool Driving { get; private set; }
        internal bool Building { get { return placement != null; } }
        internal bool PanelOpen;
        internal int Count { get { return friends.Count; } }

        sealed class Friend
        {
            internal Layer Sprite;
            internal Drift Shelf;
            internal float LocalX, Born, WaveUntil, LastDraw;
            internal Point LastPosition;
            internal int Style;
            internal bool Hover;
            internal int X { get { return Shelf.Left + (int)LocalX; } }
        }

        struct Spot
        {
            internal Drift Shelf;
            internal int Left, Right;
        }

        internal Scene(Rectangle area, float scale, Settings settings, Action menu, bool accelerate = true)
        {
            this.area = area;
            this.scale = scale;
            this.settings = settings;
            this.menu = menu;
            truckSize = new Size(Px(90), Px(60));
            friendSize = new Size(Px(74), Px(91));
            sky = new Layer(area.Size, false);
            if (accelerate)
            {
                try { gpu = new GpuCanvas(sky.Handle, area); }
                catch (COMException) { }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }
                catch (ArgumentException) { }
            }
            machine = new Layer(truckSize, true);
            machine.OnPress = delegate(MouseButtons button, Point point) {
                if (button == MouseButtons.Left) StartPlow();
                else menu();
            };
            truckX = area.Left + Px(12);
            var edge = new WindowEdges.Edge { Handle = IntPtr.Zero, Left = area.Left, Top = area.Bottom, Width = area.Width };
            edge.Visible.Add(new Rectangle(area.Left, area.Bottom, area.Width, area.Height));
            floor = new Drift(edge, scale, 59);
            ResetPlowTimer();
            ChangeDensity();
            Refresh();
        }

        int Px(float value) { return (int)Math.Round(value * scale); }

        internal void ChangeDensity()
        {
            if (weather != null) weather.Dispose();
            weather = new Snowfall(area, scale, settings.Density, random);
        }

        internal void Refresh()
        {
            active.Clear();
            if (settings.Windows)
            {
                foreach (var edge in WindowEdges.Scan(area, scale))
                {
                    if (edge.Width > 65500) continue;
                    Drift drift;
                    if (!saved.TryGetValue(edge.Handle, out drift))
                    {
                        drift = new Drift(edge, scale, random.Next(1024));
                        saved.Add(edge.Handle, drift);
                    }
                    else drift.Move(edge);
                    drift.LastSeen = time;
                    active.Add(drift);
                }
            }
            // Follow restored windows closely. Scan less often on a maximized desktop.
            nextScan = time + (active.Count > 0 ? .055f : .18f);
            if (settings.Ground) active.Add(floor);

            List<IntPtr> expired = null;
            foreach (var pair in saved)
            {
                var shelf = pair.Value;
                if (shelf.LastSeen == time) continue;
                if (!IsWindow(pair.Key) || time - shelf.LastSeen > 180 && !friends.Exists(f => f.Shelf == shelf))
                {
                    if (expired == null) expired = new List<IntPtr>();
                    expired.Add(pair.Key);
                    for (int i = friends.Count - 1; i >= 0; i--)
                        if (friends[i].Shelf == shelf) Remove(friends[i], false);
                    shelf.Dispose();
                }
            }
            if (expired != null) foreach (IntPtr key in expired) saved.Remove(key);
            if (Building) FindSpots();
        }

        internal void Tell(string message, float seconds)
        {
            notice = message;
            noticeUntil = time + seconds;
        }

        internal void Hide()
        {
            EndBuild();
            sky.Hide();
            machine.Hide();
            foreach (var f in friends) f.Sprite.Hide();
            parkDirty = true;
        }

        internal void Tick(float dt, Point cursor)
        {
            time += dt;
            if (time >= nextScan) Refresh();
            weather.Step(dt, time, active);
            if (Driving) Drive(dt);
            else AdvancePlowTimer(dt);

            string hint = null;
            Point at = Point.Empty;
            UpdateTruck(cursor, ref hint, ref at);
            foreach (Friend f in friends) UpdateFriend(f, cursor, ref hint, ref at);
            if (Building || PanelOpen) hint = null;
            else if (noticeUntil > time && !Driving)
            {
                hint = notice;
                at = new Point((int)truckX + truckSize.Width / 2, area.Bottom - truckSize.Height - Px(10));
            }
            try { Render(hint, at); }
            catch (COMException)
            {
                if (gpu == null) throw;
                // Retain the scene after a graphics driver reset.
                gpu.Dispose();
                gpu = null;
                Render(hint, at);
            }
            if (!machine.Visible && !Building) ShowTruck();
            if (Building)
            {
                if (spots.Count == 0 || (GetAsyncKeyState(27) & 0x8000) != 0 || time >= placeUntil)
                    EndBuild();
                else if (time - lastPlacement >= (cursor == lastCursor ? .1f : .022f)) DrawPlacement(cursor);
            }
        }

        void Render(string hint, Point at)
        {
            // The layered host needs uploading only when its text changes.
            // The particles and drifts are composited on top by Direct2D.
            var g = sky.Canvas;
            bool updateHost = gpu == null || !sky.Visible || hint != shownHint || (hint != null && at != shownAt);
            if (updateHost)
            {
                g.Clear(Color.Transparent);
                g.TranslateTransform(-area.X, -area.Y);
            }
            try
            {
                if (gpu != null) gpu.Begin();
                weather.Paint(g, time, gpu);
                foreach (var d in active)
                    if (d.Ground && Driving && gpu != null)
                        d.Paint(g, gpu, direction > 0 ? (int)Front : area.Left, direction > 0 ? area.Right : (int)Front);
                    else d.Paint(g, gpu);
                if (Driving && settings.Ground) DrawBowWave(g);
                if (gpu != null) gpu.Finish();
                if (updateHost)
                {
                    if (hint != null) Label(g, hint, at.X, at.Y);
                    sky.Present(area.Location, 255);
                    shownHint = hint;
                    shownAt = at;
                }
            }
            finally { if (updateHost) g.ResetTransform(); }
        }

        internal void ResetPlowTimer()
        {
            plowTimeLeft = settings.PlowSeconds;
        }

        // Only count active snowfall time. Pausing the app stops scene ticks.
        // A parked truck waits a full interval after either kind of pass.
        internal void AdvancePlowTimer(double seconds)
        {
            if (!settings.AutoPlow || !settings.Ground || Building || Driving) return;
            plowTimeLeft -= seconds;
            if (plowTimeLeft <= 0) StartPlow();
        }

        internal void StartPlow()
        {
            EndBuild();
            noticeUntil = 0;
            if (Driving) return;
            if (!settings.Ground)
            {
                Tell(Strings.EnableGround, 4);
                return;
            }
            Driving = true;
            ResetPlowTimer();
            distance = 0;
            sweptArea = floor.Plow(direction == 1 ? area.Left : area.Right, Front);
        }

        float Front { get { return truckX + (direction == 1 ? truckSize.Width : 0); } }

        void Drive(float dt)
        {
            float old = Front;
            float speed = Math.Max(215 * scale, area.Width / 6.6f);
            float delta = dt * speed;
            distance += delta / scale;
            truckX += direction * delta;
            float left = area.Left + Px(12), right = area.Right - truckSize.Width - Px(12);
            bool done = truckX >= right || truckX <= left;
            truckX = Math.Max(left, Math.Min(right, truckX));
            float snow = floor.Plow(old, Front);
            sweptArea += snow;
            if (snow > 0) weather.Spray(Front + direction * PileHeight * .42f, area.Bottom - PileHeight * .82f,
                Math.Min(7, (int)(snow / (scale * scale) / 15) + 1), direction);
            if (done)
            {
                floor.Plow(area.Left, area.Right);
                if (sweptArea > 0) weather.Spray(Front, area.Bottom - PileHeight * .56f, 32, direction);
                sweptArea = 0;
                Driving = false;
                direction *= -1;
                parkDirty = true;
            }
        }

        void DrawBowWave(Graphics g)
        {
            // With a constant profile, doubling the collected area increases
            // both dimensions by sqrt(2). There is no distance or size cap.
            if (sweptArea <= 0) return;
            float h = PileHeight, w = h * 1.68f;
            float overlap = Math.Min(8 * scale, w * .27f);
            float x = direction > 0 ? Front - overlap : Front + overlap - w;
            int side = direction > 0 ? 0 : 1;
            if (waves[side] == null) waves[side] = MakePile(direction < 0);
            var wave = waves[side];
            if (gpu != null)
                gpu.Draw(wave, x, area.Bottom - h, 0, 0, wave.Width, wave.Height, false, w, h);
            else g.DrawImage(wave, new RectangleF(x, area.Bottom - h, w, h));
        }

        static Bitmap MakePile(bool mirror)
        {
            var image = new Bitmap(336, 200, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(image))
            using (var pile = new GraphicsPath())
            using (var body = new LinearGradientBrush(new Point(0, 10), new Point(0, 201),
                Color.White, Color.FromArgb(148, 202, 237)))
            using (var rim = new Pen(Color.White, 9))
            using (var edge = new Pen(Color.FromArgb(100, 57, 112, 170), 14))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (mirror) { g.TranslateTransform(image.Width, 0); g.ScaleTransform(-1, 1); }
                pile.AddBezier(3, 208, 3, 153, 4, 116, 24, 79);
                pile.AddBezier(24, 79, 34, 52, 45, 39, 63, 38);
                pile.AddBezier(63, 38, 83, -7, 157, 2, 169, 46);
                pile.AddBezier(169, 46, 194, 44, 223, 61, 231, 103);
                pile.AddBezier(231, 103, 266, 103, 282, 128, 284, 149);
                pile.AddBezier(284, 149, 308, 152, 324, 166, 331, 210);
                g.DrawPath(edge, pile);
                g.FillPath(body, pile);
                g.DrawPath(rim, pile);
                using (var glint = new Pen(Color.FromArgb(190, 255, 255, 255), 6))
                {
                    glint.StartCap = glint.EndCap = LineCap.Round;
                    g.DrawBezier(glint, 60, 111, 81, 65, 138, 65, 155, 84);
                    g.DrawBezier(glint, 147, 165, 164, 129, 208, 116, 239, 151);
                }
                g.FillEllipse(Brushes.White, 123, 128, 8, 8);
                g.FillEllipse(Brushes.White, 107, 141, 5, 5);
                g.FillEllipse(Brushes.White, 252, 168, 7, 7);
            }
            return image;
        }

        void UpdateTruck(Point cursor, ref string hint, ref Point at)
        {
            Rectangle rect = new Rectangle((int)truckX, area.Bottom - truckSize.Height, truckSize.Width, truckSize.Height);
            bool hover = !Building && !PanelOpen && rect.Contains(cursor);
            if (hover && !Driving)
            {
                hint = Strings.PlowHint;
                at = new Point(rect.Left + rect.Width / 2, rect.Top - Px(10));
            }
            if (Driving || wasDriving || hover != hovered || parkDirty)
            {
                var g = machine.Canvas;
                g.Clear(Color.Transparent);
                if (Driving)
                {
                    // The tread pattern repeats every six design pixels.
                    int phase = (int)distance % 6;
                    bool light = hover || (int)(time * 5) % 2 == 0;
                    int index = phase + (light ? 6 : 0) + (direction < 0 ? 12 : 0);
                    if (treads[index] == null)
                    {
                        treads[index] = new Bitmap(truckSize.Width, truckSize.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                        using (var art = Graphics.FromImage(treads[index])) PaintTruck(art, phase, true, light);
                    }
                    g.DrawImageUnscaled(treads[index], 0, 0);
                }
                else PaintTruck(g, 0, false, hover);
                if (machine.Visible) ShowTruck();
                parkDirty = false;
            }
            hovered = hover;
            wasDriving = Driving;
        }

        void PaintTruck(Graphics g, int phase, bool moving, bool light)
        {
            if (direction < 0) g.TranslateTransform(truckSize.Width, 0);
            g.ScaleTransform(direction * truckSize.Width / 108f, truckSize.Height / 72f);
            DozerArt.Draw(g, phase * 1.0472f, moving ? 1 : 0, light);
            g.ResetTransform();
        }

        void ShowTruck()
        {
            machine.Present(new Point((int)truckX, area.Bottom - truckSize.Height), 255);
        }

        internal void BeginBuild()
        {
            EndBuild();
            if (Driving) { Tell(Strings.WaitForPlow, 8); return; }
            Refresh();
            if (friends.Count >= 16) { Tell(Strings.Full, 4); return; }
            if (active.Count == 0) { Tell(Strings.NoSurface, 4); return; }
            FindSpots();
            if (spots.Count == 0) { Tell(Strings.NotEnough, 4); return; }
            placement = new Layer(area.Size, true);
            placement.OnPress = delegate(MouseButtons button, Point point) {
                if (button == MouseButtons.Right) EndBuild();
                else if (!BuildAt(point)) EndBuild();
            };
            placeUntil = time + 22;
            noticeUntil = 0;
            DrawPlacement(Cursor.Position);
        }

        internal void EndBuild()
        {
            spots.Clear();
            if (placement == null) return;
            placement.Dispose();
            placement = null;
        }

        bool Fits(Drift d, int x)
        {
            int half = friendSize.Width / 2 + 1;
            foreach (var s in d.Spans)
                if (x - half >= s.Left && x + half <= s.Right && s.Height >= friendSize.Height + Px(7))
                    return true;
            return false;
        }

        // Only mark regions where there is enough usable snow. Leave both
        // parking places free, even when the truck is at the other end.
        void FindSpots()
        {
            spots.Clear();
            int half = friendSize.Width / 2 + 1;
            int step = Math.Max(1, Px(4));
            foreach (var d in active)
            {
                foreach (Rectangle span in d.Spans)
                {
                    if (span.Width < 2 * half || span.Height < friendSize.Height + Px(7)) continue;
                    int pad = half + (d.Ground ? Px(15) + truckSize.Width : 0);
                    int left = span.Left + pad, right = span.Right - pad;
                    bool run = false;
                    int first = left;
                    for (int x = left; x <= right + step; x += step)
                    {
                        bool available = x <= right && d.Gather(x, false);
                        if (available) foreach (Friend f in friends)
                            if (active.Contains(f.Shelf) && Math.Abs(f.Shelf.Top - d.Top) < friendSize.Height &&
                                Math.Abs(f.X - x) < friendSize.Width) { available = false; break; }
                        if (available && !run) first = x;
                        if (!available && run) spots.Add(new Spot { Shelf = d, Left = first, Right = x - step });
                        run = available;
                    }
                }
            }
        }

        Drift Choose(Point cursor, out int center)
        {
            center = cursor.X;
            Drift chosen = null;
            float best = Px(116);
            foreach (var range in spots)
            {
                int x = Math.Max(range.Left, Math.Min(range.Right, cursor.X));
                float score = Math.Abs(range.Shelf.Top - Px(9) - cursor.Y) + Math.Abs(x - cursor.X) * 1.5f;
                if (score < best) { best = score; chosen = range.Shelf; center = x; }
            }
            return chosen;
        }

        void DrawPlacement(Point cursor)
        {
            lastCursor = cursor;
            lastPlacement = time;
            var g = placement.Canvas;
            g.Clear(Color.FromArgb(18, 7, 29, 57));
            g.TranslateTransform(-area.X, -area.Y);
            using (var pen = new Pen(Color.FromArgb(218, 43, 213, 198), scale * 2.4f))
            {
                pen.DashStyle = DashStyle.Dash;
                foreach (var range in spots)
                    g.DrawLine(pen, range.Left - Px(10), range.Shelf.Top - Px(2), range.Right + Px(10), range.Shelf.Top - Px(2));
            }
            int x;
            var shelf = Choose(cursor, out x);
            if (shelf != null)
            {
                g.TranslateTransform(x - friendSize.Width / 2, shelf.Top - friendSize.Height);
                g.ScaleTransform(friendSize.Width / 88f, friendSize.Height / 108f);
                SnowmanArt.Draw(g, time, true, nextStyle % 3);
                g.ResetTransform();
                g.TranslateTransform(-area.X, -area.Y);
            }
            string msg = shelf == null ? Strings.PickSpot : Strings.Place;
            Label(g, msg, area.Left + area.Width / 2, area.Top + Px(60));
            g.ResetTransform();
            placement.Present(area.Location, 255);
        }

        internal bool BuildAt(Point cursor)
        {
            int x;
            var shelf = Choose(cursor, out x);
            if (shelf == null || !shelf.Gather(x, true)) return false;
            EndBuild();
            var f = new Friend {
                Shelf = shelf, Born = time, Style = nextStyle++ % 3, LocalX = x - shelf.Left,
                Sprite = new Layer(friendSize, true), LastDraw = -1
            };
            friends.Add(f);
            f.Sprite.OnPress = delegate(MouseButtons button, Point point) {
                if (button == MouseButtons.Right) Remove(f, true);
                else { f.WaveUntil = time + .8f; weather.Spray(f.X, f.Shelf.Top - Px(47), 12, 0); }
            };
            weather.Spray(x, shelf.Top - Px(8), 36, 0);
            Tell(Strings.MeltHint, 3.4f);
            return true;
        }

        void Remove(Friend f, bool melt)
        {
            if (melt)
            {
                for (int k = -4; k <= 4; ++k) f.Shelf.Deposit(f.X + Px(k * 8), 2f);
                weather.Spray(f.X, f.Shelf.Top - Px(22), 32, 0);
            }
            friends.Remove(f);
            f.Sprite.Dispose();
        }

        void UpdateFriend(Friend f, Point cursor, ref string hint, ref Point at)
        {
            if (!active.Contains(f.Shelf) || !Fits(f.Shelf, f.X)) { f.Sprite.Hide(); return; }
            float age = time - f.Born;
            int y = f.Shelf.Top - friendSize.Height - (int)Math.Min(Px(6), f.Shelf.Depth(f.X) * .37f);
            if (f.Shelf.Ground)
            {
                float proximity = Math.Abs(f.X - truckX - truckSize.Width / 2f);
                if (Driving && proximity < Px(133))
                    y -= (int)(Px(84) * Math.Min(1, (Px(133) - proximity) / Px(58)));
                else if (!Driving && proximity < Px(79)) { f.Sprite.Hide(); return; }
            }
            var p = new Point(f.X - friendSize.Width / 2, y);
            bool hover = !Building && !PanelOpen && new Rectangle(p, friendSize).Contains(cursor);
            if (hover)
            {
                hint = Strings.WaveHint;
                at = new Point(f.X, y - Px(7));
            }
            if (age >= .48f && f.Sprite.Visible && p == f.LastPosition && hover == f.Hover &&
                time - f.LastDraw < .11f) return;
            f.LastPosition = p;
            f.Hover = hover;
            f.LastDraw = time;
            var g = f.Sprite.Canvas;
            g.Clear(Color.Transparent);
            var rise = Math.Min(1, age / .42f);
            float zoom = 1 - (1 - rise) * (1 - rise) * .87f;
            g.TranslateTransform(friendSize.Width * (1 - zoom) / 2, friendSize.Height * (1 - zoom));
            g.ScaleTransform(zoom * friendSize.Width / 88f, zoom * friendSize.Height / 108f);
            SnowmanArt.Draw(g, age, hover || time < f.WaveUntil || age < 1.2f, f.Style);
            g.ResetTransform();
            f.Sprite.Present(p, 255);
        }

        void Label(Graphics g, string text, int x, int bottom)
        {
            using (var font = new Font("Segoe UI", 13 * scale, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var bg = new SolidBrush(Color.FromArgb(244, 14, 43, 66)))
            using (var pen = new Pen(Color.FromArgb(185, 134, 214, 228), scale))
            using (var pill = new GraphicsPath())
            {
                var size = g.MeasureString(text, font);
                int w = (int)Math.Ceiling(size.Width) + Px(26), h = Px(35);
                int left = Math.Max(area.Left + Px(10), Math.Min(x - w / 2, area.Right - w - Px(10)));
                bottom = Math.Max(bottom, area.Top + h + Px(6));
                pill.AddArc(left, bottom - h, h, h, 90, 180);
                pill.AddArc(left + w - h, bottom - h, h, h, 270, 180);
                pill.CloseFigure();
                g.FillPath(bg, pill);
                g.DrawPath(pen, pill);
                g.DrawString(text, font, Brushes.White, left + (w - size.Width) / 2, bottom - (h + size.Height) / 2);
            }
        }

        public void Dispose()
        {
            EndBuild();
            weather.Dispose();
            floor.Dispose();
            foreach (var d in saved.Values) d.Dispose();
            foreach (var f in friends) f.Sprite.Dispose();
            machine.Dispose();
            foreach (var b in treads) if (b != null) b.Dispose();
            foreach (var b in waves) if (b != null) b.Dispose();
            if (gpu != null) gpu.Dispose();
            sky.Dispose();
        }

        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr window);
    }
}

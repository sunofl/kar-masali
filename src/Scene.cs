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
        readonly PlowedSnow load;
        internal float PileHeight { get { return load.Height * scale; } }
        internal float SweptArea { get { return load.Collected; } }
        readonly Bitmap[] bodies = new Bitmap[4];
        readonly Bitmap[,] treads;
        readonly int trackTop, phases;
        Point shownAt, lastCursor;
        string shownHint;
        float lastPlacement;
        internal IntPtr FrameReady { get { return gpu == null ? IntPtr.Zero : gpu.Ready; } }
        float time, nextScan, placeUntil, noticeUntil;
        string notice;
        int nextStyle;
        int direction = 1;
        float truckX, driveTime;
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
            internal float LocalX, Born, WaveUntil, LastDraw, Jump;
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
            load = new PlowedSnow(scale, random);
            phases = (int)Math.Ceiling(DozerArt.TrackPeriod * truckSize.Width / 108f);
            treads = new Bitmap[2, phases];
            trackTop = (int)(truckSize.Height * 46 / 72f);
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
            foreach (Friend f in friends) UpdateFriend(f, dt, cursor, ref hint, ref at);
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
                if (Driving && settings.Ground) load.Paint(g, gpu, Front, area.Bottom, direction);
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
            driveTime = 0;
            load.Clear();
            load.Collect(floor.Plow(direction == 1 ? area.Left : area.Right, Front));
        }

        float Front { get { return truckX + (direction == 1 ? truckSize.Width : 0); } }

        void Drive(float dt)
        {
            float old = Front;
            float speed = Math.Max(215 * scale, area.Width / 6.6f);
            float left = area.Left + Px(12), right = area.Right - truckSize.Width - Px(12);
            float travel = Math.Max(0, right - left);
            // Integrate linear acceleration and braking analytically, including
            // frames that straddle the start or end of a ramp.
            float ramp = Math.Min(.21f, travel / speed);
            float duration = travel / speed + ramp;
            driveTime += dt;
            float remaining = duration - driveTime;
            float distance;
            if (remaining <= 0) distance = travel;
            else if (driveTime < ramp) distance = speed * driveTime * driveTime / (2 * ramp);
            else if (remaining < ramp) distance = travel - speed * remaining * remaining / (2 * ramp);
            else distance = speed * (driveTime - .5f * ramp);
            truckX = direction > 0 ? left + distance : right - distance;
            float velocity = dt > 0 ? Math.Abs(Front - old) / dt : 0;
            float snow = floor.Plow(old, Front);
            float edge = direction > 0 ? area.Right - Front : Front - area.Left;
            load.Collect(snow);
            load.Advance(dt, velocity, edge);
            if (settings.Ground && snow > 0)
                load.Spray(weather, snow, Front, area.Bottom, direction, velocity);
            if (remaining > 0 || (load.Count > 0 && remaining > -.28f)) return;

            floor.Plow(area.Left, area.Right);
            load.Clear();
            Driving = false;
            direction *= -1;
            parkDirty = true;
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
                if (Driving) DrawMovingTruck(g, hover || (int)(time * 5) % 2 == 0);
                else
                {
                    TransformTruck(g);
                    DozerArt.Draw(g, 0, 0, hover);
                    g.ResetTransform();
                }
                if (machine.Visible) ShowTruck();
                parkDirty = false;
            }
            hovered = hover;
            wasDriving = Driving;
        }

        void TransformTruck(Graphics g)
        {
            if (direction < 0) g.TranslateTransform(truckSize.Width, 0);
            g.ScaleTransform(direction * truckSize.Width / 108f, truckSize.Height / 72f);
        }

        // Cache only the thin moving strip per phase. The cab and lights
        // are independent of travel, and never need a full set of frames.
        void DrawMovingTruck(Graphics g, bool light)
        {
            int side = direction > 0 ? 0 : 1;
            int body = side * 2 + (light ? 1 : 0);
            var format = System.Drawing.Imaging.PixelFormat.Format32bppPArgb;
            if (bodies[body] == null)
            {
                bodies[body] = new Bitmap(truckSize.Width, truckSize.Height, format);
                using (var art = Graphics.FromImage(bodies[body]))
                {
                    TransformTruck(art);
                    DozerArt.DrawBody(art, 1, light);
                }
            }
            g.DrawImageUnscaled(bodies[body], 0, 0);

            // Use the actual pixel position of the layered window. A shoe
            // travelling backwards along the lower run stays on the ground.
            int start = side == 0 ? area.Left + Px(12) : area.Right - truckSize.Width - Px(12);
            float travel = Math.Abs((int)truckX - start) * 108f / truckSize.Width;
            int phase = (int)Math.Round(travel * phases / DozerArt.TrackPeriod) % phases;
            if (treads[side, phase] == null)
            {
                treads[side, phase] = new Bitmap(truckSize.Width, truckSize.Height - trackTop, format);
                using (var art = Graphics.FromImage(treads[side, phase]))
                {
                    art.TranslateTransform(0, -trackTop);
                    TransformTruck(art);
                    DozerArt.DrawTracks(art, phase * DozerArt.TrackPeriod / phases);
                }
            }
            g.DrawImageUnscaled(treads[side, phase], 0, trackTop);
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

        void UpdateFriend(Friend f, float dt, Point cursor, ref string hint, ref Point at)
        {
            if (!active.Contains(f.Shelf) || !Fits(f.Shelf, f.X)) { f.Sprite.Hide(); return; }
            float age = time - f.Born;
            int y = f.Shelf.Top - friendSize.Height - (int)Math.Min(Px(6), f.Shelf.Depth(f.X) * .37f);
            if (f.Shelf.Ground)
            {
                // Start the hop when the leading snow reaches the snowman.
                // Smooth the crest so individual airborne grains cannot jerk it up.
                float lift = 0;
                if (Driving)
                {
                    float ahead = direction * (f.X - Front);
                    float span = ahead > 0 ? load.Width * scale + Px(78) : truckSize.Width + Px(72);
                    float t = ahead / span;
                    lift = Math.Max(0, 1 - t * t) * Math.Max(Px(90), PileHeight + Px(24));
                }
                else if (Math.Abs(f.X - truckX - truckSize.Width / 2f) < Px(79)) { f.Sprite.Hide(); return; }
                f.Jump += (lift - f.Jump) * (1 - (float)Math.Exp(-dt * 23));
                y -= (int)Math.Round(f.Jump);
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
            foreach (var b in bodies) if (b != null) b.Dispose();
            load.Dispose();
            if (gpu != null) gpu.Dispose();
            sky.Dispose();
        }

        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr window);
    }
}

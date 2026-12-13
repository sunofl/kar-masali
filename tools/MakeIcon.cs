// Compile with the .NET Framework C# compiler, then run from the project root.
// The optional first argument selects another output .ico file.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class MakeIcon
{
    private static GraphicsPath Tile(float inset, float radius)
    {
        float d = 2 * radius, end = 256 - inset - d;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(inset, inset, d, d, 180, 90);
        path.AddArc(end, inset, d, d, 270, 90);
        path.AddArc(end, end, d, d, 0, 90);
        path.AddArc(inset, end, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void Star(Graphics g, float x, float y, float scale)
    {
        GraphicsState state = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(scale, scale);
        using (GraphicsPath shape = new GraphicsPath())
        using (Brush gold = new LinearGradientBrush(new Point(0,-22), new Point(0,22),
                                                    Color.LemonChiffon, Color.FromArgb(255,178,43)))
        {
            shape.AddBezier(0,-22, 4,-6, 5,-4, 19,0);
            shape.AddBezier(19,0, 5,4, 4,6, 0,22);
            shape.AddBezier(0,22, -4,6, -5,4, -19,0);
            shape.AddBezier(-19,0, -5,-4, -4,-6, 0,-22);
            g.FillPath(gold, shape);
        }
        g.Restore(state);
    }

    private static void Flake(Graphics g, int size, Pen ink)
    {
        GraphicsState state = g.Save();
        g.TranslateTransform(128, 128);
        // Keep the small tray sizes open at the centre.
        float core = size < 32 ? 0 : 26;
        float stroke = ink.Width;
        bool small = size <= 20;
        int fork = small ? 23 : 26;
        Point[] branch = { new Point(-fork,-73), new Point(0,-52), new Point(fork,-73) };
        ink.StartCap = ink.EndCap = LineCap.Round;
        ink.LineJoin = LineJoin.Round;
        for (int i = 0; i < 6; i++)
        {
            if (core > 0)
                g.DrawLine(ink, 0, -core, core * 0.8660254f, -core / 2);
            g.DrawLine(ink, 0, -core, 0, small ? -103 : -94);
            if (small) ink.Width = 17;
            g.DrawLines(ink, branch);
            ink.Width = stroke;
            g.RotateTransform(60);
        }
        g.Restore(state);
    }

    private static Bitmap Draw(int size)
    {
        int scale = size < 64 ? 8 : 4;
        using (Bitmap source = new Bitmap(size * scale, size * scale, PixelFormat.Format32bppPArgb))
        using (Graphics g = Graphics.FromImage(source))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float zoom = source.Width / 256f;
            g.ScaleTransform(zoom, zoom);
            float inset = size < 32 ? 4 : 7;
            using (GraphicsPath tile = Tile(inset, 57))
            using (LinearGradientBrush sky = new LinearGradientBrush(new Point(64,0), new Point(192,256),
                       Color.FromArgb(12,199,184), Color.FromArgb(16,49,141)))
            using (Pen rim = new Pen(Color.FromArgb(130,6,52,94), size < 32 ? 6 : 3))
            {
                sky.InterpolationColors = new ColorBlend {
                    Colors = new[] { Color.FromArgb(18,205,184), Color.FromArgb(0,133,180),
                                     Color.FromArgb(26,48,147) },
                    Positions = new[] { 0f, .5f, 1f }
                };
                g.FillPath(sky, tile);
                g.DrawPath(rim, tile);
            }
            if (size >= 32)
            {
                using (GraphicsPath inner = Tile(inset+3, 54))
                using (Pen rim = new Pen(Color.FromArgb(80, Color.White), 3))
                    g.DrawPath(rim, inner);
                Star(g, 202, 48, 1);
                Star(g, 54, 208, .78f);
            }
            float stroke = size <= 20 ? 23 : size < 32 ? 20 : size < 48 ? 17 : 15;
            if (size >= 32)
            {
                GraphicsState state = g.Save();
                g.TranslateTransform(0, 4);
                using (Pen shade = new Pen(Color.FromArgb(60,8,34,100), stroke+1))
                    Flake(g, size, shade);
                g.Restore(state);
            }
            using (Pen snow = new Pen(Color.White, stroke))
                Flake(g, size, snow);

            Bitmap image = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics target = Graphics.FromImage(image))
            {
                target.InterpolationMode = InterpolationMode.HighQualityBicubic;
                target.PixelOffsetMode = PixelOffsetMode.Half;
                target.DrawImage(source, new Rectangle(0, 0, size, size),
                                 0, 0, source.Width, source.Height, GraphicsUnit.Pixel);
            }
            return image;
        }
    }

    private static byte[] Encode(int size)
    {
        using (Bitmap image = Draw(size))
        using (MemoryStream data = new MemoryStream())
        using (BinaryWriter output = new BinaryWriter(data))
        {
            if (size >= 128)
                image.Save(data, ImageFormat.Png);
            else
            {
                // Traditional 32-bit icon DIB. The header height includes the AND mask.
                byte[] mask = new byte[((size+31)/32)*4];
                output.Write(40);
                output.Write(size);
                output.Write(2*size);
                output.Write((ushort)1);
                output.Write((ushort)32);
                output.Write(new byte[24]);
                for (int y = size-1; y >= 0; y--)
                    for (int x = 0; x < size; x++)
                        output.Write(image.GetPixel(x, y).ToArgb());
                for (int y = size-1; y >= 0; y--)
                {
                    Array.Clear(mask, 0, mask.Length);
                    for (int x = 0; x < size; x++)
                        if (image.GetPixel(x, y).A == 0)
                            mask[x/8] |= (byte)(128 >> (x%8));
                    output.Write(mask);
                }
            }
            return data.ToArray();
        }
    }

    private static void Main(string[] args)
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };
        string file = Path.GetFullPath(args.Length == 0 ? @"assets\KarMasali.ico" : args[0]);
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        byte[][] images = Array.ConvertAll(sizes, Encode);
        using (BinaryWriter ico = new BinaryWriter(File.Create(file)))
        {
            ico.Write((ushort)0);
            ico.Write((ushort)1);
            ico.Write((ushort)sizes.Length);
            int offset = 6 + 16*sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int size = sizes[i] == 256 ? 0 : sizes[i];
                ico.Write((byte)size);
                ico.Write((byte)size);
                ico.Write((ushort)0);
                ico.Write((ushort)1);
                ico.Write((ushort)32);
                ico.Write(images[i].Length);
                ico.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] image in images) ico.Write(image);
        }
    }
}

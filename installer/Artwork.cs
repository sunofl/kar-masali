using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace KisMasali
{
    // Reuse the app's vector sprites for the wizard sidebar.
    internal static class Artwork
    {
        static void Main(string[] args)
        {
            using (var canvas = new Bitmap(328, 628, PixelFormat.Format24bppRgb))
            using (var g = Graphics.FromImage(canvas))
            {
                g.ScaleTransform(2, 2);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var sky = new LinearGradientBrush(new Point(0, 0), new Point(0, 213),
                    Color.FromArgb(9, 36, 70), Color.FromArgb(41, 141, 165)))
                    g.FillRectangle(sky, 0, 0, 164, 314);
                for (int i = 4; i > 0; i--)
                    using (var halo = new SolidBrush(Color.FromArgb(13, 250, 235, 185)))
                        g.FillEllipse(halo, 84 - 6 * i, 27 - 6 * i, 42 + 12 * i, 42 + 12 * i);
                using (var moon = new SolidBrush(Color.FromArgb(255, 241, 195)))
                    g.FillEllipse(moon, 84, 27, 42, 42);
                var random = new Random(1225);
                for (int row = 0; row < 2; row++)
                {
                    int y = 174 + 9 * row;
                    using (var pine = new SolidBrush(row == 0 ? Color.FromArgb(26, 110, 134) : Color.FromArgb(14, 69, 95)))
                    {
                        g.FillRectangle(pine, 0, y, 164, 205 - y);
                        for (int x = -5; x < 185; x += random.Next(10, 23))
                        {
                            int h = random.Next(25, 65) + (int)Math.Abs(83 - x) / 3;
                            for (int j = 0; j < 4; j++)
                            {
                                int top = y - h + j * h / 5;
                                int r = h * (4 + j) / 36;
                                g.FillPolygon(pine, new[] { new Point(x, top),
                                    new Point(x + r, top + h / 2), new Point(x - r, top + h / 2) });
                            }
                        }
                    }
                }
                for (int i = 0; i < 132; i++)
                {
                    float x = random.Next(164), y = random.Next(192), size = random.Next(5, 25) / 10f;
                    if (Math.Pow(x - 105, 2) + Math.Pow(y - 48, 2) < 470) continue;
                    using (var dot = new SolidBrush(Color.FromArgb(random.Next(85, 245), Color.White)))
                        g.FillEllipse(dot, x, y, size, size);
                }
                using (var ice = new LinearGradientBrush(new Point(0, 179), new Point(0, 314),
                    Color.FromArgb(250, 254, 255), Color.FromArgb(163, 215, 236)))
                {
                    g.FillEllipse(ice, -38, 180, 240, 90);
                    g.FillRectangle(ice, 0, 210, 164, 104);
                }
                using (var shadow = new SolidBrush(Color.FromArgb(54, 53, 127, 175)))
                    g.FillEllipse(shadow, 36, 181, 92, 13);
                var origin = g.Save();
                g.TranslateTransform(38, 82);
                SnowmanArt.Draw(g, 1.5f, true, 0);
                g.Restore(origin);
                g.FillEllipse(Brushes.White, -70, 271, 318, 102);
                g.TranslateTransform(25, 205);
                DozerArt.Draw(g, 0, 0, true);
                g.Flush();
                canvas.Save(args[0], ImageFormat.Bmp);
            }
        }
    }
}

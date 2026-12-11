// Draws the app icon ("Morse log": a log page whose lines are Morse code, with an
// orange check) and writes AppIcon.ico with the sizes Windows uses.
// The design is in AppIcon.svg; this draws the same shapes on a 64 x 64 grid.
//
// Build and run with MakeIcon.ps1 in this folder. It isn't part of the app's build.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class MakeIcon
{
    static readonly Color Navy = ColorTranslator.FromHtml("#0B2545");
    static readonly Color Paper = ColorTranslator.FromHtml("#F8FAFC");
    static readonly Color Ink = ColorTranslator.FromHtml("#1D4ED8");
    static readonly Color Amber = ColorTranslator.FromHtml("#F59E0B");

    static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 256 };

    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Usage: MakeIcon <out.ico> [png folder]");
            return 1;
        }

        var images = new List<byte[]>();
        foreach (int size in Sizes)
        {
            using (Bitmap bitmap = Draw(size))
            {
                // the 256 image is stored as PNG, the rest as bitmaps, which every
                // part of Windows and .NET reads
                images.Add(size == 256 ? Png(bitmap) : Dib(bitmap));
                if (args.Length > 1)
                    bitmap.Save(Path.Combine(args[1], "AppIcon-" + size + ".png"), ImageFormat.Png);
            }
        }

        WriteIco(args[0], images);
        Console.WriteLine("written " + Sizes.Length + " sizes");
        return 0;
    }

    static Bitmap Draw(int size)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            g.ScaleTransform(size / 64f, size / 64f);

            using (var b = new SolidBrush(Navy)) g.FillPath(b, RoundRect(2, 2, 60, 60, 13));
            using (var b = new SolidBrush(Paper)) g.FillPath(b, RoundRect(13, 9, 32, 42, 3));

            // the log lines, in Morse code
            using (var b = new SolidBrush(Ink))
            {
                Dah(g, b, 17, 15.5f, 9); Dit(g, b, 30, 17.5f); Dah(g, b, 34, 15.5f, 7);
                Dit(g, b, 19, 25.5f); Dit(g, b, 25, 25.5f); Dah(g, b, 29, 23.5f, 12);
                Dah(g, b, 17, 31.5f, 9); Dah(g, b, 29, 31.5f, 9);
                Dit(g, b, 19, 41.5f); Dit(g, b, 25, 41.5f);
            }

            // the check, with a navy edge that separates it from the page; bolder
            // with a thinner edge at the smallest sizes, so the orange still shows
            bool small = size <= 24;
            PointF[] check = { new PointF(31, 44), new PointF(39, 52), new PointF(54, 35) };
            using (Pen edge = RoundPen(Navy, small ? 10 : 11)) g.DrawLines(edge, check);
            using (Pen mark = RoundPen(Amber, small ? 8 : 6)) g.DrawLines(mark, check);
        }
        return bitmap;
    }

    static void Dit(Graphics g, Brush b, float cx, float cy)
    {
        g.FillEllipse(b, cx - 2, cy - 2, 4, 4);
    }

    static void Dah(Graphics g, Brush b, float x, float y, float width)
    {
        g.FillPath(b, RoundRect(x, y, width, 4, 2));
    }

    static Pen RoundPen(Color color, float width)
    {
        return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    }

    static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
    {
        float d = r * 2;
        var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    static byte[] Png(Bitmap bitmap)
    {
        using (var stream = new MemoryStream())
        {
            bitmap.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
    }

    // a 32-bit bitmap as an icon stores it: header with double height, rows
    // bottom-up in BGRA, then a 1-bit mask (all clear; the alpha channel is used)
    static byte[] Dib(Bitmap bitmap)
    {
        int size = bitmap.Width;
        int maskRow = ((size + 31) / 32) * 4;
        using (var stream = new MemoryStream())
        using (var w = new BinaryWriter(stream))
        {
            w.Write(40); w.Write(size); w.Write(size * 2);
            w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(size * size * 4 + maskRow * size);
            w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            for (int y = size - 1; y >= 0; y--)
                for (int x = 0; x < size; x++)
                {
                    Color c = bitmap.GetPixel(x, y);
                    w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
                }
            w.Write(new byte[maskRow * size]);
            return stream.ToArray();
        }
    }

    static void WriteIco(string path, List<byte[]> images)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)images.Count);
            int offset = 6 + 16 * images.Count;
            for (int i = 0; i < images.Count; i++)
            {
                int size = Sizes[i];
                w.Write((byte)(size >= 256 ? 0 : size)); w.Write((byte)(size >= 256 ? 0 : size));
                w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] image in images) w.Write(image);
        }
    }
}

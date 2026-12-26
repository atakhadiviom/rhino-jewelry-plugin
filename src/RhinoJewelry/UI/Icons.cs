using System;
using Eto.Drawing;

namespace RhinoJewelry.UI;

/// <summary>The plugin's own button icons, drawn in code so no image files are needed.</summary>
internal static class Icons
{
    private static readonly Color Metal = Color.FromArgb(212, 170, 60);
    private static readonly Color Stone = Color.FromArgb(70, 185, 205);
    private static readonly Color Ink = Color.FromArgb(45, 55, 65);
    private static readonly Color Cut = Color.FromArgb(215, 75, 75);

    private static Bitmap Draw(Action<Graphics> paint)
    {
        var bmp = new Bitmap(24, 24, PixelFormat.Format32bppRgba);
        using (var g = new Graphics(bmp))
        {
            g.AntiAlias = true;
            paint(g);
        }
        return bmp;
    }

    public static Bitmap FingerRail() => Draw(g =>
    {
        g.DrawEllipse(new Pen(Ink, 2), 3, 3, 18, 18);
        g.FillEllipse(Metal, 10, 1, 4, 4);
    });

    public static Bitmap Shank() => Draw(g =>
    {
        g.DrawEllipse(new Pen(Metal, 5), 4, 4, 16, 16);
    });

    public static Bitmap Gem() => Draw(g =>
    {
        g.FillPolygon(Stone, new PointF(3, 9), new PointF(7, 4), new PointF(17, 4), new PointF(21, 9), new PointF(12, 21));
        g.DrawLine(new Pen(Ink, 1), 3, 9, 21, 9);
    });

    public static Bitmap Head() => Draw(g =>
    {
        g.FillPolygon(Stone, new PointF(5, 8), new PointF(19, 8), new PointF(12, 16));
        var pen = new Pen(Metal, 2.5f);
        g.DrawLine(pen, 5, 5, 8, 21);
        g.DrawLine(pen, 19, 5, 16, 21);
        g.DrawLine(pen, 7, 17, 17, 17);
    });

    public static Bitmap Pave() => Draw(g =>
    {
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
            {
                float x = 2 + c * 7 + (r % 2) * 3.5f, y = 3 + r * 6.5f;
                if (x > 18) continue;
                g.FillEllipse(Stone, x, y, 5.5f, 5.5f);
            }
    });

    public static Bitmap Cutter() => Draw(g =>
    {
        g.FillPolygon(Cut, new PointF(5, 2), new PointF(19, 2), new PointF(19, 9), new PointF(12, 16), new PointF(5, 9));
        g.FillRectangle(Cut, 10, 15, 4, 7);
    });

    public static Bitmap Weight() => Draw(g =>
    {
        g.FillPolygon(Ink, new PointF(5, 21), new PointF(8, 8), new PointF(16, 8), new PointF(19, 21));
        g.DrawEllipse(new Pen(Ink, 2), 9, 2, 6, 6);
    });

    public static Bitmap Edit() => Draw(g =>
    {
        var pen = new Pen(Ink, 3);
        g.DrawLine(pen, 5, 19, 18, 6);
        g.FillPolygon(Metal, new PointF(3, 21), new PointF(4, 16), new PointF(8, 20));
    });

    public static Bitmap Rebuild() => Draw(g =>
    {
        g.DrawArc(new Pen(Ink, 2.5f), 4, 4, 16, 16, 30, 280);
        g.FillPolygon(Ink, new PointF(17, 2), new PointF(22, 7), new PointF(16, 9));
    });

    public static Bitmap History() => Draw(g =>
    {
        for (int i = 0; i < 3; i++)
        {
            g.DrawEllipse(new Pen(Metal, 2), 2, 2 + i * 7, 5, 5);
            g.FillRectangle(Ink, 10, 3.5f + i * 7, 12, 2.5f);
        }
    });
}

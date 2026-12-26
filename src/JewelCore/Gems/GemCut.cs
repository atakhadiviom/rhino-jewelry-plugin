using System;
using System.Collections.Generic;
using RhinoJewelry.Core.Geometry;

namespace RhinoJewelry.Core.Gems;

public enum GemCut { Round, Oval, Cushion, Princess, Emerald, Pear, Marquise, Heart, Baguette, Trillion }

/// <summary>
/// Proportions as fractions of the gem's width (the shorter side of the girdle outline).
/// These are this plugin's own starting values, close to common trade proportions; users can override them.
/// </summary>
public sealed record GemProportions(double Table, double CrownHeight, double Girdle, double PavilionDepth, bool StepCut)
{
    public double TotalDepth => CrownHeight + Girdle + PavilionDepth;
}

public sealed record GemCutInfo(GemCut Cut, string Name, double DefaultLengthToWidth, GemProportions Proportions);

public static class GemCuts
{
    private static readonly Dictionary<GemCut, GemCutInfo> Info = new()
    {
        [GemCut.Round] = new(GemCut.Round, "Round brilliant", 1.0, new(0.56, 0.15, 0.03, 0.43, false)),
        [GemCut.Oval] = new(GemCut.Oval, "Oval", 1.35, new(0.55, 0.14, 0.03, 0.45, false)),
        [GemCut.Cushion] = new(GemCut.Cushion, "Cushion", 1.0, new(0.58, 0.14, 0.03, 0.47, false)),
        [GemCut.Princess] = new(GemCut.Princess, "Princess", 1.0, new(0.70, 0.10, 0.03, 0.60, true)),
        [GemCut.Emerald] = new(GemCut.Emerald, "Emerald", 1.4, new(0.64, 0.12, 0.03, 0.50, true)),
        [GemCut.Pear] = new(GemCut.Pear, "Pear", 1.55, new(0.55, 0.14, 0.03, 0.45, false)),
        [GemCut.Marquise] = new(GemCut.Marquise, "Marquise", 2.0, new(0.55, 0.14, 0.03, 0.45, false)),
        [GemCut.Heart] = new(GemCut.Heart, "Heart", 1.0, new(0.56, 0.14, 0.03, 0.45, false)),
        [GemCut.Baguette] = new(GemCut.Baguette, "Baguette", 2.5, new(0.70, 0.10, 0.03, 0.45, true)),
        [GemCut.Trillion] = new(GemCut.Trillion, "Trillion", 1.0, new(0.60, 0.10, 0.03, 0.40, false)),
    };

    public static GemCutInfo Get(GemCut cut) => Info[cut];
    public static IEnumerable<GemCutInfo> All => Info.Values;

    /// <summary>
    /// Closed girdle outline, counter-clockwise seen from +Z, centred on the origin,
    /// with its length along X and width along Y.
    /// </summary>
    public static List<Vec3> Outline(GemCut cut, double length, double width, int count = 64)
    {
        if (length <= 0 || width <= 0) throw new ArgumentOutOfRangeException(nameof(length), "Gem size must be positive.");
        count = Math.Max(12, count);
        List<Vec3> pts = cut switch
        {
            GemCut.Round or GemCut.Oval => Param(count, t => (Math.Cos(t), Math.Sin(t))),
            GemCut.Cushion => Param(count, t => Superellipse(t, 3.2)),
            GemCut.Princess => RoundedRect(count, 1, 1, 0.03),
            GemCut.Emerald => Octagon(count, 1, 1, 0.16),
            GemCut.Baguette => RoundedRect(count, 1, 1, 0.0),
            GemCut.Pear => Param(count, t => (Math.Cos(t), Math.Sin(t) * Math.Pow((1 - Math.Cos(t)) / 2.0, 0.6))),
            GemCut.Marquise => Param(count, t => (Math.Cos(t), Math.Sin(t) * Math.Pow(Math.Abs(Math.Sin(t)), 0.35))),
            GemCut.Heart => Param(count, t =>
            {
                // Classic heart curve, turned so the point faces +X and the lobes face -X.
                double hx = 16 * Math.Pow(Math.Sin(t), 3);
                double hy = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t);
                return (-hy, hx);
            }),
            GemCut.Trillion => Trillion(count),
            _ => throw new ArgumentOutOfRangeException(nameof(cut)),
        };
        return FitToBox(MakeCcw(pts), length, width);
    }

    private static (double, double) Superellipse(double t, double n)
    {
        double c = Math.Cos(t), s = Math.Sin(t);
        return (Math.Sign(c) * Math.Pow(Math.Abs(c), 2.0 / n), Math.Sign(s) * Math.Pow(Math.Abs(s), 2.0 / n));
    }

    private static List<Vec3> Param(int count, Func<double, (double x, double y)> f)
    {
        var pts = new List<Vec3>(count);
        for (int i = 0; i < count; i++)
        {
            var (x, y) = f(2 * Math.PI * i / count);
            pts.Add(new Vec3(x, y, 0));
        }
        return pts;
    }

    /// <summary>Samples a closed polygon evenly by perimeter, starting on the +X axis.</summary>
    private static List<Vec3> SamplePolygon(IReadOnlyList<Vec3> corners, int count)
    {
        var lens = new double[corners.Count];
        double total = 0;
        for (int i = 0; i < corners.Count; i++)
        {
            lens[i] = Vec3.Distance(corners[i], corners[(i + 1) % corners.Count]);
            total += lens[i];
        }
        var pts = new List<Vec3>(count);
        for (int k = 0; k < count; k++)
        {
            double d = total * k / count;
            int i = 0;
            while (i < corners.Count - 1 && d > lens[i]) { d -= lens[i]; i++; }
            double t = lens[i] < 1e-12 ? 0 : d / lens[i];
            pts.Add(Vec3.Lerp(corners[i], corners[(i + 1) % corners.Count], t));
        }
        return pts;
    }

    private static List<Vec3> RoundedRect(int count, double a, double b, double r)
    {
        var c = new List<Vec3>();
        // start at +X mid edge, go CCW
        c.Add(new Vec3(a, 0, 0));
        AddCorner(c, a - r, b - r, r, 0, a, b);
        AddCorner(c, -(a - r), b - r, r, 1, a, b);
        AddCorner(c, -(a - r), -(b - r), r, 2, a, b);
        AddCorner(c, a - r, -(b - r), r, 3, a, b);
        return SamplePolygon(c, count);
    }

    private static void AddCorner(List<Vec3> c, double cx, double cy, double r, int quadrant, double a, double b)
    {
        if (r <= 1e-9)
        {
            c.Add(new Vec3(Math.Sign(cx) * a, Math.Sign(cy) * b, 0));
            return;
        }
        for (int k = 0; k <= 4; k++)
        {
            double ang = Math.PI / 2 * quadrant + Math.PI / 2 * k / 4.0;
            c.Add(new Vec3(cx + r * Math.Cos(ang), cy + r * Math.Sin(ang), 0));
        }
    }

    private static List<Vec3> Octagon(int count, double a, double b, double chamfer)
    {
        double k = chamfer * Math.Min(a, b) * 2;
        var c = new List<Vec3>
        {
            new(a, 0, 0), new(a, b - k, 0), new(a - k, b, 0), new(-(a - k), b, 0), new(-a, b - k, 0),
            new(-a, -(b - k), 0), new(-(a - k), -b, 0), new(a - k, -b, 0), new(a, -(b - k), 0),
        };
        return SamplePolygon(c, count);
    }

    private static List<Vec3> Trillion(int count)
    {
        // Triangle with gently curved sides, point toward +X.
        var corners = new Vec3[3];
        for (int i = 0; i < 3; i++)
        {
            double ang = 2 * Math.PI * i / 3;
            corners[i] = new Vec3(Math.Cos(ang), Math.Sin(ang), 0);
        }
        var pts = new List<Vec3>(count);
        int per = count / 3, extra = count - per * 3;
        for (int s = 0; s < 3; s++)
        {
            var p0 = corners[s]; var p1 = corners[(s + 1) % 3];
            var mid = (p0 + p1) * 0.5;
            var bulge = mid.Unit() * 0.12; // curved side
            int n = per + (s < extra ? 1 : 0);
            for (int k = 0; k < n; k++)
            {
                double t = (double)k / n;
                var lin = Vec3.Lerp(p0, p1, t);
                pts.Add(lin + bulge * (4 * t * (1 - t)));
            }
        }
        return pts;
    }

    private static double SignedArea(IReadOnlyList<Vec3> p)
    {
        double a = 0;
        for (int i = 0; i < p.Count; i++)
        {
            var q = p[i]; var r = p[(i + 1) % p.Count];
            a += q.X * r.Y - r.X * q.Y;
        }
        return a / 2;
    }

    private static List<Vec3> MakeCcw(List<Vec3> pts)
    {
        if (SignedArea(pts) < 0) pts.Reverse();
        return pts;
    }

    private static List<Vec3> FitToBox(List<Vec3> pts, double length, double width)
    {
        double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue;
        foreach (var p in pts) { x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X); y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y); }
        double cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, sx = length / (x1 - x0), sy = width / (y1 - y0);
        var result = new List<Vec3>(pts.Count);
        foreach (var p in pts) result.Add(new Vec3((p.X - cx) * sx, (p.Y - cy) * sy, 0));
        return result;
    }
}

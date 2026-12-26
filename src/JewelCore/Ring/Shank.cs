using System;
using System.Collections.Generic;
using RhinoJewelry.Core.Geometry;

namespace RhinoJewelry.Core.Ring;

public enum ProfileShape { Flat, ComfortFit, DShape, Round, KnifeEdge }

/// <summary>
/// Ring layout used by every ring builder: the finger rail is a circle in the world XZ plane,
/// centred on the origin, finger along the Y axis, with the top of the ring at +Z.
/// Angles are measured from the top, going towards +X.
/// </summary>
public static class RingFrame
{
    public static Vec3 RailPoint(double radius, double angle) => new(radius * Math.Sin(angle), 0, radius * Math.Cos(angle));
    public static Vec3 OutwardNormal(double angle) => new(Math.Sin(angle), 0, Math.Cos(angle));
    public static Vec3 Tangent(double angle) => new(Math.Cos(angle), 0, -Math.Sin(angle));
    public static readonly Vec3 FingerAxis = Vec3.YAxis;
}

public sealed class ShankSpec
{
    public double InsideDiameter { get; init; } = 17.3;
    public double WidthTop { get; init; } = 2.5;
    public double WidthBottom { get; init; } = 2.0;
    public double ThicknessTop { get; init; } = 1.8;
    public double ThicknessBottom { get; init; } = 1.5;
    public ProfileShape Shape { get; init; } = ProfileShape.ComfortFit;
    /// <summary>Opening at the top in degrees, for a head or centre stone to sit in. 0 makes a closed band.</summary>
    public double OpenTopDegrees { get; init; } = 0;
    public int SectionCount { get; init; } = 24;
    public int ProfilePoints { get; init; } = 24;
}

public static class ShankBuilder
{
    /// <summary>Unit profile in (u, v): u across the finger (-1..1), v from the inside face (0) to the outside (1).</summary>
    public static List<(double u, double v)> UnitProfile(ProfileShape shape, int count)
    {
        var pts = new List<(double, double)>(count);
        for (int i = 0; i < count; i++)
        {
            double phi = 2 * Math.PI * i / count;
            double c = Math.Cos(phi), s = Math.Sin(phi);
            bool outer = s >= 0;
            double x, y;
            switch (shape)
            {
                case ProfileShape.Flat: (x, y) = Super(c, s, 8, 8); break;
                case ProfileShape.ComfortFit: (x, y) = outer ? Super(c, s, 2.6, 2.6) : Super(c, s, 3.5, 3.5); break;
                case ProfileShape.DShape: (x, y) = outer ? Super(c, s, 2.2, 2.2) : Super(c, s, 10, 10); break;
                case ProfileShape.Round: (x, y) = (c, s); break;
                case ProfileShape.KnifeEdge:
                    if (outer) { x = c; y = Math.Pow(1 - Math.Abs(c), 0.9); }
                    else (x, y) = Super(c, s, 8, 8);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(shape));
            }
            pts.Add((x, (y + 1) / 2));
        }
        return pts;
    }

    private static (double, double) Super(double c, double s, double nx, double ny) =>
        (Math.Sign(c) * Math.Pow(Math.Abs(c), 2.0 / nx), Math.Sign(s) * Math.Pow(Math.Abs(s), 2.0 / ny));

    /// <summary>Blend from top (0) to bottom (1) of the ring.</summary>
    public static double Blend(double angle) => (1 - Math.Cos(angle)) / 2;

    public static double SweepStart(ShankSpec spec) => spec.OpenTopDegrees > 0 ? spec.OpenTopDegrees * Math.PI / 360.0 : 0;
    public static double SweepEnd(ShankSpec spec) => 2 * Math.PI - SweepStart(spec);
    public static bool IsClosed(ShankSpec spec) => spec.OpenTopDegrees <= 0;

    /// <summary>Cross-section loops placed around the finger rail, in order.</summary>
    public static List<List<Vec3>> Sections(ShankSpec spec)
    {
        if (spec.InsideDiameter <= 0) throw new ArgumentOutOfRangeException(nameof(spec), "Finger size must be positive.");
        double r = spec.InsideDiameter / 2;
        var unit = UnitProfile(spec.Shape, spec.ProfilePoints);
        var result = new List<List<Vec3>>();
        bool closed = IsClosed(spec);
        double a0 = SweepStart(spec), a1 = SweepEnd(spec);
        int n = Math.Max(6, spec.SectionCount);
        int count = closed ? n : n + 1;
        for (int k = 0; k < count; k++)
        {
            double a = a0 + (a1 - a0) * k / n;
            double f = Blend(a);
            double w = spec.WidthTop + (spec.WidthBottom - spec.WidthTop) * f;
            double t = spec.ThicknessTop + (spec.ThicknessBottom - spec.ThicknessTop) * f;
            var rail = RingFrame.RailPoint(r, a);
            var nrm = RingFrame.OutwardNormal(a);
            var loop = new List<Vec3>(unit.Count);
            foreach (var (u, v) in unit) loop.Add(rail + RingFrame.FingerAxis * (u * w / 2) + nrm * (v * t));
            result.Add(loop);
        }
        return result;
    }

    /// <summary>A closed mesh of the shank, used for weight estimates and previews.</summary>
    public static MeshData BuildMesh(ShankSpec spec)
    {
        var sections = Sections(spec);
        bool closed = IsClosed(spec);
        var m = new MeshData();
        int k = sections.Count, p = sections[0].Count;
        foreach (var s in sections) foreach (var v in s) m.AddVertex(v);
        int Id(int i, int j) => i * p + j;
        int rows = closed ? k : k - 1;
        for (int i = 0; i < rows; i++)
        {
            int i2 = (i + 1) % k;
            for (int j = 0; j < p; j++)
            {
                int j2 = (j + 1) % p;
                m.AddQuad(Id(i, j), Id(i2, j), Id(i2, j2), Id(i, j2));
            }
        }
        if (!closed)
        {
            Cap(m, sections[0], 0, p, reverse: false);
            Cap(m, sections[^1], (k - 1) * p, p, reverse: true);
        }
        if (m.Volume() < 0) foreach (var f in m.Faces) Array.Reverse(f);
        return m;
    }

    private static void Cap(MeshData m, List<Vec3> loop, int offset, int p, bool reverse)
    {
        var c = Vec3.Zero;
        foreach (var v in loop) c += v;
        int ci = m.AddVertex(c / loop.Count);
        for (int j = 0; j < p; j++)
        {
            int a = offset + j, b = offset + (j + 1) % p;
            if (reverse) m.AddTriangle(ci, b, a); else m.AddTriangle(ci, a, b);
        }
    }
}

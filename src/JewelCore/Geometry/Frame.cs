using System;

namespace RhinoJewelry.Core.Geometry;

/// <summary>An orthonormal coordinate frame (origin plus X, Y, Z axes).</summary>
public readonly struct Frame
{
    public readonly Vec3 Origin, XAxis, YAxis, ZAxis;

    public Frame(Vec3 origin, Vec3 xAxis, Vec3 yAxis)
    {
        Origin = origin;
        XAxis = xAxis.Unit();
        ZAxis = Vec3.Cross(XAxis, yAxis).Unit();
        YAxis = Vec3.Cross(ZAxis, XAxis).Unit();
    }

    public static Frame WorldXY => new(Vec3.Zero, Vec3.XAxis, Vec3.YAxis);

    /// <summary>A frame at <paramref name="origin"/> whose Z axis is <paramref name="normal"/>.</summary>
    public static Frame FromNormal(Vec3 origin, Vec3 normal, Vec3? xHint = null)
    {
        var z = normal.Unit();
        var x = xHint.HasValue ? xHint.Value - z * Vec3.Dot(xHint.Value, z) : Vec3.Zero;
        if (x.Length < 1e-9) x = z.Perpendicular();
        var y = Vec3.Cross(z, x.Unit());
        return new Frame(origin, x, y);
    }

    /// <summary>Local (x, y, z) to world.</summary>
    public Vec3 PointAt(double x, double y, double z) => Origin + XAxis * x + YAxis * y + ZAxis * z;
    public Vec3 PointAt(Vec3 local) => PointAt(local.X, local.Y, local.Z);

    public Vec3 ToLocal(Vec3 world)
    {
        var d = world - Origin;
        return new Vec3(Vec3.Dot(d, XAxis), Vec3.Dot(d, YAxis), Vec3.Dot(d, ZAxis));
    }

    /// <summary>Rotate about the frame's own Z axis.</summary>
    public Frame RotatedAboutZ(double radians)
    {
        double c = Math.Cos(radians), s = Math.Sin(radians);
        return new Frame(Origin, XAxis * c + YAxis * s, YAxis * c - XAxis * s);
    }

    public Frame Translated(Vec3 offset) => new(Origin + offset, XAxis, YAxis);
}

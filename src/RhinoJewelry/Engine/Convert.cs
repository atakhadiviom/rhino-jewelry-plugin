using Rhino.Geometry;
using RhinoJewelry.Core.Geometry;

namespace RhinoJewelry.Engine;

/// <summary>Conversions between the geometry core's types and RhinoCommon.</summary>
internal static class Convert
{
    public static Point3d ToPoint(this Vec3 v) => new(v.X, v.Y, v.Z);
    public static Vector3d ToVector(this Vec3 v) => new(v.X, v.Y, v.Z);
    public static Vec3 ToVec(this Point3d p) => new(p.X, p.Y, p.Z);
    public static Vec3 ToVec(this Vector3d p) => new(p.X, p.Y, p.Z);

    public static Plane ToPlane(this Frame f) => new(f.Origin.ToPoint(), f.XAxis.ToVector(), f.YAxis.ToVector());
    public static Frame ToFrame(this Plane p) => new(p.Origin.ToVec(), p.XAxis.ToVec(), p.YAxis.ToVec());

    public static Mesh ToRhinoMesh(this MeshData data)
    {
        var m = new Mesh();
        foreach (var v in data.Vertices) m.Vertices.Add(v.X, v.Y, v.Z);
        foreach (var f in data.Faces)
        {
            if (f.Length == 3) m.Faces.AddFace(f[0], f[1], f[2]);
            else if (f.Length == 4) m.Faces.AddFace(f[0], f[1], f[2], f[3]);
        }
        m.Normals.ComputeNormals();
        m.Compact();
        return m;
    }
}

using System;
using System.Collections.Generic;

namespace RhinoJewelry.Core.Geometry;

/// <summary>A plain polygon mesh (triangles and quads) that the Rhino layer converts to a Rhino Mesh.</summary>
public sealed class MeshData
{
    public List<Vec3> Vertices { get; } = new();
    /// <summary>Faces as 3 or 4 vertex indices, counter-clockwise seen from outside.</summary>
    public List<int[]> Faces { get; } = new();

    public int AddVertex(Vec3 v) { Vertices.Add(v); return Vertices.Count - 1; }
    public void AddTriangle(int a, int b, int c) => Faces.Add(new[] { a, b, c });
    public void AddQuad(int a, int b, int c, int d) => Faces.Add(new[] { a, b, c, d });

    /// <summary>Signed volume (mm³) by the divergence theorem. Positive for a closed, outward-facing mesh.</summary>
    public double Volume()
    {
        double v = 0;
        foreach (var f in Faces)
        {
            for (int i = 1; i + 1 < f.Length; i++)
            {
                var a = Vertices[f[0]]; var b = Vertices[f[i]]; var c = Vertices[f[i + 1]];
                v += Vec3.Dot(a, Vec3.Cross(b, c)) / 6.0;
            }
        }
        return v;
    }

    /// <summary>True when every edge is shared by exactly two faces in opposite directions.</summary>
    public bool IsClosed()
    {
        var edges = new Dictionary<(int, int), int>();
        foreach (var f in Faces)
        {
            for (int i = 0; i < f.Length; i++)
            {
                var e = (f[i], f[(i + 1) % f.Length]);
                edges[e] = edges.TryGetValue(e, out var n) ? n + 1 : 1;
            }
        }
        foreach (var kv in edges)
        {
            if (kv.Value != 1) return false;
            if (!edges.TryGetValue((kv.Key.Item2, kv.Key.Item1), out var back) || back != 1) return false;
        }
        return edges.Count > 0;
    }

    public MeshData Transformed(Frame frame)
    {
        var m = new MeshData();
        foreach (var v in Vertices) m.Vertices.Add(frame.PointAt(v));
        foreach (var f in Faces) m.Faces.Add((int[])f.Clone());
        return m;
    }

    public (Vec3 min, Vec3 max) Bounds()
    {
        if (Vertices.Count == 0) return (Vec3.Zero, Vec3.Zero);
        double x0 = double.MaxValue, y0 = double.MaxValue, z0 = double.MaxValue;
        double x1 = double.MinValue, y1 = double.MinValue, z1 = double.MinValue;
        foreach (var v in Vertices)
        {
            x0 = Math.Min(x0, v.X); y0 = Math.Min(y0, v.Y); z0 = Math.Min(z0, v.Z);
            x1 = Math.Max(x1, v.X); y1 = Math.Max(y1, v.Y); z1 = Math.Max(z1, v.Z);
        }
        return (new Vec3(x0, y0, z0), new Vec3(x1, y1, z1));
    }

    /// <summary>
    /// Builds a closed solid by stacking closed rings of equal point count (bottom to top).
    /// A ring with a single point is treated as an apex. Rings must run counter-clockwise seen from +Z.
    /// </summary>
    public static MeshData FromRings(IReadOnlyList<IReadOnlyList<Vec3>> rings)
    {
        var m = new MeshData();
        var idx = new List<int[]>();
        foreach (var ring in rings)
        {
            var ids = new int[ring.Count];
            for (int i = 0; i < ring.Count; i++) ids[i] = m.AddVertex(ring[i]);
            idx.Add(ids);
        }
        int n = 0;
        foreach (var r in rings) n = Math.Max(n, r.Count);

        // Bottom cap
        var first = idx[0];
        if (first.Length > 2) CapRing(m, first, flip: true);
        // Top cap
        var last = idx[^1];
        if (last.Length > 2) CapRing(m, last, flip: false);

        for (int k = 0; k + 1 < idx.Count; k++)
        {
            var lo = idx[k]; var hi = idx[k + 1];
            if (lo.Length == 1 && hi.Length == 1) continue;
            if (lo.Length == 1)
            {
                for (int i = 0; i < hi.Length; i++) m.AddTriangle(lo[0], hi[i], hi[(i + 1) % hi.Length]);
                // winding: apex below ring, CCW ring seen from +Z -> outward normals need (apex, i+1, i)
                FlipLast(m, hi.Length);
            }
            else if (hi.Length == 1)
            {
                for (int i = 0; i < lo.Length; i++) m.AddTriangle(lo[i], lo[(i + 1) % lo.Length], hi[0]);
            }
            else
            {
                if (lo.Length != hi.Length) throw new ArgumentException("Adjacent rings must have the same point count.");
                for (int i = 0; i < lo.Length; i++)
                {
                    int j = (i + 1) % lo.Length;
                    m.AddQuad(lo[i], lo[j], hi[j], hi[i]);
                }
            }
        }
        return m;
    }

    private static void FlipLast(MeshData m, int count)
    {
        for (int i = m.Faces.Count - count; i < m.Faces.Count; i++) Array.Reverse(m.Faces[i]);
    }

    private static void CapRing(MeshData m, int[] ring, bool flip)
    {
        // Fan from the ring centroid so concave outlines (pear, heart) still cap correctly enough for star-shaped outlines.
        var c = Vec3.Zero;
        foreach (var i in ring) c += m.Vertices[i];
        c /= ring.Length;
        int ci = m.AddVertex(c);
        for (int i = 0; i < ring.Length; i++)
        {
            int a = ring[i], b = ring[(i + 1) % ring.Length];
            if (flip) m.AddTriangle(ci, b, a); else m.AddTriangle(ci, a, b);
        }
    }
}

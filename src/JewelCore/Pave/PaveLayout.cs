using System;
using System.Collections.Generic;
using RhinoJewelry.Core.Geometry;

namespace RhinoJewelry.Core.Pave;

/// <summary>
/// A grid of samples over the target surface, supplied by the Rhino layer: points, normals and the distance from each
/// sample to the edge of the area to fill (negative outside a trim). Index [i, j] is the i-th sample along U and j-th along V.
/// </summary>
public sealed class SurfaceGrid
{
    public SurfaceGrid(int nu, int nv)
    {
        if (nu < 2 || nv < 2) throw new ArgumentException("A surface grid needs at least 2 x 2 samples.");
        Nu = nu; Nv = nv;
        Points = new Vec3[nu, nv];
        Normals = new Vec3[nu, nv];
        EdgeDistance = new double[nu, nv];
    }

    public int Nu { get; }
    public int Nv { get; }
    public Vec3[,] Points { get; }
    public Vec3[,] Normals { get; }
    public double[,] EdgeDistance { get; }
}

public sealed class PaveSpec
{
    public double GemDiameter { get; init; } = 1.3;
    /// <summary>Metal left between neighbouring stones, in mm.</summary>
    public double Gap { get; init; } = 0.15;
    /// <summary>Metal left between the outer stones and the edge of the area, in mm.</summary>
    public double EdgeGap { get; init; } = 0.3;
    /// <summary>Stones closer than this multiple of the spacing count as neighbours for beads.</summary>
    public double NeighbourFactor { get; init; } = 1.3;
    /// <summary>How many lattice shifts to try in each direction to fit the most stones.</summary>
    public int OffsetTries { get; init; } = 4;
}

public sealed record PaveStone(Vec3 Point, Vec3 Normal);
public sealed record PaveBead(Vec3 Point, Vec3 Normal);

public static class PaveLayout
{
    /// <summary>
    /// Lays stones on a hexagonal lattice in the surface's arc-length coordinates, then keeps every stone that clears
    /// the edge and its neighbours in true 3D distance. Arc-length coordinates are exact on flat and cylinder-like
    /// surfaces (most ring tops and bands) and close on gently doubly curved ones; stretched areas lose stones rather
    /// than overlapping.
    /// </summary>
    public static List<PaveStone> Place(SurfaceGrid grid, PaveSpec spec)
    {
        if (spec.GemDiameter <= 0) throw new ArgumentOutOfRangeException(nameof(spec), "Stone size must be positive.");
        double spacing = spec.GemDiameter + spec.Gap;
        var (su, sv) = ArcLengths(grid);
        List<PaveStone> best = new();
        int tries = Math.Max(1, spec.OffsetTries);
        for (int a = 0; a < tries; a++)
            for (int b = 0; b < tries; b++)
            {
                var stones = Lattice(grid, su, sv, spec, spacing, spacing * a / tries, spacing * 0.866 * b / tries);
                if (stones.Count > best.Count) best = stones;
            }
        return best;
    }

    private static List<PaveStone> Lattice(SurfaceGrid g, double[] su, double[] sv, PaveSpec spec, double spacing, double offU, double offV)
    {
        double minEdge = spec.GemDiameter / 2 + spec.EdgeGap;
        // Step slightly wider than the spacing so stones on curved surfaces, whose 3D chord is a little shorter than
        // the arc between them, still clear each other.
        double step = spacing * 1.005;
        double rowStep = step * Math.Sqrt(3) / 2;
        var hash = new SpatialHash(spacing);
        var stones = new List<PaveStone>();
        double lenU = su[^1], lenV = sv[^1];
        int row = 0;
        for (double t = offV; t <= lenV + 1e-9; t += rowStep, row++)
        {
            double shift = (row % 2 == 1) ? step / 2 : 0;
            for (double s = offU + shift - step; s <= lenU + 1e-9; s += step)
            {
                if (s < -1e-9) continue;
                var (p, n, e) = Sample(g, su, sv, s, t);
                if (e < minEdge) continue;
                if (hash.AnyWithin(p, spacing - 1e-6)) continue;
                hash.Add(p);
                stones.Add(new PaveStone(p, n));
            }
        }
        return stones;
    }

    /// <summary>Average cumulative length along U (per column index) and along V (per row index).</summary>
    private static (double[] su, double[] sv) ArcLengths(SurfaceGrid g)
    {
        var su = new double[g.Nu];
        var sv = new double[g.Nv];
        for (int i = 1; i < g.Nu; i++)
        {
            double sum = 0;
            for (int j = 0; j < g.Nv; j++) sum += Vec3.Distance(g.Points[i, j], g.Points[i - 1, j]);
            su[i] = su[i - 1] + sum / g.Nv;
        }
        for (int j = 1; j < g.Nv; j++)
        {
            double sum = 0;
            for (int i = 0; i < g.Nu; i++) sum += Vec3.Distance(g.Points[i, j], g.Points[i, j - 1]);
            sv[j] = sv[j - 1] + sum / g.Nu;
        }
        return (su, sv);
    }

    private static (int i, double f) Locate(double[] cum, double s)
    {
        if (s <= 0) return (0, 0);
        int last = cum.Length - 1;
        if (s >= cum[last]) return (last - 1, 1);
        int lo = 0, hi = last;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (cum[mid] <= s) lo = mid; else hi = mid;
        }
        double span = cum[lo + 1] - cum[lo];
        return (lo, span < 1e-12 ? 0 : (s - cum[lo]) / span);
    }

    private static (Vec3 p, Vec3 n, double e) Sample(SurfaceGrid g, double[] su, double[] sv, double s, double t)
    {
        var (i, fu) = Locate(su, s);
        var (j, fv) = Locate(sv, t);
        Vec3 Bi(Vec3[,] a) =>
            a[i, j] * ((1 - fu) * (1 - fv)) + a[i + 1, j] * (fu * (1 - fv)) + a[i, j + 1] * ((1 - fu) * fv) + a[i + 1, j + 1] * (fu * fv);
        double e = g.EdgeDistance[i, j] * (1 - fu) * (1 - fv) + g.EdgeDistance[i + 1, j] * fu * (1 - fv)
                 + g.EdgeDistance[i, j + 1] * (1 - fu) * fv + g.EdgeDistance[i + 1, j + 1] * fu * fv;
        // Any sample outside the trim in this cell rules the cell out.
        if (Math.Min(Math.Min(g.EdgeDistance[i, j], g.EdgeDistance[i + 1, j]), Math.Min(g.EdgeDistance[i, j + 1], g.EdgeDistance[i + 1, j + 1])) < 0)
            e = Math.Min(e, -1);
        return (Bi(g.Points), Bi(g.Normals).Unit(), e);
    }

    /// <summary>Beads (shared prongs) at the centre of every triangle of three neighbouring stones.</summary>
    public static List<PaveBead> Beads(IReadOnlyList<PaveStone> stones, PaveSpec spec)
    {
        double reach = (spec.GemDiameter + spec.Gap) * spec.NeighbourFactor;
        var neighbours = new List<int>[stones.Count];
        for (int i = 0; i < stones.Count; i++) neighbours[i] = new List<int>();
        for (int i = 0; i < stones.Count; i++)
            for (int j = i + 1; j < stones.Count; j++)
                if (Vec3.Distance(stones[i].Point, stones[j].Point) <= reach) { neighbours[i].Add(j); neighbours[j].Add(i); }

        var beads = new List<PaveBead>();
        for (int i = 0; i < stones.Count; i++)
            foreach (int j in neighbours[i])
            {
                if (j <= i) continue;
                foreach (int k in neighbours[j])
                {
                    if (k <= j || !neighbours[i].Contains(k)) continue;
                    var p = (stones[i].Point + stones[j].Point + stones[k].Point) / 3;
                    var n = (stones[i].Normal + stones[j].Normal + stones[k].Normal).Unit();
                    beads.Add(new PaveBead(p, n));
                }
            }
        return beads;
    }

    /// <summary>Smallest centre-to-centre distance in a layout (for checks).</summary>
    public static double MinSpacing(IReadOnlyList<PaveStone> stones)
    {
        double best = double.MaxValue;
        for (int i = 0; i < stones.Count; i++)
            for (int j = i + 1; j < stones.Count; j++)
                best = Math.Min(best, Vec3.Distance(stones[i].Point, stones[j].Point));
        return best;
    }

    private sealed class SpatialHash
    {
        private readonly double _cell;
        private readonly Dictionary<(long, long, long), List<Vec3>> _cells = new();
        public SpatialHash(double cell) { _cell = cell; }
        private (long, long, long) Key(Vec3 p) => ((long)Math.Floor(p.X / _cell), (long)Math.Floor(p.Y / _cell), (long)Math.Floor(p.Z / _cell));
        public void Add(Vec3 p)
        {
            var k = Key(p);
            if (!_cells.TryGetValue(k, out var list)) _cells[k] = list = new List<Vec3>();
            list.Add(p);
        }
        public bool AnyWithin(Vec3 p, double dist)
        {
            var (x, y, z) = Key(p);
            for (long i = x - 1; i <= x + 1; i++)
                for (long j = y - 1; j <= y + 1; j++)
                    for (long k = z - 1; k <= z + 1; k++)
                        if (_cells.TryGetValue((i, j, k), out var list))
                            foreach (var q in list) if (Vec3.Distance(p, q) < dist) return true;
            return false;
        }
    }
}

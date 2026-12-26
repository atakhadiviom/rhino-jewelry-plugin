using System;
using RhinoJewelry.Core.Geometry;
using RhinoJewelry.Core.Pave;
using Xunit;

namespace RhinoJewelry.Tests;

public class PaveTests
{
    private static SurfaceGrid FlatRectangle(double w, double h, int n)
    {
        var g = new SurfaceGrid(n, n);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                double x = w * i / (n - 1), y = h * j / (n - 1);
                g.Points[i, j] = new Vec3(x, y, 0);
                g.Normals[i, j] = Vec3.ZAxis;
                g.EdgeDistance[i, j] = Math.Min(Math.Min(x, w - x), Math.Min(y, h - y));
            }
        return g;
    }

    /// <summary>The outside of a cylinder (like the top of a ring band), U around, V along the axis.</summary>
    private static SurfaceGrid Cylinder(double radius, double sweepRadians, double length, int n)
    {
        var g = new SurfaceGrid(n, n);
        double arc = radius * sweepRadians;
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                double a = sweepRadians * i / (n - 1) - sweepRadians / 2;
                double y = length * j / (n - 1);
                var nrm = new Vec3(Math.Sin(a), 0, Math.Cos(a));
                g.Points[i, j] = nrm * radius + new Vec3(0, y, 0);
                g.Normals[i, j] = nrm;
                double s = radius * (a + sweepRadians / 2);
                g.EdgeDistance[i, j] = Math.Min(Math.Min(s, arc - s), Math.Min(y, length - y));
            }
        return g;
    }

    [Fact]
    public void StonesNeverOverlapAndKeepOffTheEdge()
    {
        var spec = new PaveSpec { GemDiameter = 1.3, Gap = 0.15, EdgeGap = 0.3 };
        var stones = PaveLayout.Place(FlatRectangle(10, 6, 80), spec);
        Assert.NotEmpty(stones);
        Assert.True(PaveLayout.MinSpacing(stones) >= 1.45 - 1e-6);
        foreach (var st in stones)
        {
            Assert.InRange(st.Point.X, 0.95 - 1e-6, 10 - 0.95 + 1e-6);
            Assert.InRange(st.Point.Y, 0.95 - 1e-6, 6 - 0.95 + 1e-6);
        }
    }

    [Fact]
    public void PackingBeatsASquareGrid()
    {
        var spec = new PaveSpec { GemDiameter = 1.0, Gap = 0.1, EdgeGap = 0.1 };
        var stones = PaveLayout.Place(FlatRectangle(12, 12, 100), spec);
        // Stone centres must sit in a 10.8 mm square (0.6 mm in from each edge); a square grid at 1.1 mm fits 10 x 10.
        Assert.True(stones.Count >= 115, $"only {stones.Count} stones");
    }

    [Fact]
    public void WorksAroundACurvedBand()
    {
        var spec = new PaveSpec { GemDiameter = 1.2, Gap = 0.12, EdgeGap = 0.2 };
        var stones = PaveLayout.Place(Cylinder(10, 1.2, 4, 90), spec);
        Assert.True(stones.Count > 20, $"only {stones.Count} stones");
        Assert.True(PaveLayout.MinSpacing(stones) >= 1.32 - 1e-6);
        foreach (var s in stones) Assert.InRange(Math.Sqrt(s.Point.X * s.Point.X + s.Point.Z * s.Point.Z), 9.99, 10.01);
    }

    [Fact]
    public void BeadsSitBetweenThreeStones()
    {
        var spec = new PaveSpec { GemDiameter = 1.0, Gap = 0.1, EdgeGap = 0.1 };
        var stones = PaveLayout.Place(FlatRectangle(6, 6, 60), spec);
        var beads = PaveLayout.Beads(stones, spec);
        Assert.NotEmpty(beads);
        foreach (var b in beads)
            foreach (var s in stones)
                Assert.True(Vec3.Distance(b.Point, s.Point) > 0.5, "bead sits inside a stone");
    }
}

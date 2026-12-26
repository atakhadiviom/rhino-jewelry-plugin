using System;
using RhinoJewelry.Core.Cutters;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.Geometry;
using RhinoJewelry.Core.Heads;
using RhinoJewelry.Core.Ring;
using Xunit;

namespace RhinoJewelry.Tests;

public class RingHeadCutterTests
{
    [Theory]
    [InlineData(ProfileShape.Flat, 0)]
    [InlineData(ProfileShape.ComfortFit, 0)]
    [InlineData(ProfileShape.DShape, 40)]
    [InlineData(ProfileShape.Round, 0)]
    [InlineData(ProfileShape.KnifeEdge, 60)]
    public void ShankIsAClosedSolid(ProfileShape shape, double openTop)
    {
        var m = ShankBuilder.BuildMesh(new ShankSpec { Shape = shape, OpenTopDegrees = openTop });
        Assert.True(m.IsClosed());
        Assert.True(m.Volume() > 0);
    }

    [Fact]
    public void FlatBandVolumeMatchesHandCalculation()
    {
        // A flat 2 x 1.6 mm band on a 17.32 mm finger: volume about 2*pi*R*w*t, R at the section's middle.
        var spec = new ShankSpec { InsideDiameter = 17.32, WidthTop = 2, WidthBottom = 2, ThicknessTop = 1.6, ThicknessBottom = 1.6, Shape = ProfileShape.Flat, SectionCount = 72, ProfilePoints = 64 };
        double expected = 2 * Math.PI * (17.32 / 2 + 0.8) * 2 * 1.6;
        double v = ShankBuilder.BuildMesh(spec).Volume();
        Assert.InRange(v, expected * 0.9, expected * 1.01);
    }

    [Fact]
    public void ShankSitsOnTheFingerSize()
    {
        var spec = new ShankSpec { InsideDiameter = 18, Shape = ProfileShape.Flat };
        var (min, max) = ShankBuilder.BuildMesh(spec).Bounds();
        Assert.Equal(18 + 2 * spec.ThicknessBottom, max.Z - min.Z, 0); // within 0.5 mm
        Assert.InRange(max.Z, 9 + spec.ThicknessTop - 0.05, 9 + spec.ThicknessTop + 0.05);
    }

    [Fact]
    public void GirdleRadiusOfRoundIsHalfTheSize()
    {
        var o = GemCuts.Outline(GemCut.Round, 6, 6, 128);
        Assert.Equal(3.0, ProngHeadBuilder.GirdleRadius(o, 0.3), 2);
    }

    [Fact]
    public void ProngsHugTheGirdle()
    {
        var gem = GemSpec.Create(GemCut.Round, 6.5);
        var spec = new HeadSpec { ProngCount = 6, ProngDiameter = 1.0, Overlap = 0.3 };
        var head = ProngHeadBuilder.Build(gem, spec);
        Assert.Equal(6, head.Prongs.Count);
        foreach (var p in head.Prongs)
        {
            double r = Math.Sqrt(p.End.X * p.End.X + p.End.Y * p.End.Y);
            Assert.InRange(r, 3.25 + 0.5 * (1 - 0.6) - 0.02, 3.25 + 0.5 * (1 - 0.6) + 0.02);
            Assert.True(p.End.Z > gem.GirdleHalf && p.End.Z < gem.TableZ);
            Assert.True(p.Start.Z < gem.CuletZ);
        }
        Assert.Single(head.Rails);
    }

    [Fact]
    public void CutterIsBiggerThanTheStone()
    {
        var gem = GemSpec.Create(GemCut.Emerald, 8);
        var cutter = GemCutterBuilder.BuildMesh(gem, new CutterSpec());
        Assert.True(cutter.IsClosed());
        Assert.True(cutter.Volume() > GemBuilder.BuildMesh(gem).Volume());
        var (min, max) = cutter.Bounds();
        Assert.True(max.Z > gem.TableZ && min.Z < gem.CuletZ);
    }

    [Fact]
    public void FrameRoundTripsPoints()
    {
        var f = Frame.FromNormal(new Vec3(1, 2, 3), new Vec3(0, 1, 1));
        var p = new Vec3(4, -2, 7);
        var back = f.PointAt(f.ToLocal(p));
        Assert.True(Vec3.Distance(p, back) < 1e-9);
    }
}

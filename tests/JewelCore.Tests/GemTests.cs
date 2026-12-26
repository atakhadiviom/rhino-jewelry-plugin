using System;
using System.Linq;
using RhinoJewelry.Core.Gems;
using Xunit;

namespace RhinoJewelry.Tests;

public class GemTests
{
    public static TheoryData<GemCut> AllCuts()
    {
        var d = new TheoryData<GemCut>();
        foreach (GemCut c in Enum.GetValues(typeof(GemCut))) d.Add(c);
        return d;
    }

    [Theory, MemberData(nameof(AllCuts))]
    public void EveryCutMakesAClosedSolid(GemCut cut)
    {
        var gem = GemSpec.Create(cut, 8);
        var mesh = GemBuilder.BuildMesh(gem);
        Assert.True(mesh.IsClosed(), $"{cut} mesh is not closed");
        Assert.True(mesh.Volume() > 0, $"{cut} mesh faces point inwards");
    }

    [Theory, MemberData(nameof(AllCuts))]
    public void OutlineFitsTheRequestedSize(GemCut cut)
    {
        var o = GemCuts.Outline(cut, 9, 6);
        Assert.Equal(9, o.Max(p => p.X) - o.Min(p => p.X), 6);
        Assert.Equal(6, o.Max(p => p.Y) - o.Min(p => p.Y), 6);
    }

    [Fact]
    public void OneCaratRoundIsAboutSixAndAHalfMillimetres()
    {
        // Trade rule of thumb: a well-cut 1.00 ct round diamond is about 6.4 to 6.5 mm.
        var diamond = GemMaterials.Get("diamond");
        double ct = GemBuilder.Carats(GemSpec.Create(GemCut.Round, 6.5), diamond);
        Assert.InRange(ct, 0.9, 1.15);
        double mm = GemBuilder.LengthForCarats(GemCut.Round, 1.0, diamond);
        Assert.InRange(mm, 6.2, 6.7);
    }

    [Fact]
    public void LengthForCaratsRoundTrips()
    {
        var m = GemMaterials.Get("corundum");
        double len = GemBuilder.LengthForCarats(GemCut.Oval, 2.0, m);
        Assert.Equal(2.0, GemBuilder.Carats(GemSpec.Create(GemCut.Oval, len), m), 3);
    }

    [Fact]
    public void RoundIgnoresWidth()
    {
        var g = GemSpec.Create(GemCut.Round, 5, 3);
        Assert.Equal(5, g.Width);
    }
}

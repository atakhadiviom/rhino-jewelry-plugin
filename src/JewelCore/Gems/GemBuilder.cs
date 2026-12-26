using System;
using System.Collections.Generic;
using RhinoJewelry.Core.Geometry;

namespace RhinoJewelry.Core.Gems;

/// <summary>Resolved size and shape of one stone, in its own frame (girdle centre at the origin, table up +Z).</summary>
public sealed class GemSpec
{
    public GemCut Cut { get; init; } = GemCut.Round;
    public double Length { get; init; } = 1;
    public double Width { get; init; } = 1;
    public GemProportions Proportions { get; init; } = GemCuts.Get(GemCut.Round).Proportions;

    public double GirdleHalf => Proportions.Girdle * Width / 2;
    public double CrownHeight => Proportions.CrownHeight * Width;
    public double PavilionDepth => Proportions.PavilionDepth * Width;
    /// <summary>Height of the table above the girdle centre.</summary>
    public double TableZ => GirdleHalf + CrownHeight;
    /// <summary>Depth of the culet below the girdle centre (a negative number).</summary>
    public double CuletZ => -(GirdleHalf + PavilionDepth);

    public static GemSpec Create(GemCut cut, double length, double width = 0, GemProportions? proportions = null)
    {
        var info = GemCuts.Get(cut);
        if (width <= 0) width = length / info.DefaultLengthToWidth;
        if (cut == GemCut.Round) width = length;
        // Proportions are measured on the shorter side.
        return new GemSpec { Cut = cut, Length = length, Width = width, Proportions = proportions ?? info.Proportions };
    }

    public List<Vec3> Outline(int count = 64) => GemCuts.Outline(Cut, Length, Width, count);
}

public static class GemBuilder
{
    /// <summary>A closed faceted solid for the stone, in the stone's own frame.</summary>
    public static MeshData BuildMesh(GemSpec gem, int count = 64)
    {
        var girdle = gem.Outline(count);
        var p = gem.Proportions;
        var rings = new List<IReadOnlyList<Vec3>>();

        // Pavilion: from culet up to the girdle.
        rings.Add(new[] { new Vec3(0, 0, gem.CuletZ) });
        if (p.StepCut)
        {
            // Step cuts get two pavilion steps so they read as stepped, not conical.
            rings.Add(Scaled(girdle, 0.35, gem.CuletZ + gem.PavilionDepth * 0.25));
            rings.Add(Scaled(girdle, 0.72, gem.CuletZ + gem.PavilionDepth * 0.62));
        }
        else
        {
            rings.Add(Scaled(girdle, 0.55, gem.CuletZ + gem.PavilionDepth * 0.5));
        }
        rings.Add(Scaled(girdle, 1.0, -gem.GirdleHalf));
        rings.Add(Scaled(girdle, 1.0, gem.GirdleHalf));
        // Crown: girdle to table.
        rings.Add(Scaled(girdle, (1 + p.Table) / 2 + 0.06, gem.GirdleHalf + gem.CrownHeight * 0.45));
        rings.Add(Scaled(girdle, p.Table, gem.TableZ));
        return MeshData.FromRings(rings);
    }

    /// <summary>Weight in carats for the stone in the given material.</summary>
    public static double Carats(GemSpec gem, GemMaterial material) =>
        GemMaterials.Carats(BuildMesh(gem).Volume(), material);

    /// <summary>Length (mm) that gives the target carat weight, keeping the cut's length-to-width ratio.</summary>
    public static double LengthForCarats(GemCut cut, double carats, GemMaterial material, double lengthToWidth = 0)
    {
        if (carats <= 0) throw new ArgumentOutOfRangeException(nameof(carats));
        var info = GemCuts.Get(cut);
        double ratio = lengthToWidth > 0 ? lengthToWidth : info.DefaultLengthToWidth;
        var unit = GemSpec.Create(cut, 1.0, cut == GemCut.Round ? 1.0 : 1.0 / ratio);
        double unitCt = Carats(unit, material);
        return Math.Cbrt(carats / unitCt);
    }

    internal static List<Vec3> Scaled(IReadOnlyList<Vec3> outline, double s, double z)
    {
        var r = new List<Vec3>(outline.Count);
        foreach (var v in outline) r.Add(new Vec3(v.X * s, v.Y * s, z));
        return r;
    }
}

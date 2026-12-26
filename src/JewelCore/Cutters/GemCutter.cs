using System;
using System.Collections.Generic;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.Geometry;

namespace RhinoJewelry.Core.Cutters;

public sealed class CutterSpec
{
    /// <summary>Gap around the girdle, in mm.</summary>
    public double Clearance { get; init; } = 0.05;
    /// <summary>How far the cutter reaches above the table, in mm.</summary>
    public double TopHeight { get; init; } = 1.5;
    /// <summary>Through-hole width as a fraction of the stone width.</summary>
    public double HoleRatio { get; init; } = 0.55;
    /// <summary>How far the hole reaches below the culet, in mm.</summary>
    public double HoleDepth { get; init; } = 2.0;
}

public static class GemCutterBuilder
{
    /// <summary>A closed seat cutter in the stone's own frame: straight walls above the girdle, pavilion seat, through-hole.</summary>
    public static MeshData BuildMesh(GemSpec gem, CutterSpec spec, int count = 48)
    {
        if (spec.HoleRatio <= 0 || spec.HoleRatio >= 1) throw new ArgumentOutOfRangeException(nameof(spec), "Hole ratio must be between 0 and 1.");
        var girdle = gem.Outline(count);
        double grow = 1 + 2 * spec.Clearance / Math.Min(gem.Length, gem.Width);
        double h = spec.HoleRatio;
        double holeTopZ = gem.CuletZ + gem.PavilionDepth * (h / grow);
        var rings = new List<IReadOnlyList<Vec3>>
        {
            GemBuilder.Scaled(girdle, h, gem.CuletZ - spec.HoleDepth),
            GemBuilder.Scaled(girdle, h, holeTopZ),
            GemBuilder.Scaled(girdle, grow, -gem.GirdleHalf),
            GemBuilder.Scaled(girdle, grow, gem.GirdleHalf),
            GemBuilder.Scaled(girdle, grow, gem.TableZ + spec.TopHeight),
        };
        return MeshData.FromRings(rings);
    }
}

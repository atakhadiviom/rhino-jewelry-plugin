using System;
using System.Collections.Generic;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.Geometry;

namespace RhinoJewelry.Core.Heads;

public sealed class HeadSpec
{
    public int ProngCount { get; init; } = 4;
    public double ProngDiameter { get; init; } = 0.9;
    /// <summary>Rotation of the first prong about the stone's axis, in degrees.</summary>
    public double RotationDegrees { get; init; } = 45;
    /// <summary>How far each prong cuts into the stone, as a fraction of its own radius (0 to 1).</summary>
    public double Overlap { get; init; } = 0.35;
    /// <summary>Prong tip height above the girdle as a fraction of the crown height.</summary>
    public double TipHeight { get; init; } = 0.6;
    /// <summary>How far the prongs reach below the culet, in mm.</summary>
    public double BaseDepth { get; init; } = 1.2;
    /// <summary>Prong spread at the base relative to the girdle (1 = straight down, less = tapered basket).</summary>
    public double BaseSpread { get; init; } = 0.6;
    public int GalleryRails { get; init; } = 1;
    public double RailDiameter { get; init; } = 0.7;
}

public sealed record Prong(Vec3 Start, Vec3 End, double Radius);
public sealed record Rail(List<Vec3> Loop, double Radius);
public sealed record HeadResult(List<Prong> Prongs, List<Rail> Rails);

public static class ProngHeadBuilder
{
    /// <summary>Distance from the gem's centre to its girdle outline in the direction of <paramref name="angle"/>.</summary>
    public static double GirdleRadius(IReadOnlyList<Vec3> outline, double angle)
    {
        var d = new Vec3(Math.Cos(angle), Math.Sin(angle), 0);
        double best = 0;
        for (int i = 0; i < outline.Count; i++)
        {
            var a = outline[i]; var b = outline[(i + 1) % outline.Count];
            // Ray from origin along d against segment a-b.
            var e = b - a;
            double den = d.X * e.Y - d.Y * e.X;
            if (Math.Abs(den) < 1e-12) continue;
            double t = (a.X * e.Y - a.Y * e.X) / den;   // distance along ray
            double s = (a.X * d.Y - a.Y * d.X) / den;   // position along segment
            if (t > 0 && s >= -1e-9 && s <= 1 + 1e-9) best = Math.Max(best, t);
        }
        return best;
    }

    /// <summary>Prongs and gallery rails in the stone's own frame.</summary>
    public static HeadResult Build(GemSpec gem, HeadSpec spec)
    {
        if (spec.ProngCount < 2) throw new ArgumentOutOfRangeException(nameof(spec), "A head needs at least 2 prongs.");
        var outline = gem.Outline(96);
        double pr = spec.ProngDiameter / 2;
        double topZ = gem.GirdleHalf + gem.CrownHeight * spec.TipHeight;
        double baseZ = gem.CuletZ - spec.BaseDepth;
        var prongs = new List<Prong>();
        for (int k = 0; k < spec.ProngCount; k++)
        {
            double ang = spec.RotationDegrees * Math.PI / 180 + 2 * Math.PI * k / spec.ProngCount;
            var dir = new Vec3(Math.Cos(ang), Math.Sin(ang), 0);
            double gr = GirdleRadius(outline, ang);
            double centre = gr + pr * (1 - 2 * spec.Overlap);
            var top = dir * centre + Vec3.ZAxis * topZ;
            var bottom = dir * (centre * spec.BaseSpread) + Vec3.ZAxis * baseZ;
            prongs.Add(new Prong(bottom, top, pr));
        }

        var rails = new List<Rail>();
        for (int r = 0; r < spec.GalleryRails; r++)
        {
            // The first rail sits just under the girdle; extra rails spread down towards the prong base.
            double zTop = -gem.GirdleHalf - spec.RailDiameter / 2;
            double zBottom = baseZ + spec.RailDiameter;
            double z = spec.GalleryRails == 1 ? zTop : zTop + (zBottom - zTop) * r / (spec.GalleryRails - 1);
            var loop = new List<Vec3>(outline.Count);
            foreach (var v in outline)
            {
                double ang = Math.Atan2(v.Y, v.X);
                double gr = GirdleRadius(outline, ang);
                // Follow the prong centre line at this height so rails touch every prong.
                double tz = (z - baseZ) / (topZ - baseZ);
                double centre = gr + pr * (1 - 2 * spec.Overlap);
                double rad = centre * (spec.BaseSpread + (1 - spec.BaseSpread) * tz);
                var d = new Vec3(Math.Cos(ang), Math.Sin(ang), 0);
                loop.Add(d * rad + Vec3.ZAxis * z);
            }
            rails.Add(new Rail(loop, spec.RailDiameter / 2));
        }
        return new HeadResult(prongs, rails);
    }
}

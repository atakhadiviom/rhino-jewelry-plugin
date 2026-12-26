using System.Linq;
using Rhino.Geometry;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.Materials;

namespace RhinoJewelry.Engine;

/// <summary>One-line description of a result for builder panels and the command line.</summary>
internal static class Summary
{
    public static string Of(FeatureResult r)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (r.InsideDiameter is double d && r.Stones.Count == 0)
            parts.Add($"Inside diameter {d:0.00} mm, circumference {d * System.Math.PI:0.00} mm");
        if (r.Stones.Count == 1)
        {
            var g = r.Stones[0].Gem;
            var ct = GemBuilder.Carats(g, GemMaterials.Get("diamond"));
            parts.Add($"{GemCuts.Get(g.Cut).Name} {g.Length:0.00} x {g.Width:0.00} mm, about {ct:0.00} ct as diamond");
        }
        else if (r.Stones.Count > 1)
        {
            var g = r.Stones[0].Gem;
            parts.Add($"{r.Stones.Count} stones of {g.Length:0.00} mm");
        }
        var metal = r.Parts.Where(p => p.Layer == Layers.Metal).Select(p => p.Geometry).ToList();
        if (metal.Count > 0 && r.Stones.Count == 0)
        {
            double vol = 0;
            foreach (var m in metal)
            {
                var mp = m switch
                {
                    Brep b when b.IsSolid => VolumeMassProperties.Compute(b),
                    Mesh mesh when mesh.IsClosed => VolumeMassProperties.Compute(mesh),
                    _ => null,
                };
                if (mp != null) vol += System.Math.Abs(mp.Volume);
            }
            if (vol > 0) parts.Add($"{Metals.Grams(vol, Metals.Get("au18y")):0.00} g in 18K yellow gold");
        }
        if (parts.Count == 0) parts.Add($"{r.Parts.Count} parts");
        return string.Join(". ", parts) + ".";
    }
}

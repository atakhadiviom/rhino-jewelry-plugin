using System.Collections.Generic;

namespace RhinoJewelry.Core.Gems;

public sealed record GemMaterial(string Id, string Name, double DensityGPerCm3);

public static class GemMaterials
{
    public const double GramsPerCarat = 0.2;

    public static readonly IReadOnlyList<GemMaterial> All = new[]
    {
        new GemMaterial("diamond", "Diamond", 3.52),
        new GemMaterial("moissanite", "Moissanite", 3.21),
        new GemMaterial("corundum", "Ruby / sapphire", 4.00),
        new GemMaterial("beryl", "Emerald / aquamarine", 2.72),
        new GemMaterial("cz", "Cubic zirconia", 5.80),
        new GemMaterial("spinel", "Spinel", 3.60),
    };

    public static GemMaterial Get(string id)
    {
        foreach (var m in All) if (m.Id == id) return m;
        throw new KeyNotFoundException($"Unknown gem material '{id}'.");
    }

    public static double Carats(double volumeMm3, GemMaterial m) => volumeMm3 / 1000.0 * m.DensityGPerCm3 / GramsPerCarat;
}

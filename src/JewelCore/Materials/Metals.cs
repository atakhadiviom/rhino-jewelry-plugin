using System;
using System.Collections.Generic;
using System.Linq;

namespace RhinoJewelry.Core.Materials;

public sealed record Metal(string Id, string Name, double DensityGPerCm3);

/// <summary>Metal densities (g/cm³). Typical published values; alloys vary by refiner, so allow a few percent.</summary>
public static class Metals
{
    public static readonly IReadOnlyList<Metal> All = new[]
    {
        new Metal("pt950", "Platinum 950", 20.7),
        new Metal("pd950", "Palladium 950", 12.0),
        new Metal("au24", "Gold 24K", 19.32),
        new Metal("au22y", "Gold 22K yellow", 17.8),
        new Metal("au18y", "Gold 18K yellow", 15.5),
        new Metal("au18w", "Gold 18K white", 15.8),
        new Metal("au18r", "Gold 18K rose", 15.1),
        new Metal("au14y", "Gold 14K yellow", 13.1),
        new Metal("au14w", "Gold 14K white", 12.6),
        new Metal("au10y", "Gold 10K yellow", 11.6),
        new Metal("ag925", "Sterling silver 925", 10.36),
        new Metal("ti", "Titanium", 4.5),
        new Metal("wax", "Casting wax", 0.95),
        new Metal("resin", "Castable resin", 1.2),
    };

    public const double GramsPerPennyweight = 1.55517384;

    public static Metal Get(string id) =>
        All.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Unknown metal '{id}'.");

    /// <summary>Weight in grams of a solid of <paramref name="volumeMm3"/> cubic millimetres.</summary>
    public static double Grams(double volumeMm3, Metal metal) => volumeMm3 / 1000.0 * metal.DensityGPerCm3;

    public static double Pennyweights(double grams) => grams / GramsPerPennyweight;
}

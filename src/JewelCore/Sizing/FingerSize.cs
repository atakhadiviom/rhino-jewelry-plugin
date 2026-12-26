using System;
using System.Globalization;

namespace RhinoJewelry.Core.Sizing;

public enum SizeSystem
{
    /// <summary>US and Canada numeric sizes (quarter sizes allowed).</summary>
    US,
    /// <summary>UK, Ireland and Australia letter sizes, A to Z, with "1/2" half sizes (for example "N 1/2").</summary>
    UK,
    /// <summary>EU / ISO 8653: the size number is the inside circumference in millimetres.</summary>
    EU,
    /// <summary>Inside diameter typed directly in millimetres.</summary>
    DiameterMm,
}

/// <summary>
/// Converts finger sizes to an inside diameter in millimetres.
/// The US formula and the UK step are the widely used approximations; check them against
/// your own ring mandrel or sizing chart before production.
/// </summary>
public static class FingerSize
{
    // US: inside diameter = 11.63 mm + 0.8128 mm per full size (0.032 in per size).
    private const double UsBaseMm = 11.63;
    private const double UsStepMm = 0.8128;

    // UK: size A is about 37.8 mm inside circumference, and each full letter adds about 1.25 mm.
    private const double UkBaseCircumferenceMm = 37.8;
    private const double UkStepCircumferenceMm = 1.25;

    public static double ToDiameterMm(SizeSystem system, string size)
    {
        if (string.IsNullOrWhiteSpace(size)) throw new ArgumentException("Size is empty.", nameof(size));
        size = size.Trim();
        switch (system)
        {
            case SizeSystem.US:
                return UsBaseMm + UsStepMm * ParseNumber(size);
            case SizeSystem.EU:
                return ParseNumber(size) / Math.PI;
            case SizeSystem.DiameterMm:
                return ParseNumber(size);
            case SizeSystem.UK:
                return UkLetterToCircumference(size) / Math.PI;
            default:
                throw new ArgumentOutOfRangeException(nameof(system));
        }
    }

    public static double ToCircumferenceMm(SizeSystem system, string size) => ToDiameterMm(system, size) * Math.PI;

    /// <summary>Nearest US size (to a quarter) for an inside diameter.</summary>
    public static double DiameterToUs(double diameterMm) =>
        Math.Round((diameterMm - UsBaseMm) / UsStepMm * 4.0, MidpointRounding.AwayFromZero) / 4.0;

    private static double UkLetterToCircumference(string size)
    {
        var s = size.ToUpperInvariant().Replace(" ", "");
        double half = 0;
        if (s.EndsWith("1/2")) { half = 0.5; s = s[..^3]; }
        else if (s.EndsWith(".5")) { half = 0.5; s = s[..^2]; }
        if (s.Length != 1 || s[0] < 'A' || s[0] > 'Z')
            throw new FormatException($"'{size}' is not a UK letter size such as M or N 1/2.");
        double steps = (s[0] - 'A') + half;
        return UkBaseCircumferenceMm + UkStepCircumferenceMm * steps;
    }

    private static double ParseNumber(string s)
    {
        s = s.Replace(',', '.');
        // Accept "6 1/2" and "6.5".
        var parts = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        double total = 0;
        foreach (var p in parts)
        {
            if (p.Contains('/'))
            {
                var f = p.Split('/');
                total += double.Parse(f[0], CultureInfo.InvariantCulture) / double.Parse(f[1], CultureInfo.InvariantCulture);
            }
            else total += double.Parse(p, CultureInfo.InvariantCulture);
        }
        return total;
    }
}

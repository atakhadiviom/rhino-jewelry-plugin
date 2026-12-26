using System;
using RhinoJewelry.Core.Cutters;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.Heads;
using RhinoJewelry.Core.Pave;
using RhinoJewelry.Core.Ring;
using RhinoJewelry.Core.Sizing;

namespace RhinoJewelry.Core.Settings;

/// <summary>Base for every builder's saved settings. Each subclass is stored as JSON in the build tree.</summary>
public abstract class BuilderSettings
{
    public abstract string FeatureType { get; }
}

public enum GemSizeMode { Millimetres, Carats }

public sealed class FingerRailSettings : BuilderSettings
{
    public override string FeatureType => FeatureTypes.FingerRail;
    [Param("Size system")] public SizeSystem System { get; set; } = SizeSystem.US;
    [Param("Finger size")] public string Size { get; set; } = "7";

    public double InsideDiameter() => FingerSize.ToDiameterMm(System, Size);
}

public sealed class ShankSettings : BuilderSettings
{
    public override string FeatureType => FeatureTypes.Shank;
    [Param("Size system", Group = "Finger (used when no rail is picked)")] public SizeSystem System { get; set; } = SizeSystem.US;
    [Param("Finger size", Group = "Finger (used when no rail is picked)")] public string Size { get; set; } = "7";
    [Param("Profile")] public ProfileShape Shape { get; set; } = ProfileShape.ComfortFit;
    [Param("Width at top", Min = 0.5, Max = 20, Unit = "mm")] public double WidthTop { get; set; } = 2.5;
    [Param("Width at bottom", Min = 0.5, Max = 20, Unit = "mm")] public double WidthBottom { get; set; } = 2.0;
    [Param("Thickness at top", Min = 0.4, Max = 10, Unit = "mm")] public double ThicknessTop { get; set; } = 1.8;
    [Param("Thickness at bottom", Min = 0.4, Max = 10, Unit = "mm")] public double ThicknessBottom { get; set; } = 1.5;
    [Param("Opening at top", Min = 0, Max = 120, Step = 1, Decimals = 0, Unit = "°")] public double OpenTopDegrees { get; set; } = 0;
    [Param("Sections", Min = 8, Max = 72, Step = 1, Decimals = 0)] public int SectionCount { get; set; } = 24;

    public ShankSpec ToSpec(double insideDiameter) => new()
    {
        InsideDiameter = insideDiameter, WidthTop = WidthTop, WidthBottom = WidthBottom,
        ThicknessTop = ThicknessTop, ThicknessBottom = ThicknessBottom, Shape = Shape,
        OpenTopDegrees = OpenTopDegrees, SectionCount = SectionCount,
    };
}

public sealed class GemSettings : BuilderSettings
{
    public override string FeatureType => FeatureTypes.Gem;
    [Param("Cut")] public GemCut Cut { get; set; } = GemCut.Round;
    [Param("Size by")] public GemSizeMode SizeMode { get; set; } = GemSizeMode.Millimetres;
    [Param("Length", Min = 0.5, Max = 40, Unit = "mm")] public double Length { get; set; } = 6.5;
    [Param("Width (0 = cut default)", Min = 0, Max = 40, Unit = "mm")] public double Width { get; set; } = 0;
    [Param("Weight", Min = 0.005, Max = 50, Step = 0.05, Decimals = 3, Unit = "ct")] public double Carats { get; set; } = 1.0;
    [Param("Material")] public string Material { get; set; } = "diamond";
    [Param("Rotation", Min = -360, Max = 360, Step = 5, Decimals = 0, Unit = "°", Group = "Placement")] public double RotationDegrees { get; set; } = 0;
    [Param("Angle on rail", Min = -180, Max = 180, Step = 1, Decimals = 1, Unit = "°", Group = "Placement")] public double RailAngleDegrees { get; set; } = 0;
    [Param("Girdle above rail", Min = -10, Max = 20, Unit = "mm", Group = "Placement")] public double HeightAboveRail { get; set; } = 3.0;

    // Placement when the stone is not on a rail: a frame picked in the viewport.
    public double[] Origin { get; set; } = { 0, 0, 0 };
    public double[] XAxis { get; set; } = { 1, 0, 0 };
    public double[] YAxis { get; set; } = { 0, 1, 0 };

    public GemSpec ToSpec()
    {
        var material = GemMaterials.Get(Material);
        double length = SizeMode == GemSizeMode.Carats
            ? GemBuilder.LengthForCarats(Cut, Carats, material, Width > 0 && Length > 0 ? Length / Width : 0)
            : Length;
        double width = SizeMode == GemSizeMode.Carats && Width > 0 && Length > 0 ? length * Width / Length : Width;
        return GemSpec.Create(Cut, length, width);
    }
}

public sealed class HeadSettings : BuilderSettings
{
    public override string FeatureType => FeatureTypes.Head;
    [Param("Prongs", Min = 2, Max = 12, Step = 1, Decimals = 0)] public int ProngCount { get; set; } = 4;
    [Param("Prong diameter", Min = 0.3, Max = 3, Unit = "mm")] public double ProngDiameter { get; set; } = 0.9;
    [Param("Rotation", Min = -360, Max = 360, Step = 5, Decimals = 0, Unit = "°")] public double RotationDegrees { get; set; } = 45;
    [Param("Overlap with stone", Min = 0, Max = 0.9, Step = 0.05)] public double Overlap { get; set; } = 0.35;
    [Param("Tip height (share of crown)", Min = 0, Max = 1.5, Step = 0.05)] public double TipHeight { get; set; } = 0.6;
    [Param("Depth below culet", Min = 0, Max = 10, Unit = "mm")] public double BaseDepth { get; set; } = 1.2;
    [Param("Base spread", Min = 0.1, Max = 1.5, Step = 0.05)] public double BaseSpread { get; set; } = 0.6;
    [Param("Gallery rails", Min = 0, Max = 3, Step = 1, Decimals = 0, Group = "Gallery")] public int GalleryRails { get; set; } = 1;
    [Param("Rail diameter", Min = 0.3, Max = 3, Unit = "mm", Group = "Gallery")] public double RailDiameter { get; set; } = 0.7;

    public HeadSpec ToSpec() => new()
    {
        ProngCount = ProngCount, ProngDiameter = ProngDiameter, RotationDegrees = RotationDegrees, Overlap = Overlap,
        TipHeight = TipHeight, BaseDepth = BaseDepth, BaseSpread = BaseSpread, GalleryRails = GalleryRails, RailDiameter = RailDiameter,
    };
}

public sealed class PaveSettings : BuilderSettings
{
    public override string FeatureType => FeatureTypes.Pave;
    [Param("Stone diameter", Min = 0.5, Max = 5, Unit = "mm")] public double GemDiameter { get; set; } = 1.3;
    [Param("Gap between stones", Min = 0, Max = 2, Step = 0.05, Unit = "mm")] public double Gap { get; set; } = 0.15;
    [Param("Gap to edge", Min = 0, Max = 3, Step = 0.05, Unit = "mm")] public double EdgeGap { get; set; } = 0.3;
    [Param("Table height above surface", Min = -2, Max = 2, Step = 0.05, Unit = "mm")] public double TableHeight { get; set; } = 0.05;
    [Param("Sample spacing", Min = 0.02, Max = 1, Step = 0.01, Unit = "mm", Group = "Layout")] public double SampleSpacing { get; set; } = 0.08;
    [Param("Make beads", Group = "Beads")] public bool MakeBeads { get; set; } = true;
    [Param("Bead diameter", Min = 0.2, Max = 2, Step = 0.05, Unit = "mm", Group = "Beads")] public double BeadDiameter { get; set; } = 0.45;
    [Param("Material")] public string Material { get; set; } = "diamond";

    public PaveSpec ToSpec() => new() { GemDiameter = GemDiameter, Gap = Gap, EdgeGap = EdgeGap };
}

public sealed class CutterSettings : BuilderSettings
{
    public override string FeatureType => FeatureTypes.Cutter;
    [Param("Clearance at girdle", Min = 0, Max = 1, Step = 0.01, Unit = "mm")] public double Clearance { get; set; } = 0.05;
    [Param("Height above table", Min = 0, Max = 10, Unit = "mm")] public double TopHeight { get; set; } = 1.5;
    [Param("Hole size (share of width)", Min = 0.1, Max = 0.95, Step = 0.05)] public double HoleRatio { get; set; } = 0.55;
    [Param("Hole depth below culet", Min = 0, Max = 20, Unit = "mm")] public double HoleDepth { get; set; } = 2.0;

    public CutterSpec ToSpec() => new() { Clearance = Clearance, TopHeight = TopHeight, HoleRatio = HoleRatio, HoleDepth = HoleDepth };
}

public static class FeatureTypes
{
    public const string FingerRail = "FingerRail";
    public const string Shank = "Shank";
    public const string Gem = "Gem";
    public const string Head = "Head";
    public const string Pave = "Pave";
    public const string Cutter = "Cutter";

    public static Type SettingsType(string featureType) => featureType switch
    {
        FingerRail => typeof(FingerRailSettings),
        Shank => typeof(ShankSettings),
        Gem => typeof(GemSettings),
        Head => typeof(HeadSettings),
        Pave => typeof(PaveSettings),
        Cutter => typeof(CutterSettings),
        _ => throw new ArgumentException($"Unknown feature type '{featureType}'."),
    };
}

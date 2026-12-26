using RhinoJewelry.Core.Geometry;

namespace RhinoJewelry.Core.Gems;

/// <summary>A stone and where it sits. Gem and pavé features publish these so heads and cutters can follow them.</summary>
public sealed record StonePlacement(Frame Frame, GemSpec Gem);

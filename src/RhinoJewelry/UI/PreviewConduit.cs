using System.Collections.Generic;
using System.Drawing;
using Rhino.Display;
using Rhino.Geometry;

namespace RhinoJewelry.UI;

/// <summary>Draws a builder's live preview without touching the document.</summary>
internal sealed class PreviewConduit : DisplayConduit
{
    private readonly List<GeometryBase> _items = new();
    private BoundingBox _box = BoundingBox.Empty;
    private readonly DisplayMaterial _metal = new(Color.FromArgb(230, 190, 80), 0.25);
    private readonly DisplayMaterial _gem = new(Color.FromArgb(120, 210, 235), 0.35);

    public void SetItems(IEnumerable<GeometryBase> items)
    {
        _items.Clear();
        _items.AddRange(items);
        _box = BoundingBox.Empty;
        foreach (var g in _items) _box.Union(g.GetBoundingBox(false));
    }

    public void Clear() { _items.Clear(); _box = BoundingBox.Empty; }

    protected override void CalculateBoundingBox(CalculateBoundingBoxEventArgs e)
    {
        if (_box.IsValid) e.IncludeBoundingBox(_box);
    }

    protected override void PostDrawObjects(DrawEventArgs e)
    {
        foreach (var g in _items)
        {
            switch (g)
            {
                case Mesh m:
                    e.Display.DrawMeshShaded(m, _gem);
                    e.Display.DrawMeshWires(m, Color.FromArgb(40, 120, 150));
                    break;
                case Brep b:
                    e.Display.DrawBrepShaded(b, _metal);
                    e.Display.DrawBrepWires(b, Color.FromArgb(150, 110, 20), 1);
                    break;
                case Curve c:
                    e.Display.DrawCurve(c, Color.FromArgb(255, 120, 0), 2);
                    break;
            }
        }
    }
}

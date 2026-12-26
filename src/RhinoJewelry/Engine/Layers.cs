using System.Drawing;
using Rhino;
using Rhino.DocObjects;

namespace RhinoJewelry.Engine;

/// <summary>Output layers. Parts are sorted by kind so materials and visibility can be set per layer.</summary>
internal static class Layers
{
    public const string Root = "Jewelry";
    public const string Metal = "Metal";
    public const string Gems = "Gems";
    public const string Cutters = "Cutters";
    public const string Guides = "Guides";

    public static int Index(RhinoDoc doc, string child)
    {
        int root = Ensure(doc, Root, Color.Black, -1);
        var color = child switch
        {
            Metal => Color.FromArgb(212, 175, 55),
            Gems => Color.FromArgb(80, 190, 220),
            Cutters => Color.FromArgb(220, 80, 80),
            _ => Color.FromArgb(120, 120, 120),
        };
        return Ensure(doc, child, color, root);
    }

    private static int Ensure(RhinoDoc doc, string name, Color color, int parentIndex)
    {
        var parentId = parentIndex >= 0 ? doc.Layers[parentIndex].Id : System.Guid.Empty;
        foreach (var l in doc.Layers)
            if (!l.IsDeleted && l.Name == name && l.ParentLayerId == parentId) return l.Index;
        var layer = new Layer { Name = name, Color = color };
        if (parentIndex >= 0) layer.ParentLayerId = parentId;
        return doc.Layers.Add(layer);
    }
}

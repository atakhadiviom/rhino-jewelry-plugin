using System;
using Rhino;
using Rhino.FileIO;
using Rhino.PlugIns;
using Rhino.UI;
using RhinoJewelry.Core.History;
using RhinoJewelry.Engine;
using RhinoJewelry.UI;

namespace RhinoJewelry;

public sealed class JewelryPlugIn : PlugIn
{
    public static JewelryPlugIn? Instance { get; private set; }

    public JewelryPlugIn() { Instance = this; }

    public override PlugInLoadTime LoadTime => PlugInLoadTime.AtStartup;

    protected override LoadReturnCode OnLoad(ref string errorMessage)
    {
        var asm = typeof(JewelryPlugIn).Assembly;
        Panels.RegisterPanel(this, typeof(StudioPanel), "Jewelry Tools", asm, "RhinoJewelry.Resources.panel.ico", PanelType.PerDoc);
        Panels.RegisterPanel(this, typeof(HistoryPanel), "Build History", asm, "RhinoJewelry.Resources.history.ico", PanelType.PerDoc);
        BuildEngine.HookEvents();
        return LoadReturnCode.Success;
    }

    // The build tree is saved inside the .3dm file. Without this plugin the file still opens as plain geometry.
    private const int ChunkMajor = 1, ChunkMinor = 0;

    protected override bool ShouldCallWriteDocument(FileWriteOptions options) =>
        !options.WriteGeometryOnly && !options.WriteSelectedObjectsOnly;

    protected override void WriteDocument(RhinoDoc doc, BinaryArchiveWriter archive, FileWriteOptions options)
    {
        archive.Write3dmChunkVersion(ChunkMajor, ChunkMinor);
        archive.WriteString(BuildEngine.For(doc).Tree.ToJson());
    }

    protected override void ReadDocument(RhinoDoc doc, BinaryArchiveReader archive, FileReadOptions options)
    {
        archive.Read3dmChunkVersion(out int major, out int _);
        if (major != ChunkMajor) return;
        var json = archive.ReadString();
        if (options.ImportMode || options.ImportReferenceMode)
        {
            // Imported parts keep their user data but join the model as plain geometry for now.
            return;
        }
        try
        {
            BuildEngine.For(doc).LoadTree(FeatureTree.FromJson(json));
        }
        catch (Exception ex)
        {
            RhinoApp.WriteLine("Jewelry Tools could not read this file's build history: " + ex.Message);
        }
    }
}

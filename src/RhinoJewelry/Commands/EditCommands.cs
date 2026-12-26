using System;
using System.Linq;
using Rhino;
using Rhino.Commands;
using Rhino.DocObjects;
using Rhino.Geometry;
using Rhino.Input;
using Rhino.Input.Custom;
using Rhino.UI;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.History;
using RhinoJewelry.Core.Materials;
using RhinoJewelry.Core.Settings;
using RhinoJewelry.Engine;
using RhinoJewelry.UI;
using static RhinoJewelry.Commands.CommandHelpers;

namespace RhinoJewelry.Commands;

/// <summary>Reopens the builder of a picked part.</summary>
public sealed class JwEdit : Command
{
    public override string EnglishName => "JwEdit";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        var engine = BuildEngine.For(doc);
        var go = new GetObject();
        go.SetCommandPrompt("Pick a part to edit its builder");
        go.SetCustomGeometryFilter((obj, _, _) => obj != null && engine.FeatureOf(obj.Id) != null);
        if (go.Get() != GetResult.Object) return Result.Cancel;
        var f = engine.FeatureOf(go.Object(0).ObjectId);
        if (f == null) { RhinoApp.WriteLine("That part has no build history."); return Result.Nothing; }
        return EditFeature(doc, f);
    }
}

/// <summary>Actions on one feature by id; the Build History panel runs this.</summary>
public sealed class JwFeature : Command
{
    public override string EnglishName => "JwFeature";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        var engine = BuildEngine.For(doc);
        var gs = new GetString();
        gs.SetCommandPrompt("Action (Edit, Rename, Toggle, Rebuild, Break, Relink, Delete)");
        if (gs.Get() != GetResult.String) return Result.Cancel;
        var verb = gs.StringResult().Trim();
        gs.SetCommandPrompt("Feature id");
        if (gs.Get() != GetResult.String || !Guid.TryParse(gs.StringResult().Trim(), out var id)) return Result.Cancel;
        var f = engine.Tree.Get(id);
        if (f == null) { RhinoApp.WriteLine("That feature is no longer in the build history."); return Result.Nothing; }

        switch (verb.ToLowerInvariant())
        {
            case "edit":
                return EditFeature(doc, f);
            case "rename":
                var name = f.Name;
                if (Dialogs.ShowEditBox("Rename", "New name for this step", f.Name, false, out name) && !string.IsNullOrWhiteSpace(name))
                    engine.Rename(f, name.Trim());
                return Result.Success;
            case "toggle":
                engine.SetHidden(f, !f.Hidden);
                return Result.Success;
            case "rebuild":
                engine.Rebuild(new[] { f.Id });
                return Result.Success;
            case "break":
                engine.Tree.Freeze(f.Id, "History broken by you; its parts are plain geometry now.");
                return Result.Success;
            case "relink":
                engine.Relink(f);
                return Result.Success;
            case "delete":
                var kids = engine.Tree.Descendants(f.Id).Count;
                var msg = kids > 0 ? $"Delete {f.Name} and its parts? {kids} later steps depend on it and will stop rebuilding." : $"Delete {f.Name} and its parts?";
                if (Dialogs.ShowMessage(msg, "Delete step", ShowMessageButton.YesNo, ShowMessageIcon.Question) != ShowMessageResult.Yes) return Result.Cancel;
                engine.Delete(f, deleteParts: true);
                return Result.Success;
            default:
                RhinoApp.WriteLine($"Unknown action '{verb}'.");
                return Result.Nothing;
        }
    }
}

public sealed class JwRebuildAll : Command
{
    public override string EnglishName => "JwRebuildAll";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        int failures = BuildEngine.For(doc).RebuildAll();
        RhinoApp.WriteLine(failures == 0 ? "Rebuilt every live step." : $"{failures} steps failed to rebuild; see the Build History panel.");
        return failures == 0 ? Result.Success : Result.Failure;
    }
}

public sealed class JwHistory : Command
{
    public override string EnglishName => "JwHistory";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        Panels.OpenPanel(HistoryPanel.PanelId);
        return Result.Success;
    }
}

public sealed class JwStudio : Command
{
    public override string EnglishName => "JwStudio";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        Panels.OpenPanel(StudioPanel.PanelId);
        Panels.OpenPanel(HistoryPanel.PanelId);
        return Result.Success;
    }
}

/// <summary>Metal weight of picked solids in every metal, plus stone count and carats.</summary>
public sealed class JwWeight : Command
{
    public override string EnglishName => "JwWeight";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        var engine = BuildEngine.For(doc);
        var go = new GetObject();
        go.SetCommandPrompt("Pick the metal parts to weigh (stones are counted separately)");
        go.GeometryFilter = ObjectType.Brep | ObjectType.Mesh | ObjectType.Extrusion | ObjectType.SubD;
        go.GetMultiple(1, 0);
        if (go.CommandResult() != Result.Success) return go.CommandResult();

        double metalVolume = 0;
        int open = 0, stones = 0;
        double carats = 0;
        foreach (var r in go.Objects())
        {
            var obj = r.Object();
            if (obj == null) continue;
            var role = obj.Attributes.GetUserString(BuildEngine.KeyRole);
            if (role == "cutter") continue;
            if (role == "gem")
            {
                stones++;
                var f = engine.FeatureOf(obj.Id);
                var materialId = f == null ? "diamond" : MaterialOf(f);
                if (obj.Geometry is Mesh gm && VolumeMassProperties.Compute(gm) is { } gmp)
                    carats += GemMaterials.Carats(Math.Abs(gmp.Volume), GemMaterials.Get(materialId));
                continue;
            }
            var mp = obj.Geometry switch
            {
                Brep b when b.IsSolid => VolumeMassProperties.Compute(b),
                Extrusion e when e.IsSolid => VolumeMassProperties.Compute(e),
                Mesh m when m.IsClosed => VolumeMassProperties.Compute(m),
                SubD s => VolumeMassProperties.Compute(s.ToBrep(SubDToBrepOptions.Default)),
                _ => null,
            };
            if (mp == null) { open++; continue; }
            metalVolume += Math.Abs(mp.Volume);
        }

        RhinoApp.WriteLine($"Metal volume: {metalVolume:0.00} mm³");
        foreach (var m in Metals.All)
        {
            double g = Metals.Grams(metalVolume, m);
            RhinoApp.WriteLine($"  {m.Name,-22} {g,8:0.00} g   {Metals.Pennyweights(g),7:0.00} dwt");
        }
        if (open > 0) RhinoApp.WriteLine($"{open} picked objects are not closed solids and were left out.");
        if (stones > 0) RhinoApp.WriteLine($"Stones: {stones}, about {carats:0.000} ct in total.");
        return Result.Success;
    }

    private static string MaterialOf(FeatureRecord f)
    {
        try
        {
            return FeatureTree.DeserializeSettings(f.Type, f.SettingsJson) switch
            {
                GemSettings g => g.Material,
                PaveSettings p => p.Material,
                _ => "diamond",
            };
        }
        catch (Exception) { return "diamond"; }
    }
}

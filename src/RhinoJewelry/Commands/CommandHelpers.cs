using System;
using System.Collections.Generic;
using System.Linq;
using Rhino;
using Rhino.Commands;
using Rhino.DocObjects;
using Rhino.Input;
using Rhino.Input.Custom;
using Rhino.UI;
using RhinoJewelry.Core.History;
using RhinoJewelry.Core.Settings;
using RhinoJewelry.Engine;
using RhinoJewelry.UI;

namespace RhinoJewelry.Commands;

internal static class CommandHelpers
{
    /// <summary>The builders work in millimetres; stop politely in models with other units.</summary>
    public static bool CheckUnits(RhinoDoc doc)
    {
        if (doc.ModelUnitSystem == UnitSystem.Millimeters) return true;
        RhinoApp.WriteLine("Jewelry tools work in millimetres. Change the model units to millimetres (Units command) and try again.");
        return false;
    }

    /// <summary>Opens the builder panel with a live preview, and adds the feature if the user accepts.</summary>
    public static Result RunBuilder(RhinoDoc doc, FeatureRecord draft, BuilderSettings settings, Func<BuilderSettings, string> name)
    {
        var engine = BuildEngine.For(doc);
        draft.Type = settings.FeatureType;
        var dialog = new BuilderDialog(doc, TitleFor(settings.FeatureType), settings, s => engine.Preview(draft, s), "Build");
        if (!dialog.ShowSemiModal(doc, RhinoEtoApp.MainWindow)) return Result.Cancel;
        if (string.IsNullOrWhiteSpace(draft.Name)) draft.Name = UniqueName(engine.Tree, name(settings));
        var f = engine.Create(draft, settings);
        RhinoApp.WriteLine(f.State == FeatureState.Failed ? $"{f.Name} failed: {f.Error}" : $"Built {f.Name}.");
        return f.State == FeatureState.Failed ? Result.Failure : Result.Success;
    }

    public static Result EditFeature(RhinoDoc doc, FeatureRecord f)
    {
        var engine = BuildEngine.For(doc);
        var settings = FeatureTree.DeserializeSettings(f.Type, f.SettingsJson);
        var dialog = new BuilderDialog(doc, "Edit " + f.Name, settings, s => engine.Preview(f, s), "Apply");
        if (!dialog.ShowSemiModal(doc, RhinoEtoApp.MainWindow)) return Result.Cancel;
        if (f.State == FeatureState.Frozen)
        {
            RhinoApp.WriteLine($"{f.Name} had been edited by hand. Applying new settings replaces those edits.");
            f.State = FeatureState.Live;
        }
        engine.Update(f, settings);
        return f.State == FeatureState.Failed ? Result.Failure : Result.Success;
    }

    public static string TitleFor(string type) => type switch
    {
        FeatureTypes.FingerRail => "Finger rail",
        FeatureTypes.Shank => "Shank",
        FeatureTypes.Gem => "Stone",
        FeatureTypes.Head => "Prong head",
        FeatureTypes.Pave => "Pavé",
        FeatureTypes.Cutter => "Stone seats",
        _ => type,
    };

    public static string UniqueName(FeatureTree tree, string baseName)
    {
        var names = new HashSet<string>(tree.Features.Select(f => f.Name));
        if (!names.Contains(baseName)) return baseName;
        for (int i = 2; ; i++) if (!names.Contains($"{baseName} {i}")) return $"{baseName} {i}";
    }

    /// <summary>Pick objects made by stone features (stones or pavé) and return those features.</summary>
    public static List<FeatureRecord>? PickStoneFeatures(RhinoDoc doc, string prompt)
    {
        var engine = BuildEngine.For(doc);
        var go = new GetObject();
        go.SetCommandPrompt(prompt);
        go.GeometryFilter = ObjectType.Mesh | ObjectType.Brep;
        go.SetCustomGeometryFilter((obj, _, _) =>
        {
            var f = obj != null ? engine.FeatureOf(obj.Id) : null;
            return f != null && (f.Type == FeatureTypes.Gem || f.Type == FeatureTypes.Pave);
        });
        go.GetMultiple(1, 0);
        if (go.CommandResult() != Result.Success) return null;
        var features = new List<FeatureRecord>();
        foreach (var r in go.Objects())
        {
            var f = engine.FeatureOf(r.ObjectId);
            if (f != null && !features.Contains(f)) features.Add(f);
        }
        return features;
    }
}

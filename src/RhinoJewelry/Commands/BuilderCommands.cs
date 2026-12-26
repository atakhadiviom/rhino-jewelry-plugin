using System;
using System.Linq;
using Rhino;
using Rhino.Commands;
using Rhino.DocObjects;
using Rhino.Geometry;
using Rhino.Input;
using Rhino.Input.Custom;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.History;
using RhinoJewelry.Core.Settings;
using RhinoJewelry.Engine;
using RhinoJewelry.UI;
using static RhinoJewelry.Commands.CommandHelpers;

namespace RhinoJewelry.Commands;

public sealed class JwFingerRail : Command
{
    public override string EnglishName => "JwFingerRail";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        if (!CheckUnits(doc)) return Result.Failure;
        var s = Presets.LoadDefault<FingerRailSettings>();
        return RunBuilder(doc, new FeatureRecord(), s, x => $"Finger rail {((FingerRailSettings)x).System} {((FingerRailSettings)x).Size}");
    }
}

public sealed class JwShank : Command
{
    public override string EnglishName => "JwShank";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        if (!CheckUnits(doc)) return Result.Failure;
        var draft = new FeatureRecord();
        var rail = PickRail(doc, "Pick the finger rail for the shank, or press Enter to type a finger size");
        if (rail == null && LastPickCancelled) return Result.Cancel;
        if (rail != null) draft.Inputs.Add(FeatureInput.FromFeature(rail.Id, "rail"));
        return RunBuilder(doc, draft, Presets.LoadDefault<ShankSettings>(), x => $"Shank {((ShankSettings)x).Shape}");
    }

    internal static bool LastPickCancelled;

    internal static FeatureRecord? PickRail(RhinoDoc doc, string prompt)
    {
        LastPickCancelled = false;
        var engine = BuildEngine.For(doc);
        var go = new GetObject();
        go.SetCommandPrompt(prompt);
        go.GeometryFilter = ObjectType.Curve;
        go.AcceptNothing(true);
        go.SetCustomGeometryFilter((obj, _, _) => obj != null && engine.FeatureOf(obj.Id)?.Type == FeatureTypes.FingerRail);
        var res = go.Get();
        if (res == GetResult.Nothing) return null;
        if (res != GetResult.Object) { LastPickCancelled = true; return null; }
        return engine.FeatureOf(go.Object(0).ObjectId);
    }
}

public sealed class JwGem : Command
{
    public override string EnglishName => "JwGem";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        if (!CheckUnits(doc)) return Result.Failure;
        var s = Presets.LoadDefault<GemSettings>();
        var draft = new FeatureRecord();
        var rail = JwShank.PickRail(doc, "Pick a finger rail to sit the stone on, or press Enter to place it at a point");
        if (rail == null && JwShank.LastPickCancelled) return Result.Cancel;
        if (rail != null)
        {
            draft.Inputs.Add(FeatureInput.FromFeature(rail.Id, "rail"));
        }
        else
        {
            var gp = new GetPoint();
            gp.SetCommandPrompt("Centre of the stone's girdle (the stone faces the view's construction plane)");
            if (gp.Get() != GetResult.Point) return Result.Cancel;
            var plane = gp.View()?.ActiveViewport.ConstructionPlane() ?? Plane.WorldXY;
            var p = gp.Point();
            s.Origin = new[] { p.X, p.Y, p.Z };
            s.XAxis = new[] { plane.XAxis.X, plane.XAxis.Y, plane.XAxis.Z };
            s.YAxis = new[] { plane.YAxis.X, plane.YAxis.Y, plane.YAxis.Z };
        }
        return RunBuilder(doc, draft, s, x =>
        {
            var g = (GemSettings)x;
            var spec = g.ToSpec();
            return $"{GemCuts.Get(g.Cut).Name} {spec.Length:0.0} mm";
        });
    }
}

public sealed class JwHead : Command
{
    public override string EnglishName => "JwHead";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        if (!CheckUnits(doc)) return Result.Failure;
        var stones = PickStoneFeatures(doc, "Pick the stones to hold with prongs");
        if (stones == null || stones.Count == 0) return Result.Cancel;
        var draft = new FeatureRecord();
        foreach (var f in stones) draft.Inputs.Add(FeatureInput.FromFeature(f.Id, "stones"));
        return RunBuilder(doc, draft, Presets.LoadDefault<HeadSettings>(), x => $"{((HeadSettings)x).ProngCount}-prong head");
    }
}

public sealed class JwCutter : Command
{
    public override string EnglishName => "JwCutter";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        if (!CheckUnits(doc)) return Result.Failure;
        var stones = PickStoneFeatures(doc, "Pick the stones to cut seats for");
        if (stones == null || stones.Count == 0) return Result.Cancel;
        var draft = new FeatureRecord();
        foreach (var f in stones) draft.Inputs.Add(FeatureInput.FromFeature(f.Id, "stones"));
        return RunBuilder(doc, draft, Presets.LoadDefault<CutterSettings>(), _ => "Stone seats");
    }
}

public sealed class JwPave : Command
{
    public override string EnglishName => "JwPave";

    protected override Result RunCommand(RhinoDoc doc, RunMode mode)
    {
        if (!CheckUnits(doc)) return Result.Failure;
        var go = new GetObject();
        go.SetCommandPrompt("Pick the surface (or one face of a polysurface) to fill with stones");
        go.GeometryFilter = ObjectType.Surface;
        go.SubObjectSelect = true;
        if (go.Get() != GetResult.Object) return Result.Cancel;
        var objRef = go.Object(0);
        int faceIndex = Math.Max(0, objRef.GeometryComponentIndex.Index);
        var draft = new FeatureRecord();
        draft.Inputs.Add(FeatureInput.FromObject(objRef.ObjectId, "surface", faceIndex));
        return RunBuilder(doc, draft, Presets.LoadDefault<PaveSettings>(), x => $"Pavé {((PaveSettings)x).GemDiameter:0.0} mm");
    }
}

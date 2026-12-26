using System;
using System.Collections.Generic;
using System.Linq;
using Rhino;
using Rhino.Geometry;
using RhinoJewelry.Core.Cutters;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.Geometry;
using RhinoJewelry.Core.Heads;
using RhinoJewelry.Core.History;
using RhinoJewelry.Core.Pave;
using RhinoJewelry.Core.Ring;
using RhinoJewelry.Core.Settings;

namespace RhinoJewelry.Engine;

/// <summary>One piece of geometry a feature makes, with its role and output layer.</summary>
internal sealed record OutputPart(GeometryBase Geometry, string Role, string Layer);

/// <summary>What a feature computed: its parts plus data its children read (stones, finger size).</summary>
internal sealed class FeatureResult
{
    public List<OutputPart> Parts { get; } = new();
    public List<StonePlacement> Stones { get; } = new();
    public double? InsideDiameter { get; set; }
}

/// <summary>Read access to parents' results and to plain Rhino objects while a feature computes.</summary>
internal interface IBuildContext
{
    RhinoDoc Doc { get; }
    FeatureResult? ParentResult(FeatureRecord feature, string role);
    IEnumerable<FeatureResult> ParentResults(FeatureRecord feature, string role);
}

internal static class FeatureBuilders
{
    public static FeatureResult Compute(FeatureRecord f, BuilderSettings settings, IBuildContext ctx) => settings switch
    {
        FingerRailSettings s => Rail(s),
        ShankSettings s => Shank(f, s, ctx),
        GemSettings s => Gem(f, s, ctx),
        HeadSettings s => Head(f, s, ctx),
        PaveSettings s => Pave(f, s, ctx),
        CutterSettings s => Cutter(f, s, ctx),
        _ => throw new NotSupportedException($"No builder for {f.Type}."),
    };

    private static Plane RailPlane => new(Point3d.Origin, Vector3d.XAxis, Vector3d.ZAxis);

    private static FeatureResult Rail(FingerRailSettings s)
    {
        double d = s.InsideDiameter();
        var r = new FeatureResult { InsideDiameter = d };
        r.Parts.Add(new OutputPart(new ArcCurve(new Circle(RailPlane, d / 2)), "rail", Layers.Guides));
        return r;
    }

    private static FeatureResult Shank(FeatureRecord f, ShankSettings s, IBuildContext ctx)
    {
        double d = ctx.ParentResult(f, "rail")?.InsideDiameter ?? FingerSizeOf(s);
        var spec = s.ToSpec(d);
        var result = new FeatureResult { InsideDiameter = d };
        double tol = ctx.Doc.ModelAbsoluteTolerance;
        Brep? brep = null;
        try
        {
            var curves = ShankBuilder.Sections(spec)
                .Select(loop => Curve.CreateInterpolatedCurve(loop.Select(p => p.ToPoint()), 3, CurveKnotStyle.ChordPeriodic))
                .Where(c => c != null).ToList();
            var lofts = Brep.CreateFromLoft(curves, Point3d.Unset, Point3d.Unset, LoftType.Normal, ShankBuilder.IsClosed(spec));
            if (lofts != null && lofts.Length == 1)
            {
                brep = lofts[0];
                if (!ShankBuilder.IsClosed(spec)) brep = brep.CapPlanarHoles(tol) ?? brep;
                if (brep.SolidOrientation == BrepSolidOrientation.Inward) brep.Flip();
            }
        }
        catch (Exception) { brep = null; }
        if (brep != null) result.Parts.Add(new OutputPart(brep, "shank", Layers.Metal));
        else result.Parts.Add(new OutputPart(ShankBuilder.BuildMesh(spec).ToRhinoMesh(), "shank", Layers.Metal));
        return result;

        static double FingerSizeOf(ShankSettings s) => Core.Sizing.FingerSize.ToDiameterMm(s.System, s.Size);
    }

    private static FeatureResult Gem(FeatureRecord f, GemSettings s, IBuildContext ctx)
    {
        var spec = s.ToSpec();
        Frame frame;
        var rail = ctx.ParentResult(f, "rail");
        if (rail?.InsideDiameter is double d)
        {
            double a = s.RailAngleDegrees * Math.PI / 180;
            var origin = RingFrame.RailPoint(d / 2 + s.HeightAboveRail, a);
            frame = Frame.FromNormal(origin, RingFrame.OutwardNormal(a), RingFrame.Tangent(a));
        }
        else
        {
            frame = new Frame(V(s.Origin), V(s.XAxis), V(s.YAxis));
        }
        frame = frame.RotatedAboutZ(s.RotationDegrees * Math.PI / 180);
        var result = new FeatureResult();
        result.Stones.Add(new StonePlacement(frame, spec));
        result.Parts.Add(new OutputPart(GemBuilder.BuildMesh(spec).Transformed(frame).ToRhinoMesh(), "gem", Layers.Gems));
        return result;

        static Vec3 V(double[] a) => a.Length == 3 ? new Vec3(a[0], a[1], a[2]) : Vec3.Zero;
    }

    private static IEnumerable<StonePlacement> StonesFrom(FeatureRecord f, IBuildContext ctx)
    {
        var any = false;
        foreach (var r in ctx.ParentResults(f, "stones"))
            foreach (var st in r.Stones) { any = true; yield return st; }
        if (!any) throw new InvalidOperationException("The stones this feature was built on are missing.");
    }

    private static FeatureResult Head(FeatureRecord f, HeadSettings s, IBuildContext ctx)
    {
        var spec = s.ToSpec();
        var result = new FeatureResult();
        double tol = ctx.Doc.ModelAbsoluteTolerance, ang = ctx.Doc.ModelAngleToleranceRadians;
        foreach (var stone in StonesFrom(f, ctx))
        {
            var head = ProngHeadBuilder.Build(stone.Gem, spec);
            foreach (var p in head.Prongs)
            {
                var line = new LineCurve(stone.Frame.PointAt(p.Start).ToPoint(), stone.Frame.PointAt(p.End).ToPoint());
                var pipe = Brep.CreatePipe(line, p.Radius, false, PipeCapMode.Round, true, tol, ang);
                if (pipe != null) foreach (var b in pipe) result.Parts.Add(new OutputPart(b, "prong", Layers.Metal));
            }
            foreach (var rail in head.Rails)
            {
                var pts = rail.Loop.Select(v => stone.Frame.PointAt(v).ToPoint()).ToList();
                var curve = Curve.CreateInterpolatedCurve(pts, 3, CurveKnotStyle.ChordPeriodic);
                if (curve == null) continue;
                var pipe = Brep.CreatePipe(curve, rail.Radius, false, PipeCapMode.None, true, tol, ang);
                if (pipe != null) foreach (var b in pipe) result.Parts.Add(new OutputPart(b, "gallery", Layers.Metal));
            }
        }
        return result;
    }

    private static FeatureResult Pave(FeatureRecord f, PaveSettings s, IBuildContext ctx)
    {
        var input = f.Inputs.FirstOrDefault(i => i.Kind == InputKind.RhinoObject && i.Role == "surface")
                    ?? throw new InvalidOperationException("Pick a surface to fill.");
        var obj = ctx.Doc.Objects.FindId(input.Id) ?? throw new InvalidOperationException("The surface to fill was deleted.");
        var brep = obj.Geometry switch
        {
            Brep b => b,
            Extrusion e => e.ToBrep(),
            Surface srf => srf.ToBrep(),
            _ => throw new InvalidOperationException("Pavé needs a surface or polysurface."),
        };
        int fi = Math.Clamp(input.Index, 0, brep.Faces.Count - 1);
        var face = brep.Faces[fi];
        var grid = SampleFace(face, s.SampleSpacing);
        var spec = s.ToSpec();
        var stones = PaveLayout.Place(grid, spec);

        var gem = GemSpec.Create(GemCut.Round, s.GemDiameter);
        var gemMesh = GemBuilder.BuildMesh(gem, 32);
        var result = new FeatureResult();
        foreach (var st in stones)
        {
            // Snap back onto the true surface, then sit the table at the requested height.
            var p = st.Point.ToPoint();
            var n = st.Normal.ToVector();
            if (face.ClosestPoint(p, out double u, out double v))
            {
                p = face.PointAt(u, v);
                n = FaceNormal(face, u, v);
            }
            var origin = p + n * (s.TableHeight - gem.TableZ);
            var frame = Frame.FromNormal(origin.ToVec(), n.ToVec());
            result.Stones.Add(new StonePlacement(frame, gem));
            result.Parts.Add(new OutputPart(gemMesh.Transformed(frame).ToRhinoMesh(), "gem", Layers.Gems));
        }
        if (s.MakeBeads)
        {
            double br = s.BeadDiameter / 2;
            foreach (var b in PaveLayout.Beads(stones, spec))
            {
                var c = b.Point.ToPoint() + b.Normal.ToVector() * (br * 0.2);
                result.Parts.Add(new OutputPart(new Sphere(c, br).ToBrep(), "bead", Layers.Metal));
            }
        }
        return result;
    }

    private static Vector3d FaceNormal(BrepFace face, double u, double v)
    {
        var n = face.NormalAt(u, v);
        if (face.OrientationIsReversed) n.Reverse();
        n.Unitize();
        return n;
    }

    private static SurfaceGrid SampleFace(BrepFace face, double spacing)
    {
        face.GetSurfaceSize(out double w, out double h);
        spacing = Math.Max(0.02, spacing);
        int nu = Math.Clamp((int)Math.Ceiling(w / spacing) + 1, 10, 400);
        int nv = Math.Clamp((int)Math.Ceiling(h / spacing) + 1, 10, 400);
        var grid = new SurfaceGrid(nu, nv);
        var du = face.Domain(0); var dv = face.Domain(1);
        var boundary = face.Loops.Select(l => l.To3dCurve()).Where(c => c != null).ToList();
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                double u = du.ParameterAt((double)i / (nu - 1));
                double v = dv.ParameterAt((double)j / (nv - 1));
                var p = face.PointAt(u, v);
                grid.Points[i, j] = p.ToVec();
                grid.Normals[i, j] = FaceNormal(face, u, v).ToVec();
                if (face.IsPointOnFace(u, v) == PointFaceRelation.Exterior) { grid.EdgeDistance[i, j] = -1; continue; }
                double best = double.MaxValue;
                foreach (var c in boundary)
                    if (c.ClosestPoint(p, out double t)) best = Math.Min(best, p.DistanceTo(c.PointAt(t)));
                grid.EdgeDistance[i, j] = best;
            }
        return grid;
    }

    private static FeatureResult Cutter(FeatureRecord f, CutterSettings s, IBuildContext ctx)
    {
        var spec = s.ToSpec();
        var result = new FeatureResult();
        foreach (var stone in StonesFrom(f, ctx))
        {
            var mesh = GemCutterBuilder.BuildMesh(stone.Gem, spec, 32).Transformed(stone.Frame).ToRhinoMesh();
            GeometryBase geom = (GeometryBase?)Brep.CreateFromMesh(mesh, true) ?? mesh;
            result.Parts.Add(new OutputPart(geom, "cutter", Layers.Cutters));
        }
        return result;
    }
}

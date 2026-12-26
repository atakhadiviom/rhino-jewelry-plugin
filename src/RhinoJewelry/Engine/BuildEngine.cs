using System;
using System.Collections.Generic;
using System.Linq;
using Rhino;
using Rhino.DocObjects;
using Rhino.Geometry;
using RhinoJewelry.Core.History;
using RhinoJewelry.Core.Settings;

namespace RhinoJewelry.Engine;

/// <summary>
/// Runs the build tree for one Rhino document: computes features, writes their parts to the document
/// (keeping object ids stable so children still find them), and reacts when the user edits parts by hand.
/// </summary>
internal sealed class BuildEngine : IBuildContext
{
    public const string KeyFeature = "rj.feature";
    public const string KeyRole = "rj.role";
    public const string KeyType = "rj.type";
    public const string KeySettings = "rj.settings";

    private static readonly Dictionary<uint, BuildEngine> Engines = new();

    private readonly Dictionary<Guid, FeatureResult> _cache = new();
    private readonly HashSet<Guid> _replacing = new();
    private bool _busy;

    private BuildEngine(RhinoDoc doc) { Doc = doc; }

    public RhinoDoc Doc { get; }
    public FeatureTree Tree { get; private set; } = new();

    public static event EventHandler? AnyTreeChanged;

    public static BuildEngine For(RhinoDoc doc)
    {
        if (!Engines.TryGetValue(doc.RuntimeSerialNumber, out var e))
        {
            e = new BuildEngine(doc);
            e.Tree.Changed += (_, _) => AnyTreeChanged?.Invoke(e, EventArgs.Empty);
            Engines[doc.RuntimeSerialNumber] = e;
        }
        return e;
    }

    public static void Forget(RhinoDoc doc) => Engines.Remove(doc.RuntimeSerialNumber);

    public void LoadTree(FeatureTree tree)
    {
        Tree = tree;
        Tree.Changed += (_, _) => AnyTreeChanged?.Invoke(this, EventArgs.Empty);
        _cache.Clear();
        Tree.OnChanged();
    }

    // ---------- Computing ----------

    public FeatureResult? ParentResult(FeatureRecord feature, string role) => ParentResults(feature, role).FirstOrDefault();

    public IEnumerable<FeatureResult> ParentResults(FeatureRecord feature, string role)
    {
        foreach (var input in feature.Inputs.Where(i => i.Kind == InputKind.Feature && i.Role == role))
        {
            var parent = Tree.Get(input.Id);
            if (parent != null) yield return Evaluate(parent);
        }
    }

    /// <summary>The feature's current result, computing it (without writing to the document) if needed.</summary>
    private FeatureResult Evaluate(FeatureRecord f)
    {
        if (_cache.TryGetValue(f.Id, out var r)) return r;
        r = FeatureBuilders.Compute(f, FeatureTree.DeserializeSettings(f.Type, f.SettingsJson), this);
        _cache[f.Id] = r;
        return r;
    }

    /// <summary>Computes a feature that may not be in the tree yet, for the live preview.</summary>
    public FeatureResult Preview(FeatureRecord draft, BuilderSettings settings) => FeatureBuilders.Compute(draft, settings, this);

    // ---------- Changing the tree ----------

    public FeatureRecord Create(FeatureRecord draft, BuilderSettings settings)
    {
        draft.Type = settings.FeatureType;
        draft.SettingsJson = FeatureTree.SerializeSettings(settings);
        Tree.Add(draft);
        Rebuild(new[] { draft.Id });
        return draft;
    }

    public void Update(FeatureRecord f, BuilderSettings settings)
    {
        f.SettingsJson = FeatureTree.SerializeSettings(settings);
        if (f.State == FeatureState.Failed) f.State = FeatureState.Live;
        Rebuild(new[] { f.Id });
    }

    /// <summary>Rebuilds the given features and everything downstream, as one step.</summary>
    public int Rebuild(IEnumerable<Guid> changed)
    {
        var plan = Tree.RebuildPlan(changed);
        foreach (var f in plan) _cache.Remove(f.Id);
        int failures = 0;
        foreach (var f in plan)
        {
            try
            {
                var result = Evaluate(f);
                Commit(f, result);
                f.State = FeatureState.Live;
                f.Error = null;
            }
            catch (Exception ex)
            {
                failures++;
                f.State = FeatureState.Failed;
                f.Error = ex.Message;
                RhinoApp.WriteLine($"Could not rebuild {f.Name}: {ex.Message}");
            }
        }
        Tree.OnChanged();
        Doc.Views.Redraw();
        return failures;
    }

    public int RebuildAll()
    {
        _cache.Clear();
        return Rebuild(Tree.Features.Where(f => f.State != FeatureState.Frozen).Select(f => f.Id).ToList());
    }

    /// <summary>Puts a frozen feature back under its settings, replacing any hand edits.</summary>
    public void Relink(FeatureRecord f)
    {
        f.State = FeatureState.Live;
        f.Error = null;
        Rebuild(new[] { f.Id });
    }

    public void Delete(FeatureRecord f, bool deleteParts)
    {
        _busy = true;
        try
        {
            if (deleteParts) foreach (var o in f.Outputs) Doc.Objects.Delete(o.ObjectId, true);
        }
        finally { _busy = false; }
        Tree.Remove(f.Id);
        _cache.Remove(f.Id);
        Doc.Views.Redraw();
    }

    public void Rename(FeatureRecord f, string name)
    {
        f.Name = name;
        Tree.OnChanged();
    }

    public void SetHidden(FeatureRecord f, bool hidden)
    {
        f.Hidden = hidden;
        foreach (var o in f.Outputs)
        {
            if (hidden) Doc.Objects.Hide(o.ObjectId, true); else Doc.Objects.Show(o.ObjectId, true);
        }
        Tree.OnChanged();
        Doc.Views.Redraw();
    }

    // ---------- Writing to the document ----------

    private void Commit(FeatureRecord f, FeatureResult result)
    {
        _busy = true;
        try
        {
            var old = f.Outputs.ToList();
            var outputs = new List<FeatureOutput>();
            for (int k = 0; k < result.Parts.Count; k++)
            {
                var part = result.Parts[k];
                var attrs = new ObjectAttributes { LayerIndex = Layers.Index(Doc, part.Layer) };
                attrs.SetUserString(KeyFeature, f.Id.ToString());
                attrs.SetUserString(KeyRole, part.Role);
                attrs.SetUserString(KeyType, f.Type);
                attrs.SetUserString(KeySettings, f.SettingsJson);
                attrs.Name = f.Name;

                Guid id = Guid.Empty;
                if (k < old.Count)
                {
                    var existing = Doc.Objects.FindId(old[k].ObjectId);
                    if (existing != null && SameKind(existing.Geometry, part.Geometry) && Doc.Objects.Replace(existing.Id, part.Geometry, true))
                    {
                        id = existing.Id;
                        Doc.Objects.ModifyAttributes(id, attrs, true);
                    }
                    else if (existing != null)
                    {
                        Doc.Objects.Delete(existing.Id, true);
                    }
                }
                if (id == Guid.Empty) id = Doc.Objects.Add(part.Geometry, attrs);
                if (id == Guid.Empty) continue;
                if (f.Hidden) Doc.Objects.Hide(id, true);
                outputs.Add(new FeatureOutput { ObjectId = id, Role = part.Role });
            }
            for (int k = result.Parts.Count; k < old.Count; k++) Doc.Objects.Delete(old[k].ObjectId, true);
            f.Outputs = outputs;
        }
        finally { _busy = false; }
    }

    private static bool SameKind(GeometryBase a, GeometryBase b) =>
        (a is Mesh && b is Mesh) || (a is Brep && b is Brep) || (a is Curve && b is Curve) || (a is Extrusion && b is Brep);

    // ---------- Reacting to the user's own edits ----------

    public static void HookEvents()
    {
        RhinoDoc.ReplaceRhinoObject += (_, e) => For(e.Document).OnReplace(e.ObjectId);
        RhinoDoc.DeleteRhinoObject += (_, e) => For(e.TheObject.Document).OnDelete(e.ObjectId);
        RhinoDoc.AddRhinoObject += (_, e) => For(e.TheObject.Document)._replacing.Remove(e.ObjectId);
        RhinoDoc.UndeleteRhinoObject += (_, e) => For(e.TheObject.Document).OnUndelete(e.TheObject);
        RhinoDoc.CloseDocument += (_, e) => Forget(e.Document);
        RhinoDoc.NewDocument += (_, e) => For(e.Document).LoadTree(new FeatureTree());
    }

    private readonly HashSet<Guid> _pendingInputs = new();

    private void OnReplace(Guid objectId)
    {
        if (_busy) return;
        _replacing.Add(objectId);
        var owner = Tree.FindByOutput(objectId);
        if (owner != null && owner.State == FeatureState.Live)
            Tree.Freeze(owner.Id, "A part was edited by hand, so its history is broken.");

        // A plain Rhino object that a feature was built on changed: rebuild those features once Rhino is idle.
        foreach (var f in Tree.FeaturesUsingObject(objectId)) _pendingInputs.Add(f.Id);
        if (_pendingInputs.Count > 0) RhinoApp.Idle += RebuildPendingOnIdle;
    }

    private void RebuildPendingOnIdle(object? sender, EventArgs e)
    {
        RhinoApp.Idle -= RebuildPendingOnIdle;
        if (_pendingInputs.Count == 0) return;
        var ids = _pendingInputs.ToList();
        _pendingInputs.Clear();
        Rebuild(ids);
    }

    private void OnDelete(Guid objectId)
    {
        if (_busy || _replacing.Contains(objectId)) return;
        var owner = Tree.FindByOutput(objectId);
        if (owner == null) return;
        owner.Outputs.RemoveAll(o => o.ObjectId == objectId);
        Tree.OnChanged();
    }

    private void OnUndelete(RhinoObject obj)
    {
        if (_busy) return;
        var fid = obj.Attributes.GetUserString(KeyFeature);
        if (!Guid.TryParse(fid, out var id)) return;
        var f = Tree.Get(id);
        if (f == null || f.Outputs.Any(o => o.ObjectId == obj.Id)) return;
        f.Outputs.Add(new FeatureOutput { ObjectId = obj.Id, Role = obj.Attributes.GetUserString(KeyRole) ?? "" });
        Tree.OnChanged();
    }

    /// <summary>Feature that made the given Rhino object, if any.</summary>
    public FeatureRecord? FeatureOf(Guid objectId)
    {
        var f = Tree.FindByOutput(objectId);
        if (f != null) return f;
        var obj = Doc.Objects.FindId(objectId);
        var fid = obj?.Attributes.GetUserString(KeyFeature);
        return Guid.TryParse(fid, out var id) ? Tree.Get(id) : null;
    }
}

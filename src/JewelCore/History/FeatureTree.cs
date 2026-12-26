using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RhinoJewelry.Core.Settings;

namespace RhinoJewelry.Core.History;

/// <summary>
/// The build tree: every feature, its inputs and outputs, in creation order.
/// It knows nothing about Rhino; the plugin computes geometry and writes it to the document.
/// </summary>
public sealed class FeatureTree
{
    public const int FileFormatVersion = 1;

    private readonly List<FeatureRecord> _features = new();

    public IReadOnlyList<FeatureRecord> Features => _features;
    public event EventHandler? Changed;

    public FeatureRecord Add(FeatureRecord f)
    {
        if (_features.Any(x => x.Id == f.Id)) throw new InvalidOperationException("Feature already in the tree.");
        foreach (var p in f.ParentFeatureIds())
            if (Get(p) is null) throw new InvalidOperationException($"Parent feature {p} is not in the tree.");
        _features.Add(f);
        OnChanged();
        return f;
    }

    public FeatureRecord? Get(Guid id) => _features.FirstOrDefault(f => f.Id == id);

    public FeatureRecord? FindByOutput(Guid objectId) =>
        _features.FirstOrDefault(f => f.Outputs.Any(o => o.ObjectId == objectId));

    public IEnumerable<FeatureRecord> FeaturesUsingObject(Guid objectId) =>
        _features.Where(f => f.Inputs.Any(i => i.Kind == InputKind.RhinoObject && i.Id == objectId));

    public IEnumerable<FeatureRecord> Children(Guid id) => _features.Where(f => f.ParentFeatureIds().Contains(id));

    /// <summary>Every feature that depends on <paramref name="id"/>, directly or not.</summary>
    public HashSet<Guid> Descendants(Guid id)
    {
        var seen = new HashSet<Guid>();
        var stack = new Stack<Guid>();
        stack.Push(id);
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            foreach (var c in Children(cur))
                if (seen.Add(c.Id)) stack.Push(c.Id);
        }
        return seen;
    }

    /// <summary>Removes a feature. Its children lose that input and are marked failed until the user fixes them.</summary>
    public bool Remove(Guid id)
    {
        var f = Get(id);
        if (f is null) return false;
        _features.Remove(f);
        foreach (var c in _features)
        {
            if (c.Inputs.RemoveAll(i => i.Kind == InputKind.Feature && i.Id == id) > 0 && c.State == FeatureState.Live)
            {
                c.State = FeatureState.Failed;
                c.Error = $"Its input '{f.Name}' was deleted.";
            }
        }
        OnChanged();
        return true;
    }

    /// <summary>Parents before children. Throws if the inputs form a loop.</summary>
    public List<FeatureRecord> TopologicalOrder()
    {
        var result = new List<FeatureRecord>();
        var mark = new Dictionary<Guid, int>(); // 1 = visiting, 2 = done
        void Visit(FeatureRecord f)
        {
            if (mark.TryGetValue(f.Id, out var m))
            {
                if (m == 1) throw new InvalidOperationException($"The build tree has a loop at '{f.Name}'.");
                return;
            }
            mark[f.Id] = 1;
            foreach (var p in f.ParentFeatureIds())
            {
                var parent = Get(p);
                if (parent != null) Visit(parent);
            }
            mark[f.Id] = 2;
            result.Add(f);
        }
        foreach (var f in _features) Visit(f);
        return result;
    }

    /// <summary>
    /// Features to recompute after <paramref name="changed"/> features were edited: those features and everything
    /// downstream, parents first. A frozen feature keeps its geometry, so the change does not pass through it.
    /// </summary>
    public List<FeatureRecord> RebuildPlan(IEnumerable<Guid> changed)
    {
        var dirty = new HashSet<Guid>();
        var queue = new Queue<Guid>(changed);
        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            var f = Get(id);
            if (f is null || f.State == FeatureState.Frozen || !dirty.Add(id)) continue;
            foreach (var c in Children(id)) queue.Enqueue(c.Id);
        }
        return TopologicalOrder().Where(f => dirty.Contains(f.Id)).ToList();
    }

    /// <summary>Marks a feature frozen because its geometry was edited outside the build tree.</summary>
    public void Freeze(Guid id, string reason)
    {
        var f = Get(id);
        if (f is null || f.State == FeatureState.Frozen) return;
        f.State = FeatureState.Frozen;
        f.Error = reason;
        OnChanged();
    }

    public void Clear() { _features.Clear(); OnChanged(); }

    public void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    // ---- Settings ----

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string SerializeSettings(BuilderSettings s) => JsonSerializer.Serialize(s, s.GetType(), JsonOptions);

    public static BuilderSettings DeserializeSettings(string featureType, string json) =>
        (BuilderSettings)(JsonSerializer.Deserialize(json, FeatureTypes.SettingsType(featureType), JsonOptions)
                          ?? throw new InvalidOperationException("Empty settings."));

    public static T GetSettings<T>(FeatureRecord f) where T : BuilderSettings =>
        (T)DeserializeSettings(f.Type, f.SettingsJson);

    // ---- File storage ----

    private sealed class FileModel
    {
        public int FormatVersion { get; set; } = FileFormatVersion;
        public List<FeatureRecord> Features { get; set; } = new();
    }

    public string ToJson() => JsonSerializer.Serialize(new FileModel { Features = _features.ToList() }, JsonOptions);

    public static FeatureTree FromJson(string json)
    {
        var model = JsonSerializer.Deserialize<FileModel>(json, JsonOptions) ?? new FileModel();
        if (model.FormatVersion > FileFormatVersion)
            throw new NotSupportedException($"This file was saved by a newer version of the plugin (format {model.FormatVersion}).");
        var tree = new FeatureTree();
        tree._features.AddRange(model.Features);
        return tree;
    }
}

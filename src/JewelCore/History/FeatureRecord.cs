using System;
using System.Collections.Generic;

namespace RhinoJewelry.Core.History;

public enum FeatureState
{
    /// <summary>Settings drive the geometry; edits rebuild it.</summary>
    Live,
    /// <summary>The user changed the geometry by hand, so the build tree leaves it alone.</summary>
    Frozen,
    /// <summary>The last rebuild failed; <see cref="FeatureRecord.Error"/> says why.</summary>
    Failed,
}

public enum InputKind { Feature, RhinoObject }

/// <summary>What a feature hangs off: another feature, or a plain Rhino object such as a surface.</summary>
public sealed class FeatureInput
{
    public InputKind Kind { get; set; }
    public Guid Id { get; set; }
    /// <summary>What the input is for, for example "rail", "stones" or "surface".</summary>
    public string Role { get; set; } = "";
    /// <summary>Sub-item index, for example a Brep face index.</summary>
    public int Index { get; set; }

    public static FeatureInput FromFeature(Guid id, string role) => new() { Kind = InputKind.Feature, Id = id, Role = role };
    public static FeatureInput FromObject(Guid id, string role, int index = 0) => new() { Kind = InputKind.RhinoObject, Id = id, Role = role, Index = index };
}

/// <summary>A Rhino object the feature made, and what it is in the feature (gem, prong, cutter...).</summary>
public sealed class FeatureOutput
{
    public Guid ObjectId { get; set; }
    public string Role { get; set; } = "";
}

/// <summary>One builder call in the build tree.</summary>
public sealed class FeatureRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = "";
    /// <summary>Algorithm version, so old files rebuild with the logic they were made with.</summary>
    public int Version { get; set; } = 1;
    public string Name { get; set; } = "";
    /// <summary>The builder's settings as JSON.</summary>
    public string SettingsJson { get; set; } = "{}";
    public List<FeatureInput> Inputs { get; set; } = new();
    public List<FeatureOutput> Outputs { get; set; } = new();
    public FeatureState State { get; set; } = FeatureState.Live;
    public string? Error { get; set; }
    public bool Hidden { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public IEnumerable<Guid> ParentFeatureIds()
    {
        foreach (var i in Inputs) if (i.Kind == InputKind.Feature) yield return i.Id;
    }
}

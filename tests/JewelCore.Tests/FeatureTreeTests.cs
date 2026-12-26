using System;
using System.Linq;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.History;
using RhinoJewelry.Core.Settings;
using Xunit;

namespace RhinoJewelry.Tests;

public class FeatureTreeTests
{
    private static FeatureRecord F(string type, string name, params Guid[] parents)
    {
        var f = new FeatureRecord { Type = type, Name = name };
        foreach (var p in parents) f.Inputs.Add(FeatureInput.FromFeature(p, "parent"));
        return f;
    }

    private static (FeatureTree t, FeatureRecord rail, FeatureRecord gem, FeatureRecord head, FeatureRecord cutter, FeatureRecord shank) Ring()
    {
        var t = new FeatureTree();
        var rail = t.Add(F(FeatureTypes.FingerRail, "Rail"));
        var gem = t.Add(F(FeatureTypes.Gem, "Centre stone", rail.Id));
        var head = t.Add(F(FeatureTypes.Head, "Head", gem.Id));
        var cutter = t.Add(F(FeatureTypes.Cutter, "Cutter", gem.Id));
        var shank = t.Add(F(FeatureTypes.Shank, "Shank", rail.Id));
        return (t, rail, gem, head, cutter, shank);
    }

    [Fact]
    public void EditingTheRailRebuildsEverythingInOrder()
    {
        var (t, rail, gem, head, cutter, shank) = Ring();
        var plan = t.RebuildPlan(new[] { rail.Id }).Select(f => f.Id).ToList();
        Assert.Equal(5, plan.Count);
        Assert.Equal(rail.Id, plan[0]);
        Assert.True(plan.IndexOf(gem.Id) < plan.IndexOf(head.Id));
        Assert.True(plan.IndexOf(gem.Id) < plan.IndexOf(cutter.Id));
    }

    [Fact]
    public void EditingTheGemLeavesTheShankAlone()
    {
        var (t, _, gem, _, _, shank) = Ring();
        var plan = t.RebuildPlan(new[] { gem.Id });
        Assert.DoesNotContain(plan, f => f.Id == shank.Id);
        Assert.Equal(3, plan.Count);
    }

    [Fact]
    public void FrozenFeatureStopsTheRebuild()
    {
        var (t, rail, gem, head, _, _) = Ring();
        t.Freeze(gem.Id, "moved by hand");
        var plan = t.RebuildPlan(new[] { rail.Id });
        Assert.DoesNotContain(plan, f => f.Id == gem.Id || f.Id == head.Id);
    }

    [Fact]
    public void UnknownParentIsRejected() =>
        Assert.Throws<InvalidOperationException>(() => new FeatureTree().Add(F("Gem", "x", Guid.NewGuid())));

    [Fact]
    public void RemovingAParentFailsItsChildren()
    {
        var (t, _, gem, head, _, _) = Ring();
        t.Remove(gem.Id);
        Assert.Equal(FeatureState.Failed, head.State);
        Assert.Empty(head.ParentFeatureIds());
    }

    [Fact]
    public void TreeAndSettingsSurviveASaveAndLoad()
    {
        var (t, _, gem, _, _, _) = Ring();
        gem.SettingsJson = FeatureTree.SerializeSettings(new GemSettings { Cut = GemCut.Pear, Length = 9, Width = 6 });
        var objectId = Guid.NewGuid();
        gem.Outputs.Add(new FeatureOutput { ObjectId = objectId, Role = "gem" });

        var loaded = FeatureTree.FromJson(t.ToJson());
        Assert.Equal(5, loaded.Features.Count);
        var g2 = loaded.FindByOutput(objectId);
        Assert.NotNull(g2);
        var s = FeatureTree.GetSettings<GemSettings>(g2!);
        Assert.Equal(GemCut.Pear, s.Cut);
        Assert.Equal(9, s.Length);
        Assert.Contains("\"Pear\"", gem.SettingsJson); // enums are saved by name, not number
    }

    [Fact]
    public void CaratModeSizesTheStone()
    {
        var s = new GemSettings { Cut = GemCut.Round, SizeMode = GemSizeMode.Carats, Carats = 0.5 };
        var spec = s.ToSpec();
        Assert.InRange(spec.Length, 4.9, 5.4); // 0.50 ct round is about 5.1 to 5.2 mm
    }
}

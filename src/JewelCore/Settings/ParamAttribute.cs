using System;

namespace RhinoJewelry.Core.Settings;

/// <summary>Marks a settings property as a field in a builder panel.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ParamAttribute : Attribute
{
    public ParamAttribute(string label) { Label = label; }
    public string Label { get; }
    public double Min { get; set; } = double.MinValue;
    public double Max { get; set; } = double.MaxValue;
    public double Step { get; set; } = 0.1;
    public int Decimals { get; set; } = 2;
    public string Unit { get; set; } = "";
    public string Group { get; set; } = "";
}

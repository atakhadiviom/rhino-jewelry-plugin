using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Eto.Drawing;
using Eto.Forms;
using Rhino;
using RhinoJewelry.Core.Gems;
using RhinoJewelry.Core.Settings;
using RhinoJewelry.Engine;

namespace RhinoJewelry.UI;

/// <summary>
/// A builder's settings panel, laid out from the settings class's [Param] fields.
/// Every change recomputes the part and shows it in the viewports before anything is added to the model.
/// </summary>
internal sealed class BuilderDialog : Dialog<bool>
{
    private readonly BuilderSettings _settings;
    private readonly Func<BuilderSettings, FeatureResult> _preview;
    private readonly RhinoDoc _doc;
    private readonly PreviewConduit _conduit = new();
    private readonly Label _status = new() { TextColor = Colors.Gray, Wrap = WrapMode.Word };
    private readonly UITimer _debounce = new() { Interval = 0.12 };

    public BuilderDialog(RhinoDoc doc, string title, BuilderSettings settings, Func<BuilderSettings, FeatureResult> preview, string okText)
    {
        _doc = doc;
        _settings = settings;
        _preview = preview;
        Title = title;
        Padding = new Padding(10);
        Resizable = true;
        MinimumSize = new Size(340, 200);

        var layout = new DynamicLayout { Spacing = new Size(6, 6) };
        foreach (var group in Fields().GroupBy(f => f.attr.Group))
        {
            var table = new DynamicLayout { Spacing = new Size(6, 4) };
            foreach (var (prop, attr) in group)
                table.AddRow(new Label { Text = Label(attr), VerticalAlignment = VerticalAlignment.Center }, MakeEditor(prop, attr));
            if (string.IsNullOrEmpty(group.Key)) layout.Add(table);
            else layout.Add(new GroupBox { Text = group.Key, Content = table, Padding = new Padding(6) });
        }
        layout.Add(_status);

        var ok = new Button { Text = okText };
        ok.Click += (_, _) => Close(true);
        var cancel = new Button { Text = "Cancel" };
        cancel.Click += (_, _) => Close(false);
        var saveDefault = new Button { Text = "Save as my default" };
        saveDefault.Click += (_, _) =>
        {
            Presets.SaveDefault(_settings);
            _status.Text = "Saved. New builds of this kind start from these values.";
        };
        DefaultButton = ok;
        AbortButton = cancel;
        layout.AddSeparateRow(saveDefault, null, cancel, ok);
        Content = layout;

        _debounce.Elapsed += (_, _) => { _debounce.Stop(); RunPreview(); };
        Shown += (_, _) => { _conduit.Enabled = true; RunPreview(); };
        Closed += (_, _) => { _debounce.Stop(); _conduit.Enabled = false; _conduit.Clear(); _doc.Views.Redraw(); };
    }

    private static string Label(ParamAttribute a) => string.IsNullOrEmpty(a.Unit) ? a.Label : $"{a.Label} ({a.Unit})";

    private IEnumerable<(PropertyInfo prop, ParamAttribute attr)> Fields() =>
        _settings.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => (p, p.GetCustomAttribute<ParamAttribute>()))
            .Where(x => x.Item2 != null && x.p.CanWrite)
            .Select(x => (x.p, x.Item2!));

    private Control MakeEditor(PropertyInfo prop, ParamAttribute attr)
    {
        var type = prop.PropertyType;
        if (type.IsEnum)
        {
            var dd = new DropDown();
            var names = Enum.GetNames(type);
            foreach (var n in names) dd.Items.Add(Spaced(n));
            dd.SelectedIndex = Array.IndexOf(names, prop.GetValue(_settings)!.ToString());
            dd.SelectedIndexChanged += (_, _) =>
            {
                if (dd.SelectedIndex >= 0) Set(prop, Enum.Parse(type, names[dd.SelectedIndex]));
            };
            return dd;
        }
        if (type == typeof(string) && prop.Name == "Material")
        {
            var dd = new DropDown();
            var ids = GemMaterials.All.Select(m => m.Id).ToList();
            foreach (var m in GemMaterials.All) dd.Items.Add(m.Name);
            dd.SelectedIndex = Math.Max(0, ids.IndexOf((string)prop.GetValue(_settings)!));
            dd.SelectedIndexChanged += (_, _) => { if (dd.SelectedIndex >= 0) Set(prop, ids[dd.SelectedIndex]); };
            return dd;
        }
        if (type == typeof(string))
        {
            var tb = new TextBox { Text = (string?)prop.GetValue(_settings) ?? "" };
            tb.TextChanged += (_, _) => Set(prop, tb.Text);
            return tb;
        }
        if (type == typeof(bool))
        {
            var cb = new CheckBox { Checked = (bool)prop.GetValue(_settings)! };
            cb.CheckedChanged += (_, _) => Set(prop, cb.Checked == true);
            return cb;
        }
        if (type == typeof(double) || type == typeof(int))
        {
            bool isInt = type == typeof(int);
            var ns = new NumericStepper
            {
                MinValue = attr.Min,
                MaxValue = attr.Max,
                Increment = isInt ? 1 : attr.Step,
                DecimalPlaces = isInt ? 0 : attr.Decimals,
                Value = System.Convert.ToDouble(prop.GetValue(_settings)),
                Width = 90,
            };
            ns.ValueChanged += (_, _) => Set(prop, isInt ? (object)(int)Math.Round(ns.Value) : ns.Value);
            return ns;
        }
        return new Label { Text = "(not editable here)" };
    }

    private static string Spaced(string name) =>
        string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) && !char.IsUpper(name[i - 1]) ? " " + char.ToLowerInvariant(c) : c.ToString()));

    private void Set(PropertyInfo prop, object value)
    {
        prop.SetValue(_settings, value);
        _debounce.Stop();
        _debounce.Start();
    }

    private void RunPreview()
    {
        try
        {
            var result = _preview(_settings);
            _conduit.SetItems(result.Parts.Select(p => p.Geometry));
            _status.Text = Summary.Of(result);
            _status.TextColor = Colors.Gray;
        }
        catch (Exception ex)
        {
            _conduit.Clear();
            _status.Text = "Can't build with these values: " + ex.Message;
            _status.TextColor = Colors.IndianRed;
        }
        _doc.Views.Redraw();
    }
}

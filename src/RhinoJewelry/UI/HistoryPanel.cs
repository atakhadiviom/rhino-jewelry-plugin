using System;
using System.Linq;
using System.Runtime.InteropServices;
using Eto.Drawing;
using Eto.Forms;
using Rhino;
using RhinoJewelry.Core.History;
using RhinoJewelry.Engine;

namespace RhinoJewelry.UI;

/// <summary>The build history: every builder used in this model, newest first, with tools to edit or rebuild it.</summary>
[Guid("8E5B2C47-1F3A-4D96-B7E0-5A9C2D61F4B3")]
public sealed class HistoryPanel : Panel
{
    public static Guid PanelId => typeof(HistoryPanel).GUID;

    private sealed class Row
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public string Kind { get; init; } = "";
        public string State { get; init; } = "";
        public string Parts { get; init; } = "";
        public string Note { get; init; } = "";
    }

    private readonly GridView _grid;
    private readonly uint _docSerial;

    public HistoryPanel(uint documentSerialNumber)
    {
        _docSerial = documentSerialNumber;
        Padding = new Padding(6);
        _grid = new GridView { AllowMultipleSelection = false, ShowHeader = true };
        _grid.Columns.Add(Column("Name", r => r.Name, 140));
        _grid.Columns.Add(Column("Builder", r => r.Kind, 80));
        _grid.Columns.Add(Column("State", r => r.State, 60));
        _grid.Columns.Add(Column("Parts", r => r.Parts, 45));
        _grid.Columns.Add(Column("Note", r => r.Note, 160));
        _grid.SelectionChanged += (_, _) => SelectParts();
        _grid.CellDoubleClick += (_, _) => Run("Edit");

        var buttons = new StackLayout
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            Items =
            {
                Action("Edit", "Edit"), Action("Rename", "Rename"), Action("Hide/show", "Toggle"),
                Action("Rebuild", "Rebuild"), Action("Break history", "Break"), Action("Relink", "Relink"),
                Action("Delete", "Delete"),
            },
        };
        Content = new StackLayout
        {
            Spacing = 6,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Items = { new StackLayoutItem(_grid, true), buttons },
        };

        BuildEngine.AnyTreeChanged += (_, _) => RhinoApp.InvokeOnUiThread((Action)Refresh);
        Shown += (_, _) => Refresh();
        Refresh();
    }

    private static GridColumn Column(string header, Func<Row, string> get, int width) => new()
    {
        HeaderText = header,
        Width = width,
        DataCell = new TextBoxCell { Binding = Binding.Delegate<Row, string>(get) },
    };

    private Button Action(string text, string verb)
    {
        var b = new Button { Text = text };
        b.Click += (_, _) => Run(verb);
        return b;
    }

    private RhinoDoc? Doc => RhinoDoc.FromRuntimeSerialNumber(_docSerial) ?? RhinoDoc.ActiveDoc;

    private void Refresh()
    {
        var doc = Doc;
        if (doc == null) { _grid.DataStore = Array.Empty<Row>(); return; }
        var tree = BuildEngine.For(doc).Tree;
        _grid.DataStore = tree.Features.Reverse().Select(f => new Row
        {
            Id = f.Id,
            Name = f.Hidden ? f.Name + " (hidden)" : f.Name,
            Kind = f.Type,
            State = f.State switch { FeatureState.Live => "Live", FeatureState.Frozen => "Broken", _ => "Failed" },
            Parts = f.Outputs.Count.ToString(),
            Note = f.Error ?? "",
        }).ToList();
    }

    private Row? Selected => _grid.SelectedItem as Row;

    private void SelectParts()
    {
        var doc = Doc;
        if (doc == null || Selected is not Row row) return;
        var f = BuildEngine.For(doc).Tree.Get(row.Id);
        if (f == null) return;
        doc.Objects.UnselectAll();
        foreach (var o in f.Outputs) doc.Objects.Select(o.ObjectId, true);
        doc.Views.Redraw();
    }

    private void Run(string verb)
    {
        if (Selected is not Row row) return;
        RhinoApp.RunScript($"!_JwFeature {verb} {row.Id}", false);
    }
}

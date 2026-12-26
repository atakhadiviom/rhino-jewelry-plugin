using System;
using System.Runtime.InteropServices;
using Eto.Drawing;
using Eto.Forms;
using Rhino;

namespace RhinoJewelry.UI;

/// <summary>
/// The tool strip: one tab per group of builders, laid out like a ribbon, with the edit and history tools on top.
/// </summary>
[Guid("3C1D7E2A-6B54-4F0E-9A43-2E7C9B51D0A8")]
public sealed class StudioPanel : Panel
{
    public static Guid PanelId => typeof(StudioPanel).GUID;

    public StudioPanel(uint documentSerialNumber)
    {
        Padding = new Padding(6);
        var tabs = new TabControl();
        tabs.Pages.Add(Page("Ring",
            Tool("Finger rail", "Circle for the finger size the ring is built on", Icons.FingerRail(), "JwFingerRail"),
            Tool("Shank", "Band swept around the finger rail from a cross-section", Icons.Shank(), "JwShank")));
        tabs.Pages.Add(Page("Stones",
            Tool("Stone", "A stone from the cut library, by mm or carats, on the rail or at a point", Icons.Gem(), "JwGem"),
            Tool("Pavé", "Fill a surface with stones, with beads between them", Icons.Pave(), "JwPave")));
        tabs.Pages.Add(Page("Settings",
            Tool("Prong head", "Prongs and gallery rails around picked stones", Icons.Head(), "JwHead")));
        tabs.Pages.Add(Page("Cutters",
            Tool("Stone seats", "Seat and hole cutters under picked stones", Icons.Cutter(), "JwCutter")));
        tabs.Pages.Add(Page("Production",
            Tool("Weight", "Metal weight of picked solids, and stone totals", Icons.Weight(), "JwWeight"),
            Tool("Rebuild all", "Recompute every part from its settings", Icons.Rebuild(), "JwRebuildAll")));

        var top = new StackLayout
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            Items =
            {
                Tool("Edit", "Reopen the builder of a picked part", Icons.Edit(), "JwEdit"),
                Tool("History", "Show the build history", Icons.History(), "JwHistory"),
            },
        };
        Content = new StackLayout
        {
            Spacing = 6,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Items = { top, new StackLayoutItem(tabs, true) },
        };
    }

    private static TabPage Page(string title, params Control[] tools)
    {
        var row = new StackLayout { Orientation = Orientation.Horizontal, Spacing = 4, Padding = new Padding(4) };
        foreach (var t in tools) row.Items.Add(t);
        return new TabPage { Text = title, Content = row };
    }

    private static Button Tool(string text, string tip, Image icon, string command)
    {
        var b = new Button { Text = text, ToolTip = tip, Image = icon, ImagePosition = ButtonImagePosition.Above, MinimumSize = new Size(72, 56) };
        b.Click += (_, _) => RhinoApp.RunScript("!_" + command, false);
        return b;
    }
}

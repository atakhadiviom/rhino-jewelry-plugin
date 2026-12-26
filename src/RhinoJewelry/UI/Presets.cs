using System;
using System.IO;
using RhinoJewelry.Core.History;
using RhinoJewelry.Core.Settings;

namespace RhinoJewelry.UI;

/// <summary>Per-builder default settings the user saves from a builder panel ("Save as my default").</summary>
internal static class Presets
{
    private static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RhinoJewelry", "defaults");

    private static string FileFor(string featureType) => Path.Combine(Folder, featureType + ".json");

    public static T LoadDefault<T>() where T : BuilderSettings, new()
    {
        var t = new T();
        try
        {
            var path = FileFor(t.FeatureType);
            if (File.Exists(path)) return (T)FeatureTree.DeserializeSettings(t.FeatureType, File.ReadAllText(path));
        }
        catch (Exception) { /* a broken default falls back to the built-in values */ }
        return t;
    }

    public static void SaveDefault(BuilderSettings s)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FileFor(s.FeatureType), FeatureTree.SerializeSettings(s));
    }
}

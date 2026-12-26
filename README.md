# Rhino Jewelry Tools (working name)

Parametric jewelry design for **Rhino 8**: you pick a builder, tune it with a live preview, accept it, and can reopen it
from the build history at any time. Changing a parent (the finger size, a stone) rebuilds everything that hangs off it.

The working pattern follows what jewelers know from dedicated jewelry CAD (tabbed tool groups, builder panels, a history
list), but the code, names, icons and libraries here are this project's own.

> Status: **0.1.0, first working version (phase 1 of the build plan).** The geometry core is unit tested.
> The Rhino side compiles against RhinoCommon 8 but has **not yet been run inside Rhino**, so expect rough edges on first launch.

## Install

Download the files from the repository's **Releases** page. Each push to `main` also leaves the same files under
**Actions**, in that run's *Artifacts*. Close Rhino before you install.

### Option 1: Setup .exe (Windows, easiest)

1. Download `RhinoJewelryTools-<version>-Setup.exe` and double-click it.
2. Windows may show "Windows protected your PC", because the installer isn't code-signed yet. Choose **More info**,
   then **Run anyway**.
3. Click through the setup. It needs no administrator rights, and it removes any older version first.
4. Start Rhino 8, set the model units to **millimetres**, and type `JwStudio` to open the tool panel and the build history.

The installer puts the plugin in Rhino 8's own package folder for your Windows user
(`%APPDATA%\McNeel\Rhinoceros\packages\8.0\rhino-jewelry-tools`), the same place Rhino's Package Manager uses, so
Rhino loads it on every start. To remove it, use **Settings > Apps > Installed apps > Rhino Jewelry Tools > Uninstall**.

### Option 2: Rhino package (.yak, Windows or Mac)

Close Rhino, then run Rhino's package tool on the downloaded file. On Windows:

```
"C:\Program Files\Rhino 8\System\Yak.exe" install C:\path\to\rhino-jewelry-tools-<version>-rh8_0-any.yak
```

On a Mac the tool is at `/Applications/Rhino 8.app/Contents/Resources/bin/yak`. Start Rhino 8 and type `JwStudio`.

### Option 3: Plain plugin file (.rhp)

1. Unzip `RhinoJewelry-<version>-rhino8.zip`.
2. Drag `RhinoJewelry.rhp` onto an open Rhino 8 window, or run `PluginManager`, choose **Install…** and pick the file.
   On Windows, if Rhino refuses it, right-click the file, choose **Properties**, tick **Unblock**, and try again.
3. Type `JwStudio`.

Use only one option at a time, so Rhino doesn't load two copies.

The plugin needs Rhino 8 running on .NET 7 or later, which is the default on Windows and Mac. If you switched Rhino to the
.NET Framework runtime (`SetDotNetRuntime`), switch it back.

## What works today

| Tab | Tool | Command | What it makes |
|---|---|---|---|
| Ring | Finger rail | `JwFingerRail` | Finger-size circle in the Front (XZ) plane. US, UK letters, EU (circumference) or a typed diameter. |
| Ring | Shank | `JwShank` | Band swept around a picked rail (or a typed size): width and thickness at top and bottom, five profiles (flat, comfort fit, D-shape, round, knife edge), optional opening at the top for a head. Lofted as a NURBS solid, with a mesh fallback. |
| Stones | Stone | `JwGem` | Stone from the built-in cut library (round, oval, cushion, princess, emerald, pear, marquise, heart, baguette, trillion), sized by mm or by carats in six materials. Sits on a picked rail at an angle and height, or at a picked point facing the view's construction plane. |
| Stones | Pavé | `JwPave` | Fills a picked surface or face with round stones on a hexagonal layout, keeping a gap between stones and to the edge, and adds beads between each three neighbouring stones. |
| Settings | Prong head | `JwHead` | Prongs (2 to 12, any rotation, overlap, tip height, tapered basket) and up to three gallery rails around picked stones, single or pavé. |
| Cutters | Stone seats | `JwCutter` | Seat cutters for picked stones: straight walls above the girdle, a pavilion seat and a through-hole, ready for `BooleanDifference`. |
| Production | Weight | `JwWeight` | Metal weight of picked solids in 14 metals (grams and pennyweights), plus stone count and total carats. |
| Production | Rebuild all | `JwRebuildAll` | Recomputes every step from its settings. |

**Build history (`JwHistory`).** Every builder call is a step with its settings saved as JSON. The whole tree is stored
inside the .3dm file, and each part also carries its step id, role and settings as object user text, so parts stay
identifiable even in files opened without the plugin. In the panel you can edit (or double-click), rename, hide, rebuild,
break history, relink and delete a step. Editing a step rebuilds it and everything downstream, keeping object ids stable.

**Hand edits.** If you move or reshape a part with plain Rhino tools, its step is marked *Broken* and is no longer
rebuilt, so your edit is kept. *Relink* puts it back under its settings (and replaces the hand edit).

**Defaults.** Each builder panel has *Save as my default*; new builds of that kind start from your saved values.

## Known gaps in 0.1.0

- Not yet run inside Rhino: panel layout, live preview and the history panel need a first hands-on check.
- The Setup .exe is built by GitHub on Windows but hasn't been run on a PC with Rhino yet.
- No viewport drag handles yet; values are typed or stepped in the builder panel.
- Undo restores parts, but the build tree itself is not on Rhino's undo stack yet.
- Only round stones in pavé; no stone relax or mixed sizes yet.
- Gems are simplified faceted solids, good for layout, cutters and weight, not yet for photoreal rendering.
- Finger size formulas (US and UK) are the common approximations; check against your own mandrel before production.
- Imported files bring parts in as plain geometry without their history.

## Next (from the build plan)

Viewport handles on the builders, shank sections edited one by one, bezel and halo builders, stones on a curve, stone
relax for pavé, undo for the build tree, rendering materials per layer, and a job sheet.

## Project layout

```
src/JewelCore/        Geometry and data logic with no Rhino dependency (sizes, cuts, shanks, heads, pavé, cutters, build tree)
src/RhinoJewelry/     The Rhino 8 plugin: commands, build engine, panels, builder dialogs, icons
tests/JewelCore.Tests xUnit tests for the core (run anywhere with the .NET 8 SDK)
tools/                Packaging script and the icon generator
installer/            Inno Setup script for the Windows Setup .exe
```

Build and test with the .NET 8 SDK on any OS:

```
dotnet test tests/JewelCore.Tests/JewelCore.Tests.csproj
dotnet build src/RhinoJewelry/RhinoJewelry.csproj -c Release
python3 tools/package.py src/RhinoJewelry/bin/Release/net7.0 0.1.0 dist
```

Every push to `main` is tested, built and packaged by GitHub Actions (files under the run's *Artifacts*). Publishing a
release on GitHub with a tag such as `v0.1.1` runs the same build and attaches the .yak and .zip to that release.

## Licence

Copyright © 2026 Ata. All rights reserved. The code is public to read, but no licence to copy, change or redistribute it is granted.

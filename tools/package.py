"""Packages a built RhinoJewelry.rhp into a Rhino package-manager (.yak) file and a plain zip.

Usage: python3 tools/package.py <build-output-dir> <version> <dist-dir>
A .yak file is a zip with a manifest.yml at its root; Rhino's package manager installs it.
"""
import os
import sys
import zipfile

build_dir, version, dist = sys.argv[1], sys.argv[2].lstrip("v"), sys.argv[3]
rhp = os.path.join(build_dir, "RhinoJewelry.rhp")
if not os.path.isfile(rhp):
    sys.exit(f"missing {rhp}; build the plugin first")
os.makedirs(dist, exist_ok=True)

manifest = f"""---
name: rhino-jewelry-tools
version: {version}
authors:
- Ata
description: >
  Parametric jewelry builders for Rhino 8 - finger rails, shanks, stones, prong heads,
  pave and stone seats, with an editable build history.
url: https://github.com/atakhadiviom/rhino-jewelry-plugin
keywords:
- jewelry
- rings
- gems
- pave
"""

files = ["RhinoJewelry.rhp", "RhinoJewelry.deps.json"]
yak = os.path.join(dist, f"rhino-jewelry-tools-{version}-rh8_0-any.yak")
with zipfile.ZipFile(yak, "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr("manifest.yml", manifest)
    for f in files:
        p = os.path.join(build_dir, f)
        if os.path.isfile(p):
            z.write(p, f)

# Unpacked copy of the package for the Windows installer, laid out the way Rhino's package manager installs it.
stage = os.path.join(dist, "stage")
os.makedirs(stage, exist_ok=True)
with open(os.path.join(stage, "manifest.yml"), "w", newline="\n") as m:
    m.write(manifest)
for f in files:
    p = os.path.join(build_dir, f)
    if os.path.isfile(p):
        with open(p, "rb") as src, open(os.path.join(stage, f), "wb") as dst:
            dst.write(src.read())

plain = os.path.join(dist, f"RhinoJewelry-{version}-rhino8.zip")
with zipfile.ZipFile(plain, "w", zipfile.ZIP_DEFLATED) as z:
    z.write(rhp, "RhinoJewelry.rhp")
print(yak)
print(plain)

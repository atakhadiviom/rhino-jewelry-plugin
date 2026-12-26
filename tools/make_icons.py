"""Draws the plugin's own panel icons (original artwork) and saves them as .ico files."""
import sys
from PIL import Image, ImageDraw

def gem_icon(size):
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    s = size / 32.0
    teal = (24, 160, 170, 255)
    dark = (12, 70, 80, 255)
    crown = [(6*s, 12*s), (11*s, 6*s), (21*s, 6*s), (26*s, 12*s)]
    pav = [(6*s, 12*s), (26*s, 12*s), (16*s, 27*s)]
    d.polygon(crown, fill=(120, 220, 225, 255), outline=dark)
    d.polygon(pav, fill=teal, outline=dark)
    d.line([(11*s, 12*s), (16*s, 27*s), (21*s, 12*s)], fill=dark, width=max(1, int(s)))
    d.line([(11*s, 6*s), (14*s, 12*s), (18*s, 12*s), (21*s, 6*s)], fill=dark, width=max(1, int(s)))
    return im

def history_icon(size):
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    s = size / 32.0
    dark = (40, 50, 60, 255)
    gold = (215, 170, 60, 255)
    for i, y in enumerate((7, 15, 23)):
        d.ellipse([3*s, (y-3)*s, 9*s, (y+3)*s], outline=gold, width=max(1, int(2*s)))
        d.rectangle([12*s, (y-1.5)*s, 29*s, (y+1.5)*s], fill=dark)
    return im

def save(img_fn, path):
    imgs = [img_fn(n) for n in (16, 24, 32, 48, 64)]
    imgs[-1].save(path, sizes=[(i.width, i.height) for i in imgs], append_images=imgs[:-1])

out = sys.argv[1]
save(gem_icon, f"{out}/panel.ico")
save(history_icon, f"{out}/history.ico")
print("icons written")

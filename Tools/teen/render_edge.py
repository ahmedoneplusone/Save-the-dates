# Renders every SVG under a folder to a PNG beside it with Microsoft Edge (headless): transparent, at the SVG's own
# width and height. Then prints a small fingerprint of each PNG (size, total alpha, mean colour) to compare renders.
import json, os, pathlib, re, subprocess, sys, tempfile
from PIL import Image

EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
root = pathlib.Path(sys.argv[1]).resolve()
prof = pathlib.Path(tempfile.gettempdir()) / "alhaq-teen-edge"      # a throwaway Edge profile, outside the project
stats = {}
files = sorted(root.rglob("*.svg"))
for i, svg in enumerate(files):
    text = svg.read_text(encoding="utf-8")
    w = int(re.search(r'width="(\d+)"', text).group(1))
    h = int(re.search(r'height="(\d+)"', text).group(1))
    png = svg.with_suffix(".png")
    if png.exists():
        png.unlink()
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--default-background-color=00000000",
                    f"--window-size={w},{h}", "--force-device-scale-factor=1", f"--user-data-dir={prof}",
                    f"--screenshot={png}", svg.as_uri()], capture_output=True, timeout=90)
    im = Image.open(png).convert("RGBA")
    if im.size != (w, h):
        im = im.crop((0, 0, w, h))
        im.save(png)
    px = im.getdata()
    a = sum(p[3] for p in px) or 1
    mean = [round(sum(p[c] * p[3] for p in px) / a, 1) for c in range(3)]
    rel = svg.relative_to(root).as_posix()[:-4]
    stats[rel] = [w, h, round(a / 255), mean]
    print(i + 1, len(files), rel, im.size, flush=True)
(root / "stats.json").write_text(json.dumps(stats, indent=0), encoding="utf-8")
print("done")

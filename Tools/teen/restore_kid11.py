# Brings back the little kid of 1.1 (the developer's choice after 1.2's teen): copies his pictures from
# Tools/_archive/kid_1.1 over the teen's in Resources/Art and gives each its 1.1 size and pivot in manifest.json.
# The teen's pictures are saved first in Tools/_archive/teen_1.2, so this can be undone by copying them back
# (or by running kit.py again). python restore_kid11.py KID11_MANIFEST.json
import json, os, shutil, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "_Game", "Resources", "Art")
OLD = os.path.join(ROOT, "Tools", "_archive", "kid_1.1")
KEEP = os.path.join(ROOT, "Tools", "_archive", "teen_1.2")
entries = json.load(open(sys.argv[1], encoding="utf-8"))
entries["shop/parts/thobe_pouch.png"] = {"width": 362, "height": 186, "pxPerUnit": 4, "pivot": {"x": 181, "y": 90}}

copied = saved = 0
for dirpath, _, files in os.walk(OLD):
    for f in files:
        if not f.endswith(".png"): continue
        src = os.path.join(dirpath, f)
        rel = os.path.relpath(src, OLD).replace("\\", "/")
        dst = os.path.join(ART, rel)
        if os.path.exists(dst):
            keep = os.path.join(KEEP, rel)
            if not os.path.exists(keep):
                os.makedirs(os.path.dirname(keep), exist_ok=True)
                shutil.copy2(dst, keep)
                saved += 1
        shutil.copy2(src, dst)
        copied += 1
# the teen-only layers stay in Resources (the game no longer loads them); keep a copy with the rest
for f in os.listdir(os.path.join(ART, "shop", "parts")):
    if f.endswith(".png") and (f.startswith("arm_hem_") or f == "scarf.png"):
        keep = os.path.join(KEEP, "shop", "parts", f)
        if not os.path.exists(keep):
            os.makedirs(os.path.dirname(keep), exist_ok=True)
            shutil.copy2(os.path.join(ART, "shop", "parts", f), keep)
            saved += 1

mf = os.path.join(ART, "manifest.json")
shutil.copy2(mf, os.path.join(KEEP, "manifest_teen.json"))
man = json.load(open(mf, encoding="utf-8"))
changed, missing = 0, []
by_file = {e.get("file"): e for e in man}
for file, v in entries.items():
    if not os.path.exists(os.path.join(OLD, file.replace("/", os.sep))): continue
    e = by_file.get(file)
    if e is None:
        missing.append(file); continue
    e["width"], e["height"], e["pxPerUnit"], e["pivot"] = v["width"], v["height"], v["pxPerUnit"], v["pivot"]
    e["notes"] = "The little kid of 1.1, restored after 1.2's teen (Tools/teen/restore_kid11.py)."
    changed += 1
json.dump(man, open(mf, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
print(f"copied {copied} pictures, saved {saved} of the teen's, manifest entries set {changed}, not in manifest: {missing}")

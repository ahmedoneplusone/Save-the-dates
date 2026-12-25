# Puts the teen kid's art into the project: keeps a copy of the 1.1 kid art in Tools/_archive/kid_1.1 (once), copies
# the new PNGs into Resources/Art and sets each one's size and pivot in manifest.json (new entries are added).
#   python install_teen.py                 the dress-up kit (out/, from kit.py)
#   python install_teen.py out_bust bust   the eating loader's close-up (out_bust/, from bust.py)
import json, os, re, shutil, sys

HERE = os.path.dirname(os.path.abspath(__file__))          # Tools/teen
SRC = os.path.join(HERE, sys.argv[1] if len(sys.argv) > 1 else "out")    # python kit.py out; python render_edge.py out
NOTES = {
    "kit": "Update 1.2: the teen kid, a dress-up layer on the shared canvas.",
    "bust": "Update 1.2: the eating loader's close-up (Tools/teen/bust.py), placed and posed by KidBust.",
}
NOTE = NOTES[sys.argv[2] if len(sys.argv) > 2 else "kit"]
PROJ = os.path.dirname(os.path.dirname(HERE))
ART = os.path.join(PROJ, "Assets", "_Game", "Resources", "Art")
ARCH = os.path.join(PROJ, "Tools", "_archive", "kid_1.1")
specs = json.load(open(os.path.join(SRC, "specs.json"), encoding="utf-8"))
man_path = os.path.join(ART, "manifest.json")
text = open(man_path, encoding="utf-8").read()

def entry_span(text, file):
    i = text.find(f'"file": "{file}"')
    if i < 0:
        return None
    s = text.rfind("\n {", 0, i) + 1
    depth = 0
    for j in range(s, len(text)):
        if text[j] == "{":
            depth += 1
        elif text[j] == "}":
            depth -= 1
            if depth == 0:
                return s, j + 1
    return None

archived = copied = changed = added = 0
first_install = not os.path.isdir(ARCH)            # the 1.1 art is archived once, by the first teen install
for sp in specs:
    rel, w, h, px, py = sp["file"], sp["width"], sp["height"], sp["pivot"]["x"], sp["pivot"]["y"]
    dst = os.path.join(ART, *rel.split("/"))
    old_copy = os.path.join(ARCH, *rel.split("/"))
    if first_install and os.path.exists(dst):
        os.makedirs(os.path.dirname(old_copy), exist_ok=True)
        shutil.copy2(dst, old_copy)
        archived += 1
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    shutil.copyfile(os.path.join(SRC, *rel.split("/")), dst)
    copied += 1
    span = entry_span(text, rel)
    if span:
        s, e = span
        b = text[s:e]
        b2 = re.sub(r'("width":\s*)[\d.]+', lambda m: m.group(1) + str(w), b, count=1)
        b2 = re.sub(r'("height":\s*)[\d.]+', lambda m: m.group(1) + str(h), b2, count=1)
        b2 = re.sub(r'("pivot":\s*\{\s*"x":\s*)[\d.]+(,\s*"y":\s*)[\d.]+', lambda m: f"{m.group(1)}{px}{m.group(2)}{py}", b2, count=1)
        if b2 != b:
            text = text[:s] + b2 + text[e:]
            changed += 1
    else:
        name = rel[:-4]
        entry = (' {\n  "name": "%s",\n  "file": "%s",\n  "category": "%s",\n  "width": %d,\n  "height": %d,\n  "pxPerUnit": 4,\n'
                 '  "pivot": { "x": %d, "y": %d },\n  "notes": "%s"\n }'
                 % (name, rel, rel.split("/")[0], w, h, px, py, NOTE))
        k = text.rstrip().rfind("]")
        text = text[:k].rstrip() + ",\n" + entry + "\n\n]\n"
        added += 1
json.loads(text)          # still valid JSON
with open(man_path, "w", encoding="utf-8", newline="\n") as fh:
    fh.write(text)
print(f"archived {archived}, copied {copied}, manifest entries changed {changed}, added {added}")

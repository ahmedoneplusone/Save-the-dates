# The lines whose recordings sound older than the rest (11 November): the same words and spellings as before, to be
# recorded again from ref_small.wav (his highest, most little-kid takes joined together). Writes lines_small.json.
import json
want = ["t2_4", "t2_5", "t3_3", "t3_7", "lose_1", "lose_2", "nv_ohhh", "kick_3", "golden", "t2_3", "t3_2", "t3_6"]
src = {}
for f in ("lines2.json", "lines_kick.json", "lines_fix2.json"):
    try:
        for L in json.load(open(f, encoding="utf-8")): src[L["id"]] = L
    except Exception as e: print("skip", f, e)
out = []
for i in want:
    if i in src:
        L = dict(src[i]); L["tts"] = L["tts"][:2]; out.append(L)
    else: print("missing", i)
for L in json.load(open("lines_name.json", encoding="utf-8")):
    if L["id"] == "name_2": L = dict(L); L["tts"] = [L["tts"][1], L["tts"][2]]; out.append(L)
out.append({"id": "t1_3", "clip": "voice_t1_3", "text": "حلو!", "tts": ["حِلُو!", "حِلو!", "حِيلُو!"], "style": "excited"})
json.dump(out, open("lines_small.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(out), "lines:", " ".join(L["id"] for L in out))

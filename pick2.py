# Picks the best take per line from judge2's report, for the 10-year-old voice: the expected sounds must be there
# (phoneme check, with bonuses for the Najdi ones), Whisper should read the right word, the length must be sane and the
# pitch should sit in a boy's range (a 10-year-old shouting is roughly 250-450 Hz; above ~500 turns shrill).
# python pick2.py out\report_kid10_A.csv out\picks_kid10_A.json  -> also writes a readable table next to the json
import csv, json, re, sys
from collections import defaultdict

rows = list(csv.DictReader(open(sys.argv[1], encoding="utf-8-sig")))
OUT = sys.argv[2]
SPEC = {   # required phoneme regex, preferred Najdi sounds, max length (s)
    "t1_1": (r"s.*l", [], 1.4), "t1_2": (r"k.*f", [], 1.2), "t1_3": (r"l", ["ħ"], 1.0), "t1_4": (r"k", ["ð"], 1.4),
    "t2_2": (r"w.*(j|i)", ["ɡ"], 1.3), "t2_3": (r"ʃ.*(f|t)", ["ɪ", "i"], 1.0), "t2_4": (r"r.*l", ["dʒ"], 1.4),
    "t3_1": (r"s.*t", ["ħ"], 1.5), "t3_2": (r"s.*t.*r|s.*r", [], 1.4), "t3_3": (r"x|t.*r", ["x"], 1.4),
    "t3_4": (r"ʃ", ["ð"], 1.4), "t3_5": (r"m", ["j"], 1.0), "t3_6": (r"ʃ.*s|s.*w", [], 1.6), "t3_7": (r"b.*l|t.*l", ["ħ"], 2.4),
    "win_1": (r"f.*(z|s)", ["u", "ʊ"], 1.0),     # فُزت, fuzt (the player's correction)
    "win_3": (r"s", ["j"], 1.2), "lose_1": (r"l", [], 1.4), "lose_2": (r"n.*z|n", ["ʕ"], 1.2),
    "lose_3": (r"x", [], 1.0), "lose_4": (r"t.*m|m.*r", [], 1.2), "kick_2": (r"l", ["j"], 0.9), "kick_3": (r"x", ["ð"], 0.8),
    "golden": (r"s.*l.*m", ["ð"], 3.0),
    "t2_1": (r"w", [], 1.6), "t2_5": (r"h", [], 1.6), "nv_wooo": (r"w|u", [], 1.6), "win_2": (r"h", [], 1.4),
    "nv_ohhh": (r"o|ʊ|u", [], 1.6), "kick_1": (r"h", [], 0.7), "nv_gasp": (r"h|a", [], 0.8), "yum": (r"m", [], 1.4),
}
by = defaultdict(list)
for r in rows:
    lid = r["line"]; ph = r["phon"].replace(" ", ""); phs = r["phon"]
    req, pref, mx = SPEC.get(lid, (r".", [], 2.0))
    dur, f0, sim = float(r["dur"]), float(r["f0"]), float(r["sim"])
    score = (1.2 if re.search(req, ph) else 0) + 0.8 * sim
    score += sum(0.5 for p in pref if p in phs)
    if dur > mx: score -= 1.5
    if dur < 0.25: score -= 1.0
    if 230 <= f0 <= 470: score += 0.4          # a boy's range
    elif f0 > 520: score -= 0.6                # shrill
    elif 0 < f0 < 190: score -= 0.4            # too grown-up for him
    if f0 == 0 and lid not in ("nv_gasp", "kick_1"): score -= 0.3
    if "ترجمة" in r["asr"] or "اشتركوا" in r["asr"]: score -= 0.2  # Whisper's subtitle hallucination = unclear audio
    by[lid].append((round(score, 2), r))
picks, table = {}, []
for lid, cand in sorted(by.items()):
    cand.sort(key=lambda c: -c[0])
    picks[lid] = cand[0][1]["file"]
    table.append(f"\n{lid}: {cand[0][1]['text']}")
    for s, r in cand[:4]:
        table.append(f"   {s:5.2f}  {r['file']:34s} dur={r['dur']:5s} f0={r['f0']:4s} sim={r['sim']:4s} asr={r['asr'][:24]} phon={r['phon'][:34]}")
json.dump(picks, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
open(OUT.replace(".json", ".txt"), "w", encoding="utf-8").write("\n".join(table))
print(len(picks), "lines picked")

# One listenable comparison: the old voice, then each candidate (its design sentence + the same four game lines).
# Writes out\compare\compare.wav (48 kHz mono) and compare.json (where each part starts) for the preview video.
import json, os
import numpy as np, soundfile as sf, librosa

SR = 48000
OLD = r"C:\Games\Unity\Save the dates\Assets\_Game\Resources\Audio"
LINES = ["t1_1", "win_1", "t3_4", "t2_2"]
CANDS = [("A", "k2_nolora_s1"), ("B", "k2_nolora_s2"), ("C", "k4_nolora_s3"), ("D", "k4_nolora_s2")]

def load(p):
    y, sr = sf.read(p, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    y, _ = librosa.effects.trim(y, top_db=40)
    if sr != SR: y = librosa.resample(y, orig_sr=sr, target_sr=SR, res_type="soxr_hq")
    return y / (np.abs(y).max() + 1e-9) * 0.7

def gap(s): return np.zeros(int(s * SR), np.float32)

def beep(n):
    t = np.arange(int(0.09 * SR)) / SR
    b = (np.sin(2 * np.pi * 880 * t) * np.exp(-t / 0.03) * 0.25).astype(np.float32)
    out = []
    for _ in range(n): out += [b, gap(0.08)]
    return np.concatenate(out)

parts, marks, t = [], [], 0.0
def add(x):
    global t
    parts.append(x.astype(np.float32)); t += len(x) / SR

marks.append(("OLD", t)); add(beep(1)); add(gap(0.3))
for lid in LINES:
    add(load(os.path.join(OLD, "voice_" + lid + ".wav"))); add(gap(0.45))
add(gap(0.8))
for label, c in CANDS:
    marks.append((label, t)); add(beep(2)); add(gap(0.3))
    add(load(os.path.join(r"out\design", c + ".wav"))); add(gap(0.55))
    for lid in LINES:
        add(load(os.path.join(r"out\cand", f"{c}__{lid}.wav"))); add(gap(0.45))
    add(gap(0.8))
os.makedirs(r"out\compare", exist_ok=True)
sf.write(r"out\compare\compare.wav", np.concatenate(parts), SR, subtype="PCM_16")
json.dump({"marks": marks, "total": t, "cands": CANDS}, open(r"out\compare\compare.json", "w"), indent=1)
print("compare.wav", round(t, 1), "s", marks)

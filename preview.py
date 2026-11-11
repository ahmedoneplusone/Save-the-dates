# One listenable file: every new clip in game order with short gaps (out\preview_new.wav),
# and old-vs-new pairs for the words whose pronunciation changed (out\preview_old_vs_new.wav).
import json, os
import numpy as np, soundfile as sf

SR = 44100
def load(p):
    y, sr = sf.read(p, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    assert sr == SR, (p, sr)
    return y
def gap(s): return np.zeros(int(s * SR), np.float32)

picks = json.load(open("picks.json", encoding="utf-8"))
parts = []
for clip in picks:
    parts += [load(os.path.join(r"out\final", clip + ".wav")), gap(0.55)]
sf.write(r"out\preview_new.wav", np.concatenate(parts), SR, subtype="PCM_16")

OLD = r"C:\Games\Unity\Save the dates\Tools\_archive\voice_1.1"
pairs = [c for c in ("voice_t1_2", "voice_t3_4", "voice_t3_3", "voice_win_1", "voice_lose_2", "voice_kick_2") if c in picks]
parts = []
for c in pairs:
    parts += [load(os.path.join(OLD, c + ".wav")), gap(0.35), load(os.path.join(r"out\final", c + ".wav")), gap(0.9)]
if parts:
    sf.write(r"out\preview_old_vs_new.wav", np.concatenate(parts), SR, subtype="PCM_16")
print("preview written", len(picks), "clips;", len(pairs), "pairs")

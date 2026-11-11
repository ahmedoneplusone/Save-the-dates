# Turns the chosen takes (picks.json: {"voice_t1_2": {"file": "t1_2__ref__s2.wav", "shift": 0}, ...}) into game clips:
# trimmed, optional pitch shift (semitones), 44.1 kHz mono 16-bit, peak -3 dBFS, 8 ms fades -> out\final\<clip>.wav
import json, os
import numpy as np, soundfile as sf, librosa

picks = json.load(open("picks.json", encoding="utf-8"))
os.makedirs(r"out\final", exist_ok=True)
for clip, p in picks.items():
    y, sr = sf.read(os.path.join(p.get("dir", r"out\raw"), p["file"]), dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    y, _ = librosa.effects.trim(y, top_db=p.get("top_db", 38))
    if p.get("shift"): y = librosa.effects.pitch_shift(y, sr=sr, n_steps=p["shift"])
    if p.get("speed"): y = librosa.effects.time_stretch(y, rate=p["speed"])
    y = librosa.resample(y, orig_sr=sr, target_sr=44100).astype(np.float32)
    n = int(0.008 * 44100)
    ramp = np.linspace(0, 1, n, dtype=np.float32)
    y[:n] *= ramp; y[-n:] *= ramp[::-1]
    y = y / (np.abs(y).max() + 1e-9) * 10 ** (-3 / 20)
    sf.write(os.path.join(r"out\final", clip + ".wav"), y, 44100, subtype="PCM_16")
    print(clip, p["file"], f"{len(y) / 44100:.2f}s")

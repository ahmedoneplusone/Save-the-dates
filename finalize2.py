# Turns the picked Najdi takes (and the kept 1.1 non-verbal clips) into one consistent set of game clips:
# trimmed, pitch pulled 60% of the way toward a teen boy's ~300 Hz (so the shouts keep some of their lift but nobody
# sounds like a different kid), 44.1 kHz mono 16-bit, 8 ms fades, peak -3 dBFS -> out\final\<clip>.wav
import json, math, os
import numpy as np, soundfile as sf, librosa

RAW, OLD = r"out\raw", r"C:\Games\Unity\Save the dates\Tools\_archive\voice_1.1"
picks = json.load(open(r"out\picks_auto.json", encoding="utf-8"))
picks.update({"t2_1": "t2_1__v0_ref__s4.wav", "t3_5": "t3_5__v0_ref__s4.wav"})
picks.pop("t2_5", None)                                     # the generated laugh isn't a laugh: keep the 1.1 giggle
clips = {("voice_" + k): os.path.join(RAW, v) for k, v in picks.items()}
for old in ("voice_t2_5", "voice_nv_wooo", "voice_nv_ohhh", "voice_win_2", "voice_kick_1", "voice_nv_gasp", "voice_nv_laugh", "voice_nv_yay"):
    clips[old] = os.path.join(OLD, old + ".wav")

TARGET, PULL = 300.0, 0.6
os.makedirs(r"out\final", exist_ok=True)
report = {}
for clip, path in sorted(clips.items()):
    y, sr = sf.read(path, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    y, _ = librosa.effects.trim(y, top_db=38)
    f0, _, _ = librosa.pyin(librosa.resample(y, orig_sr=sr, target_sr=16000), fmin=90, fmax=750, sr=16000, frame_length=1024)
    f0 = f0[~np.isnan(f0)]
    med = float(np.median(f0)) if len(f0) > 3 else 0.0
    shift = 0.0
    if med > 0 and clip != "voice_nv_gasp":
        shift = max(-5.0, min(5.0, 12 * math.log2(TARGET / med))) * PULL
        if abs(shift) >= 0.5: y = librosa.effects.pitch_shift(y, sr=sr, n_steps=shift)
    y = librosa.resample(y, orig_sr=sr, target_sr=44100).astype(np.float32)
    n = int(0.008 * 44100)
    ramp = np.linspace(0, 1, n, dtype=np.float32)
    y[:n] *= ramp; y[-n:] *= ramp[::-1]
    y = y / (np.abs(y).max() + 1e-9) * 10 ** (-3 / 20)
    sf.write(os.path.join(r"out\final", clip + ".wav"), y, 44100, subtype="PCM_16")
    report[clip] = {"from": os.path.basename(path), "f0": round(med), "shift": round(shift, 1), "dur": round(len(y) / 44100, 2)}
    print(f"{clip:16s} {os.path.basename(path):30s} f0={med:5.0f} shift={shift:+.1f} dur={len(y) / 44100:.2f}", flush=True)
json.dump(report, open(r"out\final\report.json", "w", encoding="utf-8"), indent=1)

# one listenable preview: every clip in game order, 0.55 s apart
order = ["voice_t1_1", "voice_t1_2", "voice_t1_3", "voice_t1_4", "voice_t2_1", "voice_t2_2", "voice_t2_3", "voice_t2_4", "voice_t2_5",
         "voice_nv_wooo", "voice_t3_1", "voice_t3_2", "voice_t3_3", "voice_t3_4", "voice_t3_5", "voice_t3_6", "voice_t3_7",
         "voice_win_1", "voice_win_2", "voice_win_3", "voice_lose_1", "voice_lose_2", "voice_lose_3", "voice_lose_4", "voice_nv_ohhh",
         "voice_kick_1", "voice_kick_2", "voice_kick_3", "voice_golden"]
parts = []
for c in order:
    y, _ = sf.read(os.path.join(r"out\final", c + ".wav"), dtype="float32")
    parts += [y, np.zeros(int(0.55 * 44100), np.float32)]
sf.write(r"out\preview_najdi.wav", np.concatenate(parts), 44100, subtype="PCM_16")
print("preview written")

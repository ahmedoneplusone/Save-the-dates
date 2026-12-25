# Turns the picked takes into the game's voice clips: trimmed, a gentle 70 Hz high-pass (rumble), every clip at the
# same loudness (voiced RMS -16 dBFS, about where the old set sat, so the mix keeps its balance), a soft limit at
# -1.5 dBFS, resampled 48 -> 44.1 kHz with soxr (high quality), 6 ms fade in, 15 ms fade out, 16-bit mono.
# No pitch shifting: the voice is already the one we want, and shifting smears it (the old set's muffled sound).
# python finalize3.py PICKS.json RAW_DIR OUT_DIR
import json, os, sys
import numpy as np, soundfile as sf, librosa
from scipy import signal

picks, raw, out = json.load(open(sys.argv[1], encoding="utf-8")), sys.argv[2], sys.argv[3]
lines = {L["id"]: L for L in json.load(open("lines2.json", encoding="utf-8"))}
os.makedirs(out, exist_ok=True)
SR = 44100
report = {}
for lid, take in sorted(picks.items()):
    clip = lines[lid]["clip"]
    y, sr = sf.read(os.path.join(raw, take), dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    y, _ = librosa.effects.trim(y, top_db=40)
    y = y - y.mean()
    y = signal.sosfilt(signal.butter(2, 70, btype="highpass", fs=sr, output="sos"), y).astype(np.float32)
    y = librosa.resample(y, orig_sr=sr, target_sr=SR, res_type="soxr_hq").astype(np.float32)
    frame = int(0.02 * SR)
    fr = np.array([np.sqrt(np.mean(y[i:i + frame] ** 2)) for i in range(0, max(1, len(y) - frame), frame)])
    voiced = fr[fr > fr.max() * 10 ** (-30 / 20)] if len(fr) else np.array([1e-3])
    rms = float(np.sqrt(np.mean(voiced ** 2)))
    gain = 10 ** (-16 / 20) / max(rms, 1e-6)
    y = y * gain
    ceiling = 10 ** (-1.5 / 20)
    if np.abs(y).max() > ceiling * 0.8:             # soft knee above 80% of the ceiling
        knee = ceiling * 0.8
        over = np.abs(y) > knee
        y[over] = np.sign(y[over]) * (knee + (ceiling - knee) * np.tanh((np.abs(y[over]) - knee) / (ceiling - knee)))
    fi, fo = int(0.006 * SR), int(0.015 * SR)
    y[:fi] *= np.linspace(0, 1, fi); y[-fo:] *= np.linspace(1, 0, fo)
    sf.write(os.path.join(out, clip + ".wav"), y, SR, subtype="PCM_16")
    report[clip] = {"from": take, "dur": round(len(y) / SR, 2), "gain_db": round(float(20 * np.log10(gain)), 1),
                    "peak_db": round(float(20 * np.log10(np.abs(y).max() + 1e-9)), 1)}
    print(f"{clip:16s} {take:34s} dur={len(y) / SR:.2f} gain={20 * np.log10(gain):+.1f} dB", flush=True)
json.dump(report, open(os.path.join(out, "report.json"), "w", encoding="utf-8"), indent=1)
# one listenable preview: every clip in game order
order = ["voice_t1_1", "voice_t1_2", "voice_t1_3", "voice_t1_4", "voice_t2_1", "voice_t2_2", "voice_t2_3", "voice_t2_4", "voice_t2_5",
         "voice_nv_wooo", "voice_t3_1", "voice_t3_2", "voice_t3_3", "voice_t3_4", "voice_t3_5", "voice_t3_6", "voice_t3_7",
         "voice_win_1", "voice_win_2", "voice_win_3", "voice_lose_1", "voice_lose_2", "voice_lose_3", "voice_lose_4", "voice_nv_ohhh",
         "voice_kick_1", "voice_kick_2", "voice_kick_3", "voice_golden", "voice_nv_gasp", "voice_yum"]
parts = []
for c in order:
    p = os.path.join(out, c + ".wav")
    if not os.path.exists(p): continue
    y, _ = sf.read(p, dtype="float32")
    parts += [y, np.zeros(int(0.5 * SR), np.float32)]
sf.write(os.path.join(out, "preview.wav"), np.concatenate(parts), SR, subtype="PCM_16")
print("preview written", flush=True)

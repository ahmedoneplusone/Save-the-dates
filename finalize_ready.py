# The kid's ready grunt (update 1.2): the three picked takes made into game clips the same way as his lines
# (finalize3.py: trim, 70 Hz high-pass, soxr 48 -> 44.1 kHz, voiced RMS -16 dBFS, soft limit -1.5 dBFS, fades, 16-bit mono).
# Then the loudness every voice clip really has in game: Unity forces them to mono and peak-normalises them on import
# (normalize: 1), so the clip's own level is undone and only its shape (crest factor) and the play volume count.
# python finalize_ready.py OUT_DIR GAME_AUDIO_DIR
import glob, json, os, sys
import numpy as np, soundfile as sf, librosa, pyloudnorm as pyln
from scipy import signal

PICKS = {"voice_ready_1": "voice_ready__1_ref__s3.wav",    # a sharp, low "hm!" (pitch ~260 Hz, flat then falling)
         "voice_ready_2": "voice_ready__1_mood__s3.wav",   # a breath and a steady "hm." (~330 Hz)
         "voice_ready_3": "voice_ready__3_ref__s2.wav"}    # a short falling "heh" (300 -> 230 Hz)
out, game = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
SR = 44100
report = {}
for clip, take in PICKS.items():
    y, sr = sf.read(os.path.join("out", "ready", take), dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    y, _ = librosa.effects.trim(y, top_db=40)
    y = y - y.mean()
    y = signal.sosfilt(signal.butter(2, 70, btype="highpass", fs=sr, output="sos"), y).astype(np.float32)
    y = librosa.resample(y, orig_sr=sr, target_sr=SR, res_type="soxr_hq").astype(np.float32)
    frame = int(0.02 * SR)
    fr = np.array([np.sqrt(np.mean(y[i:i + frame] ** 2)) for i in range(0, max(1, len(y) - frame), frame)])
    voiced = fr[fr > fr.max() * 10 ** (-30 / 20)] if len(fr) else np.array([1e-3])
    gain = 10 ** (-16 / 20) / max(float(np.sqrt(np.mean(voiced ** 2))), 1e-6)
    y = y * gain
    ceiling = 10 ** (-1.5 / 20)
    if np.abs(y).max() > ceiling * 0.8:
        knee = ceiling * 0.8
        over = np.abs(y) > knee
        y[over] = np.sign(y[over]) * (knee + (ceiling - knee) * np.tanh((np.abs(y[over]) - knee) / (ceiling - knee)))
    fi, fo = int(0.006 * SR), int(0.03 * SR)
    y[:fi] *= np.linspace(0, 1, fi); y[-fo:] *= np.linspace(1, 0, fo)
    sf.write(os.path.join(out, clip + ".wav"), y, SR, subtype="PCM_16")
    report[clip] = {"from": take, "dur": round(len(y) / SR, 3)}
    print(f"{clip}  {take}  {len(y) / SR:.2f}s", flush=True)

meter = pyln.Meter(SR, block_size=0.1)
def in_game(path):
    y, sr = sf.read(path, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    if sr != SR: y = librosa.resample(y, orig_sr=sr, target_sr=SR)
    y = y / max(1e-9, float(np.abs(y).max()))              # Unity's normalize on import
    if len(y) < int(0.45 * SR): y = np.concatenate([y, np.zeros(int(0.45 * SR) - len(y), np.float32)])
    return float(meter.integrated_loudness(y)), len(y) / SR
rows = {}
for p in sorted(glob.glob(os.path.join(game, "voice_*.wav"))) + sorted(glob.glob(os.path.join(out, "voice_ready_*.wav"))):
    l, d = in_game(p)
    rows[os.path.basename(p)[:-4]] = round(l, 1)
for k, v in rows.items(): print(f"{k:16s} {v:6.1f} LUFS (after import)")
lines = [v for k, v in rows.items() if not k.startswith("voice_ready") and not k.startswith("voice_nv")]
print("lines: median", round(float(np.median(lines)), 1), "min", min(lines), "max", max(lines))
report["in_game_lufs"] = rows
json.dump(report, open(os.path.join(out, "report.json"), "w"), indent=1)
print("done", flush=True)

# Measures takes so a voice can be chosen by numbers as well as by ear:
#   f0      median pitch (Praat). Boys before the voice change ~230-280 Hz speaking, a teen after it ~130-180,
#           women ~200-220, men ~110-130 (shouting lifts all of these several semitones)
#   vtl     vocal tract length from the formants (Praat, F1-F4 as a uniform tube): men ~17 cm, women ~14.5,
#           a 10-year-old ~12, a 15-year-old boy ~15.5-16.5
#   f99     the frequency under which 99% of the energy sits, and the share above 4 kHz: how bright / muffled it is
#   lufs    loudness
# python voice_metrics.py DIR [--csv out.csv]
import argparse, csv, glob, os
import numpy as np, soundfile as sf, parselmouth, pyloudnorm, librosa

ap = argparse.ArgumentParser()
ap.add_argument("dir")
ap.add_argument("--csv", default="")
a = ap.parse_args()

def measure(path):
    y, sr = sf.read(path, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    y, _ = librosa.effects.trim(y, top_db=40)
    snd = parselmouth.Sound(y.astype(np.float64), sampling_frequency=sr)
    pitch = snd.to_pitch_ac(pitch_floor=75, pitch_ceiling=650)
    f0 = pitch.selected_array["frequency"]
    f0 = f0[f0 > 0]
    med = float(np.median(f0)) if len(f0) else 0.0
    p90 = float(np.percentile(f0, 90)) if len(f0) else 0.0
    def tract(ceiling):      # Praat's advice: a 5500 Hz formant ceiling for adults, about 8000 for children
        fm = snd.to_formant_burg(time_step=0.01, max_number_of_formants=5, maximum_formant=ceiling)
        vtls = []
        for t in pitch.xs():
            v = pitch.get_value_at_time(t)
            if v is None or np.isnan(v): continue
            fs = [fm.get_value_at_time(i, t) for i in (1, 2, 3, 4)]
            if any(x is None or np.isnan(x) for x in fs): continue
            vtls.append(np.mean([(2 * i - 1) * 35000 / (4 * fs[i - 1]) for i in (1, 2, 3, 4)]))
        return float(np.median(vtls)) if vtls else 0.0
    vtl = tract(8000 if med > 250 else 5500)
    X = np.abs(np.fft.rfft(y * np.hanning(len(y)))) ** 2
    f = np.fft.rfftfreq(len(y), 1 / sr)
    cum = np.cumsum(X) / X.sum()
    f99 = float(f[np.searchsorted(cum, 0.99)])
    hi4 = float(X[f > 4000].sum() / X.sum() * 100)
    lufs = pyloudnorm.Meter(sr).integrated_loudness(y) if len(y) > sr * 0.4 else float("nan")
    # bandwidth: the highest frequency where the long-term average spectrum is still within 50 dB of its peak
    # (a clone of a 16 kHz clip stops near 5-8 kHz; a clean 48 kHz voice keeps going past 12 kHz)
    import scipy.signal as ss
    fw, pw = ss.welch(y, sr, nperseg=2048)
    db = 10 * np.log10(pw + 1e-20)
    above = np.where(db > db.max() - 40)[0]
    bw50 = float(fw[above[-1]]) if len(above) else 0.0
    return dict(file=os.path.basename(path), sr=sr, dur=round(len(y) / sr, 2), f0=round(med), f0p90=round(p90),
                vtl=round(vtl, 2), f99=round(f99), hi4=round(hi4, 2), bw50=round(bw50), lufs=round(lufs, 1))

rows = [measure(p) for p in sorted(glob.glob(os.path.join(a.dir, "*.wav")))]
for r in rows:
    print(f"{r['file']:28s} sr={r['sr']} dur={r['dur']:5.2f} f0={r['f0']:4d} (p90 {r['f0p90']:4d}) vtl={r['vtl']:5.2f}cm f99={r['f99']:6d} >4k={r['hi4']:5.2f}% bw50={r['bw50']:6d} lufs={r['lufs']}", flush=True)
if a.csv:
    with open(a.csv, "w", newline="", encoding="utf-8") as fh:
        w = csv.DictWriter(fh, fieldnames=list(rows[0].keys()))
        w.writeheader(); w.writerows(rows)

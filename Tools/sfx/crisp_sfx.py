# Update 1.2: gives the game's most frequent effects a crisper attack without changing their tone. Each sound keeps
# its own body (the original file) and gets a short bright tap (2-7 kHz) on the attack plus a small woody resonance
# tuned to its own pitch, so a bounce reads as a "tok" instead of a soft "boop" on a phone speaker.
# The originals are copied once to Tools/_archive/sfx_1.2a (put them back to revert).
# python crisp_sfx.py            (reads and writes Assets/_Game/Resources/Audio)
# python crisp_sfx.py OUT_DIR    (a preview: writes the new versions to OUT_DIR, the game's files untouched)
import os, shutil, sys
import numpy as np, soundfile as sf
from scipy import signal

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.dirname(os.path.dirname(HERE))
SRC = os.path.join(PROJ, "Assets", "_Game", "Resources", "Audio")
AUDIO = sys.argv[1] if len(sys.argv) > 1 else SRC
ARCH = os.path.join(PROJ, "Tools", "_archive", "sfx_1.2a")
rng = np.random.default_rng(5)

# name: (tap level, tap band, resonance level, resonance ratio to the sound's own pitch, decay s, swish level)
RECIPES = {
    "bounce_block_1": (0.55, (2200, 7000), 0.35, 3.0, 0.016, 0.0),
    "bounce_block_2": (0.55, (2200, 7000), 0.35, 3.0, 0.016, 0.0),
    "bounce_block_3": (0.55, (2200, 7000), 0.35, 3.0, 0.016, 0.0),
    "bounce_wall":    (0.40, (1800, 5500), 0.25, 2.5, 0.014, 0.0),
    "date_catch_1":   (0.30, (2800, 7500), 0.15, 2.0, 0.012, 0.35),
    "date_catch_2":   (0.30, (2800, 7500), 0.15, 2.0, 0.012, 0.35),
    "date_catch_3":   (0.30, (2800, 7500), 0.15, 2.0, 0.012, 0.35),
    "button":         (0.45, (2500, 7000), 0.30, 2.0, 0.010, 0.0),
    "hop":            (0.35, (2000, 6000), 0.20, 2.0, 0.012, 0.0),
}

def band(x, sr, lo, hi):
    return signal.sosfilt(signal.butter(4, [lo, hi], btype="bandpass", fs=sr, output="sos"), x)

def env(n, sr, attack, decay):
    t = np.arange(n) / sr
    return np.clip(t / attack, 0, 1) * np.exp(-np.maximum(t - attack, 0) / decay)

def pitch_of(y, sr):
    """The strongest frequency of the sound's body (after the first 10 ms of attack)."""
    seg = y[int(0.01 * sr):int(0.12 * sr)]
    X = np.abs(np.fft.rfft(seg * np.hanning(len(seg)), n=1 << 15))
    f = np.fft.rfftfreq(1 << 15, 1 / sr)
    m = (f > 80) & (f < 2000)
    return float(f[m][np.argmax(X[m])])

def crisp(name):
    tap_lvl, (lo, hi), res_lvl, ratio, decay, swish = RECIPES[name]
    orig = os.path.join(ARCH, name + ".wav")
    y, sr = sf.read(orig if os.path.exists(orig) else os.path.join(SRC, name + ".wav"), dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    peak = np.abs(y).max()
    f0 = pitch_of(y, sr)
    n = len(y)
    add = np.zeros(n, np.float32)
    k = int(0.03 * sr)
    tap = band(rng.standard_normal(k), sr, lo, hi) * env(k, sr, 0.0006, 0.0035)
    add[:k] += (tap / (np.abs(tap).max() + 1e-9) * tap_lvl * peak).astype(np.float32)
    k = int(0.12 * sr)
    t = np.arange(k) / sr
    fr = min(f0 * ratio, 4500.0)
    res = (np.sin(2 * np.pi * fr * t) + 0.4 * np.sin(2 * np.pi * fr * 2.13 * t + 1.0)) * env(k, sr, 0.0008, decay)
    res[-int(0.01 * sr):] *= np.linspace(1, 0, int(0.01 * sr))
    add[:k] += (res / (np.abs(res).max() + 1e-9) * res_lvl * peak).astype(np.float32)[:min(k, n)]
    if swish > 0:              # a date dropping into cloth: a soft swish under the catch
        k = int(0.06 * sr)
        s = band(rng.standard_normal(k), sr, 400, 3000) * env(k, sr, 0.004, 0.018)
        s[-int(0.012 * sr):] *= np.linspace(1, 0, int(0.012 * sr))      # fade out, no click at the end
        add[:k] += (s / (np.abs(s).max() + 1e-9) * swish * peak).astype(np.float32)
    out = y + add
    out = out / (np.abs(out).max() + 1e-9) * peak            # same peak as before, so the mix doesn't change
    sf.write(os.path.join(AUDIO, name + ".wav"), out.astype(np.float32), sr, subtype="PCM_16")
    return f0, fr

if AUDIO == SRC:
    os.makedirs(ARCH, exist_ok=True)
    for name in RECIPES:
        src, keep = os.path.join(SRC, name + ".wav"), os.path.join(ARCH, name + ".wav")
        if not os.path.exists(keep): shutil.copy2(src, keep)    # archive the original once
else:
    os.makedirs(AUDIO, exist_ok=True)
for name in RECIPES:
    f0, fr = crisp(name)
    print(f"{name:16s} body {f0:6.0f} Hz, resonance {fr:6.0f} Hz")

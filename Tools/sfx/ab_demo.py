# A before/after demo of the crisper effects, played like the game plays them (bounces at 0.5 volume with a random
# pitch of 0.92-1.1, walls at 0.35, catches at 0.55, taps): the 1.2a originals first, then the new ones.
# python ab_demo.py OUT.wav
import os, sys
import numpy as np, soundfile as sf, librosa

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.dirname(os.path.dirname(HERE))
NEW = os.path.join(PROJ, "Assets", "_Game", "Resources", "Audio")
OLD = os.path.join(PROJ, "Tools", "_archive", "sfx_1.2a")
SR = 44100
rng = np.random.default_rng(3)

def load(folder, name, pitch):
    y, sr = sf.read(os.path.join(folder, name + ".wav"), dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    if abs(pitch - 1) > 1e-3:      # like Unity's AudioSource.pitch: plays faster and higher
        y = librosa.resample(y, orig_sr=int(sr * pitch), target_sr=SR, res_type="soxr_hq")
    return y

events = []
t = 0.25
for i in range(14):                                      # a burst of bounces among the blocks
    events.append((t, "bounce_block_%d" % (1 + i % 3), 0.5, rng.uniform(0.92, 1.1)))
    if i % 4 == 3: events.append((t + 0.05, "bounce_wall", 0.35, rng.uniform(0.95, 1.08)))
    t += rng.uniform(0.07, 0.16)
t += 0.35
for i in range(5):                                       # dates dropping into the pouch
    events.append((t, "date_catch_%d" % (1 + i % 3), 0.55, rng.uniform(0.95, 1.12)))
    t += rng.uniform(0.12, 0.2)
t += 0.35
for i in range(3):
    events.append((t, "button", 0.8, 1.0)); t += 0.3
events.append((t, "hop", 0.7, 1.0)); events.append((t + 0.28, "hop", 0.7, 1.08)); t += 0.9
half = t

def render(folder):
    out = np.zeros(int((half + 0.3) * SR), np.float32)
    for at, name, vol, pitch in events:
        y = load(folder, name, pitch) * vol
        i = int(at * SR); out[i:i + len(y)] += y[:len(out) - i]
    return out

def chime(n):      # one soft beep = before, two = after
    t = np.arange(int(0.08 * SR)) / SR
    b = (np.sin(2 * np.pi * 660 * t) * np.exp(-t / 0.025) * 0.2).astype(np.float32)
    g = np.zeros(int(0.07 * SR), np.float32)
    return np.concatenate([b, g] * n)

mix = np.concatenate([chime(1), render(OLD), np.zeros(int(0.6 * SR), np.float32), chime(2), render(NEW)])
mix = mix / max(1.0, np.abs(mix).max() / 0.89)
sf.write(sys.argv[1], mix, SR, subtype="PCM_16")
print("demo", round(len(mix) / SR, 1), "s; after starts at", round((len(chime(1)) + int((half + 0.3) * SR) + int(0.6 * SR)) / SR, 2), "s")

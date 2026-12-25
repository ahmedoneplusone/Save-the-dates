# The eating loader's sounds (update 1.2): taking a date from the basket, the bite, three chews, and a sparkle for
# the grin. Synthesised (numpy + scipy), 44.1 kHz mono, full bandwidth: crisp transients over a soft body, so they
# read on a phone speaker. python eat_sfx.py OUT_DIR
import os, sys
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
rng = np.random.default_rng(12)

def t_axis(dur):
    return np.arange(int(dur * SR)) / SR

def band(x, lo, hi, order=4):
    sos = signal.butter(order, [lo, hi], btype="bandpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)

def low(x, f, order=4):
    return signal.sosfilt(signal.butter(order, f, btype="lowpass", fs=SR, output="sos"), x)

def high(x, f, order=4):
    return signal.sosfilt(signal.butter(order, f, btype="highpass", fs=SR, output="sos"), x)

def env(n, attack, decay, hold=0.0):
    """Attack (s) then exponential decay with time constant decay (s)."""
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    d = np.where(t < attack + hold, 1.0, np.exp(-(t - attack - hold) / decay))
    return a * d

def place(out, x, at):
    i = int(at * SR)
    n = min(len(x), len(out) - i)
    out[i:i + n] += x[:n]

def noise(dur):
    return rng.standard_normal(int(dur * SR))

def tone(freq, dur, decay, attack=0.002, partials=((1.0, 1.0),)):
    t = t_axis(dur)
    f = np.broadcast_to(freq, t.shape) if np.ndim(freq) == 0 else freq
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = sum(a * np.sin(ph * m) for m, a in partials) * env(len(t), attack, decay)
    tail = max(int(0.25 * len(t)), int(0.01 * SR))         # fade the tail out, so a tone never stops with a click
    x[-tail:] *= np.cos(np.linspace(0, np.pi / 2, tail)) ** 2
    return x

def finish(x, peak_db=-3.0):
    fade = int(0.003 * SR)
    x[:fade] *= np.linspace(0, 1, fade)
    x[-fade:] *= np.linspace(1, 0, fade)
    x = np.tanh(x * 1.2) / np.tanh(1.2)            # a soft limiter keeps the transients round
    return x / (np.abs(x).max() + 1e-9) * 10 ** (peak_db / 20)

# ------------------------------------------------------------------------------------------------ the sounds
def pick():
    """Fingers in among the dates: a few soft squishes and taps over a light rustle."""
    out = np.zeros(int(0.22 * SR))
    for at, amp in ((0.0, 1.0), (0.034, 0.75), (0.07, 0.55)):
        n = band(noise(0.03), 900, 5200) * env(int(0.03 * SR), 0.0015, 0.008) * 0.55 * amp
        knock = tone(rng.uniform(330, 470), 0.06, 0.02, partials=((1, 1.0), (2.1, 0.3))) * 0.5 * amp
        place(out, n, at)
        place(out, knock, at)
    rustle = band(noise(0.16), 2200, 7500) * env(int(0.16 * SR), 0.01, 0.05) * 0.18
    place(out, rustle, 0.005)
    return finish(out, -4.0)

def bite():
    """The date goes in: a lip pop with a round thump and a soft squelch."""
    out = np.zeros(int(0.26 * SR))
    smack = high(noise(0.02), 3000) * env(int(0.02 * SR), 0.0008, 0.005) * 1.6
    place(out, smack, 0.0)
    wet = band(noise(0.03), 2000, 6500) * env(int(0.03 * SR), 0.002, 0.008) * 0.45
    place(out, wet, 0.02)
    f = np.geomspace(250, 105, int(0.12 * SR))
    thump = tone(f, 0.12, 0.05, attack=0.003, partials=((1, 1.0), (2, 0.35), (3, 0.12)))
    place(out, thump * 0.9, 0.004)
    sq = band(noise(0.09), 380, 2600) * env(int(0.09 * SR), 0.006, 0.03)
    sq *= 0.6 + 0.4 * np.sin(2 * np.pi * 48 * t_axis(0.09))
    place(out, sq * 0.45, 0.018)
    return finish(out, -3.0)

def chew(seed):
    """One squelchy munch, with a little jaw thump."""
    r = np.random.default_rng(seed)
    dur = 0.13
    n = int(dur * SR)
    body = low(band(r.standard_normal(n), 220, 2200), 3500) * env(n, 0.008, 0.035, hold=0.012)
    body *= 0.55 + 0.45 * np.sin(2 * np.pi * r.uniform(34, 52) * t_axis(dur) + r.uniform(0, 6))
    jaw = tone(r.uniform(95, 135), dur, 0.03, attack=0.004) * 0.35
    click = high(r.standard_normal(int(0.01 * SR)), 4500) * env(int(0.01 * SR), 0.0005, 0.003) * 0.6
    grains = np.zeros(n)
    for _ in range(5):                       # moist little crackles inside the munch
        g = band(r.standard_normal(int(0.006 * SR)), 2500, 8000) * env(int(0.006 * SR), 0.0005, 0.0015)
        i = int(r.uniform(0.01, 0.07) * SR)
        grains[i:i + len(g)] += g * r.uniform(0.15, 0.3)
    out = np.zeros(n + int(0.02 * SR))
    place(out, body, 0.0)
    place(out, jaw, 0.002)
    place(out, click, 0.0)
    place(out, grains, 0.0)
    return finish(out, -6.0)

def yum():
    """A bright little sparkle for the grin: four bell notes up, with a shimmer."""
    out = np.zeros(int(0.75 * SR))
    bell = ((1, 1.0), (2.76, 0.3), (5.4, 0.12), (8.93, 0.05))
    for i, (freq, amp) in enumerate(((1318.5, 0.8), (1661.2, 0.8), (1975.5, 0.85), (2637.0, 0.7))):
        place(out, tone(freq, 0.5, 0.16 if i < 3 else 0.28, attack=0.003, partials=bell) * amp, i * 0.055)
    for _ in range(14):
        at = rng.uniform(0.02, 0.4)
        pip = tone(rng.uniform(5200, 9000), 0.06, 0.012, attack=0.001) * rng.uniform(0.04, 0.1)
        place(out, pip, at)
    return finish(out, -7.0)

def write(path, x):
    wavfile.write(path, SR, (x * 32767).astype(np.int16))

if __name__ == "__main__":
    root = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(root, exist_ok=True)
    write(os.path.join(root, "eat_pick.wav"), pick())
    write(os.path.join(root, "eat_bite.wav"), bite())
    for i in range(3):
        write(os.path.join(root, f"eat_chew_{i + 1}.wav"), chew(100 + i))
    write(os.path.join(root, "eat_yum.wav"), yum())
    print("6 sounds")

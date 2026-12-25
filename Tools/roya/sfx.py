"""Her tools' sounds (update 1.7), synthesised: المهفّة's whoosh (a gust of band-passed noise swelling and falling, with
the خوص rustling) and التيلة's flick (a fingernail tick, then a glassy ring). 44.1 kHz mono 16-bit WAV."""
import numpy as np, wave, sys, os
SR = 44100
out = sys.argv[1]
rng = np.random.default_rng(7)

def save(name, x):
    x = x / (np.abs(x).max() + 1e-9) * 0.85
    with wave.open(os.path.join(out, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())

def bandpass(x, lo, hi):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)
    X[(f < lo) | (f > hi)] *= 0.05
    return np.fft.irfft(X, len(x))

# whoosh: 0.32 s, the band sweeping up then down
n = int(SR * 0.32); t = np.arange(n) / SR
noise = rng.standard_normal(n)
parts = []
for k in range(8):
    seg = slice(k * n // 8, (k + 1) * n // 8)
    centre = 500 + 1500 * np.sin(np.pi * (k + 0.5) / 8)
    y = bandpass(noise, centre * 0.6, centre * 1.6)[seg]
    parts.append(y)
w = np.concatenate(parts)[:n]
env = np.sin(np.pi * np.clip(t / 0.32, 0, 1)) ** 1.6
rustle = bandpass(rng.standard_normal(n), 3000, 7000) * (rng.random(n) < 0.03) * 3
save('fan_whoosh', w * env + rustle * env * 0.4)

# flick: a short tick, then a glass ring (inharmonic partials, fast decay)
n = int(SR * 0.35); t = np.arange(n) / SR
tick = bandpass(rng.standard_normal(n), 2000, 9000) * np.exp(-t / 0.004)
ring = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, a, d in ((2093, 1, 0.09), (3520, 0.6, 0.06), (5274, 0.35, 0.04), (7040, 0.2, 0.03)))
ring = np.where(t > 0.012, ring, 0)
save('marble_flick', tick * 1.2 + ring * 0.5)
print('ok')

# her special shots: a sweet crunching, a soft daub of henna, a puff of smoke rising, a top whirring
n = int(SR * 0.22); t = np.arange(n) / SR
crunch = sum(bandpass(rng.standard_normal(n), 1500, 6000) * np.exp(-np.maximum(0, t - d) / 0.012) * (t >= d) for d in (0, 0.03, 0.07, 0.1))
save('candy_crunch', crunch)
n = int(SR * 0.25); t = np.arange(n) / SR
daub = bandpass(rng.standard_normal(n), 200, 1200) * np.exp(-t / 0.05) + 0.6 * np.sin(2 * np.pi * (520 - 300 * t) * t) * np.exp(-t / 0.08)
save('henna_mark', daub)
n = int(SR * 0.6); t = np.arange(n) / SR
puff = bandpass(rng.standard_normal(n), 300, 2500) * np.sin(np.pi * np.clip(t / 0.6, 0, 1)) ** 2 * np.exp(-t / 0.4)
save('smoke_puff', puff)
n = int(SR * 0.5); t = np.arange(n) / SR
whirr = (np.sin(2 * np.pi * 180 * t + 3 * np.sin(2 * np.pi * 28 * t)) * 0.6 + bandpass(rng.standard_normal(n), 2000, 5000) * 0.25) * (1 + 0.5 * np.sin(2 * np.pi * 28 * t)) * np.exp(-t / 0.3)
save('top_spin', whirr)
print('ok2')

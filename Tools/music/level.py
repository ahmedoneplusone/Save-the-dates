# Sets each loop to -14.5 LUFS (the old music's loudness in the game) and keeps peaks under -1 dBFS with a limiter
# that treats the loop as a circle, so the seam is untouched.
import sys, json, subprocess, re, numpy as np, soundfile as sf
TARGET, CEIL = -14.5, 10 ** (-1.0 / 20)
def lufs(path):
    o = subprocess.run(['ffmpeg', '-nostats', '-i', path, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr
    return float(re.findall(r'I:\s+(-?[\d.]+) LUFS', o)[-1])
def circular_limiter(x, fs, attack_ms=5, release_ms=80):
    need = np.minimum(1.0, CEIL / (np.abs(x).max(1) + 1e-12))
    if need.min() >= 1.0: return x, 0.0
    a = int(fs * attack_ms / 1000)
    n = len(need); ext = np.r_[need[-a:], need, need[:a]]
    from numpy.lib.stride_tricks import sliding_window_view
    g = sliding_window_view(ext, 2 * a + 1).min(1)              # the gain drops a little before each peak
    rel = np.exp(-1.0 / (fs * release_ms / 1000))
    out = g.copy(); prev = 1.0
    for _ in range(2):                                           # twice round the circle so the start knows the end
        for k in range(n):
            prev = min(g[k], prev * rel + (1 - rel) * 1.0) if g[k] < prev else prev * rel + (1 - rel) * min(1.0, g[k]) if prev < g[k] else prev
            out[k] = prev
    return x * out[:, None], float(20 * np.log10(out.min()))
res = {}
for name in sys.argv[1:]:
    x, fs = sf.read('%s_raw.wav' % name, always_2d=True)
    g = TARGET - lufs('%s_raw.wav' % name)
    x = x * 10 ** (g / 20)
    x, gr = circular_limiter(x, fs)
    sf.write('%s.wav' % name, x.astype(np.float32), fs, subtype='FLOAT')
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', '%s.wav' % name, '-c:a', 'libvorbis', '-q:a', '7', '%s.ogg' % name], check=True)
    d, _ = sf.read('%s.ogg' % name, always_2d=True)
    res[name] = dict(gain_db=round(g, 2), limiter_max_db=round(gr, 2), lufs_ogg=lufs('%s.ogg' % name), peak_ogg_db=round(float(20 * np.log10(np.abs(d).max())), 2),
                     samples_wav=len(x), samples_ogg=len(d), seam_jump=round(float(np.abs(d[0] - d[-1]).max()), 4), typical_step=round(float(np.median(np.abs(np.diff(d[:, 0])))), 4))
    print(name, res[name], flush=True)
json.dump(res, open('levels.json', 'w'), indent=1)

# Cuts a loop at beat positions, blends its tail into the audio just before its start (so the wrap is continuous),
# and measures how much the sound changes at the seam compared with how much it changes on the song's own beats.
import sys, json, numpy as np, soundfile as sf, librosa
FS = 48000
def load(name):
    y, sr = sf.read('src/%s.wav' % name, always_2d=True); assert sr == FS
    return y.astype(np.float64)

def make_loop(y, s_t, e_t, period, xf_beats=0.25, search_ms=8):
    s = int(round(s_t * FS)); e = int(round(e_t * FS)); xf = int(round(xf_beats * period * FS))
    m = y.mean(1)
    ref = m[s - xf:s]
    best, bd = -9, 0
    for d in range(-int(search_ms * FS / 1000), int(search_ms * FS / 1000) + 1, 4):
        seg = m[e + d - xf:e + d]
        c = float(np.dot(seg, ref) / (np.linalg.norm(seg) * np.linalg.norm(ref) + 1e-12))
        if c > best: best, bd = c, d
    e += bd
    loop = y[s:e].copy()
    t = np.linspace(0, 1, xf)[:, None]
    fo, fi = np.cos(t * np.pi / 2), np.sin(t * np.pi / 2)            # equal power
    loop[-xf:] = y[e - xf:e] * fo + y[s - xf:s] * fi
    return loop, best, bd / FS * 1000

def flux_pct(y_orig, loop, period, grid):
    """How the spectral change at the seam ranks among the changes at the song's own beats (0 = smoothest, 100 = the biggest jump)."""
    def flux(x):
        S = np.abs(librosa.stft(x.mean(1).astype(np.float32), n_fft=2048, hop_length=256))
        S = np.log1p(S * 10)
        return np.r_[0, np.maximum(S[:, 1:] - S[:, :-1], 0).sum(0)]
    wrap = np.vstack([loop[-FS * 3:], loop[:FS * 3]])
    fw = flux(wrap); k = int(3 * FS / 256); seam = fw[k - 8:k + 8].max()
    fo = flux(y_orig); vals = []
    for b in grid:
        f = int(b * FS / 256)
        if 8 < f < len(fo) - 8: vals.append(fo[f - 8:f + 8].max())
    vals = np.array(vals)
    # also the spots between beats (a seam should be no worse than an ordinary moment either)
    return float((vals < seam).mean() * 100)

if __name__ == '__main__':
    by = json.load(open('bylen.json'))
    for name in sys.argv[1:]:
        y = load(name); info = by[name]; period = info['period']; grid = np.array(info['grid'])
        rows = []
        for L, (sc, i, j) in sorted(info['best'].items(), key=lambda kv: int(kv[0])):
            L = int(L)
            if L < 24: continue
            loop, corr, shift = make_loop(y, grid[i], grid[j], period)
            p = flux_pct(y, loop, period, grid)
            rows.append((L, sc, i, j, corr, shift, p, len(loop) / FS))
        for L, sc, i, j, corr, shift, p, d in rows:
            print('%s L=%3d (%.1f s) score %.2f  start beat %d  seam corr %.2f shift %+.1f ms  seam jump percentile %3.0f' % (name, L, d, sc, i, corr, shift, p))

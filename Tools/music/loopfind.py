# Finds a beat-aligned loop in each recording: the loop's end leads into the same music its start does.
import sys, json, numpy as np, librosa
SR = 22050
def analyse(path, bpm):
    y, _ = librosa.load(path, sr=SR, mono=True)
    oenv = librosa.onset.onset_strength(y=y, sr=SR, hop_length=256)
    tempo, beats = librosa.beat.beat_track(onset_envelope=oenv, sr=SR, hop_length=256, start_bpm=bpm, tightness=400, units='time')
    # a constant grid fitted to the tracked beats (these songs keep one tempo)
    k = np.arange(len(beats)); A = np.vstack([k, np.ones_like(k)]).T
    period, t0 = np.linalg.lstsq(A, beats, rcond=None)[0]
    resid = beats - (t0 + period * k)
    grid = t0 + period * np.arange(-int(t0 / period), int((len(y) / SR - t0) / period) + 1)
    grid = grid[(grid >= 0) & (grid < len(y) / SR)]
    # beat-synchronous features: chroma (harmony), MFCC (timbre), loudness
    hop = 256
    C = librosa.feature.chroma_cqt(y=y, sr=SR, hop_length=hop)
    M = librosa.feature.mfcc(y=y, sr=SR, n_mfcc=20, hop_length=hop)[1:]
    R = librosa.feature.rms(y=y, frame_length=1024, hop_length=hop)[0]
    fr = librosa.time_to_frames(grid, sr=SR, hop_length=hop)
    def sync(X): return np.stack([X[:, a:b].mean(1) if b > a else X[:, a] for a, b in zip(fr[:-1], fr[1:])], 1)
    Cs, Ms = sync(C), sync(M); Rs = np.array([R[a:b].mean() for a, b in zip(fr[:-1], fr[1:])])
    Cs = Cs / (np.linalg.norm(Cs, axis=0, keepdims=True) + 1e-9)
    Ms = (Ms - Ms.mean(1, keepdims=True)) / (Ms.std(1, keepdims=True) + 1e-9)
    Ms = Ms / (np.linalg.norm(Ms, axis=0, keepdims=True) + 1e-9)
    dbs = 20 * np.log10(Rs + 1e-9); med = np.median(dbs)
    return dict(y=y, grid=grid, period=period, resid=float(np.abs(resid).mean()), Cs=Cs, Ms=Ms, dbs=dbs, med=med)

def best_loop(a, min_beats, step=4, W=4):
    n = a['Cs'].shape[1]; good = a['dbs'] > a['med'] - 4.0       # skip the quiet intro and any fade at the end
    def sim(i, j):
        if i - W < 0 or j + W > n: return -9
        c = (a['Cs'][:, i - W:i + W] * a['Cs'][:, j - W:j + W]).sum(0).mean()
        m = (a['Ms'][:, i - W:i + W] * a['Ms'][:, j - W:j + W]).sum(0).mean()
        l = -abs(a['dbs'][i - W:i + W].mean() - a['dbs'][j - W:j + W].mean()) / 6.0
        return 0.5 * c + 0.5 * m + l
    out = []
    for i in range(W, n - W):
        if not good[i - W:i + W].all(): continue
        for L in range(min_beats, n, step):
            j = i + L
            if j + W > n: break
            if not good[i:j].all(): continue
            out.append((sim(i, j), i, j))
    out.sort(reverse=True)
    return out

if __name__ == '__main__':
    res = {}
    for name, bpm in (('rec1', 112), ('rec2', 112), ('rec3', 89), ('rec4', 89)):
        a = analyse('src/%s.wav' % name, bpm)
        cands = best_loop(a, min_beats=48)
        bpm_fit = 60 / a['period']
        print('%s: tempo %.2f BPM (fit residual %.0f ms), %d beats on the grid' % (name, bpm_fit, a['resid'] * 1000, len(a['grid'])))
        for s, i, j in cands[:6]:
            print('   score %.3f  beats %d-%d (%d beats = %.1f s)  %.2f s -> %.2f s' % (s, i, j, j - i, (j - i) * a['period'], a['grid'][i], a['grid'][j]))
        # the longest loop whose score is within 0.03 of the best
        top = cands[0][0]
        pick = max([c for c in cands if c[0] >= top - 0.03], key=lambda c: (c[2] - c[1], c[0]))
        print('   PICK score %.3f beats %d-%d, %.1f s' % (pick[0], pick[1], pick[2], (pick[2] - pick[1]) * a['period']))
        res[name] = dict(bpm=bpm_fit, period=a['period'], start=float(a['grid'][pick[1]]), end=float(a['grid'][pick[2]]), beats=pick[2] - pick[1], score=pick[0])
    json.dump(res, open('loops.json', 'w'), indent=1)

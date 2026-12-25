import sys, json, numpy as np
sys.argv=['x']; exec(open('loopfind.py').read().split("if __name__ == '__main__':")[0])
def best_by_len(a, W=4, drop=8.0, allow=2):
    n = a['Cs'].shape[1]; good = a['dbs'] > a['med'] - drop
    def sim(i, j):
        c = (a['Cs'][:, i - W:i + W] * a['Cs'][:, j - W:j + W]).sum(0).mean()
        m = (a['Ms'][:, i - W:i + W] * a['Ms'][:, j - W:j + W]).sum(0).mean()
        l = -abs(a['dbs'][i - W:i + W].mean() - a['dbs'][j - W:j + W].mean()) / 6.0
        return 0.5 * c + 0.5 * m + l
    best = {}
    for i in range(W, n - W):
        if (~good[i - W:i + W]).any(): continue
        for L in range(16, n, 4):
            j = i + L
            if j + W > n: break
            if (~good[i:j + W]).sum() > allow: continue
            s = sim(i, j)
            if L not in best or s > best[L][0]: best[L] = (s, i, j)
    return best
res = {}
for name, bpm in (('rec1', 112), ('rec2', 112), ('rec3', 89), ('rec4', 89)):
    a = analyse('src/%s.wav' % name, bpm); b = best_by_len(a)
    print('%s (beat %.3f s): ' % (name, a['period']) + '  '.join('%d:%.2f@%d' % (L, s, i) for L, (s, i, j) in sorted(b.items()) if L >= 24))
    res[name] = {'period': a['period'], 'grid': a['grid'].tolist(), 'best': {L: v for L, v in b.items()}}
json.dump(res, open('bylen.json', 'w'))

import sys, numpy as np, soundfile as sf, soxr
sys.path.insert(0, '/tmp/claude-0/-home-claude/6e8e3615-99ff-5da5-8755-bcf05d1bd992/scratchpad/hilw')
from finalize import finalize
from faster_whisper import WhisperModel
A = '/tmp/claude-0/-home-claude/6e8e3615-99ff-5da5-8755-bcf05d1bd992/scratchpad/pc1/x/Audio/'
O = '/tmp/claude-0/-home-claude/6e8e3615-99ff-5da5-8755-bcf05d1bd992/scratchpad/name3/'
m = WhisperModel("mobiuslabsgmbh/faster-whisper-large-v3-turbo", device="cpu", compute_type="int8")
def hear(x):
    y = soxr.resample(x, 44100, 16000).astype(np.float32); y = np.concatenate([np.zeros(4000, np.float32), y, np.zeros(4000, np.float32)])
    return " ".join(s.text.strip() for s in m.transcribe(y, language="ar", beam_size=5, vad_filter=False)[0])
def rd(n):
    x, sr = sf.read(A + n + '.wav', always_2d=True); return x.mean(1)
def xjoin(a, b, ms=6):
    n = int(ms/1000*44100); w = np.linspace(0, 1, n)
    return np.concatenate([a[:-n], a[-n:]*(1-w) + b[:n]*w, b[n:]])
n1, n2 = rd('voice_name_1'), rd('voice_name_2')
S = lambda t: int(t*44100)
variants = {
  'C': xjoin(n1[:S(0.248)], n2[S(0.018):]),      # أنا (name_1) + حمودي بطل الحارة (name_2, whole)
  'D': xjoin(n1[:S(0.357)], n2[S(0.104):]),      # أنا ح (name_1) + ـمودي بطل الحارة (name_2)
}
for k, y in variants.items():
    raw = O + f'raw_{k}.wav'; sf.write(raw, y.astype(np.float32), 44100, subtype='FLOAT')
    fin = O + f'take_{k}.wav'; finalize(raw, fin)
    g, _ = sf.read(fin); print(k, '->', hear(g))
    sf.write(O + f'game_{k}.wav', soxr.resample(g, 44100, 44100/1.12).astype(np.float32), 44100, subtype='PCM_16')

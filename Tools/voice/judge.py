# Scores every take so the best one per line can be picked without guessing:
#  - Whisper large-v3-turbo (Arabic) transcript, compared with the target words (diacritics/stretching ignored)
#  - phonemes from wav2vec2 XLSR-53 espeak (checks e.g. g vs q, dh vs z, i vs u)
#  - median pitch (a kid is roughly 280-450 Hz when excited) and trimmed length
# Run: .venv\Scripts\python judge.py --dir out\raw   -> prints a table and writes out\report.csv
import argparse, csv, difflib, glob, json, os, re
import numpy as np, soundfile as sf, librosa, torch
from transformers import pipeline, Wav2Vec2ForCTC, Wav2Vec2FeatureExtractor, Wav2Vec2PhonemeCTCTokenizer

ap = argparse.ArgumentParser()
ap.add_argument("--dir", default=r"out\raw")
ap.add_argument("--lines", default="lines.json")
ap.add_argument("--report", default=r"out\report.csv")
ap.add_argument("--match", default="")
ap.add_argument("--nophon", action="store_true")
a = ap.parse_args()

lines = {L["id"]: L for L in json.load(open(a.lines, encoding="utf-8"))}
dev = "cuda"
asr = pipeline("automatic-speech-recognition", model="openai/whisper-large-v3-turbo", torch_dtype=torch.float16, device=dev)
PM = "facebook/wav2vec2-xlsr-53-espeak-cv-ft"
if not a.nophon:
    fe = Wav2Vec2FeatureExtractor.from_pretrained(PM)
    tok = Wav2Vec2PhonemeCTCTokenizer.from_pretrained(PM, do_phonemize=False)
    pm = Wav2Vec2ForCTC.from_pretrained(PM).to(dev).eval()

DIAC = re.compile(r"[ً-ْٰـ]")
def norm(s):
    s = DIAC.sub("", s)
    s = re.sub(r"[^ء-ي ]", "", s)
    for x, y in (("أ", "ا"), ("إ", "ا"), ("آ", "ا"), ("ة", "ه"), ("ى", "ي")): s = s.replace(x, y)
    return re.sub(r"(.)\1+", r"\1", s).strip()

rows = []
for f in sorted(glob.glob(os.path.join(a.dir, "*.wav"))):
    base = os.path.basename(f)
    if a.match and a.match not in base: continue
    lid = base.split("__")[0]
    L = lines.get(lid)
    y, sr = sf.read(f, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    yt, _ = librosa.effects.trim(y, top_db=35)
    y16 = librosa.resample(yt, orig_sr=sr, target_sr=16000)
    txt = asr({"raw": y16, "sampling_rate": 16000}, generate_kwargs={"language": "arabic", "task": "transcribe"})["text"].strip()
    ph = ""
    if not a.nophon:
        with torch.no_grad():
            iv = fe(y16, sampling_rate=16000, return_tensors="pt").input_values.to(dev)
            ph = tok.batch_decode(torch.argmax(pm(iv).logits, -1))[0]
    f0, _, _ = librosa.pyin(y16, fmin=90, fmax=700, sr=16000, frame_length=1024)
    f0 = f0[~np.isnan(f0)]
    f0m = float(np.median(f0)) if len(f0) else 0.0
    target = norm(L["text"]) if L else ""
    sim = difflib.SequenceMatcher(None, norm(txt), target).ratio() if target else 0.0
    rows.append(dict(file=base, line=lid, text=L["text"] if L else "", asr=txt, sim=round(sim, 2), phon=ph,
                     f0=round(f0m), dur=round(len(yt) / sr, 2)))
    print(f"{base:44s} sim={sim:.2f} f0={f0m:4.0f} dur={len(yt) / sr:.2f} | {txt} | {ph}", flush=True)

os.makedirs(os.path.dirname(a.report) or ".", exist_ok=True)
with open(a.report, "w", newline="", encoding="utf-8-sig") as fh:
    w = csv.DictWriter(fh, fieldnames=list(rows[0].keys()) if rows else ["file"])
    w.writeheader(); w.writerows(rows)
print("report:", a.report, len(rows), "takes")

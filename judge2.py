# Scores every take: Whisper large-v3-turbo transcript vs the line (diacritics, hamza forms and stretching ignored),
# phonemes from wav2vec2 XLSR-53 espeak (Najdi sounds: g for ق, ð for ذ, ʕ for ع, ħ for ح), median pitch, length.
# Arabic characters are written as escapes so the file survives any code page.
# python judge2.py --dir out\kid10_A --lines lines2.json --report out\report_kid10_A.csv
import argparse, csv, difflib, glob, json, os, re
import numpy as np, soundfile as sf, librosa, torch
from transformers import pipeline, Wav2Vec2ForCTC, Wav2Vec2FeatureExtractor, Wav2Vec2PhonemeCTCTokenizer

ap = argparse.ArgumentParser()
ap.add_argument("--dir", required=True)
ap.add_argument("--lines", default="lines2.json")
ap.add_argument("--report", required=True)
a = ap.parse_args()

lines = {L["id"]: L for L in json.load(open(a.lines, encoding="utf-8"))}
dev = "cuda"
asr = pipeline("automatic-speech-recognition", model="openai/whisper-large-v3-turbo", torch_dtype=torch.float16, device=dev)
PM = "facebook/wav2vec2-xlsr-53-espeak-cv-ft"
fe = Wav2Vec2FeatureExtractor.from_pretrained(PM)
tok = Wav2Vec2PhonemeCTCTokenizer.from_pretrained(PM, do_phonemize=False)
pm = Wav2Vec2ForCTC.from_pretrained(PM).to(dev).eval()

DIAC = re.compile("[ً-ْٰـ]")
def norm(s):
    s = DIAC.sub("", s.replace("گ", "ق"))
    s = re.sub("[^ء-ي ]", "", s)
    for x, y in (("أ", "ا"), ("إ", "ا"), ("آ", "ا"), ("ة", "ه"), ("ى", "ي")):
        s = s.replace(x, y)
    return re.sub(r"(.)\1+", r"\1", s).strip()

rows = []
for f in sorted(glob.glob(os.path.join(a.dir, "*.wav"))):
    base = os.path.basename(f)
    lid = base.split("__")[0]
    L = lines.get(lid)
    y, sr = sf.read(f, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    yt, _ = librosa.effects.trim(y, top_db=35)
    y16 = librosa.resample(yt, orig_sr=sr, target_sr=16000)
    txt = asr({"raw": y16, "sampling_rate": 16000}, generate_kwargs={"language": "arabic", "task": "transcribe"})["text"].strip()
    with torch.no_grad():
        iv = fe(y16, sampling_rate=16000, return_tensors="pt").input_values.to(dev)
        ph = tok.batch_decode(torch.argmax(pm(iv).logits, -1))[0]
    f0, _, _ = librosa.pyin(y16, fmin=90, fmax=750, sr=16000, frame_length=1024)
    f0 = f0[~np.isnan(f0)]
    f0m = float(np.median(f0)) if len(f0) else 0.0
    target = norm(L["text"]) if L and not L["text"].startswith("(") else ""
    sim = difflib.SequenceMatcher(None, norm(txt), target).ratio() if target else 0.0
    rows.append(dict(file=base, line=lid, text=L["text"] if L else "", asr=txt, sim=round(sim, 2), phon=ph,
                     f0=round(f0m), dur=round(len(yt) / sr, 2)))
with open(a.report, "w", newline="", encoding="utf-8-sig") as fh:
    w = csv.DictWriter(fh, fieldnames=list(rows[0].keys()))
    w.writeheader(); w.writerows(rows)
print("report:", a.report, len(rows), "takes", flush=True)

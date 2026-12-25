# Whisper large-v3-turbo transcripts of every take in a folder, with a similarity to the target sentence
# (diacritics, hamza forms and stretched letters ignored). python asr_check.py DIR TARGET.txt OUT.txt
# (the target and the results go through UTF-8 files: Arabic on a Windows command line turns into ???)
import difflib, glob, os, re, sys
import numpy as np, soundfile as sf, librosa, torch
from transformers import pipeline

folder = sys.argv[1]
target = open(sys.argv[2], encoding="utf-8").read().strip()
report = open(sys.argv[3], "w", encoding="utf-8")
asr = pipeline("automatic-speech-recognition", model="openai/whisper-large-v3-turbo", torch_dtype=torch.float16, device="cuda")

DIAC = re.compile("[ً-ْٰـ]")
def norm(s):
    s = DIAC.sub("", s)
    s = re.sub("[^ء-ي ]", "", s)
    for x, y in (("أ", "ا"), ("إ", "ا"), ("آ", "ا"), ("ة", "ه"), ("ى", "ي")):
        s = s.replace(x, y)
    return re.sub(r"(.)\1+", r"\1", s).strip()

t = norm(target.replace("گ", "ق"))
for f in sorted(glob.glob(os.path.join(folder, "*.wav"))):
    y, sr = sf.read(f, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    y16 = librosa.resample(y, orig_sr=sr, target_sr=16000)
    out = asr({"raw": y16, "sampling_rate": 16000}, generate_kwargs={"language": "arabic", "task": "transcribe"})["text"].strip()
    sim = difflib.SequenceMatcher(None, norm(out), t).ratio()
    report.write(f"{os.path.basename(f):24s} sim={sim:.2f}  {out}\n")
    report.flush()
report.close()

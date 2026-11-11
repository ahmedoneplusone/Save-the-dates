# The same four pronunciation checks as audit_voice.py, run on every take in a folder (new takes, before one is picked).
# python audit_takes.py TAKES_DIR LINES.json OUT.json
import glob, json, os, sys, tempfile
import numpy as np, soundfile as sf, librosa, torch
from transformers import pipeline, Wav2Vec2ForCTC, Wav2Vec2Processor, Wav2Vec2FeatureExtractor, Wav2Vec2PhonemeCTCTokenizer

src, out = sys.argv[1], sys.argv[3]
dev = "cuda" if torch.cuda.is_available() else "cpu"

def load(path):
    y, sr = sf.read(path, dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    yt, _ = librosa.effects.trim(y, top_db=35)
    return librosa.resample(yt, orig_sr=sr, target_sr=16000)

clips = {os.path.basename(p)[:-4]: load(p) for p in sorted(glob.glob(os.path.join(src, "*.wav")))}
res = {c: {} for c in clips}
for c, y in clips.items():
    f0, _, _ = librosa.pyin(y, fmin=90, fmax=750, sr=16000, frame_length=1024)
    f0 = f0[~np.isnan(f0)]
    res[c]["dur"] = round(len(y) / 16000, 2)
    res[c]["f0"] = round(float(np.median(f0))) if len(f0) else 0
print("loaded", len(clips), "takes", flush=True)

asr = pipeline("automatic-speech-recognition", model="openai/whisper-large-v3", torch_dtype=torch.float16, device=dev)
for c, y in clips.items():
    res[c]["whisper"] = asr({"raw": y, "sampling_rate": 16000},
                            generate_kwargs={"language": "arabic", "task": "transcribe"})["text"].strip()
del asr; torch.cuda.empty_cache()
print("1 whisper large-v3 done", flush=True)

CM = "jonatasgrosman/wav2vec2-large-xlsr-53-arabic"
proc = Wav2Vec2Processor.from_pretrained(CM)
ctc = Wav2Vec2ForCTC.from_pretrained(CM).to(dev).eval()
for c, y in clips.items():
    with torch.no_grad():
        iv = proc(y, sampling_rate=16000, return_tensors="pt").input_values.to(dev)
        res[c]["letters"] = proc.batch_decode(torch.argmax(ctc(iv).logits, -1))[0]
del ctc; torch.cuda.empty_cache()
print("2 arabic letters done", flush=True)

PM = "facebook/wav2vec2-xlsr-53-espeak-cv-ft"
fe = Wav2Vec2FeatureExtractor.from_pretrained(PM)
tok = Wav2Vec2PhonemeCTCTokenizer.from_pretrained(PM, do_phonemize=False)
pm = Wav2Vec2ForCTC.from_pretrained(PM).to(dev).eval()
for c, y in clips.items():
    with torch.no_grad():
        iv = fe(y, sampling_rate=16000, return_tensors="pt").input_values.to(dev)
        res[c]["phon"] = tok.batch_decode(torch.argmax(pm(iv).logits, -1))[0]
del pm; torch.cuda.empty_cache()
print("3 espeak phonemes done", flush=True)

from allosaurus.app import read_recognizer
rec = read_recognizer()
tmp = tempfile.mkdtemp()
for c, y in clips.items():
    p = os.path.join(tmp, c + ".wav")
    sf.write(p, y, 16000)
    res[c]["allo"] = rec.recognize(p)
print("4 allosaurus done", flush=True)

json.dump(res, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("DONE", flush=True)

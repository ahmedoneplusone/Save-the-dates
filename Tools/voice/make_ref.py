# Builds ref_kid.wav: ~6 s of the game's current (synthetic) kid voice, 16 kHz mono, used only as a timbre reference
# so the new Najdi takes sound like the same kid. Run: .venv\Scripts\python make_ref.py
import numpy as np, soundfile as sf, librosa, os

SRC = r"C:\Games\Unity\Save the dates\Assets\_Game\Resources\Audio"
CLIPS = ["voice_t1_1", "voice_t1_2", "voice_t2_1", "voice_t3_3", "voice_win_1", "voice_lose_2", "voice_t3_6", "voice_t3_4"]
SR = 16000
parts = []
for c in CLIPS:
    y, sr = sf.read(os.path.join(SRC, c + ".wav"), dtype="float32")
    if y.ndim > 1: y = y.mean(1)
    y = librosa.resample(y, orig_sr=sr, target_sr=SR)
    y, _ = librosa.effects.trim(y, top_db=35)
    parts += [y / (np.abs(y).max() + 1e-9) * 0.7, np.zeros(int(0.22 * SR), np.float32)]
ref = np.concatenate(parts)
sf.write("ref_kid.wav", ref, SR, subtype="PCM_16")
print("ref_kid.wav", round(len(ref) / SR, 2), "s")

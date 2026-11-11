# Source material for the vocal music (update 1.2): designed singers (VoxCPM2 voice design from a description, no
# reference clip, so no real singer is cloned) holding long vowels and saying short chant syllables. The music engine
# (Tools/music) takes each voice's timbre from these and sings composed notes with it. -> out\sing\<voice>_<sound>_s<seed>.wav
import argparse, os, time
import soundfile as sf, torch
from huggingface_hub import snapshot_download

ap = argparse.ArgumentParser()
ap.add_argument("--out", default=r"out\sing")
ap.add_argument("--seeds", default="1,2")
a = ap.parse_args()

VOICES = {
    "bar": "A warm, deep adult male nasheed singer with a rich baritone voice, singing one long steady note softly, smooth and calm, close studio microphone, no echo",
    "ten": "A gentle adult male tenor from the Gulf with a clear, sweet singing voice, holding one long steady note, clean studio recording, no echo",
    "bas": "A low, soft adult male bass voice holding one long dark steady note, calm and round, studio recording, no echo",
    "boy": "A boy treble chorister with a pure, clear, bright singing voice holding one long steady note, studio quality, no echo",
}
SOUNDS = {      # long vowels to sing on, a closed-mouth hum, and short chant syllables for rhythm
    "aa": "آآآآآآآآآآآآآآآآآه",
    "oo": "أووووووووووووووووه",
    "mm": "مممممممممممممممممم",
    "hey": "هَيْ!",
    "ya": "يَا!",
    "ha": "هَا!",
}
CHANT_VOICES = ("bar", "ten")       # the shouts come from the men's section only

base = snapshot_download("openbmb/VoxCPM2")
from lowmem import load_voxcpm
t0 = time.time()
model = load_voxcpm(base, lora_config=None, lora_weights_path=None)
sr = model.tts_model.sample_rate
print("loaded in", round(time.time() - t0, 1), "s, sample rate", sr, flush=True)
os.makedirs(a.out, exist_ok=True)
for v, desc in VOICES.items():
    for s, text in SOUNDS.items():
        if len(s) > 2 and v not in CHANT_VOICES: continue
        for seed in [int(x) for x in a.seeds.split(",")]:
            name = f"{v}_{s}_s{seed}.wav"
            t = time.time()
            torch.manual_seed(seed); torch.cuda.manual_seed_all(seed)
            try:
                wav = model.generate(text="(" + desc + ")" + text, cfg_value=2.0, inference_timesteps=24, max_len=40,
                                     retry_badcase_max_times=2)
            except Exception as e:
                print("FAIL", name, repr(e), flush=True); continue
            sf.write(os.path.join(a.out, name), wav, sr)
            print(f"{name}  {len(wav) / sr:.2f}s  ({time.time() - t:.1f}s)", flush=True)
print("done", flush=True)

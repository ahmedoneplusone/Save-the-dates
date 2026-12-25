# Voice design for the 1.2 teen: VoxCPM2 makes a voice from a description (no reference clip, so nothing dull to copy;
# the model's own 48 kHz output). Each description x seed says one Najdi sentence -> out\design\<d>_s<seed>.wav
import argparse, json, os, time
import soundfile as sf, torch
from huggingface_hub import snapshot_download
from voxcpm.model.voxcpm import LoRAConfig

ap = argparse.ArgumentParser()
ap.add_argument("--out", default=r"out\design")
ap.add_argument("--seeds", default="1,2,3,4")
ap.add_argument("--only", default="")
ap.add_argument("--nolora", action="store_true")
a = ap.parse_args()

DESIGNS = {      # the player asked for a 10-year-old: clearly a boy (not a girl), crisp, nothing muffled
    "k1": "A 10-year-old Saudi boy, clearly a boy's voice and not a girl's, energetic and cheeky, a little hoarse from shouting while playing football in the street, clear close-microphone studio recording",
    "k2": "A ten-year-old Arab boy with a lively, slightly raspy boyish voice, confident and playful, crisp studio quality",
    "k3": "An energetic 10-year-old Saudi boy, natural boyish voice with a full chesty tone, excited, recorded close up in a studio",
    "k4": "A cheeky 10-year-old boy from Riyadh, a street-football kid, bright but boyish voice, clean high-quality recording",
}
# "Hey! I'm the hero of the neighbourhood, come on let's play football, and the dates are on me!" (ق written as گ)
TEXT = "هَلَا وَالله! أَنَا بَطَلْ الحَارَة، يَلَّا نِلْعَب كُورَة، وَالتَّمْر عَلَيّ!"

base = snapshot_download("openbmb/VoxCPM2")
lora_dir = snapshot_download("Wittify/Fasee7-Najdi-Small", allow_patterns=["*.json", "*.safetensors", "*.wav", "README.md"])
info = json.load(open(os.path.join(lora_dir, "lora_config.json"), encoding="utf-8"))
cfg = LoRAConfig(**info["lora_config"]) if info.get("lora_config") else None
from lowmem import load_voxcpm
t0 = time.time()
model = load_voxcpm(base, lora_config=cfg, lora_weights_path=None if a.nolora else lora_dir)
sr = model.tts_model.sample_rate
print("loaded in", round(time.time() - t0, 1), "s, sample rate", sr, flush=True)
os.makedirs(a.out, exist_ok=True)
only = set(x for x in a.only.split(",") if x)
for d, desc in DESIGNS.items():
    if only and d not in only: continue
    for seed in [int(s) for s in a.seeds.split(",")]:
        name = f"{d}{'_nolora' if a.nolora else ''}_s{seed}.wav"
        t = time.time()
        torch.manual_seed(seed); torch.cuda.manual_seed_all(seed)
        try:
            wav = model.generate(text="(" + desc + ")" + TEXT, cfg_value=2.0, inference_timesteps=24, max_len=60,
                                 retry_badcase_max_times=2)
        except Exception as e:
            print("FAIL", name, repr(e), flush=True); continue
        sf.write(os.path.join(a.out, name), wav, sr)
        print(f"{name}  {len(wav) / sr:.2f}s  ({time.time() - t:.1f}s)", flush=True)
print("done", flush=True)

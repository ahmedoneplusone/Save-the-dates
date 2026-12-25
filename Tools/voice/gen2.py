# The kid's lines in the new voice: VoxCPM2 + the Fasee7 Najdi LoRA, the timbre cloned from a designed voice (48 kHz,
# made by design.py: a 10-year-old boy). Two take styles per line (the reference alone, and the reference plus a mood
# hint), a few seeds each. Output: <out>\<id>__v<variant>_<mode>__s<seed>.wav (48 kHz)
import argparse, json, os, time
import soundfile as sf, torch
from huggingface_hub import snapshot_download
from voxcpm.model.voxcpm import LoRAConfig

ap = argparse.ArgumentParser()
ap.add_argument("--lines", default="lines2.json")
ap.add_argument("--ref", default="ref_teen.wav")
ap.add_argument("--out", default=r"out\teen")
ap.add_argument("--modes", default="ref,mood")
ap.add_argument("--seeds", default="1,2,3")
ap.add_argument("--only", default="")
a = ap.parse_args()

MOODS = {        # mood only: the timbre comes from the reference (a 10-year-old boy)
    "excited": "excited boy, shouting happily",
    "sad": "disappointed boy, frustrated groan",
    "effort": "boy kicking a ball hard, short effort shout",
    "laugh": "boy laughing happily",
    "worried": "boy, sudden worried gasp",
    "pleased": "boy, satisfied after a tasty bite",
}

base = snapshot_download("openbmb/VoxCPM2")
lora_dir = snapshot_download("Wittify/Fasee7-Najdi-Small", allow_patterns=["*.json", "*.safetensors", "*.wav", "README.md"])
info = json.load(open(os.path.join(lora_dir, "lora_config.json"), encoding="utf-8"))
cfg = LoRAConfig(**info["lora_config"]) if info.get("lora_config") else None
from lowmem import load_voxcpm
t0 = time.time()
model = load_voxcpm(base, lora_config=cfg, lora_weights_path=lora_dir)
sr = model.tts_model.sample_rate
print("loaded in", round(time.time() - t0, 1), "s, sample rate", sr, flush=True)
os.makedirs(a.out, exist_ok=True)
only = set(x for x in a.only.split(",") if x)
for L in json.load(open(a.lines, encoding="utf-8")):
    if only and L["id"] not in only: continue
    for vi, tts in enumerate(L["tts"]):
        for mode in a.modes.split(","):
            for seed in [int(s) for s in a.seeds.split(",")]:
                name = f"{L['id']}__v{vi}_{mode}__s{seed}.wav"
                if os.path.exists(os.path.join(a.out, name)): continue
                text = tts if mode == "ref" else "(" + MOODS[L["style"]] + ")" + tts
                t = time.time()
                torch.manual_seed(seed); torch.cuda.manual_seed_all(seed)
                try:
                    wav = model.generate(text=text, reference_wav_path=a.ref, cfg_value=2.0, inference_timesteps=24,
                                         max_len=40, retry_badcase_max_times=2)
                except Exception as e:
                    print("FAIL", name, repr(e), flush=True); continue
                sf.write(os.path.join(a.out, name), wav, sr)
                print(f"{name}  {len(wav) / sr:.2f}s  ({time.time() - t:.1f}s)", flush=True)
print("done", flush=True)

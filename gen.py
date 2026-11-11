# Makes Najdi takes of the kid's lines with VoxCPM2 (Apache 2.0) + the Fasee7 Najdi LoRA (Apache 2.0).
# Modes: ref = timbre from ref_kid.wav (our current synthetic kid voice), design = voice described in words,
# refstyle = ref timbre plus a style hint, plain = no conditioning. Output: out\raw\<id>__<mode>__s<seed>.wav
import argparse, json, os, sys, time
import soundfile as sf
from huggingface_hub import snapshot_download
from voxcpm.core import VoxCPM
from voxcpm.model.voxcpm import LoRAConfig

ap = argparse.ArgumentParser()
ap.add_argument("--lines", default="lines.json")
ap.add_argument("--out", default=r"out\raw")
ap.add_argument("--modes", default="ref,design,refstyle")
ap.add_argument("--seeds", default="1,2,3")
ap.add_argument("--only", default="")
ap.add_argument("--nolora", action="store_true")
ap.add_argument("--steps", type=int, default=24)
ap.add_argument("--cfg", type=float, default=2.0)
ap.add_argument("--tag", default="")
ap.add_argument("--variant", type=int, default=-1)
ap.add_argument("--maxlen", type=int, default=40)
a = ap.parse_args()

DESIGN = "A ten-year-old Saudi boy with a high, bright child's voice, very excited, shouting happily while playing"
STYLE = "very excited child, shouting happily"

base = snapshot_download("openbmb/VoxCPM2")
lora_dir = snapshot_download("Wittify/Fasee7-Najdi-Small", allow_patterns=["*.json", "*.safetensors", "*.wav", "README.md"])
info = json.load(open(os.path.join(lora_dir, "lora_config.json"), encoding="utf-8"))
print("lora_config.json:", info, flush=True)
cfg = LoRAConfig(**info["lora_config"]) if info.get("lora_config") else None
t0 = time.time()
import torch
from lowmem import load_voxcpm   # builds on the GPU and streams the weights (this PC has little free RAM)
model = load_voxcpm(base, lora_config=cfg, lora_weights_path=None if a.nolora else lora_dir)
print("loaded in", round(time.time() - t0, 1), "s, sample rate", model.tts_model.sample_rate, flush=True)

os.makedirs(a.out, exist_ok=True)
lines = json.load(open(a.lines, encoding="utf-8"))
only = set(x for x in a.only.split(",") if x)
seeds = [int(s) for s in a.seeds.split(",")]
for L in lines:
    if only and L["id"] not in only: continue
    variants = L["tts"] if isinstance(L["tts"], list) else [L["tts"]]
    for vi, tts in enumerate(variants):
      if a.variant >= 0 and vi != a.variant: continue
      for mode in a.modes.split(","):
        for seed in seeds:
            text, kw = tts, {}
            if mode == "ref": kw["reference_wav_path"] = "ref_kid.wav"
            elif mode == "design": text = "(" + DESIGN + ")" + text
            elif mode == "refstyle": kw["reference_wav_path"] = "ref_kid.wav"; text = "(" + STYLE + ")" + text
            name = f"{L['id']}__v{vi}_{mode}{a.tag}{'_nolora' if a.nolora else ''}__s{seed}.wav"
            t = time.time()
            try:
                torch.manual_seed(seed); torch.cuda.manual_seed_all(seed)   # this voxcpm release has no seed argument
                # max_len caps a runaway take (~0.16 s of audio per step); every line here is under 3 s
                wav = model.generate(text=text, cfg_value=a.cfg, inference_timesteps=a.steps, max_len=a.maxlen,
                                     retry_badcase_max_times=2, **kw)
            except Exception as e:
                print("FAIL", name, repr(e), flush=True); continue
            sf.write(os.path.join(a.out, name), wav, model.tts_model.sample_rate)
            print(f"{name}  {len(wav) / model.tts_model.sample_rate:.2f}s  ({time.time() - t:.1f}s)", flush=True)
print("done", flush=True)

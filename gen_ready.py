# The kid's "ready" sound (update 1.2): a short focused grunt as he settles into his kicking stance while the player
# pulls back to aim. Same voice and setup as his other lines (gen2.py: the designed 10-year-old reference + the Najdi
# LoRA), a few sounds x two styles x three seeds -> out\ready\voice_ready__<n>_<mode>__s<seed>.wav
import json, os, time
import soundfile as sf, torch
from huggingface_hub import snapshot_download
from voxcpm.model.voxcpm import LoRAConfig

REF = "ref_kid10_A.wav"
OUT = r"out\ready"
TEXTS = ["هِمْ!", "هُمْ!", "هَهْ!", "هِيه"]
MOOD = "a boy taking aim before kicking a ball, one short focused grunt through his nose, quiet and determined"

base = snapshot_download("openbmb/VoxCPM2")
lora_dir = snapshot_download("Wittify/Fasee7-Najdi-Small", allow_patterns=["*.json", "*.safetensors", "*.wav", "README.md"])
info = json.load(open(os.path.join(lora_dir, "lora_config.json"), encoding="utf-8"))
cfg = LoRAConfig(**info["lora_config"]) if info.get("lora_config") else None
from lowmem import load_voxcpm
model = load_voxcpm(base, lora_config=cfg, lora_weights_path=lora_dir)
sr = model.tts_model.sample_rate
os.makedirs(OUT, exist_ok=True)
for ti, tts in enumerate(TEXTS):
    for mode in ("mood", "ref"):
        for seed in (1, 2, 3):
            name = f"voice_ready__{ti}_{mode}__s{seed}.wav"
            text = ("(" + MOOD + ")" + tts) if mode == "mood" else tts
            t = time.time()
            torch.manual_seed(seed); torch.cuda.manual_seed_all(seed)
            try:
                wav = model.generate(text=text, reference_wav_path=REF, cfg_value=2.0, inference_timesteps=24,
                                     max_len=20, retry_badcase_max_times=2)
            except Exception as e:
                print("FAIL", name, repr(e), flush=True); continue
            sf.write(os.path.join(OUT, name), wav, sr)
            print(f"{name}  {len(wav) / sr:.2f}s  ({time.time() - t:.1f}s)", flush=True)
print("done", flush=True)

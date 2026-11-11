# Tries each candidate voice on a few game lines (cloned with the Najdi LoRA), to hear them as they would be in the
# game and to check the LoRA keeps the timbre. Output: out\cand\<cand>__<line>.wav
import json, os, sys, time
import soundfile as sf, torch
from huggingface_hub import snapshot_download
from voxcpm.model.voxcpm import LoRAConfig

CANDS = sys.argv[1].split(",")            # e.g. k4_nolora_s3,k2_nolora_s1
LINES = [("t1_1", "يَا سَلَام!"), ("win_1", "فِزْت!"), ("t3_4", "وِشْ هَذَا؟!"), ("t2_2", "گَوِيَّة!")]
base = snapshot_download("openbmb/VoxCPM2")
lora_dir = snapshot_download("Wittify/Fasee7-Najdi-Small", allow_patterns=["*.json", "*.safetensors", "*.wav", "README.md"])
info = json.load(open(os.path.join(lora_dir, "lora_config.json"), encoding="utf-8"))
cfg = LoRAConfig(**info["lora_config"]) if info.get("lora_config") else None
from lowmem import load_voxcpm
model = load_voxcpm(base, lora_config=cfg, lora_weights_path=lora_dir)
sr = model.tts_model.sample_rate
os.makedirs(r"out\cand", exist_ok=True)
for c in CANDS:
    ref = os.path.join(r"out\design", c + ".wav")
    for lid, text in LINES:
        t = time.time()
        torch.manual_seed(1); torch.cuda.manual_seed_all(1)
        wav = model.generate(text=text, reference_wav_path=ref, cfg_value=2.0, inference_timesteps=24, max_len=30,
                             retry_badcase_max_times=2)
        sf.write(os.path.join(r"out\cand", f"{c}__{lid}.wav"), wav, sr)
        print(f"{c}__{lid}  {len(wav) / sr:.2f}s  ({time.time() - t:.1f}s)", flush=True)
print("done", flush=True)

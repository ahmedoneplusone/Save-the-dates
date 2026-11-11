import faulthandler, sys, time, os
faulthandler.enable()
import torch, psutil
print("torch", torch.__version__, torch.cuda.get_device_name(0), "cap", torch.cuda.get_device_capability(0), flush=True)
print("ram free GB", round(psutil.virtual_memory().available / 1e9, 1), flush=True)
x = torch.randn(1024, 1024, device="cuda", dtype=torch.bfloat16); print("bf16 matmul ok", (x @ x).float().mean().item(), flush=True)
from huggingface_hub import snapshot_download
from voxcpm.core import VoxCPM
base = snapshot_download("openbmb/VoxCPM2")
t = time.time()
from lowmem import load_voxcpm
m = load_voxcpm(base)
print("loaded", round(time.time() - t, 1), "s; ram free GB", round(psutil.virtual_memory().available / 1e9, 1), "vram GB", round(torch.cuda.memory_allocated() / 1e9, 2), flush=True)
w = m.generate(text="hello", cfg_value=2.0, inference_timesteps=10, seed=1, max_len=200)
print("gen ok", len(w), flush=True)

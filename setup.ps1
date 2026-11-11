# A Python environment for the kid's Najdi voice: VoxCPM2 (Apache 2.0) with the Fasee7 Najdi LoRA (Apache 2.0),
# run on this PC's GPU. Everything lives in C:\Users\ahmed\alhaq-tts (and the Hugging Face cache); delete the folder to remove it.
$ErrorActionPreference = "Continue"
$uv = "C:\Users\ahmed\AppData\Local\Programs\ComfyUI\resources\uv\win\uv.exe"
$dir = "C:\Users\ahmed\alhaq-tts"
$py = "$dir\.venv\Scripts\python.exe"
Set-Location $dir
"[setup] venv $(Get-Date -Format T)"
& $uv venv "$dir\.venv" --python 3.11 2>&1
"[setup] torch cu128 $(Get-Date -Format T)"
& $uv pip install --python $py torch torchaudio --index-url https://download.pytorch.org/whl/cu128 2>&1 | Select-Object -Last 5
"[setup] voxcpm $(Get-Date -Format T)"
& $uv pip install --python $py voxcpm soundfile huggingface_hub 2>&1 | Select-Object -Last 8
"[setup] check $(Get-Date -Format T)"
& $py -c "import torch, voxcpm; print('torch', torch.__version__, 'cuda', torch.cuda.is_available(), torch.cuda.get_device_name(0) if torch.cuda.is_available() else '')" 2>&1
"[setup] download $(Get-Date -Format T)"
& $py -c "from huggingface_hub import snapshot_download as s; print(s('openbmb/VoxCPM2')); print(s('Wittify/Fasee7-Najdi-Small', allow_patterns=['*.json','*.safetensors','*.wav','README.md']))" 2>&1 | Select-Object -Last 4
"[setup] done $(Get-Date -Format T)"

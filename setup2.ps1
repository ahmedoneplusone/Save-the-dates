# Second try: Python 3.12 so uv reuses the torch 2.11 + CUDA 12.8 wheel already in its cache (no 3 GB download),
# with a long network timeout for everything else.
$ErrorActionPreference = "Continue"
$env:UV_HTTP_TIMEOUT = "900"
$env:HF_HUB_DISABLE_SYMLINKS_WARNING = "1"
$uv = "C:\Users\ahmed\AppData\Local\Programs\ComfyUI\resources\uv\win\uv.exe"
$dir = "C:\Users\ahmed\alhaq-tts"
$py = "$dir\.venv\Scripts\python.exe"
Set-Location $dir
"[setup2] venv $(Get-Date -Format T)"
if (Test-Path "$dir\.venv") { Remove-Item "$dir\.venv" -Recurse -Force }
& $uv venv "$dir\.venv" --python 3.12 2>&1 | Out-String
"[setup2] torch $(Get-Date -Format T)"
for ($i = 1; $i -le 3; $i++) {
  & $uv pip install --python $py "torch==2.11.0+cu128" torchaudio --index-url https://download.pytorch.org/whl/cu128 2>&1 | Select-Object -Last 6 | Out-String
  & $py -c "import torch; assert torch.cuda.is_available(); print('torch ok', torch.__version__)" 2>&1 | Out-String
  if ($LASTEXITCODE -eq 0) { break }
  "[setup2] torch retry $i"
}
"[setup2] voxcpm $(Get-Date -Format T)"
& $uv pip install --python $py voxcpm soundfile huggingface_hub phonemizer 2>&1 | Select-Object -Last 8 | Out-String
"[setup2] check $(Get-Date -Format T)"
& $py -c "import torch, voxcpm; print('torch', torch.__version__, 'cuda', torch.cuda.is_available(), torch.cuda.get_device_name(0))" 2>&1 | Out-String
"[setup2] download $(Get-Date -Format T)"
& $py -c "from huggingface_hub import snapshot_download as s; print(s('openbmb/VoxCPM2')); print(s('Wittify/Fasee7-Najdi-Small', allow_patterns=['*.json','*.safetensors','*.wav','README.md'])); print(s('openai/whisper-large-v3-turbo', allow_patterns=['*.json','*.safetensors','*.txt'])); print(s('facebook/wav2vec2-xlsr-53-espeak-cv-ft'))" 2>&1 | Select-Object -Last 6 | Out-String
"[setup2] done $(Get-Date -Format T)"

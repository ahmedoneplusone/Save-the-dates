# Parallel download of the smaller models while VoxCPM2 is still coming down.
import os
os.environ.setdefault("HF_XET_HIGH_PERFORMANCE", "1")
from huggingface_hub import snapshot_download as s
print(s("Wittify/Fasee7-Najdi-Small", allow_patterns=["*.json", "*.safetensors", "*.wav", "README.md"]), flush=True)
print(s("openai/whisper-large-v3-turbo", allow_patterns=["*.json", "*.safetensors", "*.txt"]), flush=True)
print(s("facebook/wav2vec2-xlsr-53-espeak-cv-ft"), flush=True)
print("dl2 done", flush=True)

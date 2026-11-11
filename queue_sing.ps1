$T = "C:\Users\ahmed\alhaq-tts"
while ($true) { $l = Get-Content "$T\audit.log" -Raw -ErrorAction SilentlyContinue; if ($l -match "DONE|Traceback") { break }; Start-Sleep -Seconds 10 }
Set-Location $T
$env:HF_HUB_DISABLE_SYMLINKS_WARNING = "1"; $env:PYTHONIOENCODING = "utf-8"
& "$T\.venv\Scripts\python.exe" "$T\sing_src.py" *> "$T\sing.log"

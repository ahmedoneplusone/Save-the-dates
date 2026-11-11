$T = "C:\Users\ahmed\alhaq-tts"
while ($true) { $l = Get-Content "$T\sing.log" -ErrorAction SilentlyContinue; if ($l -cmatch "^done$") { break }; Start-Sleep -Seconds 5 }
Set-Location $T
$env:HF_HUB_DISABLE_SYMLINKS_WARNING = "1"; $env:PYTHONIOENCODING = "utf-8"
& "$T\.venv\Scripts\python.exe" "$T\gen_ready.py" *> "$T\ready.log"

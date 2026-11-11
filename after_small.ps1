$dir = "C:\Users\ahmed\alhaq-tts"; Set-Location $dir
while (-not (Select-String -Path "$dir\small.log" -Pattern "ALL DONE" -Quiet)) { Start-Sleep 10 }
$env:HF_HUB_OFFLINE = "1"; $env:PYTHONIOENCODING = "utf-8"
& "$dir\.venv\Scripts\python.exe" audit_takes.py out\small lines_small.json out\small_audit.json 2>&1 | Out-File "$dir\small_audit.log" -Encoding utf8
"AUDIT DONE" | Out-File "$dir\small_audit.log" -Encoding utf8 -Append

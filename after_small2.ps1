$dir = "C:\Users\ahmed\alhaq-tts"; Set-Location $dir
$env:HF_HUB_OFFLINE = "1"; $env:PYTHONIOENCODING = "utf-8"
& "$dir\.venv\Scripts\python.exe" audit_takes.py out\small2 lines_small.json out\small2_audit.json 2>&1 | Out-File "$dir\small2_audit.log" -Encoding utf8
"AUDIT DONE" | Out-File "$dir\small2_audit.log" -Encoding utf8 -Append

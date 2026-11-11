# Runs the command in job.txt (one line of python arguments) in the background; log in job.log
$env:PYTHONIOENCODING = "utf-8"
$env:HF_HUB_OFFLINE = "1"
Set-Location "C:\Users\ahmed\alhaq-tts"
$cmd = (Get-Content "C:\Users\ahmed\alhaq-tts\job.txt" -Raw).Trim()
"[job] $cmd $(Get-Date -Format T)" | Out-File -Encoding utf8 "C:\Users\ahmed\alhaq-tts\job.log"
cmd /c ".\.venv\Scripts\python.exe $cmd >> job.log 2>&1"
"[job] exit $LASTEXITCODE $(Get-Date -Format T)" | Out-File -Append -Encoding utf8 "C:\Users\ahmed\alhaq-tts\job.log"

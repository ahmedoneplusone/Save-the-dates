# Runs a python script from the TTS venv in the background with UTF-8 output and offline HF. Usage:
#   powershell -File run.ps1 <logname> <script.py> [args...]
param([string]$log, [Parameter(ValueFromRemainingArguments = $true)][string[]]$rest)
$env:PYTHONIOENCODING = "utf-8"
$env:HF_HUB_OFFLINE = "1"
Set-Location "C:\Users\ahmed\alhaq-tts"
& ".\.venv\Scripts\python.exe" @rest *> "C:\Users\ahmed\alhaq-tts\$log.log"
"exit $LASTEXITCODE" | Out-File -Append -Encoding utf8 "C:\Users\ahmed\alhaq-tts\$log.log"

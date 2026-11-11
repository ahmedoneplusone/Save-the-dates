# «يمّه!» again, with a clear doubled م (the developer's correction, 11 November). Waits for gen_fix2.ps1 to finish,
# then the same setup: three spellings, two modes, three seeds, and the four-model audit. Log: fix3.log (UTF-8)
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
"waiting for fix2" | Out-File "$dir\fix3.log" -Encoding utf8
while (-not ((Get-Content "$dir\fix2.log" -Raw -Encoding UTF8) -match 'ALL DONE')) { Start-Sleep -Seconds 10 }
& $py gen2.py --lines lines_fix3.json --ref ref_kid10_A.wav --out out\fix3 --seeds "1,2,3" 2>&1 | Where-Object { $_ -match 'wav|loaded|done|FAIL' } | Out-File "$dir\fix3.log" -Encoding utf8 -Append
& $py audit_takes.py out\fix3 lines_fix3.json audit_fix3.json 2>&1 | Where-Object { $_ -match 'done|DONE|loaded|Error|Traceback' } | Out-File "$dir\fix3.log" -Encoding utf8 -Append
("[{0:T}] ALL DONE" -f (Get-Date)) | Out-File "$dir\fix3.log" -Encoding utf8 -Append

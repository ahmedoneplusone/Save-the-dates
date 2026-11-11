# «يمّه!» again, with a clear doubled م (the developer's correction, 11 November). Waits for gen_fix2.ps1 to finish,
# then the same setup: three spellings, two modes, three seeds, and the four-model audit. Log: fix5.log (UTF-8)
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
"waiting for fix2" | Out-File "$dir\fix5.log" -Encoding utf8
& $py gen2.py --lines lines_fix5.json --ref ref_kid10_A.wav --out out\fix5 --seeds "1,2,3,4" 2>&1 | Where-Object { $_ -match 'wav|loaded|done|FAIL' } | Out-File "$dir\fix5.log" -Encoding utf8 -Append
& $py audit_takes.py out\fix5 lines_fix5.json audit_fix5.json 2>&1 | Where-Object { $_ -match 'done|DONE|loaded|Error|Traceback' } | Out-File "$dir\fix5.log" -Encoding utf8 -Append
("[{0:T}] ALL DONE" -f (Get-Date)) | Out-File "$dir\fix5.log" -Encoding utf8 -Append



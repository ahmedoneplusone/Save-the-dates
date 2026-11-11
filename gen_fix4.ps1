# «يمّه!» again, with a clear doubled م (the developer's correction, 11 November). Waits for gen_fix2.ps1 to finish,
# then the same setup: three spellings, two modes, three seeds, and the four-model audit. Log: fix4.log (UTF-8)
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
"waiting for fix2" | Out-File "$dir\fix4.log" -Encoding utf8
& $py gen2.py --lines lines_fix4.json --ref ref_kid10_A.wav --out out\fix4 --seeds "1,2,3" 2>&1 | Where-Object { $_ -match 'wav|loaded|done|FAIL' } | Out-File "$dir\fix4.log" -Encoding utf8 -Append
& $py audit_takes.py out\fix4 lines_fix4.json audit_fix4.json 2>&1 | Where-Object { $_ -match 'done|DONE|loaded|Error|Traceback' } | Out-File "$dir\fix4.log" -Encoding utf8 -Append
("[{0:T}] ALL DONE" -f (Get-Date)) | Out-File "$dir\fix4.log" -Encoding utf8 -Append


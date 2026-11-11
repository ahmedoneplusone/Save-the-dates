$dir = "C:\Users\ahmed\alhaq-tts"; Set-Location $dir
$env:HF_HUB_OFFLINE = "1"; $env:PYTHONIOENCODING = "utf-8"; $py = "$dir\.venv\Scripts\python.exe"
& $py make_small3.py 2>&1 | Out-File "$dir\small3.log" -Encoding utf8
& $py gen2.py --lines lines_small3.json --ref ref_small.wav --out out\small3 --modes mood --seeds "1,2,3,4,5,6,7,8,9,10,11,12" --only t3_2 2>&1 | Where-Object { $_ -match 'wav|loaded|FAIL' } | Out-File "$dir\small3.log" -Encoding utf8 -Append
& $py audit_takes.py out\small3 lines_small3.json out\small3_audit.json 2>&1 | Where-Object { $_ -match 'done|DONE|Error|Traceback' } | Out-File "$dir\small3.log" -Encoding utf8 -Append
"ALL DONE" | Out-File "$dir\small3.log" -Encoding utf8 -Append

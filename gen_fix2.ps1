# New takes for the six lines the developer corrected by ear (11 November): lines_fix2.json, same voice and setup as
# the installed lines, three spellings, two modes, three seeds, one process per line. Then the four-model audit.
# Log: fix2.log (UTF-8)
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
"gen fix2" | Out-File "$dir\fix2.log" -Encoding utf8
foreach ($id in "t1_3", "t2_2", "t2_3", "t3_1", "t3_2", "t3_6") {
    ("[{0:T}] {1}" -f (Get-Date), $id) | Out-File "$dir\fix2.log" -Encoding utf8 -Append
    & $py gen2.py --lines lines_fix2.json --ref ref_kid10_A.wav --out out\fix2 --seeds "1,2,3" --only $id 2>&1 | Where-Object { $_ -match 'wav|loaded|done|FAIL' } | Out-File "$dir\fix2.log" -Encoding utf8 -Append
}
("[{0:T}] audit" -f (Get-Date)) | Out-File "$dir\fix2.log" -Encoding utf8 -Append
& $py audit_takes.py out\fix2 lines_fix2.json audit_fix2.json 2>&1 | Where-Object { $_ -match 'done|DONE|loaded|Error|Traceback' } | Out-File "$dir\fix2.log" -Encoding utf8 -Append
("[{0:T}] ALL DONE" -f (Get-Date)) | Out-File "$dir\fix2.log" -Encoding utf8 -Append

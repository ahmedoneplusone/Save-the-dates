# Records the older-sounding lines again from the little-kid reference (ref_small.wav), mood mode only, four seeds
# (six for «حلو»). No audit here: the takes are picked by pitch and by ear. Log: small.log (UTF-8)
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
"gen small" | Out-File "$dir\small.log" -Encoding utf8
& $py make_small.py 2>&1 | Out-File "$dir\small.log" -Encoding utf8 -Append
& $py gen2.py --lines lines_small.json --ref ref_small.wav --out out\small --modes mood --seeds "1,2,3,4,5,6" --only t1_3 2>&1 | Where-Object { $_ -match 'wav|loaded|done|FAIL' } | Out-File "$dir\small.log" -Encoding utf8 -Append
foreach ($id in "t3_3", "t3_6", "t3_7", "t2_4", "t2_5", "lose_1", "lose_2", "nv_ohhh", "kick_3", "golden", "t2_3", "t3_2", "name_2") {
    & $py gen2.py --lines lines_small.json --ref ref_small.wav --out out\small --modes mood --seeds "1,2,3,4" --only $id 2>&1 | Where-Object { $_ -match 'wav|loaded|done|FAIL' } | Out-File "$dir\small.log" -Encoding utf8 -Append
}
("[{0:T}] ALL DONE" -f (Get-Date)) | Out-File "$dir\small.log" -Encoding utf8 -Append

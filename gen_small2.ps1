# Records the older-sounding lines again from the little-kid reference (ref_small.wav), mood mode only, four seeds
# (six for ??????????). No audit here: the takes are picked by pitch and by ear. Log: small2.log (UTF-8)
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
"gen small" | Out-File "$dir\small2.log" -Encoding utf8


foreach ($id in "golden","lose_2","t3_2","golden","lose_2") {
    & $py gen2.py --lines lines_small.json --ref ref_small.wav --out out\small --modes mood --seeds $(if($script:n++ -lt 3){"5,6,7,8,9,10"}else{"11,12,13,14,15,16"}) --only $id 2>&1 | Where-Object { $_ -match 'wav|loaded|done|FAIL' } | Out-File "$dir\small2.log" -Encoding utf8 -Append
}
("[{0:T}] ALL DONE" -f (Get-Date)) | Out-File "$dir\small2.log" -Encoding utf8 -Append


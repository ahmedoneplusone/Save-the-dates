# New takes for the three lines the pronunciation audit flagged (t1_3, t2_1, lose_4): same voice and setup as the
# installed lines (gen2.py, ref_kid10_A.wav + the Najdi LoRA), spelling variants, four seeds, one process per line
# (VoxCPM's memory grows with every take). Then the four-model audit of every new take. Log: fix.log
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
Set-Content "$dir\fix.log" "gen fix"
foreach ($id in "t1_3", "t2_1", "lose_4") {
    Add-Content "$dir\fix.log" ("[{0:T}] {1}" -f (Get-Date), $id)
    & $py gen2.py --lines lines_fix.json --ref ref_kid10_A.wav --out out\fix --seeds "1,2,3,4" --only $id *>> "$dir\fix.log"
}
Add-Content "$dir\fix.log" ("[{0:T}] audit" -f (Get-Date))
& $py audit_takes.py out\fix lines_fix.json audit_fix.json *>> "$dir\fix.log"
Add-Content "$dir\fix.log" "ALL DONE"

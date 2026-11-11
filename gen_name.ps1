# The kid says his name (two new lines, name_1 and name_2): the same voice and setup as the installed lines
# (gen2.py, ref_kid10_A.wav + the Najdi LoRA), three spellings, four seeds, one process per line. Then the
# four-model pronunciation audit of every take. Log: name.log
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
Set-Content "$dir\name.log" "gen name"
foreach ($id in "name_1", "name_2") {
    Add-Content "$dir\name.log" ("[{0:T}] {1}" -f (Get-Date), $id)
    & $py gen2.py --lines lines_name.json --ref ref_kid10_A.wav --out out\name --seeds "1,2,3,4" --only $id *>> "$dir\name.log"
}
Add-Content "$dir\name.log" ("[{0:T}] audit" -f (Get-Date))
& $py audit_takes.py out\name lines_name.json audit_name.json *>> "$dir\name.log"
Add-Content "$dir\name.log" ("[{0:T}] ALL DONE" -f (Get-Date))

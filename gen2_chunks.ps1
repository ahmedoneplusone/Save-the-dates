param([string]$Ref = "ref_kid10_A.wav", [string]$Out = "out\kid10_A", [int]$Group = 3, [string]$Seeds = "1,2")
# Runs gen2.py a few lines at a time, a fresh process each time: VoxCPM's reference path grows the process's memory
# with every take, and this PC has little to spare. Finished takes are skipped, so it can be re-run. Log: gen2.log
$ErrorActionPreference = "Continue"
$dir = "C:\Users\ahmed\alhaq-tts"
Set-Location $dir
$env:HF_HUB_OFFLINE = "1"
$env:PYTHONIOENCODING = "utf-8"
$py = "$dir\.venv\Scripts\python.exe"
$ids = & $py -c "import json; print(','.join(L['id'] for L in json.load(open('lines2.json', encoding='utf-8'))))"
$ids = $ids.Trim().Split(",")
Set-Content "$dir\gen2.log" "chunks of $Group, ref $Ref"
for ($i = 0; $i -lt $ids.Count; $i += $Group) {
    $only = ($ids[$i..([Math]::Min($i + $Group, $ids.Count) - 1)]) -join ","
    Add-Content "$dir\gen2.log" ("[{0:T}] lines {1}" -f (Get-Date), $only)
    & $py gen2.py --ref $Ref --out $Out --seeds $Seeds --only $only *>> "$dir\gen2.log"
}
Add-Content "$dir\gen2.log" "ALL DONE"

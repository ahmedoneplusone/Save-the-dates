param([Parameter(Mandatory = $true)][ValidateSet("ios", "android")][string]$Kind, [Parameter(Mandatory = $true)][int]$Build)
# Packs an export (Builds/iOS/Xcode or Builds/Android/Gradle) into 45 MB parts and pushes them to the transport branch
# the cloud workflow reads: ios-xcode-<Build> or android-gradle-<Build>. Work folder and log: %TEMP%\alhaq-cloud
$ErrorActionPreference = "Continue"     # git prints progress on stderr; failures are checked by hand
$P = (Resolve-Path "$PSScriptRoot\..\..").Path
$A = "$env:TEMP\alhaq-cloud"
New-Item -ItemType Directory -Force $A | Out-Null
$log = "$A\transport_$Kind.log"
function Log([string]$m) { $line = "{0:HH:mm:ss} {1}" -f (Get-Date), $m; Add-Content -Path $log -Value $line; Write-Host $line }
Set-Content -Path $log -Value ""
if ($Kind -eq "ios") { $src = "$P\Builds\iOS\Xcode"; $name = "xcode"; $branch = "ios-xcode-$Build"; $what = "iOS Xcode project" }
else { $src = "$P\Builds\Android\Gradle"; $name = "gradle"; $branch = "android-gradle-$Build"; $what = "Android Gradle project" }
if (-not (Test-Path $src)) { Log "FAILED: export it first ($src)"; exit 1 }
$origin = (git -C $P remote get-url origin)
$T = "$A\$Kind"
if (Test-Path $T) { Remove-Item $T -Recurse -Force }
New-Item -ItemType Directory -Force $T | Out-Null
$tgz = "$A\$name-$Build.tar.gz"
if (Test-Path $tgz) { Remove-Item $tgz -Force }
Log "packing $src"
& tar.exe -czf $tgz -C $src . 2>&1 | ForEach-Object { Log "tar: $_" }
if (-not (Test-Path $tgz)) { Log "FAILED: no archive"; exit 1 }
$sha = (Get-FileHash $tgz -Algorithm SHA256).Hash.ToLower()
Log ("archive {0:N1} MB sha256 {1}" -f ((Get-Item $tgz).Length / 1MB), $sha)
$chunk = 47185920; $buf = New-Object byte[] $chunk; $parts = @()
$in = [System.IO.File]::OpenRead($tgz)
try {
    $i = 0
    while (($n = $in.Read($buf, 0, $chunk)) -gt 0) {
        $pf = "$T\$name.tar.gz.part{0:D2}" -f $i
        $out = [System.IO.File]::Create($pf); $out.Write($buf, 0, $n); $out.Close()
        $parts += $pf; $i++
    }
} finally { $in.Close() }
Remove-Item $tgz -Force
Log "$($parts.Count) parts"
Set-Location $T
git init -q 2>&1 | Out-Null
git checkout -q --orphan $branch 2>&1 | Out-Null
git remote add origin $origin
$readme = "# $what (build $Build)`n`nUnity export of Save the Dates (Alhaq Al-Tamr), split into parts for the manual cloud workflow.`nRebuild with: cat $name.tar.gz.part* > $name.tar.gz && tar -xzf $name.tar.gz`nSHA-256 of the whole archive: $sha`n`nThis branch is only transport for the cloud build and can be deleted afterwards.`n"
[System.IO.File]::WriteAllText("$T\README.md", $readme, (New-Object System.Text.UTF8Encoding($false)))
git add README.md; git commit -q -m "$what build ${Build}, README" 2>&1 | Out-Null
foreach ($pf in $parts) {
    $leaf = Split-Path $pf -Leaf
    git add $leaf; git commit -q -m "$what part $($leaf.Substring($leaf.Length - 2))" 2>&1 | Out-Null
}
Log "pushing $branch"
$ok = $false
for ($try = 1; $try -le 3 -and -not $ok; $try++) {
    git push --force -u origin $branch 2>&1 | ForEach-Object { Log "git: $_" }
    if ($LASTEXITCODE -eq 0) { $ok = $true } else { Log "push failed (try $try)"; Start-Sleep -Seconds 10 }
}
if ($ok) { Log "PUSHED $branch" } else { Log "FAILED to push"; exit 1 }

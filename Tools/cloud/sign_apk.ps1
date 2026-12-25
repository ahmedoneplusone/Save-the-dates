param([Parameter(Mandatory = $true)][int]$Build)
# Takes the cloud-built APK from the branch android-apk-<Build>, re-signs it here with the Google Play upload key
# (Tools/_signing, which never leaves this PC), saves it as Builds/Android/SaveTheDates-<version>-<Build>.apk and
# pushes the signed copy to the branch android-apk-<Build>-signed. Work folder and log: %TEMP%\alhaq-cloud
$ErrorActionPreference = "Continue"     # git and apksigner print progress on stderr; failures are checked by hand
$P = (Resolve-Path "$PSScriptRoot\..\..").Path
$A = "$env:TEMP\alhaq-cloud"
New-Item -ItemType Directory -Force $A | Out-Null
$log = "$A\sign_apk.log"
function Log([string]$m) { $line = "{0:HH:mm:ss} {1}" -f (Get-Date), $m; Add-Content -Path $log -Value $line; Write-Host $line }
Set-Content -Path $log -Value ""
$unity = ((Get-Content "$P\ProjectSettings\ProjectVersion.txt" | Select-String '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value)
$version = ((Get-Content "$P\ProjectSettings\ProjectSettings.asset" | Select-String '^\s*bundleVersion:\s*(\S+)').Matches[0].Groups[1].Value)
$U = "C:\Program Files\Unity\Hub\Editor\$unity\Editor\Data\PlaybackEngines\AndroidPlayer"
$env:JAVA_HOME = "$U\OpenJDK"
$env:Path = "$U\OpenJDK\bin;" + $env:Path
$bt = (Get-ChildItem "$U\SDK\build-tools" -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
$origin = (git -C $P remote get-url origin)
$W = "$A\apk"
if (Test-Path $W) { Remove-Item $W -Recurse -Force }
New-Item -ItemType Directory -Force $W | Out-Null
Set-Location $W
git init -q 2>&1 | Out-Null
git remote add origin $origin
git fetch -q --depth 1 origin "android-apk-$Build" 2>&1 | ForEach-Object { Log "git: $_" }
git checkout -q FETCH_HEAD -- SaveTheDates.apk 2>&1 | ForEach-Object { Log "git: $_" }
if (-not (Test-Path "$W\SaveTheDates.apk")) { Log "FAILED: no APK on android-apk-$Build"; exit 1 }
Log ("cloud APK {0:N1} MB" -f ((Get-Item "$W\SaveTheDates.apk").Length / 1MB))
& "$bt\zipalign.exe" -P 16 -f 4 SaveTheDates.apk aligned.apk 2>&1 | ForEach-Object { Log "zipalign: $_" }
$s = Get-Content "$P\Tools\_signing\signing.json" -Raw | ConvertFrom-Json
$env:ALHAQ_KS_PASS = $s.password
$name = "SaveTheDates-$version-$Build.apk"
& "$bt\apksigner.bat" sign --ks "$P\Tools\_signing\$($s.keystore)" --ks-key-alias $s.alias --ks-pass env:ALHAQ_KS_PASS --key-pass env:ALHAQ_KS_PASS --out $name aligned.apk 2>&1 | ForEach-Object { Log "apksigner: $_" }
Remove-Item Env:\ALHAQ_KS_PASS
if (-not (Test-Path "$W\$name")) { Log "FAILED: signing"; exit 1 }
& "$bt\apksigner.bat" verify --verbose --print-certs $name 2>&1 | Select-String -Pattern 'Verifies|Verified using|Signer #1 certificate DN|SHA-256 digest|Number of signers' | ForEach-Object { Log "verify: $($_.Line)" }
Copy-Item "$W\$name" "$P\Builds\Android\$name" -Force
Log ("signed APK {0:N1} MB: Builds\Android\{1}" -f ((Get-Item "$W\$name").Length / 1MB), $name)
git checkout -q --orphan "android-apk-$Build-signed" 2>&1 | Out-Null
git rm -q -r --cached . 2>&1 | Out-Null
Remove-Item "$W\SaveTheDates.apk", "$W\aligned.apk", "$W\*.idsig" -Force -ErrorAction SilentlyContinue
$readme = "# Android APK (build $Build), signed`n`n$name is the cloud build re-signed on the PC with the Google Play upload key.`nThis branch is only transport and can be deleted afterwards.`n"
[System.IO.File]::WriteAllText("$W\README.md", $readme, (New-Object System.Text.UTF8Encoding($false)))
git add $name README.md
git commit -q -m "Android APK build $Build, signed with the upload key" 2>&1 | Out-Null
git push --force origin "HEAD:refs/heads/android-apk-$Build-signed" 2>&1 | ForEach-Object { Log "git: $_" }
if ($LASTEXITCODE -eq 0) { Log "PUSHED android-apk-$Build-signed" } else { Log "FAILED to push"; exit 1 }

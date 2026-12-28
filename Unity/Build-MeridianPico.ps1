# For a separate app on the emulator, use .\Build-MeridianPico.ps1 -Action Preview
# Append -VerifyOnly to inspect an existing APK without opening Unity.
# Build uses the project package ID. This script never installs or replaces an app.
[CmdletBinding()]
param(
    [ValidateSet('Check', 'Preview', 'Build', 'Trial')]
    [string]$Action = 'Check',
    [switch]$VerifyOnly,
    [string]$UnityEditor
)

$ErrorActionPreference = 'Stop'
if ($VerifyOnly -and $Action -eq 'Check') {
    throw 'Choose Preview or Build with -VerifyOnly.'
}
$packages = Get-Content -Raw -LiteralPath "$PSScriptRoot/PicoBuild.json" | ConvertFrom-Json
$production = (Get-Content -Raw -LiteralPath "$PSScriptRoot/../game.manifest.json" | ConvertFrom-Json).identifiant
$variants = @($packages.Build, $packages.Preview, $packages.Trial)
if (!$production -or $packages.Build.id -cne $production -or
    @($variants.id | Sort-Object -Unique).Count -ne 3 -or
    @($variants.file | Sort-Object -Unique).Count -ne 3) {
    throw 'Expected the production identifier and three distinct package IDs and APK filenames.'
}
if (-not $UnityEditor) {
    $version = (Select-String -LiteralPath "$PSScriptRoot/ProjectSettings/ProjectVersion.txt" -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
    $UnityEditor = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe"
}
$editorPath = (Get-Item -LiteralPath $UnityEditor).FullName
$android = Join-Path (Split-Path -Parent $editorPath) 'Data/PlaybackEngines/AndroidPlayer'
$tools = Get-ChildItem -LiteralPath "$android/SDK/build-tools" -Directory |
    Where-Object { $_.Name -match '^\d+\.\d+\.\d+$' } |
    Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
if (-not $tools) { throw 'No Android build-tools found in the Unity Android SDK.' }
$tools = $tools.FullName

if (-not $VerifyOnly) {
    $log = Join-Path $PSScriptRoot "Logs/StationPico-$Action.log"
    New-Item -ItemType Directory -Force -Path "$PSScriptRoot/Logs" | Out-Null
    $arguments = @('-batchmode', '-nographics', '-quit', '-projectPath', ('"{0}"' -f $PSScriptRoot),
        '-buildTarget', 'Android', '-executeMethod', "MeridianPicoBuild.$Action", '-logFile', ('"{0}"' -f $log))
    $process = Start-Process -FilePath $editorPath -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "Unity exited with code $($process.ExitCode). See $log" }
    $events = Select-String -LiteralPath $log -SimpleMatch '[StationInvaders PICO]'
    $events | ForEach-Object { Write-Output $_.Line }
    if (-not ($events -match 'Preflight OK')) { throw "No preflight confirmation in $log" }
    if ($Action -eq 'Check') { return }
    if (-not ($events -match 'APK verified')) { throw "No completed APK in $log" }
    if ($Action -in @('Preview', 'Trial') -and -not ($events -match 'Identity restored')) {
        throw "Verify the Android identity in the project. See $log"
    }
}

$variant = $packages.$Action
$apk = (Get-Item -LiteralPath "$PSScriptRoot/Builds/$($variant.file)").FullName
$expected = $variant.id
$title = $variant.title
$details = & "$tools/aapt.exe" dump badging $apk
if ($LASTEXITCODE -ne 0) { throw "Unable to read $apk" }
if (-not ($details -cmatch ("^package: name='{0}'" -f [regex]::Escape($expected))) -or
     $details -cnotcontains "application-label:'$title'") {
    throw "Expected $title ($expected). Do not install this APK over an existing build."
}
if (-not ($details -match "^native-code: .*'arm64-v8a'") -or
    -not ($details -match "^launchable-activity: name='com\.unity3d\.player\.UnityPlayerActivity'")) {
    throw 'Expected ARM64 and UnityPlayerActivity in the Android package.'
}
$manifest = & "$tools/aapt.exe" dump xmltree $apk AndroidManifest.xml
if ($LASTEXITCODE -ne 0 -or -not ($manifest -match '"use\.pxr\.sdk"') -or -not ($manifest -match '"pxr\.sdk\.generation"')) {
    throw 'Missing PICO XR metadata in the Android manifest.'
}
& "$android/OpenJDK/bin/java.exe" -jar "$tools/lib/apksigner.jar" verify $apk
if ($LASTEXITCODE -ne 0) { throw 'Android package signature verification failed.' }
$details | Where-Object { $_ -match '^(package:|application-label:|sdkVersion:|targetSdkVersion:|launchable-activity:|native-code:)' }
Write-Output "PICO metadata and Android signature verified for $apk"

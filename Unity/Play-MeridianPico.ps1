# Run this project's side-by-side preview in the official emulator.
[CmdletBinding()]
param([string]$Avd='Pico_Emulator_6_3',[switch]$UpdatePreview,[switch]$BuildPreview,[switch]$Measure,[switch]$Restart,[switch]$Integration,[switch]$Vision,[switch]$Gum,[switch]$Thrust,[switch]$Props,[switch]$Power,[switch]$Survival,[switch]$Campaign)

$ErrorActionPreference='Stop'
if ($BuildPreview) {
    & "$PSScriptRoot/Build-MeridianPico.ps1" -Action Preview
}

function Invoke-MeridianCli {
    & pico-cli.cmd @args
    if ($LASTEXITCODE -ne 0) { throw "PICO CLI failed during $($args[0]) $($args[1])." }
}
if (Get-Process qemu-system-x86_64 -ErrorAction SilentlyContinue) { throw 'Close the running emulator before starting the preview.' }
Write-Host "Starting $Avd"
try {
    $boot = (Invoke-MeridianCli emulator start --avd $Avd --format json | Out-String) | ConvertFrom-Json
    $device=$boot.data.adbDeviceId
    if ($device -notmatch '^emulator-\d+$') { throw 'No emulator serial in the PICO CLI response.' }
    $deadline=(Get-Date).AddSeconds(30)
    do {
        & adb -s $device shell cmd media_session volume --stream 3 --set 0 2>$null | Out-Null
        if (!$LASTEXITCODE) { break }
        Start-Sleep -Milliseconds 650
    } while ((Get-Date) -lt $deadline)
    if ($LASTEXITCODE) { throw "Could not mute emulator media." }
    & "$PSScriptRoot/../QA/Test-MeridianEmulator.ps1" -Device $device `
        -UpdatePreview:($BuildPreview -or $UpdatePreview) -Tap:$Measure -Measure:$Measure -Restart:($Restart -or $Integration) -Integration:$Integration -Vision:$Vision -Gum:$Gum -Thrust:$Thrust -Props:$Props -Power:$Power -Survival:$Survival -Campaign:$Campaign
} finally {
    Get-Process qemu-system-x86_64 -ErrorAction SilentlyContinue | Stop-Process -Force
}

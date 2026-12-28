# Official emulator, playable preview only. Run after Test-MeridianEmulator.ps1 -Tap.
[CmdletBinding()]
param(
    [ValidatePattern('^emulator-[0-9]+$')][string]$Device = 'emulator-5554',
    [ValidateRange(5,60)][int]$Seconds = 8
)
$ErrorActionPreference='Stop'
$game=(Get-Content -Raw -LiteralPath "$PSScriptRoot/../Unity/PicoBuild.json" | ConvertFrom-Json).Preview.id
function Invoke-ResumeDevice {
    $out = & adb -s $Device @args
    if ($LASTEXITCODE -ne 0) { throw 'The selected virtual device did not accept the command.' }
    $out
}
function Test-PreviewForeground {
    $pattern='(mResumedActivity|topResumedActivity).*'+[regex]::Escape($game)+'/'
    [bool]((Invoke-ResumeDevice shell dumpsys activity activities) -match $pattern)
}
function Read-ResumeEvents {
    @(Invoke-ResumeDevice logcat -d "--pid=$processId" -t 6000 'Unity:I' 'AndroidRuntime:E' '*:S' |
      Where-Object {$_ -match '\[Meridian|FATAL EXCEPTION|Exception:|Shader error'})
}
function Read-Clock([string]$event) {
    $m=[regex]::Match($event,'time=([0-9]+[.,][0-9]+)')
    if(!$m.Success){throw "Missing clock in $event"}
    [double]::Parse($m.Groups[1].Value.Replace(',','.'),[Globalization.CultureInfo]::InvariantCulture)
}
$devices=@(adb devices | Where-Object { $_ -match '^\S+\s+device$' })
if ($devices.Count -ne 1 -or $devices[0] -notmatch "^$Device\s") { throw 'Use one selected emulator with the right controller.' }
if (!(Test-PreviewForeground)) { throw 'Launch the playable preview in the foreground first.' }
$processId = (Invoke-ResumeDevice shell pidof $game).Trim()
if ($processId -notmatch '^\d+$') { throw 'No unique preview process.' }
$events=Read-ResumeEvents
$running=@($events -match 'fps, .*stereo=True eye=[1-9]\d*x[1-9]\d* .* time=')
if (!($events -match '\[Meridian\] departure ') -and (!$running.Count -or (Read-Clock $running[-1]) -le 0)) {
    throw 'Board the station before the resume test.'
}
$before=@($events -match '\[Meridian XR\] (suspended|resumed) time=')
# Send Home to our foreground preview only, without clearing logs or player state.
Invoke-ResumeDevice shell input keyevent KEYCODE_HOME | Out-Null
try {
    Start-Sleep -Seconds $Seconds
    $pauseEvents=@(Read-ResumeEvents | Where-Object { $_ -match '\[Meridian XR\] (suspended|resumed) time=' -and $before -notcontains $_ })
    if (!$pauseEvents.Count -or $pauseEvents[-1] -notmatch 'suspended time=') { throw 'No PICO focus loss reported.' }
} finally {
    if (!(Test-PreviewForeground)) {
        Invoke-ResumeDevice shell am start -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -f 0x10200000 -n "$game/com.unity3d.player.UnityPlayerActivity" | Out-Null
    } elseif ($pauseEvents.Count -and $pauseEvents[-1] -match 'suspended time=') {
        # PICO 6.3 holds its spatial confirmation over the active task.
        # Cancel in the right-controller profile with the default emulator pose.
        & pico-cli.cmd emulator input tap --source controller --hand right --x 0.515 --y 0.590 --hold-ms 200
        if ($LASTEXITCODE -ne 0) {throw 'Unable to cancel the virtual home panel.'}
    }
}
$deadline=(Get-Date).AddSeconds(35)
do {
    Start-Sleep -Milliseconds 550
    if ((Invoke-ResumeDevice shell pidof $game).Trim() -ne $processId) { throw 'Preview restarted. No resume measurement.' }
    $events=Read-ResumeEvents
    $all=@($events -match '\[Meridian XR\] (suspended|resumed) time=')
    $new=@($all | Where-Object { $before -notcontains $_ })
    $resume=@($new -match 'resumed time=')
    if ($resume.Count -gt 0 -and $new[-1] -match 'resumed time=') { break }
} while ((Get-Date) -lt $deadline)
if ($new.Count -lt 2 -or $new[0] -notmatch 'suspended time=' -or $new[-1] -notmatch 'resumed time=') {
    throw "No complete pause and resume. Check the Unity events for process $processId."
}
$pause=Read-Clock $new[0]
$restored=Read-Clock $new[-1]
if ([Math]::Abs($pause-$restored) -gt .05) { throw "Station advanced from $pause to $restored while suspended." }
if (!(Test-PreviewForeground)) {throw 'Preview did not regain foreground.'}
$deadline=(Get-Date).AddSeconds(18)
do {
    Start-Sleep -Seconds 1
    $events=Read-ResumeEvents
    $sample=@($events -match 'fps, .*stereo=True eye=[1-9]\d*x[1-9]\d* .* time=')
    if ($sample.Count -and (Read-Clock $sample[-1]) -gt $restored+.5) {break}
} while ((Get-Date) -lt $deadline)
if (!$sample.Count -or (Read-Clock $sample[-1]) -le $restored+.5) { throw 'No stereo clock advance after resume.' }
if ($events -match 'FATAL EXCEPTION|Exception:|Shader error') { throw 'Check Unity run log for errors.' }
$events | Set-Content -Encoding utf8 "$PSScriptRoot/../Unity/Logs/StationPico/Resume-$processId.log"
$new
$sample[-1]
"Home interruption for $Seconds s. Same process, same station clock, stereo resumed."

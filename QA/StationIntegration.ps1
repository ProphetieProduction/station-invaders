# Runs inside Test-MeridianEmulator's isolated preview session.
function Start-StationProbe([string]$flag) {
    if (!$game.EndsWith('.preview')) { throw 'Only the preview can accept test controls.' }
    & adb -s $Device shell am start -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -n "$game/com.unity3d.player.UnityPlayerActivity" --ez $flag true
    if ($LASTEXITCODE) { throw "Cannot start $flag." }
}
function Wait-StationEvent([string]$serial,[string]$pattern,[int]$count=1,[int]$timeout=32) {
    $deadline=(Get-Date).AddSeconds($timeout)
    do {
        $log=Read-MeridianLog $serial
        if ($log -match 'Exception:|FATAL EXCEPTION|Shader error') { throw "Runtime error in $serial." }
        $hits=@($log -match $pattern)
        if ($hits.Count -ge $count) { return $hits[-1] }
        Start-Sleep -Milliseconds 600
    } while ((Get-Date) -lt $deadline)
    throw "Missing event $count for $pattern in $serial."
}
function Invoke-PauseChoice([int]$row) {
    for ($i=0;$i -lt $row;$i++) { Invoke-ComfortPress 250 }
    Invoke-ComfortPress 1600
}
function Test-StationPause([string]$serial) {
    Invoke-ComfortPress 250
    $opened=Wait-StationEvent $serial '\[Pause\] opened time='
    $state=($opened -split 'opened ')[-1]
    Save-MeridianView 'Paused'
    Invoke-PauseChoice 1
    Wait-StationEvent $serial '\[Pause\] saved '
    Save-MeridianView 'PauseSaved'
    Invoke-PauseChoice 3
    Save-MeridianView 'PauseSettings'
    Invoke-ComfortPress 1600
    Invoke-ComfortPress 1600
    Wait-StationEvent $serial '\[Comfort\] settings saved'
    Invoke-PauseChoice 0
    Wait-StationEvent $serial ([regex]::Escape("[Pause] frozen $state stationary=True scale=0 muted=True"))
    Wait-StationEvent $serial ([regex]::Escape("[Pause] resumed $state"))

    # Load and Main Menu each replace the scene in the same process.
    Invoke-ComfortPress 250
    Wait-StationEvent $serial '\[Pause\] opened time=' 2
    Invoke-PauseChoice 2
    Invoke-ComfortPress 1600
    Wait-StationEvent $serial '\[Checkpoint\] restored ' 2
    Wait-ComfortPanel $serial
    Invoke-ComfortPress 250
    Wait-StationEvent $serial '\[Pause\] opened time=' 3
    Invoke-PauseChoice 4
    Invoke-ComfortPress 1600
    Wait-StationEvent $serial '\[Meridian\] arrival=True stereo=True' 2
    Wait-ComfortPanel $serial
    Save-MeridianView 'BackAtTitle'
    Invoke-ComfortPress 400
    Wait-StationEvent $serial '\[Checkpoint\] restored ' 3
    Invoke-ComfortPress 250
    Wait-StationEvent $serial '\[Pause\] opened time=' 4
    Invoke-PauseChoice 5
    Save-MeridianView 'ConfirmQuit'
    Invoke-ComfortPress 1600
    Start-Sleep -Seconds 4
    $tail=Read-MeridianLog $serial
    if (!($tail -match '\[Pause\] quit confirmed') -or $tail -match 'Exception:|FATAL EXCEPTION') {
        throw 'No clean Quit confirmation.'
    }
    # Android may retain the activity process after the task leaves the foreground.
    if ((adb -s $Device shell dumpsys activity activities) -match ('(mResumedActivity|topResumedActivity).*'+[regex]::Escape($game)+'/')) {
        throw 'Quit left the preview in the foreground.'
    }
    Write-Output 'PASS Pause actions, frozen survival and position, muted listener, return to title and Quit.'
}
function Test-StationSignals {
    adb -s $Device shell am force-stop $game
    if ($LASTEXITCODE) { throw 'Cannot isolate signal test.' }
    Start-StationProbe stationCompProbe
    $deadline=(Get-Date).AddSeconds(20)
    do {
        Start-Sleep -Milliseconds 500
        $serial=Get-MeridianProcess
    } until ($serial -or (Get-Date) -gt $deadline)
    if (!$serial) { throw 'No signal test process.' }
    Wait-StationEvent $serial '\[Meridian\] arrival=True stereo=True' 1 90
    Wait-StationEvent $serial '\[Comp\] receivers=4 CP-01 orb=CP-04 bio=False'
    Wait-ComfortPanel $serial
    Invoke-ComfortPress 400
    Wait-StationEvent $serial '\[Comp test\] dock='
    Wait-StationEvent $serial '\[Comp test\] Bromo ' 1 80
    $log=Read-MeridianLog $serial
    $log -match '\[Comp test\]'
    foreach ($shot in 'CompEcho.png','CompRack.png') {
        & adb -s $Device pull "/sdcard/Android/data/$game/files/$shot" "$evidence/$shot"
    }
    if (!($log -match '\[Comp test\] Pip PASS') -or !($log -match '\[Comp test\] Bromo PASS') -or
        ($log -match '\[Checkpoint\] saved|Exception:|FATAL EXCEPTION')) { throw 'Signal exercise failed.' }
}

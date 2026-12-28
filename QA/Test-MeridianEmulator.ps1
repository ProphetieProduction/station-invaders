# Tests an isolated APK on an already booted PICO emulator.
[CmdletBinding()]
param(
    [ValidatePattern('^emulator-[0-9]+$')][string]$Device = 'emulator-5554',
    [switch]$UpdatePreview,
    [switch]$Tap,
    [switch]$Restart,
    [switch]$Integration,
    [switch]$Vision,
    [switch]$Gum,
    [switch]$Thrust,
    [switch]$Props,
    [switch]$Power,
    [switch]$Survival,
    [switch]$Campaign,
    [switch]$Measure
)
$ErrorActionPreference = 'Stop'
if ($Integration) {
    $Restart=$true
    . "$PSScriptRoot/StationIntegration.ps1"
}
$root = Split-Path -Path $PSScriptRoot -Parent
$variant = (Get-Content -Raw -LiteralPath "$root/Unity/PicoBuild.json" | ConvertFrom-Json).Preview
$game = $variant.id
$apk = Join-Path $root "Unity/Builds/$($variant.file)"
$evidence = Join-Path $root 'Unity/Logs/StationPico'
New-Item -ItemType Directory -Force -Path $evidence | Out-Null
function Invoke-MeridianPico {
    & pico-cli.cmd @args
    if ($LASTEXITCODE -ne 0) { throw "PICO CLI failed on $($args[0]) $($args[1])." }
}
function Wait-ComfortPanel([string]$serial) {
    # The first stereo frame can still show the controller connection hint.
    # Some emulator versions only wake the controller on the first press.
    $deadline = (Get-Date).AddSeconds(12)
    do {
        $state = (Read-MeridianLog $serial) -match '\[Meridian XR\] (suspended|resumed)' | Select-Object -Last 1
        if (!$state -or $state -match 'resumed') { break }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $deadline)
    Start-Sleep -Milliseconds 350
}
function Invoke-ComfortPress([int]$milliseconds) {
    Invoke-MeridianPico emulator input tap --source controller --hand right --x 0.5 --y 0.5 --hold-ms $milliseconds
    Start-Sleep -Milliseconds 850
}
function Get-MeridianProcess {
    $value = & adb -s $Device shell pidof $game
    # Android pidof exits 1 when no process matches. Verify the transport
    # before accepting that result, including after the final force-stop.
    if ($LASTEXITCODE -eq 1 -and !$value) {
        $state = & adb -s $Device get-state
        if ($LASTEXITCODE -or $state -ne 'device') { throw "Lost emulator $Device during process check." }
        return
    }
    if ($LASTEXITCODE -or !$value) { throw "Cannot inspect $game on $Device." }
    return ($value | Select-Object -First 1).Trim()
}
function Read-MeridianLog([string]$serial) {
    $out = & adb -s $Device logcat -d "--pid=$serial" 'Unity:I' 'AndroidRuntime:E' '*:S'
    $out | Set-Content -LiteralPath "$evidence/Unity-$serial.log" -Encoding utf8
    return $out
}
function Save-MeridianView([string]$label) {
    Invoke-MeridianPico capture screenshot --device $Device --spatial --size 1440x900 --replace --out "$evidence/$label.png"
}
# Unity may have just released the bridge. Give it time to reconnect to
# the chosen serial while still rejecting any ambiguous device selection.
$deadline=(Get-Date).AddSeconds(18)
do {
    $devices = @(adb devices | Where-Object { $_ -match '^\S+\s+device$' })
    if ($devices.Count) { break }
    Start-Sleep -Milliseconds 450
} while ((Get-Date) -lt $deadline)
if ($devices.Length -ne 1 -or $devices[0] -notmatch "^$Device\s") {
    throw 'The input CLI needs a single selected emulator. Check adb devices.'
}
if (Get-MeridianProcess) { throw 'A preview is already running. Finish that session first.' }
& "$root/Unity/Build-MeridianPico.ps1" -Action Preview -VerifyOnly
$flags = @('app','install',$apk,'--device',$Device)
if ($UpdatePreview) { $flags += '--replace' }
if ($UpdatePreview -or !(adb -s $Device shell pm path $game)) {
    Invoke-MeridianPico @flags
} else {
    throw 'Preview already installed. Use -UpdatePreview to run the verified APK.'
}
Invoke-MeridianPico emulator input mode controller_right
if ($Power) { $Props=$true }
if ($Props) { $Thrust=$true }
if ($Thrust) { $Gum=$true }
if ($Gum -or $Vision -or $Survival -or $Campaign) {
    . "$PSScriptRoot/StationIntegration.ps1"
    if ($Campaign) {
        & adb -s $Device shell am force-stop $game
        Start-StationProbe stationArtProbe
    }
    elseif ($Survival) { Start-StationProbe stationSurvivalProbe }
    elseif ($Power) { Start-StationProbe stationPowerProbe }
    elseif ($Props) { Start-StationProbe stationPropProbe }
    elseif ($Thrust) { Start-StationProbe stationThrustProbe }
    elseif ($Gum) { Start-StationProbe stationGumProbe }
    else { Start-StationProbe stationVisionProbe }
} else { Invoke-MeridianPico app launch $game --device $Device }
$deadline = (Get-Date).AddSeconds(90)
do {
    Start-Sleep -Seconds 3
    $processId = Get-MeridianProcess
    if ($processId) {
        $events = Read-MeridianLog $processId
        if ($events -match 'Exception:|FATAL EXCEPTION') { break }
        if ($events -match '\[Meridian\] arrival=') { break }
    }
} while ((Get-Date) -lt $deadline)
$events | Select-String '\[Meridian|Exception:|FATAL EXCEPTION|Shader error' | Select-Object -Last 9
if (!$processId -or !($events -match '\[Meridian\] arrival=True stereo=True')) {
    throw "No stereo title frame confirmed. Review $evidence."
}
if ($Campaign) {
    $files="/sdcard/Android/data/$game/files"
    Get-FileHash -LiteralPath $apk | ConvertTo-Json | Set-Content "$evidence/preview-sha256.json"
    $art=Wait-StationEvent $processId '\[Art\] complete' 1 180
    $art
    $missing=@()
    foreach ($name in 'Mara','Idris','Soo','Crew','Garden','Habitat','R12','Galley','Gel','Canopy','Nursery','Rack','Uniform','Profile','Culture','Comparator','Splat','Memory','Rest') {
        & adb -s $Device pull "$files/Art$name.png" "$evidence/Art$name.png"
        if ($LASTEXITCODE) { $missing+=$name }
    }
    & adb -s $Device shell am force-stop $game
    Start-Sleep -Seconds 1
    if(!$missing.Count){
        node "$PSScriptRoot/station-art.cjs" $evidence
        if($LASTEXITCODE){$missing+="art preflight"}
    }
    # All three runs use one installed APK. Keep the game's own storage.
    # In particular, never manufacture the Continue state or copy a save.
    $previousPid=$processId
    $savedSequence=$null
    $failures=@()
    foreach ($run in 'Lift','Continue','Jet') {
        if ($run -eq 'Continue' -and !$savedSequence) { $failures+='no save to resume'; continue }
        $intent=@{Lift='stationCampaignProbe';Continue='stationResumeProbe';Jet='stationReplayProbe'}[$run]
        Start-StationProbe $intent
        $deadline=(Get-Date).AddSeconds(90)
        do {
            Start-Sleep -Seconds 2
            $serial=Get-MeridianProcess
        } until (($serial -match '^\d+$' -and $serial -ne $previousPid) -or (Get-Date) -gt $deadline)
        if ($serial -notmatch '^\d+$' -or $serial -eq $previousPid) { throw "$run failed to start in a new process." }
        Write-Output "Campaign $run starts in $serial after $previousPid"
        $deadline=(Get-Date).AddMinutes(19)
        $seen=@{}
        $last=(Get-Date)
        do {
            Start-Sleep -Seconds 4
            $events=Read-MeridianLog $serial
            foreach ($line in ($events -match '\[Campaign\]')) {
                if ($seen.ContainsKey($line)) { continue }
                $seen[$line]=$true
                $last=Get-Date
                $line
            }
            if ($events -match '\[Campaign\] complete|Exception:|FATAL EXCEPTION|Shader error') { break }
        } while ((Get-Date) -lt $deadline -and ((Get-Date)-$last).TotalSeconds -lt 150)
        Start-Sleep -Seconds 2
        foreach ($line in $seen.Keys) {
            if ($line -match 'capture=(\w+)') {
                $shot="Campaign$($Matches[1]).png"
                & adb -s $Device pull "$files/$shot" "$evidence/$shot"
                if ($LASTEXITCODE) { $missing+=$shot }
            }
        }
        $results=$seen.Keys -join [Environment]::NewLine
        $results | Set-Content -LiteralPath "$evidence/Campaign-$run-$serial.log" -Encoding utf8
        if ($results -notmatch "\[Campaign\] complete pass=True run=$run\b" -or
            ($events -match 'Exception:|FATAL EXCEPTION|Shader error')) { $failures+=$run }
        if ($run -eq 'Lift' -and $results -match 'saved sequence=(\d+)') {
            $savedSequence=$Matches[1]
            if (!($events -match "\[Pause\] saved $savedSequence\b")) { $failures+='no manual save' }
        }
        if ($run -eq 'Continue' -and ($results -notmatch "restored sequence=$savedSequence\b" -or
            !($events -match "\[Checkpoint\] restored $savedSequence\b"))) { $failures+='checkpoint mismatch' }
        & adb -s $Device shell am force-stop $game
        Start-Sleep -Seconds 1
        if (Get-MeridianProcess) { throw "$run did not close." }
        $previousPid=$serial
    }
    if ($art -notmatch 'pass=True' -or $missing.Count -or $failures.Count) {
        throw "Review campaign and art in $evidence. Missing captures $missing. Failed checks $failures"
    }
    Write-Output "Two controller rescues and fresh-process Continue verified for save $savedSequence."
    return
}
if ($Survival) {
    $result=Wait-StationEvent $processId '\[Survival\] complete' 1 180
    $log=Read-MeridianLog $processId
    $log -match '\[Survival\]|\[Glyphs\]'
    foreach ($name in 'Day1','Warning','Closing','Day2','Day3','Sweep','Garden','Venus','Failure','Retry','Eyes') {
        $shot="Survival$name.png"
        & adb -s $Device pull "/sdcard/Android/data/$game/files/$shot" "$evidence/$shot"
        if ($LASTEXITCODE) { throw "Missing $shot." }
    }
    if ($result -notmatch 'pass=True' -or !($log -match '\[Glyphs\] panels=[1-9]\d* words=0')) {
        throw 'Survival or signage check failed.'
    }
    return
}
if ($Gum) {
    $result=Wait-StationEvent $processId '\[Gum\] complete' 1 180
    $shots=@('GumFind.png','GumJam.png','GumJamRight.png','GumArrival.png','GumNursery.png')
    if ($Thrust) {
        $jet=Wait-StationEvent $processId '\[Jet\] complete' 1 180
        $shots+=@('JetIntake.png','JetLift.png','JetLiftRight.png','JetEyes.png','JetRecoil.png','JetLanding.png')
    }
    if ($Props) {
        $gear=Wait-StationEvent $processId '\[Equipment\] complete' 1 180
        $shots+=@('PropsKit.png','PropsBridge.png','PropsCover.png','PropsGrip.png','PropsSound.png')
    }
    if ($Power) {
        $trip=Wait-StationEvent $processId '\[Power\] complete' 1 180
        $shots+=@('PowerCircuit.png','PowerCharged.png','PowerArc.png','PowerArcRight.png','PowerBlackout.png','PowerEyes.png','PowerBot.png','PowerVenus.png','PowerRestored.png')
    }
    $log=Read-MeridianLog $processId
    $log -match '\[Power\]|\[Gum\]|\[Glyphs\]|\[Jet\]|\[Equipment\]'
    foreach ($shot in $shots) {
        & adb -s $Device pull "/sdcard/Android/data/$game/files/$shot" "$evidence/$shot"
        if ($LASTEXITCODE) { throw "Missing $shot." }
    }
    if ($Thrust) {
        # A position check alone missed the old flat grey landing frame.
        Add-Type -AssemblyName System.Drawing
        $image=[System.Drawing.Bitmap]::new("$evidence/JetLanding.png")
        try {
            $edges=0
            for ($y=12;$y -lt $image.Height;$y+=20) {
                for ($x=24;$x -lt $image.Width;$x+=20) {
                    $delta=$image.GetPixel($x,$y).GetBrightness()-$image.GetPixel(($x-20),$y).GetBrightness()
                    if ([Math]::Abs($delta) -gt .055) { $edges++ }
                }
            }
            Write-Host "R-12 landing contrast edges: $edges"
            if ($edges -lt 95) { throw 'Obstructed view on arrival at R-12.' }
        } finally { $image.Dispose() }
    }
    if ($Power -and $trip -notmatch 'pass=True') { throw 'Power checks failed.' }
    if ($Props -and $gear -notmatch 'pass=True') { throw 'Equipment checks failed.' }
    if ($Thrust -and $jet -notmatch 'pass=True') { throw 'Jet route failed.' }
    if ($result -notmatch 'pass=True' -or !($log -match '\[Glyphs\] panels=[1-9]\d* words=0')) {
        throw 'Gum route or signage check failed.'
    }
    return
}
if ($Vision) {
    Wait-StationEvent $processId '\[Vision\] complete' 1 360
    $rows = (Read-MeridianLog $processId) -match '\[Vision\] sample'
    $rows
    foreach ($area in 'Venus','Dock','Upper','Garden','Nursery') {
        foreach ($mode in 'Full','Short') {
            if ($area -eq 'Venus' -and $mode -eq 'Short') { continue }
            $shot="Vision$area$mode.png"
            & adb -s $Device pull "/sdcard/Android/data/$game/files/$shot" "$evidence/$shot"
            if ($LASTEXITCODE) { throw "Missing $shot." }
        }
    }
    if ($rows.Count -ne 9 -or ($rows -match 'valid=False')) { throw 'Invalid stereo focus comparison.' }
    return
}
Start-Sleep -Seconds 3
$setup = [bool]($events -match '\[Comfort\] settings opened')
if ($Restart -or ($Tap -and $setup)) {
    Wait-ComfortPanel $processId
    if (!$setup) { Invoke-ComfortPress 1600 }
    Save-MeridianView 'Turning'
    # Exercise non-default choices only on the first restart test. Leave an
    # existing preview profile intact on later runs.
    $change = $setup -and $Restart
    if ($change) { Invoke-ComfortPress 250 }
    Invoke-ComfortPress 1600
    if ($change) { Invoke-ComfortPress 250 }
    Save-MeridianView 'Motion'
    Invoke-ComfortPress 1600
    $events = Read-MeridianLog $processId
    if (!($events -match '\[Comfort\] settings saved') -or ($events -match '\[Meridian\] departure ')) {
        throw 'Comfort setup did not return to the title.'
    }
    $profiles = @($events -match '\[Comfort\] loaded snap=')
    $profile = ($profiles[-1] -split 'loaded ')[-1]
    if ($profiles.Count -lt 2 -or $profiles[0] -notmatch 'loaded snap=(0|15|30|45) reduced=(True|False)') {
        throw 'Missing comfort preferences before or after setup.'
    }
    $angle = [int]$Matches[1]
    $reduced = $Matches[2] -eq 'True'
    if ($change) {
        $angle = ($angle + 15) % 60
        $reduced = !$reduced
    }
    if ($profile -ne "snap=$angle reduced=$reduced") {
        throw "Unexpected comfort settings after setup: $profile"
    }
}
Save-MeridianView 'Arrival'
if ($Tap -or $Restart) {
    Invoke-MeridianPico emulator input tap --source controller --hand right --x 0.5 --y 0.5 --hold-ms 600
    Start-Sleep -Seconds 8
    Save-MeridianView 'Boarding'
    $events = Read-MeridianLog $processId
    $events | Select-String '\[Meridian|Exception:|FATAL EXCEPTION|Shader error' | Select-Object -Last 9
    if (!($events -match '\[Meridian\] departure ') -or !(Get-MeridianProcess)) { throw 'No controller-driven departure confirmed.' }
}
if ($Measure) {
    # The first ten-second sample includes startup. Wait for a full second window.
    $deadline = (Get-Date).AddSeconds(35)
    do {
        Start-Sleep -Seconds 2
        if ((Get-MeridianProcess) -ne $processId) { throw 'Preview exited or restarted during measurement.' }
        $events = Read-MeridianLog $processId
        $frames = @($events -match '\[Meridian\] .+ fps, max frame .*XR True stereo=True')
    } until ($frames.Count -ge 2 -or (Get-Date) -gt $deadline)
    if ($frames.Count -lt 2) { throw "Missing two stereo performance samples. Review $evidence." }
    $frames | Select-Object -First 2
    $events -match '\[Meridian\] budget room=' | Select-Object -Last 1
}
if ($Restart) {
    if (!($events -match ([regex]::Escape("[Comfort] playing $profile")))) {
        throw 'Gameplay did not receive the selected comfort preferences.'
    }
    # Wait for a real autosave beyond the initial spawn, then kill only the preview.
    $deadline = (Get-Date).AddSeconds(120)
    do {
        Start-Sleep -Seconds 2
        $events = Read-MeridianLog $processId
        $writes = @($events -match '\[Checkpoint\] saved \d+ time=[1-9]')
    } until ($writes.Count -or (Get-Date) -gt $deadline)
    if (!$writes.Count) { throw 'No campaign autosave after boarding.' }
    adb -s $Device shell am force-stop $game
    if ($LASTEXITCODE) { throw 'Cannot stop preview.' }
    $last = ((Read-MeridianLog $processId) -match '\[Checkpoint\] saved ' | Select-Object -Last 1)
    $expected = ($last -split '\[Checkpoint\] saved ')[-1]
    if ($Integration) { Start-StationProbe stationPauseProbe }
    else { Invoke-MeridianPico app launch $game --device $Device }
    $deadline = (Get-Date).AddSeconds(90)
    do {
        Start-Sleep -Seconds 2
        $second = Get-MeridianProcess
        if ($second -and $second -ne $processId) {
            $events = Read-MeridianLog $second
            if ($events -match '\[Meridian\] arrival=True stereo=True') { break }
        }
        if ((Get-Date) -gt $deadline) { throw 'No stereo title on restart.' }
    } while ($true)
    Start-Sleep -Seconds 3
    Wait-ComfortPanel $second
    Save-MeridianView 'Continue'
    Invoke-MeridianPico emulator input tap --source controller --hand right --x 0.5 --y 0.5 --hold-ms 600
    Start-Sleep -Seconds 8
    $events = Read-MeridianLog $second
    if (!$expected -or !($events -match ([regex]::Escape("[Checkpoint] restored $expected"))) -or
        !($events -match '\[Meridian\] departure ') -or (Get-MeridianProcess) -ne $second) {
        throw "Continue did not restore $expected"
    }
    if (($events -match '\[Comfort\] settings opened') -or
        !($events -match ([regex]::Escape("[Comfort] playing $profile")))) {
        throw "Continue did not preserve $profile"
    }
    Write-Output "Comfort verified across restart with $profile"
    Save-MeridianView 'Restored'
    Write-Output "Continue verified across processes $processId and $second with $expected"
}
if ($events -match 'Exception:|FATAL EXCEPTION|Shader error') { throw 'Inspect runtime errors.' }
if ($Integration) {
    try { Test-StationPause $second }
    finally { Test-StationSignals }
}
Write-Output "Spatial evidence and player log in $evidence"

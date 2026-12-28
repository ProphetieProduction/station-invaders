# PICO QA only. -PrepareOnly prints the selected tape without accessing the device.
# For playback use a running official AVD and Build-MeridianPico.ps1 -Action Trial.
[CmdletBinding()]
param(
    [ValidatePattern('^emulator-[0-9]+$')][string]$Device = 'emulator-5554',
    [string]$Route = "$PSScriptRoot/MeridianTraversal.txt",
    [switch]$Install,
    [switch]$ReleaseLift,
    [switch]$Capture,
    [switch]$Solo,
    [switch]$Sampling,
    [switch]$FollowNoor,
    [switch]$Hitchhiker,
    [switch]$Clouds,
    [switch]$ThroughClouds,
    [ValidateSet('Auto','Full')][string]$ProfileCrew,
    [switch]$CompareHull,
    [switch]$PrepareOnly
)
$ErrorActionPreference='Stop'

function ConvertTo-SoloRoute([string]$Tape) {
    # Only diverge where the one-stick player must make a different move.
    # Keep the source recording authoritative for everything else. Fail early
    # on a changed approach, rather than replaying part of a two-hand tape.
    $moves = @($Tape -split '\r?\n' | Where-Object { $_ -match '^(\d+|home$)' })
    $steps = '|' + ($moves -join '|') + '|'
    function Set-Approach([string]$From,[string]$To) {
        $old = "|$From|"
        $index = $steps.IndexOf($old)
        if ($index -lt 0 -or $index -ne $steps.LastIndexOf($old)) {
            throw "Expected one solo approach matching $From"
        }
        $steps.Replace($old,"|$To|")
    }
    # Turn at 60 deg/s and coast for five frames. Back up to the edge of
    # Brine's contacts. Flattening for the whole crossing would dry the film.
    $steps = Set-Approach '26|530 W|210 A|2 Q|8|1125 D' '6|530 W|45 Turn:90|5|160 S|2 Q|28|1075 W|45 Turn:-90|5'
    # Face the drop on Aster's ledge. Restore the heading during the jump.
    $steps = Set-Approach '30|2 Q|30|146 A|1 A Space|190' '5|2 Q|5|45 Turn:-90|5|146 W|1 W Space|98|45 Turn:90|47'
    # Grip plays the high note near the seal. Walk in facing the lights
    # and turn back only after the three notes have opened the passage.
    $steps = Set-Approach '163 A|8' '45 Turn:-90|5|163 W|8'
    $steps = Set-Approach '92|1095 W|10|2 Q|38' '45 Turn:90|5|1095 W|10|2 Q|30'
    # A sheltered wait advances the schedule 18 times faster. Adjust those
    # waits to preserve the exercise slot and the crew's second-day schedule.
    $steps = Set-Approach 'home|37 T|15|15|297 D|10|297 A|12' 'home|35 T|16|45 Turn:90|5|297 W|10|297 S|45 Turn:-90|5'
    $steps = Set-Approach '10|91 D|10' '45 Turn:90|5|91 W|45 Turn:-90|5'
    $steps = Set-Approach '652 T|10|234 S' '645 T|18|234 S'
    # -90 - 56.5 degrees faces the same two grips as the original +213.5.
    # Tap at neutral on the last idle frame. Release while pointing at the
    # first anchor, then pivot the same hand to the second and pull back.
    $steps = Set-Approach '81 A|15|61 RightArrow|30' '45 Turn:-90|5|81 W|15|26 Turn:-56.5|14|1 Pin'
    $steps = $steps.Replace(' !L','')
    $steps = Set-Approach '12|41 D|12|2 Q|90|26 RightArrow|434' '45 Turn:90|5|41 W|12|2 Q|78|434'
    if ($steps -match '\|\d+ [AD]\|') { throw 'Unconverted lateral move in the solo route.' }
    "solo-right`n" + $steps.Trim('|').Replace('|',"`n") + "`n"
}

if ($Hitchhiker -and ($FollowNoor -or $ReleaseLift)) {
    throw 'The post-hatch encounter has its own endpoint. Choose one route.'
}
if (($Clouds -or $ThroughClouds) -and ($FollowNoor -or $Hitchhiker -or ($Clouds -and ($ThroughClouds -or $ReleaseLift)))) {
    throw 'Choose one observation route, or use -ThroughClouds with a regular mission.'
}
if ($Sampling) {
    if ($FollowNoor -or $Clouds -or $ThroughClouds -or $Solo -or $Hitchhiker -or $ReleaseLift -or $PSBoundParameters.ContainsKey('Route')) {
        throw 'Sampling stages three dual-controller encounters. Choose only -Sampling.'
    }
    $script = if ($Capture) { "sampling capture`n40" } else { "sampling`n40" }
} elseif ($FollowNoor) {
    if ($ReleaseLift -or $PSBoundParameters.ContainsKey('Route')) {
        throw 'The short Noor walk ends in the garden. Use -ReleaseLift or -Route with the mission instead.'
    }
    # One physical turn, coast, approach from the boarding circle and continue
    # straight at full height. The delayed start leaves room to see her hand.
    $script = @(
        if ($Solo) { 'solo-right' }
        if ($Capture) { 'follow-noor capture' } else { 'follow-noor' }
        '40'
        '2 Enter'
        '3'
        '20 Turn:-31.5'
        '128'
        '455 W'
    ) -join "`n"
} else {
    if (!(Test-Path -LiteralPath $Route)) { throw 'No input route' }
    # Replace an idle portrait with a compass tap. Same number of simulation steps.
    $script = (Get-Content -Raw -LiteralPath $Route) -replace '(?m)^48 B\s*$',"2 Guide`n46"
    if ($Solo) { $script = ConvertTo-SoloRoute $script }
}
if ($Hitchhiker) {
    # Keep the complete garden recording until the boarding command at n=6042.
    # The dual route reaches the landing 42 cm farther north. Use the same
    # rendezvous time by shortening its neutral wait by the extra travel time.
    $parts = @($script -split '(?m)(?<=\n)2 Q\r?\n201\r?$')
    if ($parts.Count -ne 2 -or $parts[0] -notmatch '325 S\r?\n14\r?\n$') {
        throw 'Expected the single boarding command after the nursery.'
    }
    $script = @(
        if ($Capture) { 'hitchhiker capture' } else { 'hitchhiker' }
        $parts[0].TrimEnd()
        if ($Solo) { '650 S' } else { '692 S' }
        '10'
        '85 Turn:-170'
        '5'
        # Fold the compass opened on the boarding circle. WatchingNoor
        # then yields the foreground to the passenger during her approach.
        '2 Guide'
        if ($Solo) { '854' } else { '812' }
        '94 W'
        '100'
        '40 LeftShift'
        '145'
    ) -join "`n"
}
if ($Clouds -or $ThroughClouds) {
    # Gate the scene on a real trigger hold. Keep holding through the first
    # garden frame. The first idle frame releases, the second resumes play.
    $opening=@(
        if ($Solo) { 'solo-right' }
        if ($Clouds) { if ($Capture) { 'clouds capture' } else { 'clouds' } }
        '40'
        '19 W'
        '76'
        '40 LeftShift'
        '210'
        '465 !R'
    )
    if ($Clouds) {
        $script=($opening+@('12','62 W')) -join "`n"
    } else {
        $remaining=@($script -split '\r?\n' | Where-Object { $_ -match '^(\d+|home$)' })
        if ($remaining[0] -ne '40' -or $remaining[1] -ne '2 Enter') { throw 'Unexpected launch inputs' }
        $script=($opening+@('3')+$remaining[2..($remaining.Count-1)]) -join "`n"
    }
}
if ($ReleaseLift) {
    # Tap once on the upper car and wait in place. Keep the crew schedule comparable.
    if ($script -notmatch '(?m)^672\r?$') { throw 'Missing 672-tick wait on the upper lift.' }
    $prefix = ($script -split '(?m)^672\r?$',2)[0]
    $liftTick = 0
    foreach ($line in $prefix.Split("`n")) {
        if ($line -match '^(\d+)') { $liftTick += [int]$Matches[1] }
    }
    $descentSeen = $false
    $script = $script -replace '(?m)^672\r?$',"2 Q`n670"
}
if ($CompareHull -and $ProfileCrew) { throw 'Choose one profiling mode.' }
$timingMode=if ($CompareHull) { 'Hull' } else { $ProfileCrew }
if ($timingMode) {
    if (!$Solo -or !$ReleaseLift -or $Capture -or $Clouds -or $Hitchhiker -or $FollowNoor -or $ThroughClouds) {
        throw 'Use -ProfileCrew Auto or Full, or -CompareHull, with -Solo -ReleaseLift and no captures or alternate routes.'
    }
    $script = "profile-$($timingMode.ToLowerInvariant())`n$script"
}
if ($PrepareOnly) { Write-Output $script; return }
$root = Split-Path -Path $PSScriptRoot -Parent
$variant = (Get-Content -Raw -LiteralPath "$root/Unity/PicoBuild.json" | ConvertFrom-Json).Trial
$game = $variant.id
$apk = Join-Path $root "Unity/Builds/$($variant.file)"
$folder = "/sdcard/Android/data/$game/files"
$evidence = Join-Path $root ("Unity/Logs/StationPico/Route-" + (Get-Date -Format 'yyMMdd-HHmmss'))
New-Item -ItemType Directory -Force -Path $evidence | Out-Null
$trace = Join-Path $evidence 'Run.log'
Write-Output $evidence
function Invoke-RouteAdb {
    & adb -s $Device @args
    if ($LASTEXITCODE -ne 0) { throw "adb failed on $($args[0])" }
}
$ready=(Get-Date).AddSeconds(15)
do {
    $online=(& adb devices | Where-Object { $_ -match "^$Device\s+device$" })
    if (!$online) { Start-Sleep -Milliseconds 500 }
} until ($online -or (Get-Date) -gt $ready)
if (!$online) { throw 'The chosen emulator is not running.' }
if (& adb -s $Device shell pidof $game) { throw "Close the QA app before starting a fresh route." }
if ($Install) {
    & "$root/Unity/Build-MeridianPico.ps1" -Action Trial -VerifyOnly
    & pico-cli.cmd app install $apk --device $Device --replace
    if ($LASTEXITCODE -ne 0) { throw 'Trial installation failed.' }
}
if (!(Invoke-RouteAdb shell pm path $game)) { throw 'Install the Trial build first.' }
$inputPath = Join-Path $evidence 'MeridianTraversal.txt'
[System.IO.File]::WriteAllText($inputPath, $script, [System.Text.UTF8Encoding]::new($false))
Invoke-RouteAdb shell mkdir -p $folder
Invoke-RouteAdb push $inputPath "$folder/MeridianTraversal.txt"
& pico-cli.cmd emulator input mode controller_right
if ($LASTEXITCODE -ne 0) { throw 'Controller mode unavailable.' }
& pico-cli.cmd app launch $game --device $Device
if ($LASTEXITCODE -ne 0) { throw 'Trial launch failed.' }
$deadline=(Get-Date).AddSeconds(70)
do {
    Start-Sleep -Seconds 1
    $serial = & adb -s $Device shell pidof $game
} until ($serial -or (Get-Date) -gt $deadline)
if (!$serial) { throw 'No Unity player process' }
$serial=$serial.Trim()
$deadline=(Get-Date).AddMinutes(18)
$seen=[System.Collections.Generic.HashSet[string]]::new()
$frames = [ordered]@{Berth=95;Brine=1750;Plume=3420;Vault=4320;Nursery=5624;Pollen=6320;Laboratory=6900;Isolation=8690;Sling=10600;Landing=10910;Upper=11370;Witness=13120;Passengers=13420;Small=13950;Echo=14095;Answer=14276}
if ($Solo) {
    $pinSeen = $launchSeen = $false
    $frames.Laboratory += 34
    $frames.Isolation += 152
    # Nine fewer fast-wait frames mean 153 extra real frames.
    foreach ($name in @('Sling','Landing','Upper','Witness','Passengers','Small','Echo','Answer')) {
        $frames[$name] += 153
    }
}
if ($ThroughClouds) {
    foreach ($name in @($frames.Keys)) { $frames[$name] += 811 }
}
$observation = $Sampling -or $Clouds -or $FollowNoor -or $Hitchhiker
if ($observation) {
    $photos = [Collections.Generic.List[string]]::new()
    # The trial captures its actual left eye at each event. Keep a separate
    # spatial view as a check on devices that do not expose the XR backbuffer.
    $frames = [ordered]@{NoorSpatial=360;NoorHandSpatial=435}
    if ($Sampling) {
        $frames = [ordered]@{}
        $observer='SAMPLE'
        $resultName='Sampling'
    } elseif ($Clouds) {
        $frames = [ordered]@{FamilySpatial=90;RingSpatial=350;LabSpatial=525;CarrySpatial=630}
        $observer='CLOUD'
        $resultName='Clouds'
    } elseif ($Hitchhiker) {
        $frames = [ordered]@{GuestSpatial=7680;GuestFarewell=7890}
        $observer='GUEST'
        $resultName='Hitchhiker'
    } else {
        $observer='NOOR'
        $resultName='Noor'
    }
}
$last=0
do {
    if ($timingMode) {
        # No screenshots to synchronize. Poll less often and survive a brief ADB disconnect.
        Start-Sleep -Seconds 8
        for ($attempt=0; $attempt -lt 4; $attempt++) {
            try {
                $log = Invoke-RouteAdb logcat -d "--pid=$serial" 'Unity:I' 'AndroidRuntime:E' '*:S'
                $current = Invoke-RouteAdb shell pidof $game
                break
            } catch {
                if ($attempt -eq 3) { throw }
                Start-Sleep -Seconds 2
            }
        }
        if ("$current".Trim() -ne $serial) { throw 'Trial process changed during profiling.' }
    } else {
        if ($Sampling -or $Clouds -or $FollowNoor -or ($Hitchhiker -and $last -gt 7200)) { Start-Sleep -Milliseconds 220 } else { Start-Sleep -Milliseconds 1100 }
        $log = Invoke-RouteAdb logcat -d "--pid=$serial" -t 2100 'Unity:I' 'AndroidRuntime:E' '*:S'
    }
    foreach ($entry in $log) {
        if ($entry -notmatch '\[Orbit QA\]|\[Meridian|Exception:|FATAL EXCEPTION|Shader error' -or !$seen.Add($entry)) { continue }
        Add-Content -LiteralPath $trace -Value $entry -Encoding UTF8
        if ($observation -and $entry -match "\[Orbit QA\] $observer photo=((?:Noor|Guest|Cloud|Sample)-[0-9A-F]+-[a-zA-Z]+\.png)") {
            $photos.Add($Matches[1])
        }
        if ($observation -and $entry -match "\[Orbit QA\] $observer \w+ n=(\d+)") { $last = [int]$Matches[1] }
        if ($observation -and $entry -match "\[Orbit QA\] (PASS|FAIL) $resultName ") {
            $passed = $Matches[1] -eq 'PASS'
            if ($Capture) {
                foreach ($name in $photos) {
                    # Android writes ScreenCapture results asynchronously.
                    $saved = Join-Path $evidence $name
                    for ($attempt=0; $attempt -lt 3; $attempt++) {
                        if ($attempt) { Start-Sleep -Milliseconds 450 }
                        # Windows PowerShell treats redirected adb progress as a terminating error.
                        & adb -s $Device pull "$folder/$name" $saved | Out-Null
                        if ($LASTEXITCODE -eq 0 -and (Get-Item -LiteralPath $saved).Length -gt 0) { break }
                    }
                    if ($attempt -eq 3 -and $Sampling) { throw "Missing eye capture $name" }
                    if ($attempt -eq 3) { Write-Warning "Missing eye capture $name" }
                }
            }
            if (!$passed) { throw $entry }
            if ($Sampling -and $Capture -and $photos.Count -ne 12) { throw "Expected twelve inspection captures, got $($photos.Count)" }
            Write-Output $entry
            return
        }
        if ($entry -match 'Exception:|FATAL EXCEPTION|Shader error|\[Orbit QA\] FAIL') { throw $entry }
        if ($entry -match '\[Orbit QA\] (\d+) t=') { $last = [int]$Matches[1] }
        if ($entry -match '\[Orbit QA\] SOLO pinned at ') { $pinSeen = $true }
        if ($entry -match '\[Orbit QA\] SOLO paired launch at ') { $launchSeen = $true }
        if ($ReleaseLift -and $last -ge $liftTick + 120 -and $last -le $liftTick + 310 -and
            $entry -match '\[Orbit QA\] \d+ t=\S+ \([^,]+, ([\d.]+), ') {
            $height = [double]::Parse($Matches[1], [Globalization.CultureInfo]::InvariantCulture)
            if ($height -lt 6) { $descentSeen = $true }
        }
        if ($entry -match '\[Orbit QA\] PASS witnessed and answered') {
            if ($observation) { throw 'Unexpected mission verdict on an observation route.' }
            if ($Solo -and !($pinSeen -and $launchSeen)) { throw 'No confirmed one-controller launch.' }
            if ($ReleaseLift -and !$descentSeen) { throw 'No early descent observed after the lift command.' }
            if ($timingMode) {
                if (!(Select-String -LiteralPath $trace -SimpleMatch "[Meridian] profile-$timingMode" -Quiet)) {
                    throw 'Missing profile marker. Rebuild and install the current trial.'
                }
                $csv = Join-Path $evidence 'CrewFrames.csv'
                Invoke-RouteAdb pull "$folder/CrewFrames.csv" $csv
                $first=if ($CompareHull) { 'HullOn' } else { $ProfileCrew }
                if ((Get-Content -LiteralPath $csv -TotalCount 2)[1] -notlike "$first,*") {
                    throw 'Unexpected crew mode in timing data.'
                }
            }
            Write-Output $entry
            return
        }
    }
    if ($Capture) {
        foreach ($key in @($frames.Keys)) {
            if ($last -lt $frames[$key]) { break }
            $size = if ($observation) { '1440x1440' } else { '1440x900' }
            & pico-cli.cmd capture screenshot --device $Device --spatial --size $size --replace --out "$evidence/$key.png" | Out-Null
            if ($LASTEXITCODE -ne 0) { Write-Warning "No screenshot for $key" }
            $frames.Remove($key)
        }
    }
    if (!$timingMode -and !(adb -s $Device shell pidof $game)) { throw 'Trial exited early.' }
} while ((Get-Date) -lt $deadline)
throw 'No final exchange within the time limit.'

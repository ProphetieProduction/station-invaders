#requires -Version 7.4
# Verify the control tapes offline and optionally check a completed PICO
# observation. The latter records game state. Check the eye images separately.
[CmdletBinding()]
param([string]$Trace,[switch]$RequirePictures,[switch]$RequireReunion,[switch]$Direct)
$ErrorActionPreference='Stop'
$player=Join-Path $PSScriptRoot 'Test-MeridianRoute.ps1'
foreach($solo in $false,$true){
    $intro= & $player -PrepareOnly -Solo:$solo -Clouds -Capture
    $moves=@($intro.Split("`n")|Where-Object {$_ -match '^\d+'})
    if($intro -notmatch '(?m)^clouds capture$' -or $intro.StartsWith('solo-right') -ne $solo){throw 'Wrong observation mode'}
    $expected='40|19 W|76|40 LeftShift|210|465 !R|12|62 W'
    if(($moves -join '|') -cne $expected){throw 'The controlled grip or release has changed'}
    $restore=($moves[0..5] -join '|')+'|3|'
    foreach($early in $false,$true){
        function Get-CloudInputs([bool]$withFamily){
            $tape= & $player -PrepareOnly -Solo:$solo -ReleaseLift:$early -ThroughClouds:$withFamily
            if($tape.StartsWith('solo-right') -ne $solo){throw 'Wrong hand count'}
            ($tape -split '\r?\n' | Where-Object { $_ -match '^(\d+|home$)' }) -join '|'
        }
        $directTape=Get-CloudInputs $false
        $complete=Get-CloudInputs $true
        if($complete -cne $directTape.Replace('40|2 Enter|',$restore)){throw 'The prologue changed a mission command'}
    }
}
'Two opening tapes and four mission continuations agree. Input checks only.'
if(!$Trace){
    if($RequirePictures -or $RequireReunion -or $Direct){throw 'Provide a PICO log to verify its observation.'}
    return
}
# Normalize decimal commas from localized trial players before numeric checks.
$lines=(Get-Content -LiteralPath $Trace) -replace '(?<=\d),(?=\d)','.'
if($lines -match 'Exception:|FATAL EXCEPTION|Shader error|\[Orbit QA\] FAIL'){throw 'Failure in trial log'}
if(!($lines -match '\[Meridian\] arrival=True stereo=True')){throw 'Missing XR title'}
if($Direct){
    if($RequireReunion -or $RequirePictures){throw 'Use -Direct separately from cloud captures.'}
    $absence=@($lines -match '\[Orbit QA\] REUNION Direct ')
    if($absence.Count -ne 1 -or $absence[0] -notmatch ' n=\d+ age=-1 clock=([0-9.]+)' -or [double]$Matches[1] -lt 4.5 -or
        ($lines -match '\[Orbit QA\] (REUNION (Start|End)|CLOUD )') -or
        !($lines -match '\[Orbit QA\] PASS (witnessed and answered|Noor |Hitchhiker )')){
        throw 'Missing clean direct start or successful route'
    }
    'Direct route complete. No reunion signal during the trial.'
    return
}
$finish=@($lines -match '\[Orbit QA\] PASS Clouds ')
if($finish.Count -ne 1 -or $finish[0] -notmatch 'family=True squeeze=True pause=True grip=True carry=True touch=True release=True clean=True n=(924|998) '){throw 'No complete prologue'}
$extended=$Matches[1] -eq '998'
if(!$extended -and ($RequireReunion -or ($lines -match '\[Orbit QA\] (REUNION |CLOUD (Reunion|Reply) )'))){
    throw 'Expected the extended Clouds observation through signal shutdown'
}
$stages='Family','FamilyRight','Echo','Intake','Ring','RingRight','Hold','HoldRight','Bench','BenchRight','Hand','Lift','Walk','Signal','Answer','Release','Entry'
if($extended){
    $stages+='Reunion'
    if($lines -match '\[Orbit QA\] CLOUD Wake'){$stages+='Wake','WakeRight'}
    $stages+='Reply'
    $start=@($lines -match '\[Orbit QA\] REUNION Start ')
    $stop=@($lines -match '\[Orbit QA\] REUNION End ')
    if($start.Count -ne 1 -or $start[0] -notmatch ' n=(\d+) age=([0-9.]+) clock=([0-9.]+)' -or
        [double]$Matches[2] -gt .10 -or [double]$Matches[3] -gt .15){throw 'Missing or late reunion signal'}
    $on=[int]$Matches[1]
    if($stop.Count -ne 1 -or $stop[0] -notmatch ' n=(\d+) last=([0-9.]+) clock=([0-9.]+)' -or
        [double]$Matches[2] -lt 4.40 -or [double]$Matches[2] -gt 4.55 -or
        [double]$Matches[3] -lt 4.40 -or [double]$Matches[3] -gt 4.65){throw 'Unexpected reunion shutdown'}
    $off=[int]$Matches[1]
    if(($off-$on) -notin (131..139) -or $off -ge 998){throw 'Unexpected reunion duration'}
}
$last=0
$photoCount=0
foreach($stage in $stages){
    $entry=@($lines -match "\[Orbit QA\] CLOUD $stage n=")
    if($entry.Count -ne 1 -or $entry[0] -notmatch ' n=(\d+) scene=([0-9.]+) clock=([0-9.]+) flat=([0-9.]+) grip=([0-9.]+) gate=(\w+)'){throw "Invalid stage $stage"}
    if([int]$Matches[1] -le $last){throw "Out of order at $stage"}
    $last=[int]$Matches[1]
    if($stage -notin 'Entry','Reunion','Wake','WakeRight','Reply' -and [double]$Matches[3] -ne 0){throw "Mission started during $stage"}
    if($stage -eq 'Echo' -and [double]$Matches[4] -lt .97){throw 'Missed the bow'}
    if($stage -eq 'Hold' -and [double]$Matches[5] -lt .94){throw 'Missed the ring'}
    if($stage -eq 'Release' -and $Matches[6] -ne 'True'){throw 'Exited while holding trigger'}
    if($stage -eq 'Entry' -and [double]$Matches[3] -le 0){throw 'Mission clock did not start'}
    if($extended -and $stage -eq 'Release' -and $on -le $last){throw 'Signal preceded release'}
    if($extended -and $stage -eq 'Entry' -and $on -ge $last){throw 'Signal missing at entry'}
    if($stage -in 'Reunion','Wake','WakeRight','Reply'){
        $clock=[double]$Matches[3]
        $goal=@{Reunion=1.75;Wake=2.77;WakeRight=2.87;Reply=3.45}[$stage]
        if($Matches[6] -ne 'False' -or $last -ge $off -or $entry[0] -notmatch ' reunion=([0-9.]+)' -or
            [math]::Abs([double]$Matches[1]-$goal) -gt .05 -or [math]::Abs($clock-[double]$Matches[1]) -gt .11){
            throw "Wrong timing for $stage"
        }
    }
    if($RequirePictures){
        $photo=@(Get-ChildItem -LiteralPath (Split-Path -Parent (Resolve-Path $Trace)) -Filter "Cloud-*-$stage.png")
        if($photo.Count -ne 1 -or $photo[0].Length -lt 32000){throw "No usable $stage capture"}
        $photoCount++
    }
}
if($extended){"Reunion active after release, stopped after $($off-$on) ticks."}
else{'Legacy 924-step observation. Reunion timing was not recorded.'}
"Opening sequence complete. $photoCount pictures checked for presence and size."

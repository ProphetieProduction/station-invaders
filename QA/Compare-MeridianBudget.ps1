#requires -Version 7
# Compare completed -Solo -ReleaseLift excerpts. The existing checker owns parsing and validation.
param(
    [string]$Before=(Join-Path $PSScriptRoot 'Meridian-Stride.txt'),
    [string]$After=(Join-Path $PSScriptRoot 'Meridian-Fit.txt'),
    [ValidateRange(1,2147483647)][int]$Target=150000
)
$ErrorActionPreference='Stop'
$legs='Meridian outbound','Nursery','Meridian return','Halden'
function Read-MeridianTrial([string]$Excerpt) {
    $header=Get-Content -LiteralPath $Excerpt -TotalCount 3
    if ($header[0] -notmatch 'no screenshots\.' -or $header[2] -notmatch 'using Test-MeridianRoute\.ps1 (?:-ThroughClouds )?-Solo -ReleaseLift\.') {
        throw "Expected a saved solo excerpt explicitly marked no screenshots in $Excerpt"
    }
    # Test-MeridianRoute replaces 42 opening steps with 853 for -ThroughClouds.
    $prefix=if ($header[2] -match ' -ThroughClouds ') {811} else {0}
    # Keep checker state local to this call. The geometry test runs against the current source.
    $null = . "$PSScriptRoot/Test-MeridianBudget.ps1" -Trace $Excerpt -WarningAction SilentlyContinue
    if ($rooms.Entry -join '/' -cne 'title/Meridian/nursery/Meridian/Halden') {
        throw "Unexpected route order in $Excerpt"
    }
    $resolutions=@($lines | ForEach-Object { if ($_ -match ' fps, .* stereo=True eye=(\d+x\d+)') {$Matches[1]} } | Sort-Object -Unique)
    $end=@($lines -match '\[Orbit QA\] PASS witnessed and answered')
    if ($resolutions.Count -ne 1 -or $end.Count -ne 1) { throw "Ambiguous timing or completion in $Excerpt" }
    # The prologue changes the input tape length. Cross-check all three mission
    # milestones independently before aligning completion to station time.
    $steps=foreach($marker in 'Nursery to Halden','SOLO pinned at','SOLO paired launch at') {
        $hits=@($lines -match "^\[Orbit QA\] $marker ")
        if ($hits.Count -ne 1 -or $hits[0] -notmatch ' (\d+)$') { throw "Missing or ambiguous $marker in $Excerpt" }
        [int]$Matches[1]-$prefix
    }
    if ($steps[0] -le 0 -or $steps[0] -ge $steps[1] -or $steps[1] -ge $steps[2]) {throw "Invalid milestone order in $Excerpt"}
    if ($end[0] -notmatch ' n=(\d+) t=(\d+\.\d+) max=(\d+\.\d+)m$') {throw "Malformed completion in $Excerpt"}
    $n=[int]$Matches[1]; $time=$Matches[2]; $longest=$Matches[3]
    $final=@($lines -match "^\[Orbit QA\] $n t=$([regex]::Escape($time)) ")
    if ($final.Count -ne 1 -or ($n-$prefix) -le $steps[2]) {throw "Missing final pose or clock mismatch in $Excerpt"}
    $pose=$final[0] -replace '^\[Orbit QA\] \d+ t=[\d.]+ ',''
    # A single timing window can span two crossings. Index by the budget
    # reports preceding each sample instead of counting transition windows.
    $timings=@{}; $roomIndex=-1; $sample=0
    foreach($line in $lines) {
        if ($line -match '\[Meridian\] budget room=') {++$roomIndex}
        if ($line -notmatch '\[Meridian\] [\d.]+ fps,') {continue}
        $f=$frames[$sample++]
        if ($roomIndex -lt 0 -or !$f -or ($f.Zone -ne 'transition' -and $rooms[$roomIndex].Entry -ne $f.Zone)) {
            throw "Timing order mismatch in $Excerpt"
        }
        $name=if ($roomIndex -eq 0) {'Before departure'} elseif ($f.Zone -eq 'transition') {'Transition'} else {$legs[$roomIndex-1]}
        $timings[$name]+= @($f)
    }
    if ($roomIndex -ne 4 -or $sample -ne $frames.Count -or !$timings['Halden']) {throw "Incomplete timings in $Excerpt"}
    [pscustomobject]@{Label=$lines[2].Split(' ')[0]; Eyes=$resolutions[0]; End=$end[0]; Prefix=$prefix
        Markers=$steps -join '/'; Pose=$pose; LastStep=$n-$prefix; Clock=[double]$time; Longest=$longest
        Rooms=$rooms[1..4]; Timing=$timings; Platform=$lines[0] -replace '\. \d+ \w+ \d{4}\.', '.'}
}
function Format-MeridianTiming($Rows) {
    if (!$Rows) { return 'no full window' }
    $fps=@($Rows.FPS | Sort-Object)
    $middle=($fps[[math]::Floor(($fps.Count-1)/2)]+$fps[[math]::Floor($fps.Count/2)])/2
    $peak=($Rows.MaxMs | Measure-Object -Maximum).Maximum
    return "$($fps.Count) / $middle / $($fps[0]) / $peak"
}
$base=Read-MeridianTrial $Before
$trial=Read-MeridianTrial $After
$differentIntro=$base.Prefix -ne $trial.Prefix
$stepDelta=$trial.LastStep-$base.LastStep
# The 30 Hz witness check can resolve one tick earlier. The logged clock
# must move by that same tick, allowing for timestamps rounded to 0.01 s.
$finishMatches=if ($differentIntro) {
    $stepDelta -in @(0,[Math]::Sign($base.Prefix-$trial.Prefix)) -and
        [Math]::Abs($trial.Clock-$base.Clock-$stepDelta/30) -le .01001
} else {$base.End -ceq $trial.End}
if($base.Platform -ne $trial.Platform -or $base.Eyes -ne $trial.Eyes -or !$finishMatches -or
    $base.Markers -ne $trial.Markers -or $base.Pose -cne $trial.Pose -or $base.Longest -ne $trial.Longest) {
    throw 'Different trial metadata, stereo resolution or completion. Compare separately.'
}
"$($base.Label) -> $($trial.Label) at $($trial.Eyes) per eye, screenshots off"
if ($differentIntro) { "Prefix steps $($base.Prefix) -> $($trial.Prefix). Aligned checkpoints $($trial.Markers). Final tick delta $stepDelta." }
"Estimated visible triangles at entry. Positive saved indicates fewer. Positive excess exceeds $Target."
0..3 | ForEach-Object {
    $a=$base.Rooms[$_]; $b=$trial.Rooms[$_]
    [pscustomobject]@{Leg=$legs[$_]; Before=$a.Tris; After=$b.Tris; Saved=$a.Tris-$b.Tris
        SlotDelta=$b.Slots-$a.Slots; DistanceDelta=$b.DistanceSlots-$a.DistanceSlots
        Excess=$b.Tris-$Target; CutNeededPct=[math]::Round(100*[math]::Max(0,$b.Tris-$Target)/$b.Tris,1)}
} | Format-Table | Out-String -Width 130
'Approx. 10 s windows. Each column reports count / median FPS / minimum FPS / largest logged frame in ms.'
$labels=$legs+'Transition'
if ($base.Timing['Before departure'] -or $trial.Timing['Before departure']) {$labels+='Before departure'}
$labels | ForEach-Object {
    [pscustomobject]@{Leg=$_; Before=Format-MeridianTiming $base.Timing[$_]; After=Format-MeridianTiming $trial.Timing[$_]}
} | Format-Table | Out-String -Width 130
'Transition covers windows spanning station crossings. Earlier samples are separate. Host load and different windows limit timing comparisons.'

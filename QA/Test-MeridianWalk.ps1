# Verify a saved -FollowNoor replay. The Android observer accepts a brief
# overlap for research. This check requires a full crossing and a warm stop.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Trace,[switch]$CheckView)
$ErrorActionPreference='Stop'
$events=Get-Content -LiteralPath $Trace | Where-Object { $_ -match '\[Orbit QA\]' }
if ($events -match '\[Orbit QA\] FAIL') { throw 'Trial failed.' }
$summary=@($events -match 'PASS Noor ')
if ($summary.Count -ne 1 -or
    $summary[0] -notmatch 'PASS Noor walk=([0-9.]+)m together=([0-9.]+)s alone=True dew=True hand=True pointed=True cold=False finishSheltered=True n=648 .*max=([0-9.]+)m') {
    throw 'Expected a single complete walk with the gesture and living shelter.'
}
$metric=[Globalization.CultureInfo]::InvariantCulture
$travel=[double]::Parse($Matches[1],$metric)
$duration=[double]::Parse($Matches[2],$metric)
$jump=[double]::Parse($Matches[3],$metric)
if ($travel -lt 3 -or $duration -lt 3 -or $jump -gt .04) { throw "Discontinuous or incomplete walk. $summary" }
$last=0
foreach($stage in 'Entry','Dew','Hand','Point','Along','Stop') {
    $event=@($events -match "NOOR $stage n=")
    if ($event.Count -ne 1 -or $event[0] -notmatch ' n=(\d+) .*inside=True safe=True .*cold=0\.00') {throw "Missing sheltered stage $stage"}
    if ([int]$Matches[1] -le $last) {throw "Unexpected order at $stage"}
    $last=[int]$Matches[1]
}
if($CheckView) {
    # Windows. Estimate how much of the forward view is occupied by the
    # bright mint membrane at eye level. Review the actual image as well.
    Add-Type -AssemblyName System.Drawing
    foreach($stage in 'Along','Stop') {
        $found=@($events -match "NOOR photo=Noor-[A-F0-9]+-$stage\.png")
        if($found.Count -ne 1 -or $found[0] -notmatch 'photo=(Noor-[A-F0-9]+-\w+\.png)') {throw "Missing picture for $stage"}
        $file=Join-Path (Split-Path -Parent (Resolve-Path -LiteralPath $Trace).Path) $Matches[1]
        $image=[Drawing.Bitmap]::new($file)
        $mint=$total=0
        try {
            for ($i=0;$i -lt 64;$i++) {
                for ($j=0;$j -lt 48;$j++) {
                    $p=$image.GetPixel([int](($i+.5)/128*$image.Width+.25*$image.Width),[int](($j+.5)/120*$image.Height+.36*$image.Height))
                    if ($p.G -gt 150 -and $p.G-$p.R -gt 52 -and $p.B-$p.R -gt 32 -and $p.B -le $p.G+8) { $mint++ }
                    $total++
                }
            }
        } finally { $image.Dispose() }
        "$stage central mint pixels $mint / $total"
        if ($mint/$total -gt .2) { throw "Check for the body obscuring the view at $stage" }
    }
}
"Warm crossing passed. $travel m over $duration s, largest step $jump m."

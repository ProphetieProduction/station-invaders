#requires -Version 7
# Offline. The geometry check always uses the current source. The trace belongs to its APK.
[CmdletBinding()]
param(
    [string]$Trace,
    [switch]$GeometryOnly,
    [switch]$Inventory,
    [switch]$RequireDeckSavings,
    [switch]$RequireLockSavings,
    [switch]$RequireMiddleSavings,
    [switch]$RequireCrewSavings,
    [switch]$RequireHullSavings,
    [switch]$RequireApertureSavings,
    [switch]$Partial
)
$ErrorActionPreference = 'Stop'
$unity = Join-Path $PSScriptRoot '../Unity'
$lab = Join-Path $unity 'Assets/Scripts/GlueLab'
$src = Get-Content -LiteralPath "$lab/MeridianMobile.cs" -Raw
$habitat = Get-Content -LiteralPath "$lab/LabHabitat.cs" -Raw
$method = [regex]::Match($src,'(?ms)^        static bool BehindWall\(.*?^        \}').Value
$unit = [regex]::Match($habitat,'const float Units\s*=\s*[^;]+;').Value
$neck = [regex]::Match($habitat,'static readonly Bounds Neck\s*=\s*[^;]+;').Value
if (!$method -or !$unit -or !$neck) { throw 'Check BehindWall, Units and Neck source declarations.' }

# Compile the Android predicate verbatim. Only its value types and Abs need stand-ins.
# The independent reference projects all box corners through the physical opening.
Add-Type -TypeDefinition @"
using System;
using Mathf = System.Math;
public static class MeridianBudgetCheck {
    struct Vector3 {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 operator *(Vector3 v,float s)=>new Vector3(v.x*s,v.y*s,v.z*s);
        public static Vector3 operator /(Vector3 v,float s)=>new Vector3(v.x/s,v.y/s,v.z/s);
    }
    struct Bounds {
        public Vector3 center,extents;
        public Bounds(Vector3 p,Vector3 size){center=p;extents=size/2;}
    }
    $unit
    const float U=Units;
    $neck
    $method
    public static string Run(){
        float z=Neck.center.z/U, half=Neck.extents.x/U, top=(Neck.center.y+Neck.extents.y)/U;
        int kept=0,culled=0,overlap=0;
        var rand=new Random(4401);
        float R(float a,float b)=>a+(b-a)*(float)rand.NextDouble();
        foreach(int side in new[]{-1,1}){
            var eye=new Vector3(0,.02f,z+side*6);
            void Expect(float x,float y,float depth,bool reject,string test){
                var b=new Bounds(new Vector3(x,y,z-side*depth)*U,new Vector3(.2f,.2f,.2f)*U);
                if(BehindWall(eye,b)!=reject)throw new Exception(test+" failed, side "+side);
            }
            Expect(10,1,2,true,"right"); Expect(-10,1,2,true,"left"); Expect(0,7,2,true,"above");
            Expect(0,1,2,false,"open"); Expect(9,1,0,false,"straddling"); Expect(9,1,-1,false,"same side");
            Expect(16,1,2,false,"outside"); Expect(0,20,2,false,"sky");
            eye.z=z+side*.2f; Expect(10,1,2,false,"at threshold");
            for(int n=0;n<20000;n++){
                eye=new Vector3(R(-12,12),R(.02f,12),z+side*R(.71f,21));
                var e=new Vector3(R(.002f,2),R(.002f,2),R(.002f,2));
                var p=new Vector3(R(-14,14),R(e.y,18),z-side*(e.z+R(.02f,21)));
                bool reject=BehindWall(eye,new Bounds(p*U,e*(2*U)));
                if(reject)culled++;else kept++;
                for(int s=-1;s<=1;s+=2){
                    double ox=eye.x+s*.035, minX=100,maxX=-100,minY=100;
                    for(int k=0;k<8;k++){
                        double scale=(z-eye.z)/(p.z+((k&4)==0?e.z:-e.z)-eye.z);
                        double x=ox+(p.x+((k&1)==0?e.x:-e.x)-ox)*scale;
                        double y=eye.y+(p.y+((k&2)==0?e.y:-e.y)-eye.y)*scale;
                        minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);
                    }
                    if(minX>half || maxX< -half || minY>top)continue;
                    overlap++;
                    if(reject)throw new Exception("Possible visible bounds culled, side "+side+", case "+n+", eye "+s);
                }
            }
        }
        if(overlap==0 || kept==0 || culled==0)throw new Exception("No useful coverage");
        return "BehindWall PASS. 18 boundary checks, "+kept+" kept, "+culled+" culled, "+overlap+" possible eye overlaps protected.";
    }
}
"@
[MeridianBudgetCheck]::Run()
if ($Inventory) {
    'Current FlightDeck source assets, irrespective of visibility and runtime batching.'
    $assets = foreach ($mesh in Get-ChildItem -LiteralPath "$unity/Assets/Art/LevelDesign/FlightDeck" -Filter 'SM*.asset') {
        if ($mesh.BaseName -notmatch '_(Hull|Floor)\d+_01$') { continue }
        $group=$Matches[1]
        $slots=0
        $triangles=0
        foreach ($line in [IO.File]::ReadLines($mesh.FullName)) {
            if ($slots -and $line -match '^  m_') { break }
            if ($line -match '^    indexCount: (\d+)') { $triangles+=[int]$Matches[1]/3; $slots++ }
            if ($line -match '^    topology: [^0]') { throw "Unexpected topology in $($mesh.Name)" }
        }
        if (!$slots) { throw "Missing mesh index counts in $($mesh.Name)" }
        [pscustomobject]@{Group=$group; Slots=$slots; Tris=$triangles}
    }
    $assets | Group-Object Group | ForEach-Object {
        [pscustomobject]@{Source=$_.Name; Meshes=$_.Count; Slots=($_.Group.Slots | Measure-Object -Sum).Sum
            Tris=($_.Group.Tris | Measure-Object -Sum).Sum}
    } | Format-Table | Out-String
}
if ($GeometryOnly) { return }

if (!$Trace) {
    $Trace = (Get-ChildItem -Path "$unity/Logs/StationPico/Route-*/Run.log" -File |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
}
if (!$Trace) { throw 'Provide -Trace path/to/Run.log or use -GeometryOnly.' }
$lines = Get-Content -LiteralPath $Trace
"Trace $Trace"
$budget = '\[Meridian\] budget room=(\w+) visible mesh slots~(\d+) tris~(\d+) wall excludes=(\d+)/(\d+) distance slots=(\d+) merged lab=(\d+) crew=(\d+) reused payload=(\d+) B'
$timing = '\[Meridian\] (\d+(?:\.\d+)?) fps, max frame (\d+) ms\. XR True stereo=True eye=[1-9]\d*x[1-9]\d* at (\([^)]+\))'
$rooms = @()
$distant = @()
$frames = @()
$change = $true
foreach ($line in $lines) {
    if ($line -match 'Exception:|FATAL EXCEPTION|Shader error|\[Orbit QA\] FAIL') { throw $line }
    if ($line -match $budget) {
        $area = $Matches[1]
        $rooms += [pscustomobject]@{Entry=$area; Slots=[int]$Matches[2]; Tris=[int]$Matches[3]
            WallSlots=[int]$Matches[4]; WallTris=[int]$Matches[5]; DistanceSlots=[int]$Matches[6]
            LabSaved=[int]$Matches[7]; CrewSaved=[int]$Matches[8]; ReusedBytes=[long]$Matches[9]}
        if ($line -match 'distant sections=(\d+) saved tris~(\d+)(?: lock excluded tris~(\d+))?(?: middle floors=(\d+) saved floor tris~(\d+))?(?: saved fitting tris~(\d+))?') {
            $distant += [pscustomobject]@{Entry=$area; DistantSections=[int]$Matches[1]
                FullDetailTris=$rooms[-1].Tris+[int]$Matches[2]+[int]$Matches[3]+[int]$Matches[5]+[int]$Matches[6]
                VisibleTris=$rooms[-1].Tris; SavedTris=[int]$Matches[2]; LockTris=[int]$Matches[3]
                MiddleFloors=[int]$Matches[4]; MiddleTris=[int]$Matches[5]; FittingTris=[int]$Matches[6]}
        }
        $change = $true
    } elseif ($line -match $timing) {
        $frames += [pscustomobject]@{Zone=if($change){'transition'}else{$area}
            FPS=[double]$Matches[1]; MaxMs=[int]$Matches[2]; EndAt=$Matches[3]}
        $change = $false
    } elseif ($line -match '\[Meridian\] (budget room=|.* fps,)') { throw "Unexpected format or XR unavailable. $line" }
}
if (!$rooms.Count) { throw 'No budget entries. Check that the trace is from an instrumented Android build.' }
'Entry estimates from Renderer.isVisible, per mesh. Slots are submeshes, not GPU calls.'
$rooms | Format-Table | Out-String -Width 150
if ($distant.Count) {
    'Estimated visible geometry. SavedTris counts distant detail. LockTris counts pressure wall occlusion. MiddleTris counts intermediate floors. FittingTris counts intermediate rail savings in builds with separate reporting.'
    $distant | Format-Table | Out-String -Width 135
}
'~10 s runtime windows. Transition includes startup and any window containing an entry report.'
$frames | Group-Object Zone | ForEach-Object {
    $fps = @($_.Group.FPS | Sort-Object)
    [pscustomobject]@{Zone=$_.Name; Windows=$fps.Count; MinimumFPS=$fps[0]
        MedianFPS=($fps[[math]::Floor(($fps.Count-1)/2)] + $fps[[math]::Floor($fps.Count/2)])/2
        LargestLoggedMs=($_.Group.MaxMs | Measure-Object -Maximum).Maximum
        SlowestWindowEnd=($_.Group | Sort-Object FPS | Select-Object -First 1).EndAt}
} | Format-Table | Out-String
if ($rooms.Tris -gt 150000) { Write-Warning 'Entry estimate above the 150,000 triangle design target. Verify with a GPU capture.' }
if ($Partial) { 'Partial report only. Completion and coverage unchecked.'; return }
if ($RequireCrewSavings) {
    $lift = @($lines -match '\[Meridian\] crew budget room=Halden-lift ')
    if ($lift.Count -ne 1 -or $lift[0] -notmatch 'full=(\d+) drawn=(\d+) saved=(\d+)') {
        throw 'Missing unique crew sample on the Halden descent. Run the trial with -ReleaseLift.'
    }
    $full = [int]$Matches[1]; $drawn = [int]$Matches[2]; $saved = [int]$Matches[3]
    if ($drawn -le 0 -or $full - $drawn -ne $saved -or $saved -lt 30000) {
        throw "Invalid crew reduction on the lift. Full $full, drawn $drawn, saved $saved."
    }
    $crewLevels = @{}
    $restored = $false
    foreach ($line in $lines) {
        if ($line -notmatch '\[Meridian\] crew detail (.+) level=(\d) distance=([\d.]+)') { continue }
        $actor = $Matches[1]; $level = [int]$Matches[2]; $distance = [double]$Matches[3]
        $previous = [int]$crewLevels[$actor]
        $invalidMiddle = if ($previous -eq 2) { $distance -lt 3.4 -or $distance -gt 7 }
                         else { $distance -lt 4 -or $distance -gt 8 }
        if ($level -gt 2 -or ($level -eq 2 -and $distance -lt 8) -or ($level -eq 1 -and $invalidMiddle) -or
            ($level -eq 0 -and $distance -gt 3.4)) { throw "Unexpected crew transition. $line" }
        if ($level -eq 0 -and $previous -gt 0) { $restored = $true }
        $crewLevels[$actor] = $level
    }
    if (!$restored) { throw 'No observed return from a reduced crew mesh to full detail.' }
    "Halden lift crew: $full -> $drawn triangles, $saved saved. Full detail restored on approach."
}
if ($RequireApertureSavings) {
    $upper=$false
    $liftSaving=0
    $restored=$false
    foreach ($line in $lines) {
        if ($line -match '\[Meridian\] aperture upper=(True|False) batches=([1-9]\d*)') {
            $upper=$Matches[1] -eq 'True'
            if (!$upper -and $liftSaving) { $restored=$true }
        }
        if ($line -match '\[Meridian\] aperture room=Halden-lift omitted=(\d+)') {
            if (!$upper) { throw 'Lift sampled outside the upper pressure-wall view.' }
            $liftSaving=[int]$Matches[1]
        }
        if ($line -match '\[Meridian\] aperture room=Halden omitted=[1-9]') {
            throw 'Unexpected pressure-wall reduction at the lab entrance.'
        }
    }
    if ($liftSaving -lt 25000 -or !$restored -or $upper) {
        throw "Expected 25,000 hidden triangles on the lift and full restoration on descent. Observed $liftSaving."
    }
    "Halden pressure wall omitted $liftSaving triangles at the lift. Full ranges restored on descent."
}
if ($RequireHullSavings) {
    foreach ($view in 'Halden','Halden-lift') {
        $sample=@($lines -match "\[Meridian\] hull room=$view omitted=\d+")
        if (!$sample.Count -or $sample[-1] -notmatch 'omitted=(\d+)') { throw "Missing hull evidence for $view" }
        $omitted=[int]$Matches[1]
        if ($omitted -le 0 -or ($view -eq 'Halden-lift' -and $omitted -lt 25000)) {
            throw "Insufficient hull savings at $view ($omitted)"
        }
        "$view omitted $omitted hull triangles beyond rail simplification."
    }
}
if ($RequireMiddleSavings) {
    if (!($distant | Where-Object { $_.Entry -eq 'Halden' -and $_.MiddleTris -gt 0 })) {
        throw 'Expected visible middle floor savings at Halden.'
    }
    if ($distant | Where-Object { $_.MiddleFloors -gt 6 -or ($_.MiddleFloors+$_.DistantSections) -gt 12 -or
        $_.MiddleTris -ne (6640*$_.MiddleFloors) }) {
        throw 'Unexpected middle floor triangle count or overlapping distance levels.'
    }
}
if ($RequireDeckSavings -or $RequireLockSavings) {
    $return = @($distant | Where-Object Entry -eq 'Meridian')
    if ($return.Count -lt 2 -or !$return[-1].DistantSections -or !$return[-1].SavedTris) {
        throw 'No measured reduction on the return through Meridian. Check FlightDeck names, read access and mesh channels.'
    }
    if ($RequireLockSavings -and (!$return[-1].LockTris -or ($distant | Where-Object { $_.Entry -eq 'Halden' -and $_.LockTris }))) {
        throw 'Expected an additional reduction through the pressure lock and full aperture detail in Halden.'
    }
}
if (@($lines -match '\[Meridian\] arrival=\w+ stereo=True .*tracked=[1-9]\d*').Count -ne 1) {
    throw 'Expected one stereo session and an initialized renderer list.'
}
foreach ($area in 'title','Meridian','nursery','Halden') {
    if ($area -notin $rooms.Entry) { throw "Missing entry report for $area." }
}
if (!$frames.Count -or !($rooms.WallTris -gt 0) -or !($rooms.DistanceSlots -gt 0)) { throw 'Missing timing or culling evidence.' }
if ($rooms | Where-Object { !$_.Tris -or !$_.Slots -or !$_.LabSaved -or !$_.CrewSaved -or !$_.ReusedBytes }) {
    throw 'Missing visible geometry or no evidence of batching and clip sharing.'
}
if (!($lines -match '\[Orbit QA\] PASS witnessed and answered')) { throw 'Trace incomplete. Use -Partial while it is running.' }
'Route evidence complete. This does not certify hardware performance.'

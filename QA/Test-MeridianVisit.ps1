#requires -Version 7
# Walk the actual invitation state through different refresh rates, independently
# of visibility. Add -Trace for a separate check of the Android observations.
param([string]$Trace)
$ErrorActionPreference='Stop'
$unity=Join-Path $PSScriptRoot '../Unity'
$version=(Select-String -LiteralPath "$unity/ProjectSettings/ProjectVersion.txt" -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
$core="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data/Managed/UnityEngine/UnityEngine.CoreModule.dll"
[void][System.Reflection.Assembly]::LoadFrom($core)
$src=Get-Content "$unity/Assets/Scripts/GlueLab/MeridianVisit.cs" -Raw
$logic=[regex]::Match($src,'(?s)internal struct CuttingVisit.*?(?=\s*public partial class GlueLab)').Value
$shape=Get-Content "$unity/Assets/Scripts/Morphing/GlueViscoelasticBody.cs" -Raw
$flat=[regex]::Match($shape,'(?s)float clampedTarget = Mathf.Clamp01\(targetFlatten01\);.*?state.flatten01 = Mathf.Lerp\(.*?;').Value
if(!$logic -or !$flat){throw 'Missing visit or flatten method'}
$refs=$core,"$PSHOME/ref/netstandard.dll","$PSHOME/ref/System.Runtime.dll","$PSHOME/ref/mscorlib.dll"
Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using System;
using UnityEngine;
using static UnityEngine.Mathf;
$logic
public sealed class VisitCheck {
    CuttingVisit visitor;
    int hz,answers,total;
    class Shape { public float flatten01; }
    Shape state = new Shape();
    void Expect(bool ok,string why){
        total++;
        if(!ok)throw new Exception(why+" at "+hz+" Hz");
    }
    void Wait(float seconds, bool welcome=true, float targetFlatten01=0) {
        float dt=1f/hz,tau=.42f;
        for(int i=0;i<RoundToInt(seconds*hz);i++){
            $flat
            float last=visitor.near;
            if(visitor.Tick(welcome,state.flatten01,dt))answers++;
            Expect(Abs(last-visitor.near)<=1.17f*dt,"Arrival jump");
            Expect(visitor.hide>=0 && visitor.hide<=1,"Hide range");
        }
    }
    public int Run(int rate){
        hz=rate;
        Wait(.61f);
        Expect(visitor.near==0,"Too soon to leave the pot");
        Wait(.4f,false);
        Wait(6);
        Expect(visitor.near==1 && answers==0,"No automatic win");
        Wait(.07f,true,1);
        Wait(1);
        Expect(answers==0,"Accidental tap");
        Wait(1.2f,true,1);
        Expect(visitor.hide==1 && !visitor.played,"Hiding before release");
        Wait(2);
        Expect(answers==1 && visitor.played && visitor.hop==0,"First reply");
        Wait(1.2f,true,1);
        Wait(1,false);
        Expect(visitor.near==0 && answers==1,"No answer after losing shelter");
        Wait(4,true,1);
        Wait(1.5f);
        Expect(answers==1,"Arrive flat");
        Wait(1.2f,true,1);
        Wait(2);
        Expect(answers==2,"Replay");
        return total;
    }
}
"@
$count=0
foreach($hz in 30,60,72,90,120){$count+=[VisitCheck]::new().Run($hz)}
"$count checks at five frame rates. Shelter, press duration and relaxation time simulated."
if(!$Trace){return}
$events=@(Get-Content -LiteralPath $Trace | Where-Object {$_ -match '\[Orbit QA\]'})
if($events -match '\[Orbit QA\] FAIL'){throw 'Failed route'}
if(!($events -match 'PASS Hitchhiker met=True together=True peak=True late=True .*near=True hidden=True played=True n=8027 ')){
    throw 'Missing complete garden visit'
}
$last=0
foreach($phase in 'Meeting','Together','Peak','Near','Hide','Reply','Hop','End'){
    $lines=@($events -match "GUEST $phase n=")
    if($lines.Count -ne 1 -or $lines[0] -notmatch ' n=(\d+) .*inside=True clear=True '){throw "Missing sheltered phase $phase"}
    if([int]$Matches[1] -le $last){throw "Unexpected order at $phase"}
    $last=[int]$Matches[1]
    if($phase -in 'Peak','Near','Hide','Reply','Hop','End' -and $lines[0] -notmatch 'visible=True'){throw "Outside the eye projection at $phase"}
    if($phase -in 'Near','Hide','Reply','Hop','End'){
        if($lines[0] -notmatch 'guestDistance=([\d.]+) '){throw 'Guest distance missing'}
        $gap=[double]::Parse($Matches[1],[Globalization.CultureInfo]::InvariantCulture)
        if($gap -lt .36 -or $gap -gt .8){throw "Visitor distance $gap m at $phase"}
    }
}
'Android observation passed. Inspect the images for obstructions.'

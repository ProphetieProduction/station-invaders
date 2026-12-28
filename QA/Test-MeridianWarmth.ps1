#requires -Version 7
# Use Unity's actual vector and math operators. This exercises the recovery destination without moving a player in a scene.
[CmdletBinding()]
param([string]$EditorData)
$ErrorActionPreference='Stop'
$unity=Join-Path $PSScriptRoot '../Unity'
if(!$EditorData) {
    $version=(Select-String -LiteralPath "$unity/ProjectSettings/ProjectVersion.txt" -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
    $EditorData="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
}
$core=(Get-Item -LiteralPath "$EditorData/Managed/UnityEngine/UnityEngine.CoreModule.dll").FullName
[void][System.Reflection.Assembly]::LoadFrom($core)
$src=Get-Content "$unity/Assets/Scripts/GlueLab/MeridianWarmth.cs" -Raw
$src+="`n"+(Get-Content "$unity/Assets/Scripts/GlueLab/TerminusSurvival.cs" -Raw)
$open=[regex]::Match($src,'(?s)Vector3 OpenRefuge.*?\n        }').Value
$perch=[regex]::Match($src,'(?s)void RememberRefuge\(.*?Vector3 LivingPerch\(\).*?\n        }').Value
if(!$perch){throw 'Warmth source changed'}
$refs=$core,"$PSHOME/ref/netstandard.dll","$PSHOME/ref/System.Runtime.dll","$PSHOME/ref/mscorlib.dll"
Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using System;
using UnityEngine;
public sealed class LivingFieldCheck {
    enum BioRefugeKind {Human,Plant}
    sealed class BioRefugeSource {
        public Vector3 loc;
        public BioRefugeKind Kind;
        public bool active=true;
        public bool Contains(Vector3 v)=>active && Vector3.Distance(v,loc)<=.8f*U;
        public static BioRefugeSource[] live;
        public static System.Collections.Generic.IReadOnlyList<BioRefugeSource> ActiveSources=>live;
        public static implicit operator bool(BioRefugeSource s)=>s!=null;
    }
    struct BioRefugeSample {public BioRefugeSource nearest;}
    static class BioRefugeField {
        public static bool IsInsideRefuge(Vector3 p)=>Array.Exists(BioRefugeSource.live,s=>s.Contains(p));
    }
    const float U=30;
    Vector3 rest,position,habitatRest,gardenRest;
    static Vector3 Berth=>new Vector3(0,0,14.6f);
    bool GardenSide=>position.z>12*U;
    (Vector3 position,string label) bench=(new Vector3(0,0,-10.85f)*U,"lab");
    BayStub bay=new BayStub();
    class BayStub {public Point launch=new Point();}
    class Point {public Vector3 position;}
    bool Quarantined(Vector3 p)=>false;
    $open
    $perch
    int checks;
    void Require(bool yes,string label){
        if(!yes)throw new Exception(label);
        ++checks;
    }
    public int Run(){
        bay.launch.position=bench.position;
        var plant=new BioRefugeSource{Kind=BioRefugeKind.Plant,loc=new Vector3(1,0,19)*U};
        var person=new BioRefugeSource{Kind=BioRefugeKind.Human,loc=plant.loc};
        var lab=new BioRefugeSource{Kind=BioRefugeKind.Plant,loc=bench.position+Vector3.right*U*3};
        BioRefugeSource.live=new[]{person,plant,lab};
        position=lab.loc;
        RememberRefuge(new BioRefugeSample{nearest=lab});
        position=plant.loc;
        RememberRefuge(new BioRefugeSample{nearest=person});
        position=person.loc=plant.loc+Vector3.forward*U*4;
        RememberRefuge(new BioRefugeSample{nearest=person});
        Require(LivingPerch()==person.loc,"occupied perch is valid");
        person.loc+=Vector3.forward*U*8;
        Require(LivingPerch()==plant.loc,"departed crew");
        plant.active=false;
        Require(LivingPerch()==Berth*U,"fallback berth");
        position=Vector3.zero;
        Require(LivingPerch()==lab.loc,"deck separation");
        lab.active=false;
        Require(LivingPerch()==bench.position,"fallback collection");
        return checks;
    }
}
"@
$checks=[LivingFieldCheck]::new().Run()
"$checks warmth checks passed. Refuge changes. Positions and refuge availability simulated."

#requires -Version 7
# Real SI solver, sweep and foam against fixed deck, tray, seal and lift fixtures.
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
$lab="$unity/Assets/Scripts/GlueLab"
$tendon=Get-Content "$lab/MeridianTendon.cs" -Raw
$robots=Get-Content "$PSScriptRoot/../LevelDesign/Terminus/station-robots.json" -Raw | ConvertFrom-Json
$dir="$unity/Assets/Resources/StationFittings"
# The untextured finishes retain their GLB baseColorFactor through a shared
# neutral sRGB image. A transient built-in texture was lost in the APK.
$uniform="$dir/Uniform_Albedo.png"
$import=Get-Content "$uniform.meta" -Raw
if($import -notmatch '(?m)^guid: [0-9a-f]{32}\s*$' -or $import -notmatch 'sRGBTexture: 1'){
    throw 'Missing persistent sRGB import for Uniform_Albedo'
}
$image=[System.Drawing.Bitmap]::new($uniform)
try {
    if($image.Width -ne 4 -or $image.Height -ne 4){throw 'Wrong uniform albedo dimensions'}
    for($y=0;$y -lt 4;$y++){
        for($x=0;$x -lt 4;$x++){
            if($image.GetPixel($x,$y).ToArgb() -ne -1){throw 'Non-white robot albedo'}
        }
    }
} finally { $image.Dispose() }
$uniformSlots=@()
foreach($bot in $robots){
    $models="$unity/Assets/Models"
    if(!$bot.file.EndsWith('.glb') -or !$bot.card.EndsWith('.json') -or
        (Get-FileHash "$models/$($bot.file)").Hash -ne $bot.sourceHash -or
        (Get-FileHash "$models/$($bot.card)").Hash -ne $bot.cardHash -or
        (Get-FileHash "$dir/$($bot.id).bytes").Hash -ne $bot.outputHash){throw "Stale robot $($bot.id)"}
    $glb=[IO.File]::ReadAllBytes("$models/$($bot.file)")
    $doc=[Text.Encoding]::UTF8.GetString($glb,20,[BitConverter]::ToInt32($glb,12)) | ConvertFrom-Json
    $slot=0
    foreach($part in $bot.submeshes){
        $key=if($slot -eq 0){$bot.id}else{"$($bot.id)_$slot"}
        if($part.key -cne $key){throw "Robot submesh out of order $key"}
        $slot++
        $material=@($doc.materials | Where-Object name -CEQ $part.source)
        if($material.Count -ne 1){throw "Unknown robot finish $($part.source)"}
        $finish=Get-Content "$dir/$($part.key)_Surface.stationpbr" -Raw|ConvertFrom-Json
        if($null -eq $material[0].pbrMetallicRoughness.baseColorTexture){
            if($finish.albedo -cne 'Uniform_Albedo.png'){throw "Unbound uniform albedo $key"}
            $uniformSlots+=$key
        } elseif($finish.albedo -ceq 'Uniform_Albedo.png'){throw "Lost source albedo $key"}
        if(!$finish.albedo -or !(Test-Path "$dir/$($finish.albedo)") -or !(Test-Path "$dir/$($part.key)_Mask.png")){
            throw "Missing persistent robot maps $($part.key)"
        }
        if($finish.glow -and !(Test-Path "$dir/$($part.key)_Glow.png")){throw "Missing emission map"}
    }
}
$expected=@('Pip_Guardian','CleanerBot_1')+@(1..6 | ForEach-Object {"Pip_Guardian_$_"})
if(Compare-Object $expected $uniformSlots -CaseSensitive){throw "Unexpected uniform map slots $uniformSlots"}
"PASS 8/8 uniform albedo bindings from GLB sources and persistent texture metadata"
$arc=Get-Content "$lab/TerminusBallistics.cs" -Raw
$foam=Get-Content "$lab/../Morphing/GlueViscoelasticBody.cs" -Raw
$hab=Get-Content "$lab/LabHabitat.cs" -Raw
$campaign=Get-Content "$lab/StationCampaign.cs" -Raw
$driver=Get-Content "$lab/TerminusFlight.cs" -Raw
if(!$driver.Contains('journey!=1 || liftHeight<.01f') -or !$driver.Contains('ApproachPoint(LaunchTarget,.009f,1.46f)')) {
    throw 'Recheck the nozzle route and lift interlock'
}
$rules=Get-Content "$lab/StationSling.cs" -Raw
function Extract($s,$a,$b) {
    $start=$s.IndexOf($a)
    $s.Substring($start,$s.IndexOf($b,$start)-$start)
}
$refs=$core,"$PSHOME/ref/netstandard.dll","$PSHOME/ref/System.Runtime.dll","$PSHOME/ref/mscorlib.dll"
Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using StationInvaders.Morphing;
using static UnityEngine.Mathf;
$(Extract $foam 'using System;' '    /// MonoBehaviour driver' | ForEach-Object { $_.TrimEnd().Substring(0,$_.TrimEnd().LastIndexOf('///')) })
}
$campaign
$($rules.Replace('using System;',''))
namespace StationInvaders.Lab {
static class StationBay { public const float Width=14,Height=12,Length=24; }
$(Extract $hab 'internal static class LabHabitat' '        static readonly Bounds[] chambers')
    static Bounds[] solids;
    static int doorIndex;
    static bool Passing;
    static Bounds Fixture(float x,float y,float z,float w,float h,float d)
        =>new Bounds(new Vector3(x,y,z)*Units,new Vector3(w,h,d)*Units);
    public static void Setup(bool flat) {
        solids=new[]{Fixture(-1.8f,.61f,-10.1f,1.2f,1.18f,.12f),Fixture(5,1.214f,5,1.28f,2.372f,.15f),
            Fixture(4.05f,.89f,-4,1.1f,.085f,1),Fixture(-4.23f,.045f,-8.52f,1,.09f,.86f),
            Fixture(-3.55f,.012f,-7,1.1f,.024f,1.2f),
            Fixture(0,3.93f,1.2f,9.6f,.14f,1.35f),Fixture(-2.9f,2.94f,-3,.08f,.1f,11),
            Fixture(4.95f,.23f,-6,2.2f,.12f,1.3f),
            Fixture(-5.25f,8.4f,-6.5425f,3.5f,.2f,3.085f)};
        Passing=flat;doorIndex=1;
    }
    $(Extract $hab 'public static bool UnderDoor' 'public static void SelectLocal')
    $(Extract $hab 'static float Distance(Vector3 p)' 'foreach(var s in equipment)')
        return result;
    }
    $(Extract $hab 'public static Vector3 Normal' 'public static void Advance')
    $(Extract $hab 'public static bool Impact' 'public static Vector3 Aim')
}
public static class SlingCheck {
    $(Extract $tendon 'internal static Vector3 Bow' 'public void Draw')
    static void CheckTendons(){
        foreach(float length in new[]{.68f,3f,10.8f,48f}){
            foreach(var f in new[]{Vector3.forward,Vector3.up,Vector3.right,Vector3.down}){
                foreach(var side in new[]{Vector3.left,Vector3.right}){
                    var free=Bow(f,Vector3.up,side,length,0);
                    var taut=Bow(f,Vector3.up,side,length,1);
                    Check(taut.magnitude>.001f && taut.magnitude<free.magnitude,"taut curve");
                    Check(Math.Abs(Vector3.Dot(f,taut))<.0001f,"longitudinal bow");
                }
            }
            for(int ring=0;ring<=40;ring++){
                float t=ring/40f;
                Check(Radius(t,length,1,.35f)>0 && Radius(t,length,1,.35f)<Radius(t,length,0,.35f),"tendon neck");
            }
        }
    }
    $(Extract $arc 'static Vector3 BallisticPoint' 'bool ballisticRelease')
    $(Extract $arc 'static bool SlingStep' 'readonly Transform[] glints')
    static void Check(bool b,string text){ if(!b)throw new Exception(text); }
    static float Arc(int hz,Vector3 p,Vector3 target,float apex,bool flat=false,bool blocked=false) {
        LabHabitat.Setup(false);
        var g=StationSling.RimGravity;
        var d=target-p;
        var t=StationSling.FlightTime(d.y,apex,g);
        var v=d/t+Vector3.up*(g*t*.5f);
        float speed=v.magnitude,pitch=StationSling.Pitch(v.y/new Vector2(v.x,v.z).magnitude);
        Check(speed<=StationSling.FullSpeed && Math.Abs(pitch)<=1,"draw range");
        v=(new Vector3(d.x,0,d.z).normalized+Vector3.up*StationSling.Slope(pitch)).normalized*speed*30;
        p*=30;
        for(int i=0;i<hz*20;i++) {
            LabHabitat.SetPassage(p,flat?1:0);
            if(SlingStep(p,v,g*30,1f/hz,out v,out p)) {
                var error=(p/30-target).magnitude;
                Check(blocked?error>.1f:error<.002f,"landing "+hz+" "+p/30+" expected "+target+" error="+error);
                return error;
            }
        }
        throw new Exception("no contact");
    }
    static void JetBank(){
        LabHabitat.Setup(false);
        var p=new Vector3(-1.94f,0,-6.94f)*30;
        var v=Vector3.up*(3.54f*30);
        var a=Vector3.down*19;
        for(int tick=0;tick<400;tick++){
            if(tick==162)v+=Vector3.left*(.96f*30);
            bool hit=SweepArc(p,v+a/60,a,1f/30,out p);
            v+=a/30;
            if(!hit)continue;
            Check(tick>162 && Math.Abs(p.y/30-8.5f)<.001f && p.x/30 < -3.5f,"missed upper bank");
            Check(Vector3.Distance(p/30,new Vector3(-4.6f,8.69f,-7.25f))<.72f,"reader out of range");
            return;
        }
        throw new Exception("no jet contact");
    }
    public static float Run(){
        JetBank();
        CheckTendons();
        // Recorded PICO Jet run. At 3997 the cast site still had 19.80 s.
        // The former elevator wait held the player there for 518 ticks.
        float worst=0,buffer=StationCampaign.Buffer(0,true),cold=buffer-19.80f;
        int frame=3997;
        while(cold<buffer){cold=StationCampaign.Exposure(cold,1f/30,false,false);frame++;}
        Check(Math.Abs(frame-4591)<=1,"exposure regression");
        float duration=StationSling.FlightTime(0,1.46f,StationSling.RimGravity);
        // Turn, draw, flight, two seconds to collect fuel, eight to reach the bank.
        Check((89+25)/30f+duration+2+8<19.80f,"insufficient nozzle reserve");
        for(int i=0;i<64800;i++) Check(!StationSling.Ready(false,false,1,1) && !StationSling.Ready(true,false,1,0) && !StationSling.Ready(true,true,1,1),"unpaired or blocked");
        var m=StationSling.Mass(0,true,2,true,true);
        Check(StationSling.Speed(1,m,0)<StationSling.Speed(1,1,0) && StationSling.Gravity(1,true)<StationSling.Gravity(m,true) && StationSling.Gravity(m,true)<StationSling.RimGravity,"payload");
        foreach(int hz in new[]{30,60,72,90,120}){
            foreach(float h in new[]{.72f,1.4f})
                worst=Math.Max(worst,Arc(hz,new Vector3(-6,0,22),new Vector3(5.25f,0,24.65f),h));
            Arc(hz,new Vector3(4.095f,0,-2.82f),new Vector3(4.05f,.9325f,-3.98f),.48f);
            Arc(hz,new Vector3(4.05f,.9325f,-3.98f),new Vector3(5,0,4.68f),.84f);
            Arc(hz,new Vector3(5,0,4.68f),new Vector3(5,0,5.32f),.005f,false,true);
            Arc(hz,new Vector3(5,0,4.68f),new Vector3(5,0,5.32f),.005f,true);
            Arc(hz,new Vector3(4.19f,0,3.82f),new Vector3(-4.23f,.09f,-8.52f),1.46f);
            Arc(hz,new Vector3(4.19f,0,3.82f),new Vector3(-1.94f,0,-6.94f),1.46f);
            Arc(hz,new Vector3(-4.225f,0,-6.96f),new Vector3(-3.86f,.024f,-6.96f),.16f);
            var gel=GlueViscoelasticState.CreateAtRest();
            var settings=GlueViscoelasticParams.Default;
            GlueViscoelasticSolver.RegisterImpact(ref gel,settings,4);
            Check(gel.impactCompression>.1f,"missing splat");
            for(int i=0;i<hz*8;i++){
                float previous=gel.impactCompression;
                GlueViscoelasticSolver.Step(ref gel,settings,1f/hz,0);
                Check(gel.impactCompression>=0 && gel.impactCompression<=previous,"rebound");
            }
            Check(gel.impactCompression<.01f,"persistent dent");
        }
        return worst*1000;
    }
}
}
"@
$mm=[StationInvaders.Lab.SlingCheck]::Run()
"PASS jet bank and 45 sweeps including direct nozzle and exposure regression at 30-120 Hz, tendon curvature and thinning, load, trigger guard, seal and foam. Worst garden error $mm mm."

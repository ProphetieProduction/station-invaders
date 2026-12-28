#requires -Version 7.4
# CPU-only replay of the PICO isolation-B --> R12 fork, plus progression contracts.
# The old build did not log a reason or the cold counter. Reconstruct exposure
# from its path and fail if the predicted first reset disagrees with either log.
[CmdletBinding()]param()
$ErrorActionPreference='Stop'
$lab=Join-Path $PSScriptRoot '../Unity/Assets/Scripts/GlueLab'
$rules=Get-Content -Raw "$lab/StationCampaign.cs"
$ballistics=Get-Content -Raw "$lab/TerminusBallistics.cs"
$flight=Get-Content -Raw "$lab/TerminusFlight.cs"
$watch=Get-Content -Raw "$lab/TerminusWatch.cs"
$gel=Get-Content -Raw "$lab/GlueLab.cs"
$quest=Get-Content -Raw "$lab/MeridianQuest.cs"
$jet=Get-Content -Raw "$lab/TerminusThrust.cs"
$call=Get-Content -Raw "$lab/MeridianCall.cs"
$scene=Get-Content -Raw "$lab/../../Editor/TerminusBayBuilder.cs"
foreach($term in 'StationCampaign.RequestLift','StationCampaign.ReadUpper','StationCampaign.Exposure') {
    if(!$watch.Contains($term)){throw "Runtime detached from $term"}
}
if(!$gel.Contains('StationCampaign.Prime(ballisticRelease') -or $quest -match 'gas\s*=\s*true' -or
    !$scene.Contains('Plant(6.4f,0,8,true)') -or !$scene.Contains('bay.lift=Block("Transport platform",-4.23f,.045f,-8.52f')){throw 'Recheck progression or refuge geometry'}
# Use actual time-ordered sagitta subdivision and terminal-speed integration.
# System.Numerics maps the small vector API needed by these production methods.
$start=$ballistics.IndexOf('static Vector3 BallisticPoint')
$end=$ballistics.IndexOf('Vector3 bodyLag')
$code=$ballistics.Substring($start,$end-$start).Replace('bool ballisticRelease;','').Replace('Vector3.down','(-Vector3.UnitY)').Replace('.y','.Y').Replace('a.magnitude','a.Length()').Replace('Mathf.CeilToInt','(int)MathF.Ceiling').Replace('Mathf.Clamp','Math.Clamp').Replace('Mathf.Max','Math.Max').Replace('Mathf.','MathF.')
# Archived walking approach for the historical 10873 regression only.
$target='var target=new Vector3(4.195f,0,p.X>4.80f?4.422f:3.82f);'
$impulse=[regex]::Match($jet,'var impulse=Normal\*([\d.]+f)').Groups[1].Value
$lateral=[regex]::Match($jet,'velocity\+aim\*\(([\d.]+f)\*U\)').Groups[1].Value
$delay=[regex]::Match($flight,'if\(legFrame==(\d+)\)\s+\{\s+sawThrust=').Groups[1].Value
$notes=[regex]::Match($flight,'bool high=little.Index[^;]+;').Value
if(!$impulse -or !$lateral -or !$delay -or !$notes){throw 'Recheck jet and reunion driver'}
$source=@"
#define UNITY_ANDROID
using System;
using System.Numerics;
$rules
$call
namespace StationInvaders.Lab {
public static class ExposureReplay {
    const float Dt=1f/30,U=30;
    static readonly Vector3 Greenhouse=new(6.4f,.7f,8), Jar=new(-3.66f,.15f,-7.98f);
    static readonly Vector3 Lift=new(-4.23f,.09f,-8.52f);
    // Only the measured unobstructed launch lane, lift surface and floor.
    static class LabHabitat {
        internal static bool Impact(Vector3 from,Vector3 to,out Vector3 hit) {
            hit=to;
            if(from.Y>Lift.Y*U && to.Y<=Lift.Y*U) {
                var p=Vector3.Lerp(from,to,(from.Y-Lift.Y*U)/(from.Y-to.Y))/U;
                if(Math.Abs(p.X-Lift.X)<.59f && Math.Abs(p.Z-Lift.Z)<.435f){hit=p*U;return true;}
            }
            return to.Y<=0;
        }
    }
    $code
    static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
    public static string Replay(bool old,string[] tape) {
        // PICO logs 3881 and 4622. At 10080 the gel is moving south at
        // full crawl. Last exposure-free scan was on the sample pad.
        var p=new Vector3(5.005f,0,6.763f);
        int firstCold=0,skipped=0;
        float cold=0,buffer=StationCampaign.Buffer(0,true),peak=0;
        var origin=new Vector3(4.298f,0,3.973f);
        var v=new Vector3(-1.849f,1.020f,-2.729f)*U-DeckGravity(true)*Dt;
        var laneSpeed=Vector3.Zero;
        bool paired=false,prime=false;
        Require(tape[3300].Contains(" Q") && tape[3306].Contains(" Space"),"no physical plume intake");
        for(int n=10080;n<tape.Length;n++){
            bool safe=Vector3.Distance(p,Greenhouse)<=2.5f || Vector3.Distance(p,Jar)<=1f;
            if(!safe && firstCold==0)firstCold=n;
            cold=StationCampaign.Exposure(cold,Dt,safe,false);
            if(cold>=buffer){
                int observed=n+1; // input and telemetry sample before Watch
                Require(old && observed==10873 && Math.Abs(peak-1.545f)<.01f,"unexpected cold recovery at "+observed+" first cold "+firstCold+" peak "+peak);
                return "old: first exposed "+firstCold+", predicted recovery "+observed+", peak "+peak.ToString("F3")+" m";
            }
            if(n<10206){p.Z-=.01f;continue;}
            // Measured crawl at the exit of the seal. The recycler is closed
            // on day two, so no intervening plant protects this approach.
            if(n<10417){p.Z=5.503f+(4.412f-5.503f)*(n-10205)/211;continue;}
            if(n<10678){
                $target
                var delta=target-p;
                if(!old && delta.Length()<=.003f && laneSpeed.Length()*U<.16f){
                    skipped=10677-n;n=10677;
                } else {
                    var desired=delta.Length()<=.003f?Vector3.Zero:delta*Math.Min(12,1/delta.Length())*.3f;
                    laneSpeed=Vector3.Lerp(laneSpeed,desired,1-MathF.Exp(-12*Dt));
                    p+=laneSpeed*Dt;
                }
                continue;
            }
            if(n<10793)continue;
            if(n==10793){
                paired=tape[n].Contains("!L") && tape[n].Contains("!R") && tape[n].Contains("Space");
                p=origin; // recorded full-draw contact, not a fitted velocity
            }
            bool landed=DeckStep(p*U,v,tape[n].Contains("Space"),Dt,out v,out var next);
            p=next/U;
            peak=Math.Max(peak,p.Y);
            if(!landed)continue;
            prime=StationCampaign.Prime(paired,true,peak,Vector3.Distance(p,origin));
            Require(!old && prime && Vector3.Distance(p,Lift)<.5f && buffer-cold>0,"bad contact "+p);
            Require(StationCampaign.RequestLift(1,prime,false) && StationCampaign.ReadUpper(1,prime),"lift and vent blocked");
            Require(!StationCampaign.RequestLift(1,prime,true) && StationCampaign.RequestLift(3,prime,false),"jam/return regression");
            return "new: "+skipped+" fewer cold frames, lift "+p+", peak "+peak.ToString("F3")+" m, reserve "+(buffer-cold).ToString("F2")+" s";
        }
        throw new Exception("did not land");
    }
    public static string Exit() {
        // Two burns, neutral then inward. The non-tethered controller uses
        // semi-implicit gravity at 30 Hz. Check crossing of the upper deck
        // before applying the final contact slowdown (which changes time).
        Vector3 p=new(-1.94f,0,-6.94f), v=Vector3.UnitY*$impulse;
        float apex=0;
        int step=0;
        for(;step<400;step++){
            if(step==$delay){
                Require(p.Y>8.5f,"sideways burn below the bank");
                v-=Vector3.UnitX*$lateral;
            }
            v+=DeckGravity(false)*(Dt/U);
            p+=v*Dt;
            apex=Math.Max(apex,p.Y);
            if(v.Y<0 && p.Y<=8.5f)break;
        }
        Require(step<400 && p.X<-3.5f && p.X>-5.31f && p.Z>-8.085f && p.Z<-5,"jet missed R12 "+p);
        var scan=new Vector3(-4.22f,8.5f,-7.54f);
        Require(Vector3.Distance(scan,new Vector3(-4.6f,8.69f,-7.25f))<.72f,"outside scan range");
        // Compare the service window with ascent plus both crawls on lift
        // route. Jet route has one less crawl before the descent request.
        float ascent=8.41f/1.1f;
        float walk=Vector3.Distance(scan,new Vector3(Lift.X,8.5f,Lift.Z))/.3f;
        Require(ascent+2*walk+1<32,"service times out before return");
        // Use the same changing final note, timing, and press edges as the
        // actual controller; a wrong answer loops back to Ask.
        var little=new MeridianCall();
        little.Advance(0,true,0);
        int joined=0;
        for(int n=1;n<=3700;n++){
            int tap=0;
            if(little.Receiving && n%14==1){$notes tap=high?2:1;}
            var previous=little.Phase;
            little.Advance(n*Dt,false,tap);
            if(previous==MeridianCall.Part.Together && !little.Active){joined=n;break;}
        }
        Require(joined>0,"unresolved reunion");
        return "PASS jet peak "+apex.ToString("F2")+" m, bank "+p+", service round trip, reunion after "+joined+" ticks";
    }
    public static string Negative() {
        // Even granting a wet clip, B answer and an arbitrarily high wall,
        // three days of continuous forward motion cannot prime the sensor.
        bool charged=false;
        for(int n=0;n<30*3*720;n++){
            charged |= StationCampaign.Prime(false,true,n*.01f,n*.01f);
            Require(!StationCampaign.RequestLift(1,charged,false) && !StationCampaign.ReadUpper(1,charged),"crawl bypass");
        }
        Require(!StationCampaign.Prime(true,false,2,8) && !StationCampaign.Prime(true,true,0,8),"dry or straight launch");
        Require(StationCampaign.Inspect(1.31f,0,0)==StationCampaign.Reaction.Sample &&
            StationCampaign.Inspect(.66f,.66f,0)==StationCampaign.Reaction.Sample &&
            StationCampaign.Inspect(0,0,.46f)==StationCampaign.Reaction.Sort,"sample routing");
        return "PASS 64800 crawl-only ticks, flat/dry rejection and chemical inspection";
    }
}
}
"@
Add-Type -TypeDefinition $source
$tape=[Collections.Generic.List[string]]::new()
foreach($line in Get-Content "$PSScriptRoot/MeridianTraversal.txt") {
    if($line -match '^(\d+)\b'){for($i=0;$i -lt [int]$Matches[1];$i++){$tape.Add($line)}}
}
[StationInvaders.Lab.ExposureReplay]::Replay($true,$tape.ToArray())
[StationInvaders.Lab.ExposureReplay]::Replay($false,$tape.ToArray())
[StationInvaders.Lab.ExposureReplay]::Negative()
[StationInvaders.Lab.ExposureReplay]::Exit()

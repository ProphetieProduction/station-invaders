#requires -Version 7
# Extract the actual garden takeoff. Unity's managed vector and quaternion
# operators can run without loading a scene, graphics device or XR loader.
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
$code=Get-Content -LiteralPath "$lab/MeridianQuest.cs" -Raw
$launch=[regex]::Match($code,'(?s)void JumpGarden\(ref Vector3 speed\).*?(?=\s+bool OnGround\()').Value
$normal=[regex]::Match((Get-Content "$lab/GlueLab.cs" -Raw),'Vector3 Normal => [^;]+;').Value
$unit=[regex]::Match((Get-Content "$lab/LabHabitat.cs" -Raw),'const float Units = [^;]+;').Value
if(!$launch -or !$normal -or !$unit) {throw 'Garden launch source changed.'}
$refs=$core,"$PSHOME/ref/netstandard.dll","$PSHOME/ref/System.Runtime.dll","$PSHOME/ref/mscorlib.dll"
Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using UnityEngine;
using System;
public class JumpCheck {
    $unit
    const float U=Units;
    Quaternion surfaceFrame;
    Vector3 crawlSpeed;
    $normal
    bool GardenSide=true,spaceHeld=false,updraft=false,plume=false;
    float boost=0;
    class Hand {public bool held=false;}
    Hand left=new Hand(), right=new Hand();
    class Sound {public int rise=0; public void Play(int clip,float volume){}}
    Sound sounds=new Sound();
    int Thermal=0;
    bool Close(int where,float radius)=>plume;
    bool OnGround()=>true;
    void Tell(string text,float length){}
    $launch
    static Quaternion Turn(float x,float y,float z,int degrees) {
        double a=degrees*Math.PI/360;
        float s=(float)Math.Sin(a);
        return new Quaternion(x*s,y*s,z*s,(float)Math.Cos(a));
    }
    static void Same(Vector3 actual,Vector3 expected,string scenario) {
        if((actual-expected).sqrMagnitude>0.0000001f)throw new Exception("Launch mismatch at "+scenario);
    }
    public int Verify() {
        int checks=0;
        var keep=new Vector3(17,8,-14);
        foreach(var plane in new[]{Quaternion.identity,Turn(1,0,0,90),Turn(1,0,0,-90),Turn(0,0,1,90),Turn(0,0,1,-90),Turn(1,0,0,180)})
        for(int yaw=-180;yaw<180;yaw+=15){
            surfaceFrame=plane*Turn(0,1,0,yaw);
            double a=yaw*Math.PI/180;
            float s=(float)Math.Sin(a),c=(float)Math.Cos(a);
            foreach(var intent in new[]{Vector3.zero,Vector3.forward,Vector3.back,Vector3.right,Vector3.left,new Vector3(.6f,0,.8f)}) {
                crawlSpeed=intent*9;
                Vector3 flat=new Vector3(c*intent.x+s*intent.z,0,c*intent.z-s*intent.x);
                Vector3 speed=keep;
                JumpGarden(ref speed);
                Same(speed,plane*(Vector3.up*(U*.91f)+flat*(9*.95f)),"bearing "+yaw);
                checks++;
            }
        }
        for(int mode=1;mode<=3;mode++) {
            left.held=(mode&1)!=0;right.held=(mode&2)!=0;
            Vector3 shot=keep;
            JumpGarden(ref shot);
            Same(shot,keep,"slingshot");
            checks++;
        }
        right.held=left.held=false;
        GardenSide=false;
        var lab=keep;
        JumpGarden(ref lab);
        Same(lab,keep,"lab");
        GardenSide=plume=spaceHeld=true;
        var jet=keep;
        JumpGarden(ref jet);
        Same(jet,new Vector3(0,1.86f,.15f)*U,"updraft");
        if(!updraft || boost!=0)throw new Exception("Incorrect thermal state");
        return checks+2;
    }
}
"@
$count=[JumpCheck]::new().Verify()
"Garden launches OK. $count checks using Unity math and the gameplay method. Captures, plume location and audio stubbed."

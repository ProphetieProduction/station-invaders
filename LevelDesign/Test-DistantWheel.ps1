#requires -Version 7
# Run the existing procedural reference and exercise the mobile wheel separately.
$ErrorActionPreference='Stop'
. "$PSScriptRoot/../QA/Test-MeridianBudgetBatches.ps1" | Out-Null
if(!$level.Contains('Wheel(Application.isMobilePlatform);')){throw 'Check mobile wheel selection'}
function Get-WheelBatch([bool]$Distant) {
    $flags=[Reflection.BindingFlags]'Instance,NonPublic'
    $type=[MeridianBatchTest].Assembly.GetType('Current')
    $obj=[Activator]::CreateInstance($type)
    $type.GetMethod('Wheel',$flags).Invoke($obj,@($Distant))
    $position=$type.GetField('wheel',$flags).GetValue($obj).localPosition
    if($position -ne [Numerics.Vector3]::new(-44,33,134)){throw 'Changed rotation pivot'}
    $type.GetField('kit',$flags).GetValue($obj).output['Sister ship']
}
$full=Get-WheelBatch $false
$mobile=Get-WheelBatch $true
if($full.triangles -ne 20900 -or $mobile.triangles -ge 6000 -or $mobile.seen.Count -ne $mobile.triangles){
    throw 'Unexpected wheel cost or duplicate geometry'
}
function Get-LitCorners($Batch){
    foreach($face in $Batch.seen){
        if($face.Finish -ne 'lamp' -or $face.A.N.Z -gt -0.999){continue}
        foreach($v in $face.A,$face.B,$face.C){
            '{0:F3}/{1:F3}/{2:F3}' -f $v.P.X,$v.P.Y,$v.P.Z
        }
    }
}
$expected=Get-LitCorners $full | Sort-Object -Unique
$actual=Get-LitCorners $mobile | Sort-Object -Unique
if($actual.Count -ne 247*4 -or (Compare-Object $expected $actual)){throw 'Changed front window pattern'}

# Project both triangle sets into the same 768 square mask. This compares
# silhouettes only, without Unity shading, multisampling or station occluders.
Add-Type -TypeDefinition @"
using System;
using System.Numerics;
public static class WheelMask {
    const int Size=768;
    static float Cross(Vector2 a,Vector2 b)=>a.X*b.Y-a.Y*b.X;
    static bool[] Project(Vector3[] points,Vector3 eye,float roll){
        var mask=new bool[Size*Size];
        var forward=Vector3.Normalize(-eye);
        var right=Vector3.Normalize(Vector3.Cross(Vector3.UnitY,forward));
        var up=Vector3.Cross(forward,right);
        var rotation=Quaternion.CreateFromAxisAngle(Vector3.UnitZ,roll);
        Vector2 Pixel(Vector3 p){
            var v=Vector3.Transform(p,rotation)-eye;
            return new Vector2(Size/2)+new Vector2(Vector3.Dot(v,right),Vector3.Dot(v,up))*
                (4*eye.Length()/Vector3.Dot(v,forward));
        }
        for(int i=0;i<points.Length;i+=3){
            var a=Pixel(points[i]);var b=Pixel(points[i+1]);var c=Pixel(points[i+2]);
            if(Cross(b-a,c-a)>=0)continue;
            var lo=Vector2.Min(a,Vector2.Min(b,c));var hi=Vector2.Max(a,Vector2.Max(b,c));
            if(lo.X<0 || lo.Y<0 || hi.X>=Size || hi.Y>=Size)throw new Exception("Clipped test view");
            for(int y=(int)lo.Y;y<=hi.Y;y++)
            for(int x=(int)lo.X;x<=hi.X;x++){
                var p=new Vector2(x+.5f,y+.5f);
                if(Cross(b-a,p-a)<=0 && Cross(c-b,p-b)<=0 && Cross(a-c,p-c)<=0)mask[y*Size+x]=true;
            }
        }
        return mask;
    }
    public static double Compare(Vector3[] full,Vector3[] mobile,Vector3 eye,float roll){
        var a=Project(full,eye,roll);var b=Project(mobile,eye,roll);
        int both=0,either=0;
        for(int i=0;i<a.Length;i++){if(a[i]||b[i])either++;if(a[i]&&b[i])both++;}
        return (double)both/Math.Max(1,either);
    }
}
"@
function Get-WheelPoints($Batch){
    foreach($face in $Batch.seen){$face.A.P;$face.B.P;$face.C.P}
}
[Numerics.Vector3[]]$a=Get-WheelPoints $full
[Numerics.Vector3[]]$b=Get-WheelPoints $mobile
foreach($eye in [Numerics.Vector3]::new(44,-32,-122),[Numerics.Vector3]::new(44,-31,-90),[Numerics.Vector3]::new(58,-16,-94)){
    foreach($roll in 0,0.41,1.27){
        $ratio=[WheelMask]::Compare($a,$b,$eye,$roll)
        'Silhouette overlap {0:P2} at {1}, roll {2} rad' -f $ratio,$eye,$roll
        if($ratio -lt .90){throw 'Wheel silhouette drift'}
    }
}
"PASS. Wheel $($full.triangles) -> $($mobile.triangles) triangles, $($full.vertices) -> $($mobile.vertices) vertices. 247 lit windows."

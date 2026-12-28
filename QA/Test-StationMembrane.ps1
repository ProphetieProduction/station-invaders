#requires -Version 7
# Exercise the production surface net with the three exported GLB profiles.
# Only the Unity mesh sink and a flat floor are substituted here.
$ErrorActionPreference="Stop"
$src=Get-Content "$PSScriptRoot/../Unity/Assets/Scripts/GlueLab/GelSurface.cs" -Raw
$src=$src.Replace('using UnityEngine;',@"
using System;
using System.Numerics;
using Mathf=System.MathF;
using static StationInvaders.Lab.CpuMath;
"@).Replace('Vector3.zero','Vector3.Zero').Replace('Vector3.one','Vector3.One').Replace('Vector3.up','Vector3.UnitY').Replace('Vector3.forward','Vector3.UnitZ').Replace('Vector3.right','Vector3.UnitX').Replace('(Vector3)Vector3Int.RoundToInt(center/Cell)','Round(center/Cell)').Replace('Mathf.Clamp01(','Clamp01(').Replace('Mathf.Clamp(','Math.Clamp(').Replace('Mathf.Min(','Math.Min(').Replace('Mathf.Max(','Math.Max(').Replace('Mathf.Lerp(','Lerp(').Replace('Mathf.CeilToInt(','(int)MathF.Ceiling(').Replace('Mathf.RoundToInt(','(int)MathF.Round(').Replace('Mathf.FloorToInt(','(int)MathF.Floor(').Replace('.sqrMagnitude','.LengthSquared()').Replace('.x','.X').Replace('.y','.Y').Replace('.z','.Z')
$source="#define UNITY_ANDROID`n"+$src+@"
namespace StationInvaders.Lab{
    public static class CpuMath{
        public static Vector3 Round(Vector3 p)=>new Vector3(MathF.Round(p.X),MathF.Round(p.Y),MathF.Round(p.Z));
        public static float Clamp01(float f)=>Math.Clamp(f,0f,1f);
        public static float Lerp(float a,float b,float f)=>a+Clamp01(f)*(b-a);
    }
    public static class LabHabitat{
        public static void SelectLocal(Vector3 p){}
        public static float Clearance(Vector3 p)=>p.Y;
    }
    public class Mesh{
        public void MarkDynamic(){}
        public void Clear(){}
        public void RecalculateNormals(){}
        public Vector3[] vertices;
        public int[] indices;
        public void SetVertices(List<Vector3> v){vertices=v.ToArray();}
        public void SetTriangles(List<int> i,int x){indices=i.ToArray();}
    }
    public class MembraneCPU{
        public static void Check(string file){
            float[][] profiles=new float[3][];
            using(var f=new System.IO.BinaryReader(System.IO.File.OpenRead(file))){
                if(f.ReadInt32()!=1)throw new Exception("species version");
                for(int k=0;k<3;k++){
                    profiles[k]=new float[65];
                    for(int i=0;i<65;i++)profiles[k][i]=f.ReadSingle();
                }
            }
            var m=new Mesh();
            var surface=new GelSurface(m);
            int min=int.MaxValue,max=0;
            for(int i=0;i<100;i++){
                float flatten=i/100f;
                Vector3 center=new Vector3(.02f*i,.73f-.45f*flatten,0);
                surface.Begin(center);
                surface.Body(center,Vector3.UnitY,Vector3.UnitZ,1f+.55f*flatten,.73f-.45f*flatten,.03f,profiles,0,flatten);
                surface.Finish();
                if(m.vertices.Length<300)throw new Exception("empty mesh");
                var edges=new HashSet<(int,int)>();
                for(int t=0;t<m.indices.Length;t++){
                    int a=m.indices[t],b=m.indices[t%3==2?t-2:t+1];
                    if(!float.IsFinite(m.vertices[a].LengthSquared()))throw new Exception("invalid mesh");
                    if(!edges.Remove((b,a))&&!edges.Add((a,b)))throw new Exception("invalid edge");
                }
                if(edges.Count!=0)throw new Exception("open mesh");
                min=Math.Min(min,m.vertices.Length);max=Math.Max(max,m.vertices.Length);
            }
            Console.WriteLine("Closed CPU surfaces, 100 deformations "+min+".."+max+" vertices");
        }
    }
}
"@
Add-Type -TypeDefinition $source -ErrorAction Stop
[StationInvaders.Lab.MembraneCPU]::Check((Resolve-Path "$PSScriptRoot/../Unity/Assets/Resources/StationFittings/Venusian.bytes").Path)

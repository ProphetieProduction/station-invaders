#requires -Version 7
# Reuse the offline deck test's mesh stubs, export reader and five fixture groups.
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot '..'
$assets=Join-Path $root 'Unity/Assets'
$source=Get-Content "$assets/Scripts/GlueLab/MeridianBudgetDeck.cs" -Raw
$qa=Get-Content "$root/QA/Test-MeridianBudgetDeck.ps1" -Raw
$start=$qa.IndexOf('namespace UnityEngine.Rendering')
$end=$qa.IndexOf('public static IEnumerable<string> Test(')
$fixture=$qa.Substring($start,$end-$start)
# Unlike the independent-slot optical test, merge slots by the prefab's material GUID.
$merge=@"
                var materials=new List<string>();
                var prefab=File.ReadAllText(Path.Combine(directory,"../TerminusBay/TerminusBay.prefab"));
"@
$fixture=$fixture.Replace('foreach(var item in group.Value', $merge+' foreach(var item in group.Value')
$a=$fixture.IndexOf('foreach(var slot in m.indices)')
$b=$fixture.IndexOf('sector.subMeshCount=', $a)
$fixture=$fixture.Substring(0,$a)+@"
                    int pos=prefab.IndexOf("  m_Name: "+m.name,StringComparison.Ordinal);
                    int start=prefab.IndexOf("  m_Materials:",pos,StringComparison.Ordinal);
                    int end=prefab.IndexOf("  m_StaticBatchInfo:",start,StringComparison.Ordinal);
                    var ids=Regex.Matches(prefab.Substring(start,end-start),@"guid: (\w+)");
                    if(ids.Count!=m.indices.Count)throw new Exception("Bad materials "+m.name);
                    for(int j=0;j<ids.Count;j++){
                        var guid=ids[j].Groups[1].Value;
                        int slot=materials.IndexOf(guid);
                        if(slot<0){slot=materials.Count;materials.Add(guid);sector.indices.Add(Array.Empty<int>());}
                        var merged=new List<int>(sector.indices[slot]);
                        foreach(int v in m.indices[j])merged.Add(v+offset);
                        sector.indices[slot]=merged.ToArray();
                    }
                }
"@+$fixture.Substring($b)
$test=@"
        public static void Run(string directory){
            var builder=new MeridianBudgetDeck.Builder();
            var kit=new MeridianKit();
            int saved=0,crossing=0,bytes=0,groups=0;
            foreach(var mesh in Sectors(directory)){
                var faces=mesh.indices.ConvertAll(a=>new List<int>(a));
                var slots=new List<int>();
                var rail=builder.SplitRails(kit,mesh.points,mesh.normals,mesh.coords,mesh.tangents,faces,faces.Count,slots);
                if(!rail)continue;
                groups++;
                for(int j=0;j<faces.Count;j++){
                    int slot=slots.IndexOf(j);
                    var indices=slot<0?faces[j].ToArray():rail.indices[slot];
                    if(indices.Length!=mesh.indices[j].Length || (slot>=0 && faces[j].Count!=0))
                        throw new Exception("Material split "+mesh.name);
                }
                var filter=new MeshFilter{sharedMesh=rail};
                builder.RegisterSector(filter,kit);
                rail.UploadMeshData(true);
                var lod=builder.Create(filter,kit);
                float Gap(Func<Vector3,float> axis,float eye){
                    float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
                    foreach(var p in rail.points){lo=Math.Min(lo,axis(p));hi=Math.Max(hi,axis(p));}
                    return Math.Max(0,Math.Max(lo-eye,eye-hi));
                }
                float x=Gap(p=>p.x,0),y=Gap(p=>p.y,1.15f),z=Gap(p=>p.z,11.85f);
                void Move(float d)=>lod.Select(new Vector3{x=d*LabHabitat.Units},new Bounds());
                Move(MathF.Sqrt(x*x+y*y+z*z));
                crossing+=lod.MiddleSaved;
                Move(25);
                var reduced=filter.sharedMesh;
                int delta=Triangles(rail)-Triangles(reduced);
                if(delta!=lod.MiddleSaved || delta<500 || OpenEdges(rail)!=OpenEdges(reduced))
                    throw new Exception("Invalid rail LOD "+mesh.name);
                saved+=delta;bytes+=reduced.vertexCount*48+Triangles(reduced)*6;
                lod.ViewThroughLock(true);
                CheckBlocked(rail,filter.sharedMesh);
                if(lod.MiddleSaved!=0 || lod.LockSaved!=Triangles(rail)-Triangles(filter.sharedMesh,true))
                    throw new Exception("Bad pressure wall count");
                lod.ViewThroughLock(false);
                Move(3.36f);
                if(filter.sharedMesh!=reduced)throw new Exception("Early close swap");
                Move(3.34f);Move(3.79f);
                if(filter.sharedMesh!=rail)throw new Exception("Missing close detail");
            }
            if(groups!=3 || saved!=2304 || crossing!=1600 || bytes>1000000)throw new Exception("Unexpected fitting budget");
            Console.WriteLine("PASS. Halden approach model "+crossing+" fewer triangles, all distant "+saved+", estimated LOD bytes "+bytes);
        }
    }
}
"@
Add-Type -TypeDefinition ("#define UNITY_ANDROID`n"+$source+"`n"+$fixture+"`n"+$test)
[StationInvaders.Lab.DeckCheck]::Run((Resolve-Path "$assets/Art/LevelDesign/FlightDeck").Path)

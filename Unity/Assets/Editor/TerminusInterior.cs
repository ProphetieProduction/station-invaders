#if UNITY_EDITOR_WIN
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

// Material bindings and static draw meshes for the Blender pressure vessel.
// The original proxies stay available to the analytic adhesion solver.
internal static class TerminusInterior
{
    const string Folder="Assets/Art/LevelDesign/FlightDeck/";
    public static void Fit(Transform root)
    {
        Directory.CreateDirectory(Folder);
        foreach(string name in new[]{"Trim_i","Trim_d","Trim_g","Trim_s","Trim_r","Beacon","brush","normal"})
        {
            string path=Folder+name+".png";
            if(!File.Exists(path)) File.Copy("../Blender/textures/"+name+".png",path);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var texture=(TextureImporter)AssetImporter.GetAtPath(path);
            if((name=="normal" || name=="brush") && texture.textureType!=TextureImporterType.NormalMap)
            {
                texture.textureType=TextureImporterType.NormalMap;
                texture.SaveAndReimport();
            }
        }
        Texture Load(string name)=>AssetDatabase.LoadAssetAtPath<Texture>(Folder+name+".png");
        var finishes=new Dictionary<char,Material>();
        Material Finish(char key)
        {
            if(finishes.TryGetValue(key,out var m)) return m;
            string path=Folder+"Finish_"+key+".mat";
            m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m)
            {
                m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m,path);
            }
            string tint=key switch {'l'=>"58A647",'o'=>"F66722",'a'=>"243848",'c'=>"4A3326",'m'=>"BAC4C8",_=>"FFFFFF"};
            ColorUtility.TryParseHtmlString("#"+tint,out var c);
            m.color=c;
            m.SetFloat("_Smoothness",key=='s'?.57f:key=='r'?.19f:.35f);
            m.SetFloat("_Metallic",key=='s'?.54f:.06f);
            m.SetFloat("_Cull",key=='l'?0:2);
            if("dgsir".Contains(key.ToString()))
            {
                m.mainTexture=Load("Trim_"+key);
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap",Load(key=='s'?"brush":"normal"));
                m.SetFloat("_BumpScale",.56f);
            }
            if(key=='e')
            {
                m.EnableKeyword("_EMISSION");
                m.mainTexture=Load("Beacon");
                m.SetTexture("_EmissionMap",m.mainTexture);
                m.SetColor("_EmissionColor",Color.white*2.45f);
            }
            EditorUtility.SetDirty(m);
            finishes.Add(key,m);
            return m;
        }

        var replaced=new HashSet<string>(("Composite deck|Deck fastener|Edge|Inlay|Thermal liner|Upper shell|Truss|Sill|Pressure cap|Cap stripe|Seal|Lock|Hatch|Grip|Catch|"+
            "Crown|Arch|Crown chamfer|Fluorescent|Bus|Drop|Luminaire|Duct hanger|Splice|Bridge wing|Return duct|Shuttered glass|Pressure rim|"+
            "Grab post|Safety rail|Vent|Fin|Access panel|Liner|Pipe rack|Sleep cabin|Shade|Latch|Pod porthole|Foot vent|Call light|Service gallery|Gallery rim|"+
            "Sprout|Sensors|Vitals|Leg|Rail|Isolation wall|East|West|Crosswalk|Bridge beacon|Lift spine|Lift guide|Sample pad|Recycler").Split('|'));
        foreach(Transform t in root)
        {
            string name=t.name;
            if(replaced.Contains(name)||name.Contains("Greenhouse")||name.Contains("BioPlant")||name.Contains("LabConsole")||
                name.Contains("Rack_Bromo") && t.localPosition.z>10 || name.Contains("SamplePod")||name.Contains("HaldenCrate")||name.Contains("Rack_Bromo")&&t.localPosition.x<-6||
                name.Contains("PULSE")||name.Contains("COLLECTION")||name.Contains("TERMINUS"))
                foreach(var renderer in t.GetComponentsInChildren<MeshRenderer>()) renderer.enabled=false;
        }
        var group=new GameObject("Pressurised habitat").transform;
        group.SetParent(root,false);
        using var r=new BinaryReader(File.OpenRead("../Blender/export/TerminusInterior.bin"));
        int modules=r.ReadInt32();
        Vector3 Vec()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        for(int i=0;i<modules;i++)
        {
            string name=new string(r.ReadChars(r.ReadInt32()));
            var piece=new GameObject(name);
            piece.transform.SetParent(group,false);
            string anchor=name switch
            {
                "SM_PulseDrawer"=>"Instrument tray",
                "SM_PulseForceps"=>"Instrument tray/Induction clip",
                "SM_GasVial"=>"Gas capsule",
                "SM_HaldenCar"=>"Transport platform",
                "SM_SterileLeaf"=>"Sterile shutter",
                _=>null
            };
            if(anchor!=null)
            {
                var proxy=root.Find(anchor);
                proxy.GetComponent<MeshRenderer>().enabled=false;
                piece.transform.SetParent(proxy,true);
            }
            int n=r.ReadInt32(),slots=r.ReadInt32();
            var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];
            for(int j=0;j<n;j++)
            {
                v[j]=Vec();normals[j]=Vec();
                uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
            }
            string path=Folder+name+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                mesh=new Mesh{name=name};
                AssetDatabase.CreateAsset(mesh,path);
            }
            mesh.Clear();
            mesh.indexFormat=n>=65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.subMeshCount=slots;
            var mats=new Material[slots];
            for(int j=0;j<slots;j++)
            {
                mats[j]=Finish((char)r.ReadByte());
                int[] indices=new int[r.ReadInt32()];
                for(int k=0;k<indices.Length;k++)indices[k]=r.ReadInt32();
                mesh.SetTriangles(indices,j,false);
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            EditorUtility.SetDirty(mesh);
            piece.AddComponent<MeshFilter>().sharedMesh=mesh;
            var render=piece.AddComponent<MeshRenderer>();
            render.sharedMaterials=mats;
            if(name.Contains("Hull") || name.Contains("Dock_Tender")) render.shadowCastingMode=ShadowCastingMode.Off;
        }
        void Solid(string label,Vector3 p,Vector3 size)
        {
            var t=new GameObject(label).transform;
            t.SetParent(group,false);
            t.localPosition=p;
            t.gameObject.AddComponent<BoxCollider>().size=size;
        }
        foreach(int s in new[]{-1,1})
        {
            foreach(int level in new[]{4,8})
            {
                Solid("End gallery",new Vector3(0,level-.108f,10.65f*s),new Vector3(10,.216f,1.55f));
                Solid("End rail",new Vector3(0,level+.94f,9.92f*s),new Vector3(9.35f,.055f,.055f));
            }
            Solid("Suit port",new Vector3(s*2.55f,1.47f,11.39f),new Vector3(1.69f,2.94f,.78f));
        }
        Solid("Upper benches",new Vector3(-6.42f,4.44f,4),new Vector3(.86f,.88f,16));
        Solid("Upper bins",new Vector3(-6.43f,8.86f,4),new Vector3(.96f,1.72f,16));
        Solid("Stores gallery",new Vector3(-6.2f,7.91f,4),new Vector3(1.6f,.18f,16));
        AssetDatabase.SaveAssets();
    }
}
#endif

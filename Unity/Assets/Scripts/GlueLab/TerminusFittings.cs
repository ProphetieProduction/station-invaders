#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        const string Fittings="StationFittings/";
        readonly Dictionary<string,(Mesh mesh,Material[] surfaces)> hardware=new();
        Material hullSheet,condensation,comparatorSurface;
        AudioClip bulkhead,ventSound;
        // Vertices are metres, with a floor pivot. A positive size fits an
        // authored station footprint. Leave size zero to use native scale.
        Transform Fit(string id,Vector3 p,float size=0,float yaw=0,Transform parent=null)
        {
            if(!hardware.TryGetValue(id,out var item))
            {
                var bytes=Resources.Load<TextAsset>(Fittings+id);
                using var file=new BinaryReader(new MemoryStream(bytes.bytes));
                if(file.ReadInt32()!=2)throw new InvalidDataException(id);
                int parts=file.ReadInt32();
                var points=new List<Vector3>();
                var normals=new List<Vector3>();
                var uv=new List<Vector2>();
                var faces=new int[parts][];
                var materials=new Material[parts];
                Vector3 Next()=>new Vector3(file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
                for(int i=0;i<parts;i++)
                {
                    int n=file.ReadInt32(),count=file.ReadInt32(),offset=points.Count;
                    for(int j=0;j<n;j++)
                    {
                        Vector3 vertex=Next(),normal=Next();
                        if(id=="Induction_Pad")
                        {
                            // Retract V07's pickup into its base. Preserve the machined
                            // rim, set the dial just above the comparator's walking plane.
                            float slope=vertex.y<=.06f?.40f:.010f;
                            vertex.y=vertex.y<=.06f?vertex.y*slope:.024f+(vertex.y-.06f)*slope;
                            normal.y/=slope;
                        }
                        points.Add(vertex);normals.Add(normal.normalized);
                        uv.Add(new Vector2(file.ReadSingle(),file.ReadSingle()));
                    }
                    faces[i]=new int[count];
                    for(int j=0;j<count;j++)faces[i][j]=offset+file.ReadInt32();
                    string key=id+(i>0?"_"+i:"");
                    materials[i]=Resources.Load<Material>(Fittings+key+"_Surface");
                    if(!materials[i])throw new InvalidDataException(key);
                }
                if(id=="Fuel_Cell")
                {
                    // Replace the opaque fluid between the crimp bands by a
                    // clear optical jacket on the same GLB contours.
                    var quartz=Resources.Load<Material>(Fittings+"SpecimenQuartz");
                    if(parts!=1 || !quartz)throw new InvalidDataException(id);
                    faces=OpticalJacket(points,normals,uv,faces[0]);
                    materials=new[]{materials[0],quartz};
                    parts=faces.Length;
                }
                var mesh=kit.Own(new Mesh{name=id});
                if(points.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
                mesh.subMeshCount=parts;
                for(int i=0;i<parts;i++)mesh.SetTriangles(faces[i],i,false);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                mesh.UploadMeshData(true);
                item=(mesh,materials);
                hardware.Add(id,item);
            }
            var part=MeridianKit.Child(parent?parent:bay.transform,id);
            var extent=item.mesh.bounds.size;
            part.localPosition=p;
            part.localScale=Vector3.one*(size>0?size/Mathf.Max(extent.x,extent.y,extent.z):1);
            part.localRotation=Quaternion.Euler(0,yaw,0);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=item.mesh;
            var renderer=part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=item.surfaces;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows=true;
            return part;
        }
        int enamelPanels;
        void FinishDeck()
        {
            // The six existing floor meshes own the bevels, threads and
            // adhesion plane. Preserve all indices for the mobile deck LODs.
            var enamel=Resources.Load<Material>(Fittings+"DeckEnamel_Surface");
            if(!enamel)throw new InvalidDataException("DeckEnamel");
            foreach(Transform piece in bay.transform.Find("Pressurised habitat"))
            {
                if(!piece.name.StartsWith("SM_Sticky_Surfaces_Floor",System.StringComparison.Ordinal))continue;
                var renderer=piece.GetComponent<MeshRenderer>();
                var materials=renderer.sharedMaterials;
                var filter=piece.GetComponent<MeshFilter>();
                var mesh=kit.Own(Instantiate(filter.sharedMesh));
                mesh.name=filter.sharedMesh.name;
                var positions=mesh.vertices;
                var normals=mesh.normals;
                var uv=mesh.uv;
                for(int i=0;i<materials.Length;i++)
                {
                    if(materials[i].name!="Finish_i")continue;
                    materials[i]=enamel;
                    foreach(int index in mesh.GetTriangles(i))
                    {
                        var p=positions[index];
                        var n=normals[index];
                        uv[index]=Mathf.Abs(n.y)>.5f?new Vector2(p.x,p.z):
                            new Vector2(Mathf.Abs(n.x)>.5f?p.z:p.x,p.y);
                    }
                    enamelPanels++;
                }
                mesh.uv=uv;
                mesh.RecalculateTangents();
                filter.sharedMesh=mesh;
                renderer.sharedMaterials=materials;
            }
        }

        void DressStation()
        {
            artProbe=PreviewFlag("stationArtProbe");
            bulkhead=Resources.Load<AudioClip>(Fittings+"doorClose_001");
            ventSound=Resources.Load<AudioClip>(Fittings+"forceField_003");
            hullSheet=kit.Own(new Material(kit.Mat("steel")){mainTexture=Resources.Load<Texture2D>(Fittings+"siding")});
            hullSheet.mainTextureScale=new Vector2(.28f,.14f);
            condensation=kit.Own(new Material(Resources.Load<Shader>("TerminusMist")){mainTexture=Resources.Load<Texture2D>(Fittings+"dust")});
            FitConservatory();
            FinishDeck();
            FitLaboratory();
            // The original box owns the 24 mm collision and the human approach
            // anchor. Its old flat signal stays available to the light sequencer.
            var receiver=Fit("Induction_Pad",bay.reader.localPosition-Y*.011f);
            var plate=receiver.GetComponent<MeshFilter>().sharedMesh.bounds.size;
            receiver.localScale=new Vector3(1.086f/plate.x,1,1.186f/plate.z);
            var face=receiver.GetComponent<MeshRenderer>();
            comparatorSurface=kit.Own(new Material(face.sharedMaterial));
            face.sharedMaterial=comparatorSurface;
            bay.signal.GetComponent<Renderer>().enabled=false;
            // Back-wall fittings sit inside existing service footprints. The
            // life-support ports, exercise drawer and launch lane stay clear.
            Fit("Lockers",new Vector3(-6.68f,0,-10.38f),2.71f,90);
            Fit("Robot_Charging_Station",new Vector3(5.88f,0,-10.49f),2.16f,-90);
            Fit("Tool_Chest_Cart",new Vector3(6.11f,0,-8.68f),1.1f,-84);
            Fit("Energy_Cell",new Vector3(5.87f,0,-7.83f),.58f,-61);
            Fit("Drip_Coffee_Machine",new Vector3(-6.24f,.9f,-.79f),.63f,90);
            Fit("Coffee_Pot",new Vector3(-4.16f,.75f,-.74f),.24f,-18);
            Fit("Coffee_Mug",new Vector3(-3.96f,.75f,-.9f),.143f,66);
            Fit("Desk_Lamp",new Vector3(-4.39f,.75f,-.56f),.42f,75);
            Fit("MRI_Machine",new Vector3(-4.98f,8.5f,-5.72f),1.09f,155);
            Fit("IV_Stand",new Vector3(-4.94f,8.5f,-7.71f),1.39f);
            Fit("Tool_Chest_Cart",new Vector3(-6.35f,0,-7.78f),1.19f,87);
            Fit("Robot_Charging_Station",new Vector3(4.53f,0,20.16f),1.76f,-104);
            Fit("IV_Stand",new Vector3(-4.57f,0,24.73f),1.71f,73);
            Fit("Hydraulic_Hatch",new Vector3(-6.16f,0,21.36f),1.44f,85);
            Fit("Hydraulic_Hatch",new Vector3(6.42f,0,3.34f),1.13f,-90);
            for(int i=0;i<4;i++)
            {
                Fit("Pipe_Section",new Vector3(6.62f,.34f,-6+i*2.18f),2.16f,90);
                Fit("Pipe_Section",new Vector3(-4.86f,.16f,20+i*1.44f),1.44f,90);
            }
            var hum=LocalSound(bay.samples[1]);
            hum.clip=Resources.Load<AudioClip>(Fittings+"engineCircular_002");
            hum.loop=true;hum.volume=.078f;hum.maxDistance=U*3;hum.Play();
            // Wafer-thin inspection beams with particulate depth at the sill.
            var mist=new MeridianMesh();
            for(int j=0;j<5;j++)
            {
                var p=new Vector3(6.83f,2.68f,-8.1f+3.62f*j);
                mist.Quad(p-Z*1.64f,p+Z*1.64f,p+Z*1.22f-X*3.1f-Y*2.67f,p-Z*1.22f-X*3.1f-Y*2.67f);
            }
            kit.Mount(bay.transform,"Window dust",mist,condensation);
            Debug.Log($"[Fittings] meshes={hardware.Count} seal={bulkhead!=null} dust={condensation.mainTexture!=null}");
        }

        // The membrane unrolls between curved roof rails. A clear inspection
        // band leaves the biological contents visible even after isolation.
        void BuildIris(Cell c,Vector3 top,Vector3 size,MeridianMesh frame,MeridianMesh hazard)
        {
            var pivot=c.sleeve=MeridianKit.Child(bay.transform,"Pressure bellows");
            pivot.localPosition=top;
            var shell=new MeridianMesh();var struts=new MeridianMesh();
            var fibres=new MeridianMesh();var warning=new MeridianMesh();var pane=new MeridianMesh();
            float h=size.y;
            Vector3 Ring(float a,float r)
            {
                float Curve(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.61f);
                return new Vector3(size.x*.51f*Curve(Mathf.Cos(a)),0,size.z*.51f*Curve(Mathf.Sin(a)))*r;
            }
            for(int j=0;j<48;j++)
            {
                float a=j*Mathf.PI/24,b=(j+1)*Mathf.PI/24;
                var l=Ring(a,1);var r=Ring(b,1);
                frame.Tube(top+l,top+r,.057f,-1,6);
                hazard.Tube(top+l-Y*.065f,top+r-Y*.065f,.013f,-1,5);
                for(int k=0;k<8;k++)
                {
                    float y=k*h/8,z=(k+1)*h/8;
                    var skin=k>=3 && k<=5?pane:shell;
                    skin.Quad(l-Y*y,r-Y*y,r-Y*z,l-Y*z,.33f,1);
                    if(k==4 || k==5)continue;
                    struts.Tube(l-Y*z,r-Y*z,.024f,-1,5);
                    if(k==2 || k==7)fibres.Tube(l*1.03f-Y*z,r*1.03f-Y*z,.015f,-1,5);
                }
                if(j%6==3)
                {
                    struts.Tube(l,l-Y*h,.053f,.039f,8);
                    struts.Tube(l-Y*h*.58f,l-Y*h*.94f,.075f,.065f,8);
                    fibres.Tube(l*1.055f-Y*(h*.62f),l*1.055f-Y*(h*.84f),.019f,-1,5);
                }
                if(j%3==0)warning.Beam(l*1.1f+Y*.009f,l*1.26f+Y*.009f,.057f,.009f);
            }
            kit.Mount(pivot,"Laminate",shell,hullSheet);
            kit.Mount(pivot,"steel",struts);
            kit.Mount(pivot,"Filter",pane,condensation);
            c.lockMark=kit.Mount(pivot,"Emergency perimeter",fibres,perimeter);
            c.warning=kit.Mount(bay.transform,"sun",warning);
            c.warning.localPosition=top-Y*h;
            c.warning.gameObject.SetActive(false);
        }
    }
}
#endif

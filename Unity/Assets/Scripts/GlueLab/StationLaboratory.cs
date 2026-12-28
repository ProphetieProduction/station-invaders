#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // The catalogue canister is 600 mm high. Its bolted cuffs become a
        // shallow optical clamping pair. Split crossing faces exactly at the
        // two seat planes to retain the continuous quartz barrel between them.
        static int[][] OpticalJacket(List<Vector3> p,List<Vector3> n,List<Vector2> uv,int[] triangles)
        {
            const float lower=.145f,upper=.424f,baseLip=.031f,topLip=.536f;
            var metal=new List<int>();
            var window=new List<int>();
            var a=new int[6];var b=new int[6];var c=new int[6];
            int Clip(int[] src,int count,int[] dst,float plane,bool above)
            {
                int length=0;
                for(int k=0;k<count;k++)
                {
                    int i=src[(k+count-1)%count],j=src[k];
                    float h=p[i].y-plane,t=p[j].y-plane;
                    if(h*t<0)
                    {
                        float f=h/(h-t);
                        dst[length++]=p.Count;
                        var point=Vector3.Lerp(p[i],p[j],f);
                        point.y=plane;
                        p.Add(point);
                        n.Add(Vector3.Lerp(n[i],n[j],f).normalized);
                        uv.Add(Vector2.Lerp(uv[i],uv[j],f));
                    }
                    if(above?t>=0:t<=0)dst[length++]=j;
                }
                return length;
            }
            void Fan(List<int> target,int[] polygon,int length)
            {
                for(int j=2;j<length;j++)
                {
                    target.Add(polygon[0]);target.Add(polygon[j-1]);target.Add(polygon[j]);
                }
            }
            for(int i=0;i<triangles.Length;i+=3)
            {
                a[0]=triangles[i];a[1]=triangles[i+1];a[2]=triangles[i+2];
                Fan(metal,b,Clip(a,3,b,lower,false));
                Fan(metal,b,Clip(a,3,b,upper,true));
                int length=Clip(a,3,b,lower,true);
                Fan(window,c,Clip(b,length,c,upper,false));
            }
            for(int i=0;i<p.Count;i++)
            {
                var vertex=p[i];
                float h=vertex.y;
                float slope=h<lower?baseLip/lower:h>upper?.75f:(topLip-baseLip)/(upper-lower);
                vertex.y=h<lower?h*slope:h>upper?topLip+(h-upper)*slope:baseLip+(h-lower)*slope;
                p[i]=vertex;
                n[i]=Vector3.Scale(n[i],new Vector3(1,1/slope,1)).normalized;
            }
            return new[]{metal.ToArray(),window.ToArray()};
        }

        // These authored dimensions describe the existing collision surfaces.
        // The meshes use local floor pivots, including under moving equipment.
        Transform Fixture(string id,Vector3 floor,Vector3 size,float yaw=0)
        {
            var part=Fit(id,floor,0,yaw);
            var bounds=hardware[id].mesh.bounds.size;
            part.localScale=new Vector3(size.x/bounds.x,size.y/bounds.y,size.z/bounds.z);
            return part;
        }

        readonly Material[] pulseHeads=new Material[3];
        void FitLaboratory()
        {
            // Suppress only outgoing draw calls, before budget grouping. The
            // sampler, walking planes and adhesion colliders remain registered.
            var vessel=bay.transform.Find("Pressurised habitat");
            foreach(Transform part in vessel)
            {
                if(part.name is "SM_Props_Static_Comparator_01" or "SM_Props_Static_Chamber0_01"
                    or "SM_Props_Static_Chamber1_01" or "SM_Props_Static_Cabins_01"
                    or "SM_Props_Static_Living_01" or "SM_Props_Static_Instruments_01"
                    || part.name.StartsWith("SM_Props_Static_Grow",System.StringComparison.Ordinal))
                    part.GetComponent<MeshRenderer>().enabled=false;
            }
            foreach(Transform part in bay.transform)
            {
                if(part.name is "R12 header" or "Cryostat" or "Signal led" or "Comparator"
                    || part.name.Contains("Crew_Table") || part.name.Contains("Crew_Bench")
                    || part.name.Contains("Galley_Counter") || part.name.Contains("Coffee_"))
                    foreach(var r in part.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
            }
            foreach(var sample in bay.samples)
            {
                // The live slide and the instrument image share the same
                // cartridge. Their dimensions, posts and floor pivots agree.
                var centre=sample.localPosition;
                var projection=centre+sample.Find("Projection").localPosition;
                var slide=centre+sample.Find("Slide").localPosition;
                Fixture("Fuel_Cell",projection-Y*.051f,new Vector3(.571f,.668f,.583f),180);
                Fixture("Fuel_Cell",slide-Y*.003f,new Vector3(.078f,.09f,.08f),180);
                Fit("Lecteur-de-retrait-orientable",projection-Y*.051f-X*.406f,.46f,155);
            }
            // The assay receiver presents one orientable optical head per note.
            // Its idle material keeps the GLB normal, roughness and metal maps.
            for(int i=0;i<3;i++)
            {
                var source=bay.indicators[i];
                source.GetComponent<Renderer>().enabled=false;
                var head=Fit("Lecteur-de-retrait-orientable",source.localPosition-Y*.049f,.163f,180);
                var r=head.GetComponent<MeshRenderer>();
                var surfaces=r.sharedMaterials;
                var lens=pulseHeads[i]=kit.Own(new Material(surfaces[1]));
                lens.EnableKeyword("_EMISSION");
                lens.SetTexture("_EmissionMap",lens.GetTexture("_BaseMap"));
                surfaces[1]=lens;
                r.sharedMaterials=surfaces;
            }

            // Reinforced cold storage, single-file access and assay worktops.
            Fixture("Workbench",new Vector3(-4.9f,0,-7),new Vector3(.96f,1.01f,.75f),90);
            Fit("Lecteur-de-retrait-orientable",new Vector3(-4.87f,1.01f,-7.23f),.35f,75);
            Fit("Bac-isotherme-empilable",new Vector3(-4.95f,1.01f,-6.79f),.38f,90);
            Fixture("Glass_Door_Fridge",new Vector3(-5.68f,8.5f,-6.86f),new Vector3(1.31f,1.85f,.59f),90);
            Fit("Fluorescent_Light_Fixture",new Vector3(-5.48f,8.5f,-7.80f),.79f,90);
            // Paired guide rails and the return feed behind the car. The car
            // remains a moving, load-bearing assembly with its own controls.
            for(int i=0;i<4;i++)
            {
                for(int j=0;j<3;j++)
                {
                    float length=2.124f;
                    var axis=new Vector3(j==0?-5.5f:j==1?-4.87f:-3.59f,length*(i+.5f),j==0?-8.9f:-9.1f);
                    var pipe=Fit("Pipe_Section",axis);
                    var size=hardware["Pipe_Section"].mesh.bounds.size;
                    float diameter=j==0?.37f:.121f;
                    pipe.localScale=new Vector3(length/size.x,diameter/size.y,diameter/size.z);
                    pipe.localRotation=Quaternion.Euler(0,0,90);
                    pipe.localPosition+=X*(diameter*.5f);
                }
            }

            for(int i=0;i<3;i++)
            {
                float z=-5.4f+1.1f*i;
                Fixture("Hydraulic_Hatch",new Vector3(-5.76f,0,z),new Vector3(1.04f,1.15f,2.4f),90);
                Fixture("Hydraulic_Hatch",new Vector3(-5.76f,1.15f,z),new Vector3(1.04f,1.01f,2.4f),90);
                Fit("Bac-isotherme-empilable",new Vector3(-5.34f,2.16f,z),.69f,90);

                z=1.75f+i*1.55f;
                Fixture("Counter_Module",new Vector3(-5.92f,0,z),new Vector3(.96f,1.01f,.75f),90);
                Fit("Lecteur-de-retrait-orientable",new Vector3(-5.94f,1.01f,z+.21f),.36f,120);
                Fit("Energy_Cell",new Vector3(-5.97f,1.01f,z-.185f),.294f,97);

                z=6.35f+i*1.64f;
                Fixture("Metal_Shelving",new Vector3(-6.3f,0,z),new Vector3(.86f,2,1.05f));
                Fit("Bac-isotherme-empilable",new Vector3(-6.3f,2,z),.51f,90);
            }
            Fit("Low_Cabinet_with_Screen",new Vector3(-6.67f,0,4.19f),1.54f,90);
            Fixture("Cargo_Crate",new Vector3(-6.11f,0,-8.79f),new Vector3(.85f,.72f,.86f),90);
            Fit("Bac-isotherme-empilable",new Vector3(-6.11f,.72f,-8.79f),.56f,86);
            Fixture("Counter_Module",new Vector3(-6.32f,0,-.7f),new Vector3(1.5f,.9f,.7f),90);
            Fixture("Workbench",new Vector3(-4,0,-.7f),new Vector3(1.3f,.75f,.7f));
            Fixture("Waiting_Room_Chair",new Vector3(-4,0,.2f),new Vector3(1.1f,.79f,.36f),180);
            for(int i=bay.transform.childCount-1;i>=0;i--)
            {
                var part=bay.transform.GetChild(i);
                if(!part.name.Contains("MiniGreenhouse"))continue;
                Fixture("Vertical_Grow_Rack",part.localPosition,new Vector3(.9f,1.4f,.6f),
                    part.localPosition.x<0?90:-90);
            }
        }
    }
}
#endif

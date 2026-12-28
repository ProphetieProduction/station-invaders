#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.IO;
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Shared in radii, before transforms into the slide, lens or VR tracking space.
        // The station adapter owns the binding until a catalogue rig is published.
        static readonly Color RestMembrane=new Color(.42f,.68f,.84f,.32f);
        Mesh speciesRest;
        Material speciesSkin,cytoplasm;

        readonly float[][] contours=new float[3][];

        void VenusianBody(GelSurface membrane,Vector3 position,Vector3 center,
            Vector3 belly,Quaternion posture,Vector3 axis,float width,float height,
            float halfLength,float motion,float wave,float time,bool flying,float compression)
        {
            Vector3 normal=posture*Vector3.up;
            // A meridional slice of the authored rest, inflated and flattened
            // skins. Body, nucleus and tentacle anchors follow a single frame.
            float pulse=motion*Mathf.Sin(wave);
            float inflated=Mathf.Clamp01((width-1)*2);
            membrane.Body(center+normal*(height*.21f),normal,axis,
                width*(1-.09f*motion),height*.93f,
                Mathf.Max(0,halfLength-.09f*width),contours,inflated,compression);
            if(flying)return;
            // Preserve a soft, scalloped foot only where it bears weight.
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI*.25f+.24f;
                var radial=posture*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                float along=Vector3.Dot(radial,axis);
                var offset=radial*width*(.61f-.12f*motion+.027f*Mathf.Sin(time*2+i)+.036f*pulse);
                offset+=axis*(along*halfLength*.72f);
                membrane.Add(position+offset+normal*.11f,
                    Radii(normal,width*(.235f+.09f*compression),.19f-.07f*compression),.18f);
            }
        }

        void ReadContours()
        {
            using var stream=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(Fittings+"Venusian").bytes));
            if(stream.ReadInt32()!=1)throw new InvalidDataException("Unsupported species profile");
            for(int k=0;k<contours.Length;k++)
            {
                contours[k]=new float[65];
                for(int j=0;j<65;j++)contours[k][j]=stream.ReadSingle();
            }
            if(stream.BaseStream.Position!=stream.BaseStream.Length)
                throw new InvalidDataException("Unexpected species data");
        }

        // A nested instance of the same authored profile. Both scales have
        // real parallax, with the nucleus drawn behind the outer membrane.
        Transform Nucleus(Transform parent)
        {
            var node=MeridianKit.Child(parent,"Nucleus");
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=speciesRest;
            var renderer=node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=cytoplasm;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return node;
        }

        void BindSpecies()
        {
            ReadContours();
            cytoplasm=kit.Own(new Material(gel){renderQueue=2980});
            cytoplasm.SetFloat("_Nucleus",1);
            speciesSkin=kit.Own(new Material(gel));
            speciesSkin.SetColor("_Color",RestMembrane);
            speciesSkin.SetFloat("_Membrane",1);
            speciesRest=kit.Own(new Mesh{name="Venusian resting membrane"});
            var field=new GelSurface(speciesRest);
            field.Begin(Vector3.zero,false);
            VenusianBody(field,-Y*(.72f*.78f),Vector3.zero,-Y*(.41f*.78f),
                Quaternion.identity,Z,1,.78f,.12f,0,0,0,false,0);
            field.Finish(false);
        }

        Transform YoungGel(Transform parent,string label,Vector3 at,float radius)
        {
            var pivot=MeridianKit.Child(parent,label);
            pivot.localPosition=at;
            var body=MeridianKit.Child(pivot,"Membrane");
            body.localScale=Vector3.one*radius;
            body.localRotation=Quaternion.Euler(0,180,0);
            body.gameObject.AddComponent<MeshFilter>().sharedMesh=speciesRest;
            body.gameObject.AddComponent<MeshRenderer>().sharedMaterial=speciesSkin;
            var heart=Nucleus(body);
            heart.localPosition=new Vector3(.055f,.076f,-.06f);
            heart.localScale=new Vector3(.44f,.54f,.405f);
            heart.localRotation=Quaternion.Euler(-8,16,11);
            return pivot;
        }

        Transform FitCulture(Transform sample,string holder,float magnification)
        {
            var fixture=sample.Find(holder);
            // Slide and projection are pose markers. The fitted instrument
            // owns their glass, including when opening an older baked scene.
            foreach(var r in fixture.GetComponentsInChildren<Renderer>(true))r.enabled=false;
            return YoungGel(sample,holder+" culture",fixture.localPosition+Y*(.028f*magnification),physics.restHeight*.5f*magnification);
        }
    }
}
#endif

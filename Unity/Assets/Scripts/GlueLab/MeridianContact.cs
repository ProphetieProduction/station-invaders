#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // A single receiver on deck zero for contact at scales below
        // the shadow texel. Coordinates follow the actual skeleton.
        readonly List<(Vector3 point, float radius)> groundBeds = new();
        List<Vector3> contactPoints;
        List<Vector4> contactFalloff;
        Mesh contactMesh;
        int fixedVertices, usedVertices;

        void ShadeDeck()
        {
            if(!contactMesh)
            {
                var holder=MeridianKit.Child(kit.root,"Deck contacts");
                contactMesh=kit.Own(new Mesh{name="Magnetic soles"});
                contactMesh.MarkDynamic();
                holder.gameObject.AddComponent<MeshFilter>().sharedMesh=contactMesh;
                var display=holder.gameObject.AddComponent<MeshRenderer>();
                display.sharedMaterial=kit.Own(new Material(Resources.Load<Shader>("Meridian/Contact")));
                display.shadowCastingMode=ShadowCastingMode.Off;
                display.receiveShadows=false;
                display.lightProbeUsage=LightProbeUsage.Off;
                display.reflectionProbeUsage=ReflectionProbeUsage.Off;
                // Three patches per suit, one under each cleaner and planter.
                int count=groundBeds.Count+3*(poses.Length+1)+bay.cleaners.Length;
                contactPoints=new List<Vector3>(4*count);
                contactFalloff=new List<Vector4>(4*count);
                var faces=new int[6*count];
                for(int j=0;j<count;j++)
                {
                    int k=4*j,i=6*j;
                    for(int t=0;t<4;t++)
                    {
                        contactPoints.Add(default);
                        contactFalloff.Add(default);
                    }
                    faces[i]=k;faces[i+1]=k+1;faces[i+2]=k+2;
                    faces[i+3]=k;faces[i+4]=k+2;faces[i+5]=k+3;
                }
                foreach(var bed in groundBeds)
                {
                    float outer=bed.radius+.31f;
                    float edge=bed.radius/outer;
                    Patch(bed.point,Z,outer,outer,.61f,1/(1-edge*edge));
                }
                fixedVertices=usedVertices;
                contactMesh.SetVertices(contactPoints);
                contactMesh.SetTriangles(faces,0,false);
                contactMesh.bounds=new Bounds(new Vector3(0,0,18),new Vector3(32,.2f,62));
            }
            usedVertices=fixedVertices;
            foreach(var actor in poses) ShadeBoots(actor);
            ShadeBoots(gardenerPose);
            foreach(var bot in bay.cleaners)
            {
                if(bot.gameObject.activeInHierarchy && Abs(bot.localPosition.y)<.1f)
                    Patch(bot.localPosition,Z,.57f,.57f,.66f,1.38f);
            }
            // Sleeping or off-deck actors leave no imprint.
            for(int i=usedVertices;i<contactPoints.Count;i++)contactPoints[i]=default;
            contactMesh.SetVertices(contactPoints,0,contactPoints.Count,MeshUpdateFlags.DontRecalculateBounds);
            contactMesh.SetUVs(0,contactFalloff);
        }

        void ShadeBoots(DeckCrew actor)
        {
            if(!actor.OnDeck)return;
            var left=actor.LeftBoot;
            var right=actor.RightBoot;
            var a=kit.root.InverseTransformPoint(left.position);
            var b=kit.root.InverseTransformPoint(right.position);
            if(Abs(Min(a.y,b.y)-.11f)>.35f)return;
            var pivot=(a+b)*.5f;
            // Key light and soft reflected fill from the conservatory glazing.
            var away=new Vector3(-.629f,0,-.777f);
            float lift=Clamp01((Min(a.y,b.y)-.11f)*3);
            Patch(pivot+away*.37f,away,.49f,1.07f,.29f-.19f*lift,1);
            Sole(left,a);
            Sole(right,b);
        }

        void Sole(Transform ankle,Vector3 p)
        {
            Vector3 heading=kit.root.InverseTransformDirection(ankle.forward);
            heading.y=0;
            heading=heading.sqrMagnitude>.01f?heading.normalized:Z;
            float lift=Clamp01((p.y-.11f)/.24f);
            Patch(p+heading*.061f,heading,.174f+lift*.14f,.274f+lift*.12f,
                .73f*(1-lift)*(1-lift),1.09f);
        }

        void Patch(Vector3 p,Vector3 forward,float width,float length,float opacity,float edge)
        {
            p.y=.001f;
            var u=Vector3.Cross(Y,forward)*width;
            var v=forward*length;
            int k=usedVertices;
            contactPoints[k]=p-u-v;   contactFalloff[k]=new Vector4(-1,-1,opacity,edge);
            contactPoints[k+1]=p-u+v; contactFalloff[k+1]=new Vector4(-1,1,opacity,edge);
            contactPoints[k+2]=p+u+v; contactFalloff[k+2]=new Vector4(1,1,opacity,edge);
            contactPoints[k+3]=p+u-v; contactFalloff[k+3]=new Vector4(1,-1,opacity,edge);
            usedVertices+=4;
        }
    }
}
#endif

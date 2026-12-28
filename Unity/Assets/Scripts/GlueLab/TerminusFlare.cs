#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Transform plume,heatBeacon,bankBeacon,ventDial;
        Material flame;
        Light flash;
        Color clearSun;
        static readonly int BurnTime=Shader.PropertyToID("_Burn");

        // A single multiview mesh. Three turbulent shells and a wreath of
        // fine jets keep the hot edge visible from inside the membrane.
        Mesh PlumeMesh()
        {
            var points=new List<Vector3>();
            var uv=new List<Vector2>();
            var flow=new List<Vector2>();
            var faces=new List<int>();
            void Stream(float angle,float offset,float spread,float width,float length,int layer,int sides)
            {
                const int rows=17;
                var radial=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                for(int row=0;row<=rows;row++)
                {
                    float t=row/(float)rows;
                    float radius=width*(.36f+.68f*Mathf.Sin(Mathf.PI*Mathf.Pow(t,.65f)))*(1-t*t);
                    var center=radial*(offset+spread*t)+Z*(length*t);
                    for(int side=0;side<=sides;side++)
                    {
                        float a=side*2*Mathf.PI/sides;
                        int at=points.Count;
                        points.Add(center+radius*(X*Mathf.Cos(a)+Y*Mathf.Sin(a)));
                        uv.Add(new Vector2(a,t));
                        flow.Add(new Vector2(angle,layer));
                        if(row==0 || side==0)continue;
                        int prev=at-sides-1;
                        faces.Add(prev-1);faces.Add(prev);faces.Add(at);
                        faces.Add(prev-1);faces.Add(at);faces.Add(at-1);
                    }
                }
            }
            Stream(0,0,0,.024f,.24f,0,14);
            Stream(1,0,0,.041f,.34f,1,16);
            Stream(2,0,0,.066f,.29f,2,16);
            for(int i=0;i<9;i++)
                Stream(i*2*Mathf.PI/9,.032f,.038f,.009f,.095f+.041f*Mathf.Sin(7*i),1,6);
            var mesh=kit.Own(new Mesh{name="Thermal wake"});
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.SetUVs(1,flow);
            mesh.SetTriangles(faces,0);
            mesh.bounds=new Bounds(Z*.15f,new Vector3(.25f,.25f,.45f));
            return mesh;
        }

        void BuildFlare()
        {
            clearSun=softbox.color;
            var pad=MeridianKit.Child(bay.transform,"Reaction well");
            pad.localPosition=VentPad;
            var surround=new MeridianMesh();
            var rim=new MeridianMesh();
            surround.Tube(Y*.001f,Y*.006f,.137f,-1,32);
            for(int i=0;i<8;i++)
            {
                float a=45*i;
                var rotation=Quaternion.AngleAxis(a,Y);
                surround.Box(rotation*Z*.149f+Y*.006f,new Vector3(.043f,.012f,.034f),rotation);
                rim.Arc(Y*.008f,X*.122f,Z*.122f,.004f,a,a+36,8,5);
            }
            rim.Arc(Y*.009f,X*.037f,Z*.037f,.003f,0,360,24,4);
            kit.Mount(pad,"Intake",surround,kit.Mat("dark"));
            ventDial=kit.Mount(pad,"Meter",rim,stationInk);
            var nozzle=NewGlyph(pad,"Fuel",new Color(1,.86f,.36f));
            nozzle.sharedMesh=Glyph(Mark.Flame);
            nozzle.transform.localPosition=Y*.011f;
            nozzle.transform.localRotation=Quaternion.Euler(90,0,90);
            nozzle.transform.localScale=Vector3.one*.051f;

            Transform Warning(string label)
            {
                var icon=NewGlyph(bay.transform,label,new Color(1,.45f,.09f));
                icon.sharedMesh=Glyph(Mark.Flame,true);
                icon.gameObject.SetActive(false);
                return icon.transform;
            }
            heatBeacon=Warning("Thermal origin");
            bankBeacon=Warning("Upper thermal repeater");
            bankBeacon.localPosition=new Vector3(-3.47f,8.41f,-6.94f);
            var readerBeacon=Warning("Comparator alarm");
            readerBeacon.localPosition=bay.reader.localPosition+Y*.68f;
            thermalIndicators=new[]{heatBeacon,bankBeacon,readerBeacon};
            plume=MeridianKit.Child(bay.transform,"Reaction plume");
            plume.gameObject.AddComponent<MeshFilter>().sharedMesh=PlumeMesh();
            var renderer=plume.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            flame=kit.Own(new Material(Resources.Load<Shader>("TerminusPlume")));
            renderer.sharedMaterial=flame;
            plume.gameObject.SetActive(false);
            flash=TaskLight(plume,Vector3.zero,new Color(1,.33f,.054f),1.9f);
        }

        void ShowHeat()
        {
            bool burning=HasJet && !arriving && !Expired;
            if(plume.gameObject.activeSelf!=burning)plume.gameObject.SetActive(burning);
            float power=0;
            if(burning)
            {
                float t=JetAge/JetLife;
                power=1-Ease(.25f,1,t);
                var up=Mathf.Abs(exhaust.y)>.9f?Z:Y;
                plume.SetPositionAndRotation(position+Normal*.52f,Quaternion.LookRotation(exhaust,up));
                plume.localScale=new Vector3(1,1,.22f+.78f*power);
                flame.SetFloat(BurnTime,t);
                flash.intensity=U*U*power*.54f;
            }
            bool warning=Hot && !arriving && !Expired;
            float breath=.5f+.5f*Mathf.Cos(4.6f*(heatUntil-elapsed));
            if(heatBeacon.gameObject.activeSelf!=warning)
            {
                foreach(var beacon in thermalIndicators)beacon.gameObject.SetActive(warning);
            }
            if(warning)
            {
                heatBeacon.localPosition=heatPoint+Y*.1f+Z*.42f;
                foreach(var beacon in thermalIndicators)
                {
                    var ray=beacon.position-view.transform.position;
                    if(ray.sqrMagnitude>.001f)beacon.rotation=Quaternion.LookRotation(ray,view.transform.up);
                    float radius=Mathf.Min(.115f+.055f*breath,ray.magnitude/U*.23f);
                    beacon.localScale=Vector3.one*radius;
                }
            }
            skin.SetVector("_Jet",new Vector4(exhaust.x,exhaust.y,exhaust.z,power*(reducedMotion?.52f:1)));
            float wash=warning?.18f+.19f*breath:0;
            softbox.color=Color.Lerp(clearSun,new Color(1,.29f,.08f),(wash+.43f*power)*(reducedMotion?.45f:1));
            float pressure=1-Mathf.Clamp01((nozzleReady-elapsed)/6);
            ventDial.localScale=Vector3.one*(.54f+.46f*pressure);
        }
        Transform[] thermalIndicators;
    }
}
#endif

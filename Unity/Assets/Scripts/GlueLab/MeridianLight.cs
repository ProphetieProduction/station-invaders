#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Camera reflect;
        RenderTexture reflection;
        Material porcelain;
        float nextReflection;
        Transform pollen;
        void Glasshouse()
        {
            porcelain=kit.Own(new Material(Resources.Load<Shader>("Meridian/GlassDeck")));
            porcelain.mainTexture=Resources.Load<Texture2D>("Meridian/Pearl");
            porcelain.SetTexture("_Grip",kit.tread);
            var deck=new MeridianMesh();
            deck.Quad(new Vector3(-16,.0003f,12),new Vector3(-16,.0003f,48),new Vector3(16,.0003f,48),new Vector3(16,.0003f,12));
            var ground=kit.Mount(kit.root,"Deck",deck,porcelain);
            ground.gameObject.layer=6;
#if !UNITY_ANDROID || UNITY_EDITOR
            reflect=MeridianKit.Child(kit.root,"Floor reflection").gameObject.AddComponent<Camera>();
            reflect.enabled=false;
            reflect.GetUniversalAdditionalCameraData().stopNaN=true;
            view.GetUniversalAdditionalCameraData().stopNaN=true;
            reflect.clearFlags=CameraClearFlags.Skybox;
            reflect.nearClipPlane=.04f;
            reflect.farClipPlane=320*U;
            reflect.cullingMask=~((1<<6)|(1<<InteriorLayer));
            reflect.GetUniversalAdditionalCameraData().renderShadows=false;
            reflection=kit.Own(new RenderTexture(768,432,16,RenderTextureFormat.ARGB32){useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear});
            reflect.targetTexture=reflection;
            porcelain.SetTexture("_Mirror",reflection);
#endif
            RenderSettings.fog=false;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.00033f;
            RenderSettings.fogColor=new Color(.45f,.56f,.63f);
            var dust=new MeridianMesh();
            var random=new System.Random(41);
            float Rand()=>(float)random.NextDouble();
            for(int i=0;i<(Application.isMobilePlatform?425:2180);i++)
            {
                Vector3 p=new Vector3(-11+Rand()*22,.08f+Rand()*13,13+Rand()*34);
                float r=.006f+.03f*Rand();
                dust.Quad(p-X*r-Y*r,p+X*r-Y*r,p+X*r+Y*r,p-X*r+Y*r);
            }
            pollen=Glow(dust,new Color(3.55f,1.67f,.38f));
            foreach(var p in new[]{Coil,Brine,Aster,Nursery,Thermal})
            {
                var o=p+Y*(p==Thermal?.2f:1);
                Color tint=p==Coil||p==Brine?new Color(.03f,.74f,.89f):p==Nursery?new Color(1,.51f,.16f):new Color(.43f,.23f,.8f);
                var bloom=new MeridianMesh();
                bloom.Quad(o-X*2-Y*2,o+X*2-Y*2,o+X*2+Y*2,o-X*2+Y*2);
                Glow(bloom,tint*.63f);
                var lamp=TaskLight(kit.root,o-Z*.56f,tint,4.05f);
                lamp.intensity=3.1f*U*U;
            }
#if !UNITY_ANDROID || UNITY_EDITOR
            var volume=new MeridianMesh();
            for(int k=0;k<6;k++)
            {
                var o=new Vector3(-2,9,16+k*5);
                volume.Quad(o-X*12-Y*12,o-X*6-Y*12,o+X*13+Y*11,o+X*7+Y*11);
            }
            Glow(volume,new Color(.144f,.077f,.032f));
#endif
        }
        Transform Glow(MeridianMesh geometry,Color c)
        {
            var mat=kit.Own(new Material(Resources.Load<Shader>("Meridian/Halo")));
            mat.SetColor("_Tint",c);
            var t=kit.Mount(kit.root,"Scattering",geometry,mat);
            t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            return t;
        }
        void ReflectDeck()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            ShadeDeck();
            MobileFrame();
#endif
            if(!reflect || !view.enabled || inPrelude)return;
            pollen.localPosition=new Vector3(Sin(Time.time*.2f),.25f+.26f*Sin(Time.time*.7f),Cos(Time.time*.23f));
            if(!arriving && Here.z<10.3f || Time.time<nextReflection)return;
            nextReflection=Time.time+.05f;
            var eye=view.transform;
            reflect.transform.SetPositionAndRotation(Vector3.Reflect(eye.position,Y),
                Quaternion.LookRotation(Vector3.Reflect(eye.forward,Y),-Vector3.Reflect(eye.up,Y)));
            reflect.fieldOfView=view.fieldOfView;
            reflect.aspect=view.aspect;
            porcelain.SetFloat("_Exposure",shift==2?.48f:1);
            reflect.Render();
        }
    }
}
#endif

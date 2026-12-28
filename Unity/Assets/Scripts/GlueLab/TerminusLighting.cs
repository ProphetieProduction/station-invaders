#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        readonly List<(Light light,float power)> luminaires=new List<(Light,float)>();
        RenderPipelineAsset previousPipeline;
        UniversalRenderPipelineAsset prototypePipeline;
        VolumeProfile profile;

        void LightDeck(Light sun)
        {
            previousPipeline=QualitySettings.renderPipeline;
            if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset active)
            {
                prototypePipeline=Instantiate(active);
                prototypePipeline.shadowDistance=(Application.isMobilePlatform?8:42)*U;
                prototypePipeline.msaaSampleCount=Application.isMobilePlatform?2:4;
                QualitySettings.renderPipeline=prototypePipeline;
            }
            sun.transform.rotation=Quaternion.Euler(38,-141,0);
            sun.color=new Color(1,.951f,.883f);
            sun.intensity=1.68f;
            sun.shadows=Application.isMobilePlatform?LightShadows.Hard:LightShadows.Soft;
            sun.shadowStrength=.57f;
            sun.shadowBias=.35f;
            sun.shadowNormalBias=.24f;
            RenderSettings.sun=sun;
            var cameraData=view.GetUniversalAdditionalCameraData();
            // Prophétie 2049: protect enamel highlights, keep the orbital key neutral.
            view.allowHDR=true;
            cameraData.renderShadows=true;
            cameraData.renderPostProcessing=true;
            cameraData.antialiasing=Application.isMobilePlatform?AntialiasingMode.None:AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var volume=bay.gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile=profile;
            var bloom=profile.Add<Bloom>();
            bloom.intensity.Override(Application.isMobilePlatform?.085f:.16f);
            bloom.threshold.Override(1.35f);
            bloom.scatter.Override(.55f);
            var grade=profile.Add<ColorAdjustments>();
            grade.postExposure.Override(-.32f);
            grade.contrast.Override(3);
            grade.saturation.Override(-4);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var warm=new Color(1,.89f,.77f);
            var cool=new Color(.86f,.925f,1);
            void Lamp(Vector3 p,Color color,float radius,float power)
            {
                var l=new GameObject("Instrument light").AddComponent<Light>();
                l.transform.SetParent(bay.transform,false);
                l.transform.localPosition=p;
                l.type=LightType.Point;
                l.color=color;
                l.range=radius*U;
                l.intensity=power*U*U*.68f;
                luminaires.Add((l,l.intensity));
            }
            for(int z=14;z<=47;z+=6)
            {
                Lamp(new Vector3(0,4.25f,z),warm,7.15f,10f);
                for(int s=-1;s<=1;s+=2)
                {
                    Lamp(new Vector3(s*7.54f,2.69f,z),cool,5.7f,6.2f);
                    Lamp(new Vector3(s*5.77f,10.6f,z),warm,6.9f,8);
                }
            }
            for(int z=-10;z<=10;z+=4)
            {
                Lamp(new Vector3(-3.88f,3.21f,z),z==-6||z==6?cool:warm,5.4f,3.5f);
                Lamp(new Vector3(3.64f,3.54f,z),warm,5.4f,2.8f);
                Lamp(new Vector3(-3.9f,7.13f,z),warm,5,4.5f);
                Lamp(new Vector3(0,10.68f,z),cool,5.8f,3.4f);
            }
            Lamp(new Vector3(-1.8f,.29f,-10.65f),cool,1.45f,.16f);
            Lamp(new Vector3(4.1f,1.54f,-3.51f),cool,1.4f,.21f);
            Lamp(new Vector3(5,2.41f,7.08f),cool,4.3f,3.69f);
            Lamp(new Vector3(-4,9.6f,-7.36f),cool,3,1.6f);
            Lamp(new Vector3(-3.51f,.62f,-7.39f),warm,1.72f,.21f);
        }

        void SetLighting(float level,float dt)
        {
            float amount=1-Mathf.Exp(-dt*1.1f);
            softbox.intensity=Mathf.Lerp(softbox.intensity,1.68f*level,amount);
            float actual=softbox.intensity/1.68f;
            RenderSettings.ambientLight=Color.Lerp(new Color(.09f,.13f,.23f),new Color(.41f,.406f,.398f),actual);
            foreach(var (l,power) in luminaires) l.intensity=power*(.11f+.89f*actual*actual);
        }
        void RestoreLights()
        {
            if(reflect)reflect.targetTexture=null;
            if(reflection)reflection.Release();
            RenderSettings.fog=false;
            if(prototypePipeline)
            {
                QualitySettings.renderPipeline=previousPipeline;
                Destroy(prototypePipeline);
            }
            if(profile)
            {
                foreach(var c in profile.components)Destroy(c);
                Destroy(profile);
            }
            if(softbox)Destroy(softbox.gameObject);
            if(view)Destroy(view.gameObject);
        }
    }
}
#endif

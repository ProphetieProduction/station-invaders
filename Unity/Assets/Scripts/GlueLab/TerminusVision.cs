#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        StationFocus focus;
        bool referenceView;
        bool ShortVision => !referenceView && (!arriving || (inPrelude && view.cullingMask!=(1<<CloudLayer)));
        Color[] legendInks;
        float[] legendOpacity;

        void InitVision()
        {
            var ink=kit.Own(new Material(Resources.Load<Shader>("StationFocus")));
            ink.SetFloat("_LabUnits",U);
            focus=new StationFocus(ink);
#if UNITY_ANDROID && !UNITY_EDITOR
            visionProbe=PreviewFlag("stationVisionProbe");
#endif
            legendOpacity=System.Array.ConvertAll(legendInks,ink=>ink.a);
            RenderPipelineManager.beginCameraRendering+=FocusEye;
        }

        void FocusEye(ScriptableRenderContext context,Camera camera)
        {
            if(isActiveAndEnabled && camera==view && ShortVision)
                camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(focus);
        }

        // Fade the transparent plaques with the opaque scenery.
        bool Readable(int index,float metres)
        {
            var color=legendInks[index];
            if(ShortVision)color.a*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,4.5f,metres));
            if(legendOpacity[index]!=color.a)
            {
                TintGlyph(legends[index],color);
                legendOpacity[index]=color.a;
            }
            return color.a>0;
        }

        sealed class StationFocus : ScriptableRenderPass
        {
            readonly Material material;
            public int frames;
            public StationFocus(Material ink)
            {
                material=ink;
                renderPassEvent=RenderPassEvent.BeforeRenderingTransparents;
                requiresIntermediateTexture=true;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            sealed class Draw
            {
                public TextureHandle source;
                public Material material;
                public int pass;
            }

            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
            {
                var resources=frame.Get<UniversalResourceData>();
                var color=resources.activeColorTexture;
                // Inherit eye slices and formats. Only the soft image needs
                // storage. Hardware blending preserves near pixels in place.
                var desc=graph.GetTextureDesc(color);
                desc.width=Mathf.Max(1,desc.width/4);
                desc.height=Mathf.Max(1,desc.height/4);
                desc.msaaSamples=MSAASamples.None;
                desc.bindTextureMS=false;
                desc.filterMode=FilterMode.Bilinear;
                desc.clearBuffer=false;
                desc.name="Station peripheral light";
                var soft=graph.CreateTexture(desc);
                Add(graph,"Station reduce",color,soft,default,0);
                Add(graph,"Station focus",soft,color,resources.cameraDepthTexture,1);
                frames++;
            }

            void Add(RenderGraph graph,string name,TextureHandle source,TextureHandle target,TextureHandle depth,int pass)
            {
                using var builder=graph.AddRasterRenderPass<Draw>(name,out var draw);
                draw.source=source;
                draw.material=material;
                draw.pass=pass;
                builder.UseTexture(source);
                if(pass==1)builder.UseTexture(depth);
                builder.SetRenderAttachment(target,0,pass==0?AccessFlags.WriteAll:AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (Draw d,RasterGraphContext ctx)=>
                    Blitter.BlitTexture(ctx.cmd,d.source,new Vector4(1,1,0,0),d.material,d.pass));
            }
        }
    }
}
#endif

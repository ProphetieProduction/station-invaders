using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

// Build real material assets so URP retains the Lit variants in Android players.
[ScriptedImporter(1,"stationpbr")]
public sealed class StationSurfaceImporter : ScriptedImporter
{
    [System.Serializable]
    sealed class Spec
    {
        public string albedo = "";
        public float[] color = null, emission = null;
        public bool glow=false;
        public bool emissive=false, normal=false, doubleSided=false, cut=false;
        public float normalScale=1, occlusion=1, cutoff=.5f;
    }

    public override void OnImportAsset(AssetImportContext context)
    {
        string path=context.assetPath;
        string key=Path.GetFileNameWithoutExtension(path).Replace("_Surface","");
        string folder=path.Substring(0,path.LastIndexOf('/')+1);
        var spec=JsonUtility.FromJson<Spec>(File.ReadAllText(path));
        Texture2D Map(string name)
        {
            context.DependsOnArtifact(folder+name);
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+name);
            if(!texture)throw new InvalidDataException(folder+name);
            return texture;
        }
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=key,enableInstancing=true};
        var c=spec.color;
        mat.SetColor("_BaseColor",new Color(c[0],c[1],c[2],c[3]).gamma);
        if(!string.IsNullOrEmpty(spec.albedo))mat.SetTexture("_BaseMap",Map(spec.albedo));
        var mask=Map(key+"_Mask.png");
        mat.SetTexture("_MetallicGlossMap",mask);
        mat.SetFloat("_Smoothness",1);
        mat.SetTexture("_OcclusionMap",mask);
        mat.SetFloat("_OcclusionStrength",spec.occlusion);
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.EnableKeyword("_OCCLUSIONMAP");
        if(spec.normal)
        {
            mat.SetTexture("_BumpMap",Map(key+"_Normal.png"));
            mat.SetFloat("_BumpScale",spec.normalScale);
            mat.EnableKeyword("_NORMALMAP");
        }
        if(spec.emission!=null && spec.emission.Length==3)
        {
            var e=spec.emission;
            mat.EnableKeyword("_EMISSION");
            if(spec.glow)mat.SetTexture("_EmissionMap",Map(key+"_Glow.png"));
            mat.SetColor("_EmissionColor",new Color(e[0],e[1],e[2]));
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        }
        else if(spec.emissive)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",mat.GetTexture("_BaseMap"));
            mat.SetColor("_EmissionColor",new Color(.52f,.095f,.032f));
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        }
        if(spec.doubleSided)mat.SetFloat("_Cull",0);
        if(spec.cut)
        {
            mat.SetFloat("_AlphaClip",1);
            mat.SetFloat("_Cutoff",spec.cutoff);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType","TransparentCutout");
            mat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        context.AddObjectToAsset("surface",mat);
        context.SetMainObject(mat);
    }
}

sealed class StationTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/StationFittings/"))return;
        var settings=(TextureImporter)assetImporter;
        if(assetPath.EndsWith("_Normal.png"))settings.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_Mask.png"))
        {
            settings.sRGBTexture=false;
            settings.alphaSource=TextureImporterAlphaSource.FromInput;
            settings.alphaIsTransparency=false;
        }
        settings.mipmapEnabled=true;
    }
}

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // The creature recognises the same silhouettes on the ship and in its compass.
        // These are visual associations, not an alphabet or translations of crew speech.
        enum Mark { Orbit, Flask, Seed, Sprout, Brine, Aster, Crystal, Lock, Crew,
            Air, Bolt, Bell, Cargo, Habitat, Return, Sled, Lift, Wait, Flatten, Fly,
            Gum, Coffee, Roller, Tray, Gate, Flame }

        static Mark PanelMark(string text)
        {
            string key=text.Replace(" ","").ToUpperInvariant();
            if(key.Contains("SEEDVAULT"))return Mark.Seed;
            if(key.Contains("NACL"))return Mark.Crystal;
            if(key.Contains("ASTER"))return Mark.Aster;
            if(key.Contains("BRINE"))return Mark.Brine;
            if(key.Contains("GREENHOUSE") || key.Contains("SERRE") || key.Contains("CULTURE"))return Mark.Sprout;
            if(key.Contains("HALDEN"))return Mark.Flask;
            if(key.Contains("LOGISTICS") || key.Contains("COLLECTION"))return Mark.Cargo;
            if(key.Contains("POWER"))return Mark.Bolt;
            if(key.Contains("ISOLATION"))return Mark.Lock;
            if(key.Contains("RETURN"))return Mark.Return;
            if(key.Contains("HABITAT"))return Mark.Habitat;
            if(key.Contains("COMMONS"))return Mark.Crew;
            if(key.Contains("CALL") || key.Contains("PULSE"))return Mark.Bell;
            if(key.Contains("EVA") || key.Contains("GAS"))return Mark.Air;
            if(key.Contains("INTAKE"))return Mark.Gate;
            return Mark.Orbit;
        }

        static Mark CompassMark(string leg)=>leg switch
        {
            "Jet"=>Mark.Flame, "Gum"=>Mark.Gum, "Coffee"=>Mark.Coffee, "Roller"=>Mark.Roller,
            "Brine"=>Mark.Brine, "Salt coil"=>Mark.Crystal, "Aster"=>Mark.Aster,
            "Plume" or "Launch"=>Mark.Fly, "Echo seal"=>Mark.Lock,
            "Nursery" or "Vault entry"=>Mark.Seed,
            "Sprout" or "Garden" or "Basil" or "Basil lane" or "Culture B"=>Mark.Sprout,
            "South sled" or "Lab sled" or "Garden sled"=>Mark.Sled,
            "Lift" or "Lift down" or "Lift base"=>Mark.Lift, "R-12"=>Mark.Flask,
            "Wait here"=>Mark.Wait, "Open tray" or "Tray lane"=>Mark.Tray,
            "B exit"=>Mark.Return, "Flatten"=>Mark.Flatten, "Red plate"=>Mark.Bell,
            "B approach" or "Align B" or "B entry" or "Gym lane"=>Mark.Gate,
            _=>Mark.Crew
        };

        readonly Dictionary<(Mark,bool),Mesh> glyphMeshes=new();
        Material glyphMaterial;
        MaterialPropertyBlock glyphBlock;
        static readonly int GlyphInk=Shader.PropertyToID("_GlyphInk");

        void TintGlyph(Renderer target,Color ink)
        {
            glyphBlock.SetVector(GlyphInk,ink.linear);
            target.SetPropertyBlock(glyphBlock);
        }

        Renderer[] InstallGlyphs()
        {
            // Includes dormant prefab fittings. Do this before the player's menu is built.
            var labels=bay.GetComponentsInChildren<TextMesh>(true);
            var panels=new Renderer[labels.Length];
            glyphMaterial=kit.Own(new Material(Resources.Load<Shader>("Meridian/Inlay")));
            glyphMaterial.SetFloat("_Card",2);
            glyphBlock=new MaterialPropertyBlock();
            legendInks=new Color[labels.Length];
            for(int i=0;i<labels.Length;i++)
            {
                var label=labels[i];
                var mark=PanelMark(label.text);
                label.text=string.Empty;
                label.GetComponent<Renderer>().enabled=false;
                var panel=NewGlyph(label.transform,label.name,label.color);
                panel.sharedMesh=Glyph(mark,true);
                panel.transform.localScale=Vector3.one*(label.characterSize*label.fontSize*.12f);
                panels[i]=panel.GetComponent<Renderer>();
                legendInks[i]=label.color;
            }
            int words=0;
            foreach(var label in labels)if(!string.IsNullOrEmpty(label.text))words++;
            Debug.Log($"[Glyphs] panels={panels.Length} words={words}");
            return panels;
        }

        MeshFilter NewGlyph(Transform parent,string label,Color ink)
        {
            var t=MeridianKit.Child(parent,label);
            var mesh=t.gameObject.AddComponent<MeshFilter>();
            var renderer=t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=glyphMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            TintGlyph(renderer,ink);
            return mesh;
        }

        // A single flat mesh per motif, including both wings of a station plaque.
        // Coordinates in tenths of a radius. All marks remain distinct in monochrome.
        Mesh Glyph(Mark mark,bool panel=false)
        {
            if(glyphMeshes.TryGetValue((mark,panel),out var cached))return cached;
            var mesh=new MeridianMesh();
            void Stroke(Vector3 a,Vector3 b,float width=1.9f)
            {
                Vector3 d=(b-a).normalized*.011f;
                Vector3 n=Vector3.Cross(Vector3.forward,d)*(width/.44f);
                a=a*.05f-d;b=b*.05f+d;
                mesh.Quad(a+n,b+n,b-n,a-n);
            }
            void Path(params int[] xy)
            {
                for(int j=2;j<xy.Length;j+=2)
                    Stroke(new Vector3(xy[j-2],xy[j-1]),new Vector3(xy[j],xy[j+1]));
            }
            void Ring(float x,float y,float r,float width=1.9f)
            {
                var p=new Vector3(x+r,y);
                for(int j=1;j<=20;j++)
                {
                    float a=Mathf.PI*.1f*j;
                    var q=new Vector3(x+r*Mathf.Cos(a),y+r*Mathf.Sin(a));
                    Stroke(p,q,width);p=q;
                }
            }
            void Leaf()
            {
                Path(0,-7,0,1,3,5,9,6,7,1,0,-1,-6,0,-9,5,-4,5,0,1);
            }

            switch(mark)
            {
                case Mark.Seed:
                    Leaf();Path(-13,-7,-13,2,-9,8,0,10,9,8,13,2,13,-7,-13,-7);break;
                case Mark.Sprout:
                    Leaf();Path(-8,-7,8,-7);break;
                case Mark.Orbit:
                    Ring(0,0,7);Path(-9,1,-14,-5,-5,-4,11,3,14,6,9,6);break;
                case Mark.Flask:
                    Path(-5,9,5,9);Path(-3,9,-3,3,-10,-8,10,-8,3,3,3,9);
                    Path(-6,-2,6,-2);Ring(0,-5,1);break;
                case Mark.Brine:
                    Path(0,9,-6,0,-6,-4,-3,-7,3,-7,6,-4,6,0,0,9);
                    Path(-11,-1,-7,1,-2,-1,2,1,7,-1,11,1);break;
                case Mark.Aster:
                    for(int i=0;i<5;i++)
                    {
                        float a=i*Mathf.PI*.4f;
                        Ring(6*Mathf.Sin(a),6*Mathf.Cos(a),2.7f,1.6f);
                    }
                    Ring(0,0,1);break;
                case Mark.Crystal:
                    Path(0,9,-8,4,-8,-4,0,-9,8,-4,8,4,0,9);
                    Path(-8,4,0,-1,8,4);Path(0,-1,0,-9);break;
                case Mark.Lock:
                    Path(-5,1,-5,6,-2,9,2,9,5,6,5,1);
                    Path(-8,1,8,1,8,-8,-8,-8,-8,1);Path(0,-2,0,-5);break;
                case Mark.Crew:
                    Ring(0,4,4);Path(-9,-8,-8,-4,0,-2,8,-4,9,-8);break;
                case Mark.Air:
                    Ring(-5,0,5);Ring(5,5,3);Ring(5,-5,2);break;
                case Mark.Bolt:
                    Path(5,9,-7,-2,0,-2,-4,-9,8,2,1,2,5,9);break;
                case Mark.Bell:
                    Ring(0,0,2);for(int k=-1;k<=1;k+=2)
                    {Path(k*4,5,k*6,0,k*4,-5);Path(k*7,8,k*11,0,k*7,-8);}break;
                case Mark.Habitat:
                    Path(-10,0,0,8,10,0);Path(-7,1,-7,-7,7,-7,7,1);Ring(0,-2,2);break;
                case Mark.Cargo:
                    Path(-10,7,10,7,10,-7,-10,-7,-10,7);Path(-10,2,10,2);Path(-2,7,-2,-7);break;
                case Mark.Return:
                    Path(-9,3,6,3,9,0,6,-5,-2,-5);Path(-3,9,-9,3,-3,-3);break;
                case Mark.Sled:
                    Path(-11,4,-7,-3,7,-3,11,4);Path(-9,-7,9,-7);Path(-4,3,4,3);break;
                case Mark.Lift:
                    Path(-8,4,0,9,8,4);Path(-8,-4,0,-9,8,-4);Path(-11,0,11,0);break;
                case Mark.Wait:
                    Ring(0,0,9);Path(0,6,0,0,4,-3);break;
                case Mark.Flatten:
                    Path(-9,-5,9,-5);Path(-9,6,9,6);Path(-6,-1,6,-1);break;
                case Mark.Fly:
                    Path(-8,1,0,9,8,1);Path(0,9,0,-8);Path(-7,-3,-7,-7);Path(7,-3,7,-7);break;
                case Mark.Gum:
                    Path(-7,1,-3,5,5,4,8,0,5,-5,-4,-4,-7,1);
                    Path(-5,2,-11,6,-11,-5,-5,-2);Path(6,2,12,6,12,-5,6,-2);break;
                case Mark.Coffee:
                    Path(-8,2,5,2,4,-7,-6,-7,-8,2);Path(5,1,10,0,9,-4,5,-5);
                    Path(-5,4,-6,7,-4,9);Path(1,4,0,7,2,9);break;
                case Mark.Roller:
                    Ring(-5,0,5);Ring(5,0,5);Path(-6,8,6,8);Path(-6,-8,6,-8);break;
                case Mark.Tray:
                    Path(-10,2,-10,-7,10,-7,10,2);Path(-4,-3,4,-3);Path(-10,6,10,6);break;
                case Mark.Flame:
                    Path(-1,11,4,5,4,1,8,4,9,-3,5,-9,-5,-9,-9,-4,-8,3,-5,0,-1,6,-1,11);
                    Path(-3,-8,0,-2,3,-8);break;
                case Mark.Gate:
                    Path(-8,-8,-8,8,8,8,8,-8);Path(-4,-3,0,2,4,-3);break;
            }
            if(panel)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Path(18*s,5,23*s,0,18*s,-5);
                    Path(29*s,0,39*s,0);
                }
            }
            var result=kit.Own(mesh.Build("Pollen "+mark));
            glyphMeshes.Add((mark,panel),result);
            return result;
        }
    }
}
#endif

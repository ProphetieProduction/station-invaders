#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        const string LogKey="StationInvaders.Terminus.1.diary";
        // Save bits keep their original order. The creature remembers events as shapes.
        static readonly Mark[] Pages={
            Mark.Brine,Mark.Aster,Mark.Seed,Mark.Bell,Mark.Orbit,Mark.Air,
            Mark.Sprout,Mark.Crew,Mark.Wait,Mark.Cargo,Mark.Tray,Mark.Flask
        };
        static readonly Mark[] Keepsakes={
            Mark.Bolt,Mark.Fly,Mark.Bell,Mark.Seed,Mark.Gate,Mark.Sprout,Mark.Flask,Mark.Return,
            Mark.Wait,Mark.Crew,Mark.Cargo,Mark.Aster,Mark.Orbit,Mark.Habitat,Mark.Tray
        };
        Mark JournalMark(int page)=>(logs&(1<<page))!=0?Pages[page]:Mark.Lock;

        // Draw the same stroke quads used by the binocular compass. Cache each
        // desktop stamp once and release it with the rest of the station kit.
        readonly System.Collections.Generic.Dictionary<Mark,Texture2D> stamps=new();
        Texture2D Stamp(Mark mark)
        {
            if(stamps.TryGetValue(mark,out var stamp))return stamp;
            const int size=128;
            stamp=kit.Own(new Texture2D(size,size,TextureFormat.RGBA32,true));
            var pixels=new Color32[size*size];
            var points=Glyph(mark).vertices;
            for(int i=0;i<points.Length;i+=4)
            {
                Vector2 Pixel(int k)=>(Vector2)points[i+k]*80+Vector2.one*(size*.5f);
                var a=Pixel(0);
                var x=Pixel(1)-a;
                var y=Pixel(3)-a;
                var lo=a+Vector2.Min(Vector2.zero,x)+Vector2.Min(Vector2.zero,y);
                var hi=a+Vector2.Max(Vector2.zero,x)+Vector2.Max(Vector2.zero,y);
                for(int v=Max(0,FloorToInt(lo.y));v<Min(size,CeilToInt(hi.y));v++)
                    for(int u=Max(0,FloorToInt(lo.x));u<Min(size,CeilToInt(hi.x));u++)
                    {
                        var delta=new Vector2(u+.5f,v+.5f)-a;
                        float dx=Vector2.Dot(x,delta),dy=Vector2.Dot(y,delta);
                        if(dx>=0 && dx<=x.sqrMagnitude && dy>=0 && dy<=y.sqrMagnitude)
                            pixels[v*size+u]=Color.white;
                    }
            }
            stamp.SetPixels32(pixels);
            stamp.Apply(true,true);
            stamps.Add(mark,stamp);
            return stamp;
        }

        int section;
        void RestoreRecords()
        {
            logs=PlayerPrefs.GetInt(LogKey,0);
            GardenCrew();
        }
        void ReadField(int index)
        {
            if((logs&(1<<index))!=0)return;
            logs|=1<<index;section=index/3;
            if(!gumProbe && !Application.isBatchMode){PlayerPrefs.SetInt(LogKey,logs);PlayerPrefs.Save();}
            if(BitCount(logs)>=8)Award(6);
        }
        static Vector3 Plane(float x,float z)=>new Vector3(x,0,z);
        bool FieldUI(float w,float h,GUIStyle body)
        {
            var k=Keyboard.current;
            if(Expired || carrier>=0)return false;
            bool map=GardenSide && k.mKey.isPressed;
            float x=w*.5f-491,y=h*.5f-275;
            void Fill(float a,float b,float width,float height,Color c)
            {
                GUI.color=c;GUI.DrawTexture(new Rect(x+a,y+b,width,height),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            void Symbol(float a,float b,float size,Mark mark,Color c)
            {
                GUI.color=c;
                GUI.DrawTexture(new Rect(x+a-size*.5f,y+b-size*.5f,size,size),Stamp(mark));
                GUI.color=Color.white;
            }
            Color cyan=new Color(.13f,.84f,.72f), gold=new Color(1,.66f,.31f),mute=new Color(.53f,.65f,.7f);
            if(k.tabKey.isPressed || map)
            {
                Fill(0,0,982,550,new Color(.016f,.053f,.085f,.975f));
                Fill(0,0,982,3,gold);
                if(map)
                {
                    // Look north along the local spin axis with the lab at the foot of the plan.
                    void Point(Vector3 p,Color colour,Mark? icon=null,float radius=5)
                    {
                        float a=228+p.x*11,b=475-(p.z-12)*11;
                        Fill(a-radius,b-radius,2*radius,2*radius,colour);
                        if(icon.HasValue)Symbol(a+21,b,35,icon.Value,colour);
                    }
                    Fill(52,79,352,396,new Color(.066f,.135f,.18f));
                    Fill(52,232,352,4,opened?cyan:gold);
                    Fill(205,474,46,40,new Color(.066f,.135f,.18f));
                    foreach(var warm in BioRefuge.BioRefugeSource.ActiveSources)
                        if(warm.Center.z>12*U)
                            Point(warm.Center/U,new Color(.12f,.32f,.29f),null,warm.Radius/U*8);
                    Point(Berth,ivory,Mark.Sled);
                    Point(Coil,aqua,Mark.Crystal);
                    Point(Brine,cyan,Mark.Brine);
                    Point(Thermal,ivory,Mark.Fly);
                    Point(Aster,ivory,Mark.Aster);
                    Point(Lock,gold,Mark.Lock);
                    Point(Nursery,gold,Mark.Seed);
                    Point(ReturnPort,ivory,Mark.Return);
                    Point(scarab.localPosition,new Color(1,.31f,.26f),Mark.Roller);
                    if(gardener.gameObject.activeSelf)Point(gardener.localPosition,Color.yellow,Mark.Crew);
                    Point(Here,Color.white,null,6);
                    Point(Here+surfaceFrame*Z*1.08f,Color.white,null,2);
                    Symbol(226,505,38,Mark.Flask,aqua);
                    void Route(int row,Mark source,Mark destination,bool done)
                    {
                        float at=114+row*78;
                        Symbol(543,at,75,source,ivory);
                        Symbol(693,at,72,Mark.Sled,done?cyan:mute);
                        Symbol(848,at,75,destination,done?gold:mute);
                        if(done)Fill(489,at+36,408,2,gold);
                    }
                    Route(0,Mark.Crystal,Mark.Brine,haveBrine);
                    Route(1,Mark.Fly,Mark.Aster,haveAster);
                    Route(2,Mark.Bell,Mark.Lock,opened);
                    Route(3,Mark.Seed,Mark.Return,brood);
                    Route(4,Mark.Flask,Mark.Crew,witnessed);
                    for(int j=0;j<3;j++)Symbol(639+j*55,502,50,Mark.Sprout,(picked&(1<<j))!=0?gold:mute);
                }
                else
                {
                    Fill(25+25*section,85,15,2,gold);
                    for(int i=0;i<3;i++)
                    {
                        int page=3*section+i;
                        bool known=(logs&(1<<page))!=0;
                        float at=162+i*132;
                        Symbol(306,at,141,JournalMark(page),known?gold:mute);
                        for(int j=0;j<Pages.Length;j++)
                            Fill(141+28*j,at+57,21,j==page?5:2,(logs&(1<<j))!=0?cyan:mute);
                    }
                    Fill(649,56,1,441,mute);
                    for(int j=0;j<Medals.Length;j++)
                    {
                        bool got=(awards&(1<<j))!=0;
                        Symbol(713+94*(j%3),136+79*(j/3),70,got?Keepsakes[j]:Mark.Lock,got?gold:mute);
                    }
                }
                return true;
            }
            if((WatchingNoor || WatchingBrine) && !k.f1Key.isPressed)return true;
            if(Time.time<diaryUntil)Strip(w*.5f,104,"+   "+reward+"     /     Tab   Journal",body,true);
            if(!GardenSide || k.f1Key.isPressed)return false;
            string heat=shuttle?"In transit":safe?"Sheltered":"Fading    "+CeilToInt(Max(0,Buffer-cold))+" s";
            Strip(w*.5f,19,$"STATION INVADERS     /     Day {Day}     /     {heat}       M   Chart      Tab   Notes      F1   Help",body);
            if(left.held || right.held)Strip(w*.5f,57,(Paired?"Two anchors":"One anchor")+"    /    "+(tension>=.98f?"Full draw   /   Space":"Pull back   "+RoundToInt(tension*100)+"%"),body,true);
            else if((hunting || stun>0)&&haveBrine)Strip(w*.5f,57,cooldown>0?"Recovery   "+CeilToInt(cooldown)+" s":"Q   Discharge",body,true);
            Strip(w*.5f,h-58,RouteHint(),body);
            return true;
        }
    }
}
#endif

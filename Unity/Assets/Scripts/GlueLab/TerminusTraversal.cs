#if UNITY_EDITOR_WIN
using System;
using System.IO;
using System.Reflection;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using UnityEditor.SceneManagement;
using StationInvaders.Lab;

[InitializeOnLoad, DefaultExecutionOrder(-1000)]
public sealed class TerminusTraversal : MonoBehaviour
{
    static TerminusTraversal()
    {
        EditorApplication.playModeStateChanged += state => {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Traversal",false))
                new GameObject("Traversal").AddComponent<TerminusTraversal>();
        };
    }
    public static void Begin()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/GlueLab.unity");
        SessionState.SetBool("Traversal",true);
        EditorApplication.EnterPlaymode();
    }
    public static void Sampling()
    {
        SessionState.SetBool("SamplingTrial",true);
        Begin();
    }

    int trial, frame;
    bool sampling, noticed, lifted;
    void CheckSampling(StationBay bay,Vector3 p)
    {
        // Stage only the starting sightline. All decisions, travel and drop-off
        // use the scene's normal Update path and simulated player controls.
        void Set(string key,object value) => typeof(GlueLab).GetField(key,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(lab,value);
        if(frame==0)
        {
            bay.crew[0].localPosition=new Vector3(.45f,0,-2);
            bay.crew[0].localRotation=Quaternion.identity;
            Set("position",new Vector3(.45f,0,-.65f+.08f*trial)*LabHabitat.Units);
            Set("protection",0f);
            Set("surfaceFrame",Quaternion.identity);
            noticed=lifted=false;
        }
        int carrier=Field<int>("carrier");
        if(Field<int>("observerId")==0)noticed=true;
        if(carrier>=0)
        {
            if(!noticed || carrier!=0 || Field<bool>("assay")!=(trial!=2))
                throw new Exception("Unexpected pickup in trial "+trial);
            if(p.y>.55f && Field<Transform>("pad").gameObject.activeSelf)lifted=true;
        }
        if(frame>0 && lifted && carrier<0)
        {
            var target=trial!=2?bay.reader.localPosition+new Vector3(.41f,.012f,0):bay.recycle.localPosition;
            if(!noticed || Vector3.Distance(p,target)>.01f || Field<bool>("disguised") ||
               Field<Transform>("pad").gameObject.activeSelf)throw new Exception("Bad release "+p);
            Log($"Trial {trial} succeeded at {p} after {frame} frames");
            if(++trial==3){End(true,"Still, flat and moving encounters");return;}
            frame=0;
        }
        else if(++frame>1150 || (!noticed && frame>15))throw new Exception($"No outcome in trial {trial} at {p}");
        keyState=trial==1?new KeyboardState(Key.LeftShift):trial==2 && carrier<0?new KeyboardState(Key.W):new KeyboardState();
        InputSystem.QueueStateEvent(keys,keyState);
        InputSystem.Update();
        n++;
    }

    public static void Observe()
    {
        SessionState.SetBool("CeilingTrial",true);
        Begin();
    }
    public static void Garden()
    {
        SessionState.SetBool("GardenTrial",true);
        Begin();
    }
    public static void Reunion()
    {
        SessionState.SetBool("ReunionTrial",true);
        Garden();
    }
    // Replay just the first few metres with the same input tape. A camera
    // inspection has its own evidence and cannot count as a mission pass.
    public static void Departure()
    {
        SessionState.SetBool("DepartureTrial",true);
        Garden();
    }
    public static void Cutting()
    {
        SessionState.SetBool("CuttingTrial",true);
        Garden();
    }
    public static void Clouds()
    {
        SessionState.SetBool("CloudTrial",true);
        Garden();
    }
    TerminusReel movie;
    bool opening,sawChild,sawEcho,sawPause,sawHold,sawCarry,sawRelease,sawGlass;
    bool sawReunion,sawCoil;
    void WatchClouds(Vector3 p)
    {
        bool sky=Field<bool>("inPrelude"),gate=Field<bool>("preludeRelease");
        float t=Field<float>("preludeTime"),clock=Field<float>("elapsed");
        if((sky || gate) && (clock>0 || Field<float>("cold")>0))
        { End(false,"Time advanced during opening");return; }
        if(n==48 || n==111 || n==190 || n==237 || n==283 || n==338 || n==361 ||
            n==414 || n==482 || n==538 || n==560 || n==585 || n==626 || n==669 || n==705 || n==728 || n==737 || n==749 || n==762 || n==768 || n==822)
        {
            Log($"CLOUD n={n} touch={Field<bool>("answeredGlass")} active={sky} focus={Field<bool>("xrFocus")} paused={Field<bool>("xrPaused")} t={t:F3} clock={clock:F3} echo={Field<float>("echoFlat"):F3} grip={Field<float>("preludeReach"):F2} entry={gate}");
            Shot();
        }
        if(sky && t>1 && t<4 && Field<Transform>("cloudYoung").gameObject.activeInHierarchy)sawChild=true;
        if(sky && Field<float>("echoFlat")>.9f)sawEcho=true;
        if(n==338 && sky && t==10 && !Field<bool>("preludeCaught"))sawPause=true;
        if(sky && Field<float>("preludeReach")>.97f)sawHold=true;
        if(sky && t>17 && Field<Transform>("transfer").gameObject.activeInHierarchy)sawCarry=true;
        if(sky && t>14 && t<17 && Field<bool>("answeredGlass"))sawGlass=true;
        if(gate && p.z>14.58f && p.z<14.62f)sawRelease=true;
        float cue=lab.ReunionTime;
        if(cue>=0 && (sky || gate || !sawRelease || Mathf.Abs(cue-clock)>.07f))
        { End(false,"Cue outside free play");return; }
        if(n==830 || n==847 || n==855 || n==871 || n==879 || n==886 || n==901 || n==914 || n==923 || n==935)
        {
            Log($"CLOUD n={n} cue={cue:F3} clock={clock:F3} seed={Field<Transform>("seed").localPosition:F2}");
            Shot();
        }
        if(cue>=1.65f && cue<1.9f && Field<Transform>("seed").localPosition.x>-5.65f)sawReunion=true;
        if(cue>=3.45f && cue<3.75f && Field<Transform>("signalBed").gameObject.activeSelf)sawCoil=true;
        if(n!=969)return;
        bool clean=!sky && !gate && !Field<bool>("arriving") && !Field<Transform>("clouds") &&
            !Field<Transform>("transfer").gameObject.activeInHierarchy && Field<GameObject>("restingSuit").activeSelf;
        Shot();
        bool ended=cue<0 && !Field<Transform>("signalBed").gameObject.activeSelf;
        End(sawChild && sawEcho && sawPause && sawHold && sawCarry && sawGlass && sawRelease && clean &&
            sawReunion && sawCoil && ended && p.z>14.9f && clock>4.8f && clock<5.2f,
            $"Cloud passage. Child={sawChild} echo={sawEcho} pause={sawPause} hold={sawHold} carry={sawCarry} touch={sawGlass} release={sawRelease} clean={clean} reunion={sawReunion} coil={sawCoil} quiet={ended} z={p.z:F2} clock={clock:F2}");
    }
    bool cutting,seenRim,seenLanding,seenBow,seenAnswer;
    string[] ReturnOnFoot(string[] route)
    {
        // Stop just before the boarding button after the school hatches.
        // Keep camera studies separate from the real keyboard inputs.
        int back=Array.IndexOf(route,"325 S");
        if(back<0 || route[back+1]!="14" || route[back+2]!="2 Q" || route[back+3]!="201")
            throw new InvalidDataException("Missing nursery departure");
        return route.Take(back+2).Concat(new[]{
            "692 S","10","49 LeftArrow","855","94 W","100","40 LeftShift","145"
        }).ToArray();
    }
    void WatchCutting(Camera camera)
    {
        if(n<6042)return;
        var visit=Field<CuttingVisit>("visit");
        var guest=Field<Transform>("leafGuest");
        var point=camera.WorldToViewportPoint(guest.position);
        bool inView=guest.gameObject.activeInHierarchy && point.z>0 &&
            point.x>0 && point.x<1 && point.y>0 && point.y<1;
        void Mark(string stage)
        {
            Log($"GUEST {stage} {n} projected={inView} shared={Field<float>("sharedWalk"):F3} near={visit.near:F2} hide={visit.hide:F2} played={visit.played}");
            Shot();
        }
        if(!seenRim && inView && Field<float>("peek")>.99f && visit.near==0)
        { seenRim=true;Mark("Rim"); }
        if(!seenLanding && inView && visit.near>.98f)
        { seenLanding=true;Mark("Landing"); }
        if(!seenBow && inView && visit.hide>.95f)
        { seenBow=true;Mark("Hide"); }
        if(!seenAnswer && inView && visit.played && visit.hop>.30f && visit.hop<.50f)
        { seenAnswer=true;Mark("Answer"); }
        if(n==8027)
        {
            Mark("End");
            End(seenRim && seenLanding && seenBow && seenAnswer && Field<bool>("brood") &&
                Field<int>("answers")==0 && !Field<bool>("witnessed") && !Field<bool>("shuttle"),
                $"Cutting visit. Rim={seenRim} landing={seenLanding} hide={seenBow} answer={seenAnswer}");
        }
    }
    bool departure;
    bool reunion;
    int witnessedStages;
    void WatchCard(Camera view)
    {
        var record=Field<TerminusWitness>("souvenir");
        var stage=record.Phase;
        // The terminal stage is no longer ticked, so its age remains zero.
        if(stage==TerminusWitness.Part.Table || (stage!=TerminusWitness.Part.Left && record.Age<1.9f))return;
        bool reply=stage==TerminusWitness.Part.Compare && record.Age>=6.3f;
        int flag=reply?256:1<<(int)stage;
        if((witnessedStages&flag)!=0)return;
        witnessedStages|=flag;
        Log($"CARD {n} {stage} age={record.Age:F1} t={Field<float>("elapsed"):F2}");
        var lens=Instantiate(view);
        lens.GetComponent<AudioListener>().enabled=false;
        bool room=stage==TerminusWitness.Part.Carry;
        bool two=stage==TerminusWitness.Part.Compare;
        bool close=stage==TerminusWitness.Part.Display;
        bool above=stage==TerminusWitness.Part.Left;
        var point=room?new Vector3(-4.7f,2.2f,-1.6f):two?new Vector3(-4.06f,1.45f,-6.25f):
            above?new Vector3(-2.86f,7.5f,-6.34f):close?new Vector3(-3.41f,.17f,-6.96f):new Vector3(-4.06f,1.22f,-5.92f);
        var target=room?new Vector3(-3.25f,1,-.18f):above?new Vector3(-3f,0,-6.5f):
            close?new Vector3(-3.34f,.048f,-6.644f):new Vector3(-2.70f,.92f,-6.38f);
        lens.transform.position=point*LabHabitat.Units;
        lens.transform.LookAt(target*LabHabitat.Units);
        lens.fieldOfView=65;
        Shot(lens);
        Destroy(lens.gameObject);
    }
    bool observing,garden;
    float attachedAt=-1, previousCue;
    int heard, checkedSeconds;
    float maxDrift,maxGap;
    Vector3 fixedPoint;
    string previousText;
    bool ObserveFrame(Vector3 p,Vector3 normal,StationBay b)
    {
        float t=Field<float>("elapsed");
        if(attachedAt<0 && Field<bool>("listening") && normal.y<-.99f && p.y>11.99f)
        {
            attachedAt=previousCue=t;
            fixedPoint=p;
            Log("ROOF "+t.ToString("F2")+" "+p);
        }
        if(attachedAt<0 && n%40==0)Log($"PIP t={t:F1} request={Field<bool>("requested")} transit={Field<float>("transit"):F1} position={b.pip.localPosition}");
        if(attachedAt<0 && t>25){Shot();End(false,"no arrival");return true;}
        if(attachedAt<0)return false;
        maxDrift=Mathf.Max(maxDrift,Vector3.Distance(p,fixedPoint));
        if(maxDrift>.01f || !Field<bool>("listening") || Field<float>("cold")>1 && t-attachedAt>4)
        {Shot();End(false,"lost perch");return true;}
        string text=Field<string>("exchange");
        if(Time.time<Field<float>("captionUntil") && !string.IsNullOrEmpty(text) && text!=previousText)
        {
            previousText=text;
            maxGap=Mathf.Max(maxGap,t-previousCue);
            previousCue=t;heard++;
            Log($"LINE {t:F1} {text}  /  {b.crew[0].localPosition} {b.crew[1].localPosition} {b.crew[2].localPosition}");
        }
        int sec=(int)t;
        if(sec>checkedSeconds)
        {
            checkedSeconds=sec;
            if(sec==73 || sec==164 || sec==371)
                Shot(Field<Camera>("relay"));
            if(sec==26 || sec==70 || sec==167 || sec==204 || sec==280 || sec==312 || sec==338 ||
               sec==386 || sec==415 || sec==464 || sec==510 || sec==605)
                Shot();
            if(sec==72 || sec==170 || sec==199 || sec==286 || sec==379 || sec==318 || sec==309 || sec==550 || sec==413 || sec==604)
            {
                var relay=Field<Camera>("relay");
                Log($"RELAY {sec} {Field<string>("channel")}");
                if(relay && Field<string>("channel")!=null) {feeds++;Shot(relay);}
            }
        }
        if(t-attachedAt<600)return false;
        Shot();
        int spilled=Field<int>("spills"), cleared=Field<int>("cleared"), cards=Field<int>("deals");
        int pulses=Field<int>("pulses");
        bool ok=heard>=40 && maxGap<35 && spilled==1 && cleared==1 && cards==1 && pulses>=5 &&
                Field<int>("answers")==0 && feeds==10;
        string result=$"hands off {t-attachedAt:F2} s drift {maxDrift:F4} m, {heard} caption cues, longest gap {maxGap:F1} s, coffee {spilled}/{cleared}, deal {cards}, pulses {pulses}, feeds {feeds}";
        if(!ok){End(false,result);return true;}
        Log("WATCH "+result);
        // Beyond the ten-minute hands-off sample, test the controls and the next two shifts.
        checking=true;
        remaining=0;
        return false;
    }
    int feeds;
    bool checking;
    void CheckLookout()
    {
        float t=Field<float>("elapsed");
        bool listening=Field<bool>("listening");
        string caption=Field<string>("exchange");
        int person=Field<int>("portrait");
        Log($"CONTROL {t:F2} listening={listening} focus={person} mute={Field<bool>("muteFeed")} words={Field<bool>("showWords")} {caption}");
        if(!listening || Field<int>("answers")!=0 || Field<float>("cold")>0)
            throw new Exception("Unexpected change of state during observation");
    }
    int n, line, remaining;
    string action;
    string[] commands;
    GlueLab lab;
    Keyboard keys;
    Mouse mouse;
    Vector3 last;
    KeyboardState keyState;
    MouseState pointer;
    T Field<T>(string name)=>(T)typeof(GlueLab).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lab);
    string Trace=>sampling?"Logs/sampling.txt":opening?"Logs/clouds.txt":cutting?"Logs/cutting.txt":departure?"Logs/departure.txt":reunion?"Logs/reunion.txt":garden?"Logs/garden.txt":observing?"Logs/ceiling.txt":"Logs/run.txt";
    void Log(string text)=>File.AppendAllText(Trace,text+"\n");
    void End(bool ok,string reason)
    {
        if(movie!=null)
        {
            var reel=movie;
            movie=null;
            reel.Dispose();
        }
        Log((ok?"PASS ":"STOP ")+reason);
        SessionState.SetBool("Traversal",false);
        SessionState.SetBool("SamplingTrial",false);
        SessionState.SetBool("ReunionTrial",false);
        SessionState.SetBool("DepartureTrial",false);
        SessionState.SetBool("CloudTrial",false);
        SessionState.SetBool("CuttingTrial",false);
        SessionState.SetBool("GardenTrial",false);
        SessionState.SetBool("CeilingTrial",false);
        enabled=false;
        EditorApplication.Exit(ok?0:1);
    }
    void Shot(Camera observer=null){
        var cam=observer?observer:Field<Camera>("view");
        if(garden)
        {
            var field=typeof(GlueLab).GetField("view",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var primary=Field<Camera>("view");
            if(observer)field.SetValue(lab,observer);
            typeof(GlueLab).GetField("nextReflection",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(lab,0f);
            cam.enabled=true;
            var m=typeof(GlueLab).GetMethod("ReflectDeck",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            try{m.Invoke(lab,null);}
            finally{cam.enabled=false;field.SetValue(lab,primary);}
        }
        var rt=new RenderTexture(1200,700,24);
        var old=cam.targetTexture;
        var lastRT=RenderTexture.active;
        cam.targetTexture=rt;

        cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(1200,700,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1200,700),0,0);
        tex.Apply();
        System.IO.File.WriteAllBytes((opening?"Logs/clouds":cutting?"Logs/cutting":departure?"Logs/departure":reunion?"Logs/reunion":garden?"Logs/garden":observing?"Logs/ceiling":"Logs/race")+n+".png",tex.EncodeToPNG());
        cam.targetTexture=old;
        RenderTexture.active=lastRT;
        rt.Release();
        Destroy(rt);
        Destroy(tex);
    }
    void Update(){
        try{
            if(n==0){
                sampling=SessionState.GetBool("SamplingTrial",false);
                if(sampling)AudioListener.volume=0;
                observing=SessionState.GetBool("CeilingTrial",false);
                reunion=SessionState.GetBool("ReunionTrial",false);
                departure=SessionState.GetBool("DepartureTrial",false);
                garden=SessionState.GetBool("GardenTrial",false);
                commands=garden?File.ReadAllLines("../QA/MeridianTraversal.txt"):observing?new[]{"1 L","9","2 O","12900","2 Z I Y","50","verify 1","2 Z I Y","20","verify -1","112 T","100","verify -1","796 T","75","verify -1","2 O","25","done"}:new[]{"1 L"}.Concat(File.ReadAllLines("../QA/TerminusTraversal.txt")).ToArray();
                cutting=SessionState.GetBool("CuttingTrial",false);
                if(cutting)commands=ReturnOnFoot(commands);
                opening=SessionState.GetBool("CloudTrial",false);
                if(opening)commands=new[]{"15","2 I","70","36 LeftShift","225","470 !R","12","52 W","90"};
                File.WriteAllText(Trace,"");
                lab=UnityEngine.Object.FindFirstObjectByType<GlueLab>();
                Time.captureFramerate=observing?20:30;
                Application.targetFrameRate=-1;
                keys=InputSystem.AddDevice<Keyboard>();
                mouse=InputSystem.AddDevice<Mouse>();
                InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            }

            // Batch mode has no foreground window. Pair the simulated keyboard
            // with the focus message an interactive window gets at startup.
            if(opening && n==5 && Application.isBatchMode)
            {
                lab.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);
                Log("Simulating window focus for the batch keyboard");
            }
            var view=Field<Camera>("view");
            if(garden || sampling)view.enabled=false; // Full simulation. Render on the requested frames only.

            if(opening && n==16 && Environment.GetCommandLineArgs().Contains("-recordClouds"))
                movie=new TerminusReel(Path.GetFullPath("Logs/Clouds.mp4"));
            movie?.Take(view);
            if(n>0)
            {
                Vector3 p=Field<Vector3>("position")/LabHabitat.Units;
                float travel=Vector3.Distance(last,p);
                var b=Field<StationBay>("bay");
                if(sampling){CheckSampling(b,p);return;}
                var rot=Field<Quaternion>("surfaceFrame");
                var normal=rot*Vector3.up;
                if(n%60==0 || remaining==0 || travel>.15f || Field<int>("carrier")>=0 || Field<float>("protection")>0)
                    Log($"{n} t={Field<float>("elapsed"):0.0} {action} {p.ToString("F3")} up={normal.ToString("F1")} cold={Field<float>("cold"):0.0} gear={Field<bool>("gas")}/{Field<bool>("clip")}/{Field<int>("answers")} fwd={(rot*Vector3.forward).ToString("F2")} draw={Field<float>("tension"):0.0} tray={Field<float>("tray"):0.0} bots={b.cleaners[0].localPosition.ToString("F1")}{b.cleaners[1].localPosition.ToString("F1")} Soo={b.crew[2].localPosition.ToString("F1")}");
                if(opening){WatchClouds(p);if(!enabled)return;}
                else if((n==1 && Vector3.Distance(p,b.launch.localPosition)>.01f) || n>1 && !(garden && action=="Enter") && (travel>.15f || Field<int>("carrier")>=0 || Field<float>("protection")>0))
                {
                    Shot();End(false,"Discontinuity or recovery, carrier="+Field<int>("carrier")+" "+Field<string>("notice"));return;
                }
                if(garden && (n%100==0 || remaining==0))
                    Log($"QUEST {n} ({p.x:F2} {p.y:F2} {p.z:F2}) film {Field<float>("charge"):F1} Brine={Field<bool>("haveBrine")} Aster={Field<bool>("haveAster")} door={Field<bool>("opened")} colony={Field<bool>("brood")} drone={Field<Transform>("scarab").localPosition} {Field<string>("notice")}");
                last=p;
                if(observing && !checking && ObserveFrame(p,normal,b))return;
                if(reunion)WatchCard(view);
                if(cutting){WatchCutting(view);if(!enabled)return;}
                if(departure && n>=540){Shot();End(!Field<bool>("arriving") && p.z>16,"Departure camera study only");return;}
                if(Field<bool>("witnessed") && (!garden || Field<bool>("saved") && Field<int>("verdict")==5)
                    && (!reunion || Field<bool>("littleJoins")))
                {
                    Shot();
                    bool card=!reunion || Field<TerminusWitness>("souvenir").Phase==TerminusWitness.Part.Left
                        && (witnessedStages&256)!=0;
                    End((!garden || Field<bool>("brood")) && card,
                        (reunion?"witnessed and answered, card="+card+" ":"witnessed ")+n+" at "+Field<float>("elapsed").ToString("F2")+" s");
                    return;
                }
            }
            while(remaining<=0)
            {
                if(line>=commands.Length) {Shot();End(false,"end of inputs");return;}
                var tokens=commands[line++].Split('#')[0].Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
                if(tokens.Length==0)continue;
                if(tokens[0]=="verify" && checking)
                {
                    CheckLookout();
                    int follow=int.Parse(tokens[1]);
                    if(Field<int>("portrait")!=follow || Field<bool>("muteFeed")!=(follow==1) ||
                        Field<bool>("showWords")== (follow==1))throw new Exception("Bad lookout controls");
                    Shot();
                    continue;
                }
                if(tokens[0]=="done" && checking)
                {
                    End(!Field<bool>("listening") && Field<float>("elapsed")>1440,"Lookout controls, later days and exit");
                    return;
                }
                if(tokens[0]=="home" && garden)
                {
                    bool ok=Field<bool>("haveBrine") && Field<bool>("haveAster") && Field<bool>("opened") &&
                        Field<bool>("brood") && !Field<bool>("shuttle") && last.z<12;
                    if(!ok){End(false,"Missing family on return");return;}
                    Log("CHECK Nursery to Halden   "+n+" frames");
                    continue;
                }
                if(tokens[0]=="gallery" && garden){End(true,"Camera survey");return;}
                if(tokens[0]=="shot") {Shot();continue;}
                if(tokens[0]=="photo")
                {
                    float V(int j)=>float.Parse(tokens[j],System.Globalization.CultureInfo.InvariantCulture);
                    var lens=UnityEngine.Object.Instantiate(view);
                    lens.GetComponent<AudioListener>().enabled=false;
                    lens.transform.position=new Vector3(V(1),V(2),V(3))*LabHabitat.Units;
                    lens.transform.LookAt(new Vector3(V(4),V(5),V(6))*LabHabitat.Units);
                    lens.fieldOfView=65;
                    Shot(lens);Destroy(lens.gameObject);continue;
                }
                action=string.Join("+",tokens.Skip(1));
                remaining=int.Parse(tokens[0]);
                var input=tokens.Skip(1).Where(a=>!a.StartsWith("@")&&!a.StartsWith("!")&&!a.StartsWith("~")).Select(a=>Enum.Parse<Key>(a)).ToArray();
                if(input.Any(k=>k==Key.R||k==Key.G||k==Key.Enter && !garden))throw new Exception("Reset forbidden");
                keyState=new KeyboardState(input);
                pointer=new MouseState{position=new Vector2(view.pixelWidth,view.pixelHeight)*.5f};
                foreach(var token in tokens.Skip(1))
                {
                    if(token.StartsWith("@"))
                    {
                        var xyz=token.Substring(1).Split(',').Select(v=>float.Parse(v,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                        var screen=view.WorldToScreenPoint(new Vector3(xyz[0],xyz[1],xyz[2])*LabHabitat.Units);
                        if(!view.pixelRect.Contains(screen) || screen.z<0)throw new Exception("Out of view "+screen);
                        pointer.position=screen;
                    }
                    if(token.StartsWith("~")) pointer.delta=new Vector2(0,int.Parse(token.Substring(1)));
                    if(token=="!L") pointer=pointer.WithButton(MouseButton.Left);
                    if(token=="!R") pointer=pointer.WithButton(MouseButton.Right);
                }
            }
            InputSystem.QueueStateEvent(keys,keyState);
            InputSystem.QueueStateEvent(mouse,pointer);
            InputSystem.Update();
            n++;
            remaining--;
        }catch(Exception ex){Debug.LogException(ex);End(false,ex.ToString());}
    }
}
#endif

#if UNITY_EDITOR_WIN
using UnityEditor;
using StationInvaders.BioRefuge;
using StationInvaders.Crew;
using UnityEngine;
using StationInvaders.Lab;

public static class TerminusBayBuilder
{
    const string Folder = "Assets/Art/LevelDesign/TerminusBay";
    const string Path = Folder + "/TerminusBay.prefab";

    static Material Finish(string name, string hex, bool light = false)
    {
        string path = Folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        mat.SetFloat("_Smoothness",.31f);
        if (light)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",color*1.6f);
        }
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }

    public static StationBay GetOrCreate()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        if(existing) return existing.GetComponent<StationBay>();
        return Generate();
    }

    [MenuItem("Station Invaders/Terminus/Rebuild generated station")]
    public static void Rebuild() => Generate();

    static void Culture(Transform sample)
    {
        // Geometry comes from the GLB fitting at runtime. Keep only the optical
        // registration points for the actual slide and the magnified image.
        for(int i=0;i<2;i++)
        {
            var anchor=new GameObject(i==0?"Slide":"Projection").transform;
            anchor.SetParent(sample,false);
            anchor.localPosition=i==0?new Vector3(0,-.187f,-.19f):new Vector3(0,-.139f,.25f);
        }
    }

    static StationBay Generate()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Art/LevelDesign","TerminusBay");
        var root = new GameObject("Terminus Bay");
        var bay = root.AddComponent<StationBay>();
        var enamel = Finish("Porcelain","C7D2CF");
        var deck = Finish("Deck","45596A");
        var frame = Finish("Frame","172839");
        var orange = Finish("Rescue","EB772E");
        var amber = Finish("Amber","FFA64C",true);
        var ice = Finish("Frost","4DD9FF",true);
        var white = Finish("Strip","E0FFF9",true);
        var green = Finish("Hydroponics","368D78");
        bay.sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VenusSkybox/M_Venus_Clouds.mat");

        Transform Marker(string title, Vector3 point)
        {
            var obj = new GameObject(title).transform;
            obj.SetParent(root.transform,false);
            obj.localPosition = point;
            return obj;
        }

        GameObject Panel(string title, Vector3 at, Vector3 size, Material mat, bool solid = false)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = title;
            obj.transform.SetParent(root.transform,false);
            obj.transform.localPosition = at;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }

        void Kit(int sector, string part, Vector3 at, float yaw, Material mat)
        {
            string asset = $"Assets/Art/LevelDesign/Tableau0{sector}/Prefabs/SM_SI_{part}_01.prefab";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
            if (!source) throw new System.Exception(asset);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);
            obj.transform.localPosition = at;
            obj.transform.localRotation = Quaternion.Euler(0,yaw,0);
            foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = mat;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
        }

        var plum = Finish("Habitat","8B5579");
        var gold = Finish("Brass","F4BC59");
        var mint = Finish("Signal","4BFFB2",true);
        var red = Finish("Sterile","FF5367",true);
        bay.dayStrip = white;
        Transform Post(string name,float x,float y,float z) => Marker(name,new Vector3(x,y,z));
        GameObject Block(string id,float x,float y,float z,float w,float h,float d,Material m,bool solid=false)
            => Panel(id,new Vector3(x,y,z),new Vector3(w,h,d),m,solid);
        void Sign(string word,float x,float y,float z,float yaw,float size)
        {
            var t=Post("Legend "+word,x,y,z);
            t.localRotation=Quaternion.Euler(0,yaw,0);
            var label=t.gameObject.AddComponent<TextMesh>();
            label.text=word;
            label.fontSize=80;
            label.characterSize=size/8;
            label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center;
            label.color=new Color(.86f,1,.96f);
        }
        void Refuge(Transform point,BioRefugeKind kind)
        {
            point.gameObject.AddComponent<BioRefugeSource>().Configure(kind);
        }
        void Plant(float x,float y,float z,bool large=false)
        {
            Kit(large?2:1,large?"Archi_MiniGreenhouse":"Dress_BioPlant_Jar",new Vector3(x,y,z),90,green);
            Refuge(Post("Oxygen",x,y+(large?.7f:.15f),z),large?BioRefugeKind.Greenhouse:BioRefugeKind.BioPlant);
            for(int i=-2;i<=2;i++)
            {
                float k=large?3:1;
                var leaf=Block("Sprout",x+i*k*.032f,y+k*(.2f+.03f*(2-Mathf.Abs(i))),z,.036f*k,.21f*k,.055f*k,i%2==0?mint:green);
                leaf.transform.localRotation=Quaternion.Euler(i*12,20,-16*i);
            }
        }
        bay.launch=Post("Collection",0,0,-10.85f);
        bay.gateStart=Post("Shutter approach",-1.8f,0,-10.85f);
        bay.coolingVent=Post("Cold vent",-1.8f,.03f,-9.6f);
        Block("Underfloor",0,-.075f,0,14,.14f,24,frame);
        string[] names={"01   INTAKE","02   HABITAT","03   COMMONS","04   POWER","05   CULTURE","06   EVA"};
        for(int i=0;i<6;i++)
        {
            float z=-10+4*i;
            Material accent=new[]{orange,plum,gold,green,deck,orange}[i];
            for(int j=-3;j<=3;j++)
                for(int k=-1;k<=1;k+=2)
                    Block("Composite deck",j*2,-.02f,z+k,1.994f,.04f,1.994f,deck);
            Block("Spine",-7.08f,6,z,.16f,12,4,enamel);
            Block("Thermal liner",-7.0f,1.9f,z,.01f,3.76f,3.94f,accent);
            Block("Identification",-6.94f,3.24f,z,.08f,.68f,3.88f,frame);
            Sign(names[i],-6.88f,3.24f,z,-90,.32f);
            Block("Upper shell",7.08f,10,z,.16f,4,4,deck);
            Block("Sill",7.08f,.5f,z,.16f,1,4,deck);
            Block("Truss",6.96f,4.5f,z-2,.08f,7,.105f,frame);
            Block("Crown",0,12.08f,z,14,.16f,3.98f,enamel);
            Block("Arch",0,11.83f,z-1.9f,14,.34f,.2f,deck,true);
            for(int side=-1;side<=1;side+=2)
            {
                Block("Service gallery",side*5.9f,3.93f,z,2.2f,.14f,4,deck,true);
                Block("Gallery rim",side*4.77f,3.94f,z,.065f,.125f,3.98f,accent);
                Block("Luminaire",side*3.5f,11.97f,z,.38f,.06f,3.58f,white);
                Block("Return duct",side*2.7f,10.72f,z,.28f,.34f,4,orange,true);
                Block("Duct hanger",side*2.7f,11.35f,z,.07f,1.28f,.12f,frame,true);
                Block("Line",side*.72f,.0004f,z,.024f,.0008f,3.99f,orange);
                for(int m=0;m<4;m++)
                    Block("Range",side*.61f,.0005f,z-1.8f+m,.17f,.001f,.035f,m==0?amber:white);
                Block("Bay code",side*1.72f,.0003f,z-1.85f,1.26f,.0006f,.08f,accent);
                Block("Guide",side*4.85f,3.844f,z,.085f,.025f,3.6f,white);
                Block("Grab post",side*4.86f,4.49f,z,.05f,.98f,.05f,orange,true);
                Block("Safety rail",side*4.86f,5,z,.055f,.055f,4,gold,true);
            }
        }
        foreach(int s in new[]{-1,1})
        {
            Block("Shuttered glass",7.08f,4.5f,s*10.5f,.16f,7,3,enamel);
            Block("Pressure cap",0,6,s*12.09f,14,12,.18f,deck);
            for(int i=-3;i<=3;i++)
            {
                Block("Seal",i*2,6,s*11.985f,1.96f,11.96f,.028f,enamel);
                Block("Cap stripe",i*2,3.1f,s*11.96f,1.96f,1,.03f,frame);
            }
            Sign(s>0?"06    /    TERMINUS    +    EVA":"01    /    COLLECTION",0,3.1f,s*11.91f,s>0?0:180,.52f);
            Block("Hatch",0,1.265f,s*11.91f,2.55f,2.53f,.18f,frame,true);
            for(int j=-1;j<=1;j+=2)
            {
                Block("Lock",j*.578f,1.18f,s*11.81f,1.13f,2.36f,.04f,deck);
                Block("Grip",j*1.14f,1.23f,s*11.75f,.08f,2.18f,.1f,orange,true);
                Block("Catch",j*1.14f,.45f,s*11.69f,.09f,.16f,.02f,amber);
            }
        }
        Block("Pressure rim",6.98f,1,0,.04f,.08f,18,amber);
        // Intake. A closed collection unit with one low pressure lip.
        float gap=StationBay.Gap;
        bay.shutter=Block("Purge",-1.8f,.6f+gap/2,-10.1f,1.2f,1.2f-gap,.12f,deck,true).GetComponent<BoxCollider>();
        foreach(float x in new[]{-2.46f,-1.14f})
            Block("Insulation",x,.6f,-9.5f,.12f,1.2f,1.32f,enamel,true);
        Block("Lid",-1.8f,1.24f,-9.5f,1.44f,.08f,1.32f,orange,true);
        Block("Back",-1.8f,.6f,-8.9f,1.2f,1.2f,.12f,frame,true);
        Block("Cold seal",-1.8f,gap+.012f,-10.17f,1.2f,.024f,.02f,ice);
        Sign("SHIFT    /    GAS",-1.8f,.25f,-10.17f,0,.115f);
        for(int i=0;i<6;i++) Block("Diffuser",-1.8f,.001f,-9.92f+i*.12f,.85f,.002f,.023f,ice);
        bay.gas=Block("Gas capsule",-1.8f,.045f,-9.62f,.12f,.086f,.12f,mint).transform;
        Plant(.99f,0,-10.6f,true);
        Kit(1,"Archi_Cradle_Sample",new Vector3(2.7f,0,-10),0,enamel);
        // Halden observation and the upper sample bank
        Kit(1,"Dress_LabConsole_Halden",new Vector3(-4.9f,0,-7),90,deck);
        bay.reader=Block("Comparator",-3.55f,.012f,-7,1.1f,.024f,1.2f,frame,true).transform;
        bay.signal=Block("Status",-3.55f,.032f,-7,.58f,.016f,.58f,red).transform;
        Sign("HALDEN   /   LIVE ASSAY",-3.54f,.32f,-6.4f,0,.136f);
        Plant(-3.66f,0,-7.98f);
        Block("Lift spine",-5.5f,4.25f,-8.9f,.55f,8.5f,.28f,orange,true);
        Block("Upper bank",-5.25f,8.4f,-6.5425f,3.5f,.2f,3.085f,enamel,true);
        Block("R12 header",-5.6f,9.38f,-7,.1f,1.8f,3.86f,frame,true);
        Sign("R-12   /   HALDEN",-5.53f,9.76f,-7,-90,.14f);
        for(int i=-1;i<=1;i++)
            Block("Cryostat",-5.42f,8.93f,-7+i,.22f,.77f,.7f,i==0?ice:deck,true);
        Plant(-5.9f,4,-8,true);
        Plant(-6,8.5f,-7.62f,true);
        // Living side
        for(int i=0;i<3;i++)
        {
            float z=-5.4f+i*1.1f;
            Block("Sleep cabin",-5.76f,1.08f,z,2.4f,2.16f,1.04f,plum,true);
            Block("Shade",-4.55f,1,z,.03f,1.95f,.94f,frame);
            Block("Call light",-4.53f,1.83f,z,.03f,.035f,.46f,amber);
        }
        Kit(2,"Archi_Galley_Counter",new Vector3(-6.32f,0,-.7f),90,deck);
        Kit(2,"Dress_Coffee_Dispenser",new Vector3(-6.32f,.9f,-.7f),90,orange);
        Kit(2,"Archi_Crew_Table",new Vector3(-4,0,-.7f),0,enamel);
        Kit(2,"Dress_Crew_Bench",new Vector3(-4,0,.2f),0,orange);
        Kit(2,"Dress_Coffee_Cup_RF2",new Vector3(-3.6f,.75f,-.7f),0,orange);
        bay.coffee=Block("Spill",-3,.001f,-1.54f,.58f,.002f,.43f,orange).transform;
        Plant(-4.6f,0,-1.96f,true);
        bay.recycle=Post("Sorting",5.14f,0,2);
        Block("Recycler",5.85f,.51f,2,.68f,1.02f,1,green,true);
        Sign("RETURN",5.5f,.74f,2,90,.14f);
        Plant(5.85f,0,3.08f,true);
        // Exercise + sensor drawer
        // Face the panorama. The observer's blind side leaves a climb from the aft jar
        // to the instrument tray, without taking the approach out of reach of a sweeper.
        Plant(3.98f,0,-7.54f);
        bay.belt=Block("Belt",4.95f,.23f,-6,2.2f,.12f,1.3f,frame,true).transform;
        for(int i=0;i<8;i++) Block("Tread",3.95f+i*.27f,.292f,-6,.036f,.004f,1.18f,gold);
        foreach(float z in new[]{-6.66f,-5.34f})
        {
            Block("Leg",5.83f,.76f,z,.08f,1.52f,.08f,enamel,true);
            Block("Rail",5.21f,1.3f,z,1.35f,.075f,.075f,orange,true);
        }
        Block("Vitals",5.81f,1.43f,-6,.11f,.44f,1,deck,true);
        Sign("PULSE   /   03",5.74f,1.46f,-6,90,.12f);
        Block("Sensors",5.33f,.61f,-4,1.07f,1.22f,1.2f,enamel,true);
        bay.drawer=Block("Instrument tray",5.22f,.89f,-4,1.10f,.085f,1,orange,true).GetComponent<BoxCollider>();
        bay.tool=Block("Induction clip",5,.968f,-4,.16f,.07f,.09f,mint).transform;
        bay.tool.SetParent(bay.drawer.transform,true);
        Plant(5.95f,0,-4,true);
        // Workstations, racks and the long overhead return
        for(int i=0;i<3;i++)
        {
            Kit(1,"Dress_LabConsole_Halden",new Vector3(-5.92f,0,1.75f+i*1.55f),90,i==1?orange:deck);
            Kit(1,"Archi_Rack_Bromo",new Vector3(-6.3f,0,6.35f+i*1.64f),90,frame);
            Plant(-4.68f,0,6.1f+i*1.64f,true);
            Block("Conduit",-5.94f,2.52f,6.35f+i*1.64f,.14f,.095f,1.64f,amber,true);
        }
        Plant(-5.85f,4,0,true);
        Plant(-5.85f,4,7,true);
        Block("Crosswalk",0,3.93f,1.2f,9.6f,.14f,1.35f,enamel,true);
        Block("Bridge beacon",0,3.85f,1.2f,9.6f,.024f,.055f,amber);
        Block("Observation cable",-2.9f,2.94f,-3,.08f,.1f,11,orange,true);
        for(int i=0;i<4;i++) Block("Clip",-3.89f,2.94f,-8+3*i,2,.09f,.08f,deck,true);
        // Containment room on the opposite shore
        Block("Isolation wall",3,1.6f,8.5f,.16f,3.2f,7,deck,true);
        Block("Cold room roof",5,3.25f,8.5f,4,.1f,7,enamel,true);
        Block("West",3.68f,1.6f,5,1.36f,3.2f,.16f,enamel,true);
        Block("East",6.32f,1.6f,5,1.36f,3.2f,.16f,enamel,true);
        Block("Lintel",5,2.8f,5,1.28f,.8f,.16f,orange,true);
        Sign("B    /    ISOLATION",5,2.77f,4.9f,0,.13f);
        bay.isolation=Block("Sterile shutter",5,1.2f+gap/2,5,1.28f,2.4f-gap,.15f,deck,true).GetComponent<BoxCollider>();
        var strip=Block("Gasket",5,gap+.012f,4.92f,1.28f,.024f,.015f,ice);
        strip.transform.SetParent(bay.isolation.transform,true);
        Block("Sample pad",5,.18f,8,1.16f,.36f,1.2f,frame,true);
        Plant(6.4f,0,8,true);
        bay.samples=new Transform[2];
        for(int i=0;i<2;i++)
        {
            float x=i==0?5:-4.6f, y=i==0?.36f:8.5f, z=i==0?8:-7;
            Kit(1,"Dress_SamplePod",new Vector3(x,y,z),0,orange);
            bay.samples[i]=Block("Culture",x,y+.19f,z-.25f,1,1,1,mint).transform;
            bay.samples[i].GetComponent<Renderer>().enabled=false;
            Culture(bay.samples[i]);
        }
        for(int i=0;i<3;i++)
            Kit(1,"Dress_HaldenCrate",new Vector3(6.14f,0,9.36f+i*.9f),0,gold);
        Kit(1,"Archi_Rack_Bromo",new Vector3(-2.8f,0,11),0,orange);
        // Shared watch data and named positions in the generated scene.
        bay.schedule=AssetDatabase.LoadAssetAtPath<CrewSchedule>("Assets/Scripts/AI/Crew/Data/CrewSchedule_3Quarts.asset");
        bay.ports=new[]{
            Post("POI_Suitports",0,0,10.9f),Post("POI_SasCollecte",0,0,-10),
            Post("POI_Cafe_Mara",-3,0,-1.45f),Post("POI_Cafe_SooJin",-3,0,-.48f),
            Post("POI_Cartes_Mara",-3,0,-1.35f),Post("POI_Cartes_Idris",-3,0,.14f),Post("POI_Cartes_SooJin",-2.8f,0,-.6f),
            Post("POI_Couchette_Mara",-4.12f,0,-5.4f),Post("POI_Couchette_SooJin",-4.12f,0,-3.2f),
            Post("POI_RacksBromo",-3.5f,0,7),Post("POI_PostePerso",-4.8f,0,2.8f),
            Post("POI_Sport_Tapis",bay.belt.localPosition.x,.3f,bay.belt.localPosition.z),Post("POI_Ronde_Labo",-2.5f,0,-6.6f),
            Post("POI_Ronde_Postes",-4,0,2),Post("POI_Ronde_Serre",-3.5f,0,6.3f),Post("POI_Ronde_Suitports",0,0,10.3f),
            Post("POI_LaboHalden",-2.57f,0,-7),Post("POI_LaboHalden_R12",-4.27f,8.5f,-6.22f)
        };
        bay.crew=new Transform[3];
        bay.voices=new AudioClip[10];
        for(int i=0;i<3;i++)
        {
            string id=new[]{"Mara","Idris","Soojin"}[i];
            bay.crew[i]=Post(id,0,0,0);
            var chest=Post(id+" warmth",0,.97f,0);
            chest.SetParent(bay.crew[i],false);
            Refuge(chest,BioRefugeKind.Human);
            for(int j=0;j<3;j++)
                bay.voices[3*j+i]=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Voices/VO_"+new[]{"WorkConversation","Surprise","GreetingGlue"}[j]+"_"+id+".wav");
        }
        bay.voices[9]=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_RobotNettoyeur_Bourdonnement_Loop.wav");
        bay.cleaners=new[]{Post("Intake sweep",0,0,0),Post("Bay sweep",0,0,0)};
        var mug=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Art/LevelDesign/Tableau02/Prefabs/SM_SI_Dress_Coffee_Cup_RF2_01.prefab"),root.transform);
        foreach(var c in mug.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        bay.mimic=mug.transform;
        bay.mimic.name="Camouflage";
        bay.mimic.localScale=Vector3.one*.72f;
        mug.GetComponent<Renderer>().sharedMaterial=orange;
        bay.mimic.gameObject.SetActive(false);
        // Recessed frames, maintenance routes and paired range grips.
        for(int i=0;i<6;i++)
        {
            float z=-10+4*i;
            foreach(int sign in new[]{-1,1})
            {
                for(int step=0;step<3;step++)
                    Block("Crown chamfer",sign*(6.7f-.6f*step),11.1f+.3f*step,z,.6f,1.8f-.6f*step,4,step==1?frame:deck,true);
                Block("Fluorescent",sign*5.49f,10.75f,z,.12f,.08f,3.55f,white);
                Block("Splice",sign*2.7f,10.71f,z+1.82f,.36f,.4f,.21f,frame,true);
                for(int j=0;j<3;j++)
                {
                    Block("Pipe rack",sign*(6.78f-.23f*j),3.55f,z,.17f,.17f,4,j==1?orange:frame,true);
                    Block("Bus",sign*(.93f+j*.31f),11.71f,z,.19f,.2f,4,j==1?deck:frame,true);
                }
                Block("Bridge wing",sign*3.72f,3.21f,z-1.52f,2.16f,.18f,.22f,frame,true);
                Block("Drop",sign*2.69f,2.7f,z-1.52f,.11f,1,.12f,orange,true);
                Block("Grip light",sign*2.69f,2.18f,z-1.52f,.13f,.11f,.16f,amber);
                Block("Edge",sign*2.28f,.001f,z,.045f,.002f,3.94f,frame);
                for(int p=0;p<4;p++)
                {
                    Block("Deck fastener",sign*2.18f,.001f,z+p-1.58f,.065f,.002f,.065f,enamel);
                    Block("Inlay",sign*1.91f,.001f,z+p-1.58f,.26f,.002f,.025f,deck);
                }
            }
            Block("Liner",-6.93f,7.26f,z,.14f,6.26f,3.92f,deck,true);
            for(int j=0;j<3;j++)
            {
                Block("Access panel",-6.82f,5.02f+2*j,z,.1f,1.87f,3.72f,enamel,true);
                Block("Vent",-6.75f,5.52f+2*j,z,.04f,.37f,2.98f,frame);
                for(int k=0;k<4;k++) Block("Fin",-6.72f,5.38f+2*j+.095f*k,z,.02f,.028f,2.94f,deck);
            }
        }
        // Closed-loop assay. The sample lights repeat on the comparator.
        bay.indicators=new Transform[3];
        for(int i=0;i<3;i++)
            bay.indicators[i]=Block("Pulse "+i,-3.76f+i*.21f,.073f,-6.56f,.17f,.104f,.1f,frame).transform;
        bay.lift=Block("Transport platform",-4.23f,.045f,-8.52f,1.18f,.09f,.87f,gold,true).transform;
        Block("Lift guide",-4.8f,4.25f,-9.03f,.16f,8.5f,.13f,amber,true);
        bay.lure=Block("Call pad",-3.93f,.014f,5.15f,.62f,.028f,.48f,amber,true).transform;
        Sign("CALL   /   BROMO",-3.93f,.31f,5.26f,0,.125f);
        bay.hatch=Block("Decon status",5,2.46f,4.89f,1.12f,.056f,.03f,ice).transform;
        for(int i=0;i<4;i++)
        {
            float x=-3.9f+i*.26f;
            Block("Signal led",x,.012f,-6.2f,.16f,.024f,.045f,ice);
        }
        for(int i=0;i<3;i++)
        {
            float z=-5.4f+i*1.1f;
            Block("Pod porthole",-4.52f,1.28f,z,.035f,.6f,.71f,deck);
            Block("Latch",-4.48f,.77f,z-.28f,.05f,.18f,.056f,gold,true);
            Block("Foot vent",-4.51f,.16f,z,.04f,.12f,.69f,plum);
        }
        for(int i=0;i<2;i++)
        {
            float x=i==0?1.8f:-1.8f;
            float z=i==0?-9:9;
            Block("Charge station",x,.002f,z,.72f,.004f,.72f,frame);
            foreach(int sign in new[]{-1,1})
                Block("Charge rail",x+sign*.3f,.005f,z,.06f,.008f,.68f,amber);
        }
        bay.flights=new TextAsset[2];
        bay.suitMaps=new Texture2D[6];
        for(int i=0;i<2;i++)
        {
            var prefix="Assets/Art/TerminusCrew/"+(i==0?"F":"M");
            bay.flights[i]=AssetDatabase.LoadAssetAtPath<TextAsset>(prefix+".bytes");
            for(int j=0;j<3;j++)bay.suitMaps[3*i+j]=AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+new[]{"Body","Jersey","Cargo"}[j]+".png");
        }
        TerminusInterior.Fit(root.transform);
        // Pip carries an algae filter to its oxygen return, above the central aisle.
        bay.canopy=Post("Algae return",0,12,-2.74f);
        Refuge(bay.canopy,BioRefugeKind.Greenhouse);
        bay.pip=Post("Pip",0,.56f,-9.5f);
        bay.moments=System.Array.ConvertAll(new[]{
            "Voices/VO_CardsLaugh_Mara","Voices/VO_CardsLaugh_Idris","Voices/VO_CardsLaugh_Soojin",
            "Voices/VO_EndShiftFatigue_Mara","Voices/VO_EndShiftFatigue_Idris","Voices/VO_EndShiftFatigue_Soojin",
            "Voices/PIP_Friendly_01","Voices/PIP_Friendly_02","Voices/PIP_Alert_01","Voices/PIP_Alert_02",
            "SFX/SFX_Glue_Cafe_Splash","SFX/SFX_R12_Resonance_Douce"
        },name=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+name+".wav"));
        foreach(var clip in bay.moments) if(!clip) throw new System.Exception("Missing crew audio");
        var prefab = PrefabUtility.SaveAsPrefabAsset(root,Path);
        Object.DestroyImmediate(root);
        return prefab.GetComponent<StationBay>();
    }
}
#endif

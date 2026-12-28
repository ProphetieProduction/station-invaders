using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StationInvaders.Lab
{
    // Sibling transforms carry the absolute poses baked in Blender. Skin weights
    // and bind points use the same 80 joint indices for body and both garments.
    internal sealed partial class DeckCrew
    {
        sealed class Take
        {
            public float fps, travel;
            public int count;
            public Pose[] frames;
        }
        // Only the frozen mesh data and sampled poses are shared. Each person still
        // owns a skeleton, current action, transition, clothing colours and gestures.
        sealed class Flight
        {
            public readonly Dictionary<string,int> ids=new Dictionary<string,int>();
            public readonly Dictionary<string,Take> takes=new Dictionary<string,Take>();
            public readonly Vector3[] rest;
            public readonly Mesh[] meshes=new Mesh[3];
            public readonly TextAsset source;
            public int users;
            public Flight(TextAsset source)
            {
                this.source=source;
                using var r=new BinaryReader(new MemoryStream(source.bytes));
                rest=new Vector3[r.ReadInt32()];
                var binding=new Matrix4x4[rest.Length];
                for(int j=0;j<rest.Length;j++)
                {
                    string key=Word(r);
                    ids.Add(key,j);
                    rest[j]=Vec(r);
                    binding[j]=Matrix4x4.Translate(-rest[j]);
                }
                // Level generation and runtime use exactly the same wardrobe and bind indices.
                var outfit=Resources.Load<TextAsset>("StationWear/"+source.name+"Outfit");
                using var cloth=new BinaryReader(new MemoryStream(outfit.bytes));
                for(int j=0;j<3;j++)
                {
                    var mesh=meshes[j]=new Mesh{name="Suit "+j};
                    int count=r.ReadInt32(),triangles=r.ReadInt32();
                    var stream=j==0?r:cloth;
                    if(j!=0)
                    {
                        // Original flights include legacy cloth between face and motion.
                        r.BaseStream.Seek(count*52L+triangles*4L,SeekOrigin.Current);
                        count=cloth.ReadInt32();
                        triangles=cloth.ReadInt32();
                    }
                    var v=new Vector3[count];var uv=new Vector2[count];var normals=new Vector3[count];var weights=new BoneWeight[count];
                    for(int k=0;k<count;k++)
                    {
                        v[k]=Vec(stream);normals[k]=Vec(stream);
                        uv[k]=new Vector2(stream.ReadSingle(),stream.ReadSingle());
                        weights[k]=new BoneWeight{boneIndex0=stream.ReadByte(),boneIndex1=stream.ReadByte(),boneIndex2=stream.ReadByte(),boneIndex3=stream.ReadByte(),
                            weight0=stream.ReadSingle(),weight1=stream.ReadSingle(),weight2=stream.ReadSingle(),weight3=stream.ReadSingle()};
                    }
                    int[] faces=new int[triangles];
                    for(int k=0;k<triangles;k++)faces[k]=stream.ReadInt32();
                    mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.triangles=faces;mesh.bindposes=binding;mesh.boneWeights=weights;
                }
                int pelvis=ids["pelvis"];
                int total=r.ReadInt32();
                for(int k=0;k<total;k++)
                {
                    string label=Word(r);
                    var take=new Take{count=r.ReadInt32(),fps=r.ReadSingle()};
                    int size=rest.Length;
                    take.frames=new Pose[take.count*size];
                    for(int i=0;i<take.frames.Length;i++)
                        take.frames[i]=new Pose(Vec(r),new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                    // Route traversal supplies world travel. Remove only the clip's linear displacement.
                    var start=take.frames[pelvis].position;
                    var finish=take.frames[(take.count-1)*size+pelvis].position;
                    take.travel=Vector3.Distance(start,finish);
                    for(int i=0;i<take.count;i++)
                    {
                        Vector3 shift=Vector3.Lerp(start,finish,i/(take.count-1f));
                        shift.y=0;
                        for(int j=0;j<size;j++) take.frames[i*size+j].position-=shift;
                    }
                    takes.Add(label,take);
                }
            }
        }
        static readonly Dictionary<TextAsset,Flight> library=new();
        readonly Flight flight;
        readonly Dictionary<string,int> ids;
        readonly Dictionary<string,Take> takes;
        readonly Transform[] bones;
        readonly Transform body;
        float inspection;
        Vector2 eyes;
        readonly Material ink, trim, band;
        readonly Transform slate;
        readonly List<Object> generated=new List<Object>();
        readonly int pelvis, left, right;
        string action;
        float phase, blend;
        Pose[] previous;
        public Transform CompMount => Joint("spine_05");
        public Vector3 Hand => Joint("hand_r").position;
#if UNITY_ANDROID && !UNITY_EDITOR
        public bool OnDeck => body.gameObject.activeInHierarchy;
        public Transform LeftBoot => bones[left];
        public Transform RightBoot => bones[right];
#endif
        Transform Joint(string name)=>bones[ids[name]];
        static Vector3 Vec(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
        static string Word(BinaryReader b)=>new string(b.ReadChars(b.ReadInt32()));
        T Own<T>(T resource) where T:Object { generated.Add(resource);return resource; }
        bool disposed;
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            foreach(var item in generated)Object.Destroy(item);
            if(--flight.users==0)
            {
                library.Remove(flight.source);
                foreach(var mesh in flight.meshes)Object.Destroy(mesh);
            }
        }
        public DeckCrew(StationBay station,int index,Shader lit,Transform alternate=null)
        {
            body=new GameObject("Flight suit").transform;
            body.SetParent(alternate?alternate:station.crew[index],false);
            body.SetAsFirstSibling();
            body.localScale=new Vector3(index==1?.89f:.93f,index==0?.977f:1,index==1?.86f:.88f);
            int type=index==1?1:0;
            Material Dye(string hex,Texture map=null)
            {
                ColorUtility.TryParseHtmlString("#"+hex,out var c);
                var m=Own(new Material(lit));
                m.color=c;
                if(map)m.mainTexture=map;
                m.SetFloat("_Smoothness",.36f);
                m.SetFloat("_Metallic",0);
                m.SetInt("_Cull",0);
                return m;
            }
            ink=Dye("1C2A31"); trim=Dye("CFD2BF");
            band=Dye(new[]{"EA5729","FFB837","25BEA9"}[index]);
            var source=station.flights[type];
            if(!library.TryGetValue(source,out var cached))
                library.Add(source,cached=new Flight(source));
            flight=cached;
            flight.users++;
            ids=flight.ids;takes=flight.takes;
            bones=new Transform[flight.rest.Length];
            previous=new Pose[bones.Length];
            foreach(var entry in ids)
            {
                var joint=bones[entry.Value]=new GameObject(entry.Key).transform;
                joint.SetParent(body,false);
                joint.localPosition=flight.rest[entry.Value];
            }
            pelvis=ids["pelvis"];left=ids["foot_l"];right=ids["foot_r"];
            var dyes=new[]{new[]{"F6EEE9","F0E4D7","F2E8E0"}[index], new[]{"345575","4D6377","3D6976"}[index],new[]{"ACB7C8","BAC5CF","96BDCF"}[index]};
            if(alternate){dyes[0]="A97654";dyes[1]="336480";dyes[2]="3B5263";}
            for(int j=0;j<3;j++)
            {
                var mesh=flight.meshes[j];
                var skin=new GameObject(mesh.name).AddComponent<SkinnedMeshRenderer>();
#if UNITY_ANDROID && !UNITY_EDITOR
                skins[j]=skin;
#endif
                skin.transform.SetParent(body,false);
                if(j==0)portrait=skin;
                skin.sharedMesh=mesh;skin.rootBone=body;skin.bones=bones;
                var texture=j==0?station.suitMaps[type*3]:Resources.Load<Texture2D>(
                    "StationWear/"+source.name+(j==1?"Jersey":"Cargo"));
                skin.sharedMaterial=Dye(dyes[j],texture);
                if(j!=0)skin.sharedMaterial.SetFloat("_Smoothness",.32f);
                skin.localBounds=new Bounds(Vector3.up,Vector3.one*3);
            }
            var hair=Dye(index==0?"522C20":index==1?"281B18":"1B1720");
            var head=Joint("head");
            FitPortrait(index,body.parent.GetComponent<AudioSource>());
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
            Coiffure(alternate?2:index,hair);
#endif
            foreach(int s in new[]{-1,1})
            {
                Sphere(head,new Vector3(.105f*s,.052f,-.01f),new Vector3(.03f,.074f,.062f),ink);
                Sphere(head,new Vector3(.116f*s,.052f,-.01f),new Vector3(.012f,.042f,.042f),band);
                var ankle=bones[s<0?left:right];
                Shell(ankle,ink,(-.1f,.067f,.149f,.062f),(-.077f,.07f,.156f,.062f),(-.032f,.065f,.151f,.064f),(.001f,.062f,.088f,.007f),(.03f,.068f,.073f,0),(.159f,.081f,.09f,0));
                Shell(ankle,trim,(-.09f,.071f,.155f,.062f),(-.074f,.072f,.157f,.062f));
                Shell(ankle,band,(.071f,.081f,.087f,0),(.093f,.081f,.087f,0));
                for(int k=0;k<8;k++) Box(ankle,new Vector3(0,-.103f,-.046f+k*.032f),new Vector3(k==0||k==7?.085f:.124f,.015f,.023f),ink);
                for(int k=0;k<3;k++) Box(ankle,new Vector3(0,.012f+k*.015f,.086f-k*.011f),new Vector3(.096f,.014f,.016f),trim);
            }
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
            SuitHardware(index);
#endif
            var waist=Joint("pelvis");
            Shell(waist,ink,(.067f,.164f,.129f,0),(.098f,.158f,.125f,0));
            Box(waist,new Vector3(0,.083f,.130f),new Vector3(.051f,.032f,.012f),trim);
            slate=Box(Joint("hand_l"),new Vector3(0,-.03f,.045f),new Vector3(.18f,.023f,.245f),ink);
            Box(slate,new Vector3(0,.56f,0),new Vector3(.89f,.17f,.86f),band);
#if UNITY_ANDROID && !UNITY_EDITOR
            // Keep the live tablet independently switchable. Each joint only merges
            // opaque details sharing the same finish and the same rigid transform.
            rigOffset=type*MeshesPerRig;
            SavedParts=MeridianBudget.CombineUniform(bones,slate,generated);
            ReusedBytes=flight.users>1?source.dataSize:0;
#endif
            Play("idle",0,0);
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        public int SavedParts { get; }
        public long ReusedBytes { get; }
#endif
        Transform Box(Transform joint,Vector3 p,Vector3 d,Material m)=>Part(joint,p,d,m,PrimitiveType.Cube);
        void Sphere(Transform joint,Vector3 p,Vector3 d,Material m)=>Part(joint,p,d,m,PrimitiveType.Sphere);
        Transform Part(Transform joint,Vector3 p,Vector3 d,Material mat,PrimitiveType type)
        {
            var go=GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(joint,false);go.transform.localPosition=p;go.transform.localScale=d;
            go.GetComponent<Renderer>().sharedMaterial=mat;
            return go.transform;
        }
        void Shell(Transform joint,Material mat,params (float y,float x,float z,float offset)[] rings)
        {
            var go=new GameObject("Tailoring");
            go.transform.SetParent(joint,false);
            const int N=24;
            var points=new List<Vector3>();
            var faces=new List<int>();
            foreach(var ring in rings)
                for(int i=0;i<N;i++)
                {
                    float a=i*2*Mathf.PI/N;
                    int j=points.Count,k=i==N-1?j+1-N:j+1;
                    points.Add(new Vector3(ring.x*Mathf.Sin(a),ring.y,ring.offset+ring.z*Mathf.Cos(a)));
                    if(j>=N)faces.AddRange(new[]{j-N,k-N,j,k-N,k,j});
                }
            var mesh=Own(new Mesh());
            mesh.SetVertices(points);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        // Borrow the hand pose from the seated tablet take, retaining the standing
        // pelvis, stride and foot plants. Bones here carry absolute model-space samples.
        int[] upper;
        public Vector3 Palm => Joint("hand_l").position;
        public void Attend(Vector3 point,bool reading,float dt)
        {
            inspection=Mathf.MoveTowards(inspection,reading?1:0,dt*3.6f);
            slate.gameObject.SetActive(inspection>.82f);
            var head=Joint("head");
            Vector3 direction=body.InverseTransformDirection(point-head.position);
            float yaw=Mathf.Clamp(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,-43,43);
            float pitch=reading?27:Mathf.Clamp(-Mathf.Atan2(direction.y,new Vector2(direction.x,direction.z).magnitude)*Mathf.Rad2Deg,-26,32);
            eyes=Vector2.Lerp(eyes,new Vector2(pitch,yaw),1-Mathf.Exp(-5*dt));
            head.localRotation=Quaternion.Euler(eyes.x,eyes.y*(1-inspection),0)*head.localRotation;
            if(inspection<=0)return;
            var take=takes["play_mobile_game"];
            int a=Mathf.FloorToInt(Mathf.Repeat(Time.time*take.fps,take.count-1))*bones.Length;
            if(upper==null)
            {
                var group=new List<int>();
                foreach(var kv in ids)
                {
                    var name=kv.Key;
                    if(name.Contains("arm") || name.Contains("hand") || name.StartsWith("thumb") ||
                        name.StartsWith("pinky") || name.StartsWith("index") || name.StartsWith("middle") || name.StartsWith("ring"))
                        group.Add(kv.Value);
                }
                upper=group.ToArray();
            }
            int neck=ids["neck_01"];
            var offset=bones[neck].localPosition-take.frames[a+neck].position;
            foreach(int j in upper)
            {
                var bone=bones[j];var pose=take.frames[a+j];
                bone.SetLocalPositionAndRotation(Vector3.Lerp(bone.localPosition,pose.position+offset,inspection),
                    Quaternion.Slerp(bone.localRotation,pose.rotation,inspection));
            }
        }

        // Work on the sampled pose, not a parent hierarchy. Rotate the twists and
        // fingertips with their segment so a glove can take a cup without stretching.
        int[] shoulderGroup, forearmGroup;
        int[] rightShoulder, rightForearm;
        // The generic Hand and Palm attachment points are wrist joints. Small props
        // need the sampled finger positions after both arm and hand animation.
        public Vector3 PotContact => Vector3.Lerp(Joint("middle_01_r").position,Joint("thumb_03_r").position,.64f);
        public Vector3 CardContact => Vector3.Lerp(Joint("thumb_03_l").position,Joint("index_02_l").position,.5f);
        // Measured against the thumb and index pads of the M rig in bind space.
        // Keep the thin edge in the same pinch as the wrist rolls during a stride.
        static readonly Quaternion cardInHand=Quaternion.LookRotation(
            new Vector3(-.454985f,-.403607f,-.793782f),new Vector3(-.373414f,-.722761f,.581531f));
        public Quaternion CardTurn => Joint("hand_l").localRotation*cardInHand;
        public void Reach(Vector3 world,float amount)
            => ReachArm(world,amount,false,ref shoulderGroup,ref forearmGroup);
        int[] torso;
        public void Sample(Vector3 target,float bend,float reach)
        {
            if(torso==null)
            {
                var group=new List<int>();
                foreach(var pair in ids)
                {
                    var k=pair.Key;
                    if(k=="pelvis" || k.Contains("thigh") || k.Contains("calf") || k.Contains("foot") ||
                       k.Contains("ball") || k.Contains("leg") || k.Contains("toe") || k=="root")continue;
                    group.Add(pair.Value);
                }
                torso=group.ToArray();
            }
            var pivot=bones[pelvis].localPosition;
            var lean=Quaternion.Euler(27*bend,0,0);
            foreach(int j in torso)
            {
                var bone=bones[j];
                bone.SetLocalPositionAndRotation(pivot+lean*(bone.localPosition-pivot),lean*bone.localRotation);
            }
            ReachArm(target,reach,true,ref rightShoulder,ref rightForearm);
        }

        public void SupportPot(Vector3 world)
            => ReachArm(world,1,true,ref rightShoulder,ref rightForearm);

        void ReachArm(Vector3 world,float amount,bool rightArm,ref int[] shoulder,ref int[] lower,Vector3? elbowPole=null)
        {
            if(amount<=0)return;
            if(shoulder==null)
            {
                var upperArm=new List<int>();
                var forearm=new List<int>();
                foreach(var kv in ids)
                {
                    var k=kv.Key;
                    if(!k.EndsWith(rightArm?"_r":"_l"))continue;
                    if(k.StartsWith("upperarm"))upperArm.Add(kv.Value);
                    if(k.StartsWith("lowerarm") || k.StartsWith("hand") || k.StartsWith("thumb") ||
                       k.StartsWith("index") || k.StartsWith("pinky") || k.StartsWith("middle") ||
                       k.StartsWith("ring"))forearm.Add(kv.Value);
                }
                shoulder=upperArm.ToArray();
                lower=forearm.ToArray();
            }
            Vector3 a=Joint(rightArm?"upperarm_r":"upperarm_l").localPosition;
            Vector3 b=Joint(rightArm?"lowerarm_r":"lowerarm_l").localPosition;
            Vector3 c=Joint(rightArm?"hand_r":"hand_l").localPosition;
            float ab=(b-a).magnitude, bc=(c-b).magnitude;
            Vector3 aim=body.InverseTransformPoint(world)-a;
            float d=Mathf.Clamp(aim.magnitude,Mathf.Abs(ab-bc)+.005f,ab+bc-.006f);
            if(aim.sqrMagnitude<.0001f)return;
            Vector3 axis=aim.normalized;
            Vector3 bend=Vector3.ProjectOnPlane(elbowPole ?? new Vector3(rightArm?.53f:-.53f,-1,-.54f),axis).normalized;
            float along=(ab*ab+d*d-bc*bc)/(2*d);
            Vector3 elbow=a+axis*along+bend*Mathf.Sqrt(Mathf.Max(0,ab*ab-along*along));
            var upperTurn=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(b-a,elbow-a),amount);
            var lowerTurn=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(c-b,a+axis*d-elbow),amount);
            void Turn(int[] group,Vector3 pivot,Vector3 place,Quaternion q)
            {
                foreach(int j in group)
                {
                    var t=bones[j];
                    t.SetLocalPositionAndRotation(place+q*(t.localPosition-pivot),q*t.localRotation);
                }
            }
            Turn(shoulder,a,a,upperTurn);
            Turn(lower,b,a+upperTurn*(b-a),lowerTurn);
        }

        public void Play(string label,float dt,float distance)
        {
            Expression(dt);
            var take=takes[label];
            if(label!=action)
            {
                for(int j=0;j<bones.Length;j++)previous[j]=new Pose(bones[j].localPosition,bones[j].localRotation);
                phase=0;blend=action==null?1:0;
                action=label;
                slate.gameObject.SetActive(false);
            }
            float length=take.count-1;
            phase=Mathf.Repeat(phase+(label=="walk"?distance*length/Mathf.Max(.1f,take.travel):dt*take.fps),length);
            int k=Mathf.FloorToInt(phase);
            float frac=phase-k;
            blend=Mathf.MoveTowards(blend,1,dt*4);
            int a=k*bones.Length;
            int b=a+bones.Length;
            Vector3 Point(int j)=>Vector3.Lerp(take.frames[a+j].position,take.frames[b+j].position,frac);
            float height=Mathf.Min(Point(left).y,Point(right).y);
            float lift=.11f-(label=="run"?Mathf.Min(height,.115f):height);
            bool walk=label=="walk";
            float stride=walk?Mathf.Sin(phase/length*2*Mathf.PI):0;
            float floatStep=.037f*stride*stride;
            for(int j=0;j<bones.Length;j++)
            {
                Vector3 p=Point(j)+Vector3.up*lift;
                Quaternion q=Quaternion.Slerp(take.frames[a+j].rotation,take.frames[b+j].rotation,frac);
                // The magnetic sole stays planted. Extend the unloaded boot's
                // swing and let the pelvis rise slightly during weight transfer.
                if(walk)
                {
                    if(j==left || j==right)
                    {
                        float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.11f,.155f,p.y));
                        p.y+=floatStep*release*1.45f;
                    }
                    else p.y+=floatStep*Mathf.InverseLerp(.17f,.83f,p.y);
                }
                if(j==left || j==right)
                {
                    p.y=Mathf.Max(.11f,p.y);
                    q=Quaternion.Slerp(Quaternion.identity,q,Mathf.Clamp01((p.y-.11f)/.12f));
                }
                if(blend>=1)bones[j].SetLocalPositionAndRotation(p,q);
                else bones[j].SetLocalPositionAndRotation(Vector3.Lerp(previous[j].position,p,blend),Quaternion.Slerp(previous[j].rotation,q,blend));
            }
        }
    }
}

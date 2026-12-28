using UnityEngine;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine.InputSystem;
using StationInvaders.Morphing;
#endif

namespace StationInvaders.Lab
{
    public partial class GlueLab : MonoBehaviour
    {
        public Shader surface, gel;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
        readonly LabTracker tracker = new LabTracker();
        readonly GlueViscoelasticParams physics = GlueViscoelasticParams.Default;
        GlueViscoelasticState shape;
        public StationBay station;
        StationBay bay;
        GlueLabAudio sounds;
        Camera view;
        Material skin;
        Mesh mesh;
        GelSurface membrane;
        Transform core, marble, shadow;
        readonly Transform[] drops = new Transform[4];
        Vector3 position, velocity, beadVelocity, headOffset, neutral;
        float tension, dye;
        bool calibrated, spaceHeld, ejectHeld, resetHeld;
        string hint;
        float hintUntil;

        class Arm
        {
            public MeridianTendon strand;
            public Rigidbody load;
            public Vector3 grip,goal;
            public float gripHeight;
            public bool taut;
            public Vector3 tip, anchor, normal = Vector3.up;
            public float reachUntil, spread, strain, restLength;
            public Vector3 drawnFrom;
            public bool tracking;
            public bool held, pinched, mouse, locked;

        }
        readonly Arm left = new Arm(), right = new Arm();

        Material Paint(string hex, bool transparent = false)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            var mat = new Material(transparent ? gel : surface);
            mat.SetColor(transparent ? "_Color" : "_BaseColor", color);
            if (!transparent) mat.SetFloat("_Smoothness", .48f);
            return mat;
        }

        Transform Part(string label, Vector3 at, Vector3 size, Material mat, PrimitiveType type = PrimitiveType.Cube)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = label;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(transform);
            part.transform.position = at;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = mat;
            return part.transform;
        }

        Transform Ball(string label, float size, Material mat)
        {
            return Part(label, Vector3.zero, Vector3.one * size, mat, PrimitiveType.Sphere);
        }

        void Start()
        {
            view = new GameObject("Lab camera").AddComponent<Camera>();
            bay = Instantiate(station);
            bay.transform.localScale = Vector3.one*LabHabitat.Units;
            Meridian();
            LabHabitat.Bind(bay);
            sounds = GetComponent<GlueLabAudio>();
            view.gameObject.AddComponent<AudioListener>();
            RenderSettings.skybox = bay.sky;
            view.clearFlags = CameraClearFlags.Skybox;
            view.backgroundColor = new Color(.035f,.055f,.105f);
            view.nearClipPlane = .05f;
            view.farClipPlane = 325*U;
            var sun = new GameObject("Softbox").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(54, -32, 0);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.5f,.59f,.76f);
            var gold = Paint("FFAA46");
            skin = new Material(speciesSkin);
            BuildBody();
            CreateFilament(left);
            CreateFilament(right);
            core=Nucleus(transform);
            shadow = Ball("Contact",1,Paint("18254454",true));
            marble = Ball("Amber marble", .58f,gold);
            var liquid = Paint("73AEFFC0",true);
            for (int i=0; i<drops.Length; i++) drops[i]=Ball("Droplet",.32f,liquid);
            core.gameObject.layer = shadow.gameObject.layer = InteriorLayer;
            InitWatch(sun);
            InstallXR();
            InitVision();
            ResetLab();
            UpdateView(0);
            OpenMeridian();
        }


        void BuildBody()
        {
            mesh = new Mesh { name = "Living membrane" };
            membrane = new GelSurface(mesh);
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial=skin;
        }

        void ResetLab(bool atGate = false)
        {
            jetAt=-100;
            ReleaseProps();
            ClearInspection();
            SilenceReunion();
            walkingShelter=false;
            warmthBloom=fieldStrength=0;
            fieldDirection=Vector3.zero;
            EndPerch();
            shuttle=updraft=plumeFlight=ballisticRelease=false;
            if(skiff)skiff.gameObject.SetActive(false);
            position = atGate ? bay.gateStart.position : bay.launch.position;
            turnPending = arrowSpeed = 0;
            LabHabitat.SetPassage(position,0);
            velocity = beadVelocity = Vector3.zero;
            left.tip = right.tip = position;
            left.held = right.held = false;
            left.reachUntil = right.reachUntil = 0;
            tension = dye = 0;
            left.locked = right.locked = false;
            left.strain = right.strain = 0;
            CancelDraw();
            bodyLag=Vector3.zero;
            cushion = 0;
            calibrated = false;
            ballisticRelease=false;
            flying = carrying = false;
            approach = Vector3.zero;
            heading = Vector3.forward;
            surfaceFrame = Quaternion.identity;
            ResetEye();
            wave = motion = stickTime = wrap = left.spread = right.spread = 0;
            releaseTime = -1;
            hintUntil = 0;
            shape = GlueViscoelasticState.CreateAtRest();
            marble.position = bay.launch.position + new Vector3(3,.29f,4);
            for(int i=0;i<drops.Length;i++)
            {
                drops[i].gameObject.SetActive(true);
                drops[i].position=bay.launch.position+new Vector3(-3.9f+.36f*i,.19f,4.2f-.5f*i);
            }
        }



        const int InteriorLayer = 1;
        bool firstPerson = true, viewHeld;
        float follow, followSpeed;
        Vector2 look, smoothLook;
        Quaternion eyeFrame, leadFrame;
        Vector3 eyePosition;

        void ResetEye()
        {
            eyeFrame = leadFrame = surfaceFrame;
            eyePosition = position + Normal*.58f;
            eyeSpeed = Vector3.zero;
            if(!Headset)view.transform.rotation = eyeFrame*Quaternion.Euler(24*follow,0,0);
            eyePosition += follow*(Normal*1.4f-surfaceFrame*Vector3.forward*3.33f);
            aimYaw = inspect = 0;
            look = smoothLook = Vector2.zero;
        }

        void UpdateEye(float dt)
        {
            Quaternion target = surfaceFrame;
            leadFrame = Quaternion.Slerp(leadFrame,target,1-Mathf.Exp(-10*dt));
            Quaternion filtered = Quaternion.Slerp(eyeFrame,leadFrame,1-Mathf.Exp(-11*dt));
            eyeFrame = Quaternion.RotateTowards(eyeFrame,filtered,135*dt);

            float flat = shape.flatten01;
            float tilt = -23 + 16*(eyeFrame*Vector3.up).y;
            tilt = Mathf.Lerp(tilt,-1,flat);
            float pitch = Mathf.Lerp(tilt,52,inspect) + smoothLook.y - headOffset.y*18;
            pitch = Mathf.Clamp(pitch,-80,85);
            float yaw = aimYaw + smoothLook.x + headOffset.x*26;
            Quaternion facing = eyeFrame*Quaternion.Euler(0,yaw,0);
            float downward = Ease(5,52,pitch);
            Vector3 eye = position + eyeFrame*Vector3.up*Mathf.Lerp(Mathf.Lerp(.73f,1.56f,downward),.205f+.22f*downward,flat)
                         - facing*Vector3.forward*(.22f*downward);
            float clearance = LabHabitat.Clearance(eye);
            if (clearance < .14f)
                eye += LabHabitat.Normal(eye)*(.14f-clearance);

            // Pull back in the transported frame so forward remains screen-forward.
            float orbit = Mathf.Clamp(Mathf.Lerp(24,3,flat)+smoothLook.y*.7f-headOffset.y*12,-20,78);
            Quaternion chase = facing*Quaternion.Euler(orbit,0,0);
            Vector3 behind = position + eyeFrame*Vector3.up*Mathf.Lerp(.49f,.25f,flat) - chase*Vector3.forward*Mathf.Lerp(3.65f,3.1f,flat);
            Vector3 goal = Vector3.Lerp(eye,behind,follow);
            if (LabHabitat.UnderDoor(goal,1.8f)) goal.y = Mathf.Min(goal.y,.53f);
            if (dt > 0) eyePosition = Vector3.SmoothDamp(eyePosition,goal,ref eyeSpeed,.075f,175,dt);
            if (LabHabitat.UnderDoor(eyePosition,.45f)) eyePosition.y = Mathf.Clamp(eyePosition.y,.09f,.65f);
            Quaternion gaze = facing*Quaternion.Euler(Mathf.Lerp(pitch,orbit,follow),0,0);
            float fov=Mathf.Lerp(78,65,follow)-headOffset.z*6;
            FramePerch(dt,ref gaze,ref fov);
            if (dt > 0) gaze = Quaternion.RotateTowards(view.transform.rotation,gaze,(framing>.01f?68:155)*dt);
            view.transform.SetPositionAndRotation(eyePosition,gaze);
            view.fieldOfView = fov;

            view.cullingMask = follow < .38f ? ~(1 << InteriorLayer) : -1;
            skin.SetFloat("_Eye",1-Ease(.12f,.5f,follow));
        }

        void UpdateView(float dt)
        {
            if(Headset){XREye(dt);return;}
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (key != null && mouse != null)
            {
                if (key.vKey.isPressed && !viewHeld) firstPerson = !firstPerson;
                viewHeld = key.vKey.isPressed;
                float scroll = mouse.scroll.y.ReadValue();
                if (scroll != 0) firstPerson = scroll > 0;
                if (key.leftAltKey.isPressed || key.rightAltKey.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue()*.23f;
                    look.x = Mathf.Clamp(look.x+delta.x,-165,165);
                    look.y = Mathf.Clamp(look.y-delta.y,-90,110);
                }
                else look = Vector2.zero;
                if (key.hKey.isPressed) look = Vector2.zero;
                inspect = Mathf.Lerp(inspect,key.fKey.isPressed ? 1 : 0,1-Mathf.Exp(-10*dt));
            }
            smoothLook = Vector2.Lerp(smoothLook,look,1-Mathf.Exp(-12*dt));
            follow = Mathf.SmoothDamp(follow,firstPerson && !CheckOnMe ? 0 : 1,ref followSpeed,.2f,5,dt);

            var face = tracker.Current?.head;
            Vector3 target = Vector3.zero;
            if (face?.seen == true)
            {
                var sample = new Vector3(face.x,face.y,face.size);
                if (!calibrated)
                {
                    neutral = sample;
                    calibrated = true;
                }
                target = Vector3.ClampMagnitude(Vector3.Scale(sample-neutral,new Vector3(8,6,10)),1.25f);
            }
            headOffset = Vector3.Lerp(headOffset,target,1-Mathf.Exp(-7*dt));
            UpdateEye(dt);
        }

        static Vector3 Bounds(Vector3 p, float margin)
        {
            p.x = Mathf.Clamp(p.x,margin-LabHabitat.HalfWidth,LabHabitat.HalfWidth-margin);
            p.z = Mathf.Clamp(p.z,margin-LabHabitat.HalfDepth,LabHabitat.HalfDepth-margin);
            p.y = 0;
            return p;
        }

        Vector3 Aim(Vector2 screen)
        {
            Ray ray = view.ScreenPointToRay(screen);
            return LabHabitat.Aim(ray);
        }

        void Control(Arm arm, int sign, LabTracker.Point hand, bool pressed, Vector3 cursor, float dt)
        {
            bool seen = hand?.seen == true;
            Vector3 aim = cursor;
            if (seen && !pressed)
                aim = Aim(new Vector2(Mathf.Clamp01((hand.x-.5f)*1.3f+.5f)*Screen.width,
                    Mathf.Clamp01((hand.y-.45f)*1.15f+.5f)*Screen.height));
            bool pinch = seen && hand.pinch < (arm.pinched ? .53f : .32f);
            if (!pinch && !pressed) arm.locked=false;
            bool hold = (pressed || pinch) && !arm.locked && !flying;
            if (hold && (!arm.held || pressed != arm.mouse))
            {
                if(!Headset || !xrGrabLeft || !xrGrabRight)GripProp(arm,aim);
                arm.anchor = aim;
                arm.normal = LabHabitat.Normal(aim);
                arm.restLength=Vector3.Distance(position,aim);
                arm.tracking=ReadGrip(sign,out arm.drawnFrom);
                arm.spread = 0;
            }
            arm.pinched=pinch;
            arm.mouse=pressed;
            arm.held=hold;
            if(!hold)
            {
                var released=arm.load;
                arm.load=null;
                if(released)SeatContact(released);
            }
            else if(arm.load)MoveGrip(arm,cursor);
            hold=arm.held;
            Vector3 restTip = position + surfaceFrame*Vector3.right*sign*.78f*shape.radialRatio
                + Normal*.21f*shape.heightRatio;
            Vector3 goal = restTip;
            if (hold) goal = arm.anchor + arm.normal*.11f;
            else if (seen && !arm.locked) goal = aim + LabHabitat.Normal(aim)*.25f;
            arm.tip = Vector3.Lerp(arm.tip,goal,1-Mathf.Exp(-13*dt));
            float contact = hold && Vector3.Distance(arm.tip,goal)<.19f ? 1 : 0;
            if (contact>0 && arm.spread==0) sounds.Play(sounds.grip,.33f,1.25f);
            arm.spread = Mathf.MoveTowards(arm.spread,contact,dt*7);
            if (!hold) arm.strain = 0;
        }

        float aimYaw, inspect;
        Vector3 eyeSpeed;
        bool Paired => !Handling && left.held && right.held && left.spread > .5f && right.spread > .5f;

        float turnPending, arrowSpeed;
        bool gateHeld;
        Vector3 shotStart;

        void Steer(Keyboard key, Mouse mouse, float dt)
        {
            if(Headset)
            {
                TurnXR(dt);
                return;
            }
            bool neck = key.leftAltKey.isPressed || key.rightAltKey.isPressed;
            if (mouse.middleButton.isPressed && !neck)
                turnPending += mouse.delta.x.ReadValue()*.21f;
            float arrows = key.rightArrowKey.ReadValue()-key.leftArrowKey.ReadValue();
            arrowSpeed = Mathf.MoveTowards(arrowSpeed,arrows*105,dt*540);
            float delta = Mathf.Clamp(turnPending*(1-Mathf.Exp(-18*dt)),-165*dt,165*dt);
            turnPending -= delta;
            float turn = delta+arrowSpeed*dt;
            if (Mathf.Abs(turn) < .0001f) return;
            var rotation = Quaternion.AngleAxis(turn,Vector3.up);
            surfaceFrame *= rotation;

        }

        void Update()
        {
            LabHabitat.SyncEquipment();
#if UNITY_ANDROID && !UNITY_EDITOR
            if(artProbe){ProbeArt();return;}
            if(survivalProbe){ProbeSurvival();return;}
            if(visionProbe){ProbeVision();return;}
            if(gumProbe)
            {
                if(powerProbe && propFrame>330)ProbePower();
                else if(propProbe && jetFrame>705)ProbeEquipment();
                else if(thrustProbe && gumFrame>420)ProbeThrust();
                else ProbeGum();
                return;
            }
#endif
#if MERIDIAN_ROUTE_QA && UNITY_ANDROID && !UNITY_EDITOR
            if(!routeFinished)crewProfile?.Begin(routeTick);
            using var updateScope=MeasurePhase(RoutePhase.Logic);
#endif
            float dt = Mathf.Min(Time.deltaTime,.05f);
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if(Headset)
            {
                bool wasPaused=pauseOpen;
                ReadXR();
                if(xrSuspended || pauseOpen || wasPaused)return;
            }
            else
            {
                if(key == null || mouse == null)return;
                if(key.escapeKey.wasPressedThisFrame)Application.Quit();
            }
            if(Arrival(key,dt))return;
            if(!Headset && key.tabKey.isPressed && !Expired && carrier<0)
            {
                if(key.digit1Key.isPressed)section=0;
                if(key.digit2Key.isPressed)section=1;
                if(key.digit3Key.isPressed)section=2;
                if(key.digit4Key.isPressed)section=3;
                return;
            }
            if(!Headset && key.cKey.wasPressedThisFrame)
            {
                tracker.Toggle();
                calibrated=false;
            }
            if(Headset)
            {
                if(xrBook && !Expired && carrier<0){UpdateView(dt);return;}
            }
            else
            {
                if (carrier<0 && (key.rKey.wasPressedThisFrame || (key.rKey.isPressed && !resetHeld))) ResetLab();
                resetHeld = key.rKey.isPressed;
                if (carrier<0 && key.gKey.isPressed && !gateHeld) ResetLab(true);
                gateHeld = key.gKey.isPressed;
            }
            CarryOnSurface();
            PerchInput(key,mouse);
            bool frozen=Watch(key,dt);
            if(!frozen && (BoardSkiff(dt) || Ride(dt)))
            {
                left.tip=position-surfaceFrame*Vector3.right*.55f+Normal*.21f;
                right.tip=position+surfaceFrame*Vector3.right*.55f+Normal*.21f;
                Deform();
                sounds.Tick(0,0,false,false,dt);
                UpdateView(dt);
                return;
            }
            if(frozen)
            {
                ReleaseProps();
                left.held=right.held=false;
                left.spread=right.spread=tension=0;
                CancelDraw();
                left.strand.Hide();
                right.strand.Hide();
                if(!Expired)
                {
                    left.tip=position-surfaceFrame*Vector3.right*.55f+Normal*.12f;
                    right.tip=position+surfaceFrame*Vector3.right*.55f+Normal*.12f;
                    motion=0;
                    Deform();
                }
                sounds.Tick(0,0,false,false,dt);
                UpdateView(dt);
                return;
            }
            Steer(key,mouse,dt);
            bool under = LabHabitat.Passing && LabHabitat.UnderDoor(position,2.1f);
            bool squash = under || (Headset?xrFlat:key.leftShiftKey.isPressed || key.rightShiftKey.isPressed);
            LabHabitat.SetPassage(position,shape.flatten01);
            Vector3 cursor;
            if(Headset)
            {
                cursor=xrSoloLeft?xrLeftAim:xrRightAim;
                Control(left,-1,null,xrGrabLeft,xrLeftAim,dt);
                Control(right,1,null,xrGrabRight,xrRightAim,dt);
            }
            else
            {
                if(key.hKey.wasPressedThisFrame) calibrated=false;
                tracker.Poll();
                cursor=Aim(mouse.position.ReadValue());
                var frame = tracker.Current;
                if (mouse.leftButton.wasPressedThisFrame || (mouse.leftButton.isPressed && !left.mouse))
                    left.reachUntil = Time.time + .26f;
                if (mouse.rightButton.wasPressedThisFrame || (mouse.rightButton.isPressed && !right.mouse))
                    right.reachUntil = Time.time + .26f;
                bool grabLeft = mouse.leftButton.isPressed || Time.time < left.reachUntil;
                bool grabRight = mouse.rightButton.isPressed || Time.time < right.reachUntil;
                Control(left,-1,frame?.left,grabLeft,cursor,dt);
                Control(right,1,frame?.right,grabRight,cursor,dt);
            }
            spaceHeld = Headset?xrJump:key.spaceKey.isPressed;
            stickTime = Mathf.Max(0,stickTime-dt);
            SlingInput(key,dt,wrap>0 && !carrying);
            if (cushion > 0)
            {
                float amount = cushion*(1-Mathf.Exp(-20*dt));
                shape.impactCompression = Mathf.Min(.64f,shape.impactCompression+amount);
                cushion -= amount;
            }

            GlueViscoelasticSolver.Step(ref shape,physics,dt,squash?1:0);
            bool eject = Headset?xrUse && !ejectHeld:key.eKey.wasPressedThisFrame || (key.eKey.isPressed && !ejectHeld);
            ejectHeld = Headset?xrUse:key.eKey.isPressed;
            Interact(dt,eject,cursor);
            sounds.Tick(motion,tension,squash,cold>4 || Vector3.Distance(position,bay.coolingVent.position)<15,dt);
            Deform();
            marble.gameObject.layer = carrying ? InteriorLayer : 0;
            UpdateView(dt);
        }

        static void Constrain(ref Vector3 point,ref Vector3 speed,float radius)
        {
            Vector3 clamped=Bounds(point,radius);
            if(point.x!=clamped.x) speed.x*=-.6f;
            if(point.z!=clamped.z) speed.z*=-.6f;
            clamped.y=point.y;
            point=clamped;
        }

        Vector3 heading = Vector3.forward;
        float wave, motion, stickTime;
        bool flying;
        Quaternion surfaceFrame = Quaternion.identity;
        Vector3 Normal => surfaceFrame * Vector3.up;
        bool OnFloor => !flying && position.y < .01f && Normal.y > .98f;

        static float Ease(float start, float end, float t)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));
        }

        float cushion,arcRise;
        bool primedClip,plumeFlight;
        Quaternion impactFrame;

        void Fly(Vector3 pull, bool launch, float dt)
        {
            if (launch)
            {
                ReleaseProps();
                flying = true;
                motion = 0;
                stickTime = 0;
                velocity=pull;
                shotStart=position;
                arcRise=0;
                JumpGarden(ref velocity);
                plumeFlight=updraft;
                if(updraft)drifting=false;
                ballisticRelease=!updraft;
                sounds.Play(sounds.release,.48f,.95f+.17f*Mathf.Clamp01(pull.magnitude/(StationSling.FullSpeed*U)));
                GlueViscoelasticSolver.RegisterLaunch(ref shape,physics,velocity.magnitude/U);
                left.locked = right.locked = true;
                left.held = right.held = false;
            }

            // No steering or variable-speed final approach. Impulses from
            // a chemical jet retain momentum. Only a thermal supplies lift.
            var initial=velocity;
            bool landed;
            Vector3 next;
            if(ballisticRelease)
                landed=SlingStep(position,initial,flightGravity,dt,out velocity,out next);
            else
            {
                if(plumeFlight)FloatGarden(dt);
                else velocity+=DeckGravity(false)*dt;
                var acceleration=(velocity-initial)/Mathf.Max(dt,.000001f);
                landed=SweepArc(position,initial+acceleration/60,acceleration,dt,out next);
            }
            // Carry the observer and released hands with the flying body. Only damp local head motion.
            Vector3 travel=next-position;
            eyePosition+=travel;
            left.tip+=travel;
            right.tip+=travel;
            position = next;
            if(ballisticRelease)arcRise=Mathf.Max(arcRise,(position.y-shotStart.y)/U);
            if (!landed) return;

            plumeFlight=drifting=false;
            if(!primedClip && StationCampaign.Prime(ballisticRelease,clip && haveBrine,arcRise,
                Vector3.ProjectOnPlane(position-shotStart,Vector3.up).magnitude/U))
            {
                primedClip=true;
                sounds.Play(sounds.chirp,.48f,1.25f);
                if(Headset){xrLeft.Pulse(.28f);xrRight.Pulse(.28f);}
            }

            Vector3 normal = LabHabitat.Normal(position);
            float speed = Mathf.Max(0,-Vector3.Dot(velocity,normal));
            var impact = shape;
            GlueViscoelasticSolver.RegisterImpact(ref impact,physics,speed/U,StationSling.RimGravity);
            bodyLag=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity,normal)*.012f,.37f);
            cushion = Mathf.Max(0,impact.impactCompression-shape.impactCompression);
            shape.launchStretch = 0;
            impactFrame = surfaceFrame;
            surfaceFrame = Quaternion.FromToRotation(Normal,normal)*surfaceFrame;
            velocity = Vector3.zero;
            ballisticRelease=false;
            flying = updraft = false;
            stickTime = Mathf.Lerp(.12f,.30f,Mathf.Clamp01(speed/(2*U)));
            if(Headset){xrLeft.Pulse(.15f);xrRight.Pulse(.15f);}

            sounds.Play(sounds.grip,.53f,.87f);
            hint = $"Flight   {Vector3.Distance(shotStart,position)/LabHabitat.Units:0.00} m";
            hintUntil = Time.time+2.8f;
        }

        static Vector3 Radii(Vector3 normal, float radius, float depth)
        {
            return Vector3.one*radius + Vector3.Scale(normal,normal)*(depth-radius);
        }

        void CreateFilament(Arm arm)
        {
            arm.strand=new MeridianTendon(transform,kit,Paint("699CCC49",true));
        }

        void DrawArm(Arm arm, Vector3 belly, int sign)
        {
            var side=surfaceFrame*Vector3.right*sign;
            Vector3 root=belly+side*.48f;
            Vector3 reach=arm.tip-root;
            float length=reach.magnitude;
            // Use a continuous swept surface from the shoulder to the pad.
            // The coarse body field is only used for relaxed, folded arms.
            if(length>.66f || arm.held)
                arm.strand.Draw(root,arm.tip,Normal,side,arm.normal,arm.strain,arm.spread);
            else
            {
                arm.strand.Hide();
                membrane.Muscle(root,arm.tip,.23f,.148f);
            }
            if(Headset && arm.held && arm.strain>.945f && !arm.taut)
            {
                var hand=xrSolo?(xrSoloLeft?xrLeft:xrRight):(sign<0?xrLeft:xrRight);
                hand.Pulse(.43f);
                arm.taut=true;
            }
            if(!arm.held || arm.strain<.73f)arm.taut=false;
        }

        void Interact(float dt, bool eject, Vector3 cursor)
        {
            foreach(var drop in drops)
            {
                if(!drop.gameObject.activeSelf) continue;
                if(Vector3.Distance(drop.position,position)<.85f ||
                   Vector3.Distance(drop.position,left.tip)<.38f || Vector3.Distance(drop.position,right.tip)<.38f)
                {
                    drop.gameObject.SetActive(false);
                    dye+=.25f;
                    sounds.Play(sounds.swallow,.28f);
                    hint="Water absorbed";
                    hintUntil=Time.time+1.4f;
                }
            }

            Vector3 bead = marble.position;
            Vector3 offset = bead - position;
            offset.y = 0;
            if (eject && carrying && OnFloor)
            {
                Vector3 aim = cursor-position;
                aim.y = 0;
                beadVelocity = (aim.magnitude > .1f ? aim.normalized : Vector3.forward)*6;
                carrying = false;
                wrap = 0;
                releaseTime = Time.time;
            }
            if (!carrying && wrap == 0 && Time.time-releaseTime > .85f && OnFloor)
            {
                bool reached = (left.held && Vector3.Distance(left.tip,bead)<.47f)
                            || (right.held && Vector3.Distance(right.tip,bead)<.47f);
                if (offset.magnitude < 1.12f || reached)
                {
                    wrap = .001f;
                    beadOrigin = bead;
                    approach = offset.magnitude > .05f ? offset.normalized : Vector3.right;
                    beadVelocity = Vector3.zero;
                    CancelDraw();
                    motion = 0;
                }
            }
            if (wrap > 0 && !carrying)
            {
                wrap = Mathf.Min(1,wrap + dt/1.28f);
                Vector3 destination = position + Vector3.up*.39f + approach*.24f;
                bead = Vector3.Lerp(beadOrigin,destination,Ease(.54f,1,wrap));
                carrying = wrap >= 1;
                if (carrying) sounds.Play(sounds.swallow,.36f);
            }
            else if (carrying)
            {
                Vector3 target = position + Normal*.39f + surfaceFrame*approach*.24f;
                bead = Vector3.Lerp(bead,target,1-Mathf.Exp(-11*dt));
                bead = target + Vector3.ClampMagnitude(bead-target,.18f);
                bead.y = Mathf.Max(bead.y,.31f);
                bead.z = Mathf.Clamp(bead.z,.31f-LabHabitat.HalfDepth,LabHabitat.HalfDepth-.31f);
                bead.y = Mathf.Min(bead.y,LabHabitat.Height-.31f);
                bead.x = Mathf.Clamp(bead.x,.31f-LabHabitat.HalfWidth,LabHabitat.HalfWidth-.31f);
            }
            else
            {
                beadVelocity *= Mathf.Exp(-1.7f*dt);
                bead += beadVelocity*dt;
                bead.y = Mathf.Max(.29f,bead.y-3*dt);
                Constrain(ref bead,ref beadVelocity,.29f);
            }
            marble.position = bead;
        }

        bool carrying;
        float wrap, releaseTime;
        Vector3 beadOrigin, approach;

        void Enclose(Vector3 belly)
        {
            Vector3 bead = marble.position;
            if (!carrying)
            {
                Vector3 near = bead - approach*.32f;
                near.y = .13f;
                Vector3 across = Vector3.Cross(Vector3.up,approach);
                float arc = Mathf.PI * Ease(0,.48f,wrap);
                membrane.Muscle(belly,near,.29f,.17f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 last = near;
                    for (int j = 1; j <= 9; j++)
                    {
                        float angle = arc*j/9;
                        Vector3 point = bead + .32f*(across*(sign*Mathf.Sin(angle))-approach*Mathf.Cos(angle));
                        point.y = .13f + .18f*Ease(.16f,.52f,wrap);
                        membrane.Muscle(last,point,.137f,.133f);
                        last = point;
                    }
                }
            }
            float cover = Ease(.36f,.68f,wrap);
            if (cover > 0)
            {
                float r = .41f*cover;
                membrane.Add(bead - Vector3.up*(.25f*(1-cover)), Vector3.one*r,.11f);
            }
        }

        void Deform()
        {
            bodyLag*=Mathf.Exp(-Time.deltaTime/.19f);
            membrane.Begin(position);
            float time = Time.time;
            float length = (left.tip-position).magnitude + (right.tip-position).magnitude;
            float size = (physics.restHeight*.5f*U+dye*.12f)/Mathf.Sqrt(1+.07f*Mathf.Clamp(length-2,0,6));

            this.pulse=Mathf.Max(0,this.pulse-Time.deltaTime);
            size*=chemistry.VolumeScale+this.pulse+(drifting&&flying?.24f:0);
            float pulse = Mathf.Sin(wave)*motion;
            // Breathing and anticipation trade height for width. The base
            // stays planted throughout the slow recovery.
            float breath=1+.037f*Mathf.Sin(3*time)+.023f*Mathf.Sin(1.5f*time)
                -.105f*tension-.064f*Ease(3,17,cold);
            float height = size*shape.heightRatio*(.78f-.115f*pulse)*breath;
            float width = size*shape.radialRatio/Mathf.Sqrt(breath);
            Quaternion posture = stickTime > .08f
                ? Quaternion.Slerp(impactFrame,surfaceFrame,Ease(.28f,.08f,stickTime))
                : surfaceFrame;
            Vector3 normal = posture*Vector3.up;
            Vector3 axis = posture*heading;
            // The two anchored tendons load the crown while the foot stays planted.
            Vector3 draw=armed?-.32f*tension*axis:Vector3.zero;
            Vector3 center = position + draw + bodyLag + normal*(height*.72f) + axis*(.09f*motion*Mathf.Cos(wave));
            Vector3 belly = position + draw*.22f + bodyLag*.36f + normal*(height*.31f);
            float halfLength = width*(.12f + .19f*tension + .34f*motion + .17f*pulse);
            VenusianBody(membrane,position,center,belly,posture,axis,width,height,halfLength,
                motion,wave,time,flying,shape.impactCompression);
            DrawArm(left,belly,-1);
            DrawArm(right,belly,1);
            if (wrap > 0) Enclose(belly);
            membrane.Finish();

            Color tint = Color.Lerp(RestMembrane,new Color(.12f,.36f,1,.62f),dye);
            if(charge>0)tint=Color.Lerp(tint,new Color(.1f,.47f,1,.72f),.68f);
            if(cold>3)tint=Color.Lerp(tint,new Color(.36f,.33f,.54f,.54f),Ease(3,20,cold));
            if(HasJet)tint=Color.Lerp(tint,new Color(1,.46f,.08f,tint.a),.5f*(1-JetAge/JetLife));
            tint.a -= .19f*wrap;
            tint = Color.Lerp(tint,new Color(.65f,.84f,1,tint.a),tension);
            skin.SetColor("_Color",tint);
            PaintWarmth(time);
            Vector3 scale = new Vector3(width,height,width);
            Expression(center,posture,scale,time);
            shadow.gameObject.SetActive(OnFloor);
            shadow.position = new Vector3(position.x,.003f,position.z);
            shadow.localScale = new Vector3(width*2.06f,.004f,width*2.03f)/(1+.35f*position.y);
        }

        static string Seen(LabTracker.Point point) => point?.seen==true ? "OK" : "--";

        void BoardUI(float w,float h,GUIStyle body)
        {
            bool map=Keyboard.current.mKey.isPressed;
            if(Expired)return;
            if(!map)return;
            GUI.color=new Color(.02f,.06f,.105f,.97f);
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
            float x=w/2-480,y=h/2-182;
            void Box(float left,float top,float width,float height,Color color)
            {
                GUI.color=color;
                GUI.DrawTexture(new Rect(left,top,width,height),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            Box(x,y,624,364,new Color(.105f,.19f,.24f));
            for(int k=1;k<6;k++) Box(x+k*104,y,1,364,Color.gray);
            Box(x,y+181,624,2,new Color(.89f,.48f,.15f));
            void Dot(Vector3 p,Color color,float r)
                => Box(x+312+p.z*26-r,y+182-p.x*26-r,r*2,r*2,color);
            foreach(var b in BioRefuge.BioRefugeSource.ActiveSources)
                if(b.Kind!=BioRefuge.BioRefugeKind.Human) Dot(b.Center/U,Color.green,4);
            foreach(var t in bay.crew) Dot(t.localPosition,Color.yellow,7);
            foreach(var t in bay.cleaners) Dot(t.localPosition,Color.red,6);
            Dot(Here,Color.cyan,8);
            Dot(Here+surfaceFrame*Vector3.forward*.65f,Color.white,3);
            void Icon(Vector3 p,Mark mark)
            {
                GUI.DrawTexture(new Rect(x+295+p.z*26,y+165-p.x*26,34,34),Stamp(mark));
            }
            if(gum==GumState.Discarded)Icon(Wrapper,Mark.Gum);
            Icon(Roller,Mark.Roller);
            Icon(bay.coffee.localPosition,Mark.Coffee);
            Icon(bay.gas.localPosition,Mark.Air);
            Icon(bay.tool.position/U,Mark.Tray);
            Icon(bay.reader.localPosition,Mark.Bell);
            Icon(bay.lure.localPosition,Mark.Cargo);
            foreach(var sample in bay.samples)Icon(sample.position/U,Mark.Flask);
            for(int i=0;i<3;i++)
            {
                GUI.DrawTexture(new Rect(x+682,y+112*i,80,80),Stamp(Mark.Crew));
                GUI.DrawTexture(new Rect(x+808,y+112*i,80,80),Stamp(tasks[i]));
            }
        }

        static void Strip(float centre,float y,string message,GUIStyle style,bool accent=false)
        {
            if(string.IsNullOrEmpty(message))return;
            float width=style.CalcSize(new GUIContent(message)).x+40;
            var rect=new Rect(centre-width*.5f,y,width,36);
            GUI.color=new Color(.023f,.062f,.09f,.86f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=accent?new Color(.65f,1,.89f):Color.white;
            GUI.Label(rect,message,style);
            GUI.color=Color.white;
        }

        void OnGUI()
        {
            if(Headset || Expired)return;
            float factor=Mathf.Min(Screen.width/1100f,Screen.height/650f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(factor,factor,1));
            float w=Screen.width/factor, h=Screen.height/factor;
            var body=new GUIStyle(GUI.skin.label) { fontSize=16,alignment=TextAnchor.MiddleCenter };
            if(!bay || Keyboard.current==null) return;
            var input=Keyboard.current;
            if(Exploring && !input.tabKey.isPressed && !input.mKey.isPressed && !input.f1Key.isPressed)
            {
                if(listening)ShowRelay(w,h);
                return;
            }
            if(MeridianUI(w,h,body))return;
            if(input.mKey.isPressed){BoardUI(w,h,body);return;}
            bool help=Keyboard.current.f1Key.isPressed;
            if(help || tracker.Active)
            {
                Strip(w-174,18,"C    "+tracker.Status,body);
                if(tracker.Active)
                {
                    var frame=tracker.Current;
                    Strip(w-174,59,"Left  "+Seen(frame?.left)+"    Head  "+Seen(frame?.head)+"    Right  "+Seen(frame?.right),body);
                }
                Strip(123,18,firstPerson?"V    Follow view":"V    First person",body);
            }
            string status=sounds.Cold?"Cold storage":"";
            if (Time.time < hintUntil) status = hint;
            if (wrap > 0) status = "Enveloping marble";
            if (carrying) status = OnFloor ? "E   Roll marble toward cursor" : "Return to floor to release";
            if (left.held || right.held)
                status = (Paired ? "Two anchors" : "One anchor") + "    /    " +
                    (tension >= .98f ? "Full draw" : "Pull back   " + Mathf.RoundToInt(tension*100) + "%");
            Strip(w/2,60,status,body,true);
            BoardUI(w,h,body);
            if(!help || Keyboard.current.mKey.isPressed || Expired || carrier>=0) return;
            GUI.Box(new Rect(0,h-72,w,72),"");
            GUI.Label(new Rect(0,h-68,w,30),"W/S   Draw       Hold L / R mouse   Anchor       Space   Launch       Shift   Flatten       Scroll   View",body);
            GUI.Label(new Rect(0,h-38,w,30),tracker.Active?
                "Pinch to grip    /    Pull back and release        H   Center head        C   Camera off        R   Reset        Esc   Exit":
                "Middle drag / arrows   Turn       Alt + mouse   Look       C   Webcam       R   Start       Esc   Exit",body);
        }

        void OnDestroy()
        {
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=FocusEye;
            ClosePrelude();
            if(xrRoot)Destroy(xrRoot.gameObject);
            EndRelay();
            LabHabitat.RegisterEquipment(System.Array.Empty<BoxCollider>());
            gardenerPose?.Dispose();
            kit?.Dispose();
            tracker.Dispose();
            RestoreLights();
            foreach(var pose in poses) pose?.Dispose();
            if (bay) { Destroy(bay.dayStrip); Destroy(bay.gameObject); }
        }
#endif
    }
}

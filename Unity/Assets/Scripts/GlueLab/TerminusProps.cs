#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Metres, kilograms. The bench runs east towards the exercise belt.
        static readonly Vector3 Bench=new Vector3(2.86f,0,-6.05f);
        static readonly Quaternion East=Quaternion.Euler(0,90,0);
        readonly List<Rigidbody> props=new();
        readonly List<int> propGroups=new();
        readonly List<BoxCollider> contacts=new();
        readonly List<AudioSource> propSounds=new();
        Transform looseRoot;
        Rigidbody book,cover,cup,trayBody,wrench;
        PhysicsMaterial rubberFeet;

        Vector3 BenchPoint(float x,float y,float z)=>Bench+East*new Vector3(x,y,z);
        Rigidbody Loose(int group,string label,Vector3 metres,float mass,float tilt=0)
        {
            var t=MeridianKit.Child(looseRoot,label);
            t.SetPositionAndRotation(metres*U,East*Quaternion.Euler(tilt,0,0));
            var b=t.gameObject.AddComponent<Rigidbody>();
            b.mass=mass;
            b.useGravity=false;
            b.linearDamping=.45f;
            b.angularDamping=1.25f;
            b.solverIterations=14;
            b.solverVelocityIterations=5;
            b.maxAngularVelocity=8;
            b.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            var sound=t.gameObject.AddComponent<TerminusImpact>();
            sound.owner=this;
            sound.index=props.Count;
            props.Add(b);
            propGroups.Add(group);
            propSounds.Add(LocalSound(t));
            return b;
        }

        BoxCollider PropBox(Transform t,Vector3 centre,Vector3 size)
        {
            var box=t.gameObject.AddComponent<BoxCollider>();
            box.center=centre*U;
            box.size=size*U;
            box.sharedMaterial=rubberFeet;
            contacts.Add(box);
            return box;
        }

        Transform FinishPart(Transform t,string key,MeridianMesh mesh)
        {
            var part=kit.Mount(t,key,mesh,kit.Mat(key));
            part.localScale=Vector3.one*U;
            return part;
        }
        void Slab(Transform t,string finish,Vector3 centre,Vector3 size)
        {
            var mesh=new MeridianMesh();
            mesh.Box(centre,size);
            FinishPart(t,finish,mesh);
            PropBox(t,centre,size);
        }

        void Landing(float z,float length,float height)
        {
            var t=MeridianKit.Child(looseRoot,"Sample stand");
            t.SetPositionAndRotation(BenchPoint(0,0,z)*U,East);
            Slab(t,"tile",Y*(height*.5f),new Vector3(.43f,height,length));
            var trim=new MeridianMesh();
            for(int i=-1;i<=1;i+=2)
                trim.Box(Y*(height-.011f)+Z*i*length*.5f,new Vector3(.41f,.006f,.003f));
            FinishPart(t,"ice",trim);
        }

        void BuildProps()
        {
            looseRoot=MeridianKit.Child(transform,"Loose equipment");
            rubberFeet=kit.Own(new PhysicsMaterial("Deck friction"){
                staticFriction=.86f,dynamicFriction=.59f,bounciness=.045f});
            // The room floor is implicit in the gel solver. Supply its matching
            // plane for PhysX without registering it as another gel surface.
            var floor=MeridianKit.Child(looseRoot,"Cabin deck").gameObject.AddComponent<BoxCollider>();
            floor.center=-Y*.05f*U;
            floor.size=new Vector3(14,.1f,24)*U;
            floor.sharedMaterial=rubberFeet;
            Landing(.387f,.18f,.14f);
            Landing(.865f,.25f,.263f);
            // A fixed return socket stays reachable even when the last
            // object has been thrown beyond tentacle range.
            var socket=MeridianKit.Child(looseRoot,"Return socket");
            socket.position=ReturnSocket*U;
            var ring=new MeridianMesh();
            ring.Arc(Y*.003f,X*.073f,Z*.073f,.004f,0,360,32,6);
            FinishPart(socket,"mint",ring);
            var reset=NewGlyph(socket,"Return",new Color(.25f,1,.83f));
            reset.sharedMesh=Glyph(Mark.Return);
            reset.transform.localRotation=Quaternion.Euler(90,0,90);
            reset.transform.localScale=Vector3.one*(.075f*U);
            reset.transform.localPosition=Y*.004f*U;
            BuildBook();
            BuildCup();
            BuildCable();
            BuildTray();
            BuildTool();
            BuildSectors();
            Physics.SyncTransforms();
            LabHabitat.RegisterEquipment(contacts.ToArray());
            RememberProps();
            ApplySectors();
        }

        void BuildBook()
        {
            book=Loose(0,"Field album",BenchPoint(0,.012f,.146f),.29f);
            Slab(book.transform,"porcelain",Vector3.zero,new Vector3(.207f,.023f,.289f));
            var spine=new MeridianMesh();
            spine.Tube(-X*.11f+Y*.01f-Z*.146f,X*.11f+Y*.01f-Z*.146f,.011f);
            spine.Box(-Y*.01f,new Vector3(.222f,.005f,.292f));
            for(int i=-1;i<=1;i+=2)
                spine.Box(Z*.113f*i-Y*.003f,new Vector3(.21f,.002f,.018f));
            FinishPart(book.transform,"copper",spine);
            var axis=BenchPoint(0,.029f,0);
            cover=Loose(0,"Hinged cover",axis+East*Quaternion.Euler(-23,0,0)*Z*.172f,.068f,-23);
            Slab(cover.transform,"jade",Vector3.zero,new Vector3(.22f,.009f,.344f));
            var brass=new MeridianMesh();
            brass.Arc(Y*.005f,X*.058f,Z*.058f,.0025f,0,360,32,5);
            brass.Arc(Y*.005f,X*.026f,Z*.076f,.002f,0,360,32,5);
            for(int i=-1;i<=1;i+=2)
                brass.Box(X*(i*.099f)+Y*.005f,new Vector3(.005f,.002f,.327f));
            FinishPart(cover.transform,"gold",brass);
            var joint=cover.gameObject.AddComponent<HingeJoint>();
            joint.connectedBody=book;
            joint.autoConfigureConnectedAnchor=false;
            joint.anchor=-Z*(.172f*U);
            joint.connectedAnchor=new Vector3(0,.017f,-.146f)*U;
            joint.axis=X;
            // Joint angles are relative to the starting 23-degree opening.
            joint.limits=new JointLimits{min=-142,max=23};
            joint.useLimits=true;
        }

        void BuildCup()
        {
            cup=Loose(1,"Tea tumbler",BenchPoint(.35f,.002f,.04f),.082f);
            var shell=new MeridianMesh();
            var glaze=new MeridianMesh();
            shell.Tube(Vector3.zero,Y*.009f,.055f,-1,24);
            PropBox(cup.transform,Y*.0045f,new Vector3(.081f,.009f,.081f));
            for(int i=0;i<12;i++)
            {
                var q=Quaternion.Euler(0,30*i,0);
                var at=q*Z*.055f+Y*.072f;
                var size=new Vector3(.031f,.131f,.006f);
                shell.Box(at,size,q);
                var wall=MeridianKit.Child(cup.transform,"Enamel");
                wall.localRotation=q;
                PropBox(wall,Z*.055f+Y*.072f,size);
            }
            glaze.Arc(Y*.138f,X*.055f,Z*.055f,.004f,0,360,28,6);
            glaze.Arc(Y*.028f,X*.059f,Z*.059f,.004f,0,360,28,6);
            glaze.Arc(X*.05f+Y*.076f,X*.046f,Y*.042f,.009f,-90,90,18,6);
            PropBox(cup.transform,X*.091f+Y*.076f,new Vector3(.014f,.073f,.018f));
            FinishPart(cup.transform,"lacquer",shell);
            FinishPart(cup.transform,"porcelain",glaze);
        }

        void BuildCable()
        {
            Rigidbody previous=null;
            for(int i=0;i<8;i++)
            {
                bool plug=i==0 || i==7;
                var b=Loose(2,plug?"Coupler":"Flex",BenchPoint(-.347f,.014f,.067f*i-.09f),plug?.023f:.009f);
                var sheath=new MeridianMesh();
                sheath.Tube(-Z*.036f,Z*.036f,plug?.013f:.008f,-1,10);
                FinishPart(b.transform,plug?"gold":"dark",sheath);
                var collar=new MeridianMesh();
                collar.Tube(-Z*.032f,-Z*.023f,plug?.014f:.009f,-1,10);
                FinishPart(b.transform,plug?"mint":"honey",collar);
                PropBox(b.transform,Vector3.zero,new Vector3(plug?.026f:.016f,plug?.026f:.016f,.066f));
                if(previous)
                {
                    var link=b.gameObject.AddComponent<CharacterJoint>();
                    link.connectedBody=previous;
                    link.autoConfigureConnectedAnchor=false;
                    link.anchor=-Z*(.0335f*U);
                    link.connectedAnchor=-link.anchor;
                    link.axis=Z;
                    link.swingAxis=Y;
                    link.swing1Limit=link.swing2Limit=new SoftJointLimit{limit=45};
                    link.lowTwistLimit=new SoftJointLimit{limit=-25};
                    link.highTwistLimit=new SoftJointLimit{limit=25};
                    link.enableProjection=true;
                    link.projectionDistance=.006f*U;
                }
                previous=b;
            }
        }

        void BuildTray()
        {
            var tilt=Quaternion.Euler(-20,0,0);
            var origin=BenchPoint(0,.145f,.392f)+East*tilt*Z*.208f;
            trayBody=Loose(3,"Instrument tray",origin,.184f,-20);
            Slab(trayBody.transform,"steel",Vector3.zero,new Vector3(.243f,.009f,.416f));
            var edges=new MeridianMesh();
            for(int i=-1;i<=1;i+=2)
            {
                var centre=X*(i*.119f)+Y*.011f;
                var size=new Vector3(.009f,.028f,.416f);
                edges.Box(centre,size);
                PropBox(trayBody.transform,centre,size);
                edges.Box(X*(i*.087f)+Y*.005f,new Vector3(.006f,.002f,.38f));
            }
            FinishPart(trayBody.transform,"honey",edges);
            var ribs=new MeridianMesh();
            for(int j=-5;j<=5;j++)ribs.Box(Y*.005f+Z*j*.034f,new Vector3(.145f,.002f,.005f));
            FinishPart(trayBody.transform,"tile",ribs);
        }

        void BuildTool()
        {
            wrench=Loose(4,"Open wrench",BenchPoint(.36f,.012f,.31f),.136f);
            var spanner=Fit("Adjustable_Wrench",-Z*(.117f*U),.234f*U,0,wrench.transform);
            spanner.localRotation=Quaternion.Euler(90,0,0);
            PropBox(wrench.transform,Vector3.zero,new Vector3(.029f,.019f,.15f));
            PropBox(wrench.transform,Z*.09f,new Vector3(.076f,.02f,.045f));
            PropBox(wrench.transform,-Z*.093f,new Vector3(.052f,.016f,.047f));
        }
    }
}
#endif

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // One still viewpoint on the raised lip of the existing intake cradle.
        // The director owns head tracking, the fades and the move back to play.
        Vector3 HandoffEye => new(3.045f,1.234f,-9.8f);
        Quaternion HandoffLook => Quaternion.Euler(-14,-52,0);
        static readonly Vector3 CupSeat=new(2.78f,1.284f,-9.58f);
        const float HandleHeight=.158f;

        Transform transfer, transferCrew, sampler, captive, knuckles, echo, emitter;
        Transform captiveEyes, captiveSmile;
        AudioSource nearCall, farCall;
        DeckCrew carrierPose;
        GameObject restingSuit;
        bool suitVisible;
        float lastTransfer;

        void TransferBench()
        {
            // The low cart already in the bay has its platform at 22 cm.
            // This removable insert brings the working surface to 1.20 m.
            var table=MeridianKit.Child(transfer,"Intake insert");
            table.localPosition=new Vector3(2.87f,1.2f,-9.86f);
            kit["ink"].Box(-Y*.05f,new Vector3(.808f,.048f,.842f));
            kit["gold"].Box(-Y*.023f,new Vector3(.814f,.012f,.848f));
            kit["steel"].Box(-Y*.009f,new Vector3(.81f,.018f,.844f));
            for(int s=-1;s<=1;s+=2)
            {
                var post=X*(s*.34f);
                kit["steel"].Tube(post-Y*.98f,post-Y*.067f,.033f,.026f,20);
                kit["gold"].Tube(post-Y*.98f,post-Y*.88f,.041f,.041f,20);
                kit["ink"].Box(post+Y*.001f,new Vector3(.037f,.002f,.844f));
            }
            Vector3 seat=CupSeat-table.localPosition-Y*.084f;
            kit["steel"].Tube(seat,seat+Y*.002f,.103f,.099f,32);
            kit["ink"].Tube(seat+Y*.002f,seat+Y*.003f,.094f,.094f,32);
            kit["mint"].Arc(seat+Y*.004f,X*.083f,Z*.083f,.002f,0,360,40);
            for(int i=0;i<12;i++)
            {
                var q=Quaternion.Euler(0,i*30,0);
                kit["gold"].Box(seat+q*Z*.112f+Y*.0007f,new Vector3(.002f,.001f,.019f),q);
            }
            kit.Bake("Receiving shoe",table);
        }

        void TransferCup()
        {
            sampler=MeridianKit.Child(transfer,"Cloud sampler");
            // Leave the viewing port clear. The rails follow the two outer
            // edges of the glass and the handle runs across the finger pads.
            for(int s=-1;s<=1;s+=2)
            {
                kit["gold"].Tube(Y*(s*.053f),Y*(s*.062f),.062f,.07f,36);
                kit["porcelain"].Tube(Y*(s*.062f),Y*(s*.076f),.07f,.064f,36);
                kit["ink"].Tube(Y*(s*.076f),Y*(s*.081f),.059f,.052f,36);
                kit["mint"].Arc(Y*(s*.054f),X*.062f,Z*.062f,.0021f,0,360,48);
                kit["gold"].Tube(X*(s*.058f)-Y*.058f,X*(s*.058f)+Y*.058f,.004f,.004f,12);
                kit["porcelain"].Tube(X*(s*.058f)+Y*.074f,X*(s*.058f)+Y*HandleHeight,.006f,.006f,14);
                kit["gold"].Orb(X*(s*.058f)+Y*HandleHeight,Vector3.one*.008f);
                kit["lamp"].Arc(Y*(s*.05f),X*.056f,Z*.056f,.001f,215,257,14,4);
            }
            kit["steel"].Tube(Y*HandleHeight-X*.058f,Y*HandleHeight+X*.058f,.007f,.007f,16);
            kit["gold"].Tube(Y*HandleHeight-X*.047f,Y*HandleHeight+X*.047f,.01f,.01f,20);
            kit["ink"].Tube(-Y*.056f,-Y*.051f,.052f,.049f,32);
            for(int k=0;k<5;k++)
            {
                float a=k*PI*.4f;
                kit["bud"].Orb(new Vector3(.03f*Cos(a),-.05f,.03f*Sin(a)),Vector3.one*.003f);
            }
            kit.Bake("Sampler bands",sampler);
            // Keep the little one's markings from the clouds. Its original
            // render layer is only visible before the pressure cycle.
            captive=Instantiate(cloudYoung,sampler,false);
            captive.name="The one in the glass";
            foreach(var part in captive.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer=0;
            captiveEyes=captive.Find("Solar tide");
            captiveSmile=captive.Find("First reply");
            captiveSmile.localRotation=Quaternion.identity;
            captive.gameObject.SetActive(true);
            knuckles=MeridianKit.Child(sampler,"Two small palms");
            for(int s=-1;s<=1;s+=2)
            {
                var start=new Vector3(.019f*s,-.009f,0);
                var tip=new Vector3(.031f*s,.002f,-.024f);
                kit["honey"].Tube(start,tip,.004f,.0028f,14);
                kit["sun"].Orb(tip,new Vector3(.005f,.0058f,.0024f));
            }
            kit.Bake("Glass prints",knuckles);
            nearCall=LocalSound(sampler);
        }

        void TransferBeacon()
        {
            // From below, the overhang hides the chamber. Its indicator belongs
            // on the forward edge of the actual sample bank at 8.5 metres.
            var lamp=MeridianKit.Child(transfer,"Halden receiving lamp");
            lamp.localPosition=new Vector3(-3.42f,8.59f,bay.samples[1].localPosition.z);
            lamp.localRotation=Quaternion.LookRotation(HandoffEye-lamp.localPosition,Y);
            kit["ink"].Tube(-Z*.128f,Vector3.zero,.314f,.345f,40);
            kit["gold"].Arc(Vector3.zero,X*.325f,Y*.325f,.036f,0,360,48);
            kit["porcelain"].Arc(Z*.012f,X*.265f,Y*.265f,.014f,0,360,48);
            kit.Bake("Receiving bezel",lamp);
            echo=MeridianKit.Child(lamp,"Resonance");
            kit["sun"].Arc(Z*.045f,X*.241f,Y*.241f,.021f,0,360,48);
            kit.Bake("Echo rim",echo);
            emitter=MeridianKit.Child(lamp,"Response");
            kit["sun"].Orb(Z*.046f,new Vector3(.226f,.226f,.068f),32,18);
            kit["lamp"].Orb(Z*.093f,new Vector3(.15f,.15f,.058f),24,16);
            kit.Bake("Beacon",emitter);
            farCall=LocalSound(lamp);
        }

        void OpenHandoff()
        {
            if(!transfer)
            {
                transfer=MeridianKit.Child(kit.root,"Collection");
                TransferBench();
                TransferCup();
                TransferBeacon();
            }
            transfer.gameObject.SetActive(true);
            var person=bay.crew[Soo];
            restingSuit=person.Find("Flight suit").gameObject;
            suitVisible=restingSuit.activeSelf;
            // DeckCrew's standard suit is placed first on the selected actor.
            // Move just the new suit onto the insert. The scheduled scientist
            // retains her pose, bio source, props and entire animation clock.
            transferCrew=MeridianKit.Child(transfer,"Soo-jin on intake duty");
            carrierPose=new DeckCrew(bay,Soo,surface);
            person.GetChild(0).SetParent(transferCrew,false);
            restingSuit.SetActive(false);
            lastTransfer=-.001f;
        }

        void CloseHandoff()
        {
            if(carrierPose==null)return;
            if(restingSuit)restingSuit.SetActive(suitVisible);
            if(nearCall)nearCall.Stop();
            if(farCall)farCall.Stop();
            if(transfer)transfer.gameObject.SetActive(false);
            carrierPose.Dispose();
            carrierPose=null;
            if(transferCrew)
            {
                transferCrew.gameObject.SetActive(false);
                Destroy(transferCrew.gameObject);
            }
        }

        void ShowHandoff(float age)
        {
            if(carrierPose==null)OpenHandoff();
            if(age<=lastTransfer)return;
            float dt=Max(0,age-Max(0,lastTransfer));
            float take=Ease(1.24f,2.67f,age);
            float raise=Ease(3.07f,4.21f,age);
            float turn=Ease(4.15f,5.3f,age);
            float lower=Ease(4.48f,5.63f,age);
            float place=Ease(8.09f,8.96f,age);
            float withdraw=Ease(9.09f,9.37f,age);
            // Short acceleration and brake with a steady middle stride.
            const float ramp=.09f;
            float t=InverseLerp(4.56f,8.8f,age);
            float walk=(t<ramp?t*t/(2*ramp):t>1-ramp?1-ramp-(1-t)*(1-t)/(2*ramp):t-ramp*.5f)/(1-ramp);
            var first=new Vector3(2.71f,0,-9.08f);
            var end=new Vector3(-3.56f,0,-8.52f);
            var next=Vector3.Lerp(first,end,walk)+Z*(.22f*Sin(PI*walk));
            float distance=lastTransfer<0?0:Vector3.Distance(next,transferCrew.localPosition);
            float yaw=145+turn*(125+(5+7*Cos(PI*walk))*(1-place));
            transferCrew.SetLocalPositionAndRotation(next,Quaternion.Euler(0,yaw,0));
            carrierPose.Play(t>0 && t<1?"walk":"idle",dt,distance);
            var drop=FeedSeat;
            var lookAt=Vector3.Lerp(CupSeat,drop,Ease(4.1f,5.3f,age));
            lookAt=Vector3.Lerp(lookAt,echo.parent.localPosition,Ease(9.31f,10.3f,age));
            carrierPose.Attend(lookAt*U,false,dt);

            // The knuckles travel over the lid before closing. Carry the jar
            // outside the outline of the shoulder so the child stays in sight.
            var carry=Vector3.Lerp(new Vector3(.231f,1.38f,.419f),new Vector3(.543f,1.307f,.286f),lower);
            var centre=Vector3.Lerp(CupSeat,next+transferCrew.localRotation*carry,raise);
            centre=Vector3.Lerp(centre,drop,place);
            var q=Quaternion.Euler(0,yaw-180+Lerp(-16,35,lower)*(1-place),0);
            var aim=centre+Y*HandleHeight;
            aim+=transferCrew.localRotation*(new Vector3(0,.168f,-.152f)*Sin(PI*take)
                +new Vector3(.21f,.027f,-.216f)*withdraw+Y*(.066f*Sin(PI*withdraw)));
            float close=Ease(2.54f,2.98f,age)*(1-Ease(8.96f,9.16f,age));
            var held=carrierPose.GraspSampler(aim*U,q,take*(1-Ease(9.37f,9.99f,age)),close)/U;
            float latched=Ease(2.95f,3.07f,age)*(1-Ease(8.8f,8.96f,age));
            sampler.SetLocalPositionAndRotation(Vector3.Lerp(centre,held-Y*HandleHeight,latched),
                q*Quaternion.Euler(0,180,0));

            void Note(float onset,AudioSource source,float volume)
            {
                if(lastTransfer<onset && age>=onset && age-onset<.16f)
                {
                    source.pitch=1.31f;
                    source.PlayOneShot(bay.moments[11],volume);
                }
            }
            float Pair(float start,AudioSource source,float volume)
            {
                Note(start,source,volume);
                Note(start+.54f,source,volume);
                float a=age-start-.083f;
                return Exp(-a*a*51)+Exp(-(a-.54f)*(a-.54f)*51);
            }
            float call=Pair(1.54f,nearCall,.36f)+Pair(3.74f,nearCall,.41f);
            Note(10.28f,farCall,.48f);
            Note(10.88f,farCall,.57f);
            float answer=Exp(-Pow(age-10.363f,2)*51)+Exp(-Pow(age-10.963f,2)*51);
            float reach=Ease(.83f,1.53f,age)*(1-Ease(4.45f,5.64f,age));
            float breathe=1+.033f*Sin(5*age)+.16f*call;
            // The child keeps watching the player as the handle turns.
            var facing=Quaternion.Inverse(sampler.localRotation)*Quaternion.Euler(0,-51-29*turn,0);
            captive.localPosition=facing*new Vector3(.004f*Sin(age*3),-.012f+.016f*reach+.009f*call,-.022f*reach);
            captive.localRotation=facing*Quaternion.Euler(-7-8*call,8*Sin(2*age),-6*Sin(age*3.5f));
            captive.localScale=.0266f*new Vector3(1/Sqrt(breathe),breathe,1/Sqrt(breathe));
            float blink=Clamp01(1-Abs(Repeat(age,2.73f)-1.19f)*8);
            captiveEyes.localScale=new Vector3(1,1-.97f*blink,1);
            captiveSmile.localScale=new Vector3(1,1-2*Ease(2.86f,3.35f,age),1);
            knuckles.localPosition=captive.localPosition;
            knuckles.localRotation=facing;
            knuckles.localScale=new Vector3(1,1,reach*(1+.06f*call));
            knuckles.gameObject.SetActive(reach>.15f);
            emitter.localScale=Vector3.one*(.075f+.91f*answer);
            echo.localScale=Vector3.one*(1+1.02f*answer);
            echo.gameObject.SetActive(answer>.055f);
            lastTransfer=age;
        }
    }

    // Only the temporary intake actor uses this grip. The flight rig stores
    // absolute transforms, so each phalanx must follow its parent's new pivot.
    internal sealed partial class DeckCrew
    {
        sealed class SamplerHand
        {
            public readonly int wrist;
            public readonly Quaternion bindToPalm;
            public readonly Vector3 centre=new(.007f,-.026f,.13f);
            readonly (int joint,int parent,Quaternion folded)[] links=new (int,int,Quaternion)[19];

            public SamplerHand(DeckCrew crew)
            {
                var bind=crew.flight.rest;
                var bone=crew.ids;
                wrist=bone["hand_r"];
                var forward=bind[bone["middle_01_r"]]-bind[wrist];
                var across=bind[bone["pinky_01_r"]]-bind[bone["index_01_r"]];
                var palm=Quaternion.LookRotation(forward,Vector3.Cross(forward,across));
                bindToPalm=Quaternion.Inverse(palm);
                int n=0;
                // Absolute bends in the palm plane. The last direction is
                // measured from the last joint to the fingertip on the F mesh.
                void Finger(string name,Vector3 bends,float spread,Vector3 tip)
                {
                    int parent=wrist;
                    bool thumb=name=="thumb";
                    if(!thumb)
                    {
                        parent=bone[name+"_metacarpal_r"];
                        links[n++]=(parent,wrist,Quaternion.identity);
                    }
                    for(int k=0;k<3;k++)
                    {
                        int j=bone[name+"_0"+(k+1)+"_r"];
                        var axis=k==2?tip:bindToPalm*(bind[bone[name+"_0"+(k+2)+"_r"]]-bind[j]);
                        float a=bends[k]*Deg2Rad;
                        float x=thumb?(k==0?-.15f:k==1?.08f:.61f):Sin(spread*Deg2Rad);
                        var direction=new Vector3(x,-Sin(a),Cos(a));
                        var turn=Quaternion.FromToRotation(axis,direction);
                        links[n++]=(j,parent,palm*turn*bindToPalm);
                        parent=j;
                    }
                }
                Finger("index",new Vector3(43,124,202),-4,new Vector3(.479f,-.367f,.797f));
                Finger("middle",new Vector3(45,126,204),0,new Vector3(.661f,-.725f,.194f));
                Finger("ring",new Vector3(37,118,196),3,new Vector3(.412f,-.91f,-.046f));
                Finger("pinky",new Vector3(17,70,127),7,new Vector3(.5f,-.866f,-.012f));
                Finger("thumb",new Vector3(24,49,38),0,new Vector3(.001f,-.405f,.915f));
            }

            public void Pose(DeckCrew crew,Quaternion rotation,float amount,float close)
            {
                var bones=crew.bones;
                var bind=crew.flight.rest;
                var hand=bones[wrist];
                hand.localRotation=Quaternion.Slerp(hand.localRotation,rotation*bindToPalm,amount);
                foreach(var (j,parent,folded) in links)
                {
                    var p=bones[parent];
                    var at=p.localPosition+p.localRotation*(bind[j]-bind[parent]);
                    var q=hand.localRotation*Quaternion.Slerp(Quaternion.identity,folded,close);
                    bones[j].SetLocalPositionAndRotation(at,q);
                }
            }
        }

        SamplerHand intakeHand;
        public Vector3 GraspSampler(Vector3 bar,Quaternion turn,float amount,float close)
        {
            if(amount<=0)return bar;
            intakeHand??=new SamplerHand(this);
            var palm=Quaternion.Inverse(body.rotation)*turn*Quaternion.Euler(6,180,0);
            var offset=palm*intakeHand.centre;
            var wrist=bar-body.TransformVector(offset);
            ReachArm(wrist,amount,true,ref rightShoulder,ref rightForearm,new Vector3(.92f,-.57f,-.4f));
            intakeHand.Pose(this,palm,amount,close);
            return body.TransformPoint(bones[intakeHand.wrist].localPosition+offset);
        }
    }
}
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Preview-only two-controller player. The sole game inputs are hand
        // samples and a ray direction, BEFORE ReadXR decodes the buttons.
        // No call here places the gel, edits its inventory, opens a door,
        // calls Save/Load, advances station time or moves the camera.
        // Each trial is a fresh Android process. Only the game's ordinary
        // checkpoint slots cross the boundary between saving and Continue.
        bool campaignProbe,resumeProbe,sentContinue;
        int journey,loadedSequence;
        float loadedTime;
        Vector3 loadedRefuge,launchSite;
        float highest,apexSpan;
        bool airborne,descending,landed;
        bool journeyEnded,pipShot,sawPrelude,sawSling,sawLanding,sawThrust;
        bool sawLift,inSampler;
        int warmUp,journeyFrame,legFrame,stage,leg,heldFrames,shots;
        float largestStep;
        Vector3? flightAim,prior;
        const int Destination=15;

        void MissionLog(string label)=>Debug.Log($"[Campaign] route={journey} {label} frame={journeyFrame} stage={stage} t={elapsed:F2} p={Here:F3} normal={Normal:F2} clip={clip} reserve={Buffer-cold:F2} answers={answers} sling={sawSling} jet={sawThrust} max={largestStep:F3}");
        void FinishJourney(string reason,bool passed=false)
        {
            journeyEnded=true;
            MissionLog(reason);
            if(!passed)MissionPhoto(resumeProbe?"ResumeFailure":"Divergence"+journey);
            Debug.Log($"[Campaign] complete pass={passed} run={(resumeProbe?"Continue":journey==1?"Lift":"Jet")}");
        }
        void MissionPhoto(string name)
        {
            ScreenCapture.CaptureScreenshot("Campaign"+name+".png",ScreenCapture.StereoScreenCaptureMode.LeftEye);
            MissionLog("capture="+name);
        }
        void NextStage(int next)
        {
            stage=next;
            legFrame=0;
            MissionLog("advance");
        }

        void WorldStick(Vector3 direction)
        {
            var axis=Quaternion.Inverse(surfaceFrame)*direction;
            xrLeft.stick=Vector2.ClampMagnitude(new Vector2(axis.x,axis.z),1);
        }

        // Inverse ballistics supplies controller axes only. The ordinary
        // trigger, contact, launch and collision code decides the outcome.
        bool ApproachPoint(Vector3 to,float range=.038f,float apex=.16f,bool flat=false,bool plume=false)
        {
            xrLeft.grip=flat;
            if(flying){xrRight.primary=plume;return false;}
            if(shuttle || stickTime>0 || handlingDelay>0){handlingDelay--;return false;}
            var delta=to-Here;
            if(!plume && delta.magnitude<range)return true;
            if(flat && shape.flatten01<.8f)return false;
            float gravity=StationSling.Gravity(Payload,false);
            float duration=StationSling.FlightTime(delta.y,apex,gravity);
            var v=delta/duration+Y*(gravity*duration*.5f);
            if(plume)v=Z+Y*.4f;
            var along=Vector3.ProjectOnPlane(v,Normal);
            var slope=Vector3.Dot(v,Normal)/Mathf.Max(.0001f,along.magnitude);
            var power=v.magnitude/StationSling.Speed(1,Payload,chemistry.Coffee01);
            if(power>1.001f || slope<.023f || slope>8.6f || power<.045f)
            {
                FinishJourney($"unreachable draw to={to:F3} slope={slope:F3} power={power:F3}");
                return false;
            }
            if(armed && Mathf.Abs(tension-power)<.0005f)
            {
                if(++heldFrames<5)
                {
                    Drive();
                    if(heldFrames==3 && leg==19 && stage==0)MissionPhoto("Draw"+journey);
                    return false;
                }
                heldFrames=0;
                shots++;
                if(leg==19 && stage==0)
                {
                    launchSite=Here;
                    sawSling=Paired;
                }
                if(plume){Drive();xrRight.primary=true;}
                MissionLog($"release #{shots} leg={leg} target={to:F3} power={power:F3} slope={slope:F3}");
                handlingDelay=2;
                return false;
            }
            Drive();
            return false;
            void Drive()
            {
                flightAim=position+along.normalized*.36f*U;
                WorldStick(along.normalized*power);
                xrRight.stick.y=StationSling.Pitch(slope);
                xrLeft.trigger=xrRight.trigger=true;
            }
        }
        int handlingDelay;

        void TurnTo(Vector3 direction)
        {
            if(snapDegrees==0)
            {
                var d=Vector3.SignedAngle(surfaceFrame*Z,direction,Y);
                xrRight.stick.x=Mathf.Clamp(d*.066f,-1,1);
            }
            else if(!snapLatched)
            {
                var d=Vector3.SignedAngle(surfaceFrame*Z,direction,Y);
                if(Mathf.Abs(d)>snapDegrees*.51f)xrRight.stick.x=Mathf.Sign(d);
            }
        }

        // The jet fork lands on the nozzle apron, independent of the lift cycle.
        Vector3 LaunchTarget=>journey==1?new Vector3(-4.23f,.09f,-8.52f):VentPad+X*.23f;

        void Travel()
        {
            void Advance(){leg++;legFrame=0;MissionLog($"waypoint {leg}");}
            void Use(){if(!used)xrRight.secondary=true;}
            if(legFrame>2100){FinishJourney($"stalled at {leg}");return;}
            if(leg==0 && legFrame<35)
            {
                // No trigger, no movement even with the thumbstick hard over.
                xrLeft.stick=Vector2.up;
                return;
            }
            if(leg==0 && shots==0 && (Here-Berth).magnitude>.01f)
            {FinishJourney("stick drift");return;}
            if(leg==0 && legFrame==35)MissionPhoto("Garden"+journey);
            if(!pipShot && teaching && lesson.gameObject.activeInHierarchy &&
                Vector3.Dot((pip.position-view.transform.position).normalized,view.transform.forward)>.75f)
            {MissionPhoto("Pip"+journey);pipShot=true;}
            switch(leg)
            {
                case 0:
                    if(charge>0){Advance();break;}
                    if(ApproachPoint(Coil,.07f,.61f))Use();
                    break;
                case 1:
                    if(haveBrine){Advance();break;}
                    if(ApproachPoint(Brine,.08f,.55f))Use();
                    break;
                case 2:
                    if(gas){MissionLog("gas collected at plume");Advance();break;}
                    if(ApproachPoint(Thermal,.07f,journey==1?1.4f:.72f))Use();
                    break;
                case 3:
                    if(haveAster){Advance();break;}
                    if(!flying && Close(Aster,1.4f)){Use();break;}
                    ApproachPoint(Thermal,plume:true);
                    break;
                case 4:
                    if(ApproachPoint(Lock,.1f,.57f))Advance();
                    break;
                case 5:
                    if(opened){if(openingIris>=.99f)Advance();break;}
                    if(legFrame%10==1){xrLeft.trigger=echoStep==0;xrRight.trigger=echoStep>0;}
                    break;
                case 6:
                    if(brood){MissionPhoto("Nursery"+journey);Advance();break;}
                    if(ApproachPoint(Nursery,.12f,journey==1?1.14f:.68f))Use();
                    break;
                case 7:
                    // Wait in living cover for the exercise shift. Use the
                    // ordinary wait control, never edit the station clock.
                    if(elapsed<249){xrLeft.primary=true;break;}
                    if(shuttle){Advance();break;}
                    if(ApproachPoint(ReturnPort,.06f,.43f))Use();
                    break;
                case 8:
                    if(!shuttle && !GardenSide && tray>.99f)Advance();
                    break;
                case 9:
                    if(ApproachPoint(new Vector3(4.095f,0,-2.82f),.04f,.105f))Advance();
                    break;
                case 10:
                    if(clip && !flying){MissionPhoto("Sensor"+journey);Advance();break;}
                    ApproachPoint(new Vector3(4.05f,.9325f,-3.98f),.05f,.48f);
                    break;
                case 11:
                    if(ApproachPoint(new Vector3(5,0,4.68f),.04f,.84f)){MissionPhoto("Passage"+journey);Advance();}
                    break;
                case 12:
                    if(ApproachPoint(new Vector3(5,0,5.32f),.025f,.005f,true))Advance();
                    break;
                case 13:
                    if(answers==1){MissionPhoto("ScanB"+journey);Advance();break;}
                    if(ApproachPoint(new Vector3(5,.36f,7.48f),.04f,.32f))Use();
                    break;
                case 14:
                    if(elapsed<(journey==1?967:950)){xrLeft.primary=true;break;}
                    Advance();break;
                case 15:
                    if(ApproachPoint(new Vector3(5,0,5.32f),.035f,.21f))Advance();
                    break;
                case 16:
                    if(ApproachPoint(new Vector3(5,0,4.68f),.025f,.005f,true))Advance();
                    break;
                case 17:
                    if(ApproachPoint(castSite,.035f,.13f))Advance();
                    break;
                case 18:
                    TurnTo(LaunchTarget-castSite);
                    if(legFrame==78)MissionPhoto("Ground"+journey);
                    if(legFrame>88 && (journey!=1 || liftHeight<.01f))Advance();
                    break;
                case 19:
                    if(landed)
                    {
                        if(!primedClip || !(journey==1?Riding:AtVent))
                        {FinishJourney("missed launch target");return;}
                        NextStage(journey==1?1:4);
                        break;
                    }
                    ApproachPoint(LaunchTarget,.009f,1.46f);
                    break;
            }
        }

        void SaveAtReunion()
        {
            if(!pauseOpen){xrRight.menu=true;return;}
            if(pauseWait)return;
            if(pauseChoice==PauseAction.Resume && checkpoint!=null &&
                checkpoint.sequence>loadedSequence && checkpoint.reunited)
            {
                MissionLog($"saved sequence={checkpoint.sequence} refuge={checkpoint.refuge:F3}");
                FinishJourney("first rescue saved",true);
                return;
            }
            if(pauseChoice!=PauseAction.Save){xrRight.stick.y=-1;return;}
            xrRight.primary=true;
        }

        void ContinueFromDisk()
        {
            if(arriving)
            {
                if(comfortRelease)return;
                if(comfortPage!=ComfortPage.Closed){xrRight.trigger=true;return;}
                if(checkpoint==null || !checkpoint.reunited){FinishJourney("missing family save");return;}
                if(sentContinue)return; // a short tap, then release, selects Continue
                sentContinue=xrRight.trigger=true;
                loadedSequence=checkpoint.sequence;
                loadedTime=checkpoint.elapsed;
                loadedRefuge=checkpoint.refuge;
                return;
            }
            if(!sentContinue || !campaign || !littleJoins || !saved || !witnessed || answers!=3 ||
                !haveBrine || !haveAster || !brood || !opened || !clip || verdict!=5 ||
                Mathf.Abs(elapsed-loadedTime)>2.5f || Vector3.Distance(position,loadedRefuge)>.09f*U)
            {FinishJourney("restore mismatch");return;}
            if(++legFrame==14)MissionPhoto("Continue");
            if(legFrame<24)return;
            MissionLog($"restored sequence={loadedSequence} refuge={loadedRefuge:F3}");
            FinishJourney("family resumed",true);
        }

        void MeasureSling()
        {
            if(!sawSling || landed)return;
            float span=Vector3.ProjectOnPlane(Here-launchSite,Y).magnitude;
            if(!airborne && flying)
            {
                airborne=true;
                MissionLog($"takeoff v={velocity/U:F3} origin={launchSite:F3}");
                MissionPhoto("Release"+journey);
            }
            if(!airborne)return;
            if(Here.y>highest){highest=Here.y;apexSpan=span;}
            if(!descending && flying && velocity.y<0)
            {
                descending=true;
                MissionLog($"apex height={highest:F3} span={apexSpan:F3}");
                MissionPhoto("Apex"+journey);
            }
            if(flying)return;
            landed=true;
            MissionLog($"touchdown span={span:F3} peak={highest:F3} riding={Riding}");
            if(!descending || highest<Mathf.Max(Here.y,launchSite.y)+.8f || apexSpan<2 || span-apexSpan<2)
            {FinishJourney("incomplete ballistic arc");return;}
            MissionPhoto("Landing"+journey);
        }

        void CampaignInput()
        {
            xrLeft=xrRight=new XRHand{connected=true};
            flightAim=null;
            if(journeyEnded || !xrCentered || !view.stereoEnabled)return;
            if(++warmUp<45)return;
            if(warmUp>24000){FinishJourney("input timeout");return;}
            if(resumeProbe){ContinueFromDisk();return;}
            if(arriving)
            {
                if(!inPrelude && comfortRelease)return;
                if(!inPrelude && comfortPage!=ComfortPage.Closed)
                {
                    xrRight.trigger=true;
                    return;
                }
                if(!inPrelude){if(preludeArmed)xrLeft.stick.y=1;return;}
                if(!sawPrelude && preludeTime>=4)
                {
                    sawPrelude=true;
                    MissionPhoto(journey==1?"Venus":"Venus2");
                }
                xrLeft.grip=preludeTime>2 && preludeTime<4;
                xrRight.trigger=preludeTime>=9.25f && preludeTime<12;
                return;
            }
            if(preludeRelease)return;
            if(stage==17){SaveAtReunion();return;}
            if(journeyFrame==0)
            {
                if(!sawPrelude || answers!=0 || witnessed || littleJoins || clip || brood || haveBrine || haveAster || fuel!=0)
                {FinishJourney("not a fresh departure");return;}
                journeyFrame=41;
                MissionLog("leave Venus");
            }
            if(prior.HasValue)largestStep=Mathf.Max(largestStep,Vector3.Distance(prior.Value,Here));
            prior=Here;
            if(Expired || largestStep>.18f || protection>4 || legFrame>3700 && stage!=0)
            {FinishJourney($"lost continuous route carrier={carrier} protection={protection:F2} expired={Expired}");return;}
            if(carrier>=0)
            {
                if(!inSampler)MissionLog($"sample collected by={carrier} comparator={assay}");
                inSampler=true;
                return;
            }
            if(inSampler)
            {
                inSampler=false;
                MissionLog("sample delivered");
                if(assay && answers==3 && stage>=9 && stage<13)NextStage(12);
            }
            if(journeyFrame%480==0)MissionLog("travel");
            MeasureSling();
            if(journeyEnded)return;
            if(stage==0)Travel();
            else FlyCourse();
            journeyFrame++;
            legFrame++;
        }

        void FlyCourse()
        {
            var bottom=new Vector3(-4.23f,.09f,-8.52f);
            switch(stage)
            {
                case 1:
                    if(!Riding || (Here-bottom).sqrMagnitude>.10f*.10f){ApproachPoint(bottom);break;}
                    xrRight.secondary=true;
                    NextStage(2);
                    break;
                case 2:
                    TurnTo(Z);
                    if(legFrame==155)MissionPhoto("Lift");
                    if(liftHeight>8.4f && Riding){sawLift=true;NextStage(8);}
                    break;
                case 4:
                    if(ApproachPoint(LaunchTarget,.009f) && AtVent)
                    {
                        xrRight.secondary=true;
                        NextStage(5);
                    }
                    break;
                case 5:
                    if(legFrame<8)break;
                    if(fuel!=FuelCapacity){FinishJourney("no gas");return;}
                    xrRight.secondary=xrLeft.grip=true;
                    NextStage(6);
                    break;
                case 6:
                    if(legFrame==20)MissionPhoto("Jet");
                    if(legFrame==162)
                    {
                        sawThrust=flying && Here.y>8.5f && fuel==1;
                        WorldStick(-X);
                        xrRight.secondary=xrLeft.grip=true;
                        NextStage(7);
                    }
                    break;
                case 7:
                    if(!flying)
                    {
                        if(!sawThrust || Here.y<8.48f){FinishJourney("missed jet bank");return;}
                        NextStage(8);
                    }
                    break;
                case 8:
                    if(flying)break;
                    if(!Near(bay.samples[1],.72f)){ApproachPoint(new Vector3(-4.22f,8.5f,-7.54f));break;}
                    if(answers!=3){xrRight.secondary=legFrame%2==0;break;}
                    if(Here.y<8.48f || !(journey==1 ? sawLift : sawThrust)){FinishJourney("wrong R-12 path");return;}
                    MissionPhoto("R12Scan"+journey);
                    sawLanding=true;
                    NextStage(9);
                    break;
                case 9:
                    if(liftHeight<8.4f)break;
                    if(!ApproachPoint(upperStop) || !Riding)break;
                    if(used)break;
                    xrRight.secondary=true;
                    NextStage(10);
                    break;
                case 10:
                    TurnTo(Z);
                    if(liftHeight<.001f && Riding)NextStage(11);
                    break;
                case 11:
                    if(ApproachPoint(new Vector3(-4.225f,0,-6.96f)))NextStage(12);
                    break;
                case 12:
                    if(ApproachPoint(new Vector3(-3.86f,.024f,-6.96f)) && Near(bay.reader,.85f) && !used)
                    {
                        xrRight.secondary=true;
                        NextStage(13);
                    }
                    break;
                case 13:
                    TurnTo(X);
                    if(witnessed){NextStage(14);break;}
                    if(call<=0){xrRight.secondary=!used;break;}
                    if(!XRSinging)break;
                    if(legFrame%15==1){xrLeft.trigger=beat==0;xrRight.trigger=beat!=0;}
                    break;
                case 14:
                    if(!ByChild || used)break;
                    xrRight.secondary=true;
                    NextStage(Destination);
                    break;
                case Destination:
                    if(littleJoins){NextStage(16);break;}
                    if(!little.Receiving || legFrame%14!=1)break;
                    bool high=little.Index==0 || little.Index==2 && little.Phase==MeridianCall.Part.Answer;
                    xrLeft.trigger=!high;
                    xrRight.trigger=high;
                    break;
                case 16:
                    if(legFrame==61)MissionPhoto("Rescue"+journey);
                    if(legFrame<80)break;
                    bool pass=shots>=14 && sawPrelude && sawSling && sawLanding && saved && verdict==5 &&
                        littleJoins && haveBrine && haveAster && opened && brood && clip && primedClip && answers==3 && witnessed;
                    if(!pass){FinishJourney("missing milestone");return;}
                    if(journey==1)
                    {
                        loadedSequence=checkpoint?.sequence??0;
                        NextStage(17);
                    }
                    else FinishJourney("jet rescue",sawThrust && fuel==0);
                    break;
            }
        }
    }
}
#endif

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Pip demonstrates at arm's length, then points away. No guide is
        // attached to the camera, and the Guardian never supplies a bio field.
        MeshFilter lesson;
        Transform[] demonstration,choices;
        static readonly Vector3 castSite=new Vector3(4.19f,0,3.82f);
        static readonly Vector3 upperStop=new Vector3(-4.23f,8.5f,-8.52f);
        bool AtLaunchLane=>clip && answers==1 && !InGel && !Jammed && Here.x>3 && Here.z>2.8f && Here.z<5;
        bool teaching;
        float lessonRoll;

        void BuildLessons()
        {
            lesson=NewGlyph(pip,GuardianId,new Color(.62f,.98f,1));
            lesson.transform.localPosition=Y*.24f;
            lesson.transform.localScale=Vector3.one*.13f;
            lesson.gameObject.SetActive(false);
            demonstration=new Transform[5];
            for(int i=0;i<demonstration.Length;i++)
            {
                var bead=demonstration[i]=kit.Beacon(pip,"Gesture",false);
                bead.GetComponent<Renderer>().sharedMaterial=pingInk;
                bead.gameObject.SetActive(false);
            }
            choices=new Transform[3];
            for(int i=0;i<choices.Length;i++)
            {
                var badge=NewGlyph(bay.transform,"Transfer",i==0?Color.cyan:i==1?new Color(1,.72f,.18f):new Color(1,.39f,.15f));
                badge.sharedMesh=Glyph(i==0?Mark.Lift:i==1?Mark.Gum:Mark.Flame);
                var t=choices[i]=badge.transform;
                // Beyond the footprint, along the approach to the lift.
                var bearing=Vector3.ProjectOnPlane(upperStop-castSite,Y).normalized;
                t.localPosition=castSite+Y*.002f+bearing*.34f+Vector3.Cross(Y,bearing)*((i-1)*.105f);
                t.localRotation=Quaternion.Euler(90,0,0);
                t.localScale=Vector3.one*.055f;
                t.gameObject.SetActive(false);
            }
        }

        void TeachFlight(out Vector3 target)
        {
            target=Vector3.zero;
            teaching=campaign && !arriving && !Expired && !witnessed && !PipAlarm && !requested &&
                !listening && transit<=0 && !shuttle && carrier<0 && observerId<0 && !flying;
            bool launch=AtLaunchLane;
            for(int i=0;i<choices.Length;i++)choices[i].gameObject.SetActive(teaching && launch);
            if(!teaching)
            {
                lesson.gameObject.SetActive(false);
                foreach(var bead in demonstration)bead.gameObject.SetActive(false);
                return;
            }
            var next=NextLeg();
            var point=next.point;
            var mark=CompassMark(next.label);
            if(GardenSide && !gas && Close(Thermal,1.38f))mark=Mark.Air;
            if(launch && Close(castSite,.46f))
            {
                // Follow the lit badge with an arc in the direction of its
                // destination. All three options remain physically accessible.
                int path=(int)(elapsed*.44f)%3;
                for(int i=0;i<choices.Length;i++)
                    choices[i].localScale=Vector3.one*(i==path?.083f:.055f);
                point=path==0?upperStop:path==1?Wrapper:VentPad;
                mark=path==0?Mark.Lift:path==1?Mark.Gum:Mark.Flame;
            }
            if(answers==3 && Here.y>7){point=upperStop;mark=Mark.Lift;}
            if(AtVent){point=VentPad;mark=Mark.Flame;}
            bool pair=XRSinging;
            bool flat=mark==Mark.Flatten || (next.label=="B exit" && opening<.9f);
            bool arcGesture=!pair && !flat && !flying;
            float phase=Mathf.Repeat(elapsed*.44f,1);
            int note=(int)(phase*4);
            float lean=pair?(note==0?-1:note<3?1:0):Mathf.Sin(phase*Mathf.PI*2);
            var tangent=Vector3.ProjectOnPlane(point-Here,Y);
            var along=tangent.sqrMagnitude<.003f?Z:tangent.normalized;
            var side=Vector3.Cross(Y,along);
            var away=Here+along*Mathf.Clamp(tangent.magnitude,.46f,.88f);
            float rise=flat?.29f:arcGesture?.43f+.27f*Mathf.Sin(Mathf.PI*phase):.42f;
            float gesture=pair?.16f*lean:0;
            target=away+Y*(rise+gesture)+side*(pair?.17f*lean:.16f);
            target.y=Mathf.Clamp(target.y,.3f,GardenSide?17:11.5f);
            if(Quarantined(target))target=Here+Y*.46f;
            lessonRoll=reducedMotion?0:lean*(pair?28:13);
            bool show=Near(pip,3.4f);
            lesson.gameObject.SetActive(show);
            if(show)
            {
                lesson.sharedMesh=Glyph(pair?(note==0?Mark.Brine:Mark.Aster):mark);
                lesson.transform.position=pip.position+Y*(.24f*U);
                lesson.transform.rotation=view.transform.rotation;
            }
            for(int i=0;i<demonstration.Length;i++)
            {
                var bead=demonstration[i];
                bool lit=show && (!pair || i<3 && i<=note && note<3);
                bead.gameObject.SetActive(lit);
                if(!lit)continue;
                float f=(i+1)/5f;
                float y=flat?.025f:arcGesture?.08f+.18f*Mathf.Sin(f*Mathf.PI):pair?.21f+(i==0?-.08f:.08f):.115f;
                bead.position=pip.position+U*(along*(f*.56f)+Y*(y-rise));
                bead.rotation=Quaternion.Euler(70,0,0);
                bead.localScale=Vector3.one*(.016f+(Mathf.Abs(phase-f)<.17f?.013f:0));
            }
        }
    }
}
#endif

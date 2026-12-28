#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.Morphing;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        bool artProbe;
#if UNITY_ANDROID && !UNITY_EDITOR
        int artFrame;
        readonly string[] subjects={"Mara","Idris","Soo","Crew","Habitat","Garden","R12","Galley","Gel","Canopy","Nursery","Rack","Uniform","Profile","Culture","Comparator","Splat","Memory","Rest"};
        // Observer camera in an isolated preview process, separate from controller tests.
        void ProbeArt()
        {
            CalibrateXR();
            if(!xrCentered || !view.stereoEnabled || Time.frameCount<60 || artFrame>subjects.Length*24)return;
            int f=artFrame++,i=f/24;
            if(f==0)
            {
                comfortPage=ComfortPage.Closed;
                EnterStation(false);
                campaign=false;
            }
            if(i==subjects.Length)
            {
                bool ok=hardware.Count==36 && hardware["Fuel_Cell"].mesh.subMeshCount==2 &&
                    hardware.ContainsKey("Pip_Guardian") && hardware.ContainsKey("CleanerBot") &&
                    hardware.ContainsKey("Lecteur-de-retrait-orientable") && comparatorSurface && !bay.signal.GetComponent<Renderer>().enabled && bulkhead && ventSound && condensation.mainTexture &&
                    !xrText.gameObject.activeInHierarchy && !xrCard.gameObject.activeInHierarchy;
                for(int j=0;j<3;j++)ok&=poses[j].JointCount==80;
                foreach(var item in hardware.Values)
                {
                    ok&=item.mesh.subMeshCount==item.surfaces.Length;
                    foreach(var mat in item.surfaces)
                    {
                        if(mat.shader.name=="StationInvaders/SlideOptics")ok&=mat.renderQueue>3000;
                        else ok&=mat.GetTexture("_BaseMap") && mat.GetTexture("_MetallicGlossMap");
                    }
                }
                // Compare actual material references with the imported texture.
                // Merely finding the PNG in Resources cannot prove these links.
                var neutral=Resources.Load<Texture2D>(Fittings+"Uniform_Albedo");
                int bindings=0;
                string failed="";
                void CheckBinding(string id,int slot)
                {
                    if(neutral && hardware.TryGetValue(id,out var robot) && slot<robot.surfaces.Length &&
                        robot.surfaces[slot].GetTexture("_BaseMap")==neutral)
                        bindings++;
                    else failed+=$" {id}[{slot}]";
                }
                for(int slot=0;slot<7;slot++)CheckBinding("Pip_Guardian",slot);
                CheckBinding("CleanerBot",1);
                var floor=Resources.Load<Material>(Fittings+"DeckEnamel_Surface");
                ok&=bindings==8 && enamelPanels==6 && floor && floor.GetTexture("_BumpMap")
                    && floor.GetTexture("_MetallicGlossMap") && shape.lastReboundSpeed==0;
                Debug.Log($"[Art] complete pass={ok} rigs={poses[0].JointCount}/{poses[1].JointCount}/{poses[2].JointCount} meshes={hardware.Count} enamel={enamelPanels} rebound={shape.lastReboundSpeed:F3} robotMaps={bindings}/8"+(bindings==8?"":" unbound:"+failed));
                return;
            }
            Watch(null,.05f);
            MeridianTime(.05f);
            // The observer bypasses the normal locomotion loop. Refresh the
            // gel geometry at its actual position before the exterior view.
            if(i==8 || i>=16)
            {
                // Isolated optical fixture. Feed the normal impact solver
                // the measured vertical speed of a 1.46 m descent.
                if(f==16*24+17)
                    GlueViscoelasticSolver.RegisterImpact(ref shape,physics,
                        Mathf.Sqrt(2*StationSling.RimGravity*1.46f),StationSling.RimGravity);
                if(f>16*24+17)
                    GlueViscoelasticSolver.Step(ref shape,physics,1f/24,0);
                follow=1;
                left.tip=position+surfaceFrame*new Vector3(-.55f,.21f,0);
                right.tip=position+surfaceFrame*new Vector3(.55f,.21f,0);
                Deform();
            }
            XREye(0);
            void Pose(Vector3 eye,Vector3 target)
            {
                xrRoot.SetPositionAndRotation(eye*U,Quaternion.LookRotation(target-eye,Y));
                view.cullingMask=-1;
                skin.SetFloat("_Eye",0);
            }
            if(i<4)
            {
                int k=i%3;
                var head=poses[k].Head;
                var actor=bay.crew[k];
                var p=head.position/U;
                if(i<3)Pose(p+head.forward*.678f+Y*.07f+actor.right*.154f,p+head.forward*.068f-Y*.098f);
                else Pose(p+actor.forward*1.63f-actor.right*.64f-Y*.76f,p-Y*.68f);
            }
            else if(i==4)Pose(new Vector3(3.2f,1.14f,-8.67f),new Vector3(6,1.5f,-8.5f));
            else if(i==5)Pose(new Vector3(0,.89f,16.8f),new Vector3(3,1.6f,19.9f));
            else if(i==6)Pose(new Vector3(-3.85f,9.18f,-8.32f),new Vector3(-4.78f,9.03f,-6.38f));
            else if(i==7)Pose(new Vector3(-3.25f,1.1f,-1.4f),new Vector3(-4.2f,.99f,-.73f));
            else if(i==8 || i>=16)Pose(Here+new Vector3(.047f,.039f,.078f),Here+Y*.019f);
            else if(i==9)Pose(new Vector3(1.39f,.87f,18.29f),new Vector3(2.5f,1.39f,19));
            else if(i==10)Pose(new Vector3(1.02f,1.81f,41),new Vector3(-4.48f,3.66f,44.6f));
            else if(i==11)Pose(new Vector3(6.31f,1.04f,18.38f),new Vector3(8.93f,1.34f,19.72f));
            else if(i==15)
            {
                var plate=bay.reader.localPosition;
                Pose(plate+new Vector3(-.38f,.19f,-.51f),plate+Y*.04f);
            }
            else if(i==14)
            {
                var focusPoint=young[1,1].position/U;
                Pose(focusPoint+new Vector3(.23f,.06f,-.48f),focusPoint);
            }
            else
            {
                int k=i==12?Idris:Soo;
                var head=poses[k].Head;
                var p=head.position/U;
                if(i==12)Pose(p+head.forward*.95f+head.right*.35f-Y*.29f,p-Y*.46f);
                else Pose(p+head.forward*.31f-head.right*.37f+Y*.14f,p+head.forward*.05f);
            }
            if(f%24==0)nextBudget=0;
            ShadeDeck();
            MobileFrame();
            if(f%24==18)
            {
                if(i>=16)Debug.Log($"[Gel] {subjects[i]} compression={shape.impactCompression:F4} height={shape.heightRatio:F4} rebound={shape.lastReboundSpeed:F3}");
                ScreenCapture.CaptureScreenshot("Art"+subjects[i]+".png",ScreenCapture.StereoScreenCaptureMode.LeftEye);
            }
        }
#endif
    }
}
#endif

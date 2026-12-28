#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Keep the deck's existing collision and biological volumes. Roots,
        // irrigation heads and overhanging leaves share the same planter axis.
        void PlantBed(Vector3 p,float r,float height,int seed)
        {
            float turn=137.508f*seed;
            Vector3 root=p+Y*.412f;
            bool high=height>2.6f;
            bool close=p.y<.01f && Mathf.Abs(p.x)<5;
            bool fern=close || seed%3==1;
            var canopy=Fit(high?"Palm_Tree":fern?"Fern_Cluster":"Shrub",root,
                high?height:1.79f*r,turn);
            if(!high)canopy.localScale=Vector3.Scale(canopy.localScale,new Vector3(1,height*(fern?1.36f:.95f)/(r*1.79f),1));
            kit["ink"].Tube(root,root+Y*.018f,r*.96f,r*.93f,32);
            if(!close)return;
            for(int j=0;j<3;j++)
            {
                var ray=Quaternion.AngleAxis(turn+j*120,Y)*X;
                Vector3 at=root+ray*(r*.55f);
                Fit(j==1?"Fern_Cluster":"Flower_Bed",at,r*(j==1?.87f:1.15f),turn+120*j+84);
                var elbow=root+ray*(.93f*r);
                kit["copper"].Tube(elbow-Y*.13f,elbow+Y*.127f,.018f);
                kit["copper"].Tube(elbow+Y*.126f,elbow-ray*.09f+Y*.126f,.018f,.01f);
                kit["ice"].Orb(elbow-ray*.09f+Y*.113f,Vector3.one*.012f);
            }
            // Bent, recessed hoops support both the drip lines and grow light.
            for(int j=0;j<2;j++)
            {
                float a=turn+90+j*180;
                var side=Quaternion.AngleAxis(a,Y)*X;
                var start=root+r*side;
                var end=start+Y*(height+.18f);
                kit["steel"].Tube(start-Y*.29f,end,.024f,-1,10);
                kit["gold"].Tube(end-Y*.072f,end,.031f,-1,10);
            }
            var top=root+Y*(height+.18f);
            kit["steel"].Arc(top,r*X,r*Z,.033f,0,360,48);
            kit["lamp"].Arc(top-Y*.026f,r*X,r*Z,.011f,0,360,48);
            kit["copper"].Arc(root+Y*.063f,X*(r*.94f),Z*(r*.94f),.012f,0,360,40);
        }

        void FitConservatory()
        {
            // Grow-service bays along the outside of the promenade. The central
            // strafe, ascent plume and transfer car retain their full clearance.
            var ceramic=kit.Own(new Material(kit.Mat("steel")){
                mainTexture=Resources.Load<Texture2D>(Fittings+"subway"),color=new Color(.54f,.73f,.72f)});
            ceramic.SetFloat("_Smoothness",.32f);
            for(int i=0;i<3;i++)
            {
                int side=i==1?-1:1;
                Vector3 at=new Vector3(8.93f*side,0,19.72f+7.34f*i);
                Fit("Vertical_Grow_Rack",at,2.72f,-90*side);
                Fit("Battery_Bank",at+Z*1.42f,1.37f,-90*side);
                Fit("Hose_Reel",at-Z*1.22f,.84f,-68*side);
                var wall=new MeridianMesh();
                var edge=at+X*side*.49f;
                var a=edge-Z*2.21f*side;
                var b=edge+Z*2.21f*side;
                wall.Quad(a,b,b+Y*3.15f,a+Y*3.15f,2.8f,2);
                kit.Mount(bay.transform,"Irrigation lining",wall,ceramic);
                Fit("Liquid_Oxygen_Tank",at+X*side*1.94f,3.28f,90);
            }
            Fit("Waiting_Room_Chair",new Vector3(-6.32f,0,-2.03f),1.06f,90);
            Fit("Tripod_Work_Lamp",new Vector3(-5.84f,8.5f,-5.56f),1.12f,138);
            Fit("Vertical_Grow_Rack",new Vector3(-4.93f,0,20.12f),2.18f,124);
            Fit("Hose_Reel",new Vector3(-4.89f,0,19.12f),.62f,144);
        }
    }
}
#endif

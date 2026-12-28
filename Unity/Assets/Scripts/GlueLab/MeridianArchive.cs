#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;
namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        void Promenade()
        {
            // The public side of the archive faces north, toward the nursery.
            Vector3 p=new Vector3(-8.5f,2.16f,12.29f);
            Slab("gold",p-Z*.08f,new Vector3(7.68f,3.39f,.112f));
            Slab("ink",p-Z*.022f,new Vector3(7.56f,3.27f,.041f));
            var tex=Resources.Load<Texture2D>("Meridian/Arcadia");
            var mural=kit.Own(new Material(surface){mainTexture=tex,name="Arcadia"});
            mural.EnableKeyword("_EMISSION");
            mural.SetFloat("_Cull",0);mural.SetFloat("_Smoothness",.28f);
            mural.SetTexture("_EmissionMap",tex);
            mural.SetColor("_EmissionColor",Color.white*.71f);
            var image=new MeridianMesh();
            // The top quarter of the source poster contains a printed title.
            // Keep the landscape and mount its orbital plaque on the dark lintel.
            var x=X*3.7f;var y=Y*1.10f;
            var centre=p-Y*.47f;
            image.Quad(centre+x-y,centre-x-y,centre-x+y,centre+x+y,1,.70f);
            kit.Mount(kit.root,"Terminus • From a tent",image,mural);
            kit.Sign("MERIDIAN   /   VENUS   2049",p+Y*1.11f+Z*.01f,.42f,ivory,180);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 post=new Vector3(s*3.14f,0,12.32f);
                kit["gold"].Tube(post,post+Y*14,.12f);
                for(int k=0;k<17;k++)
                    kit["ink"].Tube(post+Y*(k*.8f),post+Y*(k*.8f+.09f),.146f);
                for(int i=0;i<17;i++)
                {
                    var h=new Vector3(s*(3.88f+i*.695f),4.6f,12.36f);
                    float top=3.23f+6.15f*Sin(.16f*(i+1));
                    kit["steel"].Tube(h,h+Y*top,.249f,-1,18);
                    kit["copper"].Tube(h+Y*.25f,h+Y*(top-.7f),.256f,-1,18);
                    kit["sun"].Tube(h+Y*(top-.39f),h+Y*(top-.281f),.26f);
                    kit["gold"].Tube(h,h+Y*.17f,.29f);
                }
                for(int i=0;i<8;i++)
                {
                    var h=new Vector3(s*(5+i),4.35f,12.75f);
                    kit["lamp"].Tube(h-X*.373f,h+X*.373f,.025f);
                }
            }
            kit.Bake("Heat exchanger");
            // Earth manifest vs. delivered stock. A single replacement made it aboard.
            for(int i=0;i<5;i++)
            {
                var a=new Vector3(4.45f+i*1.96f,0,12.42f);
                Slab("ink",a+1.71f*Y,new Vector3(1.86f,3.42f,.47f),true);
                for(int k=0;k<7;k++)
                {
                    var q=a+(.32f+k*.408f)*Y+Z*.249f;
                    Slab("steel",q,new Vector3(1.74f,.37f,.061f));
                    Slab("night",q+Z*.034f,new Vector3(.73f,.097f,.023f));
                    kit["gold"].Tube(q+Z*.071f-X*.26f,q+Z*.071f+X*.26f,.032f);
                    kit[i==2 && k==3?"mint":"bud"].Orb(q+Z*.049f+X*.68f,Vector3.one*.034f);
                }
            }
            kit.Sign("L O G I S T I C S     /     E A R T H    •    0 1",new Vector3(8.34f,3.77f,12.49f),.228f,ivory,180);
            kit.Bake("Inventory");
        }
    }
}
#endif

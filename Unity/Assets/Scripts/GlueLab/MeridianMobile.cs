#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Cull only rendering, never the schedule, collision, oxygen fields or the crew's work.
        Light[] fixtures;
        readonly List<DrawPart> trackedParts=new();
        readonly List<(MeridianBudgetDeck deck,Bounds bounds)> deckSections=new();
        bool centralView;
        int savedFittings,savedTrim,room=-1,nextPart,reportIn;
        long sharedClips;
        float nextChunk;
        Vector3 budgetEye;
        struct DrawPart
        {
            public Renderer render;
            public Mesh wallBatch;
            public MeridianBudgetDeck deck;
            public bool distance,hidden,occluded;
            public float foliageRange;
            public int triangles,slots;
#if MERIDIAN_ROUTE_QA
            public string costName;
#endif
        }

#if MERIDIAN_ROUTE_QA
        // Resolve names before LOD swaps. One group can contain multiple
        // visible instances, particularly the crew and modular hull.
        static string CostName(Renderer renderer,Mesh mesh)
        {
            string name=mesh.name;
            if(name is "alloy" or "walkway")name=renderer.transform.parent.name;
            if(name.StartsWith("SM_Env_Structure_Hull",System.StringComparison.Ordinal))return "Hull";
            if(name.StartsWith("SM_Sticky_Surfaces_Floor",System.StringComparison.Ordinal))return "Floor";
            if(name.StartsWith("Rib ",System.StringComparison.Ordinal))return "Atrium ribs";
            if(name.StartsWith("Bromeliads ",System.StringComparison.Ordinal))return "Nursery bromeliads";
            if(name.StartsWith("Conservatory bromeliads ",System.StringComparison.Ordinal))return "Conservatory bromeliads";
            if(name.StartsWith("Conservatory crowns ",System.StringComparison.Ordinal))return "Conservatory crowns";
            return name switch {
                "Suit 0"=>"Crew body", "Suit 1"=>"Crew jersey", "Suit 2"=>"Crew cargo",
                "Hanging gardens"=>"Nursery crowns", ""=>renderer.name, _=>name
            };
        }
        readonly Dictionary<string,int> costByName=new(128);
        readonly (string name,int count)[] costTop=new (string,int)[12];
        readonly System.Text.StringBuilder costLog=new(600);
        bool sampledDescent;
        float previousLift;
        void LogCosts(string area,int triangles)
        {
            int used=0;
            foreach(var entry in costByName)
            {
                int i=used;
                while(i>0 && costTop[i-1].count<entry.Value)
                {
                    if(i<costTop.Length)costTop[i]=costTop[i-1];
                    i--;
                }
                if(i==costTop.Length)continue;
                costTop[i]=(entry.Key,entry.Value);
                if(used<costTop.Length)used++;
            }
            // Keep the route collector's [Meridian] filter without creating
            // another room transition in the budget parser.
            costLog.Clear().Append("[Orbit costs] [Meridian] room=").Append(area)
                .Append(" n=").Append(routeTick).Append(" tris~").Append(triangles);
            int other=triangles;
            for(int i=0;i<used;i++)
            {
                costLog.Append(" | ").Append(costTop[i].name).Append('=').Append(costTop[i].count);
                other-=costTop[i].count;
            }
            Debug.Log(costLog.Append(" | other=").Append(other).ToString());
        }
#endif

        void PrepareBudget()
        {
            var sections=new MeridianBudgetDeck.Builder();
            savedFittings=MeridianBudget.GroupFittings(bay.transform,kit,sections);
            var vessel=bay.transform.Find("Pressurised habitat");
            sharedClips=gardenerPose.ReusedBytes;
            savedTrim=gardenerPose.SavedParts;
            foreach(var actor in poses)
            {
                sharedClips+=actor.ReusedBytes;
                savedTrim+=actor.SavedParts;
            }
            foreach(var r in bay.GetComponentsInChildren<Renderer>(true))
            {
                if(!r.enabled || r.transform.IsChildOf(berry))continue;
                Mesh mesh=r is SkinnedMeshRenderer skin?skin.sharedMesh:
                    r.TryGetComponent<MeshFilter>(out var filter)?filter.sharedMesh:null;
                if(!mesh)continue;
                int count=0;
                for(int j=0;j<mesh.subMeshCount;j++)count+=(int)mesh.GetIndexCount(j)/3;
                MeridianBudgetDeck section=null;
                if(vessel && r.transform.parent==vessel && r is MeshRenderer)
                {
                    bool[] oneSided=null;
                    if(mesh.name.StartsWith("SM_Env_Structure_Hull",System.StringComparison.Ordinal) &&
                        r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off &&
                        !r.HasPropertyBlock() && !r.isPartOfStaticBatch &&
                        r.transform.position==Vector3.zero && r.transform.rotation==Quaternion.identity &&
                        r.transform.lossyScale==Vector3.one*U)
                    {
                        var finishes=r.sharedMaterials;
                        oneSided=new bool[finishes.Length];
                        for(int j=0;j<finishes.Length;j++)
                        {
                            var mat=finishes[j];
                            oneSided[j]=mat && mat.shader.name=="Universal Render Pipeline/Lit" &&
                                mat.HasProperty("_Cull") && mat.GetFloat("_Cull")==2;
                        }
                    }
                    section=sections.Create(r.GetComponent<MeshFilter>(),kit,oneSided);
                    if(section!=null)deckSections.Add((section,r.bounds));
                }
                trackedParts.Add(new DrawPart{render=r,triangles=count,slots=mesh.subMeshCount,deck=section,
                    wallBatch=kit.WallBatch(mesh)?mesh:null,
                    foliageRange=mesh.name switch { "Fern_Cluster" or "Flower_Bed"=>8, "Shrub" or "Vertical_Grow_Rack"=>16, "Palm_Tree"=>30, _=>0 },
#if MERIDIAN_ROUTE_QA
                    costName=CostName(r,mesh),
#endif
                    distance=r is MeshRenderer && !IsSignal(r.transform) && !r.transform.IsChildOf(pip) && r.bounds.size.sqrMagnitude<1.6f*U*U});
            }
        }

        // Conservatively project the pressure opening onto the bounds far side.
        // Work in metres, include both eyes and margin for motion between updates.
        // The transparent vault and the world outside the walls are not occluders.
        static bool BehindWall(Vector3 eye,Bounds box)
        {
            const float door=12,halfWidth=2.97f,top=3.66f;
            float dz=eye.z-door;
            float distance=Mathf.Abs(dz);
            if(distance<.7f || eye.y>20 || Mathf.Abs(eye.x)>16)return false;
            Vector3 size=box.extents/U, p=box.center/U;
            float depth=(dz>0?door-p.z:p.z-door);
            float near=depth-size.z,far=depth+size.z;
            if(near<=.01f || Mathf.Abs(p.x)+size.x>16 || p.y+size.y>20)return false;
            float left=-halfWidth-eye.x,right=halfWidth-eye.x,high=top-eye.y;
            return (p.x+size.x+halfWidth)*distance < left*(left<0?far:near)
                || (p.x-size.x-halfWidth)*distance > right*(right>0?far:near)
                || (p.y-size.y-top)*distance > high*(high>0?far:near);
        }

        bool shortBudget;
        void VisibilityBudget(Vector3 eye,float now)
        {
            var metres=eye/U;
            kit.SelectWall(metres);
            bool central=MeridianBudgetDeck.CentralView(metres,centralView);
            bool filterHull=true;
#if MERIDIAN_ROUTE_QA
            if(crewProfile!=null)filterHull=crewProfile.FilterHull;
#endif
            // These sections are fixed to the vessel. Check cached world bounds
            // every frame so fast sled travel cannot leave a nearby floor coarse.
            foreach(var section in deckSections)
            {
                if(central!=centralView)section.deck.ViewThroughLock(central);
                section.deck.Select(eye,section.bounds,filterHull);
            }
            centralView=central;
            int location=arriving?0:eye.z<12*U?1:eye.z<34*U?2:3;
            bool all=location!=room || shortBudget!=ShortVision || (eye-budgetEye).sqrMagnitude>.32f*U*U;
            shortBudget=ShortVision;
            if(room!=location){room=location;reportIn=4;}
            if(!all && now<nextChunk)return;
            budgetEye=eye;
            nextChunk=now+.065f;
            // Spread the bounds queries over four shorter passes. Refresh immediately
            // at compartment changes, resets or unusually fast travel.
            for(int i=all?0:nextPart;i<trackedParts.Count;i+=all?1:4)
            {
                var part=trackedParts[i];
                var r=part.render;
                if(!r || !r.gameObject.activeInHierarchy)continue;
                var box=r.bounds;
                bool wall=BehindWall(metres,box);
                bool hide=wall;
                if(!hide && part.foliageRange>0)
                {
                    float reach=U*(part.foliageRange+(part.hidden?0:1));
                    hide=box.SqrDistance(eye)>reach*reach;
                }
                else if(!hide && part.distance)
                {
                    float size=box.size.magnitude;
                    float radius=shortBudget && size<.6f*U
                        ? Mathf.Max(4.8f*U,size*20)+(part.hidden?0:.4f*U)
                        : Mathf.Clamp(size*42,5.5f*U,25*U);
                    hide=(box.center-eye).sqrMagnitude>radius*radius;
                }
                if(hide==part.hidden && wall==part.occluded)continue;
                r.forceRenderingOff=hide;
                part.hidden=hide;
                part.occluded=wall;
                trackedParts[i]=part;
            }
            nextPart=(nextPart+1)%4;
        }

        void ReportBudget(bool descent=false)
        {
#if MERIDIAN_ROUTE_QA
            costByName.Clear();
            int fullCrew=0,drawnCrew=0,wallSaved=0;
#endif
            int walls=0,detail=0,visible=0,triangles=0,wallTriangles=0,reduced=0,sections=0,blocked=0;
            int middleFloors=0,middleSaved=0,railSaved=0,hullSaved=0;
            foreach(var item in trackedParts)
            {
                if(!item.render || !item.render.gameObject.activeInHierarchy)continue;
                int saved=item.deck?.Saved??0;
                int behindLock=item.deck?.LockSaved??0;
                int middle=item.deck?.MiddleSaved??0;
                int backfaces=item.deck?.Backfaces??0;
                int active=item.triangles-saved-behindLock-middle;
                if(item.wallBatch)active=(int)item.wallBatch.GetIndexCount(0)/3;
                if(backfaces>0)
                {
                    var drawn=item.render.GetComponent<MeshFilter>().sharedMesh;
                    active=0;
                    for(int slot=0;slot<drawn.subMeshCount;slot++)active+=(int)drawn.GetIndexCount(slot)/3;
                }
                var skin=item.render as SkinnedMeshRenderer;
                if(skin)
                {
                    var current=skin.sharedMesh;
                    active=0;
                    for(int slot=0;slot<current.subMeshCount;slot++)active+=(int)current.GetIndexCount(slot)/3;
                }
                if(item.occluded){walls+=item.slots;wallTriangles+=active;}
                else if(item.hidden)detail+=item.slots;
                else if(item.render.isVisible)
                {
                    visible+=item.slots;triangles+=active;blocked+=behindLock;
                    if(backfaces>0)hullSaved+=item.triangles-saved-active;
#if MERIDIAN_ROUTE_QA
                    if(item.wallBatch)wallSaved+=item.triangles-active;
                    if(skin && item.costName.StartsWith("Crew ",System.StringComparison.Ordinal))
                    {fullCrew+=item.triangles;drawnCrew+=active;}
                    costByName.TryGetValue(item.costName,out int previous);
                    costByName[item.costName]=previous+active;
#endif
                    if(saved>0){reduced+=saved;sections++;}
                    if(middle>0 && item.deck.Floor){middleSaved+=middle;middleFloors++;}
                    else railSaved+=middle;
                }
            }
            // Visibility is the renderer's previous-frame flag. Count one instance
            // per mesh, not per eye or shader pass. GPU capture remains authoritative.
            string area=room==0?"title":room==1?"Halden":room==2?"Meridian":"nursery";
#if MERIDIAN_ROUTE_QA
            LogCosts(descent?"Halden-lift":area,triangles);
            Debug.Log($"[Meridian] aperture room={(descent?"Halden-lift":area)} omitted={wallSaved}");
            Debug.Log($"[Meridian] hull room={(descent?"Halden-lift":area)} omitted={hullSaved}");
            Debug.Log($"[Meridian] crew budget room={(descent?"Halden-lift":area)} full={fullCrew} drawn={drawnCrew} saved={fullCrew-drawnCrew}");
            if(descent)return;
#endif
            visionSlots=visible;visionTris=triangles;
            Debug.Log($"[Meridian] budget room={area} visible mesh slots~{visible} tris~{triangles} "+
                $"wall excludes={walls}/{wallTriangles} distance slots={detail} merged lab={savedFittings} crew={savedTrim} reused payload={sharedClips} B "+
                $"distant sections={sections} saved tris~{reduced} lock excluded tris~{blocked} "+
                $"middle floors={middleFloors} saved floor tris~{middleSaved} saved fitting tris~{railSaved}");
        }
        float nextBudget,perfStart,worstFrame;
        int perfCount;
        bool loggedTitle;
        void MobileFrame()
        {
            float now=Time.realtimeSinceStartup;
            if(fixtures==null)
            {
                fixtures=bay.GetComponentsInChildren<Light>(true);
                PrepareBudget();
                perfStart=now;
                loggedTitle=arriving;
                Debug.Log($"[Meridian] arrival={arriving} stereo={view.stereoEnabled} eye={XRSettings.eyeTextureWidth}x{XRSettings.eyeTextureHeight} tracked={trackedParts.Count}");
            }
            if(loggedTitle && !arriving)
            {
                loggedTitle=false;
                Debug.Log($"[Meridian] departure {Here} solo={xrSolo} right={xrRight.connected} left={xrLeft.connected}");
            }
            if(++perfCount>3)worstFrame=Mathf.Max(worstFrame,Time.unscaledDeltaTime);
            if(now-perfStart>=10)
            {
                Debug.Log($"[Meridian] {perfCount/(now-perfStart):F1} fps, max frame {worstFrame*1000:F0} ms. XR {XRSettings.isDeviceActive} stereo={view.stereoEnabled} eye={XRSettings.eyeTextureWidth}x{XRSettings.eyeTextureHeight} at {Here} garden={GardenSide} time={elapsed:F1}.");
                perfCount=0;perfStart=now;worstFrame=0;
            }
            Vector3 eye=view.transform.position;
#if MERIDIAN_ROUTE_QA
            using(MeasurePhase(RoutePhase.Detail))
            if(crewProfile==null || !crewProfile.full)
#endif
            {
                foreach(var actor in poses)actor.SelectDetail(eye,distantCrew,ShortVision);
                gardenerPose.SelectDetail(eye,distantCrew,ShortVision);
                carrierPose?.SelectDetail(eye,distantCrew,ShortVision);
            }
#if MERIDIAN_ROUTE_QA
            using(MeasurePhase(RoutePhase.Visibility))
#endif
            VisibilityBudget(eye,now);
            if(reportIn>0 && --reportIn==0)ReportBudget();
#if MERIDIAN_ROUTE_QA
            if(!sampledDescent && room==1 && Riding && previousLift>4.2f && liftHeight<=4.2f)
            {
                sampledDescent=true;
                ReportBudget(true);
            }
            previousLift=liftHeight;
#endif
            if(now<nextBudget)return;
            nextBudget=now+.32f;
            float first=float.MaxValue,second=first;
            Light a=null,b=null;
            foreach(var lamp in fixtures)
            {
                if(!lamp || lamp.intensity<=0 || lamp.type!=LightType.Point || !lamp.gameObject.activeInHierarchy)continue;
                float d=(lamp.transform.position-eye).sqrMagnitude;
                if(d>lamp.range*lamp.range*2)continue;
                if(d<first){second=first;b=a;first=d;a=lamp;}
                else if(d<second){second=d;b=lamp;}
            }
            foreach(var lamp in fixtures)
                if(lamp && lamp.type==LightType.Point)lamp.enabled=lamp==a || lamp==b;
        }
    }
}
#endif

using UnityEngine;

namespace StationInvaders.Lab
{

    internal static class LabHabitat
    {
        public const float Units = 30;
        public const float HalfWidth = StationBay.Width*Units/2;
        public const float HalfDepth = StationBay.Length*Units/2;
        public const float Height = StationBay.Height*Units;
        static readonly Vector3 Center = Vector3.up*(Height*.5f);
        static readonly Vector3 Extent = new Vector3(HalfWidth,Height*.5f,HalfDepth);
        static readonly Bounds Room = new Bounds(Center,Extent*2);
        static readonly Bounds Garden=new Bounds(new Vector3(0,10,30)*Units,new Vector3(32,20,36)*Units);
        static readonly Bounds Neck=new Bounds(new Vector3(0,1.6f,12)*Units,new Vector3(5,3.2f,2)*Units);
        static readonly Bounds[] chambers={Room,Neck,Garden};
        static Bounds[] solids, local;
        // PhysX owns motion. Sample each oriented box once per update so
        // the gel, tentacles and crew use the same pose for all their queries.
        struct Surface
        {
            public BoxCollider box;
            public Rigidbody body;
            public Vector3 centre,half;
            public Quaternion inverse;
            public float radius;
            public Bounds bounds;
            public Vector3 Local(Vector3 p)=>inverse*(p-centre);
        }
        static Surface[] equipment=System.Array.Empty<Surface>();
        static int[] nearby;
        static int nearCount;

        public static void RegisterEquipment(BoxCollider[] boxes)
        {
            equipment=new Surface[boxes.Length];
            nearby=new int[boxes.Length];
            nearCount=0;
            for(int i=0;i<boxes.Length;i++)
            {
                var box=boxes[i];
                var half=Vector3.Scale(box.size,box.transform.lossyScale)*.5f;
                equipment[i]=new Surface{box=box,body=box.attachedRigidbody,half=half,
                    radius=half.magnitude,bounds=new Bounds(Vector3.zero,half*2)};
            }
            SyncEquipment();
        }

        public static void SyncEquipment()
        {
            for(int i=0;i<equipment.Length;i++)
            {
                ref var s=ref equipment[i];
                var t=s.box.transform;
                s.centre=t.TransformPoint(s.box.center);
                s.inverse=Quaternion.Inverse(t.rotation);
            }
        }

        static float SurfaceGap(in Surface s,Vector3 p)
        {
            return Box(s.Local(p),s.half,Mathf.Min(.15f,Mathf.Min(s.half.x,Mathf.Min(s.half.y,s.half.z))*.65f));
        }

        public static Rigidbody Touch(Vector3 p,float range)
        {
            Rigidbody found=null;
            foreach(var s in equipment)
            {
                if(!s.body || (p-s.centre).sqrMagnitude>(s.radius+range)*(s.radius+range))continue;
                float gap=Mathf.Abs(SurfaceGap(s,p));
                if(gap<range){range=gap;found=s.body;}
            }
            return found;
        }

        public static bool HitEquipment(Ray ray,ref float length)
        {
            bool hit=false;
            foreach(var s in equipment)
            {
                if((s.centre-ray.origin).sqrMagnitude>(length+s.radius)*(length+s.radius))continue;
                var localRay=new Ray(s.Local(ray.origin),s.inverse*ray.direction);
                if(s.bounds.IntersectRay(localRay,out float d) && d>.001f && d<length)
                {
                    length=d;
                    hit=true;
                }
            }
            return hit;
        }

        static BoxCollider iris;
        static int irisSlot;
        static int localCount;
        static Bounds shutter, seal, samplePod;
        static int doorIndex;
        public static void Refresh(StationBay bay)
        {
            Physics.SyncTransforms();
            if(iris)solids[irisSlot]=iris.bounds;
            solids[3] = bay.lift.GetComponent<BoxCollider>().bounds;
            solids[2] = bay.drawer.bounds;
            solids[1] = seal = bay.isolation.bounds;
        }
        public static bool Visible(Vector3 from,Vector3 to)
        {
            var r = new Ray(from,to-from);
            float length = Vector3.Distance(from,to);
            foreach(var b in solids)
                if (b.IntersectRay(r,out float hit) && hit < length-.4f) return false;
            length-=.4f;
            return !HitEquipment(r,ref length);
        }
        public static bool Passing { get; private set; }

        public static void Bind(StationBay bay)
        {
            Physics.SyncTransforms();
            var boxes = bay.GetComponentsInChildren<BoxCollider>();
            solids = new Bounds[boxes.Length];
            local = new Bounds[boxes.Length];
            int index = 4;
            iris=null;
            samplePod=default;
            foreach (var box in boxes)
            {
                if(box.bounds.Contains(bay.samples[1].position+Vector3.forward*(.25f*Units)) &&
                    box.bounds.size.y<Units)samplePod=box.bounds;
                if(box.name=="Harmonic seal"){iris=box;irisSlot=index;}
                if (box == bay.shutter) shutter = box.bounds;
                else if (box!=bay.drawer && box!=bay.isolation && box.transform!=bay.lift) solids[index++] = box.bounds;
            }
            solids[0] = shutter;
            Refresh(bay);
            Passing = false;
        }

        // The capsule can fill both eyes on a side landing. Bound the
        // tracking origin against its real housing, independently of thrust
        // speed and the last local set selected by the membrane mesher.
        public static Vector3 PodClearance(Vector3 eye,Vector3 foot)
        {
            const float minimum=.105f*Units;
            if(samplePod.size==Vector3.zero || samplePod.SqrDistance(eye)>=minimum*minimum)return Vector3.zero;
            Vector3 delta=eye-samplePod.ClosestPoint(eye);
            if(delta.sqrMagnitude>.00001f)return delta.normalized*(minimum-delta.magnitude);
            // A tracked head can cross the face between two samples.
            var outside=foot+(foot-samplePod.center).normalized*minimum;
            var ray=new Ray(outside,eye-outside);
            if(!samplePod.Contains(outside) && samplePod.IntersectRay(ray,out float hit))
                return ray.GetPoint(hit-minimum)-eye;
            // Inside a corner, choose the nearest exit and include the eye margin.
            var local=eye-samplePod.center;
            var exits=samplePod.extents-new Vector3(Mathf.Abs(local.x),Mathf.Abs(local.y),Mathf.Abs(local.z));
            int axis=exits.x<exits.y?0:1;
            if(exits.z<exits[axis])axis=2;
            var correction=Vector3.zero;
            correction[axis]=Mathf.Sign(local[axis])*(exits[axis]+minimum);
            return correction;
        }

        public static bool UnderDoor(Vector3 p, float extra)
        {
            doorIndex = p.z>0 ? 1 : 0;
            var shutter = solids[doorIndex];
            if(shutter.min.y>1) return false;
            Vector3 d = p-shutter.center;
            return Mathf.Abs(d.x) < shutter.extents.x && Mathf.Abs(d.z) < shutter.extents.z+extra
                && p.y < 1;
        }

        public static void SetPassage(Vector3 p, float flatten)
        {
            Passing = flatten > .62f && UnderDoor(p,4);
        }

        static float Box(Vector3 delta, Vector3 half, float radius)
        {
            float x = Mathf.Abs(delta.x)-half.x+radius;
            float y = Mathf.Abs(delta.y)-half.y+radius;
            float z = Mathf.Abs(delta.z)-half.z+radius;
            float inside = Mathf.Min(0,Mathf.Max(x,Mathf.Max(y,z)));
            return inside + new Vector3(Mathf.Max(x,0),Mathf.Max(y,0),Mathf.Max(z,0)).magnitude-radius;
        }

        static float RoomGap(Vector3 p)
        {
            float d=-Box(p-Center,Extent,.8f);
            if(p.z<HalfDepth-2*Units)return d;
            float main=-Box(p-Garden.center,Garden.extents,.8f);
            float neck=-Box(p-Neck.center,Neck.extents,.44f);
            return Mathf.Max(d,Mathf.Max(main,neck));
        }

        public static void SelectLocal(Vector3 center)
        {
            nearCount=0;
            for(int i=0;i<equipment.Length;i++)
            {
                float range=equipment[i].radius+8;
                if((equipment[i].centre-center).sqrMagnitude<range*range)nearby[nearCount++]=i;
            }
            localCount = 0;
            foreach (var b in solids)
                if (b.SqrDistance(center) < 64) local[localCount++] = b;
        }

        public static float Clearance(Vector3 p)
        {
            float gap = RoomGap(p);
            for(int i=0;i<nearCount;i++)gap=Mathf.Min(gap,SurfaceGap(equipment[nearby[i]],p));
            for (int i=0;i<localCount;i++)
                gap = Mathf.Min(gap,Box(p-local[i].center,local[i].extents,0));
            return gap;
        }

        static float Distance(Vector3 p)
        {
            float result = RoomGap(p);
            for (int i = 0; i < solids.Length; i++)
            {
                Bounds b = solids[i];
                if (Passing && i==doorIndex) continue;
                Vector3 delta = p-b.center, e = b.extents;
                float margin = Mathf.Max(1,result+.6f);
                if (Mathf.Abs(delta.y)>e.y+margin || Mathf.Abs(delta.x)>e.x+margin ||
                    Mathf.Abs(delta.z)>e.z+margin) continue;
                // A closed seal behaves as a climbable bulkhead until compressed.
                if (i<=1 && b.min.y<1) b.SetMinMax(new Vector3(b.min.x,-1,b.min.z),b.max);
                float radius = Mathf.Min(.38f,Mathf.Min(b.extents.x,Mathf.Min(b.extents.y,b.extents.z))*.8f);
                float gap = Box(p-b.center,b.extents,radius);
                float overlap = Mathf.Max(0,.54f-Mathf.Abs(result-gap));
                result = Mathf.Min(result,gap)-overlap*overlap/2.16f;
            }
            foreach(var s in equipment)
            {
                float reach=s.radius+Mathf.Max(.5f,result+.5f);
                if((p-s.centre).sqrMagnitude>reach*reach)continue;
                float gap=SurfaceGap(s,p);
                float blend=Mathf.Max(0,.24f-Mathf.Abs(result-gap));
                result=Mathf.Min(result,gap)-blend*blend/.96f;
            }
            return result;
        }

        public static Vector3 Normal(Vector3 p)
        {
            const float epsilon = .006f;
            Vector3 dx = Vector3.right*epsilon;
            Vector3 dy = Vector3.up*epsilon;
            Vector3 dz = Vector3.forward*epsilon;
            return new Vector3(Distance(p+dx)-Distance(p-dx),
                               Distance(p+dy)-Distance(p-dy),
                               Distance(p+dz)-Distance(p-dz)).normalized;
        }

        public static Vector3 Project(Vector3 p)
        {
            for (int i = 0; i < 5; i++)
            {
                float gap = Distance(p);
                if (Mathf.Abs(gap)<.0001f) break;
                p -= Normal(p)*gap;
            }
            return p;
        }

        public static void Advance(ref Vector3 p, ref Quaternion frame, Vector3 localStep)
        {
            // Parallel transport keeps held input tangent through every turn.
            int count = Mathf.Max(1,Mathf.CeilToInt(localStep.magnitude/.025f));
            for (int i = 0; i < count; i++)
            {
                p = Project(p + frame*(localStep/count));
                frame = Quaternion.FromToRotation(frame*Vector3.up,Normal(p))*frame;
            }
        }

        public static bool Impact(Vector3 start, Vector3 end, out Vector3 point)
        {
            // Use clearance to skip empty space. Retain the original maximum
            // sample spacing near contact so thin seals remain detectable.
            float length=Vector3.Distance(start,end);
            float step=.04f;
            for(float t=0;t<1;)
            {
                float lo=t;
                t=length<=step?1:Mathf.Min(1,t+step/length);
                float gap=Distance(Vector3.Lerp(start,end,t));
                if(gap>0){step=Mathf.Max(.04f,.75f*gap);continue;}
                float hi=t;
                for(int j=0;j<7;j++)
                {
                    float mid=(lo+hi)*.5f;
                    if(Distance(Vector3.Lerp(start,end,mid))>0)lo=mid;
                    else hi=mid;
                }
                point=Project(Vector3.Lerp(start,end,hi));
                return true;
            }
            point = end;
            return false;
        }


        public static Vector3 Aim(Ray ray)
        {
            // Merge the intervals of the three connected pressure volumes along this ray.
            const float length=90*Units;
            Ray reverse=new Ray(ray.GetPoint(length),-ray.direction);
            float distance=0;
            for(int pass=0;pass<3;pass++)foreach(var b in chambers)
            {
                if(!b.IntersectRay(ray,out float entry) || !b.IntersectRay(reverse,out float back))continue;
                if(entry>distance+4 && distance>0)continue;
                if(distance==0 && !b.Contains(ray.origin) && entry>6)continue;
                distance=Mathf.Max(distance,length-back);
            }
            if(distance==0)return Project((ray.origin.z<HalfDepth?Room:Garden).ClosestPoint(ray.GetPoint(5)));
            foreach (var bounds in solids)
                if (bounds.IntersectRay(ray,out float hit) && hit>.08f && hit<distance) distance=hit;
            if(HitEquipment(ray,ref distance))return ray.GetPoint(distance);
            return Project(ray.GetPoint(distance));
        }
    }
}

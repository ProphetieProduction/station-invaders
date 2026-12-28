#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Save one assembly per stable group, in construction order within
        // that group. Adding a cable link cannot shift the tray or tool.
        [System.Serializable]
        struct PropPose
        {
            public Vector3 position;
            public Quaternion rotation;
        }

        [System.Serializable]
        sealed class SavedProp
        {
            public PropPose[] bodies;
        }

        Rigidbody[][] assemblies;
        SavedProp[] propHomes;
        float nextPropCheck;

        void RememberProps()
        {
            int count=0;
            foreach(int group in propGroups)count=Mathf.Max(count,group+1);
            assemblies=new Rigidbody[count][];
            for(int group=0;group<count;group++)
            {
                var parts=new System.Collections.Generic.List<Rigidbody>();
                for(int i=0;i<props.Count;i++)
                    if(propGroups[i]==group)parts.Add(props[i]);
                assemblies[group]=parts.ToArray();
            }
            propHomes=CaptureProps();
        }

        SavedProp[] CaptureProps()
        {
            var snapshot=new SavedProp[assemblies.Length];
            for(int g=0;g<assemblies.Length;g++)
            {
                var parts=assemblies[g];
                var poses=new PropPose[parts.Length];
                for(int i=0;i<parts.Length;i++)
                    poses[i]=new PropPose {position=parts[i].position,rotation=parts[i].rotation};
                snapshot[g]=new SavedProp {bodies=poses};
            }
            return snapshot;
        }

        // Capture a new arrangement once it comes to rest. The existing
        // periodic save and explicit pause save also cover moving pieces.
        bool PropsSettledSince(Checkpoint saved)
        {
            if(elapsed<nextPropCheck)return false;
            nextPropCheck=elapsed+1;
            for(int g=0;g<assemblies.Length;g++)
            {
                if(saved.objects==null || g>=saved.objects.Length)return true;
                var poses=saved.objects[g]?.bodies;
                var parts=assemblies[g];
                if(poses==null || poses.Length!=parts.Length)return true;
                if(!System.Array.TrueForAll(parts,body=>body.IsSleeping()))continue;
                for(int i=0;i<parts.Length;i++)
                    if((poses[i].position-parts[i].position).sqrMagnitude>.000004f*U*U ||
                        Mathf.Abs(Quaternion.Dot(poses[i].rotation,parts[i].rotation))<.99996f)return true;
            }
            return false;
        }

        static bool InsideLab(Vector3 p)
        {
            // Test centres with a small seam tolerance, never the height of
            // the work surface. Lifted and suspended objects remain valid.
            const float margin=.1f*U;
            return Mathf.Abs(p.x)<=LabHabitat.HalfWidth+margin && Mathf.Abs(p.z)<=LabHabitat.HalfDepth+margin &&
                p.y>=-margin && p.y<=LabHabitat.Height+margin;
        }

        static bool ValidAssembly(Rigidbody[] parts,PropPose[] poses)
        {
            if(poses==null || poses.Length!=parts.Length)return false;
            foreach(var pose in poses)
                if(!InsideLab(pose.position) || !(Mathf.Abs(Quaternion.Dot(pose.rotation,pose.rotation)-1)<.001f))
                    return false;
            // Reject separated hinges and links before PhysX tries to close
            // an impossible gap with a large impulse on the first frame.
            for(int i=0;i<parts.Length;i++)
            {
                foreach(var joint in parts[i].GetComponents<Joint>())
                {
                    int j=System.Array.IndexOf(parts,joint.connectedBody);
                    if(j<0)continue;
                    Vector3 a=poses[i].position+poses[i].rotation*Vector3.Scale(joint.anchor,parts[i].transform.lossyScale);
                    Vector3 b=poses[j].position+poses[j].rotation*Vector3.Scale(joint.connectedAnchor,parts[j].transform.lossyScale);
                    if((a-b).sqrMagnitude>.04f*.04f*U*U)return false;
                }
            }
            return true;
        }

        void PlaceAssembly(int group,PropPose[] poses)
        {
            UnseatContact(group);
            var parts=assemblies[group];
            for(int i=0;i<parts.Length;i++)
            {
                var body=parts[i];
                body.transform.SetPositionAndRotation(poses[i].position,poses[i].rotation.normalized);
                if(body.isKinematic)continue;
                body.linearVelocity=body.angularVelocity=Vector3.zero;
                body.WakeUp();
            }
        }

        static void SyncPropPlacement()
        {
            // Refresh both worlds before the next grip or crew sight test.
            Physics.SyncTransforms();
            LabHabitat.SyncEquipment();
        }

        void RestoreProps(SavedProp[] saved)
        {
            ReleaseProps();
            for(int g=0;g<assemblies.Length;g++)
            {
                // Legacy v1 saves have no object state. Recover each invalid
                // assembly separately and keep the rest of the checkpoint.
                var poses=saved!=null && g<saved.Length?saved[g]?.bodies:null;
                PlaceAssembly(g,ValidAssembly(assemblies[g],poses)?poses:propHomes[g].bodies);
            }
            SyncPropPlacement();
            nextPropCheck=elapsed+1;
        }

        void ResetPropGroup(int group)
        {
            if((uint)group>=assemblies.Length)return;
            ReleaseProps();
            PlaceAssembly(group,propHomes[group].bodies);
            SyncPropPlacement();
            nextPropCheck=0;
        }

        void RecoverProps()
        {
            for(int g=0;g<assemblies.Length;g++)
                foreach(var body in assemblies[g])
                    if(!InsideLab(body.position))
                    {
                        ResetPropGroup(g);
                        break;
                    }
        }
    }
}
#endif

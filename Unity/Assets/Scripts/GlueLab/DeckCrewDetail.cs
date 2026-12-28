#if UNITY_EDITOR_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Embedded in the Android build scene. Each rig has two sets of
        // body, jersey and cargo meshes shared by all its actors.
        [SerializeField, HideInInspector] Mesh[] distantCrew;

#if UNITY_EDITOR
        public void BakeCrewDetail()
        {
            distantCrew=new Mesh[station.flights.Length*DeckCrew.MeshesPerRig];
            for(int rig=0;rig<station.flights.Length;rig++)
                DeckCrew.BakeDetail(station.flights[rig],distantCrew,rig*DeckCrew.MeshesPerRig);
        }
#endif
    }

    internal sealed partial class DeckCrew
    {
        internal const int MeshesPerRig=6;

#if UNITY_EDITOR
        internal static void BakeDetail(TextAsset source,Mesh[] output,int offset)
        {
            // Use the player's flight reader so weights and joint order cannot
            // drift from the live rig. Only the temporary meshes are simplified.
            var sample=new Flight(source);
            try
            {
                for(int part=0;part<3;part++)
                {
                    var mesh=sample.meshes[part];
                    int full=(int)mesh.GetIndexCount(0)/3;
                    UnityEditor.MeshLodUtility.GenerateMeshLods(mesh,2);
                    if(mesh.lodCount<3)throw new System.InvalidOperationException("Missing crew levels for "+source.name);
                    int previous=full;
                    for(int level=1;level<=2;level++)
                    {
                        var reduced=Compact(mesh,level);
                        int count=(int)reduced.GetIndexCount(0)/3;
                        if(count<=0 || count>=previous || reduced.boneWeights.Length!=reduced.vertexCount ||
                            reduced.bindposes.Length!=sample.rest.Length)
                            throw new System.InvalidOperationException("Invalid crew mesh "+reduced.name);
                        output[offset+3*(level-1)+part]=reduced;
                        previous=count;
                        Debug.Log($"[Crew detail] {source.name} {part} full={full} level={level} triangles={count}");
                    }
                }
            }
            finally
            {
                foreach(var mesh in sample.meshes)Object.DestroyImmediate(mesh);
            }
        }

        static Mesh Compact(Mesh source,int level)
        {
            // Unity stores all levels in one vertex buffer. Keep only the
            // referenced vertices so the GPU also skins fewer vertices.
            var indices=source.GetIndices(0,level,true);
            var map=new int[source.vertexCount];
            int count=0;
            foreach(int index in indices)
                if(map[index]==0)map[index]=++count;
            T[] Copy<T>(T[] values)
            {
                var result=new T[count];
                for(int i=0;i<map.Length;i++)
                    if(map[i]!=0)result[map[i]-1]=values[i];
                return result;
            }
            for(int i=0;i<indices.Length;i++)indices[i]=map[indices[i]]-1;
            return new Mesh {
                name=source.name+" LOD"+level, vertices=Copy(source.vertices),
                normals=Copy(source.normals), uv=Copy(source.uv), boneWeights=Copy(source.boneWeights),
                bindposes=source.bindposes, triangles=indices, bounds=source.bounds
            };
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        readonly SkinnedMeshRenderer[] skins=new SkinnedMeshRenderer[3];
        readonly int rigOffset;
        int detail;

        public void SelectDetail(Vector3 eye,Mesh[] meshes,bool shortVision)
        {
            if(!OnDeck || meshes==null || meshes.Length<rigOffset+MeshesPerRig)return;
            // One choice for both eyes and all three layers. Hysteresis keeps
            // small tracking movements from oscillating between levels.
            float metres=Vector3.Distance(eye,body.TransformPoint(Vector3.up))/LabHabitat.Units;
            float far=shortVision?5.8f:8f,near=shortVision?3.2f:4f;
            int next=metres>far-(detail==2?1:0)?2:metres>near-(detail==0?0:.6f)?1:0;
            if(next==detail)return;
            detail=next;
            for(int part=0;part<skins.Length;part++)
            {
                var skin=skins[part];
                skin.sharedMesh=detail==0?flight.meshes[part]:meshes[rigOffset+3*(detail-1)+part];
                skin.localBounds=new Bounds(Vector3.up,Vector3.one*3);
            }
#if MERIDIAN_ROUTE_QA
            Debug.Log($"[Meridian] crew detail {body.parent.name} level={detail} distance={metres:F2}");
#endif
        }
#endif
    }
}
#endif

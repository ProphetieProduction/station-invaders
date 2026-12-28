#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StationInvaders.Lab
{
    internal static class MeridianBudget
    {
        // The FlightDeck export is indexed in the local coordinates of the pressure
        // vessel. Only its fixed, in-place children are eligible. The shutter, trays,
        // sample latches and lift have moving parents and are never members.
        internal static int GroupFittings(Transform bay,MeridianKit kit,MeridianBudgetDeck.Builder sections)
        {
            Transform vessel=bay.Find("Pressurised habitat");
            if(!vessel)return 0;
            var cells=new List<MeshFilter>[12];
            var mats=new List<Material>();
            foreach(Transform t in vessel)
            {
                if(t.localPosition!=Vector3.zero || t.localRotation!=Quaternion.identity ||
                    t.localScale!=Vector3.one || !t.gameObject.activeInHierarchy ||
                    !t.TryGetComponent<MeshFilter>(out var filter))continue;
                Mesh mesh=filter.sharedMesh;
                if(!mesh || !mesh.isReadable || !mesh.HasVertexAttribute(VertexAttribute.Normal) ||
                    !mesh.HasVertexAttribute(VertexAttribute.TexCoord0))continue;
                var renderer=t.GetComponent<MeshRenderer>();
                if(!renderer || !renderer.enabled || renderer.HasPropertyBlock())continue;
                var box=mesh.bounds;
                // Keep the large hull and floor slices separately cullable. Tiny parts
                // still use the original distance thresholds and high-detail closeup.
                if(box.size.sqrMagnitude<1.6f || box.size.sqrMagnitude>=196)continue;
                renderer.GetSharedMaterials(mats);
                if(mats.Count!=mesh.subMeshCount)continue;
                var p=box.center;
                int key=(p.x< -2?0:p.x>2?8:4)+(p.z>0?1:0)+(p.y>3?2:0);
                (cells[key]??=new List<MeshFilter>()).Add(filter);
            }
            var points=new List<Vector3>();
            var normals=new List<Vector3>();
            var tangents=new List<Vector4>();
            var uv=new List<Vector2>();
            var sourcePoints=new List<Vector3>();
            var sourceTangents=new List<Vector4>();
            var sourceUV=new List<Vector2>();
            var sourceIndices=new List<int>();
            var finishes=new List<Material>();
            var railSlots=new List<int>();
            void Mount(Mesh mesh,List<Material> materials)
            {
                mesh.RecalculateBounds();
                var node=MeridianKit.Child(vessel,mesh.name);
                var filter=node.gameObject.AddComponent<MeshFilter>();
                filter.sharedMesh=mesh;
                sections.RegisterSector(filter,kit);
                mesh.UploadMeshData(true);
                node.gameObject.AddComponent<MeshRenderer>().SetSharedMaterials(materials);
            }
            var surfaces=new List<List<int>>();
            int saved=0;
            for(int cell=0;cell<cells.Length;cell++)
            {
                var fittings=cells[cell];
                if(fittings==null || fittings.Count<2)continue;
                int vertices=0;
                foreach(var f in fittings)vertices+=f.sharedMesh.vertexCount;
                if(vertices>65535)continue;
                if(points.Capacity<vertices)
                    points.Capacity=normals.Capacity=tangents.Capacity=uv.Capacity=vertices;
                points.Clear();normals.Clear();tangents.Clear();uv.Clear();finishes.Clear();
                foreach(var indices in surfaces)indices.Clear();
                int before=0;
                foreach(var f in fittings)
                {
                    var m=f.sharedMesh;
                    int offset=points.Count;
                    m.GetVertices(sourcePoints);points.AddRange(sourcePoints);
                    m.GetNormals(sourcePoints);normals.AddRange(sourcePoints);
                    m.GetUVs(0,sourceUV);uv.AddRange(sourceUV);
                    if(m.HasVertexAttribute(VertexAttribute.Tangent))
                    {
                        m.GetTangents(sourceTangents);tangents.AddRange(sourceTangents);
                    }
                    else for(int i=0;i<m.vertexCount;i++)tangents.Add(new Vector4(1,0,0,1));
                    f.GetComponent<MeshRenderer>().GetSharedMaterials(mats);
                    before+=mats.Count;
                    for(int j=0;j<mats.Count;j++)
                    {
                        int slot=finishes.IndexOf(mats[j]);
                        if(slot<0)
                        {
                            slot=finishes.Count;
                            finishes.Add(mats[j]);
                            if(slot==surfaces.Count)surfaces.Add(new List<int>());
                        }
                        var indices=surfaces[slot];
                        m.GetTriangles(sourceIndices,j);
                        foreach(int k in sourceIndices)indices.Add(offset+k);
                    }
                }
                if(before==finishes.Count)continue;
                var rails=sections.SplitRails(kit,points,normals,uv,tangents,surfaces,finishes.Count,railSlots);
                if(rails)
                {
                    mats.Clear();
                    foreach(int slot in railSlots)mats.Add(finishes[slot]);
                    Mount(rails,mats);
                    before-=mats.Count;
                    for(int j=finishes.Count-1;j>=0;j--)
                    {
                        if(surfaces[j].Count!=0)continue;
                        finishes.RemoveAt(j);
                        surfaces.RemoveAt(j);
                    }
                }
                var merged=kit.Own(new Mesh{name="FlightDeck sector "+cell});
                merged.SetVertices(points);merged.SetNormals(normals);
                merged.SetUVs(0,uv);merged.SetTangents(tangents);
                merged.subMeshCount=finishes.Count;
                for(int i=0;i<finishes.Count;i++)merged.SetTriangles(surfaces[i],i,false);
                Mount(merged,finishes);
                foreach(var f in fittings)f.GetComponent<MeshRenderer>().enabled=false;
                saved+=before-finishes.Count;
            }
            return saved;
        }

        // Boots, hair, headsets and insignia are rigid children. Keep the same material,
        // orientation, mesh normals and joint. The tablet is a separately operated prop.
        internal static int CombineUniform(Transform[] bones,Transform tablet,List<Object> owned)
        {
            int saved=0;
            var groups=new Dictionary<Material,List<MeshFilter>>();
            foreach(var bone in bones)
            {
                if(bone.childCount<2)continue;
                groups.Clear();
                foreach(Transform part in bone)
                {
                    if(part==tablet || !part.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh ||
                        !f.sharedMesh.isReadable || f.sharedMesh.subMeshCount!=1)continue;
                    var material=part.GetComponent<MeshRenderer>().sharedMaterial;
                    if(!groups.TryGetValue(material,out var pieces))groups.Add(material,pieces=new());
                    pieces.Add(f);
                }
                foreach(var group in groups)
                {
                    var pieces=group.Value;
                    if(pieces.Count<2)continue;
                    var parts=new CombineInstance[pieces.Count];
                    for(int i=0;i<parts.Length;i++)
                    {
                        Transform t=pieces[i].transform;
                        parts[i]=new CombineInstance {mesh=pieces[i].sharedMesh,
                            transform=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)};
                    }
                    var combined=new Mesh{name=bone.name+" trim"};
                    owned.Add(combined);
                    combined.CombineMeshes(parts,true,true);
                    if(combined.vertexCount==0)continue;
                    combined.UploadMeshData(true);
                    var node=MeridianKit.Child(bone,combined.name);
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh=combined;
                    node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
                    foreach(var piece in pieces)piece.GetComponent<MeshRenderer>().enabled=false;
                    saved+=pieces.Count-1;
                }
            }
            return saved;
        }
    }
}
#endif

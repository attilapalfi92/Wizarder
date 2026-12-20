using System.Collections.Generic;
using UnityEngine;

internal sealed partial class Marches
{
    // A single fallen log has over 100,000 triangles. Share a lighter copy
    // per prop type when the carved details fall below a few screen pixels.
    // Only the renderer changes. Collision, slicing, flying fragments and
    // reset still use the original mesh and the original object hierarchy.
    readonly Dictionary<Mesh,Mesh> distantProps=new();
    readonly Dictionary<Mesh,Mesh> distantRock=new();

    void DistantProp(GameObject obj)
    {
        int cells=obj.name switch
        {
            "Log"=>96, "Stump"=>46, "Sentinel"=>36,
            "Cask"=>20, "Lantern"=>26, "Ladder"=>72,
            "Crag" or "Shale"=>24, "Pail" or "Coffer" or "Marigold"=>30,
            _=>0
        };
        if(cells==0)return;
        var original=obj.GetComponent<MeshFilter>().sharedMesh;
        if(!distantProps.TryGetValue(original,out var geometry))
            distantProps[original]=geometry=MeshCut.RoadsideView(original,cells);
        if(!geometry)return;
        var near=obj.GetComponent<MeshRenderer>();
        MeshRenderer Detail(Mesh mesh)
        {
            var copy=new GameObject(mesh.name){layer=obj.layer};
            copy.transform.SetParent(obj.transform,false);
            return RenderPart(copy,mesh,near.sharedMaterial,true);
        }
        var far=Detail(geometry);
        var lod=obj.AddComponent<LODGroup>();
        var full=new LOD(cells*.0021f,new Renderer[]{near});
        if(obj.name is "Crag" or "Shale")
        {
            // These boulders share the uncapped physics layer. Use a
            // second silhouette below 15-20 pixels at native resolution.
            if(!distantRock.TryGetValue(original,out var small))
                distantRock[original]=small=MeshCut.RoadsideView(original,10);
            lod.SetLODs(new[]{full,new LOD(.0135f,new Renderer[]{far}),
                new LOD(.0011f,new Renderer[]{Detail(small)})});
        }
        else lod.SetLODs(new[]{full,new LOD(0,new Renderer[]{far})});
        lod.RecalculateBounds();
    }
}

internal static partial class MeshCut
{
    // Weld positions on a fine grid in model space. Leave the UVs, normals,
    // material tags and colours on each side of a seam independent.
    internal static Mesh RoadsideView(Mesh source,int cells)
    {
        var src=new Scratch();
        src.Load(source);
        var map=new Dictionary<Vector3Int,int>();
        var centres=new Vector3[src.p.Count];
        var count=new int[src.p.Count];
        var cell=new int[src.p.Count];
        var size=source.bounds.size;
        float scale=cells/Mathf.Max(size.x,Mathf.Max(size.y,size.z));
        for(int i=0;i<src.p.Count;i++)
        {
            var key=Vector3Int.RoundToInt(src.p[i]*scale);
            if(!map.TryGetValue(key,out int index))map[key]=index=map.Count;
            centres[index]+=src.p[i];
            count[index]++;
            cell[i]=index;
        }
        for(int i=0;i<map.Count;i++)centres[i]/=count[i];
        for(int i=0;i<src.p.Count;i++)src.p[i]=centres[cell[i]];
        var result=src.lower;
        for(int i=0;i<src.tris.Count;i+=3)
        {
            int a=src.tris[i],b=src.tris[i+1],c=src.tris[i+2];
            if(cell[a]==cell[b] || cell[b]==cell[c] || cell[a]==cell[c])continue;
            result.Triangle(result.Copy(src,a),result.Copy(src,b),result.Copy(src,c));
        }
        var mesh=result.Finish();
        if(!mesh)return null;
        mesh.name="Distant "+source.name;
        mesh.UploadMeshData(true);
        return mesh;
    }
}

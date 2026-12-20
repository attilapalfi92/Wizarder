using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    // The stonework layer is also used for physics, so a renderer-only
    // visibility change must never remove a bearing, target or collider.
    sealed class Cluster
    {
        internal Vector2 location;
        internal float distance;
        internal bool visible=true;
        internal readonly List<Renderer> pieces=new();
    }
    static readonly Dictionary<Vector3Int,Cluster> groups=new();
    // RegisterBed puts the collider on layer 11, so it no longer inherits
    // the camera's rock cull distances. Restore that range for the renderer
    // only, allowing for the entire tile and the 24 m GroundView interval.
    static void IndexBedrock(MeshRenderer mesh,float height)
    {
        if(height>8)return; // prominent stacks are part of the skyline
        var b=mesh.bounds;
        var p=new Vector2(b.center.x,b.center.z);
        int tier=height>5?5:4;
        var key=new Vector3Int(FloorToInt(p.x/48),tier,FloorToInt(p.y/48));
        if(!groups.TryGetValue(key,out var group))
        {
            groups.Add(key,group=new Cluster{location=new((key.x+.5f)*48,(key.z+.5f)*48)});
        }
        float extra=(p-group.location).magnitude+new Vector2(b.extents.x,b.extents.z).magnitude;
        group.distance=Max(group.distance,(tier==4?235:620)+24+extra);
        group.pieces.Add(mesh);
    }
    static void IndexScenery(Transform root)
    {
        const int cell=80;
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(r.gameObject.layer!=11)continue;
            var b=r.bounds;
            int category=b.size.sqrMagnitude switch {<160=>0,<690=>1,<2300=>2,_=>3};
            var key=new Vector3Int(FloorToInt(b.center.x/cell),category,FloorToInt(b.center.z/cell));
            if(!groups.TryGetValue(key,out var batch))
            {
                groups.Add(key,batch=new Cluster{
                    location=new((key.x+.5f)*cell,(key.z+.5f)*cell),
                    distance=category switch {0=>224,1=>385,2=>575,_=>895}});
            }
            batch.pieces.Add(r);
        }
    }
    static void ShowScenery(Vector2 eye)
    {
        foreach(var group in groups.Values)
        {
            float range=group.distance+(group.visible?36:0);
            bool show=(group.location-eye).sqrMagnitude<range*range;
            if(group.visible==show)continue;
            group.visible=show;
            foreach(var piece in group.pieces)if(piece)piece.forceRenderingOff=!show;
        }
    }
}

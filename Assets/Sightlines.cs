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

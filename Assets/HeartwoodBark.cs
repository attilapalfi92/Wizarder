using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// UV0 is a material tag or the time of a strike. MeshCut interpolates UV1
// across every new edge. Use that channel to carry the living bark's
// unwrapped surface instead of projecting a fresh pattern onto each facet.
internal sealed partial class Masonry
{
    List<Vector2> barkUV;
    internal void Furrow(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 inside,
        Color tint,int k,int count,float radius,float low,float high)
    {
        barkUV??=new();
        while(barkUV.Count<vertices.Count)barkUV.Add(Vector2.zero);
        float step=2*PI*radius/count;
        // Put the single wrapped edge on the back of the bole.
        float u=((k+count/2)%count)*step;
        barkUV.Add(new(u,low));barkUV.Add(new(u+step,low));
        barkUV.Add(new(u+step,high));barkUV.Add(new(u,high));
        Polygon(new[]{a,b,c,d},inside,tint,-8.17f);
    }
    internal void SetFurrows(Mesh mesh)
    {
        if(barkUV==null)return;
        while(barkUV.Count<vertices.Count)barkUV.Add(Vector2.zero);
        mesh.SetUVs(1,barkUV);
    }
}

using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// A cluster of small coloured lights costs one draw and casts no extra
// shadows. A cluster attached to a lintel goes dark if the lintel falls.
internal sealed class LanternGlass
{
    internal enum Kind { Halo, Flame, Moth, Lens, Signal, Brazier, Cinder }
    readonly List<Vector3> p=new();
    readonly List<Vector4> uv=new();
    readonly List<Color> tint=new();
    readonly List<int> tris=new();
    float padding;

    internal void Add(Vector3 centre,float radius,Color colour,Kind kind=Kind.Flame,float aspect=1)
    {
        int i=p.Count;
        colour.a=(float)kind;
        padding=Max(padding,radius*Max(1,aspect)+(kind==Kind.Cinder?2.8f:1));
        for(int j=0;j<4;j++)
        {
            p.Add(centre);
            uv.Add(new(j==1 || j==2?1:-1,j<2?-1:1,radius,radius*aspect));
            tint.Add(colour);
        }
        tris.Add(i);tris.Add(i+1);tris.Add(i+2);
        tris.Add(i);tris.Add(i+2);tris.Add(i+3);
    }

    internal void Attach(Material mat,Transform owner,int layer=15)
    {
        if(p.Count==0)return;
        var shape=new Mesh{name="Lamplight"};
        shape.SetVertices(p);shape.SetUVs(0,uv);shape.SetColors(tint);
        shape.SetTriangles(tris,0);
        var bounds=shape.bounds;
        bounds.Expand(padding*2);shape.bounds=bounds;
        var obj=new GameObject(shape.name){layer=layer};
        obj.transform.SetParent(owner,false);
        obj.AddComponent<MeshFilter>().sharedMesh=shape;
        var light=obj.AddComponent<MeshRenderer>();
        light.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        light.receiveShadows=false;
        light.sharedMaterial=mat;
    }
}

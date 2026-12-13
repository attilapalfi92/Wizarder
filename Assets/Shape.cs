using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// One material and one combined mesh per moving joint.
internal sealed class Shape
{
    readonly List<Vector3> v=new();
    readonly List<Color> c=new();
    readonly List<int> tri=new();
    public void Band(Color tint,int sides,float folds,params (float y,float x,float z,float back)[] rings)
    {
        int start=v.Count;
        for(int j=0;j<rings.Length;j++)
        {
            var ring=rings[j];
            for(int i=0;i<sides;i++)
            {
                float a=i*2*PI/sides;
                float s=1+folds*(.8f*Cos(a*14)+.32f*Cos(a*7));
                v.Add(new Vector3(ring.x*Cos(a)*s,ring.y,ring.z*Sin(a)*s+ring.back));
                c.Add(tint);
                if(j==0) continue;
                int b=start+(j-1)*sides+i,d=start+(j-1)*sides+(i+1)%sides;
                tri.AddRange(new[]{b,b+sides,d,d,b+sides,d+sides});
            }
        }
    }
    public void Spindle(Vector3 a,Vector3 b,float r,float tip,Color color,int sides=7)
    {
        var axis=(b-a).normalized;
        var side=Vector3.Cross(axis,Abs(axis.z)<.95f?Vector3.forward:Vector3.up).normalized;
        var up=Vector3.Cross(axis,side);
        for(int i=0;i<sides;i++)
        {
            float t=i*2*PI/sides;
            var d=side*Cos(t)+up*Sin(t);
            int n=v.Count;
            v.Add(a+r*d);v.Add(b+tip*d);c.Add(color);c.Add(color);
            int k=i==sides-1?n-2*i:n+2;
            tri.AddRange(new[]{n,k,n+1,n+1,k,k+1});
        }
    }
    public void Gem(Vector3 at,float size,Color color)
    {
        Spindle(at-Vector3.up*size,at,.001f,.59f*size,color,5);
        Spindle(at,at+Vector3.up*size,.59f*size,.001f,color,5);
    }
    public void Ball(Vector3 center,Vector3 radii,Color tint,int sides=14,Quaternion rotation=default)
    {
        if(rotation==default) rotation=Quaternion.identity;
        int start=v.Count,rows=Max(5,sides/2);
        for(int j=0;j<=rows;j++)
        {
            float b=PI*(j/(float)rows-.5f);
            for(int i=0;i<sides;i++)
            {
                float a=2*PI*i/sides;
                v.Add(center+rotation*Vector3.Scale(radii,new Vector3(Cos(b)*Cos(a),Sin(b),Cos(b)*Sin(a))));
                c.Add(tint);
                if(j==0) continue;
                int n=start+(j-1)*sides+i,k=start+(j-1)*sides+(i+1)%sides;
                tri.AddRange(new[]{n,n+sides,k,k,n+sides,k+sides});
            }
        }
    }

    public void Curve(Vector3 a,Vector3 b,Vector3 end,float width,float tip,Color tint,int steps=7,int sides=6)
    {
        Vector3 axis=(end-a).normalized;
        Vector3 refAxis=Vector3.Cross(axis,Abs(axis.y)<.94f?Vector3.up:Vector3.forward).normalized;
        int start=v.Count;
        for(int j=0;j<=steps;j++)
        {
            float t=(float)j/steps;
            Vector3 p=Vector3.Lerp(Vector3.Lerp(a,b,t),Vector3.Lerp(b,end,t),t);
            Vector3 tangent=Vector3.Lerp(b-a,end-b,t).normalized;
            Vector3 y=Vector3.Cross(tangent,refAxis).normalized;
            Vector3 x=Vector3.Cross(y,tangent);
            for(int k=0;k<sides;k++)
            {
                float u=2*PI*k/sides;
                v.Add(p+(x*Cos(u)+y*Sin(u))*Lerp(width,tip,t));
                c.Add(tint);
                if(j==0) continue;
                int h=start+(j-1)*sides+k,i=start+(j-1)*sides+(k+1)%sides;
                tri.AddRange(new[]{h,i,h+sides,i,i+sides,h+sides});
            }
        }
    }
    public void Ribbon(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color tint)
    {
        int n=v.Count;
        v.Add(a);v.Add(b);v.Add(d);v.Add(e);
        for(int k=0;k<4;k++)c.Add(tint);
        tri.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
    }
    public Transform Mount(Transform parent,Vector3 offset,Material mat,string id)
    {
        var go=new GameObject(id);
        go.transform.SetParent(parent,false);
        go.transform.localPosition=offset;
        var mesh=new Mesh{name=id};
        if(v.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(tri,0);
        mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return go.transform;
    }
}

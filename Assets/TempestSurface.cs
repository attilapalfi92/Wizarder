using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Continuous pairs of vertices share tangents and texture coordinates. This
// keeps the fine foam and pressure fronts joined when seen almost edge-on.
internal sealed class TempestSurface
{
    readonly Mesh mesh=new(){name="Water and air",indexFormat=IndexFormat.UInt32};
    readonly MeshRenderer renderer;
    readonly List<Vector3> points=new(8192),normals=new(8192),uv=new(8192);
    readonly List<Color> tint=new(8192);
    readonly List<int> triangles=new(24576);
    public TempestSurface()
    {
        var root=new GameObject("Water and air");
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        mesh.MarkDynamic();
        renderer=root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=new Material(Resources.Load<Shader>("TempestSurface"));
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.enabled=false;
    }

    public void Flush()
    {
        if(!renderer)return;
        renderer.enabled=points.Count>0;
        if(points.Count==0)return;
        mesh.Clear();
        mesh.SetVertices(points);mesh.SetNormals(normals);
        mesh.SetUVs(0,uv);mesh.SetColors(tint);
        mesh.SetTriangles(triangles,0);
        points.Clear();normals.Clear();uv.Clear();tint.Clear();triangles.Clear();
    }

    void Vertex(Vector3 p,Vector3 n,Vector3 tex,Color color)
    {
        points.Add(p);normals.Add(n);uv.Add(tex);tint.Add(color);
    }

    void Bridge(int i,int stride)
    {
        triangles.Add(i);triangles.Add(i-stride);triangles.Add(i+1);
        triangles.Add(i+1);triangles.Add(i-stride);triangles.Add(i+1-stride);
    }

    public void Skin(Vector3 at,Vector3 normal,float phase,float length,float foam,float opacity,int stride)
    {
        Vertex(at,normal,new(phase,length,0),new(foam,0,0,opacity));
        if(stride>0)Bridge(points.Count-2,stride);
    }

    public void Band(int step,Vector3 outer,Vector3 inner,float u,Color c,float opacity,int mode=1)
    {
        c.a=opacity;
        Vertex(outer,Vector3.up,new(-1,u,mode),c);
        Vertex(inner,Vector3.up,new(1,u,mode),c);
        if(step>0)Bridge(points.Count-2,2);
    }

    public void Fleck(Vector3 p,Vector3 x,Vector3 y,Color tint,float opacity,bool water)
    {
        int mode=water?2:3;
        Band(0,p-x-y,p+x-y,-1,tint,opacity,mode);
        Band(1,p-x+y,p+x+y,1,tint,opacity,mode);
    }
}

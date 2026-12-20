using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// One reusable draw for all luminous filaments, one depth-writing draw for ice.
// World-space vertices let old casts fade independently of the camera and caster.
internal sealed partial class SpellMesh
{
    readonly Mesh mesh=new Mesh();
    readonly MeshRenderer renderer;
    readonly List<Vector3> points,uv;
    readonly List<Color> colors;
    readonly List<int> indices;
    readonly Transform eye;

    public SpellMesh(string shader,Transform eye,bool softStrike=false,int vertices=4096,int triangles=2048)
    {
        this.eye=eye;
        points=new(vertices);uv=new(vertices);colors=new(vertices);
        indices=new(triangles*3);
        var o=new GameObject(shader);
        mesh.name=shader;
        // Several full-range wakes can coexist during rapid casts.
        mesh.indexFormat=IndexFormat.UInt32;
        mesh.MarkDynamic();
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        renderer=o.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=new Material(Resources.Load<Shader>(shader));
        if(softStrike)renderer.sharedMaterial.SetFloat("_SoftStrike",1);
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.enabled=false;
    }
    public void Flush()
    {
        // Scene shutdown can dispose the effect renderers before Courtyard.OnDisable.
        if(!renderer)return;
        renderer.enabled=points.Count!=0;
        if(points.Count==0)return;
        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);
        points.Clear();colors.Clear();uv.Clear();indices.Clear();
    }
    void Vertex(Vector3 p,Vector3 tex,Color color)
    {
        points.Add(p);uv.Add(tex);colors.Add(color);
    }
    // A complete row includes both UV seam vertices. Join it to the
    // preceding row using the same diagonal and winding as Patch.
    internal void GridVertex(Vector3 p,float u,float v,int mode,Color color,int stride)
    {
        int d=points.Count;
        Vertex(p,new(u,v,mode),color);
        if(u==0 || v==0)return;
        int a=d-stride-1;
        indices.Add(a);indices.Add(a+1);indices.Add(d-1);
        indices.Add(a+1);indices.Add(d);indices.Add(d-1);
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,float mode)
    {
        int i=points.Count;
        Vertex(a,new(-1,-1,mode),color);Vertex(b,new(1,-1,mode),color);
        Vertex(c,new(-1,1,mode),color);Vertex(d,new(1,1,mode),color);
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        indices.Add(i+1);indices.Add(i+3);indices.Add(i+2);
    }
    // Independent parameters at all four corners for folded wings, blade
    // faces and swept trails. UV.z selects a surface in the material.
    internal void Patch(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,
                        float u0,float u1,float v0,float v1,float mode)
    {
        int i=points.Count;
        Vertex(a,new(u0,v0,mode),color);Vertex(b,new(u1,v0,mode),color);
        Vertex(c,new(u0,v1,mode),color);Vertex(d,new(u1,v1,mode),color);
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        indices.Add(i+1);indices.Add(i+3);indices.Add(i+2);
    }
    public void Glow(Vector3 p,float radius,Color color,float stretch=1,bool vapor=false)
    {
        var x=eye.right*(radius*stretch);var y=eye.up*radius;
        Quad(p-x-y,p+x-y,p-x+y,p+x+y,color,vapor?2:1);
    }
    public void Line(Vector3 a,Vector3 b,float width,Color color,float taper=1)
    {
        var side=Vector3.Cross(b-a,eye.position-a).normalized*width;
        Quad(a-side,a+side,b-side*taper,b+side*taper,color,0);
    }
    // Keep each section perpendicular to its own viewing ray. A single
    // shared strip folds over itself at the acute corners of stepped bolts.
    public void Ribbon(Vector3[] path,int count,float width,Color color,float end)
    {
        var camera=eye.position;
        float Radius(int index)=>Min(width*Lerp(1,end,index/(count-1f)),
            (path[index]-camera).magnitude*.028f);
        float r=Radius(0);
        for(int j=1;j<count;j++)
        {
            var a=path[j-1];var b=path[j];
            float next=Radius(j);
            var side=Vector3.Cross(b-a,camera-a).normalized;
            Quad(a-side*r,a+side*r,b-side*next,b+side*next,color,0);
            r=next;
        }
    }
    void Face(Vector3 a,Vector3 b,Vector3 c,Color tint)
    {
        int k=points.Count;
        Vertex(a,Vector3.right,tint);Vertex(b,Vector3.up,tint);Vertex(c,Vector3.forward,tint);
        indices.Add(k);indices.Add(k+1);indices.Add(k+2);
    }
    public void Shard(Vector3 start,Vector3 tip,float radius,float roll,float energy)
    {
        var dir=tip-start;
        var axis=dir.normalized;
        var x=Vector3.Cross(axis,Abs(axis.y)<.92f?Vector3.up:Vector3.forward).normalized*radius;
        var y=Vector3.Cross(axis,x)*.82f;
        var tint=new Color(.25f,.84f,1,energy);
        Vector3 Edge(int j)
        {
            float a=roll+j*PI/3;
            return start+x*Cos(a)+y*Sin(a)+dir*(.29f+.066f*Sin(a*2));
        }
        var a=Edge(0);
        for(int i=1;i<=6;i++)
        {
            var b=Edge(i);
            Face(start,b,a,tint);Face(a,b,tip,tint);
            a=b;
        }
    }
}

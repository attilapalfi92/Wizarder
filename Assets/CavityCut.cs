using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The boundary of a cavity consists of the old exterior outside the
// cutting volume and the reversed new faces of the removed piece. A
// succession of two-way mesh splits would keep both copies of every
// intermediate cap, creating invisible partitions on the next strike.
internal static partial class MeshCut
{
    static Carver carver;
    internal static string ShellSizes()=>carver?.State()??"released";

    // Resolve the full clip and mesh upload path once during assembly.
    // Reuse the same three shells for the ordinary stones and facades.
    internal static void Prime(Mesh sample)
    {
        if(carver!=null)return;
        carver=new Carver();
        var face=new Plane(new Vector3(.21f,1,.37f),sample.bounds.center);
        carver.Prepare();
        var (chip,body)=carver.Cut(sample,new[]{face},1,1,Color.gray);
        if(chip)UnityEngine.Object.Destroy(chip);
        if(body)UnityEngine.Object.Destroy(body);
    }

    internal static (Mesh plug,Mesh standing) Excise(Mesh mesh,Plane[] planes,int count,float tag,Color core)
    {
        using var cutSample=FieldAllocations.In(FieldAllocations.Area.Carving);
        var tool=carver??=new();
        var pair=tool.Cut(mesh,planes,count,tag,core);
        if(tool.Oversized)carver=null;
        return pair;
    }

    sealed partial class Carver
    {
        enum Face:byte { Original,Kept,Inside }
        sealed class Shell
        {
            internal readonly List<Vector3> p=new(),n=new();
            internal readonly List<Color> colours=new();
            internal readonly List<Vector2> tags=new(),uv=new();
            internal readonly List<int> tris=new();
            internal readonly List<Face> kind=new();
            int[] map=Array.Empty<int>();

            internal void Prepare(int vertices)
            {
                map=new int[vertices];
                p.Capacity=n.Capacity=colours.Capacity=tags.Capacity=uv.Capacity=vertices;
                tris.Capacity=3*vertices;
                kind.Capacity=vertices;
            }
            internal void Clear()
            {
                p.Clear();n.Clear();colours.Clear();tags.Clear();uv.Clear();tris.Clear();kind.Clear();
            }
            internal void Load(Mesh mesh)
            {
                Clear();
                mesh.GetVertices(p);mesh.GetNormals(n);mesh.GetColors(colours);
                mesh.GetUVs(0,tags);mesh.GetUVs(1,uv);mesh.GetTriangles(tris,0);
            }
            internal void Remap(int length)
            {
                if(map.Length>=length){Array.Clear(map,0,length);return;}
                map=new int[NextPowerOfTwo(length)];
                // Usually most vertices survive a pass. Reserve the
                // parallel channels together to avoid copying each list
                // through every intermediate capacity on a large hit.
                if(p.Capacity<length)
                    p.Capacity=n.Capacity=colours.Capacity=tags.Capacity=uv.Capacity=map.Length;
            }
            internal Vertex Read(int i)=>new()
            {
                p=p[i],n=n[i],tag=tags.Count==0?default:tags[i],uv=uv.Count==0?default:uv[i],
                color=colours.Count==0?Color.white:colours[i]
            };
            internal int Add(Vertex v)
            {
                int index=p.Count;
                p.Add(v.p);n.Add(v.n);colours.Add(v.color);tags.Add(v.tag);uv.Add(v.uv);
                return index;
            }
            internal int Copy(Shell source,int index,bool reverse=false)
            {
                int id=map[index];
                if(id!=0)return id-1;
                var v=source.Read(index);
                if(reverse)v.n=-v.n;
                id=Add(v);
                map[index]=id+1;
                return id;
            }
            internal void Triangle(int a,int b,int c,Face face)
            {
                tris.Add(a);tris.Add(b);tris.Add(c);kind.Add(face);
            }
            internal void Quad(int[] ids,int count,Face face)
            {
                Triangle(ids[0],ids[1],ids[2],face);
                if(count==4)Triangle(ids[0],ids[2],ids[3],face);
            }
            internal Mesh Bake()
            {
                if(tris.Count<3)return null;
                var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetColors(colours);
                mesh.SetUVs(0,tags);mesh.SetUVs(1,uv);mesh.SetTriangles(tris,0);
                return mesh;
            }
        }

        Shell current=new(),next=new();
        readonly Shell retained=new();
        float[] distances=Array.Empty<float>();
        int[] masks=Array.Empty<int>();
        readonly int[] inside=new int[4],outside=new int[4];
        internal string State()
        {
            static string Size(Shell s)=>$"{s.p.Count}/{s.p.Capacity} vertices, {s.tris.Count}/{s.tris.Capacity} indices, {s.kind.Count}/{s.kind.Capacity} faces";
            return $"plug {Size(current)}, penultimate {Size(next)}, wall {Size(retained)}";
        }
        internal bool Oversized=>distances.Length>65536 || retained.p.Capacity>65536;

        internal void Prepare()
        {
            // A roadside crag has 5,691 vertices. A cut can introduce more
            // after the first plane. Allocate the channels together before
            // combat so mesh lists never double repeatedly in a single hit.
            const int common=8192;
            current.Prepare(common);
            next.Prepare(common);
            // The retained shell also receives the exposed interior.
            // On a crag the original 10k triangles survive almost intact.
            retained.Prepare(12288);
            distances=new float[common];masks=new int[common];
            joints.Capacity=links.Capacity=loop.Capacity=profile.Capacity=cluster.Capacity=512;
            shapes.Capacity=32;
        }

        internal (Mesh,Mesh) Cut(Mesh mesh,Plane[] planes,int count,float tag,Color grain)
        {
            current.Load(mesh);
            retained.Clear();
            int length=current.p.Count;
            if(masks.Length<length)masks=new int[NextPowerOfTwo(length)];
            // A triangle outside any separating plane survives intact.
            // It still participates in closing the temporary cut section.
            for(int i=0;i<length;i++)
            {
                int mask=0;
                var p=current.p[i];
                for(int j=0;j<count;j++)
                    if(planes[j].GetDistanceToPoint(p)>0)mask|=1<<j;
                masks[i]=mask;
            }
            retained.Remap(length);
            var source=current.tris;
            for(int i=0;i<source.Count;i+=3)
            {
                int a=source[i],b=source[i+1],c=source[i+2];
                bool whole=(masks[a]&masks[b]&masks[c])!=0;
                current.kind.Add(whole?Face.Kept:Face.Original);
                if(whole)retained.Triangle(retained.Copy(current,a),retained.Copy(current,b),
                    retained.Copy(current,c),Face.Original);
            }
            for(int i=0;i<count;i++)
            {
                Clip(planes[i],tag,grain);
                (current,next)=(next,current);
                if(current.tris.Count==0)return (null,null);
            }
            var plug=current.Bake();
            if(retained.tris.Count==0)return (plug,null);

            retained.Remap(current.p.Count);
            var ids=current.tris;
            for(int i=0;i<ids.Count;i+=3)
            {
                if(current.kind[i/3]!=Face.Inside)continue;
                retained.Triangle(retained.Copy(current,ids[i],true),retained.Copy(current,ids[i+2],true),
                    retained.Copy(current,ids[i+1],true),Face.Inside);
            }
            return (plug,retained.Bake());
        }

        void Clip(Plane plane,float tag,Color grain)
        {
            int length=current.p.Count;
            if(distances.Length<length)distances=new float[NextPowerOfTwo(length)];
            for(int i=0;i<length;i++)distances[i]=plane.GetDistanceToPoint(current.p[i]);
            next.Clear();
            next.Remap(length);retained.Remap(length);
            BeginSection();
            var ids=current.tris;
            for(int i=0;i<ids.Count;i+=3)
            {
                var face=current.kind[i/3];
                int a=ids[i],b=ids[i+1],c=ids[i+2];
                bool upper=distances[a]>0;
                if(upper==(distances[b]>0) && upper==(distances[c]>0))
                {
                    if(upper && face!=Face.Original)continue;
                    var target=upper?retained:next;
                    target.Triangle(target.Copy(current,a),target.Copy(current,b),target.Copy(current,c),face);
                    continue;
                }
                Vector3 start=default,finish=default;
                int ni=0,no=0;
                for(int j=0;j<3;j++)
                {
                    int u=ids[i+j],v=ids[i+(j+1)%3];
                    bool low=distances[u]<=0;
                    if(low)inside[ni++]=next.Copy(current,u);
                    else if(face==Face.Original)outside[no++]=retained.Copy(current,u);
                    if(low==(distances[v]<=0))continue;
                    // Always interpolate in the same direction so the
                    // shared edge is bit-identical on both triangles.
                    if(!low)(u,v)=(v,u);
                    var p=current.Read(u).Between(current.Read(v),distances[u]/(distances[u]-distances[v]));
                    inside[ni++]=next.Add(p);
                    if(face==Face.Original)outside[no++]=retained.Add(p);
                    if(low)finish=p.p;else start=p.p;
                }
                next.Quad(inside,ni,face);
                if(no>0)retained.Quad(outside,no,face);
                Seam(start,finish);
            }
            CloseSection(plane.normal,tag,grain);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

// Split indexed, textured meshes in object space. Keep the original UVs,
// material tags and shading normals on each side of the cut.
internal static class MeshCut
{
    // Partition only on triangle boundaries. The high group can move with a
    // severed trunk without being read back and rebuilt on a low strike.
    internal static (Mesh trunk,Mesh canopy) PartitionTree(Mesh mesh,float threshold)
    {
        var p=mesh.vertices;
        var n=mesh.normals;
        var tag=mesh.uv;
        var uv=mesh.uv2;
        var colors=mesh.colors;
        var tris=mesh.triangles;
        var lo=new Half(p.Length);
        var hi=new Half(p.Length);
        int Copy(Half side,int i)=>side.Add(new Vertex{p=p[i],n=n[i],tag=tag[i],uv=uv[i],color=colors[i]},i);
        for(int i=0;i<tris.Length;i+=3)
        {
            int a=tris[i],b=tris[i+1],c=tris[i+2];
            var side=p[a].y>threshold && p[b].y>threshold && p[c].y>threshold ? hi:lo;
            side.Triangle(Copy(side,a),Copy(side,b),Copy(side,c));
        }
        return (lo.Finish(),hi.Finish());
    }

    struct Vertex
    {
        public Vector3 p,n;
        public Vector2 tag,uv;
        public Color color;
        public Vertex Between(Vertex b,float t) => new Vertex {
            p=Vector3.Lerp(p,b.p,t), n=Vector3.Lerp(n,b.n,t).normalized,
            uv=Vector2.Lerp(uv,b.uv,t), tag=tag, color=Color.Lerp(color,b.color,t)
        };
    }

    sealed class Half
    {
        readonly List<Vector3> positions=new(), normals=new();
        readonly List<Vector2> tags=new(), uvs=new();
        readonly List<Color> colors=new();
        readonly List<int> indices=new();
        readonly int[] map;
        public Half(int count) { map=new int[count]; }

        public int Add(Vertex v,int source=-1)
        {
            if(source>=0 && map[source]!=0) return map[source]-1;
            int index=positions.Count;
            positions.Add(v.p); normals.Add(v.n); tags.Add(v.tag); uvs.Add(v.uv); colors.Add(v.color);
            if(source>=0) map[source]=index+1;
            return index;
        }
        public void Triangle(int a,int b,int c)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
        }
        public void Cap(Vector3 a,Vector3 b,Vector3 center,Vector3 normal)
        {
            var v=new Vertex {p=center,n=normal,color=Color.gray,tag=new Vector2(Time.time,0)};
            int i=Add(v);
            v.p=a; Add(v);
            v.p=b; Add(v);
            if(Vector3.Dot(Vector3.Cross(a-center,b-center),normal)>0) Triangle(i,i+1,i+2);
            else Triangle(i,i+2,i+1);
        }
        public Mesh Finish()
        {
            if(indices.Count<3) return null;
            var mesh=new Mesh {indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(positions); mesh.SetNormals(normals);
            mesh.SetUVs(0,tags); mesh.SetUVs(1,uvs); mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            return mesh;
        }
    }

    public static (Mesh lower,Mesh upper) Divide(Mesh mesh,Plane plane)
    {
        var p=mesh.vertices;
        var n=mesh.normals;
        var tag=mesh.uv;
        var uv=mesh.uv2;
        var colors=mesh.colors;
        var tris=mesh.triangles;
        var d=new float[p.Length];
        for(int j=0;j<p.Length;j++) d[j]=plane.GetDistanceToPoint(p[j]);
        Vertex Read(int j)=>new Vertex {p=p[j],n=n[j],tag=tag[j],uv=uv.Length==0?default:uv[j],color=colors[j]};
        var lower=new Half(p.Length);
        var upper=new Half(p.Length);
        var seams=new List<(Vector3 a,Vector3 b)>();
        int[] poly=new int[4];
        for(int i=0;i<tris.Length;i+=3)
        {
            int a=tris[i],b=tris[i+1],c=tris[i+2];
            if((d[a]>0)==(d[b]>0) && (d[b]>0)==(d[c]>0))
            {
                var side=d[a]>0?upper:lower;
                side.Triangle(side.Add(Read(a),a),side.Add(Read(b),b),side.Add(Read(c),c));
                continue;
            }
            for(int side=0;side<2;side++)
            {
                var half=side==0?lower:upper;
                int count=0;
                Vector3 start=default;
                bool first=true;
                for(int k=0;k<3;k++)
                {
                    int j=tris[i+k],next=tris[i+(k+1)%3];
                    if((d[j]>0)==(side==1)) poly[count++]=half.Add(Read(j),j);
                    if((d[j]>0)==(d[next]>0)) continue;
                    var v=Read(j).Between(Read(next),d[j]/(d[j]-d[next]));
                    poly[count++]=half.Add(v);
                    if(side==0)
                    {
                        if(first) start=v.p;
                        else if((start-v.p).sqrMagnitude>1e-12f) seams.Add((start,v.p));
                        first=false;
                    }
                }
                half.Triangle(poly[0],poly[1],poly[2]);
                if(count==4) half.Triangle(poly[0],poly[2],poly[3]);
            }
        }
        // Separate seam islands so that distant branches, handles and ribs
        // don't grow a solid web across the space between them.
        var links=new Dictionary<Vector3Int,List<int>>();
        void Link(Vector3 point,int index)
        {
            var key=Vector3Int.RoundToInt(point*5000);
            if(!links.TryGetValue(key,out var group)) links[key]=group=new List<int>();
            group.Add(index);
        }
        for(int i=0;i<seams.Count;i++){Link(seams[i].a,i);Link(seams[i].b,i);}
        var visited=new bool[seams.Count];
        var loop=new List<int>();
        void Visit(Vector3 v)
        {
            foreach(int j in links[Vector3Int.RoundToInt(v*5000)])
                if(!visited[j]) {visited[j]=true; loop.Add(j);}
        }
        for(int i=0;i<seams.Count;i++)
        {
            if(visited[i]) continue;
            loop.Clear(); Visit(seams[i].a);
            Vector3 center=default;
            for(int k=0;k<loop.Count;k++)
            {
                var edge=seams[loop[k]];
                Visit(edge.a); Visit(edge.b);
                center+=edge.a+edge.b;
            }
            center/=2*loop.Count;
            foreach(int j in loop)
            {
                var edge=seams[j];
                lower.Cap(edge.a,edge.b,center,plane.normal);
                upper.Cap(edge.a,edge.b,center,-plane.normal);
            }
        }
        return (lower.Finish(),upper.Finish());
    }
}

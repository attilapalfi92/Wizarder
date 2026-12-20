using System.Collections.Generic;
using UnityEngine;

// Split indexed, textured meshes in object space. Keep the original UVs,
// material tags and shading normals on each side of the cut.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
internal static partial class MeshCut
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
        int[] map;
        public Half(int count) { map=new int[count]; }
        public void Reset(int count)
        {
            positions.Clear(); normals.Clear(); tags.Clear(); uvs.Clear();
            colors.Clear(); indices.Clear();
            if(map.Length<count)map=new int[count];
            else System.Array.Clear(map,0,count);
        }
        public int Copy(Scratch src,int i)
        {
            int id=map[i];
            return id==0?Add(src.Read(i),i):id-1;
        }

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
        public void Cap(Vector3 a,Vector3 b,Vector3 center,Vector3 normal,float tag,Color tint)
        {
            var v=new Vertex {p=center,n=normal,color=tint,tag=new Vector2(tag,0)};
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

    // Cuts are synchronous on the main thread. Mesh.Set* copies the
    // completed data so the next cut can reuse the same staging buffers.
    sealed class Scratch
    {
        public readonly List<Vector3> p=new(),n=new();
        public readonly List<Vector2> tag=new(),uv=new();
        public readonly List<Color> colors=new();
        public readonly List<int> tris=new();
        public readonly Half lower=new(0),upper=new(0);
        public readonly List<(Vector3 a,Vector3 b)> seams=new();
        public float[] d=System.Array.Empty<float>();
        public readonly int[] polygon=new int[4];

        // Several faces can meet at a moulding. Put every incident
        // endpoint in one chain. A seam owns endpoints 2*i and 2*i+1.
        struct Endpoint
        {
            internal int joint,next,first;
        }
        readonly Dictionary<Vector3Int,int> joints=new();
        readonly List<int> loop=new();
        Endpoint[] ends=System.Array.Empty<Endpoint>();
        bool[] visited=System.Array.Empty<bool>();

        void Link(Vector3 p,int id)
        {
            var key=Vector3Int.RoundToInt(p*5000);
            if(!joints.TryGetValue(key,out int joint))
            {
                joint=id;
                joints.Add(key,joint);
                ends[joint].first=-1;
            }
            ends[id].joint=joint;
            ends[id].next=ends[joint].first;
            ends[joint].first=id;
        }

        void Visit(int id)
        {
            int joint=ends[id].joint;
            int at=ends[joint].first;
            ends[joint].first=-1;
            while(at>=0)
            {
                int index=at>>1;
                if(!visited[index])
                {
                    visited[index]=true;
                    loop.Add(index);
                }
                at=ends[at].next;
            }
        }

        internal void Seal(Vector3 normal,float tag,Color tint)
        {
            if(seams.Count==0)return;
            if(seams.Count>visited.Length)
            {
                int length=Mathf.NextPowerOfTwo(seams.Count);
                ends=new Endpoint[2*length];
                visited=new bool[length];
            }
            else System.Array.Clear(visited,0,seams.Count);
            // Prepend in reverse so centres use the original triangle order.
            joints.Clear();
            for(int i=seams.Count-1;i>=0;i--)
            {
                Link(seams[i].b,2*i+1);
                Link(seams[i].a,2*i);
            }
            for(int i=0;i<seams.Count;i++)
            {
                if(visited[i])continue;
                loop.Clear();
                Visit(2*i);
                Vector3 center=default;
                for(int k=0;k<loop.Count;k++)
                {
                    int index=loop[k];
                    var edge=seams[index];
                    Visit(2*index);
                    Visit(2*index+1);
                    center+=edge.a+edge.b;
                }
                center/=2*loop.Count;
                foreach(int j in loop)
                {
                    var edge=seams[j];
                    lower.Cap(edge.a,edge.b,center,normal,tag,tint);
                    upper.Cap(edge.a,edge.b,center,-normal,tag,tint);
                }
            }
        }

        public Vertex Read(int i)=>new Vertex {p=p[i],n=n[i],tag=tag.Count==0?default:tag[i],uv=uv.Count==0?default:uv[i],color=colors[i]};
        public void Load(Mesh mesh)
        {
            mesh.GetVertices(p); mesh.GetNormals(n);
            mesh.GetUVs(0,tag); mesh.GetUVs(1,uv);
            mesh.GetColors(colors); mesh.GetTriangles(tris,0);
            if(d.Length<p.Count)d=new float[p.Count];
            lower.Reset(p.Count); upper.Reset(p.Count); seams.Clear();
        }
    }
    static Scratch scratch;

    public static (Mesh lower,Mesh upper) Divide(Mesh mesh,Plane plane,float? surface=null,Color? cutColor=null)
    {
        using var cutSample=FieldAllocations.In(FieldAllocations.Area.Splitting);
        // Do not retain buffers for rare high cuts through whole canopies.
        var src=mesh.vertexCount>65536?new Scratch():(scratch??=new Scratch());
        src.Load(mesh);
        var d=src.d;
        for(int j=0;j<src.p.Count;j++)d[j]=plane.GetDistanceToPoint(src.p[j]);
        var lower=src.lower;
        var upper=src.upper;
        var seams=src.seams;
        var tris=src.tris;
        var poly=src.polygon;
        for(int i=0;i<tris.Count;i+=3)
        {
            int a=tris[i],b=tris[i+1],c=tris[i+2];
            if((d[a]>0)==(d[b]>0) && (d[b]>0)==(d[c]>0))
            {
                var side=d[a]>0?upper:lower;
                side.Triangle(side.Copy(src,a),side.Copy(src,b),side.Copy(src,c));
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
                    if((d[j]>0)==(side==1)) poly[count++]=half.Copy(src,j);
                    if((d[j]>0)==(d[next]>0)) continue;
                    var v=src.Read(j).Between(src.Read(next),d[j]/(d[j]-d[next]));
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
        src.Seal(plane.normal,surface??Time.time,cutColor??Color.gray);
        return (lower.Finish(),upper.Finish());
    }
}

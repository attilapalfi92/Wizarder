using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Structures
{
    // PhysX cannot give ClosestPoint on a concave mesh. An arch or a
    // fresh breach can contain several metres of air inside its bounds.
    // Keep only recently struck geometry, with a separate slot for an
    // unusually detailed carving. No work is scheduled during travel.
    const int MaxOrdinary=8192,RegularSlots=12;
    readonly Facets[] recent=new Facets[RegularSlots+1];
    Facets winter;
    int replace;

    void ClearContacts()
    {
        foreach(var item in recent)if(item!=null)item.source=null;
        if(winter!=null)winter.source=null;
        replace=0;
    }
    internal int ContactBytes
    {
        get
        {
            int bytes=winter?.Bytes??0;
            foreach(var item in recent)if(item!=null)bytes+=item.Bytes;
            return bytes;
        }
    }

    sealed class Facets
    {
        // A batch is typically two dressed blocks or a few arch stones.
        const int Batch=24*3;
        internal Mesh source;
        internal Matrix4x4 pose;
        readonly List<Vector3> points=new();
        readonly List<int> faces=new();
        readonly List<Bounds> spans=new();
        internal int Bytes=>points.Capacity*12+faces.Capacity*4+spans.Capacity*24;

        internal void Read(Mesh mesh,Matrix4x4 frame)
        {
            pose=frame;source=mesh;
            mesh.GetVertices(points);mesh.GetTriangles(faces,0);
            // Work in metres. Gallery copies, tilted stair flights and
            // anisotropically scaled piers can share the same source.
            for(int i=0;i<points.Count;i++)points[i]=frame.MultiplyPoint3x4(points[i]);
            spans.Clear();
            for(int first=0;first<faces.Count;first+=Batch)
            {
                int end=Min(first+Batch,faces.Count);
                var box=new Bounds(points[faces[first]],Vector3.zero);
                for(int k=first+1;k<end;k++)box.Encapsulate(points[faces[k]]);
                spans.Add(box);
            }
        }

        internal void Probe(ref Wavefront wave)
        {
            for(int i=0;i<spans.Count;i++)
            {
                var box=spans[i];
                if(box.SqrDistance(wave.Axis(box.center))>=wave.squared)continue;
                int first=i*Batch,end=Min(first+Batch,faces.Count);
                for(int j=first;j<end;j+=3)
                {
                    wave.Visit(points[faces[j]],points[faces[j+1]],points[faces[j+2]]);
                    if(wave.squared<.00000001f)return;
                }
            }
        }

        // Sample only intact, downward-facing soles. The bearing surface
        // of an arcade is its piers, not the road or an overhead lintel.
        internal void Bases(float limit,List<Vector3> sites,Dictionary<Vector2Int,int> occupied)
        {
            occupied.Clear();
            float sign=pose.determinant<0?-1:1;
            for(int i=0;i<spans.Count;i++)
            {
                if(spans[i].min.y>limit)continue;
                int first=i*Batch,end=Min(first+Batch,faces.Count);
                for(int j=first;j<end;j+=3)
                {
                    Sole(points[faces[j]],points[faces[j+1]],points[faces[j+2]],sign,limit,sites,occupied);
                }
            }
        }
    }

    readonly Dictionary<Vector2Int,int> soleCells=new();
    internal void SampleBases(MeshCollider shape,float ceiling,List<Vector3> sites)=>
        Geometry(shape)?.Bases(ceiling,sites,soleCells);

    // Deposits are packed in world coordinates. The batch may already
    // have lost stones, so use each remaining seam's original face span.
    internal void SampleSeam(Section bank,Seam rock,float ceiling,List<Vector3> sites)
    {
        ReadBed(bank,false);
        soleCells.Clear();
        for(int j=rock.first,end=j+rock.length;j<end;j+=3)
            Sole(bedPoints[bedFaces[j]],bedPoints[bedFaces[j+1]],bedPoints[bedFaces[j+2]],
                1,ceiling,sites,soleCells);
    }

    static void Sole(Vector3 a,Vector3 b,Vector3 c,float sign,float limit,List<Vector3> sites,
        Dictionary<Vector2Int,int> occupied)
    {
        if(a.y>limit && b.y>limit && c.y>limit)return;
        var u=b-a;
        var v=c-a;
        if((u.z*v.x-u.x*v.z)*sign>=-1e-7f)return;
        // Thin feet retain their corners. Subdivide long
        // runs to find remaining ground between craters.
        var d=b-c;
        float longest=Max(Max(u.x*u.x+u.z*u.z,v.x*v.x+v.z*v.z),d.x*d.x+d.z*d.z);
        int n=Clamp(CeilToInt(Sqrt(longest)*.74f),1,16);
        for(int k=0;k<=n;k++)
        for(int l=0;l<=n-k;l++)
        {
            var p=a+u*((k+.018f)/(n+.054f))+v*((l+.018f)/(n+.054f));
            if(p.y>limit)continue;
            var key=new Vector2Int(FloorToInt(p.x*2.5f),FloorToInt(p.z*2.5f));
            if(occupied.TryGetValue(key,out int at))
            {
                if(sites[at].y>p.y)sites[at]=p;
            }
            else
            {
                occupied.Add(key,sites.Count);
                sites.Add(p);
            }
        }
    }

    // For a sphere there is one projection. For a rising column the
    // closest pair can be on either end cap, beside an edge, or where
    // the axis passes straight through the interior of a triangle.
    struct Wavefront
    {
        internal Vector3 start,end,point;
        internal float squared;
        internal bool found;
        internal Vector3 Axis(Vector3 p)=>new(start.x,Clamp(p.y,start.y,end.y),start.z);
        void Offer(Vector3 q)
        {
            float d=(Axis(q)-q).sqrMagnitude;
            if(d>=squared)return;
            squared=d;
            point=q;
            found=true;
        }
        void Side(Vector3 p,Vector3 v)
        {
            float length=v.x*v.x+v.z*v.z;
            if(length<1e-10f)return;
            float t=Clamp01(((start.x-p.x)*v.x+(start.z-p.z)*v.z)/length);
            Offer(p+v*t);
        }
        internal void Visit(Vector3 a,Vector3 b,Vector3 c)
        {
            Offer(FaceContact(start,a,b,c));
            if(start.y==end.y)return;
            Offer(FaceContact(end,a,b,c));
            Side(a,b-a);Side(b,c-b);Side(c,a-c);
            var n=Vector3.Cross(b-a,c-a);
            if(Abs(n.y)<1e-8f)return;
            float rise=Vector3.Dot(n,a-start)/n.y;
            if(rise>0 && rise<end.y-start.y)
                Offer(FaceContact(start+Vector3.up*rise,a,b,c));
        }
    }

    internal bool Contact(Section section,Vector3 start,float height,float radius,
        out Vector3 origin,out Vector3 point)=>Contact(section.collider,start,height,radius,out origin,out point);

    // Standing winter trees share one fork network. Keep one copy in
    // local space regardless of position, yaw and uniform scale.
    internal bool BranchContact(MeshCollider shape,Vector3 start,float height,float radius,
        out Vector3 origin,out Vector3 point)
    {
        var t=shape.transform;
        var scale=t.lossyScale;
        if(scale.y<=0 || Abs(scale.x-scale.y)>.0001f || Abs(scale.y-scale.z)>.0001f || t.up.y<.999999f)
            return Contact(shape,start,height,radius,out origin,out point);
        var mesh=shape.sharedMesh;
        origin=start;point=default;
        if(!mesh || !mesh.isReadable)return false;
        winter??=new Facets();
        if(winter.source!=mesh)winter.Read(mesh,Matrix4x4.identity);
        var local=t.InverseTransformPoint(start);
        var wave=new Wavefront {start=local,end=local+Vector3.up*(Max(0,height)/scale.y),
            squared=(radius*radius+.000001f)/(scale.y*scale.y)};
        winter.Probe(ref wave);
        if(!wave.found)return false;
        point=t.TransformPoint(wave.point);
        origin.y=Clamp(point.y,start.y,start.y+Max(0,height));
        return true;
    }

    bool Contact(MeshCollider shape,Vector3 start,float height,float radius,
        out Vector3 origin,out Vector3 point)
    {
        var wave=new Wavefront {start=start,end=start+Vector3.up*Max(0,height),
            squared=radius*radius+.000001f};
        var box=shape.bounds;
        origin=wave.Axis(box.center);
        point=default;
        var delta=box.ClosestPoint(origin)-origin;
        float lower=delta.sqrMagnitude;
        if(lower>wave.squared)return false;
        // A real face on the closest side of the bounds is already a
        // proven minimum. Plain walls and floors take only one ray.
        if(lower>.000001f)
        {
            float gap=Sqrt(lower);
            if(shape.Raycast(new Ray(origin,delta/gap),out var hit,gap+.002f))
            {
                point=hit.point;
                return true;
            }
        }
        var facets=Geometry(shape);
        if(facets==null)return false;
        facets.Probe(ref wave);
        if(!wave.found)return false;
        point=wave.point;
        origin=wave.Axis(point);
        return true;
    }

    Facets Geometry(MeshCollider shape)=>Geometry(shape.sharedMesh,shape.transform.localToWorldMatrix);

    Facets Geometry(Mesh mesh,Matrix4x4 matrix)
    {
        if(!mesh || !mesh.isReadable)return null;
        Facets facets=null;
        bool large=mesh.vertexCount>MaxOrdinary;
        int first=large?RegularSlots:0;
        int end=large?recent.Length:RegularSlots;
        for(int j=first;j<end;j++)
        {
            var slot=recent[j];
            if(slot!=null && slot.source==mesh && slot.pose.Equals(matrix))
            {
                facets=slot;
                break;
            }
        }
        if(facets==null)
        {
            int slot=large?RegularSlots:replace;
            if(!large)replace=(replace+1)%RegularSlots;
            facets=recent[slot]??=new();
            facets.Read(mesh,matrix);
        }
        return facets;
    }
}

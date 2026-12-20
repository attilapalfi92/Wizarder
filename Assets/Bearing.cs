using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

internal sealed partial class Structures
{
    readonly List<Vector3> bearingPoints=new();
    readonly List<int> bearingTriangles=new();

    readonly Dictionary<Section,Vector3> legCuts=new();
    readonly Dictionary<Section,Plane> splitBases=new();

    // Only a released upper arcade can leave a pair of independent
    // stumps. Require an open vertical slice through the surviving mesh
    // as well. An intact arch or a low, continuous plinth stays one load.
    void TrackFeet(Section s,Mesh lower,Vector3 axis)
    {
        if(!lower)return;
        var b=lower.bounds;
        float half=Vector3.Dot(b.extents,axis);
        float mid=Vector3.Dot(b.center,axis);
        if(half<.71f)return;
        float step=half*.016f;
        float first=mid-step*15;
        uint occupied=BearingBands(lower,first,step,.047f,axis);
        for(int k=0;k<31;k++)
        {
            int band=(k&1)==0?15-k/2:16+k/2;
            if((occupied&(1u<<band))!=0)continue;
            splitBases[s]=new Plane(axis,-first-step*band);
            return;
        }
    }

    internal bool SeparateFeet(Section s,out Plane facing)
    {
        facing=default;
        if(splitBases.Count==0 || !splitBases.TryGetValue(s,out var local))return false;
        var t=s.obj.transform;
        var normal=t.worldToLocalMatrix.transpose.MultiplyVector(local.normal).normalized;
        facing=new Plane(normal,t.TransformPoint(-local.distance*local.normal));
        return true;
    }

    internal void LoseFoot(Section s,bool positive,Vector3 point)
    {
        if(s.Broken || !s.obj.activeInHierarchy || !splitBases.Remove(s,out var cut))return;
        // More strikes could have changed the surviving shape between
        // release and excavation. Revalidate before partitioning it.
        var source=s.filter.sharedMesh;
        if((BearingBands(source,-cut.distance,.01f,.024f,cut.normal)&1u)!=0)return;
        var (a,b)=MeshCut.Divide(source,cut);
        if(!a || !b)
        {
            if(a)Object.Destroy(a);
            if(b)Object.Destroy(b);
            return;
        }
        var standing=positive?a:b;
        var falling=positive?b:a;
        s.filter.sharedMesh=standing;
        s.collider.sharedMesh=standing;
        if(source!=s.original)Object.Destroy(source);
        lampPlanes[0]=positive?cut.flipped:cut;
        CutLamps(s,1);
        Revision++;
        Loose(s,falling,point,Vector3.zero,true);
    }

    // A heavy blow reduces the foot of a stone support to grit and one
    // low corner of the actual course. The surviving wedge is bounded
    // by its own cut faces, even on a taper, a split arch or a hillside.
    // Retain the same two-body budget as a panel breaking in halves.
    void CrushCourse(Section s,Mesh mesh,Vector3 point,Vector3 wave,Color raw)
    {
        var b=mesh.bounds;
        var t=s.obj.transform;
        var contact=t.InverseTransformPoint(point)-b.center;
        var seed=Vector3Int.RoundToInt(point*23);
        uint bits=unchecked((uint)(seed.x*97171^seed.y*31649^seed.z*40213))|1u;
        float Unit()
        {
            bits^=bits<<13;bits^=bits>>17;bits^=bits<<5;
            return (bits&65535)/65535f;
        }
        // Vary the upper fracture but limit its tilt on a long parapet
        // so one end of it cannot remain planted inside the terrain.
        float height=Min(b.size.y*(.51f+.09f*Unit()),3.2f);
        float Tilt(float span)=>(Unit()-.5f)*Min(.34f,height*.58f/Max(span,.01f));
        var axis=new Vector3(Tilt(b.size.x),1,Tilt(b.size.z)).normalized;
        var cut=new Plane(axis,new Vector3(b.center.x,b.min.y+height,b.center.z));
        var (lower,upper)=MeshCut.Divide(mesh,cut,cutColor:raw);
        if(lower)
        {
            float Lean(float side)=>(side<0?1:-1)*(.26f+.36f*Unit());
            var tilt=new Vector3(Lean(contact.x),1,Lean(contact.z));
            var normal=tilt.normalized;
            lower.GetVertices(bearingPoints);
            float floor=float.PositiveInfinity;
            foreach(var p in bearingPoints)floor=Min(floor,Vector3.Dot(p,normal));
            float depth=Min(.31f+.18f*Unit(),height*.59f);
            var plane=new Plane(normal,-floor-normal.y*depth);
            var (corner,crushed)=MeshCut.Divide(lower,plane,cutColor:raw);
            Object.Destroy(lower);
            if(crushed)Object.Destroy(crushed);
            if(corner)Loose(s,corner,point,wave*.29f,true);
        }
        Loose(s,upper,point,wave,true);
    }

    // Project the indexed triangles on to a stack of possible breaks.
    // Even a single intact leg of a paired arch can span every plane.
    // Expanding the intervals for the struck mesh requires actual air
    // between the two fragments before the upper one can move.
    uint BearingBands(Mesh mesh,float first,float step,float margin,Vector3 normal)
    {
        mesh.GetVertices(bearingPoints);
        mesh.GetTriangles(bearingTriangles,0);
        float last=first+31*step;
        uint covered=0;
        for(int i=0;i<bearingTriangles.Count;i+=3)
        {
            var a=bearingPoints[bearingTriangles[i]];
            var b=bearingPoints[bearingTriangles[i+1]];
            var c=bearingPoints[bearingTriangles[i+2]];
            float da=Vector3.Dot(normal,a),db=Vector3.Dot(normal,b),dc=Vector3.Dot(normal,c);
            float bottom=Min(da,Min(db,dc))-margin;
            float top=Max(da,Max(db,dc))+margin;
            if(bottom>last || top<first)continue;
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-12f)continue;
            int start=Clamp(CeilToInt((bottom-first)/step),0,31);
            int end=Clamp(FloorToInt((top-first)/step),0,31);
            if(start>end)continue;
            covered|=(uint.MaxValue<<start)&(uint.MaxValue>>(31-end));
            if(covered==uint.MaxValue)break;
        }
        return covered;
    }

    bool Severed(Section s,Mesh source,Mesh standing,Mesh plug,out Plane split)
    {
        split=default;
        if(s.above.Count==0 || s.timber || s.heartwood || s.kgPerMetre>0 ||
            s.material!=SpellLoad.Material.Stone || s.obj.transform.up.y<.999f)return false;
        var t=s.obj.transform;
        var b=source.bounds;
        var scale=t.lossyScale;
        float height=b.size.y*scale.y;
        if(height<.71f || height<.67f*Min(b.size.x*scale.x,b.size.z*scale.z))return false;
        bool loaded=false;
        foreach(var next in s.above)
            if(!next.Broken && next.obj.activeInHierarchy){loaded=true;break;}
        if(!loaded)return false;

        float margin=Min(.048f/scale.y,b.size.y*.026f);
        float low=Max(b.min.y,plug.bounds.min.y)+margin;
        float high=Min(standing.bounds.max.y-b.size.y*.065f,plug.bounds.max.y-margin);
        if(high<=low+.001f)return false;

        bool Clear(Vector3 n,float first,float last,out Plane plane)
        {
            plane=default;
            if(last<=first+.001f)return false;
            float step=(last-first)/31;
            uint open=~BearingBands(standing,first,step,margin*n.magnitude,n);
            if(open==0)return false;
            // An existing gap between mouldings cannot become a new break.
            open&=BearingBands(source,first,step,0,n);
            for(int i=0;i<32;i++)
            {
                int band=(i&1)==0?15-i/2:16+i/2;
                if((open&(1u<<band))==0)continue;
                // All candidate normals have unit vertical component.
                plane=new Plane(n,Vector3.up*(first+step*band));
                return true;
            }
            return false;
        }
        if(Clear(Vector3.up,low,high,out split))return true;

        // Opposite legs of a broad arcade may have been cut at different
        // heights. Try one incline through the last two actual plugs.
        // Keep the whole base below it and the load above it. A third leg
        // or a diagonal brace spanning this band always vetoes separation.
        // More complex breaks without a clear planar gap still use wear.
        bool across=b.size.x>b.size.z;
        float width=across?b.size.x:b.size.z;
        if(width<1.64f*(across?b.size.z:b.size.x))return false;
        var at=plug.bounds.center;
        bool prior=legCuts.TryGetValue(s,out var lastHit);
        legCuts[s]=at;
        if(!prior)return false;
        var leg=at-lastHit;
        float run=across?leg.x:leg.z;
        if(Abs(run)<width*.27f || Abs(leg.y)<margin || Abs(leg.y)>Abs(run))return false;
        var bias=(across?Vector3.right:Vector3.forward)*(leg.y/run);
        float offset=-Vector3.Dot(bias,b.center),spread=Abs(leg.y/run)*width*.5f;
        float shift=Vector3.Dot(bias,at);
        float start=Max(low-shift,b.min.y+margin+offset+spread);
        float end=Min(high-shift,b.max.y-b.size.y*.065f+offset-spread);
        return Clear(Vector3.up-bias,start,end,out split);
    }

    // A thick plug resting between the shaft and its newly released
    // capital jams both. Let the pressure clear those matching surfaces
    // before they collide again. A blind cut keeps the original recoil.
    float FreePlug(Section s,Mesh plug,Vector3 point,Vector3 wave,float reach,out Vector3 exit)
    {
        exit=default;
        if(wave.sqrMagnitude<.01f || !LastLoose)return 0;
        var t=s.obj.transform;
        var size=Vector3.Scale(plug.bounds.size,t.lossyScale);
        float Thickness(Vector3 n)
        {
            var d=t.InverseTransformDirection(n);
            return Abs(d.x*size.x)+Abs(d.y*size.y)+Abs(d.z*size.z);
        }
        var direction=wave.normalized;
        float along=Thickness(direction);
        if(along<=1.22f)return 0; // handled by the ordinary thin-panel release
        var centre=t.TransformPoint(plug.bounds.center);
        if(reach>0 && (Abs(direction.y)>.33f ||
            Vector3.Dot(centre-point,direction)+along*.5f>=reach-.012f))return 0;
        exit=Vector3.ProjectOnPlane(direction,Vector3.up);
        if(exit.sqrMagnitude<.04f)exit=Vector3.ProjectOnPlane(point-centre,Vector3.up);
        if(exit.sqrMagnitude<.001f)return 0;
        exit.Normalize();
        float thickness=Thickness(exit);
        if(thickness>3.28f)return 0;
        var body=LastLoose.attachedRigidbody;
        float speed=Min(wave.magnitude,thickness/.31f+1.15f);
        float dv=speed-Vector3.Dot(body.linearVelocity,exit);
        if(dv>0)body.linearVelocity+=exit*dv;
        if(s.obj.activeInHierarchy)ClearSill(s.collider,LastLoose,exit,thickness);
        return thickness;
    }

    // A broken pier can leave a waist-high foot. Keep that exact mesh
    // as solid, targetable masonry until another strike removes it.
    // For a broad arcade, break the lintel into separate falling sides
    // so the archway does not acquire a convex barrier across its width.
    bool DropBearing(Section s,Mesh source,Mesh standing,Mesh plug,Vector3 point,Vector3 wave,Color tint)
    {
        if(!Severed(s,source,standing,plug,out var divide) || BuriedFoot(s,standing,divide))return false;
        legCuts.Remove(s);
        var (baseMesh,crown)=MeshCut.Divide(standing,divide,cutColor:tint);
        if(!crown)
        {
            if(baseMesh)Object.Destroy(baseMesh);
            return false;
        }
        Object.Destroy(standing);
        if(baseMesh)
        {
            s.filter.sharedMesh=baseMesh;
            s.collider.sharedMesh=baseMesh;
            if(source!=s.original)Object.Destroy(source);
            lampPlanes[0]=divide.flipped;
            CutLamps(s,1);
        }
        else
        {
            s.damage=s.capacity;
            s.obj.SetActive(false);
        }
        Loose(s,plug,point,wave,false,punched:true);
        var middle=LastLoose;
        float distance=FreePlug(s,plug,point,wave,0,out var exit);
        void Release(Mesh upper)
        {
            if(!upper)return;
            Loose(s,upper,point,wave*.32f,true);
            if(distance>0)ClearSill(LastLoose,middle,exit,distance);
        }
        var size=crown.bounds.size;
        if(Max(size.x,size.z)>2.7f*Min(size.x,size.z))
        {
            var axis=size.x>size.z?Vector3.right:Vector3.forward;
            TrackFeet(s,baseMesh,axis);
            var cross=new Plane(axis,crown.bounds.center);
            var (left,right)=MeshCut.Divide(crown,cross,cutColor:tint);
            Object.Destroy(crown);
            Release(left);
            Release(right);
        }
        else Release(crown);
        BurstDust(point,wave,Debris.Volume(size,s.obj.transform)*410);
        DropLoads(s,point);
        return true;
    }
}

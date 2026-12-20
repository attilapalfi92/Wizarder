using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

internal sealed partial class Breakables
{
    readonly HashSet<Part> unseated=new();
    readonly List<(Collider shape,Bounds box,Structures.Seam rock,float height,int first,int end,float front)> footings=new(24);
    readonly List<Vector3> soles=new(96);
    readonly List<(Structures.Section pier,Plane cut,int first,int end,Vector2 before)> parted=new();

    Vector2 FootHeights(Plane cut,int first,int end)
    {
        var contact=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        for(int i=first;i<end;i++)
        {
            var p=soles[i];
            float overlap=Marches.Height(p.x,p.z)-p.y;
            if(cut.GetSide(p))contact.y=Max(contact.y,overlap);
            else contact.x=Max(contact.x,overlap);
        }
        return contact;
    }

    // Only local, ground-bearing objects can lose their footing. A high
    // bridge or suspended relic above a crater still has its own supports.
    internal static float BearingHeight(Bounds b)
    {
        float x=b.center.x,z=b.center.z;
        int across=Clamp(CeilToInt(b.extents.x*.6f),1,6);
        int along=Clamp(CeilToInt(b.extents.z*.6f),1,6);
        float w=.87f*b.extents.x/across,d=.87f*b.extents.z/along;
        float highest=Marches.Height(x,z);
        for(int i=-across;i<=across;i++)
        for(int j=-along;j<=along;j++)
            if(i!=0 || j!=0)highest=Max(highest,Marches.Height(x+i*w,z+j*d));
        return highest;
    }

    // Use the same low points before and after excavation, including
    // earlier cuts and changes in height along a sloping foundation.
    float BearingHeight(Bounds b,int first,int end)
    {
        if(first==end)return BearingHeight(b);
        float overlap=float.NegativeInfinity;
        for(int i=first;i<end;i++)
        {
            var p=soles[i];
            overlap=Max(overlap,Marches.Height(p.x,p.z)-p.y);
        }
        return b.min.y+overlap;
    }

    // A tall, freestanding mast can lose equilibrium before losing its
    // very last contact. Project only real bearing samples onto the line
    // towards this impact. A negative maximum proves the whole remaining
    // support polygon lies on the far side of the centre. Other directions
    // may also be unstable, but never infer a fall from a missing corner.
    float BearingFront(Vector3 centre,Vector3 point,int first,int end)
    {
        var axis=point-centre;
        axis.y=0;
        if(axis.sqrMagnitude<.04f)return float.NegativeInfinity;
        axis.Normalize();
        float edge=float.NegativeInfinity;
        for(int i=first;i<end;i++)
        {
            var sole=soles[i];
            if(sole.y-Marches.Height(sole.x,sole.z)<.09f)
                edge=Max(edge,Vector3.Dot(axis,sole-centre));
        }
        return edge;
    }

    float Undermine(Vector3 point,float radius,float force,out float reach)
    {
        var cut=onEarthImpact(point,radius,force);
        reach=cut.reach;
        if(cut.Empty)return cut.radius*1.16f;
        float fringe=reach+2.85f;
        int count=Physics.OverlapBoxNonAlloc(point,new(fringe,fringe+5,fringe),
            vicinity,Quaternion.identity,Solids,Ignore);
        footings.Clear();
        parted.Clear();
        soles.Clear();
        void Remember(Collider col,Bounds b,Structures.Section masonry=null,Structures.Seam seam=null)
        {
            var closest=b.ClosestPoint(point);
            closest.y=point.y;
            if((closest-point).sqrMagnitude>fringe*fringe)return;
            // Repeated craters can remove the final contact of a base
            // that is much wider than any one impact.
            float height=BearingHeight(b);
            if(b.min.y-height>=.12f)return;
            int first=soles.Count;
            if(masonry!=null && Max(b.size.x,b.size.z)>1.44f && masonry.collider.sharedMesh &&
                masonry.collider.sharedMesh.isReadable)
            {
                if(seam!=null)buildings.SampleSeam(masonry,seam,height+.12f,soles);
                else buildings.SampleBases(masonry.collider,height+.12f,soles);
                if(first==soles.Count)return;
                height=BearingHeight(b,first,soles.Count);
                if(seam==null && buildings.SeparateFeet(masonry,out var split))
                    parted.Add((masonry,split,first,soles.Count,FootHeights(split,first,soles.Count)));
            }
            if(b.min.y-height>=.12f)return;
            float front=masonry!=null && seam==null && Structures.TallFoot(masonry)?
                BearingFront(b.center,point,first,soles.Count):float.NegativeInfinity;
            footings.Add((col,b,seam,height,first,soles.Count,front));
        }
        for(int i=0;i<count;i++)
        {
            var col=vicinity[i];
            if(col.attachedRigidbody)
            {
                if(!col.attachedRigidbody.isKinematic)col.attachedRigidbody.WakeUp();
                continue;
            }
            if(byShape.TryGetValue(col,out var p))
            {
                if(p.support!=null || p.shape!=col)continue;
                Remember(col,col.bounds);
                continue;
            }
            if(!buildings.Resolve(col,out var s))continue;
            if(s.rocks!=null)
            {
                // Like the terrain, the generated rock beds store points
                // in world coordinates and share one collider per bank.
                foreach(var seam in s.rocks)
                    if(!seam.loose)Remember(col,seam.bounds,s,seam);
                continue;
            }
            Remember(col,col.bounds,s);
        }

        // Height samples change immediately, while the shared tile meshes
        // are recooked only once at the end of the frame.
        (scars??=new GroundScars()).SurveyCut(point,reach,false);
        cut.Apply();
        scars.SurveyCut(point,reach,true);
        unseated.Clear();
        foreach(var (col,b,rock,before,first,end,front) in footings)
        {
            if(!col || !col.gameObject.activeInHierarchy)continue;
            float after=BearingHeight(b,first,end);
            bool unsupported=before-after>=.001f && b.min.y-after>=.09f;
            if(!unsupported && !(front>=-.12f && BearingFront(b.center,point,first,end)<-.12f))
                continue;
            var foot=new Vector3(b.center.x,b.min.y,b.center.z);
            if(byShape.TryGetValue(col,out var p))Uproot(p,point,foot);
            else if(buildings.Resolve(col,out var s))
            {
                if(rock!=null)buildings.Dislodge(s,rock,foot);
                else if(Structures.TallFoot(s))buildings.Undercut(s,foot,point,!unsupported);
                else buildings.Damage(s,foot,Vector3.down,Vector3.zero,s.capacity);
            }
        }
        buildings.FlushBeds();
        // The aggregate check above handles total loss of both supports.
        // For a surviving pair, release only a newly unseated stump.
        foreach(var (pier,split,first,end,before) in parted)
        {
            var after=FootHeights(split,first,end);
            bool Lost(float a,float b)=>a>=-.09f && b<-.09f && a-b>.001f;
            if(Lost(before.x,after.x) && after.y>=-.09f)buildings.LoseFoot(pier,false,point);
            if(Lost(before.y,after.y) && after.x>=-.09f)buildings.LoseFoot(pier,true,point);
        }
        parted.Clear();
        if(unseated.Count>0)ReleaseSupports(unseated);
        unseated.Clear();
        footings.Clear();
        soles.Clear();
        return cut.radius*1.16f;
    }

    void Uproot(Part part,Vector3 point,Vector3 foot)
    {
        if(MakeRoom(part,point))
        {
            var loose=LiftWhole(part);
            if(part.leaves)
            {
                loose.leaves=Object.Instantiate(part.leaves,loose.obj.transform,false);
                Branches(loose,Vector3.up*(6.42f*part.ashSize),1.61f*part.ashSize);
            }
            else if(part.hasCanopy)AttachCrown(loose);
            else if(part.tree && part.original && part.ashSize==0)
                Branches(loose,canopy.bounds.center,Min(canopy.bounds.extents.x,canopy.bounds.extents.z)*.34f);
            loose.mass=part.mass;
            var toward=Vector3.ProjectOnPlane(point-foot,Vector3.up);
            if(toward.sqrMagnitude<.01f)toward=Vector3.right;
            Launch(loose,null,foot,toward.normalized*2,part.tree);
        }
        Extinguish(part.light);
        Delete(part);
        parts.Remove(part);
        unseated.Add(part);
    }
}

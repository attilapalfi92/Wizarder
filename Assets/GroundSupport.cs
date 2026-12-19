using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

internal sealed partial class Breakables
{
    readonly HashSet<Part> unseated=new();
    readonly List<(Collider shape,float height)> footings=new(24);

    // Only local, ground-bearing objects can lose their footing. A high
    // bridge or suspended relic above a crater still has its own supports.
    static float BearingHeight(Bounds b)
    {
        float x=b.center.x,z=b.center.z;
        float w=.78f*b.extents.x,d=.78f*b.extents.z;
        float highest=Marches.Height(x,z);
        for(int i=-1;i<=1;i++)
        for(int j=-1;j<=1;j++)
            if(i!=0 || j!=0)highest=Max(highest,Marches.Height(x+i*w,z+j*d));
        return highest;
    }

    float Undermine(Vector3 point,float radius,float force)
    {
        float reach=Marches.ExcavationRadius(radius,force);
        int count=Physics.OverlapSphereNonAlloc(point,reach+.68f,vicinity,Solids,Ignore);
        footings.Clear();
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
            }
            else if(!buildings.Resolve(col,out var s) || s.rocks!=null || s.cells!=null)continue;
            var b=col.bounds;
            if(b.extents.x>reach || b.extents.z>reach || b.min.y>point.y+reach)continue;
            float height=BearingHeight(b);
            if(b.min.y-height<.12f)footings.Add((col,height));
        }

        // Height samples change immediately, while the shared tile meshes
        // are recooked only once at the end of the frame.
        onEarthImpact(point,radius,force);
        unseated.Clear();
        foreach(var (col,before) in footings)
        {
            if(!col || !col.gameObject.activeInHierarchy)continue;
            var b=col.bounds;
            float after=BearingHeight(b);
            if(before-after<.12f || b.min.y-after<.09f)continue;
            var foot=new Vector3(b.center.x,b.min.y,b.center.z);
            if(byShape.TryGetValue(col,out var p))Uproot(p,point,foot);
            else if(buildings.Resolve(col,out var s))
                buildings.Damage(s,foot,Vector3.down,Vector3.zero,s.capacity);
        }
        if(unseated.Count>0)ReleaseSupports(unseated);
        unseated.Clear();
        footings.Clear();
        return reach*1.16f;
    }

    void Uproot(Part part,Vector3 point,Vector3 foot)
    {
        if(MakeRoom(part,point))
        {
            var loose=Fragment(part,Object.Instantiate(part.mesh));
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

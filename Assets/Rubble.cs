using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Surface=SpellLoad.Material;

internal sealed partial class Structures
{
    // Pooled tower blocks and newly cut sections share this small index.
    // The second split preserves linear and angular momentum. Chips too
    // small for another reliable convex hull break down into grit instead.
    readonly Dictionary<Collider,(Section owner,int generation,float wear,float freeAt,bool storey)> rubble=new();
    internal Collider LastLoose {get;private set;}
    internal bool TraceTimber;
    int splitFrame,recuts;
    float lastBreak=-1;

    void BurstDust(Vector3 point,Vector3 wave,float kg)
    {
        if(kg<190 || Time.time-lastBreak<.19f)return;
        effects?.Burst(point,wave,kg);
        lastBreak=Time.time;
    }

    void Track(Collider col,Section source,int generation,bool punched=false,bool storey=false,float inheritedClearance=0)
    {
        float clearAt=punched?Time.fixedTime+(source.heartwood?1.46f:.93f):inheritedClearance;
        rubble[col]=(source,generation,0,clearAt,storey);
        LastLoose=col;
    }
    // A deep plug can graze its own irregular opening as it falls free.
    // Keep real collision but don't apply a second fracture for its first
    // recoil. Adjacent walls and returning rubble still take the impact.
    internal bool Recoil(Section s,Collider col,float energy)
    {
        bool known=rubble.TryGetValue(col,out var r);
        // The barrow roots are intentionally buried in the first course
        // of the trunk. A plug starts in contact with both, even if only
        // the bark was struck. Do not turn solver separation into another
        // strike on the same tree. Keep the physical response and allow
        // free timbers and later returning debris to break the roots.
        // The waterwheel axle passes through both fixed bearing blocks.
        // A chip cut there is already inside the joint at birth. Limit
        // the exemption to a direct link in this wheel's support graph.
        static bool Hub(Section foot,Section wheel)=>foot.above.Contains(wheel) &&
            wheel.obj.TryGetComponent<NoriaDrive>(out var drive) && drive.rotor==wheel &&
            foot.obj.name==NoriaDrive.Bearing;
        bool recoil=known && Time.fixedTime<r.freeAt && (r.owner==s ||
            s.heartwood && r.owner.heartwood || Hub(s,r.owner) || Hub(r.owner,s));
        if(TraceTimber && (s.heartwood || r.owner?.heartwood==true))
            Debug.Log($"Wood impact {col.name} into {s.obj.name}, energy={energy:F0}, "+
                $"recoil={recoil} remaining={r.freeAt-Time.fixedTime:F2}, target damage={s.damage}");
        return recoil;
    }
    internal bool IsLoose(Collider col)=>rubble.ContainsKey(col) || tipping.Count>0 && tipping.ContainsKey(col);
    internal bool Fragment(Collider col)=>rubble.ContainsKey(col);

    // A wall may be brushed by several fragments in one step. Checking
    // the pair, rather than just the wall, avoids crediting a resting
    // block for a separate piece's motion.
    readonly List<(Section wall,Collider shape,float until)> awaiting=new(8);
    internal bool PendingContacts=>awaiting.Count>0;
    internal void AwaitImpact(Section wall,Collider shape)=>
        awaiting.Add((wall,shape,Time.fixedTime+1.56f*Time.fixedDeltaTime));

    internal bool AwaitingImpact(Section wall,Collider shape)
    {
        for(int i=awaiting.Count-1;i>=0;i--)
        {
            var pair=awaiting[i];
            if(pair.wall!=wall || pair.shape!=shape)continue;
            awaiting.RemoveAt(i);
            return Time.fixedTime<=pair.until;
        }
        return false;
    }
    void ExpireContacts()
    {
        if(awaiting.Count==0)return;
        float now=Time.fixedTime;
        for(int i=awaiting.Count-1;i>=0;i--)if(now>awaiting[i].until)awaiting.RemoveAt(i);
    }

    internal bool Grind(Collider col,Vector3 at,Vector3 dir,Vector3 edge,SpellLoad packet,out Surface material)
    {
        if(!rubble.TryGetValue(col,out var shard))return StrikeFloor(col,at,dir,packet,out material);
        material=shard.owner.material;
        var body=col.attachedRigidbody;
        if(!body || body.isKinematic)return true;
        owner.Score(body.gameObject,at,packet,packet.Burning && material!=Surface.Glass);
        float cost=Clamp(19+9.7f*Log10(1+body.mass),20,76);
        shard.wear+=packet.Against(material);
        if(shard.wear<cost)
        {
            rubble[col]=shard;
            Debris.Strike(body,at,dir*packet.Push*2.4f);
            return true;
        }
        rubble.Remove(col);
        // Reserve space before either half is released. Recycling the parent
        // midway through would lose its velocity on the second half.
        if(splitFrame!=Time.frameCount){splitFrame=Time.frameCount;recuts=0;}
        if(fallen.Count>36 && recuts<3)
        {
            int left=fallen.Count;
            while(left-->0)
            {
                if(!fallen.Peek().activeSelf)Recycle();
                else fallen.Enqueue(fallen.Dequeue());
            }
        }
        if(shard.generation<1 && fallen.Count<=36 && col.bounds.size.sqrMagnitude>.87f && recuts<3)
        {
            recuts++;
            var src=body.GetComponent<MeshFilter>().sharedMesh;
            var axis=edge.sqrMagnitude>.1f?Vector3.Cross(dir,edge).normalized:
                (Vector3.up+Vector3.right*.41f+dir*.39f).normalized;
            var local=body.transform.InverseTransformDirection(axis);
            var centre=src.bounds.center;
            var contact=body.transform.InverseTransformPoint(at);
            var plane=new Plane(local,Vector3.Lerp(centre,contact,.18f));
            var (a,b)=MeshCut.Divide(src,plane,cutColor:fracture.Core(src,contact,shard.owner));
            if(a && b)
            {
                float va=Debris.Volume(a.bounds.size,body.transform);
                float vb=Debris.Volume(b.bounds.size,body.transform);
                if(Min(va,vb)>.001f)
                {
                    float low=body.mass*va/(va+vb);
                    // Keep a collapsed span's contact clearance on recut.
                    // Rebuilding both halves at full render size wedges a
                    // falling slab back into the masonry it just cleared.
                    // A quick second spell can split a plug before it
                    // clears the shell. Preserve its original deadline.
                    Loose(shard.owner,a,at,(dir-axis*.72f)*packet.Push*4,shard.storey,body,low,
                        inheritedClearance:shard.freeAt);
                    Loose(shard.owner,b,at,(dir+axis*.72f)*packet.Push*4,shard.storey,body,body.mass-low,
                        inheritedClearance:shard.freeAt);
                }
                else {Object.Destroy(a);Object.Destroy(b);}
            }
            else
            {
                if(a)Object.Destroy(a);
                if(b)Object.Destroy(b);
            }
        }
        // Shared cell meshes remain owned by their original tower. Other
        // inactive meshes are released by the bounded fallen-piece queue.
        BurstDust(at,dir,body.mass);
        owner.RetireWear(body.gameObject);
        body.gameObject.SetActive(false);
        return true;
    }
}

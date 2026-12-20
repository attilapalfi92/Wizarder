using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

// The old ash is a tower of living timber. Once the bearing root breaks,
// the still-attached crown tips as a compound pendulum. At impact, each
// remaining limb carries away its own share of the angular momentum.
internal sealed partial class TimberFall : MonoBehaviour
{
    sealed class Limb
    {
        internal readonly Section part;
        internal readonly Vector3 origin,a,b;
        internal readonly Vector3 endA,endB;
        internal readonly Quaternion orientation;
        internal readonly float radius,reach;
        internal readonly AshSpray spray;
        internal Rigidbody fallen;
        internal Limb(Section part)
        {
            this.part=part;
            var t=part.obj.transform;
            origin=t.position;
            orientation=t.rotation;
            if(!HeartwoodBarrow.CrownTimber(part,out a,out b,out radius))
                throw new System.ArgumentException("Missing timber profile for "+part.obj.name);
            var inset=(b-a).normalized*Min(radius,(b-a).magnitude*.5f);
            endA=t.TransformPoint(a+inset);
            endB=t.TransformPoint(b-inset);
            reach=radius*t.lossyScale.x;
            spray=part.obj.GetComponent<StructureContact>().Owner.Leaves(part);
        }
        internal void Pose(Vector3 pivot,Quaternion rotation)
        {
            if(part.obj.activeSelf)
                part.obj.transform.SetPositionAndRotation(pivot+rotation*(origin-pivot),rotation*orientation);
        }
        internal void Restore()
        {
            part.obj.transform.SetPositionAndRotation(origin,orientation);
            spray?.Restore();
            fallen=null;
        }
    }
    Section baseWood,bridge;
    Limb main;
    readonly List<Limb> crown=new();
    readonly Collider[] obstructions=new Collider[32];
    Vector3 localPivot,localDirection,pivot,axis;
    Vector3 rootHit,rootWave;
    Structures world;
    float omega,coefficient;
    internal bool Falling {get;private set;}
    internal bool Down {get;private set;}
    internal float Angle {get;private set;}
    internal int Released {get;private set;}
    internal Rigidbody Trunk=>main.fallen;
    internal float ReleaseSpeed {get;private set;}
    internal Rigidbody Fallen(Section s)=>crown.Find(l=>l.part==s)?.fallen;

    internal static TimberFall Mount(Section stump,Section stem,List<Section> branches,
        Vector3 localHinge,Vector3 localDirection,Section bridge=null)
    {
        var tree=stem.obj.AddComponent<TimberFall>();
        tree.enabled=false;
        tree.main=new(stem);
        tree.world=stem.obj.GetComponent<StructureContact>().Owner;
        tree.world.AddGrove(tree);
        tree.baseWood=stump;
        tree.bridge=bridge;
        tree.localPivot=localHinge;
        tree.localDirection=localDirection;
        var anchor=stump.obj.transform;
        tree.pivot=anchor.TransformPoint(localHinge);
        tree.axis=Vector3.Cross(anchor.up,anchor.TransformDirection(localDirection)).normalized;
        stump.timber=stem.timber=tree;
        foreach(var s in branches)
        {
            s.timber=tree;
            tree.crown.Add(new(s));
        }
        return tree;
    }

    internal static TimberFall Replica(Dictionary<Section,Section> copies)
    {
        if(copies==null)return null;
        foreach(var item in copies)
        {
            var tree=item.Key.timber;
            if(!tree || tree.baseWood!=item.Key)continue;
            if(!copies.TryGetValue(tree.main.part,out var stem))return null;
            var twigs=new List<Section>();
            foreach(var limb in tree.crown)
                if(copies.TryGetValue(limb.part,out var target))twigs.Add(target);
            Section span=null;
            if(tree.bridge!=null)copies.TryGetValue(tree.bridge,out span);
            return Mount(item.Value,stem,twigs,tree.localPivot,tree.localDirection,span);
        }
        return null;
    }

    void Release(Limb limb,Vector3 contact,Vector3 wave)
    {
        if(!limb.part.obj.activeSelf)return;
        limb.fallen=world.DropTimber(limb.part,limb.a,limb.b,limb.radius,pivot,axis*omega,wave,contact);
        limb.spray?.Move(limb.fallen.transform);
        Released++;
    }

    // An arm pointing down the slope can reach the floor before the
    // principal bole. Break it off at the last free pose so the solver
    // receives its real angular speed instead of a buried rigidbody.
    bool MeetsScenery(Limb limb,Quaternion tilt)
    {
        var a=pivot+tilt*(limb.endA-pivot);
        var b=pivot+tilt*(limb.endB-pivot);
        float r=limb.reach;
        float Ground(Vector3 p)=>p.z>3350?0:Marches.Height(p.x,p.z);
        if(a.y-r<=Ground(a) || b.y-r<=Ground(b))return true;
        int count=Physics.OverlapCapsuleNonAlloc(a,b,r,obstructions,1<<11,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
            if(world.Resolve(obstructions[i],out var part) && part.timber!=this)return true;
        return false;
    }

    internal bool Struck(Structures buildings,Section target,Vector3 contact,Vector3 wave)
    {
        world=buildings;
        if(target!=baseWood && target!=main.part)
        {
            var limb=crown.Find(l=>l.part==target);
            if(limb==null)return false;
            Release(limb,contact,wave);
            world.TimberSound(contact,WorldAudio.Cue.Crunch,.72f,.76f);
            return true;
        }
        if(Down)return false;
        if(!Falling)
        {
            // Inertia of a rod rotating about one end. Scale the model
            // with its own physical length, including the F12 miniature.
            float length=Max(1,transform.TransformVector(main.b-main.a).magnitude);
            coefficient=1.5f*Physics.gravity.magnitude/length;
            omega=(.26f+Min(.18f,wave.magnitude*.016f))*Sqrt(16/length);
            Falling=enabled=true;
            world.TimberSound(pivot,WorldAudio.Cue.Crunch,1,.46f);
            world.TimberSound(pivot,WorldAudio.Cue.Rustle,.82f,.54f);
        }
        else omega+=Min(.21f,wave.magnitude*.018f);
        // A severed upper bole stays in the spell index during the arc.
        // A further strike can hasten it or knock off an individual arm.
        if(target==main.part)target.damage=target.capacity-1;
        else
        {
            // A broken stump still bears the hinge during the first
            // swing. Keep its actual damaged silhouette and collision
            // until the remaining fibres tear through under the load.
            if(!baseWood.Broken || wave.sqrMagnitude>=rootWave.sqrMagnitude)
            {
                rootHit=contact;
                rootWave=wave;
            }
            baseWood.damage=baseWood.capacity;
        }
        return true;
    }

    void FixedUpdate()
    {
        if(!Falling)return;
        float dt=Time.fixedDeltaTime;
        omega+=coefficient*Sin(Angle*Deg2Rad)*dt;
        Angle=Min(84,Angle+omega*dt*Rad2Deg);
        var tilt=Quaternion.AngleAxis(Angle,axis);
        main.Pose(pivot,tilt);
        foreach(var bough in crown)
        {
            if(!bough.part.obj.activeSelf)continue;
            if(MeetsScenery(bough,tilt))Release(bough,Vector3.zero,Vector3.zero);
            else bough.Pose(pivot,tilt);
        }
        if(Angle<66)return;
        if(baseWood.Broken && baseWood.obj.activeSelf)world.CrushRoot(baseWood,rootHit,rootWave);
        var tip=transform.TransformPoint(main.b);
        bool hit=false;
        Vector3 contact=tip;
        if(bridge!=null && bridge.obj.activeSelf)
        {
            float reach=main.radius*transform.lossyScale.x;
            // The centre line can be over the joint between planks.
            // Sample the round underside of the log to either side.
            for(int i=-2;i<=2;i++)
            {
                float lateral=reach*.34f*i;
                float drop=Sqrt(reach*reach-lateral*lateral);
                var ray=new Ray(tip+axis*lateral+Vector3.up*reach,Vector3.down);
                if(!bridge.collider.Raycast(ray,out var floor,reach+drop))continue;
                hit=true;
                contact=floor.point;
                break;
            }
        }
        if(!hit && Angle<84)return;
        if(hit)
        {
            // Apply the collision to this bearer alone. Its supported
            // gallery uses the same cascade as an ordinary spell breach.
            world.Damage(bridge,contact,Vector3.down,Vector3.zero,bridge.capacity);
        }
        world.TimberSound(contact,WorldAudio.Cue.StoneBlow,.97f,.68f);
        world.TimberSound(contact,WorldAudio.Cue.Rustle,.89f,.59f);
        foreach(var limb in crown)Release(limb,contact,Vector3.zero);
        Release(main,contact,Vector3.zero);
        ReleaseSpeed=main.fallen.linearVelocity.magnitude;
        Down=true;
        Falling=enabled=false;
    }

    internal void Rewind()
    {
        Falling=Down=enabled=false;
        Released=0;
        rootHit=rootWave=default;
        omega=Angle=ReleaseSpeed=0;
        main.Restore();
        foreach(var limb in crown)limb.Restore();
    }
}

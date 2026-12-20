using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;

// The four opening arts, the three field spells and the falling star.
// Flight, impact and decay belong to each cast, never to the selected slot.
internal sealed partial class BattleSpells
{
    const int World=Physics.DefaultRaycastLayers, Cover=World & ~(1<<12);
    const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
    const float FallTime=.9f, RainRadius=4.28f, WaveRange=14f;
    static readonly Vector3 Up=Vector3.up;
    sealed class Shot
    {
        internal int art,stroke,pulses;
        internal float power,age,distance,impact;
        internal bool live,hit;
        internal Vector3 start,palm,at,normal,dir;
        internal readonly HashSet<Hunt.Mob> struck=new();
        internal bool Ended=>impact>=0;
        internal float After=>Ended?age-impact:0;
    }
    readonly List<Shot> shots=new();
    readonly Transform eye;
    readonly WorldAudio audio;
    readonly Breakables props;
    readonly List<Stone> stones;
    readonly Reactions reactions;
    readonly Hunt hunt;
    readonly RaycastHit[] sweep=new RaycastHit[48];
    readonly Collider[] loose=new Collider[128];
    readonly HashSet<Rigidbody> moved=new();
    internal float Kick {get;private set;}
    internal int Active {get;private set;}
    internal int Released {get;private set;}
    internal Vector3 Contact {get;private set;}

    internal BattleSpells(Transform eye,Breakables props,Paving paving,List<Stone> stones,WorldAudio audio)
    {
        this.eye=eye;this.props=props;this.audio=audio;props.paving??=paving;this.stones=stones;
        hunt=props.hunt;reactions=props.reactions;
        arc=new SpellMesh("Arc",eye,true);frost=new SpellMesh("Rime",eye);
        // Reserve the thirteen tumbling rocks and a second falling star.
        // Avoid resizing four buffers on the first impact frame.
        skin=new SpellMesh("StarIron",eye,vertices:14*(StarSides+1)*(StarRows+1),
            triangles:14*2*StarSides*StarRows);
    }

    // The reticle can aim at a creature, cliff or hillside. No target lock
    // follows it after release. Ground spells settle on the interrupted ray.
    static Vector3 Site(int art,Ray ray)
    {
        float range=art==Meteor?66:42;
        bool contact=Physics.Raycast(ray,out var hit,range,World,Ignore);
        var at=contact?hit.point+hit.normal*.11f:ray.GetPoint(range);
        if(art!=Meteor || !contact || hit.collider.gameObject.layer==12)
        {
            if(Physics.Raycast(at+Up*.22f,-Up,out var floor,contact?7:120,Cover,Ignore))
                at=floor.point+floor.normal*.074f;
        }
        return at;
    }
    internal void Cast(int art,Ray ray,Vector3 palm,float power)
    {
        var s=shots.Find(a=>!a.live);
        if(s==null){s=new Shot();shots.Add(s);}
        s.struck.Clear();s.live=true;s.hit=false;
        s.art=art;s.power=power;s.distance=s.age=s.pulses=0;
        s.impact=-1;s.stroke=reactions.Stroke();
        s.palm=palm;s.at=s.start=ray.origin;s.dir=ray.direction;s.normal=-s.dir;
        Released++;
        if(art is Rain or Brand or Meteor)
        {
            s.at=Site(art,ray);
            if(art==Meteor)
            {
                // A roof intercepts the star before it reaches a covered foe.
                var line=(Vector3.ProjectOnPlane(s.dir,Up).normalized*.27f-Up).normalized;
                s.start=s.at-line*33;
                if(Physics.Raycast(s.start,line,out var roof,33,Cover,Ignore))s.at=roof.point+roof.normal*.14f;
                s.dir=line;
            }
            else if(art==Brand)
                reactions.Touch(art,s.at+Up*.21f,power,cast:s.stroke);
        }
    }
    static bool Exposed(Hunt.Mob m,Vector3 p)=>m.Alive && m.root.gameObject.activeSelf &&
        !Physics.Linecast(p,m.Center,Cover,Ignore);

    void Strike(Shot s,Hunt.Mob m,float damage,Vector3 impulse,float lift=0,float ice=0,Collider target=null)
    {
        if(!m.Alive || !hunt.Hit(target?target:m.hitbox,RoundToInt(damage*s.power),impulse.normalized,ice))return;
        if(!m.Alive)return;
        m.drift=Vector3.ClampMagnitude(m.drift+Vector3.ProjectOnPlane(impulse,Up)*(Sqrt(s.power)*m.ControlFactor),11);
        if(lift>0)m.Lift(lift);
    }
    void Radial(Shot s,Vector3 at,float radius,float damage,float push,float lift,float ice=0)
    {
        for(int j=0;j<hunt.Count;j++)
        {
            var m=hunt.At(j);
            if(!m.Alive || !m.root.gameObject.activeSelf)continue;
            var offset=m.Center-at;
            float distance=offset.magnitude;
            if(distance>radius || !Exposed(m,at))continue;
            if(s.art==Rain && Physics.Raycast(m.Center,Up,7,Cover,Ignore))continue;
            float force=1-.37f*SmoothStep(0,1,distance/radius);
            Strike(s,m,damage*force,offset.normalized*push*force,lift*force,ice);
        }
    }
    void MoveLoose(Vector3 at,float radius,float force)
    {
        int n=Physics.OverlapSphereNonAlloc(at,radius,loose,Cover,Ignore);
        moved.Clear();
        for(int i=0;i<n;i++)
        {
            var body=loose[i].attachedRigidbody;
            if(!body || body.isKinematic || !moved.Add(body))continue;
            var v=body.worldCenterOfMass-at;
            if(Physics.Linecast(at,body.worldCenterOfMass,out var block,Cover,Ignore) && block.rigidbody!=body)continue;
            var push=v.normalized*force+Up*Abs(force)*.27f;
            Debris.Strike(body,loose[i].ClosestPoint(at),push*Clamp01(1-v.magnitude/radius));
        }
    }
    void StrikeSurface(Shot s,Collider surface,Vector3 point,Vector3 normal)
    {
        using var contact=FieldAllocations.In(FieldAllocations.Area.Impact);
        var mob=hunt.Owner(surface);
        s.at=point;s.normal=normal;s.impact=s.age;s.hit=true;
        Contact=s.at;
        var origin=s.at+s.normal*.078f;
        if(s.art==Orbit)
        {
            Radial(s,origin,3.8f,SpellDamage.Orbit,-5.8f,1.52f);
            MoveLoose(origin,3.8f,-5);
            props.Burst(origin,-s.dir,3.8f,new(Orbit,SpellDamage.Orbit,s.power));
        }
        else if(mob!=null)
        {
            float damage=s.art==Lance?SpellDamage.Lance:SpellDamage.Spring;
            Strike(s,mob,damage,s.dir*.62f,target:surface);
        }
        else if(surface.attachedRigidbody is Rigidbody body && !body.isKinematic)
            Debris.Strike(body,s.at,s.dir*(s.art==Lance?3.6f:1.86f));
        // Resolve the wave against what the bolt struck. Cutting first
        // leaves a loose plug between the rune and its surface, which
        // would shield the very wall carrying the rune from the blast.
        using(FieldAllocations.In(FieldAllocations.Area.Contact))
            reactions.Touch(s.art,origin,s.power,mob,s.art==Orbit?3.8f:0,s.stroke,mob==null?surface:null,normal);
        if(mob==null && s.art!=Orbit)
            props.Focus(surface,s.at,s.dir,new(s.art,s.art switch {
                Lance=>SpellDamage.Lance,Razor=>SpellDamage.Razor,_=>SpellDamage.Spring},s.power));
        using var sound=FieldAllocations.In(FieldAllocations.Area.Audio);
        audio.Play(s.art switch {
            Spring=>WorldAudio.Cue.StepGrass,Lance=>WorldAudio.Cue.StoneBlow,
            Razor=>WorldAudio.Cue.WingAir,_=>WorldAudio.Cue.ChoirBell},s.at,.61f,
            s.art switch {Spring=>1.59f,Lance=>1.38f,Razor=>1.51f,_=>.56f});
    }
    void Slice(Shot s,Hunt.Mob m)
    {
        if(m==null || s.struck.Contains(m) || Vector3.Dot(m.Center-s.start,s.dir)<-.04f || !Exposed(m,s.at))return;
        s.struck.Add(m);
        Strike(s,m,SpellDamage.Razor,s.dir*1.12f);
        reactions.Touch(s.art,m.Center,s.power,m,cast:s.stroke);
        Contact=m.Center;
        audio.Play(WorldAudio.Cue.WingAir,m.Center,.53f,1.23f);
    }
    // A sphere sweep does not report colliders already touching the
    // starting volume. A point-blank hit and a foe who has just stepped
    // into the path of the travelling crescent both need that volume.
    bool Overlapping(Shot s,float radius)
    {
        int count=Physics.OverlapSphereNonAlloc(s.at,radius,loose,1<<12,Ignore);
        float nearest=float.PositiveInfinity;
        Collider best=null;
        Vector3 point=default;
        for(int i=0;i<count;i++)
        {
            Collider col=loose[i];
            var m=hunt.Owner(col);
            if(m==null || !m.Alive || Vector3.Dot(m.Center-s.start,s.dir)<-.04f)continue;
            if(s.art==Razor){Slice(s,m);continue;}
            var p=col.ClosestPoint(s.at);
            float distance=(p-s.at).sqrMagnitude;
            if(distance>=nearest || !Exposed(m,s.at))continue;
            best=col;nearest=distance;point=p;
        }
        if(!best)return false;
        StrikeSurface(s,best,point,nearest<.00001f?-s.dir:(s.at-point).normalized);
        return true;
    }
    void Fly(Shot s)
    {
        float range=s.art switch {Orbit=>36f,Razor=>39f,Lance=>58f,_=>52f};
        float velocity=s.art switch {Orbit=>32f,Razor=>43f,Lance=>59f,_=>50f};
        float goal=Min(range,s.age*velocity),step=goal-s.distance;
        if(step<=0)return;
        int mask=s.art==Razor?Cover:World;
        float radius=s.art==Orbit?.26f:.157f;
        if(Overlapping(s,s.art==Razor?1.12f:radius))return;
        bool hit=Physics.SphereCast(s.at,radius,s.dir,out var h,step,mask,Ignore);
        // The centre ray handles a muzzle already touching a wall.
        if(s.distance==0 && Physics.Raycast(s.at,s.dir,out var face,hit?h.distance:step,mask,Ignore))
        {
            h=face;hit=true;
        }
        if(s.art==Razor)
        {
            int count=Physics.SphereCastNonAlloc(s.at,1.12f,s.dir,sweep,hit?h.distance:step,1<<12,Ignore);
            for(int i=0;i<count;i++)Slice(s,hunt.Owner(sweep[i].collider));
        }
        float travel=hit?h.distance:step;
        float energy=s.art switch {Lance=>SpellDamage.Lance,Razor=>SpellDamage.Razor,
            Orbit=>SpellDamage.Orbit,_=>SpellDamage.Spring};
        using(FieldAllocations.In(FieldAllocations.Area.Sweep))
            props.CutGrowth(s.at,s.at+s.dir*travel,s.art==Razor?.67f:radius,new(s.art,energy,s.power));
        s.distance+=travel;
        if(hit)
        {
            // At a shallow groove a swept sphere can touch the lip first.
            // Its reported normal points back at the sphere centre rather
            // than out of the plank. Seat the rune on the actual face when
            // the centre line hits the same patch of the same collider.
            if(h.collider is MeshCollider && Vector3.Dot(h.normal,s.dir)<-.90f &&
                h.collider.Raycast(new Ray(s.at,s.dir),out var faceHit,travel+radius+.016f) &&
                Vector3.Dot(faceHit.normal,s.dir)<-.98f &&
                (faceHit.point-h.point).sqrMagnitude<.042f*.042f)h=faceHit;
            StrikeSurface(s,h.collider,h.point,h.normal);
        }
        else
        {
            s.at=s.start+s.dir*s.distance;
            if(goal>=range)s.impact=s.age;
        }
    }
    void Impact(Shot s)
    {
        s.impact=s.age;s.hit=true;
        Contact=s.at;
        bool star=s.art==Meteor;
        var mid=s.at+Up*.47f;
        float radius=star?7.4f:4.1f;
        Radial(s,mid,radius,star?SpellDamage.Meteor:SpellDamage.Brand,star?10:6,star?7:4);
        MoveLoose(mid,radius,star?12:5);
        props.Burst(s.at,s.dir,radius,new(s.art,star?SpellDamage.Meteor:SpellDamage.Brand,s.power),splitStones:!star);
        if(star)
        {
            for(int i=stones.Count-1;i>=0;i--)
            {
                var stone=stones[i];
                if(!stone.body || (stone.body.worldCenterOfMass-mid).sqrMagnitude>24)continue;
                if(stone.Shatter((Up+s.dir*.5f).normalized,s.dir*9,stones,s.at))stones.RemoveAt(i);
            }
        }
        reactions.Touch(s.art,mid,s.power,area:radius,cast:s.stroke);
        audio.Play(WorldAudio.Cue.StoneBlow,s.at,1,star?.58f:.94f);
        audio.Play(WorldAudio.Cue.WingAir,s.at,.94f,star?.45f:.82f);
    }
    void Mine(Shot s)
    {
        if(s.age<.24f)return;
        if(s.age>=7.2f){Impact(s);return;}
        var mid=s.at+Up*.75f;
        for(int i=0;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            if((m.Center-mid).sqrMagnitude<=6.76f && Exposed(m,mid)){Impact(s);return;}
        }
    }
    void Squall(Shot s)
    {
        while(s.pulses<SpellDamage.Showers && s.age>=.37f+s.pulses*.36f)
        {
            s.pulses++;
            var at=s.at+Up*.76f;
            Contact=s.at;
            Radial(s,at,RainRadius,SpellDamage.Rain,0,0,1.62f);
            if(!Physics.Raycast(at,Up,7,Cover,Ignore))
            {
                props.Burst(at,-Up,RainRadius,new(Rain,SpellDamage.Rain,s.power));
                reactions.Touch(s.art,at,s.power,area:RainRadius,cast:s.stroke);
            }
            audio.Play(WorldAudio.Cue.Chitin,at,.39f,1.22f-.054f*s.pulses);
        }
    }
    void Cone(Shot s)
    {
        float front=Min(WaveRange,s.age*34f);
        s.at=s.start+s.dir*front;
        for(int j=0;j<hunt.Count;j++)
        {
            var m=hunt.At(j);
            if(!m.Alive || !m.root.gameObject.activeSelf || s.struck.Contains(m))continue;
            var delta=m.Center-s.start;
            if(delta.sqrMagnitude>front*front || Vector3.Dot(delta.normalized,s.dir)<.74f || !Exposed(m,s.start))continue;
            s.struck.Add(m);
            Strike(s,m,SpellDamage.Thunder,delta.normalized*9.8f,4.5f);
            reactions.Touch(s.art,m.Center,s.power,m,cast:s.stroke);
            Contact=m.Center;
        }
        if(front>=WaveRange)
        {
            s.impact=s.age;
            props.Burst(s.start,s.dir,WaveRange,new(Thunder,SpellDamage.Thunder,s.power),cone:.74f,ground:false);
            if(Physics.Raycast(s.start,s.dir,out var h,WaveRange,Cover,Ignore))
            {
                reactions.Touch(s.art,h.point+h.normal*.11f,s.power,cast:s.stroke,surface:h.collider,normal:h.normal);
                MoveLoose(h.point+h.normal*.3f,4,5);
            }
        }
    }
    internal void Tick(int holding,float charge,Ray ray,Vector3 palm)
    {
        Kick=lumens=0;Active=0;
        if(holding>=Lance && charge>0)Gather(holding,charge,ray,palm);
        foreach(var s in shots)
        {
            if(!s.live)continue;
            using var projectile=FieldAllocations.Shot(s.art);
            s.age+=Time.deltaTime;
            if(!s.Ended)
            {
                switch(s.art)
                {
                    case Meteor:if(s.age>=FallTime)Impact(s);break;
                    case Brand:Mine(s);break;
                    case Rain:Squall(s);if(s.age>2.48f)s.live=false;break;
                    case Thunder:Cone(s);break;
                    default:Fly(s);break;
                }
            }
            if(s.Ended && s.After>(s.art switch {Meteor=>2f,Brand=>1.1f,Thunder=>.37f,_=>.61f}))s.live=false;
            if(!s.live)continue;
            Active++;
            using(FieldAllocations.Draw(s.art))Draw(s);
        }
        Flush();
    }
    void Flush()
    {
        arc.Flush();skin.Flush();frost.Flush();air.Flush();
        Shader.SetGlobalVector("_OrraCast",new Vector4(lamp.x,lamp.y,lamp.z,lumens));
        Shader.SetGlobalColor("_OrraTint",colour);
    }
    internal void Clear()
    {
        foreach(var s in shots){s.live=false;s.struck.Clear();}
        Released=Active=0;
        Kick=lumens=0;
        Flush();
    }
}

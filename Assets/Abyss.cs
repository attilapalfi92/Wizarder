using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// All five casts commit their own paths. The charge preview cannot alter
// physics, and pulling a body never changes its gravity or kinematic flags.
internal sealed partial class Abyss
{
    sealed class CastState
    {
        public int kind,seed,stage,stroke;
        public float age,travel,impact,power,height,landing;
        public Vector3 origin,at,dir;
        public readonly Vector3[] vents=new Vector3[5];
        public int activeVents;
        public TideLane tide;
        public readonly HashSet<Hunt.Mob> struck=new();
        public readonly HashSet<Rigidbody> moved=new();
    }
    readonly List<CastState> slots=new();
    readonly Transform eye;
    readonly Breakables props;
    readonly Hunt hunt;
    readonly WorldAudio audio;
    List<Stone> pieces;
    readonly Collider[] nearby=new Collider[512];
    readonly HashSet<Rigidbody> loose=new();
    const int Scenery=Physics.DefaultRaycastLayers & ~(1<<12);
    static readonly Vector3 Up=Vector3.up;
    int sequence;
    internal float Kick {get;private set;}

    internal Abyss(Transform eye,Breakables props,WorldAudio audio)
    {
        this.eye=eye;this.props=props;this.hunt=props.hunt;this.audio=audio;
        arcs=new SpellMesh("Arc",eye);
        shale=new SpellMesh("AbyssShale",eye);
    }
    internal void Bind(Paving paving,List<Stone> pieces){props.paving??=paving;this.pieces=pieces;}
    static Vector3 Flat(Vector3 v)=>new(v.x,0,v.z);
    static Vector3 Ground(Vector3 p)=>new(p.x,Marches.Height(p.x,p.z),p.z);
    static float Ease(float t)=>SmoothStep(0,1,t);
    static bool Live(Hunt.Mob m)=>m.Alive && m.root.gameObject.activeSelf;
    static Vector3 Target(Ray ray,float range=43)
    {
        if(Physics.Raycast(ray,out var hit,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            return hit.point+hit.normal*.07f;
        return ray.GetPoint(range);
    }
    Vector3 Preview(Ray ray,bool vent=false)
    {
        bool touch=Physics.Raycast(ray,out var hit,43,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        var at=touch?hit.point+hit.normal*.07f:ray.GetPoint(43);
        // The canopy sits over the selected object, even if the reticle is
        // pointed at a tall statue or a flying creature instead of its feet.
        var floor=Ground(at);
        if(!touch)
        {
            if(at.y>floor.y+.1f)floor.y=Hunt.Support(at,at.y);
            return floor;
        }
        var mob=hit.collider.gameObject.layer==12?hunt.Owner(hit.collider):null;
        if(vent && mob!=null)
        {
            // Anchor beneath the aimed creature, including when the tip
            // of its shield or wing reaches over the edge of the span.
            at=mob.root.position;
            at.y=Hunt.Support(at,at.y-Hunt.Hover(mob)-mob.altitude);
            return at;
        }
        // Retain the height limit for distant spires but let a guard on
        // a high bridge be targeted as readily as one on the sand.
        float baseY=at.y>floor.y+16?Hunt.Support(at,at.y):floor.y;
        at.y=Clamp(at.y,floor.y,baseY+16);
        return at;
    }
    float Ceiling(Vector3 at)=>at.y-Ground(at).y+Clamp(Vector3.Distance(eye.position,at)*.345f,1.68f,4.72f);
    Vector3 Seed(Ray ray)
    {
        var offset=eye.forward*1.74f+eye.right*.51f-eye.up*.31f;
        if(Physics.Raycast(ray,out var focus,3.22f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            offset=Vector3.Lerp(focus.distance*.42f*ray.direction,offset,Ease((focus.distance-1.51f)/1.71f));
        if(Physics.SphereCast(ray.origin,.26f,offset.normalized,out var cover,offset.magnitude))
            offset=offset.normalized*Max(0,cover.distance-.04f);
        return ray.origin+offset;
    }
    Vector3 Facing(Ray ray)
    {
        var forward=Flat(ray.direction).normalized;
        if(forward.sqrMagnitude<.1f)forward=Flat(eye.forward).normalized;
        return forward.sqrMagnitude>.1f?forward:Vector3.forward;
    }
    internal void Cast(int kind,Ray ray,Vector3 feet,Vector3 tip,float power)
    {
        var s=slots.Find(c=>c.kind<0);
        if(s==null)slots.Add(s=new CastState());
        s.kind=kind;s.seed=++sequence*127;s.power=power;
        s.stroke=props.reactions.Stroke();
        s.struck.Clear();s.moved.Clear();
        s.age=s.travel=0;s.impact=-1;s.stage=0;
        s.dir=Facing(ray);
        s.origin=feet;
        switch(kind)
        {
            case 0:
                s.at=s.origin=Seed(ray);
                var delta=Target(ray,47)-s.at;
                s.dir=Vector3.Dot(delta,ray.direction)>.01f?delta.normalized:ray.direction;
                break;
            case 1:
                s.at=Preview(ray);
                s.height=Ceiling(s.at);
                s.landing=Hunt.Support(s.at,s.at.y);
                break;
            case 2:s.at=feet;break;
            case 3:
                (s.tide??=new TideLane()).Trace(feet,s.dir);
                s.at=s.tide.At(1.5f);
                break;
            case 4:
                s.origin=tip;
                s.at=Preview(ray,true);
                s.impact=.13f+Vector3.Distance(s.at,tip)*.012f;
                s.activeVents=Fissure(s.at,s.dir,s.vents);
                break;
        }
    }
    internal void Tick(int holding,float charge,Ray ray,Vector3 feet,Vector3 tip)
    {
        Kick=0;
        BeginFrame();
        if(holding>=0 && charge>.005f)Gather(holding,charge,ray,feet,tip);
        foreach(var s in slots)
        {
            if(s.kind<0)continue;
            float dt=Time.deltaTime;
            s.age+=dt;
            bool done=s.kind switch
            {
                0=>Singularity(s,dt),
                1=>Press(s),
                2=>Wildfire(s),
                3=>Undertow(s),
                _=>Choir(s)
            };
            if(done)s.kind=-1;
        }
        EndFrame();
    }
    internal void Clear()
    {
        foreach(var s in slots){s.kind=-1;s.struck.Clear();s.moved.Clear();}
        loose.Clear();Kick=0;
        BeginFrame();EndFrame();
    }

    // Snapshot the loose bodies once, even for trees with several colliders.
    // Paving can contribute 256 static shapes, so leave room for the debris.
    void Bodies(Vector3 at,float radius)
    {
        loose.Clear();
        int n=Physics.OverlapSphereNonAlloc(at,radius,nearby,~(1<<12),QueryTriggerInteraction.Ignore);
        for(int j=0;j<n;j++)
        {
            var b=nearby[j].attachedRigidbody;
            if(b && !b.isKinematic && (b.worldCenterOfMass-at).sqrMagnitude<radius*radius)loose.Add(b);
        }
    }
    void Split(Vector3 point,Vector3 force,float radius)
    {
        if(pieces==null)return;
        for(int i=pieces.Count-1;i>=0;i--)
        {
            var rock=pieces[i];
            var center=rock.body.worldCenterOfMass;
            if((center-point).sqrMagnitude>radius*radius)continue;
            var normal=(Up+new Vector3(.48f,0,.27f)*(i%2==0?1:-1)).normalized;
            if(rock.Shatter(normal,force,pieces,point))pieces.RemoveAt(i);
        }
    }
    void BreakAt(Vector3 point,Vector3 force,SpellLoad load,float radius=2.8f,float height=0)
    {
        props.Burst(height>0?Ground(point):point,force.normalized,radius,load,height,splitStones:false);
        Split(height>0?Ground(point)+Up*1.8f:point,force,radius+.7f);
    }
    void Hit(Hunt.Mob m,Vector3 force,float damage,float power)
    {
        hunt.Hit(m.hitbox,RoundToInt(damage*power),force.normalized);
        if(!m.Alive)return;
        m.drift=Flat(force)*(Sqrt(power)*m.ControlFactor);
        if(force.y!=0)m.Lift(force.y*Sqrt(power));
    }
    static bool Covered(Vector3 from,Hunt.Mob m)=>
        Physics.Linecast(from,m.Center,Scenery,QueryTriggerInteraction.Ignore);
    static bool Sheltered(Vector3 from,Rigidbody b)=>
        Physics.Linecast(from,b.worldCenterOfMass,1<<11,QueryTriggerInteraction.Ignore);
    void Sound(WorldAudio.Cue cue,Vector3 at,float volume,float rate)=>audio.Play(cue,at,volume,rate);
    void Recoil(float t,float amount)=>Kick=Max(Kick,amount*Exp(-9*t));

    bool Singularity(CastState s,float dt)
    {
        if(s.impact<0)
        {
            float distance=Min(dt*22,47-s.travel);
            bool touch=Physics.SphereCast(s.at,.23f,s.dir,out var hit,distance,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            s.travel+=touch?hit.distance:distance;
            s.at=s.origin+s.dir*s.travel;
            if(touch || s.travel>=46.99f)
            {
                s.impact=s.age;
                if(touch)
                {
                    BreakAt(hit.point,Up*2.3f,new(Grimoire.Hole,SpellDamage.Hole,s.power));
                    s.at=hit.point+hit.normal*.53f+Up*.72f;
                }
                Sound(WorldAudio.Cue.WingAir,s.at,.79f,.53f);
                props.reactions.Touch(Grimoire.Hole,s.at,s.power,area:4,cast:s.stroke);
            }
        }
        float t=s.impact<0?-1:s.age-s.impact;
        float growth=t<0?0:Ease(t/.33f);
        float reach=t<0?3.1f:4+4.3f*growth;
        float collapse=Ease((t-1.56f)/.28f);
        if(t<1.84f)
        {
            Bodies(s.at,reach);
            foreach(var b in loose)
            {
                if(Sheltered(s.at,b))continue;
                var to=s.at-b.worldCenterOfMass;
                var spin=Vector3.Cross(Up,to).normalized;
                // Accelerate toward the orbit, then drain angular momentum.
                float r=to.magnitude;
                var v=Vector3.ClampMagnitude(to*5.6f,14f)+spin*(Min(6,r*3)*(1-collapse));
                var accel=(v-b.linearVelocity)*7.7f-Physics.gravity;
                b.linearVelocity+=Vector3.ClampMagnitude(accel,67*s.power)*dt;
            }
            for(int j=0;j<hunt.Count;j++)
            {
                var m=hunt.At(j);
                if(!Live(m))continue;
                var to=s.at-m.Center;
                if(to.sqrMagnitude>reach*reach || Covered(s.at,m))continue;
                if(s.struck.Add(m))hunt.Hit(m.hitbox,RoundToInt(SpellDamage.Hole*s.power),to.normalized);
                props.reactions.Touch(Grimoire.Hole,m.Center,s.power,m,cast:s.stroke);
                if(!m.Alive)continue;
                m.Restrain(.14f);
                m.drift=Vector3.ClampMagnitude(Flat(to)*4.8f,9*Sqrt(s.power))*m.ControlFactor;
                m.Lift(Clamp(to.y*5.4f,-6,6));
            }
        }
        if(t>=1.84f && s.stage==0)
        {
            s.stage=1;
            Sound(WorldAudio.Cue.StoneBlow,s.at,.84f,.58f);
            props.Burst(s.at,-Up,4,new(Grimoire.Hole,SpellDamage.Collapse,s.power));
            for(int j=0;j<hunt.Count;j++)
            {
                var m=hunt.At(j);
                if(!Live(m) || (m.Center-s.at).sqrMagnitude>16 || Covered(s.at,m))continue;
                Hit(m,(s.at-m.Center).normalized*2,SpellDamage.Collapse,s.power);
            }
        }
        if(t>=0)Recoil(t,.37f);
        if(t>=1.84f)Recoil(t-1.84f,.95f);
        Hole(s,t,growth,collapse);
        return t>2.44f;
    }

    const float CrushTime=.58f,CrushRadius=4.55f;
    bool Press(CastState s)
    {
        float t=s.age-CrushTime;
        var floor=Ground(s.at);
        if(t>=0 && s.stage==0)
        {
            s.stage=1;
            var point=s.at;
            props.reactions.Touch(Grimoire.Crush,point+Up*.14f,s.power,area:CrushRadius,cast:s.stroke);
            Sound(WorldAudio.Cue.StoneBlow,point,1,.68f);
            Sound(WorldAudio.Cue.Chitin,point,.45f,.57f);
            // Damage spans the full column, including elevated platforms.
            float height=s.height+.36f;
            var mid=floor+Up*(height*.5f);
            for(int i=0;i<hunt.Count;i++)
            {
                var m=hunt.At(i);
                if(!Live(m))continue;
                var p=m.hitbox.bounds.ClosestPoint(mid);
                if(Flat(p-mid).sqrMagnitude>CrushRadius*CrushRadius ||
                    p.y<floor.y-.6f || p.y>floor.y+height)continue;
                Hit(m,-Up*22,SpellDamage.Crush,s.power);
            }
            BreakAt(point,-Up*16*s.power,new(Grimoire.Crush,SpellDamage.Crush,s.power),CrushRadius,height);
            Bodies(mid,height*.5f+CrushRadius);
            foreach(var b in loose)
            {
                var d=b.worldCenterOfMass-mid;
                if(Flat(d).sqrMagnitude>CrushRadius*CrushRadius || Abs(d.y)>height*.5f+.45f)continue;
                b.linearVelocity=Flat(b.linearVelocity)*.24f-Up*(17*Sqrt(s.power));
            }
        }
        if(t>=0)Recoil(t,1);
        Canopy(s.at,1,s.age,s.seed,s.height,s.landing);
        return t>1.21f;
    }

    static float Radius(float t)=>2.64f+8.7f*(1-Exp(-Max(0,t)*1.78f));
    bool Wildfire(CastState s)
    {
        float t=s.age,r=Radius(t);
        if(t<1.72f)
        {
            if(s.stage==0)
            {
                s.stage=1;
                Sound(WorldAudio.Cue.WingAir,s.at,.74f,.74f);
            }
            // Burn the newly reached annulus once as the hot front passes.
            if(r>=s.travel+.66f || s.travel<10.7f && t>1.62f)
            {
                var wave=new SpellLoad(Grimoire.Crown,Lerp(SpellDamage.Crown,SpellDamage.CrownEdge,r/11),s.power);
                props.Burst(s.at+Up*.84f,Vector3.zero,r,wave,ground:false,inner:s.travel==0?-1:s.travel);
                props.GroundImpact(s.at,r,wave);
                s.travel=r;
            }
            for(int j=0;j<hunt.Count;j++)
            {
                var m=hunt.At(j);
                if(!Live(m) || s.struck.Contains(m))continue;
                var v=m.Center-s.at;
                float d=Flat(v).magnitude;
                if(d>r+.38f || Abs(v.y)>5.6f || Covered(s.at+Up*1.3f,m))continue;
                s.struck.Add(m);
                Hit(m,Flat(v).normalized*6+Up*3.8f,Lerp(SpellDamage.Crown,SpellDamage.CrownEdge,d/11),s.power);
                props.reactions.Touch(Grimoire.Crown,m.Center,s.power,m,cast:s.stroke);
            }
            Bodies(s.at+Up*1.6f,r+.85f);
            props.reactions.Touch(Grimoire.Crown,s.at+Up*.77f,s.power,area:r,cast:s.stroke);
            foreach(var b in loose)
            {
                var v=b.worldCenterOfMass-s.at;
                if(Abs(v.y)>5.6f || s.moved.Contains(b) || Sheltered(s.at+Up*.84f,b))continue;
                s.moved.Add(b);
                b.linearVelocity+=Debris.Transfer(b,(Flat(v).normalized*10+Up*5)*s.power);
            }
        }
        Recoil(t,.55f);
        Ring(s.at,r,1,t,s.seed);
        return t>2.54f;
    }

    bool Undertow(CastState s)
    {
        float t=s.age;
        float limit=s.tide.Length;
        float front=Min(limit,1.5f+t*20);
        s.at=s.tide.At(front);
        if(t<=1.35f || s.stage<5)
        {
            props.reactions.Touch(Grimoire.Reverse,s.at+Up*.8f,s.power,area:3.45f,cast:s.stroke);
            // Spend each pulse at its actual station even on slow frames.
            // A parapet receives the final blow, not five superposed hits.
            while(s.stage<5 && front>=Min(limit,4+s.stage*5))
            {
                float station=Min(limit,4+s.stage*5);
                var p=s.tide.At(station);
                s.stage++;
                props.Burst(p+Up*.4f,Up,3.43f,new(Grimoire.Reverse,SpellDamage.Reverse,s.power));
                Split(p+Up*1.5f,Up*17,2.6f);
                Sound(WorldAudio.Cue.Chitin,p,.37f,.67f+s.stage*.068f);
                if(station>=limit-1.5f)s.stage=5;
            }
            for(int j=0;j<hunt.Count;j++)
            {
                var m=hunt.At(j);
                if(!Live(m) || s.struck.Contains(m))continue;
                if(!s.tide.Reaches(m.Center,front))continue;
                s.struck.Add(m);
                Hit(m,Up*9.3f+s.dir*3.8f,SpellDamage.Reverse,s.power);
            }
            Bodies(s.at+Up,5.7f);
            foreach(var b in loose)
            {
                if(!s.tide.Reaches(b.worldCenterOfMass,front) || !s.moved.Add(b))continue;
                b.linearVelocity=(s.dir*4.8f+Up*9.6f)*Sqrt(s.power);
            }
        }
        if(t>=1.43f && s.stage<6)
        {
            s.stage=6;
            foreach(var b in s.moved)
                if(b && b.gameObject.activeSelf && !b.isKinematic)b.linearVelocity+=s.dir*(12*Sqrt(s.power));
            foreach(var m in s.struck)
                if(m.Alive && (m.Airborne || m.flight!=null))Hit(m,s.dir*9-Up*4,SpellDamage.Drop,s.power);
            Sound(WorldAudio.Cue.WingAir,s.at,.66f,.67f);
        }
        if(t>=1.43f)Recoil(t-1.43f,.45f);
        Tide(s);
        return t>2.56f;
    }

    bool Choir(CastState s)
    {
        float t=s.age-s.impact;
        if(t<0)Fuse(s,t);
        for(int j=0;j<s.vents.Length;j++)
        {
            if((s.activeVents&(1<<j))==0)continue;
            float age=t-j*.151f;
            var p=s.vents[j];
            if(age>=0 && s.stage<=j)
            {
                s.stage=j+1;
                props.reactions.Touch(Grimoire.Magma,p+Up*.3f,s.power,cast:s.stroke);
                Sound(WorldAudio.Cue.StoneBlow,p,.51f,.79f+j*.081f);
                var packet=new SpellLoad(Grimoire.Magma,SpellDamage.Magma,s.power);
                if(j==0)BreakAt(p,Up*11*s.power,packet,2);
                else props.Burst(p+Up*.17f,Up,2.47f,packet);
                for(int i=0;i<hunt.Count;i++)
                {
                    var m=hunt.At(i);
                    if(!Live(m) || s.struck.Contains(m))continue;
                    var v=m.Center-p;
                    if(v.y<-.68f || v.y>6 || Flat(v).sqrMagnitude>6.25f || Covered(p+Up*.39f,m))continue;
                    s.struck.Add(m);
                    Hit(m,Up*7+Flat(v).normalized*3,SpellDamage.Magma,s.power);
                }
                Bodies(p+Up*1.4f,2.64f);
                foreach(var b in loose)
                {
                    if(s.moved.Contains(b) || Sheltered(p+Up*.39f,b))continue;
                    s.moved.Add(b);
                    b.linearVelocity+=Debris.Transfer(b,(Up*12+Flat(b.worldCenterOfMass-p)*2)*s.power);
                }
            }
            if(age>=0)Recoil(age,j==0?.66f:.35f);
            if(age>-.23f && age<2.1f)Erupt(p,age,s.seed+j*73,j==0?1:.77f);
        }
        return t>2.74f;
    }
}

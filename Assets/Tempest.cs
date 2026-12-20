using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Projectiles own their committed paths. Only the live funnel reads fresh aim.
internal sealed class Tempest
{
    const int Tide=0, Shear=1, Spire=2, Wake=3, Echo=4;
    const int World=Physics.DefaultRaycastLayers, Cover=World & ~(1<<12);
    const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
    const float Pace=22, Gap=1.34f, Clap=.33f;
    sealed class Shot
    {
        public int kind,seed,count,stroke;
        public Vector3 start,tip,dir,at,normal;
        public float born,end,power,distance,next;
        public bool live,ended,hit,clapped;
        public Hunt.Mob echo;
        public readonly Vector3[] marks=new Vector3[20];
        public readonly HashSet<Hunt.Mob> touched=new();
        public readonly List<Breakables.Part> sever=new();
        public void Stop(float t){ended=true;end=t;}
    }

    readonly List<Shot> shots=new();
    readonly Collider[] nearby=new Collider[96];
    readonly Debris.Shock shock=new();
    readonly HashSet<Rigidbody> bodies=new();
    readonly WorldAudio audio;
    readonly Breakables props;
    readonly TempestArt art;
    int serial;
    float brightness;
    Vector3 lamp;
    Color hue;
    internal float Kick {get;private set;}
    internal Vector3 FunnelRoot {get;private set;}

    internal Tempest(Transform eye,Breakables props,WorldAudio audio)
    {
        this.props=props;
        this.audio=audio;
        art=new TempestArt(eye);
    }

    internal void Cast(int kind,Ray ray,Vector3 feet,Vector3 tip,float power)
    {
        Shot s=null;
        foreach(var candidate in shots)if(!candidate.live){s=candidate;break;}
        if(s==null){s=new Shot();shots.Add(s);}
        s.live=true;s.ended=s.hit=s.clapped=false;
        s.touched.Clear();s.echo=null;
        s.kind=kind;s.power=power;s.seed=++serial*149;
        s.stroke=props.reactions.Stroke();
        s.born=SpellClock.Now;s.count=0;s.distance=s.next=0;
        s.tip=tip;s.at=s.start=ray.origin;s.dir=ray.direction;
        if(kind==Echo)Ricochet(s);
        if(kind==Spire || kind==Wake)
        {
            s.at=s.start=feet;
            var flat=Vector3.ProjectOnPlane(s.dir,Vector3.up).normalized;
            s.dir=flat.sqrMagnitude>.1f?flat:Vector3.forward;
        }
    }

    void Light(int kind,Vector3 at,float level)
    {
        if(level<=brightness)return;
        brightness=level;lamp=at;hue=TempestArt.Tint(kind);
    }

    void Touch(Collider col,Vector3 at,Vector3 force,SpellLoad load)
    {
        var body=col.attachedRigidbody;
        if(body && !body.isKinematic)Debris.Strike(body,at,force);
        if(col.gameObject.layer!=12)props.Focus(col,at,force.normalized,load);
    }

    void Fly(Shot s,float t)
    {
        bool water=s.kind==Tide;
        float range=water?46:56;
        float d=Min(range,t*(water?48:39));
        float step=d-s.distance;
        if(step<=0)return;
        bool found=Physics.SphereCast(s.at,water?.22f:.32f,s.dir,out var hit,step,World,Ignore);
        // A sphere already touching cover can miss that collider on the
        // first sweep. The centre ray still stops an arm's-length shot.
        if(s.distance==0 && Physics.Raycast(s.at,s.dir,out var cover,found?hit.distance:step,World,Ignore))
        {
            hit=cover;found=true;
        }
        props.CutGrowth(s.at,s.at+s.dir*(found?hit.distance:step),water?.22f:.32f,
            water?new(Grimoire.Jet,SpellDamage.Halo*SpellDamage.JetScale,s.power):
                new(Grimoire.Shear,SpellDamage.Shear,s.power));
        if(!found)
        {
            s.at=s.start+s.dir*d;s.distance=d;
            if(d>=range){s.Stop(t);s.normal=-s.dir;}
            return;
        }
        s.at=hit.point;s.normal=hit.normal;
        s.distance=Max(.01f,Vector3.Dot(hit.point-s.start,s.dir));
        s.Stop(t);s.hit=true;
        var col=hit.collider;
        var mob=props.hunt.Owner(col);
        if(water)
        {
            // Pressure breaks the struck surface, carrying loose fragments onward.
            var pulse=s.dir+Vector3.up*.17f;
            props.hunt.Blast(s.at+s.normal*.1f,pulse,SpellDamage.JetScale*s.power);
            if(mob!=null && mob.Alive)
            {
                mob.drift=Vector3.ProjectOnPlane(s.dir,Vector3.up)*(6.7f*Sqrt(s.power)*mob.ControlFactor);
                mob.Lift(2.4f);
            }
            shock.Gather(s.at,3.5f,World,Ignore);
            props.Burst(s.at,pulse,3.5f,new(Grimoire.Jet,SpellDamage.Halo*SpellDamage.JetScale,s.power));
            shock.Apply(s.at,pulse*1.7f,3.5f);
            audio.Play(WorldAudio.Cue.StoneBlow,s.at,.65f,.7f);
            audio.Play(WorldAudio.Cue.WingAir,s.at,.81f,.9f);
        }
        else
        {
            // A short oblique slice at the contact, aligned with the leading vane.
            var side=TempestArt.Vane(s.dir,t);
            var up=Vector3.Cross(s.dir,side);
            if(mob!=null)props.hunt.Hit(col,RoundToInt(SpellDamage.Shear*s.power),s.dir+side*.35f);
            else
            {
                var load=new SpellLoad(Grimoire.Shear,SpellDamage.Shear,s.power);
                props.Gather(s.sever,s.at-s.dir*.2f,s.at+s.dir*.52f,Breakables.HalfWidth);
                for(int i=s.sever.Count-1;i>=0;i--)
                {
                    var p=s.sever[i];
                    if(p.shape==col || p.crown==col)s.sever.RemoveAt(i);
                }
                bool prop=props.SlicePart(col,s.at,s.dir,side,up,side*4+s.dir*4,load);
                props.Strike(s.at-s.dir*.2f,s.dir,side,s.at.y,side*4+s.dir*4,
                    s.sever,distance:.72f,sliceNormal:up,load:load);
                if(!prop)props.Focus(col,s.at,s.dir,load,side);
            }
            audio.Play(WorldAudio.Cue.WingAir,s.at,.86f,1.35f);
        }
        props.reactions.Touch(water?Grimoire.Jet:Grimoire.Shear,s.at+s.normal*.07f,s.power,mob,water?3.75f:0,s.stroke);
    }

    // The first report is instantaneous. Up to three hard surfaces can redirect
    // the pulse, and an intercepted creature carries the delayed second report.
    void Ricochet(Shot s)
    {
        float left=68;
        for(int j=0;j<4 && left>.04f;j++)
        {
            bool contact=Physics.Raycast(s.at,s.dir,out var hit,left,World,Ignore);
            props.CutGrowth(s.at,s.at+s.dir*(contact?hit.distance:left),.135f,
                new(Grimoire.Echo,SpellDamage.Echo+j*SpellDamage.Bounce,s.power));
            if(!contact)
            {
                s.at+=s.dir*left;s.marks[s.count++]=s.at;
                break;
            }
            s.at=s.marks[s.count++]=hit.point;
            left-=hit.distance+.03f;
            s.echo=props.hunt.Owner(hit.collider);
            props.reactions.Touch(Grimoire.Echo,s.at+hit.normal*.065f,s.power,s.echo,cast:s.stroke);
            if(s.echo!=null)
            {
                props.hunt.Hit(hit.collider,RoundToInt((SpellDamage.Echo+j*SpellDamage.Bounce)*s.power),s.dir);
                s.hit=true;
                break;
            }
            audio.Play(WorldAudio.Cue.ChoirBell,s.at,.39f,1.05f+j*.12f);
            Touch(hit.collider,s.at,s.dir*7,new(Grimoire.Echo,SpellDamage.Echo+j*SpellDamage.Bounce,s.power));
            if(j==3 || left<=.04f)break;
            s.dir=Vector3.Reflect(s.dir,hit.normal);
            s.at+=hit.normal*.03f;
        }
    }

    void Report(Shot s,float t)
    {
        if(s.hit && !s.clapped)
        {
            if(s.echo.Alive)s.at=s.echo.Center;
            if(t>=Clap)
            {
                s.clapped=true;
                props.hunt.Blast(s.at,s.dir,SpellDamage.EchoScale*s.power);
                shock.Gather(s.at,4,World,Ignore);
                shock.Apply(s.at,s.dir,4);
                props.Burst(s.at,s.dir,4,new(Grimoire.Echo,SpellDamage.Halo*SpellDamage.EchoScale,s.power));
                audio.Play(WorldAudio.Cue.ChoirBell,s.at,.93f,.59f);
                audio.Play(WorldAudio.Cue.StoneBlow,s.at,.74f,.78f);
            }
        }
        art.Echo(s.tip,s.marks,s.count,s.at,t,s.hit,Clap,s.seed);
        float pulse=Exp(-t*12)+(s.clapped?Exp(-(t-Clap)*11):0);
        Light(Echo,s.at,pulse*4);
        Kick=Max(Kick,.72f*pulse);
        s.live=t<(s.hit?1.11f:.54f);
    }

    // Each crest finds the next patch of ground in front of the last one.
    // A wall terminates the fissure. Each creature can be impaled only once.
    void Ridge(Shot s,float t)
    {
        while(!s.ended && t*Pace>=s.distance+Gap)
        {
            var root=s.at+Vector3.up*.63f;
            bool wall=Physics.Raycast(root,s.dir,out var hit,Gap,Cover,Ignore);
            if(wall)
            {
                Touch(hit.collider,hit.point,s.dir*4+Vector3.up*7,new(Grimoire.Wake,SpellDamage.Wake,s.power));
                s.Stop(t);
            }
            var ahead=root+s.dir*(wall?Max(0,hit.distance-.16f):Gap);
            if(!Physics.Raycast(ahead,Vector3.down,out var ground,2,Cover,Ignore) || ground.normal.y<.53f)
            {
                s.Stop(t);break;
            }
            s.at=s.marks[s.count++]=ground.point;
            s.distance+=Gap;
            if(s.count==s.marks.Length)s.Stop(t);
            if(s.count%4==1)audio.Play(WorldAudio.Cue.Chitin,s.at,.54f,.66f+s.count*.025f);
            var basePoint=s.at+Vector3.up*.34f;
            props.reactions.Touch(Grimoire.Wake,basePoint,s.power,cast:s.stroke);
            props.GroundImpact(s.at,1.13f,new(Grimoire.Wake,SpellDamage.Wake,s.power));
            int n=Physics.OverlapCapsuleNonAlloc(basePoint,s.at+Vector3.up*2.1f,1.34f,nearby,World,Ignore);
            bodies.Clear();
            for(int j=0;j<n;j++)
            {
                var col=nearby[j];
                var mob=props.hunt.Owner(col);
                if(mob!=null && !s.touched.Contains(mob) &&
                    !Physics.Linecast(basePoint,mob.Center,Cover,Ignore))
                {
                    s.touched.Add(mob);
                    props.hunt.Hit(col,RoundToInt(SpellDamage.Wake*s.power),Vector3.up+s.dir*.44f,2.7f);
                    if(mob.Alive)mob.Lift(6.45f);
                }
                var body=col.attachedRigidbody;
                if(body && !body.isKinematic && body.linearVelocity.y<4 &&
                    (!Physics.Linecast(basePoint,body.worldCenterOfMass,out var shield,Cover,Ignore) ||
                        shield.collider.attachedRigidbody==body) && bodies.Add(body))
                    Debris.Strike(body,col.ClosestPoint(basePoint),Vector3.up*8+s.dir*2);
            }
        }
        art.Wake(s.tip,s.dir,s.marks,s.count,t,Gap/Pace,s.seed);
        float fade=s.ended?Exp(-(t-s.end)*4):1;
        Light(Wake,s.at+Vector3.up*.52f,3.3f*fade);
        Kick=Max(Kick,.39f*fade*Abs(Sin(t*PI*Pace/Gap)));
        if(s.ended && t-s.end>1.76f)s.live=false;
    }

    void Funnel(Shot s,float t,bool channel,Ray ray)
    {
        if(!channel && !s.ended)s.Stop(t);
        if(!s.ended)
        {
            // Follow the reticle at finite speed, sweeping across intervening
            // cover when the player flicks between opposite sides of a wall.
            float reach=Physics.Raycast(ray,out var aim,31,World,Ignore)?Max(0,aim.distance-.26f):31;
            var target=ray.GetPoint(reach);target.y=s.at.y;
            var delta=target-s.at;
            float step=Min(delta.magnitude,Time.unscaledDeltaTime*22);
            var root=s.at+Vector3.up*.86f;
            if(Physics.Raycast(root,delta.normalized,out var block,step+.18f,Cover,Ignore))
            {
                step=Max(0,block.distance-.18f);
            }
            var next=root+delta.normalized*step;
            if(Physics.Raycast(next,Vector3.down,out var floor,3,Cover,Ignore))s.at=floor.point;
            if(t>=s.next)
            {
                s.next=t+.105f;
                Vortex(s,Min(1,t*4));
            }
        }
        float force=SmoothStep(0,1,t*3.1f)*(s.ended?1-SmoothStep(0,1,(t-s.end)*2.4f):1);
        if(!s.ended)FunnelRoot=s.at;
        art.Spire(s.at,t,force,s.seed);
        Light(Spire,s.at+Vector3.up,force*2.42f);
        Kick=Max(Kick,.12f*force*(1+Sin(t*31)));
        if(s.ended && force<=0)s.live=false;
    }

    void Vortex(Shot s,float size)
    {
        if(size<=.05f)return;
        var core=s.at+Vector3.up*.76f;
        props.reactions.Touch(Grimoire.Funnel,core,s.power,area:3.76f*size,cast:s.stroke);
        props.Burst(core,Vector3.up,3.76f*size,new(Grimoire.Funnel,SpellDamage.Funnel,s.power),height:5.5f);
        int n=Physics.OverlapCapsuleNonAlloc(core,s.at+Vector3.up*7,3.76f*size,nearby,World,Ignore);
        bodies.Clear();s.touched.Clear();
        for(int j=0;j<n;j++)
        {
            var col=nearby[j];
            var body=col.attachedRigidbody;
            var mob=props.hunt.Owner(col);
            if(mob==null && (!body || body.isKinematic || !bodies.Add(body)))continue;
            var pos=mob!=null?mob.Center:body.worldCenterOfMass;
            var pull=Vector3.ProjectOnPlane(core-pos,Vector3.up);
            float distance=pull.magnitude;
            if(distance>5.5f || Physics.Linecast(core,pos,out var wall,Cover,Ignore) && wall.collider!=col)continue;
            var inward=pull.normalized;
            var swirl=Vector3.Cross(Vector3.up,inward);
            var target=(inward*Clamp((distance-1.18f)*5,-2,8)+swirl*4.8f)*size;
            if(mob!=null)
            {
                if(!s.touched.Add(mob))continue;
                props.hunt.Hit(col,RoundToInt(s.power*(distance>2?SpellDamage.FunnelEdge:SpellDamage.Funnel)),swirl+Vector3.up);
                if(!mob.Alive)continue;
                mob.drift=target*mob.ControlFactor;
                if((mob.flight==null?mob.altitude:pos.y-core.y)<3.8f)mob.Lift(5f);
            }
            else
            {
                target+=Vector3.up*(pos.y<core.y+4?6:1);
                Debris.Strike(body,col.ClosestPoint(core),Vector3.ClampMagnitude(target-body.linearVelocity,4.8f));
            }
        }
    }

    internal void Tick(int holding,float charge,Ray ray,Vector3 feet,Vector3 tip)
    {
        float now=SpellClock.Now;
        Kick=brightness=0;
        if(holding>=0 && charge>0)
        {
            art.Gather(holding,charge,tip,ray.direction,now);
            Light(holding,tip,charge*1.34f);
        }
        foreach(var s in shots)
        {
            if(!s.live)continue;
            float t=now-s.born;
            if(s.kind==Spire){Funnel(s,t,holding==Spire && charge>=1,ray);continue;}
            if(s.kind==Wake){Ridge(s,t);continue;}
            if(s.kind==Echo){Report(s,t);continue;}
            if(!s.ended)Fly(s,t);
            float after=s.ended?t-s.end:0;
            if(s.kind==Tide)
            {
                // Keep the water at the moving mouth of the staff during the
                // wrist stroke. Large turns still leave the shot in the world.
                var delta=tip-s.tip;
                float track=1-SmoothStep(0,1,(delta.magnitude-.81f)*1.53f);
                var nozzle=s.tip+delta*track;
                art.Jet(s.start,nozzle,s.dir,s.distance,s.at,s.normal,t,after,s.hit,s.seed);
            }
            else art.Gale(s.start,s.tip,s.dir,s.distance,s.at,s.normal,t,after,s.hit,s.seed);
            float impact=s.hit?Exp(-after*7):0;
            Kick=Max(Kick,.61f*Exp(-t*12)+impact*.36f);
            Light(s.kind,s.at,s.ended?impact*4:1.84f);
            if(after>(s.kind==Tide?1.29f:.78f))s.live=false;
        }
        Flush();
    }

    void Flush()
    {
        art.Flush();
        Shader.SetGlobalVector("_TempestCast",new Vector4(lamp.x,lamp.y,lamp.z,brightness));
        Shader.SetGlobalColor("_TempestTint",hue);
    }

    internal void Clear()
    {
        foreach(var s in shots){s.live=false;s.touched.Clear();s.echo=null;}
        Kick=brightness=0;
        art.HideSpire();
        Flush();
    }
}

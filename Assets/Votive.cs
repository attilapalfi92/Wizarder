using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed class Votive
{
    const int Cover=Physics.DefaultRaycastLayers & ~(1<<12);
    const int Clutch=SpellDamage.Brood;
    const float Tau=2*PI;
    static readonly Color flame=new(2.7f,.48f,.034f),aqua=new(.084f,.79f,1.26f),pearl=new(.74f,1.15f,1.41f);
    static readonly Vector3 up=Vector3.up;
    static Vector3 Radial(float t)=>new(Cos(t),0,Sin(t));
    readonly Hunt hunt;
    readonly Breakables props;
    readonly Reactions reactions;
    readonly WorldAudio audio;
    readonly SpellMesh light,surface;
    sealed class Moth
    {
        internal Vector3 at,dir,goal;
        internal readonly Vector3[] path=new Vector3[12];
        internal int step,id,stroke;
        internal float previous;
        internal Hunt.Mob prey;
        internal float power,born,hit;
        internal bool live;
    }
    sealed class Bell
    {
        internal readonly List<Hunt.Mob> trapped=new();
        internal Vector3 basePoint;
        internal float born,power;
        internal bool live,popped,marked;
    }
    readonly List<Moth> swarm=new();
    readonly List<Bell> bells=new();
    readonly List<Hunt.Mob> visible=new();
    readonly Vector3[] row=new Vector3[49];
    float intensity;
    Vector3 source;
    Color tint;
    internal float Kick {get;private set;}
    internal Votive(Transform eye,Breakables props,WorldAudio audio)
    {
        this.props=props;hunt=props.hunt;this.audio=audio;reactions=props.reactions;
        light=new SpellMesh("Arc",eye);surface=new SpellMesh("Vesper",eye);
    }
    static Vector3 Mark(Ray ray,float range)
    {
        if(!Physics.Raycast(ray,out var h,range))return ray.GetPoint(range);
        return h.point+h.normal*.09f;
    }
    static Vector3 Basin(Ray ray)
    {
        var point=Mark(ray,34);
        if(Physics.Raycast(point+up*.1f,Vector3.down,out var h,5,Cover))point=h.point;
        return point;
    }
    void Illuminate(Vector3 p,float v,Color hue)
    {
        if(v<=intensity)return;
        intensity=v;source=p;tint=hue;
    }
    internal void Cast(int kind,Ray ray,Vector3 feet,Vector3 tip,float power)
    {
        float now=SpellClock.Now;
        if(kind==Grimoire.Moths)
        {
            visible.Clear();
            // Prefer the reticle, then distribute alternate moths to the flanks.
            var direct=Physics.Raycast(ray,out var h,38)?hunt.Owner(h.collider):null;
            if(direct!=null)visible.Add(direct);
            for(int i=0;i<hunt.Count;i++)
            {
                var m=hunt.At(i);
                if(!m.Alive || !m.root.gameObject.activeSelf || m==direct)continue;
                var d=m.Center-ray.origin;
                if(d.sqrMagnitude>38*38 || Vector3.Dot(ray.direction,d.normalized)<.848f)continue;
                if(!Physics.Linecast(ray.origin,m.Center,Cover))visible.Add(m);
            }
            var goal=Physics.Raycast(ray,out var aim,37)?aim.point-aim.normal*.11f:ray.GetPoint(37);
            int cast=reactions.Stroke();
            for(int j=0;j<Clutch;j++)
            {
                var s=swarm.Find(a=>!a.live);
                if(s==null)swarm.Add(s=new Moth());
                s.live=true;s.id=j;s.power=power;s.step=0;s.hit=-1;s.goal=goal;s.stroke=cast;
                s.previous=s.born=now+j*.027f;
                s.at=Physics.Linecast(ray.origin,tip,Cover)?ray.origin:tip;
                var side=Vector3.Cross(up,ray.direction).normalized;
                s.dir=(ray.direction+side*(2.36f*Sin(2.4f*j))+up*(.77f+.97f*Cos(2.4f*j))).normalized;
                s.prey=visible.Count==0?null:direct!=null && j%2==0?direct:visible[(direct!=null?j/2+1:j)%visible.Count];
            }
            return;
        }
        var b=bells.Find(a=>!a.live);
        if(b==null)bells.Add(b=new Bell());
        b.basePoint=Basin(ray);b.born=now;b.power=power;b.live=true;b.popped=false;b.trapped.Clear();
        b.marked=false;
    }

    void Wing(Vector3 at,Vector3 dir,float time,float size)
    {
        var side=Vector3.Cross(up,dir).normalized;
        var back=Vector3.Cross(dir,side);
        float wingbeat=Sin(time*54+.87f*Sin(time*11));
        for(int sign=-1;sign<=1;sign+=2)
        {
            Vector3 Point(float u,float v)
            {
                float span=.52f+.48f*Sin(PI*u)+.21f*Sin(2*PI*u+.12f)-.23f*Exp(-Pow(13*(u-.58f),2))
                    +.048f*Sin(39*u);
                float angle=.21f+wingbeat*1.03f-.71f*u+.43f*v;
                float tail=Exp(-Pow(21*(u-.91f),2));
                return at+size*((side*(sign*Cos(angle))+back*Sin(angle))*span*v+
                    dir*((.5f-u)*(.53f+.73f*v)-.52f*v*tail+.26f*v*v));
            }
            for(int j=0;j<16;j++)for(int k=0;k<3;k++)
            {
                float u=j/16f,v=k/3f,x=u+1/16f,y=v+1/3f;
                surface.Patch(Point(u,v),Point(x,v),Point(u,y),Point(x,y),new Color(1.57f,.92f,.69f),u,x,v,y,2);
            }
            light.Line(at+dir*size*.23f,at+(dir*.69f+side*sign*.19f)*size,.012f,flame,0);
        }
        light.Glow(at,size*.89f,flame*.32f);
        light.Line(at-dir*.41f*size,at+dir*.3f*size,.049f,flame);
    }
    void Advance(Moth s,float now,float dt)
    {
        float t=now-s.born;
        if(s.prey!=null && s.prey.Alive)s.goal=s.prey.Center;
        var d=s.goal-s.at;
        float speed=Lerp(8.6f,26,SmoothStep(0,1,t/.59f));
        var turn=(d.normalized+Radial(14*t+s.id)*Min(.24f,d.magnitude*.07f)*Cos(s.id*17)).normalized;
        s.dir=Vector3.RotateTowards(s.dir,turn,dt*Lerp(.47f,14,SmoothStep(0,1,(t-.09f)/.27f)),0);
        float travel=Min(speed*dt,d.magnitude);
        s.path[s.step++%s.path.Length]=s.at;
        bool contact=Physics.SphereCast(s.at,.073f,s.dir,out var h,travel);
        props.CutGrowth(s.at,s.at+s.dir*(contact?h.distance:travel),.073f,new(Grimoire.Moths,SpellDamage.Moths,s.power));
        if(contact)
        {
            s.at=h.point;s.hit=now;
            hunt.Hit(h.collider,RoundToInt(SpellDamage.Moths*s.power),s.dir);
            reactions.Touch(Grimoire.Moths,s.at+h.normal*.055f,s.power,hunt.Owner(h.collider),cast:s.stroke);
            if(h.rigidbody && !h.rigidbody.isKinematic)Debris.Strike(h.rigidbody,h.point,s.dir*.92f);
            if(h.collider.gameObject.layer!=12)props.Focus(h.collider,s.at,s.dir,new(Grimoire.Moths,SpellDamage.Moths,s.power));
            if(s.id%3==0)audio.Play(WorldAudio.Cue.Chitin,s.at,.45f,1.32f+.05f*s.id);
        }
        else if(d.sqrMagnitude<.018f || t>2.34f)s.hit=now;
        else s.at+=s.dir*travel;
    }

    void Fly(Moth s,float now)
    {
        float t=now-s.born;
        if(t<0){light.Glow(s.at,.19f,flame*.52f);return;}
        if(s.hit<0 && now>s.previous)
        {
            // A frame hitch used to age the spell without advancing
            // its flight. Sweep the curved path in short intervals,
            // including on frames where a shader is first compiled.
            float end=Min(now,s.born+2.34f);
            float elapsed=end-s.previous;
            int count=Max(1,CeilToInt(elapsed*45));
            float dt=elapsed/count;
            for(int j=1;j<=count && s.hit<0;j++)
                Advance(s,s.previous+dt*j,dt);
            s.previous=end;
            if(t>=2.34f && s.hit<0)s.hit=end;
        }
        float burst=s.hit<0?0:now-s.hit;
        if(burst>.46f){s.live=false;return;}
        float fade=Exp(-11*burst);
        var a=s.at;
        for(int k=0;k<Min(s.step,s.path.Length);k++)
        {
            float q=1-(k+.5f)/s.path.Length;
            var p=s.path[(s.step-1-k)%s.path.Length];
            light.Line(a,p,.067f*q,flame*(q*fade*.38f),.72f);
            light.Glow(p-up*(1-q)*.52f,.032f+q*.028f,flame*(fade*q));
            light.Glow(p,.32f,flame*(.12f*fade*q),1,true);a=p;
        }
        if(s.hit<0)Wing(s.at,s.dir,t+s.id*.29f,.314f+.061f*Sin(s.id*8));
        else
        {
            light.Glow(s.at,1.02f*fade+.32f,flame*(fade*1.4f));
            for(int j=0;j<29;j++)
            {
                var v=Radial(2.4f*j+s.id)*(1+j%6)+up*(2.9f+3.9f*Cos(j))-s.dir*1.27f;
                var p=s.at+v*burst-up*burst*burst*6;
                light.Line(p,p-v*.035f,.033f,flame*(fade*2),0);
            }
        }
        Illuminate(s.at,s.hit<0?.91f:3.8f*fade,flame);
    }

    void Globe(Vector3 center,float r,float time,float opacity)
    {
        if(r<.04f)return;
        var color=new Color(1,1,1,opacity);
        for(int j=0;j<=26;j++)
        {
            float v=j/26f,b=PI*v;
            Vector3 last=default,prior=default;
            for(int i=0;i<=48;i++)
            {
                float u=i/48f,a=Tau*u;
                float ripple=Sin(b)*(.047f*Sin(4*a+7*b+time*5)+.036f*Sin(9*a-3*b-time*7)+.024f*Sin(14*b-time*14));
                var p=center+(Radial(a)*Sin(b)+up*Cos(b))*r*(1+ripple);
                var old=row[i];
                if(i>0 && j>0)surface.Patch(prior,old,last,p,color,u-1/48f,u,v-1/26f,v,3);
                if(j%7==2 && i>0 && Cos(3*a+time*6+b)>.13f)
                    light.Line(last,p,.038f,pearl*(opacity*.5f));
                prior=old;row[i]=p;last=p;
            }
        }
    }
    void Flood(Bell b,float t)
    {
        const float Pop=1.86f;
        var at=b.basePoint;
        float gather=SmoothStep(0,1,t/.44f),rise=SmoothStep(0,1,(t-.27f)/1.33f);
        float fall=Max(0,t-Pop),fade=Clamp01(1-fall/.76f);
        var center=at+up*(1.28f+rise*1.34f);
        if(t>=.18f && !b.popped)
        {
            if(!b.marked)
            {
                reactions.Touch(Grimoire.Bell,center,b.power,area:3);
                props.Burst(center,up,3,new(Grimoire.Bell,SpellDamage.Bell,b.power));
                b.marked=true;
            }
            if(t<.46f)
                for(int i=0;i<hunt.Count;i++)
                {
                    var m=hunt.At(i);
                    if(!m.Alive || !m.root.gameObject.activeSelf || b.trapped.Contains(m) ||
                       (m.Center-center).sqrMagnitude>8.41f || Physics.Linecast(at+up*.53f,m.Center,Cover))continue;
                    b.trapped.Add(m);hunt.Hit(m.hitbox,RoundToInt(SpellDamage.Bell*b.power),up,.48f);
                }
            foreach(var m in b.trapped)
            {
                if(!m.Alive)continue;
                if(t<Pop)
                {
                    m.Restrain(.19f);
                    m.Lift(Clamp((center.y-m.Center.y)*5+.41f,-3,4.2f));
                    m.drift=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(center-m.Center,up)*2.8f,4)*m.ControlFactor;
                }
                else
                {
                    m.Lift(-13);
                    hunt.Hit(m.hitbox,RoundToInt(SpellDamage.Burst*b.power),Vector3.down);
                }
            }
            if(t>=Pop)
            {
                b.popped=true;audio.Play(WorldAudio.Cue.ChoirBell,center,.68f,1.52f);
                props.Burst(at+up*.12f,-up,3.17f,new(Grimoire.Bell,SpellDamage.Burst,b.power));
                audio.Play(WorldAudio.Cue.StoneBlow,at,.91f,.83f);
            }
        }
        if(t<Pop)Globe(center,gather*(2.31f-.24f*rise-.19f*SmoothStep(0,1,(t-1.67f)/.19f)),t,1);
        float burst=fall>0?Exp(-fall*9):0;
        Kick=Max(Kick,burst*.57f);
        Illuminate(center,gather*(1.67f+burst*4)*fade,aqua);
        light.Glow(center,3.9f,aqua*(.16f*fade+burst));
        for(int j=0;j<220;j++)
        {
            float u=Repeat(j*.618f+t*.69f,1);
            float a=Tau*j*.4498f+u*1.41f+t*1.94f;
            var radial=Radial(a);
            float reach=2.5f+.37f*Cos(j*87);
            var p=Vector3.Lerp(at+radial*reach,center+radial*1.86f+up*1.78f,u);
            p+=radial*(.34f*Sin(PI*u));
            if(fall>0)
            {
                radial=Radial(j*2.4f);
                p=center+radial*(1.86f+fall*(2+j%5))+up*(1.61f*Cos(j)-fall*(3+j%7)-fall*fall*5);
                p.y=Max(at.y+.03f,p.y);
            }
            float l=fade*Sin(u*PI)*gather;
            light.Line(p,p+(radial*.033f+up*(.089f+.22f*Abs(Sin(j*9))))*(fall>0?1:-1),.018f+l*.017f,pearl*l,.04f);
            light.Glow(p,.077f,pearl*l*.88f);
            if(j%3==0)light.Glow(p,.49f,aqua*(l*.51f),1,true);
        }
        // Broken caustics skim the ground, pulled up into a spiralling
        // meniscus before gravity wins and the water runs away.
        for(int band=0;band<3;band++)
        {
            Vector3 prev=default;
            for(int j=0;j<=105;j++)
            {
                float q=j/105f;
                float a=Tau*q+band*Tau/3-t*2.73f;
                float mask=Sin(PI*q)*fade*gather;
                float r=1.13f+1.57f*q+fall*(3+band)+.12f*Sin(6*a+4*t);
                var p=at+Radial(a)*r+up*(.065f+.09f*Cos(7*a)+.11f*Sin(3*a)+
                    (fall>0?.3f*fade:rise*1.29f*(1-q)));
                if(j>0)light.Line(prev,p,.117f,aqua*(mask*.68f));
                if(j%2==0)light.Glow(p,.37f,aqua*mask*.39f,1.4f,true);
                prev=p;
            }
        }
        if(fade<=0){b.live=false;b.trapped.Clear();}
    }
    internal void Tick(int holding,float charge,Ray ray,Vector3 feet,Vector3 tip)
    {
        float t=SpellClock.Now;
        intensity=Kick=0;
        if(holding==Grimoire.Bell)
        {
            var p=Basin(ray);
            Globe(tip,.32f*charge,t,charge);
            Illuminate(tip,charge,aqua);
            for(int j=0;j<129;j++)
            {
                float a=j*Tau/129+t;
                var edge=Radial(a);
                float f=Repeat(j*.618f+t,1);
                var v=p+edge*(2.7f-.24f*f)+up*(.07f+charge*f*f*.72f);
                light.Line(v,v-up*.24f,.031f,pearl*(charge*Sin(f*PI)),0);
                light.Glow(p+edge*2.6f+up*.11f,.29f,aqua*(charge*.43f));
            }
        }
        foreach(var m in swarm)if(m.live)Fly(m,t);
        foreach(var b in bells)if(b.live)Flood(b,t-b.born);
        Flush();
    }
    void Flush()
    {
        surface.Flush();light.Flush();
        Shader.SetGlobalVector("_StellarCast",new Vector4(source.x,source.y,source.z,intensity));
        Shader.SetGlobalColor("_StellarTint",tint);
    }
    internal void Clear()
    {
        foreach(var s in swarm){s.live=false;s.prey=null;}
        foreach(var b in bells){b.live=false;b.trapped.Clear();}
        visible.Clear();intensity=Kick=0;source=default;Flush();
    }
}

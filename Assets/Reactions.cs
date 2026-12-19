using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Studies;
using Cue=WorldAudio.Cue;

// Elemental marks belong to a living target or to the actual surface of a hit.
// Every projectile reports contact independently of the player's current slot.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed partial class Reactions
{
    internal const float Lifetime=4.2f;
    internal const int Steam=0, Frost=1, Tide=2, Spiral=3, Nova=4, Rift=5;
    internal readonly struct Pair
    {
        internal readonly int a,b;
        internal readonly string title,description;
        internal readonly float range;
        readonly float interval;
        readonly int hit,last,count;
        internal Pair(int a,int b,string title,float range,string description,int hit,int count=1,float interval=0,int last=0)
        {
            this.a=a;this.b=b;this.title=title;this.range=range;this.description=description;
            this.hit=hit;this.count=count;this.interval=interval;this.last=last;
        }
        internal float Due(int pulse)=>pulse<count?pulse*interval:float.PositiveInfinity;
        internal int Damage(int pulse,float power)=>
            Max(1,RoundToInt((last>0 && pulse==count-1?last:hit)*power));
        internal string Preview(float power)
        {
            string total=Damage(0,power).ToString();
            if(last>0)total+=" + "+Damage(count-1,power);
            else if(count>1)total+=" × "+count;
            return $"{total} damage   ·   {range:F1} m radius";
        }
    }
    internal static readonly Pair[] Pairs={
        new(Water,Fire,"Scald",4.6f,"Steam erupts, staggering a crowd and driving it away.",47),
        new(Water,Wind,"Whiteout",4.3f,"A freezing squall slows the pack for 3.4 seconds.",36),
        new(Water,Gravity,"Undertow",5.6f,"A whirlpool drags enemies to its centre and chills them.",10,4,.23f),
        new(Fire,Wind,"Firestorm",4.4f,"A column of fire burns three times as it spins enemies inward.",21,3,.35f),
        new(Fire,Gravity,"Red Star",4.9f,"Embers draw foes in, then explode after half a second.",12,2,.54f,66),
        new(Wind,Gravity,"Upheaval",4.7f,"A pressure wave lifts foes and slams them back down.",21,2,.63f,35)
    };
    internal static int Match(int a,int b)
    {
        for(int i=0;i<Pairs.Length;i++)
        {
            Pair pair=Pairs[i];
            if(pair.a==a && pair.b==b || pair.a==b && pair.b==a)return i;
        }
        return -1;
    }

    sealed class Mark
    {
        internal Hunt.Mob target;
        internal int school,schools,stroke;
        internal float time,power;
        internal Vector3 point;
        internal bool live;
        internal Vector3 At
        {
            get
            {
                if(target!=null && target.Alive)point=target.Center;
                return point;
            }
        }
    }
    sealed class Burst
    {
        internal Vector3 at;
        internal int id,depth,pulse;
        internal float power,age;
        internal bool live;
    }
    readonly Mark[] marks=new Mark[32];
    readonly Burst[] bursts=new Burst[16];
    readonly int[] spent=new int[128];
    readonly Hunt hunt;
    internal readonly WorldAudio audio;
    internal Breakables world;
    readonly Transform camera;
    readonly SpellMesh light,ice;
    readonly TempestSurface veil=new();
    int cursor,tail,stroke;
    const int Scenery=Physics.DefaultRaycastLayers & ~(1<<12);
    internal bool Enabled;
    internal int Events {get;private set;}
    internal Vector3 Origin {get;private set;}
    internal Action<int,int> OnReaction;
    internal int Stroke()=>++stroke;
    internal Reactions(Transform camera,Hunt hunt,WorldAudio audio)
    {
        this.hunt=hunt;this.audio=audio;this.camera=camera;
        light=new SpellMesh("Arc",camera,true);
        ice=new SpellMesh("Rime",camera);
        for(int i=0;i<marks.Length;i++)marks[i]=new Mark();
        for(int i=0;i<bursts.Length;i++)bursts[i]=new Burst();
    }
    static bool Blocked(Vector3 a,Vector3 b)=>
        Physics.Linecast(a,b,Scenery,QueryTriggerInteraction.Ignore);

    internal void Touch(int spell,Vector3 point,float power,Hunt.Mob mob=null,float area=0,int cast=0)
    {
        if(!Enabled)return;
        if(cast==0)cast=Stroke();
        if(spent[cast%spent.Length]==cast)return;
        int school=Attunement(spell);
        if(mob!=null && mob.Alive)point=mob.Center;
        Mark best=null;
        bool alreadyMarked=false;
        float nearest=float.PositiveInfinity;
        float now=Time.time;
        foreach(var mark in marks)
        {
            if(!mark.live || now-mark.time>Lifetime)continue;
            bool attached=mob!=null && mark.target==mob;
            float range=Max(3.15f,area);
            float d=attached?0:(mark.At-point).sqrMagnitude;
            if(!attached && (d>range*range || Blocked(point,mark.At)))continue;
            if(mark.stroke==cast)
            {
                // An expanding ring may reach another rune after initially
                // touching empty ground. Ignore its old mark, not the new hit.
                alreadyMarked=true;continue;
            }
            float score=(attached?-1000:d)+(mark.school==school?2000:0);
            if(score<nearest){nearest=score;best=mark;}
        }
        if(alreadyMarked && (best==null || best.school==school))return;
        int previous=best?.school??-1;
        int mask=best?.schools??0;
        // Knee-deep water in the fen can stand in for the opening water art.
        if(previous<0 && school!=Water && Marches.WaterDepth(point.x,point.z)>.13f &&
            point.y-Marches.Height(point.x,point.z)<1.9f)
        {
            previous=Water;mask=1<<Water;
        }
        int id=Match(previous,school);
        if(id>=0)
        {
            mask|=1<<school;
            int depth=Depth(mask);
            // Each cast gets one reaction, even if a gust, a tide or a flock
            // overlaps several pre-existing marks over successive frames.
            spent[cast%spent.Length]=cast;
            // Don't let the next tick of the opening rain or storm re-trigger
            // this pair. Its successor still carries the chain for a new cast.
            if(best!=null)spent[best.stroke%spent.Length]=best.stroke;
            var burst=bursts[tail++%bursts.Length];
            burst.id=id;burst.depth=depth;
            burst.power=(power+(best?.power??power))*.5f*(depth==4?2.05f:depth==3?1.43f:1);
            burst.at=mob==null && best?.target is {Alive:true}?best.At:point;
            burst.age=0;burst.pulse=0;burst.live=true;
            Events++;Origin=burst.at;
            OnReaction?.Invoke(id,depth);
            if(depth==4)audio.Play(Cue.Concord,burst.at,.45f);
            Pulse(burst);
            if(depth==4)mask=1<<school;
        }
        else mask=1<<school;
        if(best==null)
        {
            best=marks[cursor++%marks.Length];
            best.target=null;
        }
        best.school=school;best.schools=mask;best.live=true;best.power=power;
        best.point=point;best.time=now;best.stroke=cast;
        best.target=mob??(best.target is {Alive:true}?best.target:null);
    }

    internal static int Depth(int mask)
    {
        int result=0;
        for(int bits=mask;bits>0;bits>>=1)result+=bits&1;
        return result;
    }
    internal int On(Hunt.Mob mob,out float left,out int mask)
    {
        left=0;mask=0;
        if(!Enabled || mob==null)return -1;
        foreach(var mark in marks)
        {
            if(!mark.live || mark.target!=mob)continue;
            left=Clamp01(1-(Time.time-mark.time)/Lifetime);
            if(left>0){mask=mark.schools;return mark.school;}
        }
        return -1;
    }
    void Pulse(Burst b)
    {
        var pair=Pairs[b.id];
        float radius=pair.range+(b.depth-2)*.58f;
        int pulse=b.pulse++;
        int damage=pair.Damage(pulse,b.power);
        // Repeat and delayed sounds follow actual impact times, including
        // when a Fracture slows the hunt or the player pauses a chain.
        Cue cue=b.id switch {
            Steam=>Cue.Scald,Frost=>Cue.Whiteout,Tide=>Cue.Undertow,Spiral=>Cue.Firestorm,
            Nova=>pulse==0?Cue.RedStar:Cue.RedStarBurst,_=>pulse==0?Cue.Upheaval:Cue.UpheavalLand
        };
        float gain=b.id switch {Tide=>.43f,Spiral=>.49f,Nova or Rift when pulse==1=>.78f,_=>.63f};
        float pitch=1+.036f*Sin(Events*2.36f)+(b.depth-2)*.034f;
        audio.Play(cue,b.at,gain,b.id==Tide?pitch-pulse*.067f:b.id==Spiral?pitch+pulse*.048f:pitch);
        for(int j=0;j<hunt.Count;j++)
        {
            var m=hunt.At(j);
            if(!m.Alive || !m.root.gameObject.activeSelf)continue;
            var delta=m.Center-b.at;
            if(delta.sqrMagnitude>radius*radius || Blocked(b.at,m.Center))continue;
            var away=Vector3.ProjectOnPlane(delta,Vector3.up).normalized;
            var across=Vector3.Cross(Vector3.up,away);
            float iceTime=0,lift=0,stun=0;
            Vector3 push;
            switch(b.id)
            {
                case Steam:stun=.56f;push=away*6.1f;lift=2.4f;break;
                case Frost:iceTime=3.4f;stun=.62f;push=away*1.23f;break;
                case Tide:iceTime=1.5f;push=Vector3.ClampMagnitude(-delta*4,8)+across*1.8f;break;
                case Spiral:push=-away*2.4f+across*3.9f;lift=1.8f;break;
                case Nova:push=away*(pulse==0?-6:8);lift=pulse==0?0:4;break;
                default:push=away*.8f;lift=pulse==0?6.2f:-14;break;
            }
            hunt.Hit(m.hitbox,damage,push.normalized,iceTime);
            if(!m.Alive)continue;
            m.drift=Vector3.ProjectOnPlane(push,Vector3.up)*m.ControlFactor;
            if(lift!=0)m.Lift(lift);
            if(stun>0)m.Restrain(stun);
        }
        // Scenery shares pulse timings and the depth bonus of the chain.
        bool pull=b.id is Tide or Spiral || b.id==Nova && pulse==0;
        var thrust=b.id==Rift && pulse>0?Vector3.down:Vector3.up*.74f;
        world?.Burst(b.at,thrust,radius,new SpellLoad(-1,damage),inward:pull);
    }
    internal void Tick()
    {
        if(!Enabled)return;
        foreach(var mark in marks)
        {
            if(!mark.live)continue;
            float age=Time.time-mark.time;
            if(age>=Lifetime){mark.live=false;mark.target=null;continue;}
            DrawMark(mark,age);
        }
        foreach(var b in bursts)
        {
            if(!b.live)continue;
            b.age+=Time.deltaTime;
            while(b.age>=Pairs[b.id].Due(b.pulse))Pulse(b);
            if(b.age>=1.57f){b.live=false;continue;}
            DrawBurst(b);
        }
        Flush();
    }
    void Flush(){light.Flush();ice.Flush();veil.Flush();}
    internal void Clear()
    {
        foreach(var mark in marks){mark.live=false;mark.target=null;}
        foreach(var b in bursts)b.live=false;
        Events=0;
        Flush();
    }
}

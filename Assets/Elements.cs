using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

internal sealed class Elements
{
    public readonly struct Profile
    {
        public readonly string name,sound;
        public readonly float time,range;
        public readonly int damage;
        public readonly Color color;
        public Profile(string name,string sound,float time,float range,int damage,Color color)
        {
            this.name=name;this.sound=sound;this.time=time;this.range=range;this.damage=damage;this.color=color;
        }
    }
    public static readonly Profile[] Book={
        new("Rime Swarm","Rime",.16f,62,26,new(.16f,1.35f,2.45f)),
        new("Forked Sky","Storm",.29f,51,38,new(.83f,.57f,2.68f))
    };
    sealed class Shot
    {
        public int kind,seed,count;
        public Vector3 at,dir,start,staff,normal,sky;
        public Vector3 ground;
        public bool grounded;
        public readonly Vector3[] jumps=new Vector3[2];
        public float power,born,impact,distance;
        public AudioSource source;
        public bool struck,contact,solid;
    }
    // A slot retains its world-space path until the last crystals have faded.
    static float Lifetime(Shot s)=>s.kind==0?ElementArt.Drift:1.05f;
    readonly List<Shot> slots=new();
    readonly Hunt hunt;
    readonly Breakables props;
    readonly Transform eye;
    readonly ElementArt art;
    readonly AudioClip[] voices=new AudioClip[Book.Length];
    readonly AudioClip shatter=Resources.Load<AudioClip>("Audio/RimeBreak");
    readonly Collider[] nearby=new Collider[32];
    float began,rate,power;
    int kind,sequence;
    public bool Charging{get;private set;}
    public float Charge=>Charging?Clamp01((Time.unscaledTime-began)*rate/Book[kind].time):0;
    internal bool Dim;
    public float Kick{get;private set;}
    public Elements(Transform eye,Breakables props)
    {
        this.eye=eye;this.props=props;hunt=props.hunt;
        art=new ElementArt(eye);
        for(int i=0;i<Book.Length;i++)voices[i]=Resources.Load<AudioClip>("Audio/"+Book[i].sound);
    }

    Shot Acquire()
    {
        foreach(var s in slots)
            if(s.struck && Time.unscaledTime-s.impact>Lifetime(s) && !s.source.isPlaying)return s;
        var slot=new Shot{source=eye.gameObject.AddComponent<AudioSource>()};
        slot.source.playOnAwake=false;
        slots.Add(slot);
        return slot;
    }
    public void Begin(int slot,float strength=1,float speed=1)
    {
        rate=speed;power=strength;
        kind=slot;began=Time.unscaledTime;Charging=true;
    }
    public void Cancel()=>Charging=false;
    public void Release(Ray ray,Vector3 hand)
    {
        if(!Charging)return;
        bool launch=Charge>=1;
        Cancel();
        if(!launch)return;
        var s=Acquire();
        s.power=power;s.kind=kind;s.dir=ray.direction;s.start=s.at=ray.origin;s.staff=hand;
        s.born=Time.unscaledTime;s.struck=false;s.distance=0;s.count=0;
        s.seed=++sequence*701;
        s.source.clip=voices[kind];
        s.source.pitch=Random.Range(.94f,1.045f);
        s.source.volume=kind==0?.76f:.61f;
        s.source.Play();
        if(kind==0)return;

        bool touch=Physics.Raycast(ray,out var hit,Book[kind].range);
        s.at=touch?hit.point:ray.GetPoint(Book[kind].range);
        Strike(s,hit);
        if(!touch)return;
        // The downstroke terminates at overhead cover. Only the aimed hit
        // and the two unobstructed links below deal damage.
        var root=s.at+s.normal*.09f;
        int scenery=Physics.DefaultRaycastLayers & ~(1<<12);
        s.grounded=Physics.Raycast(root+Vector3.up*.18f,Vector3.down,out var floor,4.8f,scenery);
        s.ground=floor.point+floor.normal*.061f;
        s.sky=Physics.Raycast(root,Vector3.up,out var roof,27,scenery)
            ?roof.point:root+Vector3.up*27;
    }
    void Strike(Shot s,RaycastHit hit)
    {
        s.struck=true;s.impact=Time.unscaledTime;
        var target=hit.collider;
        s.contact=target!=null;
        s.solid=s.contact && target.gameObject.layer!=12;
        s.normal=s.contact?hit.normal:-s.dir;
        if(!s.contact)return;
        var body=target.attachedRigidbody;
        if(body && !body.isKinematic)Debris.Strike(body,hit.point,s.dir*(s.kind==0?1.6f:3.1f));
        else if(target.gameObject.layer!=12)props.HitTree(target,s.at,s.dir);
        var spec=Book[s.kind];
        if(s.kind==0)
        {
            hunt.Hit(target,RoundToInt(s.power*spec.damage),s.dir,1.85f);
            s.source.PlayOneShot(shatter,.86f);
            return;
        }
        var primary=hunt.Owner(target);
        if(!hunt.Hit(target,RoundToInt(s.power*spec.damage),s.dir))return;
        Hunt.Mob previous=null;
        int n=Physics.OverlapSphereNonAlloc(s.at,8,nearby,1<<12);
        for(int i=0;i<n && s.count<s.jumps.Length;i++)
        {
            var mob=nearby[i];
            var owner=hunt.Owner(mob);
            if(owner==null || owner==primary || owner==previous)continue;
            var center=mob.bounds.center;
            if(Physics.Linecast(s.at,center,Physics.DefaultRaycastLayers & ~(1<<12)))continue;
            if(hunt.Hit(mob,RoundToInt(s.power*24),(center-s.at).normalized))
            {
                previous=owner;
                s.jumps[s.count++]=center;
            }
        }
    }

    void Fly(Shot s,float age)
    {
        float distance=Min(Book[0].range,age*ElementArt.Speed);
        float step=distance-s.distance;
        if(step<=0)return;
        // The ice reaches its full span outside the caster's hands. A small
        // scenery sweep lets the outer crystals skim the ground. Never let
        // the wider creature sweep reach around a corner or through cover.
        bool found=Physics.SphereCast(s.at,.2f,s.dir,out var hit,step);
        float span=ElementArt.SwarmScale*.52f*SmoothStep(.22f,1,distance*.42f);
        if(Physics.SphereCast(s.at,span,s.dir,out var graze,found?hit.distance:step,1<<12))
        {
            float contact=Vector3.Dot(graze.point-s.at,s.dir);
            if((!found || hit.collider==graze.collider || contact<=hit.distance+.2f) &&
                !Physics.Linecast(s.at,graze.point,Physics.DefaultRaycastLayers & ~(1<<12),QueryTriggerInteraction.Ignore))
            {
                hit=graze;found=true;
            }
        }
        if(found)
        {
            s.distance+=hit.distance;
            s.at=hit.point;
            Strike(s,hit);
        }
        else
        {
            s.distance=distance;
            s.at=s.start+s.dir*distance;
            if(distance>=Book[0].range)Strike(s,default);
        }
    }

    public void Tick(Vector3 hand)
    {
        float now=Time.unscaledTime,best=0,flash=0;
        Kick=0;
        Vector3 pos=Vector3.zero;Color tint=Color.black;
        if(Charging)
        {
            art.Gather(hand,Charge,kind==1,now);
            pos=hand;tint=Book[kind].color;best=Charge;
        }
        foreach(var s in slots)
        {
            float age=now-s.born;
            if(!s.struck)Fly(s,age);
            float t=s.struck?now-s.impact:0;
            if(t>Lifetime(s))continue;
            float light;
            if(s.kind==0)
            {
                art.Swarm(s.start,s.staff,s.dir,s.distance,t,s.seed);
                if(s.struck)art.Shatter(s.at,s.dir,s.normal,t,s.seed,s.contact,s.solid);
                light=s.struck?(s.contact?6.8f:1)*Exp(-t*17):.98f;
                Kick=Max(Kick,.37f*Exp(-age*17));
            }
            else
            {
                if(t<.13f && s.seed==sequence*701 && !Charging)s.staff=hand;
                art.Storm(s.staff,s.at,s.sky,s.normal,s.jumps,s.count,t,s.seed,s.contact,s.ground,s.grounded,Dim);
                float pulse=ElementArt.Flash(t)*(Dim?.23f:1);
                if(pulse>flash)Shader.SetGlobalVector("_StormAt",s.at);
                flash=Max(flash,pulse);
                light=6.4f*pulse;
                Kick=Max(Kick,.81f*pulse);
            }
            if(light>best){best=light;pos=s.at;tint=Book[s.kind].color;}
        }
        art.Flush();
        Shader.SetGlobalVector("_Element",new Vector4(pos.x,pos.y,pos.z,best));
        Shader.SetGlobalColor("_Hue",tint);
        Shader.SetGlobalFloat("_Thunder",flash);
    }
    public void Clear()
    {
        Cancel();Kick=0;
        foreach(var s in slots)
        {
            if(s.source)s.source.Stop();
            s.struck=true;s.impact=-10;
        }
        art.Flush();
        Shader.SetGlobalVector("_Element",Vector4.zero);
        Shader.SetGlobalFloat("_Thunder",0);
    }
}

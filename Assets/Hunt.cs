using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CreatureArt;
using Object=UnityEngine.Object;

internal sealed class Hunt
{
    internal sealed class Mob
    {
        public Transform root;
        public Definition data;
        public Species species;
        public Vector3 home,drift,course;
        public float attack,windup,tell,strikePhase,cooldown;
        public bool connected;
        public DrakeFlight flight;
        // Approximate occupied volume from the species' size in metres.
        public float Mass=>data.Height*data.Radius*data.Radius*data.Size*data.Size*data.Size*245;
        public CapsuleCollider hitbox;
        public SphereCollider mouth;
        public MobContact contact;
        internal bool distant;
        public Renderer[] render;
        public string[] parts;
        public Transform[] joints;
        public Vector3[] bind;
        public float incline,bank,gaze,attention;
        public int hp;
        public float ice,stun,lastHit=-100,stride,angle;
        public bool Alive=>hp>0;
        public Vector3 Center=>root.TransformPoint(hitbox.center);
    }
    readonly List<Mob> pack=new();
    readonly Dictionary<Collider,Mob> lookup=new();
    readonly MaterialPropertyBlock props=new();
    readonly Remains gore=new();
    readonly GameObject[] originals=new GameObject[Catalog.Length];
    internal Mob GraveKeeper{get;private set;}
    readonly Mesh[][] portrait=new Mesh[Catalog.Length][],field=new Mesh[Catalog.Length][];
    static Mesh[] Meshes(GameObject model)
    {
        var parts=model.GetComponentsInChildren<Renderer>(true);
        var set=new Mesh[parts.Length];
        for(int j=0;j<parts.Length;j++)
            set[j]=parts[j] is SkinnedMeshRenderer skin?skin.sharedMesh:parts[j].GetComponent<MeshFilter>().sharedMesh;
        return set;
    }

    void Detail(Mob m,float distanceSq)
    {
        bool far=distanceSq>(m.distant?18*18:22*22);
        if(far==m.distant)return;
        m.distant=far;
        var meshes=(far?field:portrait)[(int)m.species];
        for(int j=0;j<m.render.Length;j++)
        {
            var part=m.render[j];
            if(part is SkinnedMeshRenderer skin)skin.sharedMesh=meshes[j];
            else part.GetComponent<MeshFilter>().sharedMesh=meshes[j];
        }
    }
    internal Mob Last;
    internal int Kills;
    internal int ActiveRemains=>gore.Active;
    public Hunt()
    {
        var saved=Random.state;
        Random.InitState(1731);
        for(int i=0;i<originals.Length;i++)
        {
            originals[i]=Build((Species)i);
            portrait[i]=Meshes(originals[i]);
            var sample=Build((Species)i,true);
            field[i]=Meshes(sample);
            Object.Destroy(sample.GetComponentInChildren<Renderer>(true).sharedMaterial);
            Object.Destroy(sample);
        }
        Spawn(Species.Hart,-1,-23);
        Spawn(Species.Weaver,4,-31);
        Spawn(Species.Drake,-4,-42);
        Spawn(Species.Colossus,-11,-51);
        Spawn(Species.Tusk,12,-34);
        Spawn(Species.Scourge,16,-47);
        Spawn(Species.Mourner,-19,-42);
        for(int i=0;i<42;i++)
        {
            var species=(Species)(i%Catalog.Length);
            float side=species==Species.Mourner||species==Species.Weaver?-1:species==Species.Tusk?1:i%2==0?1:-1;
            Spawn(species,side*Random.Range(8,95),-60-i*4.2f);
        }
        for(int i=0;i<24;i++)
        {
            float x=i%3==0?Random.Range(-8f,8f):i%3==1?Random.Range(49f,63f):Random.Range(-51f,-21f);
            Spawn((Species)((i*3+2)%Catalog.Length),x,-259-i*5.12f);
        }
        Random.state=saved;
        // Keep the original pack budget and random layout elsewhere.
        GraveKeeper=pack[10];
        GraveKeeper.home=new Vector3(-60,0,-72);
        pack[7].home=new Vector3(-43,0,-57);
        Reset();
    }
    void Spawn(Species type,float x,float z)
    {
        var m=Instance(type);
        m.home=new(x,0,z);
        lookup.Add(m.hitbox,m);
        if(m.mouth)lookup.Add(m.mouth,m);
        m.contact=m.root.gameObject.AddComponent<MobContact>();
        pack.Add(m);
    }
    // The archive reuses these meshes without registering a combatant.
    internal Mob Instance(Species type)
    {
        var obj=Object.Instantiate(originals[(int)type]);
        var m=new Mob{root=obj.transform,species=type,data=Catalog[(int)type],
            render=obj.GetComponentsInChildren<Renderer>(true),hitbox=obj.GetComponent<CapsuleCollider>()};
        if(type==Species.Drake)m.flight=new DrakeFlight();
        if(type==Species.Scourge)m.mouth=m.root.Find("Tail").GetComponent<SphereCollider>();
        m.joints=new Transform[m.root.childCount];
        m.parts=new string[m.joints.Length];
        m.bind=new Vector3[m.joints.Length];
        for(int k=0;k<m.joints.Length;k++) {m.joints[k]=m.root.GetChild(k);m.parts[k]=m.joints[k].name;m.bind[k]=m.joints[k].localPosition;}
        return m;
    }
    internal int Count=>pack.Count;
    public Mob At(int i)=>pack[i];
    public void Reset()
    {
        Last=null;Kills=0;gore.Reset();
        for(int i=0;i<pack.Count;i++)
        {
            var m=pack[i];
            m.drift=m.course=Vector3.zero;
            m.attack=m.windup=m.tell=m.strikePhase=m.cooldown=0;
            m.connected=false;
            m.contact.Clear();
            m.flight?.Reset(i*1.3f);
            m.incline=m.bank=m.gaze=m.attention=0;
            for(int j=0;j<m.joints.Length;j++)
                m.joints[j].SetLocalPositionAndRotation(m.bind[j],Quaternion.identity);
            m.hp=m.data.Health; m.ice=m.stun=0; m.lastHit=-100;m.angle=i*2.4f;m.stride=i;
            m.root.SetPositionAndRotation(Floor(m,m.home),Quaternion.identity);
            foreach(var r in m.render)r.SetPropertyBlock(null);
            m.root.gameObject.SetActive(false);
        }
    }
    static Vector3 Floor(Mob mob,Vector3 p)
    {
        float fly=mob.species==Species.Drake?1.96f:mob.species==Species.Mourner?.34f:0;
        p.y=Marches.Height(p.x,p.z)+fly+Sin(mob.stride)*(fly>0?.18f:.024f);
        return p;
    }
    public void Tick(Vector3 player,Combat combat=null)
    {
        gore.Tick();
        float dt=Time.deltaTime;
        foreach(var m in pack)
        {
            if(!m.Alive)continue;
            int damage=m.contact.Consume();
            if(damage>0)
            {
                Hit(m.hitbox,damage,m.contact.direction);
                if(!m.Alive)continue;
                m.stun=Max(m.stun,.45f);
            }
            var p=m.root.position;
            float d=(player-p).sqrMagnitude;
            // Only movement and posing pause in the distance. Status timers still expire.
            float oldIce=m.ice;
            m.ice=Max(0,m.ice-dt);m.stun=Max(0,m.stun-dt);
            if((oldIce>0 && m.ice==0) || (m.lastHit>=0 && Time.time-m.lastHit>=3 && Time.time-dt-m.lastHit<3))
                foreach(var r in m.render)r.SetPropertyBlock(null);
            if(d>62*62)m.windup=m.attack=m.strikePhase=m.tell=0;
            if(d>103*103)
            {
                if(m.root.gameObject.activeSelf)m.root.gameObject.SetActive(false);
                continue;
            }
            Detail(m,d);
            if(!m.root.gameObject.activeSelf)m.root.gameObject.SetActive(true);
            if(d>62*62)continue;
            var v=player-p;v.y=0;
            bool stalk=d<15*15 && player.z< -11;
            float notice=stalk?SmoothStep(0,1,InverseLerp(13,4,Sqrt(d))):0;
            m.attention=MoveTowards(m.attention,notice,dt*(m.ice>0?.57f:2.6f));
            combat?.Prepare(m,player,stalk,dt);
            if(m.flight!=null)
            {
                float before=m.flight.Stroke;
                m.flight.Fly(m,player,dt,stalk);
                if(d<18*18 && m.flight.Effort>.51f && Cos(before)>0 && Cos(m.flight.Stroke)<=0)
                    combat?.audio.Play(WorldAudio.Cue.WingAir,m.Center,.44f,.97f);
                combat?.Resolve(m,player);
                Animate(m);
                continue;
            }
            var goal=stalk?player:m.home+new Vector3(Sin(m.angle)*4,0,Cos(m.angle)*4);
            var delta=goal-p;delta.y=0;
            if(!stalk)m.angle+=dt*m.data.Pace*.22f;
            if(stalk && v.magnitude<3.2f)delta=Vector3.Cross(Vector3.up,v);
            var speed=m.data.Pace*(m.ice>0?.22f:1)*(stalk?1.36f:1);
            if(m.stun>0 || m.windup>0)speed=0;
            else if(m.attack>0)speed=Combat.Rush(m);
            var advance=m.attack>0?m.course:delta.normalized;
            int mask=Physics.DefaultRaycastLayers & ~(1<<12);
            if(Physics.SphereCast(m.Center,.29f,advance,out var wall,.75f,mask,QueryTriggerInteraction.Ignore))
            {
                if(m.attack>0)speed=0;
                advance=Vector3.Cross(wall.normal,Vector3.up).normalized;
                if(!stalk)m.angle+=dt;
            }
            if(m.species==Species.Colossus)speed*=.65f+.67f*Abs(Cos(m.stride));
            if(m.drift.sqrMagnitude>0)
            {
                var next=Vector3.MoveTowards(m.drift,Vector3.zero,dt*6.4f);
                var slip=(m.drift+next)*(.5f*dt);
                m.drift=next;
                float radius=m.hitbox.radius*m.data.Size*.72f;
                if(Physics.SphereCast(m.Center,radius,slip.normalized,out var hit,slip.magnitude+.025f,mask,QueryTriggerInteraction.Ignore))
                {
                    slip=slip.normalized*Max(0,hit.distance-.025f);
                    m.drift=Vector3.zero;
                }
                p+=slip;
            }
            p+=advance*speed*dt;
            m.stride+=speed*dt*(m.species==Species.Colossus?4.4f:6.1f);
            p.z=Clamp(p.z,-387,-12);p.x=Clamp(p.x,-116,116);
            m.root.position=Floor(m,p);
            if(m.species==Species.Weaver && m.attack>0)m.root.position+=Vector3.up*(.68f*Sin(PI*m.strikePhase));
            combat?.Resolve(m,player);
            Vector3 look=m.attack>0 || m.windup>0?m.course:stalk?v:advance;
            float turn=m.species==Species.Colossus?2.8f:5.5f;
            if(look.sqrMagnitude>.001f)
            {
                var facing=Quaternion.LookRotation(look);
                // Lean with the grade of the ground, but keep hovering creatures upright.
                bool grounded=m.species!=Species.Mourner && m.species!=Species.Drake;
                if(grounded && d<35*35)
                {
                    float Grade(Vector3 axis)
                    {
                        var a=p+axis*.52f;var b=p-axis*.52f;
                        return Clamp((Marches.Height(a.x,a.z)-Marches.Height(b.x,b.z))*48,-19,19);
                    }
                    m.incline=-Grade(facing*Vector3.forward);
                    m.bank=Grade(facing*Vector3.right);
                    if(m.species==Species.Colossus){m.incline*=.48f;m.bank*=.36f;}
                    facing*=Quaternion.Euler(m.incline,0,m.bank);
                }
                m.root.rotation=Quaternion.Slerp(m.root.rotation,facing,dt*turn);
            }
            float pitch=stalk?Atan2(m.Center.y-player.y-1.36f,Max(1,v.magnitude))*Rad2Deg:0;
            m.gaze=Lerp(m.gaze,Clamp(pitch,-18,22),dt*4);
            Animate(m);
        }
    }
    internal void Animate(Mob m,bool moving=true)
    {
        float hit=Time.time-m.lastHit;
        if(hit<3)
        {
            props.SetFloat("_Wound",Exp(-hit*11));
            props.SetFloat("_Frost",Clamp01(m.ice*2));
            foreach(var r in m.render)r.SetPropertyBlock(props);
        }
        // Let the head arrest for a beat and then cant abruptly. The gait
        // and breath continue underneath it, even when the animal holds still.
        float attention=m.attention;
        float phaseTime=m.stride*.31f;
        float warn=m.windup>0?SmoothStep(0,1,m.tell*1.54f):0;
        float strike=m.attack>0?Sin(PI*m.strikePhase):0;
        // The passenger turns toward its quarry as the host closes the gap.
        // Offset the motion from the foot cycle and keep the roots planted.
        float reach=attention*(.87f+.13f*Sin(phaseTime*1.7f));
        float twitch=SmoothStep(0,1,(Sin(phaseTime*1.71f)-.72f)*5);
        for(int i=0;i<m.joints.Length;i++)
        {
            if(m.flight!=null){m.flight.Pose(m,i);continue;}
            var joint=m.joints[i];
            var rest=m.bind[i];
            float sign=Sign(rest.x);
            bool crawl=m.species==Species.Weaver||m.species==Species.Scourge;
            bool heavy=m.species==Species.Colossus;
            float wave=Sin(m.stride)*sign;
            float breath=Sin(m.stride*.31f);
            if(m.parts[i]=="Leg")
            {
                if(!moving){joint.SetLocalPositionAndRotation(rest,Quaternion.identity); continue;}
                float phase=m.stride+(sign<0?PI:0)+(crawl?rest.z*11.7f:rest.z>.1f?PI:0);
                float swing=Sin(phase);
                float lift=Max(0,Cos(phase));
                float roll=crawl?sign*lift*7:0;
                float pitch=crawl?0:swing*(heavy?11:16);
                joint.localRotation=Quaternion.Euler(pitch,crawl?-sign*swing*12:0,roll);
                joint.localPosition=rest+Vector3.up*(lift*(heavy?.085f:.049f)-.023f*swing*swing);
            }
            if(m.parts[i]=="Body")
            {
                float bob=moving?.022f*Abs(Cos(m.stride)):0;
                joint.localPosition=rest+Vector3.up*(.014f*breath+bob);
                float hunch=m.species switch {
                    Species.Weaver=>5.1f*reach,
                    Species.Tusk=>4*reach,
                    Species.Mourner=>-3.5f*reach,
                    _=>0
                };
                hunch+=m.species switch{
                    Species.Colossus=>-13*warn+21*strike,
                    Species.Weaver=>14*warn-11*strike,
                    Species.Mourner=>-9*warn+13*strike,
                    _=>8*warn-5*strike
                };
                if(hunch!=0)
                {
                    var pivot=Vector3.up*(m.species==Species.Mourner?1.54f:crawl?.54f:.87f);
                    joint.localPosition+=pivot-Quaternion.Euler(hunch,0,0)*pivot;
                }
                joint.localRotation=Quaternion.Euler(breath+hunch,0,(moving?Sin(m.stride):0)*(heavy?3:1.5f));
            }
            if(m.parts[i]=="Head")
            {
                float tilt=m.species switch {
                    Species.Mourner=>10*Sin(m.stride*.22f)+7-34*twitch,
                    Species.Hart=>-7+32*twitch,
                    Species.Weaver=>18*Sin(phaseTime)-14*twitch,
                    Species.Colossus=>5-9*twitch,
                    Species.Tusk=>-5+12*twitch,
                    _=>6*breath
                };
                joint.localPosition=rest+Vector3.up*(.022f*breath+(moving?.026f*Cos(m.stride*2):0));
                float pitch=m.species switch {
                    Species.Hart=>reach*(19-27*twitch),
                    Species.Weaver=>-12*reach,
                    Species.Tusk=>14*reach,
                    Species.Drake=>-9*reach,
                    Species.Colossus=>7*reach,
                    Species.Mourner=>-15*reach,
                    _=>0
                };
                pitch+=m.species switch{
                    Species.Hart=>32*warn+18*strike,
                    Species.Tusk=>19*warn-14*strike,
                    Species.Mourner=>-26*warn+20*strike,
                    _=>-13*warn+16*strike
                };
                float glance=5*Sin(m.stride*.32f)*(1-attention);
                joint.localRotation=Quaternion.Euler(pitch+m.gaze+3*Sin(m.stride*.5f)-22*Exp(-hit*7),glance,tilt);
            }
            if(m.parts[i]=="Tail")joint.localRotation=Quaternion.Euler(9*Sin(m.stride)+16*twitch+14*reach-28*warn+66*strike,17*Sin(m.stride*.53f),7*breath);
            if(m.parts[i]=="Arm")
            {
                float phase=m.stride*.5f;
                joint.localRotation=m.species==Species.Mourner
                    ?Quaternion.Euler(-7+11*Sin(phase+sign)-reach*(46+13*sign),-sign*14,sign*(7+6*Cos(phase)+11*reach+45*warn+14*strike))
                    :Quaternion.Euler(wave*14-110*warn+53*strike,sign*4,sign*(3+3*Sin(phase)+25*warn));
            }
            if(m.parts[i]=="Claw")joint.localRotation=Quaternion.Euler(21*wave-12*reach,-sign*reach*8,sign*23);
        }
    }

    internal Mob Owner(Collider col)=>lookup.TryGetValue(col,out var m)?m:null;

    public bool Hit(Collider collider,int amount,Vector3 dir,float ice=0)
    {
        if(!lookup.TryGetValue(collider,out var m)||!m.Alive)return false;
        Last=m;m.lastHit=Time.time;m.ice=Max(ice,m.ice);m.stun=.134f;
        if(collider==m.mouth || amount>=45 || ice>0)
        {
            m.cooldown=Max(m.cooldown,1.1f);
            m.windup=m.attack=m.tell=m.strikePhase=0;
            m.stun=collider==m.mouth?.85f:.35f;
        }
        var push=Vector3.ProjectOnPlane(dir,Vector3.up)*(amount*3.8f/(m.Mass+38));
        m.drift=Vector3.ClampMagnitude(m.drift+push,3.6f);
        m.hp=Max(0,m.hp-amount);
        if(!m.Alive)
        {
            Kills++;
            gore.Scatter(m,dir);
            m.root.gameObject.SetActive(false);
        }
        return true;
    }
    public bool Sweep(Vector3 from,Vector3 dir,Vector3 right,float near,float far,HashSet<Collider> seen,out Vector3 contact,float power=1)
    {
        contact=default;bool any=false;
        var up=Vector3.Cross(dir,right).normalized;
        foreach(var m in pack)
        {
            if(!m.Alive||!m.root.gameObject.activeSelf)continue;
            var v=m.Center-from;
            float d=Vector3.Dot(v,dir);
            if(d<near-.3f||d>far+.2f||Abs(Vector3.Dot(right,v))>2.23f||
               Abs(Vector3.Dot(up,v))>m.data.Height*m.data.Size*.55f||!seen.Add(m.hitbox))continue;
            if(!any)contact=m.Center;
            any|=Hit(m.hitbox,RoundToInt(118*power),dir);
        }
        return any;
    }
    public void Blast(Vector3 p,Vector3 direction,float power=1)
    {
        const int scenery=Physics.DefaultRaycastLayers & ~(1<<12);
        foreach(var mob in pack)
        {
            if(!mob.Alive || !mob.root.gameObject.activeSelf)continue;
            var col=mob.hitbox;
            if(col.bounds.SqrDistance(p)>3.75f*3.75f)continue;
            float d=Vector3.Distance(p,col.ClosestPoint(p));
            if(d>3.75f)continue;
            var center=mob.Center;
            int exposed=Physics.Linecast(p,center,scenery,QueryTriggerInteraction.Ignore)?0:1;
            var low=center-Vector3.up*(col.bounds.extents.y*.72f);
            if(!Physics.Linecast(p,low,scenery,QueryTriggerInteraction.Ignore))exposed++;
            if(exposed==0)continue;
            var path=(direction+.71f*(center-p).normalized).normalized;
            Hit(col,RoundToInt(Lerp(143,38,d/3.75f)*(.5f*exposed)*power),path);
        }
    }
    public void Readout(float w,float h,GUIStyle label)
    {
        if(Last==null||Time.time-Last.lastHit>2.6f)return;
        var m=Last;
        GUI.color=new Color(.055f,.018f,.013f,.9f);
        GUI.DrawTexture(new Rect(w/2-110,63,220,5),Texture2D.whiteTexture);
        GUI.color=new Color(.76f,.17f,.08f);
        if(m.hp>0)GUI.DrawTexture(new Rect(w/2-110,63,220f*m.hp/m.data.Health,5),Texture2D.whiteTexture);
        GUI.color=new Color(.96f,.86f,.7f);
        GUI.Label(new Rect(0,30,w,30),m.data.Title+"    /    "+(m.Alive?m.hp+" HP":"Slain     "+Kills),label);
    }
}

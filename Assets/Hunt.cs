using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static CreatureArt;
using Object=UnityEngine.Object;

internal sealed partial class Hunt
{
    internal sealed class Mob
    {
        internal Hunt hunt;
        internal int Id=-1,Level=1,BaseLevel=1,MaxHP;
        internal bool Elite;
        internal int Legacy=-1,outfit=-1;
        internal float footing;
        internal int earthRevision;
        internal bool lostSoil;
        internal bool layered;
        internal string Title;
        internal HuntingArt art;
        internal Transform head;
        internal float grit,staggerDelay,mend,pursuit;
        internal float footDelay;
        internal float sleeping,elapsed;
        internal Mob sentry,distress;
        internal float assist;
        internal bool assisted;
        internal Collider obstacle;
        internal PatrolStep footwork;
        internal float skirtSide,skirt;
        internal int steps;
        internal bool called;
        internal const float CallTime=1.12f;
        internal float call,answer;
        internal bool Shield=>species==Species.Pilgrim && Legacy<0 && regalia && regalia.enabled;
        internal bool Lantern=>species==Species.Husk && regalia;
        internal bool retreat,watchGate;
        internal bool Reviewing=>hunt!=null && hunt.Reviewing;
        internal bool FieldRules=>hunt!=null && hunt.FieldRules;
        internal bool Ascended=>FieldRules && hunt.Ascended;
        internal bool RegionalGuardian=>FieldRules && Elite && (Legacy>=0 || species!=Species.Warden);
        internal bool Committed=>art.Live && (attack>0 || windup>0 && tell>=HuntingArt.Commit);
        internal int Gap=>FieldRules?Max(0,Level-hunt.PlayerLevel-2):0;
        // Large level gaps reduce displacement and the duration of control.
        internal float ControlFactor=>FieldRules?(Elite?.43f:1)/(1+.31f*Gap):1;
        internal float Harm=>FieldRules?(1+.008f*(Level-1))*(Elite?1.22f:1)*(1+.145f*Min(Gap,16)):1;
        public Transform root;
        public Definition data;
        public Species species;
        public Vector3 home,drift,course;
        internal float altitude;
        float verticalSpeed,hold,escape;
        internal bool Airborne=>altitude>0 || verticalSpeed>0;
        internal bool HoverInterrupted=>altitude>0 || verticalSpeed!=0 || stun>0 || ice>0 || drift.sqrMagnitude>.01f;
        // Orbit and suspension spells renew a hold on every update. Scaling
        // their impulse alone still traps a boss forever. A resistant enemy
        // can be moved briefly before getting a chance to act again.
        bool CanHold()
        {
            float control=ControlFactor;
            if(control>.7f || hold>0)return true;
            if(escape>0)return false;
            hold=Max(.063f,1.17f*control);
            escape=hold+1.19f*(1-control)+(Elite?.95f:.39f);
            return true;
        }
        internal void Restrain(float seconds)
        {
            if(CanHold())stun=Max(stun,seconds*ControlFactor);
        }
        internal void ResetControl()=>hold=escape=verticalSpeed=altitude=0;
        internal void Recover(float dt)
        {
            footwork.cooldown=Max(0,footwork.cooldown-dt);
            call=Max(0,call-dt);answer=Max(0,answer-dt);
            assist=Max(0,assist-dt);
            skirt=Max(0,skirt-dt);
            hold=Max(0,hold-dt);escape=Max(0,escape-dt);
            ice=Max(0,ice-dt);stun=Max(0,stun-dt);
            staggerDelay=Max(0,staggerDelay-dt);
        }
        internal void Lift(float speed)
        {
            if(speed>0)
            {
                if(!CanHold())return;
                speed*=ControlFactor;
            }
            // Flight already integrates and collision-checks drift in three axes.
            if(flight!=null)drift.y=Clamp(speed,-20,11);
            else verticalSpeed=Clamp(speed,-25,12);
        }
        internal void Fall(float dt,int scenery)
        {
            // A rising bank can meet a descending body before integration.
            // Never carry its downward speed into the next loss of footing.
            if(!Airborne){verticalSpeed=0;return;}
            float dy=dt*(verticalSpeed-4.905f*dt);
            verticalSpeed-=9.81f*dt;
            if(dy>0)
            {
                var b=hitbox.bounds;
                float r=Min(b.extents.x,b.extents.y)*.8f;
                var head=b.center+Vector3.up*(b.extents.y-r);
                if(Physics.SphereCast(head,r,Vector3.up,out var hit,dy+.03f,scenery,QueryTriggerInteraction.Ignore))
                {
                    dy=Max(0,hit.distance-.03f);
                    verticalSpeed=0;
                }
            }
            altitude=Max(0,altitude+dy);
            if(altitude==0)verticalSpeed=0;
            else stun=Max(stun,.13f*ControlFactor);
        }
        public float attack,windup,tell,strikePhase,cooldown;
        public float previousStrike;
        internal float rushPortion;
        internal Vector3 attackFrom;
        public Vector3 lash;
        public bool connected;
        internal bool finalStrike;
        public DrakeFlight flight;
        public Observer watcher;
        public BeastMotion motion;
        // Approximate occupied volume from the species' size in metres.
        public float Mass=>data.Height*data.Radius*data.Radius*data.Size*data.Size*data.Size*245;
        public CapsuleCollider hitbox;
        public SphereCollider mouth;
        public MobContact contact;
        internal bool distant;
        public Renderer[] render;
        internal Renderer regalia;
        internal Renderer quill;
        internal Transform cleaver;
        internal SkinnedMeshRenderer[] alternate;
        public string[] parts;
        public Transform[] joints;
        public Vector3[] bind;
        public float incline,bank,gaze,attention;
        public int hp;
        public float ice,stun,lastHit=-100,stride,angle;
        public bool Alive=>hp>0;
        public Vector3 Center=>root.TransformPoint(hitbox.center);
    }
    readonly List<Mob> court=new(),wilds=new();
    List<Mob> pack;
    bool campaign;
    bool FieldRules=>campaign || Reviewing;
    internal bool Ascended{get;private set;}
    internal int PlayerLevel=1;
    internal Mob[] Elites{get;private set;}=System.Array.Empty<Mob>();
    internal System.Action<Mob> Slain;
    internal System.Action<Mob,int> Wounded;
    readonly Dictionary<Collider,Mob> lookup=new();
    readonly MaterialPropertyBlock props=new();
    readonly Remains gore=new();
    float footGate;
    WorldAudio fieldAudio;
    internal readonly HuntSignals signals;
    internal readonly Underfoot feet;
    readonly GameObject[] originals=new GameObject[Catalog.Length];
    internal Observer Witness{get;private set;}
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

    // Unity can retain a skinning buffer from the previous vertex layout
    // across a camera cut. Keep each skin bound to its own mesh. The two
    // levels share every bone, only one renderer per joint is enabled, and
    // the Archive never requests the distant set.
    void BindDetail(Mob m)
    {
        var meshes=field[(int)m.species];
        int layer=m.root.gameObject.layer;
        for(int j=0;j<m.render.Length;j++)
        {
            // The field profiler can hide the pack as a single draw group.
            // Collider layers and the Archive's turntable stay unchanged.
            m.render[j].gameObject.layer=layer;
            if(m.render[j] is not SkinnedMeshRenderer near)continue;
            m.alternate??=new SkinnedMeshRenderer[m.render.Length];
            var node=new GameObject("Distant "+near.name){layer=layer};
            node.transform.SetParent(near.transform,false);
            var far=m.alternate[j]=node.AddComponent<SkinnedMeshRenderer>();
            far.enabled=false;
            far.sharedMesh=meshes[j];far.sharedMaterial=near.sharedMaterial;
            far.quality=near.quality;far.bones=near.bones;far.rootBone=near.rootBone;
            far.localBounds=near.localBounds;
        }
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
            if(part is SkinnedMeshRenderer skin)
            {
                skin.enabled=false;skin.SetPropertyBlock(null);
                var next=m.alternate[j];
                next.enabled=true;
                m.render[j]=next;m.alternate[j]=skin;
            }
            else part.GetComponent<MeshFilter>().sharedMesh=meshes[j];
        }
    }
    internal Mob Last;
    internal int Kills;
    internal void Sever(Mob m,Plane plane,Vector3 push)=>gore.Sever(m,plane,push);
    internal int ActiveRemains=>gore.Active;
    public Hunt()
    {
        var camera=Object.FindAnyObjectByType<Camera>();
        if(camera)
        {
            signals=new HuntSignals(camera.transform);
            feet=new Underfoot();
        }
        pack=court;
    }
    internal IEnumerable<string> Gather()=>WorldStages.Run(BuildPack(),Random.state);
    IEnumerator<string> BuildPack()
    {
        Random.InitState(1731);
        for(int i=0;i<originals.Length;i++)
        {
            if(i==(int)Species.Colossus)yield return "The silent choir";
            if(i==(int)Species.Maw)yield return "The watchers";
            if(i==(int)Species.Pilgrim)yield return "The risen dead";
            if(i==(int)Species.Jackal)yield return "The highland beasts";
            originals[i]=Build((Species)i);
            portrait[i]=Meshes(originals[i]);
            var sample=Build((Species)i,true,originals[i]);
            field[i]=Meshes(sample);
            Object.Destroy(sample);
        }
        yield return "The patrols";
        Spawn(Species.Hart,-1,-23);
        Spawn(Species.Weaver,4,-31);
        Spawn(Species.Drake,-4,-42);
        Spawn(Species.Colossus,-11,-51);
        Spawn(Species.Tusk,12,-34);
        Spawn(Species.Scourge,16,-47);
        Spawn(Species.Mourner,-19,-42);
        // Keep one of each species at its catalog index for the checks.
        // Consume every original random draw so the older patrols retain
        // their positions, particularly the encounter at the graves.
        Spawn(Species.Maw,37,-111);
        Spawn(Species.Augur,-1.7f,-292);
        Spawn(Species.Witness,8.4f,-204);
        Spawn(Species.Pilgrim,12,-57);
        Spawn(Species.Husk,-33,-52);
        Spawn(Species.Mire,-223,-118);
        Spawn(Species.Forester,213,-112);
        Spawn(Species.Jackal,-214,-368);
        Spawn(Species.Ram,194,-359);
        Spawn(Species.Warden,-12,-610);
        for(int i=0;i<42;i++)
        {
            var species=(Species)(i%CommonSpecies);
            float side=species==Species.Mourner||species==Species.Weaver?-1:species==Species.Tusk?1:i%2==0?1:-1;
            float x=side*Random.Range(8,95);
            if(i!=14 && i!=34)Spawn(species,x,-60-i*4.2f);
        }
        for(int i=0;i<24;i++)
        {
            float x=i%3==0?Random.Range(-8f,8f):i%3==1?Random.Range(49f,63f):Random.Range(-51f,-21f);
            // Seven east-bank patrols were replaced by the later studies.
            if(i==6 || i>1 && i%3==1)continue;
            Spawn((Species)((i*3+2)%CommonSpecies),x,-259-i*5.12f);
        }
        // Keep the original pack budget and random layout elsewhere.
        GraveKeeper=pack[Catalog.Length+3];
        GraveKeeper.home=new Vector3(-60,0,-72);
        pack[Catalog.Length].home=new Vector3(-43,0,-57);
        Witness=pack[(int)Species.Witness].watcher;
        Reset();
    }
    Mob Spawn(Species type,float x,float z)
    {
        var m=Instance(type);
        BindDetail(m);
        m.hunt=this;m.Id=pack.Count;
        m.home=new(x,0,z);
        lookup.Add(m.hitbox,m);
        if(m.mouth)lookup.Add(m.mouth,m);
        m.contact=m.root.gameObject.AddComponent<MobContact>();
        pack.Add(m);
        return m;
    }
    // The archive reuses these meshes without registering a combatant.
    internal Mob Instance(Species type)
    {
        var obj=Object.Instantiate(originals[(int)type]);
        var m=new Mob{root=obj.transform,species=type,data=Catalog[(int)type],
            Title=Catalog[(int)type].Title,MaxHP=Catalog[(int)type].Health,
            render=obj.GetComponentsInChildren<Renderer>(true),hitbox=obj.GetComponent<CapsuleCollider>()};
        m.head=m.root.Find("Head");
        if(type==Species.Drake)m.flight=new DrakeFlight();
        if(type==Species.Scourge)m.mouth=m.root.Find("Tail").GetComponentInChildren<SphereCollider>(true);
        if(type==Species.Witness)
        {
            m.mouth=m.root.Find("Head").GetComponent<SphereCollider>();
            m.watcher=new Observer(m);
        }
        m.joints=new Transform[m.root.childCount];
        m.parts=new string[m.joints.Length];
        m.bind=new Vector3[m.joints.Length];
        for(int k=0;k<m.joints.Length;k++) {m.joints[k]=m.root.GetChild(k);m.parts[k]=m.joints[k].name;m.bind[k]=m.joints[k].localPosition;}
        if(m.flight==null)m.motion=new BeastMotion(m);
        return m;
    }
    internal int Count=>pack.Count;
    public Mob At(int i)=>pack[i];
    // Save-game restoration must never award the same kill twice.
    internal bool RemoveSlain(int id)
    {
        if(id<0 || id>=pack.Count || !pack[id].Alive)return false;
        var m=pack[id];
        m.hp=0;m.contact.Clear();m.watcher?.Reset();
        m.root.gameObject.SetActive(false);
        Kills++;
        return true;
    }
    public void Reset()
    {
        soundCount=0;
        Last=null;Kills=0;footGate=0;fieldAudio=null;gore.Reset();signals?.Flush();feet?.Clear();
        for(int i=0;i<pack.Count;i++)
        {
            var m=pack[i];
            m.drift=m.course=Vector3.zero;
            m.ResetControl();
            m.attack=m.windup=m.tell=m.strikePhase=m.previousStrike=m.cooldown=m.rushPortion=0;
            m.attackFrom=Vector3.zero;
            m.lash=Vector3.forward;
            m.connected=m.finalStrike=false;
            m.art=default;
            m.contact.Clear();
            m.flight?.Reset(i*1.3f);
            m.motion?.Reset(i*1.3f);
            m.incline=m.bank=m.gaze=m.attention=0;
            for(int j=0;j<m.joints.Length;j++)
                m.joints[j].SetLocalPositionAndRotation(m.bind[j],Quaternion.identity);
            m.Id=i;
            m.MaxHP=FieldRules?Vitality(m):m.data.Health;
            m.hp=m.MaxHP; m.ice=m.stun=m.grit=m.staggerDelay=m.mend=m.pursuit=0;
            m.retreat=false;
            m.watchGate=campaign && m.Id==10 && m.species==Species.Pilgrim;
            m.footDelay=m.sleeping=m.elapsed=0;m.steps=0;
            m.called=false;m.call=m.answer=0;
            m.distress=null;m.assisted=false;m.assist=0;
            m.obstacle=null;m.skirt=m.skirtSide=0;
            m.footwork=default;
            if(m.regalia && !m.Elite && m.species==Species.Pilgrim)m.regalia.enabled=true;
            m.lastHit=-100;m.angle=i*2.4f;m.stride=i;
            m.root.SetPositionAndRotation(Floor(m,m.home),Quaternion.identity);
            foreach(var r in m.render)r.SetPropertyBlock(null);
            if(m.regalia)m.regalia.SetPropertyBlock(null);
            if(m.quill)m.quill.SetPropertyBlock(null);
            m.watcher?.Reset();
            m.root.gameObject.SetActive(false);
        }
    }
    public void Tick(Vector3 player,Combat combat=null)=>Tick(player,combat,Time.deltaTime);
    internal void Tick(Vector3 player,Combat combat,float frame)
    {
        gore.Tick();
        footGate=Max(0,footGate-frame);
        fieldAudio=combat?.audio;
        combat?.Track(player,frame);
        if(soundCount>0)HearNearby(player,combat);
        foreach(var m in pack)
        {
            if(!m.Alive)continue;
            float dt=frame;
            int damage=m.contact.Consume();
            if(damage>0)
            {
                Hit(m.hitbox,damage,m.contact.direction);
                if(!m.Alive)continue;
                m.stun=Max(m.stun,.45f*m.ControlFactor);
            }
            var p=m.root.position;
            float d=(player-p).sqrMagnitude;
            // The first pilgrim stands watch on the shoulder sightline.
            // Once disturbed it stays on patrol for the rest of this life.
            if(m.watchGate && (player.z<=-11 || m.pursuit>0))m.watchGate=false;
            // Only movement and posing pause in the distance. Status timers still expire.
            float oldIce=m.ice;
            m.Recover(dt);
            if((oldIce>0 && m.ice==0) || (m.lastHit>=0 && Time.time-m.lastHit>=3 && Time.time-dt-m.lastHit<3))
            {
                foreach(var r in m.render)if(r!=m.watcher?.lids)r.SetPropertyBlock(null);
                if(m.regalia)m.regalia.SetPropertyBlock(null);
                if(m.quill)m.quill.SetPropertyBlock(null);
            }
            bool stalk=Reviewing?ReviewAlert(m,p,d,dt):
                campaign?Engage(m,player,p,d,dt):d<15*15 && player.z< -11;
            if(!stalk && d>62*62)m.windup=m.attack=m.strikePhase=m.tell=0;
            if(!Reviewing && d>ActiveRange*ActiveRange)
            {
                m.footwork=default;
                m.elapsed=m.sleeping=0;
                if(m.root.gameObject.activeSelf)m.root.gameObject.SetActive(false);
                if(m.retreat && (player-m.home).sqrMagnitude>108*108)
                {
                    m.root.position=Floor(m,m.home);
                    m.ResetControl();
                    m.retreat=false;m.pursuit=0;m.drift=Vector3.zero;
                    m.motion?.Reset(m.Id*1.3f);
                    m.flight?.Reset(m.Id*1.3f);
                }
                continue;
            }
            Detail(m,d);
            bool arriving=!m.root.gameObject.activeSelf;
            if(arriving)m.root.gameObject.SetActive(true);
            feet?.Consider(m,d);
            if(!FieldRules && !stalk && d>62*62)continue;
            // Distant patrols keep walking. Stagger movement and rig
            // updates by identity to spread out the work.
            // Timers, close combat and hit reactions always run every frame.
            if(FieldRules && !stalk && d>36*36 && m.drift.sqrMagnitude<.01f &&
                !m.Airborne && m.stun<=0 && m.ice<=0 && Time.time-m.lastHit>3)
            {
                float interval=m.flight!=null?.052f:d>62*62?.097f:.049f;
                if(!arriving)
                {
                    m.elapsed+=frame;
                    m.sleeping-=frame;
                    if(m.sleeping>0)continue;
                    dt=m.elapsed;
                }
                m.sleeping=arriving?interval*Repeat(.618034f*m.Id,1):Max(0,m.sleeping+interval);
            }
            else m.sleeping=0;
            m.elapsed=0;
            var v=player-p;v.y=0;
            bool stepping=(m.footwork.active || m.footwork.hurt) && StepAside(m,player,v,combat,dt);
            float notice=stalk?SmoothStep(0,1,InverseLerp(13,4,Sqrt(d))):0;
            m.attention=MoveTowards(m.attention,notice,dt*(m.ice>0?.57f:2.6f));
            combat?.Prepare(m,player,stalk && !stepping,dt);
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
            float roam=!FieldRules?4:m.retreat || m.watchGate?0:m.Elite?2.5f:2.9f;
            var goal=stepping?m.footwork.goal:stalk?player:Reviewing?ReviewPath(m,dt):m.home+new Vector3(Sin(m.angle)*roam,0,Cos(m.angle)*roam);
            var delta=goal-p;delta.y=0;
            if(!stalk && !Reviewing)m.angle+=dt*m.data.Pace*.22f;
            float circle=m.species switch
            {
                Species.Witness=>2.1f,Species.Pilgrim=>1.63f,Species.Husk=>1.45f,
                Species.Mire=>7,Species.Forester=>6,Species.Warden=>9,Species.Ram=>5,_=>3.2f
            };
            if(!stepping && stalk && v.sqrMagnitude<circle*circle)
            {
                delta=Vector3.Cross(Vector3.up,v);
                if(FieldRules)
                {
                    if((m.Id&1)!=0)delta=-delta;
                    // Long-range hunters back out of a clinch. Melee still
                    // closes to striking distance between attacks.
                    if(circle>=5)delta-=v*(1.5f*InverseLerp(circle,.75f,v.magnitude));
                }
            }
            float speed=m.data.Pace*(stalk?1.36f:1);
            if(FieldRules)
            {
                // A hit draws the animal out of its patrol. At long range
                // it accelerates to close on the caster.
                if(stalk && d>9*9 && (m.pursuit>0 || m.Level>=6))
                    speed=Max(speed,Min(6.7f,1.8f+m.data.Pace+.093f*m.Level+.23f*m.Gap));
                if(m.retreat)speed=Max(speed,3.9f);
            }
            bool striking=m.attack>0 || m.finalStrike;
            if(stepping)speed=m.footwork.speed;
            if(m.stun>0 || m.windup>0 || m.watchGate)speed=0;
            else if(striking)speed=Combat.Rush(m);
            else if(m.ice>0)speed*=1-.78f*m.ControlFactor;
            var advance=striking?m.course:delta.normalized;
            if(Reviewing && !stalk && dt>0)speed=Min(speed,delta.magnitude/dt);
            if(FieldRules && stalk && !striking && speed>0 && d<24*24)advance=Separate(m,advance);
            if(m.species==Species.Colossus && !striking)speed*=.65f+.67f*Abs(Cos(m.stride));
            int mask=Physics.DefaultRaycastLayers & ~(1<<12);
            if(speed>0 && advance.sqrMagnitude>.001f)
            {
                var center=m.Center;
                float probe=.29f;
                if(FieldRules && stalk)
                {
                    // Allow room for the body and a slight lean while turning.
                    probe=m.hitbox.radius*m.data.Size+.08f;
                    center.y=Max(center.y,p.y+probe+.48f);
                }
                if(Physics.SphereCast(center,probe,advance,out var wall,Max(.75f,speed*dt+.04f),mask,QueryTriggerInteraction.Ignore))
                {
                    if(striking)speed=Min(speed,Max(0,wall.distance-.04f)/Max(.00001f,dt));
                    else if(FieldRules && stalk)
                        advance=Around(m,wall,advance,center,probe,mask,dt,ref speed);
                    else
                    {
                        advance=Vector3.Cross(wall.normal,Vector3.up).normalized;
                        if(!stalk)m.angle+=dt;
                    }
                }
            }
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
            var previous=m.root.position;
            var heading=m.root.forward;
            p+=advance*speed*dt;
            Constrain(m,ref p);
            m.root.position=Settle(m,p,dt,mask,!striking && m.drift.sqrMagnitude<.01f);
            if(m.attack>0 && !m.art.Live && m.species is Species.Weaver or Species.Jackal)
                m.root.position+=Vector3.up*((m.species==Species.Jackal?.53f:.68f)*Sin(PI*m.strikePhase));
            combat?.Resolve(m,player);
            Vector3 look=m.attack>0 || m.windup>0?m.course:stepping?m.footwork.bearing:stalk?v:advance;
            float turn=m.windup>0?9:m.species==Species.Colossus?2.8f:5.5f;
            if(!m.watchGate && look.sqrMagnitude>.001f)
            {
                var facing=Quaternion.LookRotation(look);
                // Lean with the grade of the ground, but keep hovering creatures upright.
                bool grounded=m.species is not (Species.Mourner or Species.Drake or Species.Augur or Species.Warden);
                if(grounded && d<35*35)
                {
                    float Grade(Vector3 axis)
                    {
                        var a=p+axis*.52f;var b=p-axis*.52f;
                        return Clamp((Sole(m,a)-Sole(m,b))*48,-19,19);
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
            m.motion.Advance(m,p-previous,heading,dt);
            Animate(m,true,!m.Airborne,dt);
            if(FieldRules && combat!=null && d<14*14)
            {
                m.footDelay=Max(0,m.footDelay-dt);
                if(m.motion.Touchdown && footGate<=0 && m.footDelay<=0)
                    Land(m,combat.audio,d);
            }
            if((m.art.Live || m.Legacy==Rook) && (m.attack>0 || m.windup>0) && combat!=null && !combat.Sandbox)
                signals?.Draw(m);
            if(m.Lantern && d<30*30)signals?.Lantern(m);
            if(m.answer>0 && d<39*39)signals?.Answer(m);
        }
        signals?.Flush();
        feet?.Flush(player);
    }

    // Generate sound only on a supporting foot's first frame. A pack of
    // skittering creatures shares this budget with the heavier hoofbeats.
    void Land(Mob m,WorldAudio audio,float distanceSq)
    {
        var point=m.motion.Contact;
        var sound=WorldAudio.Ground(point);
        if(sound!=WorldAudio.Cue.Splash)
        {
            if(m.species==Species.Forester)sound=WorldAudio.Cue.Rustle;
            if(m.species==Species.Pilgrim && m.steps%3==1)sound=WorldAudio.Cue.Chitin;
            if(m.species==Species.Colossus && m.steps%2==1)sound=WorldAudio.Cue.StepSlate;
        }
        float pitch=Clamp(1.18f-.18f*m.data.Height*m.data.Size+.07f*Sin(m.Id+2.61f*m.steps),.59f,1.24f);
        float gain=(m.Elite?.26f:.15f)*InverseLerp(14*14,2*2,distanceSq);
        audio.Play(sound,point,gain,pitch);
        footGate=.173f;m.footDelay=.294f;m.steps++;
    }
    internal void Animate(Mob m,bool moving=true,bool terrain=false,float elapsed=-1)
    {
        float hit=Time.time-m.lastHit;
        if(hit<3 || m.ice>0)
        {
            props.SetFloat("_Wound",Exp(-hit*17));
            props.SetFloat("_Frost",Clamp01(m.ice*2));
            foreach(var r in m.render)if(r!=m.watcher?.lids)r.SetPropertyBlock(props);
            if(m.regalia)m.regalia.SetPropertyBlock(props);
            if(m.quill)m.quill.SetPropertyBlock(props);
        }
        if(m.flight!=null)
            for(int i=0;i<m.joints.Length;i++)m.flight.Pose(m,i);
        else m.motion.Pose(m,moving,terrain,elapsed>=0?elapsed:terrain?Time.deltaTime:Time.unscaledDeltaTime);
    }

    internal Mob Owner(Collider col)=>lookup.TryGetValue(col,out var m)?m:null;

    public bool Hit(Collider collider,int amount,Vector3 dir,float ice=0)
    {
        if(amount<=0 || !lookup.TryGetValue(collider,out var m)||!m.Alive)return false;
        if(FieldRules)
        {
            int gap=m.Gap;
            amount=Max(1,RoundToInt(amount/(1+.067f*gap*gap)));
            if(m.Shield && m.attack<=0 && m.windup<=0 && Vector3.Dot(dir.normalized,m.root.forward)<-.39f)
            {
                amount=Max(1,amount-Min(29,RoundToInt(.78f*amount)));
                gore.Drop(m,dir.normalized);
                m.regalia.enabled=false;
                fieldAudio?.Play(WorldAudio.Cue.Chitin,m.Center,.81f,.72f);
            }
            if(Time.time-m.lastHit>2.4f)m.grit=0;
            m.watchGate=false;
            m.pursuit=13;
            if(m.sentry is {assisted:false,Alive:true} ally)ally.distress=m;
            m.assist=0;
        }
        Last=m;m.lastHit=Time.time;m.ice=Max(ice*m.ControlFactor,m.ice);
        if(!FieldRules)m.stun=.134f;
        var impulse=m.root.InverseTransformDirection(dir.normalized)*Clamp(amount/42f,.3f,1);
        if(m.flight!=null)m.flight.Impact=impulse;
        else m.motion.Impact=impulse;
        bool interrupt=collider==m.mouth || amount>=45 || ice>0;
        if(FieldRules)
        {
            m.grit+=amount*(ice>0?1.4f:1);
            interrupt=collider==m.mouth && (m.Gap==0 || m.staggerDelay<=0) ||
                m.staggerDelay<=0 && m.grit>=Max(42,m.MaxHP*(m.Elite?.23f:.31f));
            // Once an elite's ground warning locks, the player can rely on
            // that timing. Accumulated stagger still applies after release.
            if(m.Elite && m.Committed)interrupt=false;
        }
        if(interrupt)
        {
            bool interruptedTell=m.windup>0 && m.art.Live;
            if(interruptedTell)m.art.Interrupted();
            // An interrupted guardian has to restart the entire warning.
            // Give it a short recovery so a fast volley can earn time
            // without cancelling every answer before the fight is over.
            m.cooldown=Max(m.cooldown,interruptedTell && m.RegionalGuardian?.19f:1.1f*m.ControlFactor);
            m.windup=m.attack=m.tell=m.strikePhase=0;
            m.stun=Max(m.stun,collider==m.mouth?.85f*Sqrt(m.ControlFactor):.35f*m.ControlFactor);
            m.grit=0;m.staggerDelay=m.Elite?2.65f:1.35f;
        }
        var push=Vector3.ProjectOnPlane(dir,Vector3.up)*(amount*3.8f*m.ControlFactor/(m.Mass+38));
        m.drift=Vector3.ClampMagnitude(m.drift+push,3.6f);
        int dealt=Min(amount,m.hp);
        m.hp-=dealt;
        if(campaign && !Reviewing && m.Alive && CanSidestep(m))m.footwork.hurt=true;
        Wounded?.Invoke(m,dealt);
        if(m.Alive && m.Lantern && !m.called)Muster(m);
        if(!m.Alive)
        {
            Kills++;
            gore.Scatter(m,dir);
            m.root.gameObject.SetActive(false);
            Slain?.Invoke(m);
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
            any|=Hit(m.hitbox,RoundToInt(SpellDamage.Fracture*power),dir);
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
            Hit(col,RoundToInt(Lerp(SpellDamage.Halo,SpellDamage.HaloEdge,d/3.75f)*(.5f*exposed)*power),path);
        }
    }
    public void Readout(float w,float h,GUIStyle label)
    {
        if(Last==null||Time.time-Last.lastHit>2.6f)return;
        var m=Last;
        GUI.color=new Color(.055f,.018f,.013f,.9f);
        GUI.DrawTexture(new Rect(w/2-110,63,220,5),Texture2D.whiteTexture);
        GUI.color=new Color(.76f,.17f,.08f);
        if(m.hp>0)GUI.DrawTexture(new Rect(w/2-110,63,220f*m.hp/m.MaxHP,5),Texture2D.whiteTexture);
        GUI.color=new Color(.96f,.86f,.7f);
        GUI.Label(new Rect(0,30,w,30),(FieldRules?"Lv "+m.Level+"    ":"")+m.Title+"    /    "+(m.Alive?m.hp+" HP":"Slain     "+Kills),label);
    }
}

using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Short-cast elemental library. Flight and after-effects own separate pooled slots.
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
        new("Rime Needle","Rime",.16f,62,26,new(.34f,1.57f,2.26f)),
        new("Forked Sky","Storm",.29f,51,38,new(1.44f,1.14f,2.62f)),
        new("Shale Uprising","Shale",.44f,42,67,new(1.42f,.67f,.18f))
    };
    sealed class Shot
    {
        public int kind;
        public Vector3 at,dir,start;
        public float born,impact;
        public Transform model;
        public LineRenderer[] arcs;
        public AudioSource source;
        public bool struck;
    }
    readonly List<Shot> slots=new();
    readonly Material discharge=new Material(Resources.Load<Shader>("Arc"));
    readonly Material radiant=new Material(Resources.Load<Shader>("Radiance"));
    readonly Material stone=new Material(Resources.Load<Shader>("Bestiary"));
    readonly Hunt hunt;
    readonly Breakables props;
    readonly Transform eye,focus;
    readonly ParticleSystem flurry;
    readonly Mesh[] models=new Mesh[3];
    readonly AudioClip[] voices=new AudioClip[3];
    readonly Collider[] nearby=new Collider[32];
    float began;
    int kind;
    public bool Charging{get;private set;}
    public float Charge=>Charging?Clamp01((Time.unscaledTime-began)/Book[kind].time):0;
    public Elements(Transform eye,Breakables props)
    {
        this.eye=eye; this.props=props;hunt=props.hunt;
        stone.SetTexture("_Skin",Resources.Load<Texture2D>("Library/lichen_rock"));
        stone.SetTexture("_Detail",Resources.Load<Texture2D>("Stonework/dark_rock_diff_2k"));
        for(int i=0;i<3;i++)
        {
            voices[i]=Resources.Load<AudioClip>("Audio/"+Book[i].sound);
            var batch=new Shape();
            if(i==0)
            {
                for(int j=0;j<8;j++)
                {
                    float a=j*PI/4;
                    Vector3 v=new Vector3(Cos(a),Sin(a),0)*.09f;
                    batch.Spindle(v,v*1.36f+Vector3.back*(.24f+.17f*Abs(Sin(j))),.041f,0,new(.26f,.74f,1.21f,.9f),5);
                }
                batch.Spindle(Vector3.back*.46f,Vector3.forward*.52f,.091f,0,new(1.87f,2.55f,3.3f),6);
            }
            if(i==1)
            {
                for(int k=0;k<5;k++)
                {
                    float a=2*PI*k/5;
                    batch.Gem(new Vector3(Cos(a),Sin(a),0)*.112f,.088f,new(2.55f,2.12f,4));
                }
            }
            if(i==2)
            {
                for(int k=0;k<17;k++)
                {
                    float a=k*2.4f,r=.39f+.098f*k;
                    var root=new Vector3(Cos(a)*r,-.63f,Sin(a)*r);
                    var top=root*1.16f+Vector3.up*(2.57f-.069f*k+.34f*Sin(k*4));
                    batch.Spindle(root,top,.405f,.011f,new(.21f,.159f,.104f,.48f),5);
                    batch.Spindle(root*.93f,Vector3.Lerp(root,top,.69f)+Vector3.right*.26f,.25f,.016f,new(.117f,.09f,.08f,.35f),5);
                    batch.Spindle(root*.84f,top*.88f+Vector3.up*.07f,.13f,0,new(2.8f,.79f,.113f),4);
                }
            }
            var obj=batch.Mount(null,Vector3.zero,stone,"Spell form");
            models[i]=obj.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(obj.gameObject);
        }
        focus=Model("Concentration");
        flurry=new GameObject("Spell fragments").AddComponent<ParticleSystem>();
        flurry.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=flurry.main;
        main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=880;
        main.useUnscaledTime=true;main.gravityModifier=.38f;
        var emission=flurry.emission;emission.enabled=false;
        var shape=flurry.shape;shape.enabled=false;
        var fade=flurry.sizeOverLifetime;
        fade.enabled=true;fade.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
        var fx=flurry.GetComponent<ParticleSystemRenderer>();
        fx.sharedMaterial=radiant;fx.renderMode=ParticleSystemRenderMode.Stretch;fx.velocityScale=.053f;fx.lengthScale=1;
        flurry.Play();
    }

    Transform Model(string name)
    {
        var o=new GameObject(name);
        o.AddComponent<MeshFilter>();
        o.AddComponent<MeshRenderer>().sharedMaterial=stone;
        o.SetActive(false);
        return o.transform;
    }
    Shot Acquire()
    {
        foreach(var existing in slots)
            if(existing.struck && Time.unscaledTime-existing.impact>1.1f)return existing;
        var s=new Shot{model=Model("Element"),arcs=new LineRenderer[6],source=eye.gameObject.AddComponent<AudioSource>()};
        for(int i=0;i<s.arcs.Length;i++)
        {
            var line=new GameObject("Discharge").AddComponent<LineRenderer>();
            line.sharedMaterial=discharge;
            line.textureMode=LineTextureMode.Stretch;
            line.numCornerVertices=1;
            line.enabled=false;
            s.arcs[i]=line;
        }
        slots.Add(s);
        return s;
    }
    public void Begin(int slot)
    {
        kind=slot;began=Time.unscaledTime;Charging=true;
        focus.GetComponent<MeshFilter>().sharedMesh=models[kind];
        focus.gameObject.SetActive(true);
    }
    public void Cancel()
    {
        Charging=false;
        if(focus)focus.gameObject.SetActive(false);
    }
    public void Release(Ray ray,Vector3 hand)
    {
        if(!Charging)return;
        bool launch=Charge>=1;
        Cancel();
        if(!launch)return;
        var s=Acquire();
        s.kind=kind;s.dir=ray.direction;s.start=s.at=ray.origin;s.born=Time.unscaledTime;s.struck=false;
        foreach(var a in s.arcs)a.enabled=false;
        s.model.GetComponent<MeshFilter>().sharedMesh=models[kind];
        s.model.rotation=Quaternion.LookRotation(s.dir);
        s.model.localScale=Vector3.one;
        s.model.position=s.at;
        s.model.gameObject.SetActive(false);
        s.source.Stop();
        s.source.clip=voices[kind];
        s.source.pitch=Random.Range(.925f,1.057f);
        s.source.volume=.76f;
        s.source.Play();
        if(kind==0)return;
        bool touch=Physics.Raycast(ray,out var hit,Book[kind].range);
        s.at=touch?hit.point:ray.GetPoint(Book[kind].range);
        if(kind==1)
        {
            Arc(s,0,hand,s.at);
            Strike(s,touch?hit.collider:null);
        }
        else
        {
            // Telegraph the eruption briefly at the selected surface.
            if(touch && hit.collider.gameObject.layer==12 && Physics.Raycast(hit.point+Vector3.up*.1f,Vector3.down,out var soil,6,1))
            {
                s.at=soil.point;hit=soil;
            }
            s.model.rotation=touch?Quaternion.FromToRotation(Vector3.up,hit.normal):Quaternion.identity;
            s.model.position=s.at;
            s.model.localScale=Vector3.one*.05f;
            s.model.gameObject.SetActive(touch);
            s.dir=touch?hit.normal:Vector3.zero;
        }
    }
    void Arc(Shot s,int index,Vector3 start,Vector3 end)
    {
        for(int layer=0;layer<2;layer++)
        {
            var a=s.arcs[index*2+layer];
            a.positionCount=29;
            a.enabled=true;
            a.startColor=a.endColor=layer==0?new Color(5,4.6f,7):Book[1].color*.57f;
            a.startWidth=layer==0?.028f:.154f;a.endWidth=a.startWidth*.77f;
            for(int j=0;j<=28;j++)
            {
                float t=j/28f;
                var p=Vector3.Lerp(start,end,t)+Random.insideUnitSphere*(Sin(PI*t)*Min(.39f,(end-start).magnitude*.028f));
                a.SetPosition(j,layer==0?p:s.arcs[index*2].GetPosition(j));
            }
        }
    }
    void Dust(Vector3 p,Vector3 velocity,Color tint,float size)
    {
        flurry.Emit(new ParticleSystem.EmitParams{position=p,velocity=velocity,startSize=size,startColor=tint,startLifetime=Random.Range(.18f,.64f)},1);
    }
    void Strike(Shot s,Collider target)
    {
        s.struck=true;s.impact=Time.unscaledTime;
        var spec=Book[s.kind];
        for(int i=0;i<72;i++)Dust(s.at,Random.insideUnitSphere*4+Vector3.up,spec.color,Random.Range(.039f,.169f));
        if(s.kind==0)
        {
            s.model.gameObject.SetActive(false);
            if(target) hunt.Hit(target,spec.damage,s.dir,1.85f);
        }
        else if(s.kind==1)
        {
            if(target && hunt.Hit(target,spec.damage,s.dir))
            {
                int n=Physics.OverlapSphereNonAlloc(s.at,8,nearby,1<<12);
                int chain=1;
                for(int i=0;i<n && chain<=2;i++)
                {
                    var mob=nearby[i];
                    if(mob==target)continue;
                    var center=mob.bounds.center;
                    if(Physics.Linecast(s.at,center,Physics.DefaultRaycastLayers & ~(1<<12)))continue;
                    Arc(s,chain++,s.at,center);
                    hunt.Hit(mob,24,(center-s.at).normalized);
                }
            }
        }
        else if(s.dir!=Vector3.zero)
        {
            int n=Physics.OverlapSphereNonAlloc(s.at,2.57f,nearby,1<<12);
            for(int i=0;i<n;i++)hunt.Hit(nearby[i],spec.damage,Vector3.up);
            props.buildings.Blast(s.at);
            props.Blast(s.at);
        }
    }
    public void Tick(Vector3 hand)
    {
        float now=Time.unscaledTime,best=0;
        Vector3 pos=Vector3.zero;Color tint=Color.black;
        if(Charging)
        {
            focus.SetPositionAndRotation(hand,eye.rotation*Quaternion.Euler(-21,14,now*176));
            focus.localScale=Vector3.one*Charge*(kind==2?.086f:.72f);
            if(Random.value<Time.unscaledDeltaTime*36) Dust(hand+Random.onUnitSphere*.088f,Random.insideUnitSphere*.46f,Book[kind].color,.024f*Charge);
            pos=hand;tint=Book[kind].color;best=Charge;
        }
        foreach(var s in slots)
        {
            if(!s.struck)
            {
                float age=now-s.born;
                if(s.kind==0)
                {
                    float distance=Min(Book[0].range,age*52);
                    float step=distance-Vector3.Distance(s.start,s.at);
                    if(step>0 && Physics.SphereCast(s.at,.1f,s.dir,out var hit,step))
                    {
                        s.at=hit.point;Strike(s,hit.collider);
                    }
                    else
                    {
                        s.at=s.start+s.dir*distance;
                        s.model.position=s.at;
                        s.model.gameObject.SetActive(distance>.93f);
                        if(distance>1.42f && step>0)for(int i=0;i<3;i++)Dust(s.at+Random.insideUnitSphere*.08f,-s.dir*Random.value,Book[0].color,.037f);
                        if(distance>=Book[0].range)Strike(s,null);
                    }
                }
                else if(age>=.18f)Strike(s,null);
            }
            float t=s.struck?now-s.impact:0;
            if(s.kind==1)foreach(var a in s.arcs) if(a.enabled && t>.18f)a.enabled=false;
            if(s.kind==2 && s.struck && s.model.gameObject.activeSelf)
            {
                float extent=SmoothStep(.05f,1,t/.13f)*(1-SmoothStep(0,1,(t-.58f)/.48f));
                s.model.localScale=new Vector3(1,extent,1);
                if(t>1.06f)s.model.gameObject.SetActive(false);
            }
            float light=s.struck?1.82f*Exp(-t*7):.4f;
            if(light>best){best=light;pos=s.at;tint=Book[s.kind].color;}
        }
        Shader.SetGlobalVector("_Element",new Vector4(pos.x,pos.y,pos.z,best));
        Shader.SetGlobalColor("_Hue",tint);
    }
    public void Clear()
    {
        Cancel();
        if(flurry)flurry.Clear();
        foreach(var s in slots)
        {
            if(s.source)s.source.Stop();
            if(s.model)s.model.gameObject.SetActive(false);
            foreach(var a in s.arcs)if(a)a.enabled=false;
            s.struck=true;s.impact=-10;
        }
        Shader.SetGlobalVector("_Element",Vector4.zero);
    }
}

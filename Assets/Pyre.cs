using UnityEngine;
using System.Collections.Generic;

// Cinder Halo travels along the committed aim, independent of subsequent camera motion.
internal sealed class Pyre
{
    readonly Transform eye;
    readonly Breakables props;
    readonly Paving paving;
    readonly List<Stone> pieces;
    readonly AudioSource kindle,launch,burst;
    readonly Transform[] sheets=new Transform[6];
    readonly Material[] fire=new Material[6];
    readonly Vector3[] offset=new Vector3[6];
    readonly ParticleSystem sparks;
    Vector3 position,direction,right;
    float carry,began,launchTime=-10,impact=-10,travel,last;
    bool flying;
    public bool Charging {get;private set;}
    public float Charge=>Charging?Mathf.Clamp01((Time.unscaledTime-began)/.65f):0;
    public bool Flying=>flying;
    public Vector3 Position=>position;
    public Vector3 Direction=>direction;
    public Vector4 Glow {get;private set;}
    public bool Shoulder;
    public Vector3 Hand;
    public float SinceImpact=>Time.unscaledTime-impact;
    public bool Ready=>!Charging && !flying && Time.unscaledTime-impact>1.12f;
    public float Kick=>2.3f*Mathf.Exp(-7*(Time.unscaledTime-launchTime))*Mathf.Sin(17*(Time.unscaledTime-launchTime))
        +Mathf.Exp(-6*(Time.unscaledTime-impact))*Mathf.Sin(50*(Time.unscaledTime-impact))*2.1f;

    internal Pyre(Transform eye,Breakables props,Paving paving,List<Stone> pieces)
    {
        this.eye=eye; this.props=props; this.paving=paving; this.pieces=pieces;
        AudioSource Voice(string id,bool loop=false)
        {
            var voice=eye.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.clip=Resources.Load<AudioClip>("Audio/Pyre"+id);
            if(!voice.clip) throw new System.InvalidOperationException("Missing Pyre"+id);
            voice.loop=loop;
            return voice;
        }
        kindle=Voice("Kindle",true);launch=Voice("Launch");burst=Voice("Burst");
        for(int i=0;i<sheets.Length;i++)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Quad);
            obj.name=i==0?"Cinder Halo":"Convection";
            Object.Destroy(obj.GetComponent<Collider>());
            sheets[i]=obj.transform;
            var renderer=obj.GetComponent<Renderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial=fire[i]=new Material(Resources.Load<Shader>("Pyre"));
            obj.SetActive(false);
        }
        sparks=new GameObject("Cinders").AddComponent<ParticleSystem>();
        sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=sparks.main;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=1200;
        main.gravityModifier=.72f;
        main.useUnscaledTime=true;
        var emission=sparks.emission; emission.enabled=false;
        var shape=sparks.shape; shape.enabled=false;
        var size=sparks.sizeOverLifetime;
        size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
        var rendererFX=sparks.GetComponent<ParticleSystemRenderer>();
        rendererFX.sharedMaterial=new Material(Resources.Load<Shader>("Radiance"));
        rendererFX.renderMode=ParticleSystemRenderMode.Stretch;
        rendererFX.velocityScale=.023f;
        rendererFX.lengthScale=1;
        sparks.Play();
    }

    public void Begin()
    {
        if(!Ready) return;
        Charging=true;
        began=Time.unscaledTime;
        kindle.volume=0;
        kindle.Play();
    }
    public void Release(Ray? aim=null)
    {
        if(!Charging) return;
        bool full=Charge>=1;
        Charging=false;
        kindle.Stop();
        if(!full) return;
        var ray=aim??new Ray(eye.position,eye.forward);
        direction=ray.direction;
        right=Vector3.ProjectOnPlane(eye.right,direction).normalized;
        position=ray.origin;
        launchTime=last=Time.unscaledTime;
        travel=0;
        flying=true;
        burst.volume*=.28f;
        launch.Play();
    }
    public void Clear()
    {
        flying=Charging=false;
        impact=launchTime=-10;
        if(kindle) kindle.Stop();
        if(launch) launch.Stop();
        if(burst) burst.Stop();
        if(sparks) sparks.Clear();
        foreach(var sheet in sheets) if(sheet) sheet.gameObject.SetActive(false);
        Glow=Vector4.zero;
    }
    void Emit(Vector3 p,Vector3 v,float lifetime,float scale)
    {
        var particle=new ParticleSystem.EmitParams{
            position=p,velocity=v,startLifetime=lifetime,startSize=scale,
            startColor=new Color(1,Random.Range(.19f,.83f),.038f)};
        sparks.Emit(particle,1);
    }
    void Explode(bool solid)
    {
        impact=Time.unscaledTime;
        flying=false;
        launch.volume=.13f;
        burst.volume=solid?.87f:.51f;
        burst.Play();
        for(int i=0;i<offset.Length;i++)
            offset[i]=i==0?Vector3.zero:Random.onUnitSphere*1.49f+Vector3.up*.69f;
        for(int i=0;i<245;i++)
            Emit(position,Random.onUnitSphere*Random.Range(2f,12f)+Vector3.up*2,Random.Range(.44f,1.76f),Random.Range(.035f,.127f));
        if(!solid) return;
        props.buildings.Blast(position);
        props.hunt.Blast(position);
        props.Blast(position);
        paving.Break(position,direction);
        for(int i=pieces.Count-1;i>=0 && pieces.Count<32;i--)
        {
            var s=pieces[i];
            var center=s.body.worldCenterOfMass;
            if(Vector3.Distance(center,position)>3.65f) continue;
            var normal=(Vector3.up+.45f*right).normalized;
            if(s.Split(new Plane(normal,center),direction*3+Vector3.up*4,pieces)) pieces.RemoveAt(i);
        }
        foreach(var col in Physics.OverlapSphere(position,4.5f))
            if(col.attachedRigidbody && !col.attachedRigidbody.isKinematic)
                col.attachedRigidbody.AddExplosionForce(7.5f,position,4.5f,1.3f,ForceMode.VelocityChange);
    }
    public void Tick()
    {
        float now=Time.unscaledTime;
        if(!Charging && !flying && SinceImpact>2 && !sheets[0].gameObject.activeSelf) {Glow=Vector4.zero;return;}
        if(flying)
        {
            float step=Mathf.Min(95-travel,(now-last)*23);
            last=now;
            if(step>0 && Physics.SphereCast(position,.17f,direction,out var hit,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                position=hit.point+hit.normal*.24f;
                Explode(true);
            }
            else
            {
                position+=direction*step;
                travel+=step;
                if(travel>=94.99f) Explode(false);
            }
        }
        float age=now-impact;
        bool active=Charging||flying;
        float strength=Charging?Charge:1;
        if(Charging)
        {
            position=Shoulder?Hand:eye.position+eye.forward*1.44f-eye.up*.39f+eye.right*.28f;
            direction=eye.forward;
            right=eye.right;
            kindle.volume=.61f*strength;
            launch.volume=.89f;
        }
        var up=Vector3.Cross(direction,right);
        for(int i=0;i<sheets.Length;i++)
        {
            var sheet=sheets[i];
            bool visible=active?i==0 && (Charging || travel>.55f):age<1.72f;
            if(sheet.gameObject.activeSelf!=visible) sheet.gameObject.SetActive(visible);
            if(!visible) continue;
            if(active)
            {
                float t=now-began;
                float radius=Charging?(Shoulder?.43f:.59f)*strength:Mathf.Lerp(.59f,1.63f,Mathf.Clamp01(travel/6));
                var at=Charging?position:position+direction*Mathf.Max(0,1.42f-travel);
                // The plane contains the flight vector. Bank around that axis,
                // with a shallow wobble to keep the spinning face visible from behind.
                float flight=now-launchTime;
                var pose=Charging?Quaternion.LookRotation(direction,up)*Quaternion.Euler(32,12,t*177):
                    Quaternion.LookRotation(direction,up)*Quaternion.AngleAxis(13+22*Mathf.Sin(flight*4),Vector3.forward)*
                    Quaternion.Euler(79+4*Mathf.Sin(flight*7),0,t*260);
                sheet.SetPositionAndRotation(at,pose);
                sheet.localScale=Vector3.one*radius*2;
                fire[i].SetVector("_Burn",new Vector4(t,strength,0,0));
                carry+=Mathf.Min(.05f,Time.unscaledDeltaTime)*(Charging?156:385);
                for(;carry>=1;carry--)
                {
                    var v=Random.insideUnitCircle.normalized;
                    var rim=(sheet.right*v.x+sheet.up*v.y)*radius*.54f;
                    Emit(at+rim,Vector3.Cross(sheet.forward,rim)*4+Vector3.up*1.6f,Random.Range(.14f,.56f),.048f*strength);
                }
            }
            else
            {
                float spread=1-Mathf.Exp(-age*9);
                var p=position+offset[i]*spread+Vector3.up*(age*age*1.55f+age*.89f);
                sheet.SetPositionAndRotation(p,eye.rotation);
                sheet.localScale=Vector3.one*(.42f+spread*(i==0?6.9f:3.45f)+age*1.45f);
                fire[i].SetVector("_Burn",new Vector4(age,1,1,i));
            }
        }
        float light=active?strength*(1.55f+.31f*Mathf.Sin(now*39)):12*Mathf.Exp(-age*4.2f);
        Glow=new Vector4(position.x,position.y,position.z,light);
    }
}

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
    float projectionScale;
    readonly Transform circle,disc;
    readonly Material flames,plasma;
    internal const float MergeTime=.25f;
    // Tilt the face towards the caster, then cant it across the line of sight.
    // Pitch and roll affect only the art, never the projectile's velocity.
    static Quaternion Bank(float pitch,float roll)=>
        Quaternion.AngleAxis(roll,Vector3.forward)*Quaternion.Euler(-pitch,0,0);
    const float RingRadius=1.06f,Projection=1.98f;
    Vector3 origin,launchPoint;
    Quaternion heldTilt;
    float ash;
    public bool RingVisible=>circle.gameObject.activeSelf;
    internal float FaceAlignment=>Mathf.Abs(Vector3.Dot(disc.up,direction));
    internal Vector3 DiscCenter=>disc.position;
    internal Vector3 LaunchPoint=>launchPoint;
    public Vector4 RingLight{get;private set;}
    public float SinceImpact=>Time.unscaledTime-impact;
    public bool Ready=>!Charging && !flying && Time.unscaledTime-impact>1.12f;
    float FlightAge=>Mathf.Max(0,Time.unscaledTime-launchTime-MergeTime);
    public float Kick=>.72f*Mathf.Exp(-7*FlightAge)*Mathf.Sin(17*FlightAge)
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
            obj.name="Convection";
            Object.Destroy(obj.GetComponent<Collider>());
            sheets[i]=obj.transform;
            var renderer=obj.GetComponent<Renderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial=fire[i]=new Material(Resources.Load<Shader>("Pyre"));
            obj.SetActive(false);
        }
        // One small periodic noise field shared by the held ring and every cast.
        if(!Shader.GetGlobalTexture("_Eddies"))
        {
            var texture=new Texture3D(48,48,48,TextureFormat.R8,false)
                {name="Cinder turbulence",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var bytes=new byte[48*48*48];
            new System.Random(234).NextBytes(bytes);
            texture.SetPixelData(bytes,0);
            texture.Apply(false,true);
            Shader.SetGlobalTexture("_Eddies",texture);
        }
        Transform Volume(string name,out Material mat)
        {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name=name;
            var collider=box.GetComponent<Collider>();
            collider.enabled=false;
            Object.Destroy(collider);
            var renderer=box.GetComponent<Renderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial=mat=new Material(Resources.Load<Shader>("FireCircle"));
            box.SetActive(false);
            return box.transform;
        }
        circle=Volume("Conjuration fire",out flames);
        disc=Volume("Cinder Halo",out plasma);
        plasma.EnableKeyword("DISC");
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
    Vector3 Hold(Ray ray)
    {
        var pivot=ray.origin;
        origin=pivot-Vector3.up*1.6f;
        var focus=Physics.Raycast(ray,out var hit,150,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            ?hit.distance:150;
        // Pull the held disc back in proportion to the range. Even a narrow
        // target on the reticle can be closer than the usual casting position.
        float reach=Mathf.Clamp01(.72f*focus/Projection);
        float shoulder=Mathf.Clamp01(Vector3.Dot(eye.position-pivot,eye.right));
        var offset=(eye.forward*Projection-eye.up*.515f+eye.right*(shoulder*.57f))*reach;
        // Never form the projectile on the far side of nearby cover.
        if(Physics.SphereCast(pivot,.19f,offset.normalized,out var cover,offset.magnitude,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            offset=offset.normalized*Mathf.Max(0,cover.distance-.025f);
        projectionScale=Mathf.Clamp(offset.magnitude/Projection,.12f,1);
        position=pivot+offset;
        heldTilt=eye.rotation*Bank(47,32);
        return ray.GetPoint(focus);
    }
    public void Release(Ray? aim=null)
    {
        if(!Charging) return;
        bool full=Charge>=1;
        Charging=false;
        kindle.Stop();
        if(!full)
        {
            circle.gameObject.SetActive(false);
            disc.gameObject.SetActive(false);
            RingLight=Glow=Vector4.zero;
            sparks.Clear();
            return;
        }
        var ray=aim??new Ray(eye.position,eye.forward);
        var target=Hold(ray);
        launchPoint=position;
        // Commit a single straight segment from the visible disc to the aim
        // point. The centre stays fixed as the ring collapses into the rim.
        var delta=target-launchPoint;
        direction=Vector3.Dot(delta,ray.direction)>.001f?delta.normalized:ray.direction;
        right=Vector3.ProjectOnPlane(eye.right,direction).normalized;
        if(right.sqrMagnitude<.01f)right=Vector3.Cross(eye.up,direction).normalized;
        launchTime=Time.unscaledTime;
        last=launchTime+MergeTime;
        travel=0;
        flying=true;
        burst.volume*=.28f;
        launch.PlayDelayed(MergeTime*.74f);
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
        if(circle)circle.gameObject.SetActive(false);
        if(disc)disc.gameObject.SetActive(false);
        RingLight=Glow=Vector4.zero;
        ash=carry=0;
    }
    void Emit(Vector3 p,Vector3 v,float lifetime,float scale)
    {
        var particle=new ParticleSystem.EmitParams{
            position=p,velocity=v,startLifetime=lifetime,startSize=scale,
            startColor=new Color(1,Mathf.Lerp(.035f,.68f,Random.value*Random.value),.012f)};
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
    void GatherFire(float t,float strength,float merge,Vector3 at,Quaternion tilt,float radius)
    {
        float pull=Mathf.SmoothStep(0,1,merge);
        float rise=Mathf.SmoothStep(0,1,strength*1.62f);
        float height=Mathf.Lerp(.15f+1.48f*rise,.32f,pull);
        float orbit=Mathf.Lerp(RingRadius,radius*.83f,pull);
        var root=origin+Vector3.up*(height*.5f-.12f);
        var lift=4*pull*(1-pull);
        var face=Quaternion.FromToRotation(Vector3.up,tilt*Vector3.up);
        circle.rotation=Quaternion.Slerp(Quaternion.identity,face,pull);
        var lean=circle.InverseTransformDirection(at-root)*(.66f*lift);
        circle.position=Vector3.Lerp(root,at,pull)+Vector3.up*(.26f*lift);
        circle.localScale=new Vector3(2*orbit+1.3f+Mathf.Abs(lean.x),height,2*orbit+1.3f+Mathf.Abs(lean.z));
        flames.SetVector("_Span",circle.localScale);
        flames.SetVector("_Lean",new Vector4(lean.x,0,lean.z,height));
        flames.SetVector("_Field",new Vector4(t,strength,merge,orbit));
        var east=tilt*Vector3.right*(radius*.83f);
        var north=tilt*Vector3.forward*(radius*.83f);
        RingLight=new Vector4(origin.x,origin.y,origin.z,strength*(1-merge));
        ash+=Mathf.Min(.05f,Time.unscaledDeltaTime)*205*strength;
        for(;ash>=1;ash--)
        {
            float a=Random.value*6.283185f;
            var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var start=origin+radial*Random.Range(.83f,1.3f)+Vector3.up*(Random.value*strength*1.34f);
            var end=at+east*radial.x+north*radial.z;
            var velocity=Vector3.up*Random.Range(1.2f,3.4f)+Vector3.Cross(radial,Vector3.up)*1.53f;
            Emit(Vector3.Lerp(start,end,merge),Vector3.Lerp(velocity,(end-start)*6,merge),
                Random.Range(.17f,.47f),Random.Range(.024f,.079f));
        }
    }
    public void Tick(Ray? aim=null)
    {
        float now=Time.unscaledTime;
        if(!Charging && !flying && SinceImpact>2 && !disc.gameObject.activeSelf && !sheets[0].gameObject.activeSelf) {Glow=Vector4.zero;return;}
        if(flying && now>last)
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
                travel+=step;
                position=launchPoint+direction*travel;
                if(travel>=94.99f) Explode(false);
            }
        }
        float age=now-impact;
        bool active=Charging||flying;
        float strength=Charging?Charge:1;
        if(Charging)
        {
            Hold(aim??new Ray(eye.position,eye.forward));
            kindle.volume=.61f*strength;
            launch.volume=.89f;
        }
        float flight=now-launchTime;
        float merge=Charging?0:Mathf.Clamp01(flight/MergeTime);
        bool gathering=active && merge<1;
        if(gathering!=RingVisible)circle.gameObject.SetActive(gathering);
        if(!gathering)RingLight=Vector4.zero;
        if(disc.gameObject.activeSelf!=active)disc.gameObject.SetActive(active);
        if(active)
        {
            float t=now-began;
            float form=Mathf.SmoothStep(0,1,strength);
            float radius=.072f+.49f*form+.12f*merge+.32f*Mathf.Clamp01(travel/6);
            radius*=Mathf.Lerp(projectionScale,1,Mathf.Clamp01(travel*1.6f));
            var tilt=heldTilt;
            if(flying)
            {
                var plane=Quaternion.LookRotation(direction,Vector3.Cross(direction,right));
                // Bank the rim about the flight axis without steering the centre.
                plane*=Bank(55,38+5*Mathf.Sin(travel*.27f));
                tilt=Quaternion.Slerp(heldTilt,plane,Mathf.SmoothStep(0,1,merge));
            }
            if(gathering)GatherFire(t,strength,merge,position,tilt,radius);
            disc.SetPositionAndRotation(position,tilt);
            disc.localScale=new Vector3(2.9f,.55f,2.9f)*radius;
            plasma.SetVector("_Span",disc.localScale);
            plasma.SetVector("_Field",new Vector4(t,strength,merge,radius));
            carry+=Mathf.Min(.05f,Time.unscaledDeltaTime)*(Charging?126:347)*strength;
            for(;carry>=1;carry--)
            {
                var v=Random.insideUnitCircle.normalized;
                var rim=tilt*new Vector3(v.x,Random.Range(-.09f,.09f),v.y)*radius*.87f;
                var spin=Vector3.Cross(disc.up,rim)*3.6f;
                var drift=Vector3.up*1.3f+direction*(flying?Random.Range(3f,11f)*merge:0);
                Emit(position+rim,spin+drift,Random.Range(.1f,.31f),.037f*strength);
            }
        }
        for(int i=0;i<sheets.Length;i++)
        {
            var sheet=sheets[i];
            bool visible=!active && age<1.72f;
            if(sheet.gameObject.activeSelf!=visible) sheet.gameObject.SetActive(visible);
            if(visible)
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

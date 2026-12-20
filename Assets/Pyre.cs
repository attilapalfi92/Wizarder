using UnityEngine;
using System.Collections.Generic;

// Cinder Halo travels along the committed aim, independent of subsequent camera motion.
internal sealed class Pyre
{
    readonly Transform eye;
    readonly Breakables props;
    readonly List<Stone> pieces;
    readonly Debris.Shock shock=new();
    readonly AudioSource kindle,launch,burst;
    readonly Transform plume;
    readonly Material fire;
    readonly ParticleSystem sparks;
    Vector3 contact,surface,drift;
    float seed,incidence;
    internal Vector3 PlumeCenter=>plume.position;
    internal bool Burning=>plume.gameObject.activeSelf;
    Vector3 position,direction,right;
    float rate,power,carry,began,launchTime=-10,impact=-10,travel,last;
    bool flying;
    public bool Charging {get;private set;}
    public float Charge=>Charging?Mathf.Clamp01((SpellClock.Now-began)*rate/.65f):0;
    public bool Flying=>flying;
    public Vector3 Position=>position;
    public Vector3 Direction=>direction;
    public Vector4 Glow {get;private set;}
    float projectionScale;
    readonly Transform circle,disc;
    readonly Material flames,plasma;
    internal const float MergeTime=.25f;
    // The caster sees the face only while gathering. Local +Z lies in
    // the disc plane, so a roll about +Z always keeps the rim leading.
    static readonly Quaternion ChargeTilt=Quaternion.AngleAxis(32,Vector3.forward)*Quaternion.Euler(-47,0,0);
    const float RingRadius=1.06f,Projection=1.98f;
    Vector3 origin,launchPoint;
    Quaternion heldTilt;
    float ash;
    public bool RingVisible=>circle.gameObject.activeSelf;
    internal Vector3 DiscNormal=>disc.up;
    internal Vector3 LeadingEdge=>disc.forward;
    internal Vector3 DiscCenter=>disc.position;
    internal Vector3 LaunchPoint=>launchPoint;
    public Vector4 RingLight{get;private set;}
    public float SinceImpact=>SpellClock.Now-impact;
    public bool Ready=>!Charging && !flying && SpellClock.Now-impact>1.12f;
    float FlightAge=>Mathf.Max(0,SpellClock.Now-launchTime-MergeTime);
    public float Kick=>.72f*Mathf.Exp(-7*FlightAge)*Mathf.Sin(17*FlightAge)
        +Mathf.Exp(-6*(SpellClock.Now-impact))*Mathf.Sin(50*(SpellClock.Now-impact))*2.1f;

    internal Pyre(Transform eye,Breakables props,Paving paving,List<Stone> pieces)
    {
        this.eye=eye; this.props=props; props.paving??=paving; this.pieces=pieces;
        AudioSource Voice(string id,bool loop=false)
        {
            var host=id=="Burst"?new GameObject("Cinder impact"):eye.gameObject;
            var voice=host.AddComponent<AudioSource>();
            if(id=="Burst")
            {
                voice.spatialBlend=.82f;voice.minDistance=10;voice.maxDistance=105;
                voice.rolloffMode=AudioRolloffMode.Linear;voice.dopplerLevel=0;
            }
            voice.playOnAwake=false;
            voice.clip=Resources.Load<AudioClip>("Audio/Pyre"+id);
            if(!voice.clip) throw new System.InvalidOperationException("Missing Pyre"+id);
            voice.loop=loop;
            return voice;
        }
        kindle=Voice("Kindle",true);launch=Voice("Launch");burst=Voice("Burst");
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
        Transform Volume(string name,out Material mat,string shader="FireCircle")
        {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name=name;
            var collider=box.GetComponent<Collider>();
            collider.enabled=false;
            Object.Destroy(collider);
            var renderer=box.GetComponent<Renderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial=mat=new Material(Resources.Load<Shader>(shader));
            box.SetActive(false);
            return box.transform;
        }
        plume=Volume("Impact plume",out fire,"Pyre");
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
        rendererFX.sharedMaterial.SetFloat("_Cinder",1);
        rendererFX.renderMode=ParticleSystemRenderMode.Stretch;
        rendererFX.velocityScale=.031f;
        rendererFX.lengthScale=1;
        sparks.Play();
    }

    public void Begin(float strength=1,float speed=1)
    {
        if(!Ready) return;
        power=strength; rate=speed;
        Charging=true;
        began=SpellClock.Now;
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
        // At arm's length the shoulder ray and the caster ray diverge sharply.
        // Form inside the line of sight so the rim exits straight into the contact.
        offset=Vector3.Lerp(ray.direction*(.58f*focus),offset,Mathf.SmoothStep(0,1,(focus-1.65f)/2.3f));
        // Never form the projectile on the far side of nearby cover.
        if(Physics.SphereCast(pivot,.19f,offset.normalized,out var cover,offset.magnitude,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            offset=offset.normalized*Mathf.Max(0,cover.distance-.025f);
        projectionScale=Mathf.Clamp(offset.magnitude/Projection,.12f,1);
        position=pivot+offset;
        heldTilt=eye.rotation*ChargeTilt;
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
        launchTime=SpellClock.Now;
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
        if(plume)plume.gameObject.SetActive(false);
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
    // Resolve incoming motion into impact pressure and the part that can
    // continue sliding over the surface. A sky expiry has no contact plane.
    void Explode(Vector3 normal)
    {
        bool solid=normal.sqrMagnitude>.1f;
        impact=SpellClock.Now;
        flying=false;
        launch.volume=.13f;
        burst.volume=solid?.87f:.51f;
        burst.transform.position=position;
        burst.Play();
        surface=normal;
        contact=solid?position-normal*.24f:position;
        incidence=Mathf.Clamp01(-Vector3.Dot(direction,normal));
        var tangent=direction+normal*incidence;
        drift=solid?tangent*2.55f+direction*.52f:direction*3.2f;
        seed=Random.value*44;
        var axis=(direction+tangent*3).normalized;
        plume.rotation=Quaternion.LookRotation(axis,Mathf.Abs(axis.y)<.95f?Vector3.up:Vector3.forward);
        // A short forward spray followed by grazing embers and a little
        // backscatter. The existing particle simulation supplies gravity.
        for(int i=0;i<216;i++)
        {
            float speed=Random.Range(3f,13f);
            var scatter=Random.onUnitSphere;
            var velocity=(direction*.94f+scatter*.54f)*speed;
            if(solid && i>=76)
            {
                var fan=Vector3.ProjectOnPlane(scatter,normal);
                velocity=(fan*.89f+tangent*.82f+normal*Random.Range(.04f,.43f))*speed;
            }
            Emit(position,velocity+Vector3.up*1.46f,Random.Range(.21f,1.09f),Random.Range(.023f,.086f));
        }
        // Hot fragments shed slower sparks along common paths. At shallow
        // incidence the streaks follow the surface rather than spraying upward.
        for(int j=0;j<19;j++)
        {
            var radial=Random.onUnitSphere;
            var jet=solid?Vector3.ProjectOnPlane(radial,normal)+tangent*.88f+
                normal*Random.Range(.06f,.38f):radial+direction;
            var speed=Random.Range(10f,21f);
            var velocity=jet.normalized*speed;
            for(int k=0;k<5;k++)
            {
                float scale=1-k*.083f;
                Emit(position,velocity*scale+Random.insideUnitSphere*.68f,
                    Random.Range(.21f,.54f),Random.Range(.032f,.071f)*scale);
            }
        }
        if(!solid)return;
        const float radius=4.5f;
        shock.Gather(position,radius);
        props.hunt.Blast(position,direction,power);
        props.reactions.Touch(Grimoire.Halo,position,power,area:3.75f);
        props.Burst(position,direction,3.75f,new SpellLoad(Grimoire.Halo,SpellDamage.Halo,power),splitStones:false);
        for(int i=pieces.Count-1;i>=0;i--)
        {
            var s=pieces[i];
            var center=s.body.worldCenterOfMass;
            if(Vector3.Distance(center,position)>3.65f)continue;
            var split=(Vector3.up+.45f*right).normalized;
            if(s.Shatter(split,direction*6.8f+Vector3.up*.68f,pieces,contact))pieces.RemoveAt(i);
        }
        shock.Apply(position,direction,radius);
    }
    void Burn(float age)
    {
        // Short compression, a fast downrange surge arrested by drag, then
        // buoyant rolling smoke. The volume stays in the impact frame.
        float advance=1-Mathf.Exp(-age*7.6f);
        float radius=.29f+2.08f*(1-Mathf.Exp(-age*10.4f))+.54f*age;
        float lift=age*(.64f+.96f*age);
        var center=contact+drift*advance+surface*(.045f+.26f*advance)+Vector3.up*lift;
        plume.position=center;
        plume.localScale=Vector3.one*(radius*3.52f);
        var normal=plume.InverseTransformDirection(surface);
        fire.SetVector("_Surface",new Vector4(normal.x,normal.y,normal.z,Vector3.Dot(surface,center-contact)));
        fire.SetVector("_Span",plume.localScale);
        fire.SetVector("_Burn",new Vector4(age,seed,incidence,radius));
        fire.SetVector("_Up",plume.InverseTransformDirection(Vector3.up));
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
        var toward=circle.InverseTransformDirection(eye.position-origin);
        flames.SetVector("_NearArc",new Vector4(toward.x,0,toward.z,0).normalized);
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
                Random.Range(.17f,.47f),Random.Range(.014f,.043f));
        }
    }
    public void Tick(Ray? aim=null)
    {
        float now=SpellClock.Now;
        if(!Charging && !flying && SinceImpact>2 && !disc.gameObject.activeSelf && !Burning) {Glow=Vector4.zero;return;}
        if(flying && now>last)
        {
            float step=Mathf.Min(95-travel,(now-last)*23);
            last=now;
            RaycastHit hit=default;
            bool contact=step>0 && Physics.SphereCast(position,.17f,direction,out hit,step,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(step>0)props.CutGrowth(position,position+direction*(contact?hit.distance:step),.38f,
                new(Grimoire.Halo,SpellDamage.Halo,power));
            if(contact)
            {
                position=hit.point+hit.normal*.24f;
                Explode(hit.normal);
            }
            else
            {
                travel+=step;
                position=launchPoint+direction*travel;
                if(travel>=94.99f) Explode(Vector3.zero);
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
                var flightFrame=Quaternion.LookRotation(direction,Vector3.Cross(direction,right));
                // Positive local Z banks left as seen from the caster. Accumulate
                // by distance so a camera turn or frame hitch cannot reverse the roll.
                float roll=54+9*travel;
                var edgeFirst=flightFrame*Quaternion.AngleAxis(roll,Vector3.forward);
                tilt=gathering?Quaternion.Slerp(heldTilt,edgeFirst,Mathf.SmoothStep(0,1,merge)):edgeFirst;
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
        bool burning=!active && age<1.76f;
        if(burning!=Burning)plume.gameObject.SetActive(burning);
        if(burning)Burn(age);
        var source=burning?plume.position:position;
        float light=active?strength*(1.55f+.31f*Mathf.Sin(now*39)):
            13*Mathf.Exp(-age*14)+6.4f*Mathf.Exp(-age*4.8f);
        Glow=new Vector4(source.x,source.y,source.z,light);
    }
}

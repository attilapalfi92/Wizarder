using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Part=Structures.Section;

// The rim and its spell collider are the same rotating object. Only the
// outlet tray and its water stay fixed to the frame of the windcatcher.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
internal sealed partial class NoriaDrive : MonoBehaviour
{
    internal const float Radius=7.72f,Lip=.094f,Degrees=8.5f;
    internal const float Head=6.659f,Pitch=.021f,Inlet=1.18f,Axle=24.8f,TrayDepth=Head-6.472f;
    internal const string Wheel="Tide wheel",Bearing="Noria bearing",Flume="Lift channel",Pier="Lift pier";
    internal Part rotor,channel;
    static NoriaDrive pump,model;
    internal Rigidbody axle;
    internal Vector3 Face=>frame*Vector3.forward;
    internal Vector3 Right=>frame*Vector3.right;
    internal bool Turning=>isActiveAndEnabled && hunt.Reviewing==study && rotor.damage==0;
    internal bool Drawing=>Turning && water && water.enabled;
    internal bool Delivering=>Drawing && channel.damage==0;
    internal float Travelled=>phase;
    internal Vector4 RotorData=>flow.GetVector(Gear);
    internal Vector4 WellData=>flow.GetVector("_Well");
    internal AudioSource bearing,cup;
    internal int Knocks { get;private set; }
    internal int Dips { get;private set; }
    bool study,sounded;
    Hunt hunt;
    Transform listener;
    float entry;
    Renderer wheel,water;
    Material flow;
    Quaternion frame;
    float phase;
    static readonly int Gear=Shader.PropertyToID("_Gear");
    internal static void Fit(Part disk,Part tray,Part foot,Breakables props)
        =>Mount(disk,tray,foot,props.hunt,null);
    static void Mount(Part disk,Part tray,Part foot,Hunt hunt,NoriaDrive source)
    {
        // Keep the non-convex mesh out of the scene while attaching the
        // body, until it is configured for kinematic motion.
        disk.obj.SetActive(false);
        var body=disk.obj.AddComponent<Rigidbody>();
        body.isKinematic=true;
        body.useGravity=false;
        var drive=disk.obj.AddComponent<NoriaDrive>();
        drive.axle=body;
        drive.rotor=disk;
        drive.channel=tray;
        drive.frame=foot.obj.transform.rotation;
        drive.wheel=disk.obj.GetComponent<MeshRenderer>();
        drive.hunt=hunt;
        drive.study=source!=null;
        drive.listener=source?source.listener:FindAnyObjectByType<AudioListener>()?.transform;
        drive.bearing=Voice(disk.obj,source?source.bearing.clip:Resources.Load<AudioClip>("Audio/NoriaBearing"),
            source ? .095f : .19f,source?13:43);
        disk.obj.transform.rotation=drive.frame;
        disk.obj.SetActive(true);
        if(source){model=drive;return;} // The yard cutaway has no lake under the wheel.

        var light=new GameObject("Water on the scoops"){layer=14};
        var hub=disk.obj.transform.position;
        light.transform.SetParent(foot.obj.transform,false);
        light.transform.SetPositionAndRotation(hub,drive.frame);
        light.AddComponent<MeshFilter>().sharedMesh=FlowMesh();
        var renderer=light.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.sharedMaterial=drive.flow=new Material(Resources.Load<Shader>("NoriaFlow"));
        float level=Marches.Height(hub.x,hub.z)+Eastreach.WaterDepth(hub.x,hub.z);
        float crossing=-PI-Asin(Clamp((level-hub.y)/(Radius+.13f),-1,1));
        drive.entry=(crossing-Lip)*Rad2Deg;
        var dip=new GameObject("Noria splash");
        dip.transform.SetParent(foot.obj.transform,false);
        dip.transform.position=hub+drive.Right*((Radius+.13f)*Cos(crossing))+Vector3.up*(level-hub.y);
        drive.cup=Voice(dip,Resources.Load<AudioClip>("Audio/NoriaCup"),.22f,36);
        drive.water=renderer;
        pump=drive;
        drive.flow.SetVector("_Well",new(level-hub.y,Radius,Lip,Degrees*Deg2Rad));
        drive.flow.SetVector("_Tray",new(Head,Pitch,Inlet,Axle));
        drive.ShowFlow();
    }

    internal static void FitStudy(Dictionary<Part,Part> copy)
    {
        if(copy==null)return;
        Part disk=null,foot=null,tray=null;
        NoriaDrive source=null;
        foreach(var pair in copy)switch(pair.Value.obj.name)
        {
            case Wheel:disk=pair.Value;source=pair.Key.obj.GetComponent<NoriaDrive>();break;
            case Flume:tray=pair.Value;break;
            case Bearing:foot=pair.Value;break;
        }
        if(disk!=null && foot!=null && tray!=null && source)Mount(disk,tray,foot,source.hunt,source);
    }

    static AudioSource Voice(GameObject body,AudioClip clip,float gain,float range)
    {
        var voice=body.AddComponent<AudioSource>();
        voice.playOnAwake=false;
        voice.loop=false;
        voice.spatialBlend=1;
        voice.dopplerLevel=0;
        voice.priority=191;
        voice.rolloffMode=AudioRolloffMode.Linear;
        voice.minDistance=range*.16f;
        voice.maxDistance=range;
        voice.volume=gain;
        voice.clip=clip;
        return voice;
    }
    // Both voices follow the rotor instead of free-running timers. The
    // bronze knock in the bearing sound is 234 ms after the initial creak.
    bool Strike(AudioSource voice,float target,float next)
    {
        int tooth=FloorToInt((next-target)*.1f);
        if(tooth==FloorToInt((phase-target)*.1f) || !listener || !voice.clip ||
            (listener.position-voice.transform.position).sqrMagnitude>voice.maxDistance*voice.maxDistance)return false;
        voice.pitch=1+.027f*Sin(tooth*2.617994f);
        voice.Play();
        sounded=true;
        return true;
    }
    void FixedUpdate()
    {
        if(wheel.forceRenderingOff || !Turning || AudioListener.pause)return;
        float next=phase+Degrees*Time.fixedDeltaTime;
        if(Strike(bearing,90-Lip*Rad2Deg-.234f*Degrees,next))Knocks++;
        if(cup && Strike(cup,entry,next))Dips++;
        phase=Repeat(next,360);
        axle.MoveRotation(frame*Quaternion.AngleAxis(phase,Vector3.forward));
    }
    void LateUpdate()=>ShowFlow();
    void Hush()
    {
        if(!sounded && (!bearing || !bearing.isPlaying) && (!cup || !cup.isPlaying))return;
        sounded=false;
        if(bearing)bearing.Stop();
        if(cup)cup.Stop();
    }
    void OnDisable(){Hush();if(water)water.enabled=false;}
    void OnDestroy(){if(pump==this)pump=null;if(model==this)model=null;}
    // The descending lips can close on a head between two physics steps.
    // Limit only inward travel under that arc. The moving mesh still pushes
    // along the returning side and both faces remain free to slide along.
    internal static Vector3 SafeStroke(Vector3 foot,CharacterController walker,Vector3 velocity)
    {
        var drive=Hunt.InYard(foot)?model:pump;
        if(!drive)return velocity;
        var d=foot-drive.transform.position;
        if(d.sqrMagnitude>156 || !drive.Turning || drive.wheel.forceRenderingOff)return velocity;
        var outward=-drive.Right;
        float side=Vector3.Dot(d,outward);
        if(side<=0 || d.y>=0)return velocity;
        float inward=-Vector3.Dot(velocity,outward);
        float dt=Time.deltaTime;
        if(inward<=0 || dt<=0)return velocity;
        float scale=drive.transform.lossyScale.x;
        float clearance=walker.radius;
        float overhang=Max(0,Abs(Vector3.Dot(d+velocity*dt,drive.Face))-.981f*scale);
        if(overhang>=clearance)return velocity;
        float below=Max(0,-d.y-walker.center.y-walker.height*.5f+clearance);
        float radial=(Radius+.13f)*scale+Sqrt(clearance*clearance-overhang*overhang);
        if(below>=radial)return velocity;
        float limit=Sqrt(radial*radial-below*below);
        float allowed=Max(0,side-limit)/dt;
        return velocity+outward*Max(0,inward-allowed);
    }
    // The high, narrow sheet runs in the local frame of the windcatcher.
    // The spring and dry banks directly underneath retain their own bed.
    internal static bool Channel(float x,float z,out float level)
    {
        level=0;
        if(x<857 || x>884 || z< -322 || z> -300 || !pump || !pump.Delivering)return false;
        var hub=pump.transform.position;
        var offset=new Vector3(x-hub.x,0,z-hub.z);
        float along=-Vector3.Dot(pump.Face,offset)-Inlet-.109f;
        if(along<0 || along>20 || Abs(Vector3.Dot(pump.Right,offset))>Lerp(2.612f,.925f,along/2.5f))return false;
        level=hub.y+Head-Pitch*(along+.109f);
        return true;
    }
    internal void ShowFlow()
    {
        bool moving=Turning && !wheel.forceRenderingOff;
        if(!moving || (Time.timeScale<=0 && !AudioListener.pause))Hush();
        if(water)water.enabled=moving;
        if(!water || !moving)return;
        // Read back the rendered angle. A frame with no simulation step
        // must not emit a second scoop or move a stream off its lip.
        var radial=transform.right;
        float angle=Atan2(radial.y,Vector3.Dot(radial,Right));
        flow.SetVector(Gear,new(angle,Time.time,channel.Broken?0:1,channel.damage==0?1:0));
    }
    // A single translucent draw. The shader advances the scoops, ballistic
    // drips, concentric ripples and open channel from the same angular phase.
    static Mesh FlowMesh()
    {
        var points=new List<Vector3>();
        var codes=new List<Vector4>();
        var faces=new List<int>();
        float Noise(int seed)=>Repeat(23.47f*Sin(41.245f*seed+.33f),1);
        void Strip(int role,int count,float key)
        {
            int seed=points.Count+117;
            var code=new Vector4(key,Noise(seed),Noise(seed+1),Noise(seed+2));
            for(int i=0;i<=count;i++)
            {
                int n=points.Count;
                float t=i/(float)count;
                points.Add(new(role,-1,t));points.Add(new(role,1,t));
                codes.Add(code);codes.Add(code);
                if(i>0)faces.AddRange(new[]{n-2,n,n-1,n-1,n,n+1});
            }
        }
        for(int i=0;i<36;i++)
        {
            float theta=i*PI/18;
            Strip(0,14,theta);
            for(int j=0;j<7;j++)Strip(1,1,theta);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            for(int i=1;i<=2;i++)Strip(2,42,sign*i);
            for(int i=0;i<25;i++)Strip(1,1,8*sign);
        }
        Strip(3,32,0);
        var mesh=new Mesh{name="Noria water"};
        mesh.SetVertices(points);mesh.SetUVs(0,codes);mesh.SetTriangles(faces,0);
        mesh.bounds=new Bounds(new(0,0,-6.4f),new(21,18,32));
        return mesh;
    }
}

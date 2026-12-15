using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// One click, one committed motion. Buffered clicks continue only when the
// current edge has passed the target. A hold never fabricates another click.
internal sealed class Vesper
{
    readonly Breakables world;
    readonly List<Stone> pieces;
    readonly SpellMesh sparks,silk;
    readonly SpellVoices voice;
    readonly WorldAudio audio;
    readonly HashSet<Collider> touched=new();
    readonly RaycastHit[] hits=new RaycastHit[48];
    readonly List<Breakables.Part> parts=new();
    readonly List<Breakables.Part> one=new(1);
    readonly Vector3[] ends=new Vector3[36],bases=new Vector3[36];
    readonly float[] times=new float[36];
    int count,buffer;
    float started=-30,period=.31f,power,oldU,breakAt=-20;
    Vector3 lastDir,lastGrip,point,spray;
    bool blood;
    internal int Step {get;private set;}
    internal int Swings {get;private set;}
    internal float Progress=>Clamp01((Time.unscaledTime-started)/period);
    internal bool Busy {get;private set;}
    internal float Kick {get;private set;}
    internal static float Bank(int step)=>step switch {0=>18,1=>-27,2=>-8,_=>65};
    internal static float Sweep(float u)=>SmoothStep(0,1,(u-.19f)/.49f);
    internal Vesper(Transform eye,Breakables props,List<Stone> stones,WorldAudio audio,SpellVoices voice)
    {
        world=props;pieces=stones;this.voice=voice;this.audio=audio;
        sparks=new SpellMesh("Arc",eye);silk=new SpellMesh("Vesper",eye);
    }
    internal void Press(Spellcraft stats)
    {
        if(Busy){buffer=Min(3,buffer+1);return;}
        Step=Time.unscaledTime-started<period*2.34f?(Step+1)%4:0;
        Busy=true;Swings++;
        power=stats.Strength;
        started=Time.unscaledTime;
        period=(Step switch {0=>.34f,1=>.31f,2=>.32f,_=>.44f})/stats.Rate;
        touched.Clear();parts.Clear();parts.AddRange(world.Targets());
        oldU=-1;count=0;
        voice.Strike(Grimoire.Blade,(Step==3?.69f:1+Step*.087f)*Sqrt(stats.Rate));
    }
    internal void Clear()
    {
        buffer=count=Swings=0;Busy=false;started=breakAt=-30;Kick=0;
        parts.Clear();one.Clear();touched.Clear();sparks.Flush();silk.Flush();
    }

    void Cross(Vector3 grip,Vector3 dir,Vector3 edge,Vector3 normal,float reach)
    {
        int n=Physics.SphereCastNonAlloc(grip,.105f,dir,hits,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float wall=reach;
        for(int k=0;k<n;k++)if(hits[k].collider.gameObject.layer==11)wall=Min(wall,hits[k].distance);
        for(int k=0;k<n;k++)
        {
            var hit=hits[k];var target=hit.collider;
            if(hit.distance>wall+.025f || !target || !target.gameObject.activeSelf)continue;
            var mob=world.hunt.Owner(target);
            if(!touched.Add(mob?.hitbox??target))continue;
            var at=hit.distance<.001f?grip:hit.point;
            var plane=new Plane(normal,at);
            Vector3 push=(dir*.64f+edge*(Step==1 || Step==3?1:-1)).normalized;
            if(mob!=null)
            {
                if(!world.hunt.Hit(target,RoundToInt(power*(Step switch {0=>54,1=>56,2=>69,_=>116})),push))continue;
                if(!mob.Alive)world.hunt.Sever(mob,plane,push);
            }
            else if(!world.buildings.Score(hit,dir,edge))
            {
                bool cut=false;
                for(int j=pieces.Count-1;j>=0 && pieces.Count<32;j--)
                {
                    var stone=pieces[j];
                    if(!stone.body || stone.body!=hit.rigidbody)continue;
                    if(stone.Split(plane,push*4,pieces,at))
                    {
                        pieces.RemoveAt(j);
                        for(int m=1;m<=2;m++)touched.Add(pieces[^m].obj.GetComponent<Collider>());
                        cut=true;
                    }
                    break;
                }
                if(!cut)
                {
                    foreach(var part in parts)
                    {
                        if(part.shape!=target && part.crown!=target)continue;
                        one.Clear();one.Add(part);
                        cut=world.Strike(at-dir*.11f,dir,edge,at.y,push*4.5f,one,.45f,sliceNormal:normal)>0;
                        break;
                    }
                }
                if(!cut)continue;
            }
            point=at;spray=push;blood=mob!=null;
            if(Time.unscaledTime-breakAt>.07f)
                audio.Play(blood?WorldAudio.Cue.Chitin:WorldAudio.Cue.StoneBlow,at,.78f,Step==3?.69f:1.28f);
            breakAt=Time.unscaledTime;
        }
    }
    // Subdivide the rotation, including frames straddling the hit interval.
    // This is a short sphere sweep over the hand's arc, never a ranged wave.
    void Trace(Vector3 grip,Vector3 dir,float u,float reach)
    {
        float from=Max(.18f,oldU),to=Min(u,.69f);
        if(to>from)
        {
            float a=oldU<0?from:oldU;
            int n=Clamp(CeilToInt(Vector3.Angle(lastDir,dir)/5),1,35);
            for(int i=0;i<=n;i++)
            {
                float t=Lerp(from,to,i/(float)n);
                float w=InverseLerp(a,u,t);
                var axis=Vector3.Slerp(lastDir,dir,w).normalized;
                var edge=Vector3.ProjectOnPlane(dir-lastDir,axis).normalized;
                if(edge.sqrMagnitude<.5f)continue;
                if(Step==0 || Step==2)edge=-edge;
                var normal=Vector3.Cross(axis,edge).normalized;
                Cross(Vector3.Lerp(lastGrip,grip,w),axis,edge,normal,reach);
            }
        }
        oldU=u;lastGrip=grip;lastDir=dir;
    }
    void Edge(Vector3 a,Vector3 b,Vector3 dir,float charge)
    {
        var spine=(b-a);
        var wide=Vector3.Cross(dir,Vector3.up);
        if(wide.sqrMagnitude<.001f)wide=Vector3.right;
        wide=Quaternion.AngleAxis(Bank(Step)+22,dir)*wide.normalized;
        var ridge=Vector3.Cross(dir,wide);
        Color metal=Step==3?new(1.2f,.6f,.16f):new(.56f,.68f,1);
        Vector3 Section(float t,int j)
        {
            float width=charge*(.094f+.055f*Exp(-Pow((t-.1f)*24,2)))*Pow(1-t,.42f);
            return a+spine*t+width*(wide*Cos(j*PI*.5f)+ridge*(.34f*Sin(j*PI*.5f)));
        }
        for(int i=0;i<16;i++)
        {
            float t=i/16f,u=(i+1)/16f;
            for(int j=0;j<4;j++)
                silk.Patch(Section(t,j),Section(t,j+1),Section(u,j),Section(u,j+1),metal,j,j+1,t,u,0);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            var fork=a+wide*sign*.24f+spine*.047f;
            sparks.Line(a,fork,.051f*charge,metal*2,.64f);
            sparks.Line(fork,fork+spine*.14f-wide*sign*.063f,.044f*charge,metal*2,0);
        }
        sparks.Line(a,b,.32f*charge,metal*.43f,.27f);
        sparks.Glow(a,.42f*charge,metal*1.7f);
        sparks.Glow(b,.13f*charge,metal*2,3);
    }
    void Fan(Vector3 tip,Vector3 end)
    {
        int k=count%ends.Length;
        ends[k]=end;bases[k]=tip;times[k]=Time.unscaledTime;
        count++;
        for(int i=1;i<Min(count,ends.Length);i++)
        {
            int prev=(k+ends.Length-1)%ends.Length;
            float age=(Time.unscaledTime-times[k])/(period*.46f);
            float next=(Time.unscaledTime-times[prev])/(period*.46f);
            if(age>=1)break;
            silk.Patch(bases[k],ends[k],bases[prev],ends[prev],Step==3?new(1,.44f,.08f):new(.24f,.47f,1),0,1,age,next,1);
            k=prev;
        }
    }
    internal void Tick(Vector3 feet,Vector3 tip,Vector3 dir,Spellcraft stats)
    {
        if(Busy)
        {
            float u=Progress;
            float amount=SmoothStep(0,1,u/.19f)*SmoothStep(0,1,(1-u)/.28f);
            float length=Step==3?2.93f:2.26f;
            var grip=tip-dir*WizardArt.Core;
            if(oldU<0){lastDir=dir;lastGrip=grip;}
            Trace(grip,dir,u,length+WizardArt.Core);
            if(amount>.005f)
            {
                var end=tip+dir*(length*amount);
                Edge(tip,end,dir,amount);
                Fan(tip,end);
            }
            if(u>=1)
            {
                Busy=false;
                if(buffer>0){buffer--;Press(stats);}
            }
        }
        float age=Time.unscaledTime-breakAt;
        Kick=.61f*Exp(-age*17);
        if(age<.5f)
        {
            Color c=blood?new(1,.052f,.011f):new(1.4f,.61f,.16f);
            sparks.Glow(point,1.3f,c*(Kick*5));
            for(int j=0;j<53;j++)
            {
                float a=j*2.4f;
                var v=new Vector3(Sin(a),.39f+Cos(a),Sin(j*7.1f))*3.4f+spray*(j%7);
                var p=point+v*age-Vector3.up*(age*age*5);
                sparks.Line(p,p-v*.026f,.034f,c*(Exp(-age*6)*2),0);
            }
        }
        silk.Flush();sparks.Flush();
    }
}

using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// One click, one committed motion. Buffered clicks continue only when the
// current edge has passed the target. A hold never fabricates another click.
internal sealed partial class Vesper
{
    readonly Breakables world;
    readonly Transform eye;
    readonly List<Stone> pieces;
    readonly SpellMesh sparks,silk;
    readonly SpellVoices voice;
    readonly WorldAudio audio;
    readonly HashSet<Collider> touched=new();
    readonly RaycastHit[] hits=new RaycastHit[48];
    readonly List<Breakables.Part> parts=new();
    readonly List<Collider> rubble=new();
    readonly Vector3[] ends=new Vector3[36],bases=new Vector3[36];
    readonly float[] times=new float[36];
    int count,buffer,stroke;
    float started=-30,period=.31f,power,oldU,breakAt=-20;
    Vector3 lastDir,lastGrip,point,spray,streak;
    bool blood,joined;
    // Keep the edge out between buffered attacks. The next wind-up picks
    // up the staff where the last cut ended, without a visit to idle.
    internal bool Linking=>buffer>0;
    internal bool Joined=>joined;
    internal float Weight=>(joined?1:SmoothStep(0,1,Progress/.19f))*
        (Linking?1:SmoothStep(0,1,(1-Progress)/.31f));
    internal int Step {get;private set;}
    internal int Swings {get;private set;}
    internal float Progress=>Clamp01((SpellClock.Now-started)/period);
    internal bool Busy {get;private set;}
    internal float Kick {get;private set;}
    internal static float Bank(int step)=>step switch {0=>18,1=>-27,2=>-8,_=>65};
    internal static float Sweep(float u)=>SmoothStep(0,1,(u-.19f)/.49f);
    internal Vesper(Transform eye,Breakables props,List<Stone> stones,WorldAudio audio,SpellVoices voice)
    {
        world=props;pieces=stones;this.voice=voice;this.audio=audio;this.eye=eye;
        sparks=new SpellMesh("Arc",eye);silk=new SpellMesh("Vesper",eye);
    }
    internal void Press(Spellcraft stats)
    {
        if(Busy){buffer=Min(3,buffer+1);return;}
        Step=SpellClock.Now-started<period*2.34f?(Step+1)%4:0;
        Busy=true;joined=false;Swings++;
        power=stats.Strength;
        stroke=world.reactions.Stroke();
        started=SpellClock.Now;
        period=(Step switch {0=>.34f,1=>.31f,2=>.32f,_=>.44f})/stats.Rate;
        touched.Clear();world.Gather(parts,eye.position,eye.position,8.3f,rubble);
        oldU=-1;count=0;
        voice.Strike(Grimoire.Blade,(Step==3?.69f:1+Step*.087f)*Sqrt(stats.Rate));
    }
    internal void Clear()
    {
        buffer=count=Swings=0;Busy=false;started=breakAt=-30;Kick=0;
        parts.Clear();rubble.Clear();touched.Clear();sparks.Flush();silk.Flush();
    }

    void Cross(Vector3 grip,Vector3 dir,Vector3 edge,Vector3 normal,float reach)
    {
        int n=Physics.SphereCastNonAlloc(grip,.105f,dir,hits,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float wall=reach;
        for(int k=0;k<n;k++)
        {
            var col=hits[k].collider;
            int layer=col.gameObject.layer;
            if(layer==11 || layer==0 && col.name is ("Downland" or "Mountain ways"))
                wall=Min(wall,hits[k].distance);
        }
        world.CutGrowth(grip,grip+dir*wall,.105f,new(Grimoire.Blade,SpellDamage.Blade(Step),power));
        for(int k=0;k<n;k++)
        {
            var hit=hits[k];var target=hit.collider;
            if(hit.distance>wall+.025f || !target || !target.gameObject.activeSelf)continue;
            var mob=world.hunt.Owner(target);
            if(!touched.Add(mob?.hitbox??target))continue;
            var at=hit.distance<.001f?grip:hit.point;
            var plane=new Plane(normal,at);
            Vector3 push=(dir*.64f+edge*(Step==1 || Step==3?1:-1)).normalized;
            world.reactions.Touch(Grimoire.Blade,at-dir*.045f,power,mob,cast:stroke);
            if(mob!=null)
            {
                if(!world.hunt.Hit(target,RoundToInt(power*SpellDamage.Blade(Step)),push))continue;
                if(!mob.Alive)world.hunt.Sever(mob,plane,push);
            }
            else if(!world.buildings.Score(hit,dir,edge,new SpellLoad(Grimoire.Blade,SpellDamage.Blade(Step),power)))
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
                        if(part.crown)
                        {
                            touched.Add(part.shape);
                            touched.Add(part.crown);
                        }
                        var load=new SpellLoad(Grimoire.Blade,SpellDamage.Blade(Step),power);
                        cut=world.SlicePart(target,at,dir,edge,normal,push*4.5f,load);
                        break;
                    }
                }
                if(!cut && (rubble.Contains(target) || target.name is "Paving" or "Downland" or "Mountain ways"))
                    cut=world.Focus(target,at,dir,new(Grimoire.Blade,SpellDamage.Blade(Step),power),edge);
                if(!cut)continue;
            }
            point=at;spray=push;streak=Step==1 || Step==3?edge:-edge;blood=mob!=null;
            if(SpellClock.Now-breakAt>.07f)
                audio.Play(blood?WorldAudio.Cue.Chitin:WorldAudio.Cue.StoneBlow,at,.78f,Step==3?.69f:1.28f);
            breakAt=SpellClock.Now;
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
            float width=charge*(.118f+.084f*Exp(-Pow((t-.1f)*24,2)))*Pow(1-t,.42f);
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
        // A double edge remains legible even when a bevel turns away from
        // the camera. The fuller stays dark between the white cutting edges.
        for(int j=0;j<14;j++)
        {
            float t=j/14f,u=(j+1)/14f;
            for(int side=0;side<=2;side+=2)
                sparks.Line(Section(t,side),Section(u,side),.035f*charge,metal*1.42f);
        }
        sparks.Line(a,b,.42f*charge,metal*.67f,.27f);
        sparks.Glow(a,.42f*charge,metal*1.7f);
        sparks.Glow(b,.13f*charge,metal*2,3);
    }
    void Fan(Vector3 tip,Vector3 end)
    {
        int k=count%ends.Length;
        ends[k]=end;bases[k]=tip;times[k]=SpellClock.Now;
        count++;
        for(int i=1;i<Min(count,ends.Length);i++)
        {
            int prev=(k+ends.Length-1)%ends.Length;
            float age=(SpellClock.Now-times[k])/(period*.58f);
            float next=(SpellClock.Now-times[prev])/(period*.58f);
            if(age>=1)break;
            // Interpolate rotations, never chord the two blade tips. This
            // matters when the fastest slash takes only three rendered frames.
            var d=ends[k]-bases[k];var e=ends[prev]-bases[prev];
            int n=Clamp(CeilToInt(Vector3.Angle(d,e)/4),1,36);
            var a=bases[k];var b=ends[k];
            var tint=Step==3?new Color(1,.41f,.073f):new Color(.24f,.47f,1);
            for(int j=1;j<=n;j++)
            {
                float t=j/(float)n;
                var c=Vector3.Lerp(bases[k],bases[prev],t);
                var f=c+Vector3.Slerp(d,e,t);
                float u=Lerp(age,next,t);
                silk.Patch(a,b,c,f,tint,0,1,Lerp(age,next,(j-1)/(float)n),u,1);
                sparks.Line(b,f,.056f,tint*(1-Clamp01(u))*.71f);
                a=c;b=f;
            }
            k=prev;
        }
    }
    internal void Tick(Vector3 tip,Vector3 dir,Spellcraft stats)
    {
        if(Busy)
        {
            float u=Progress;
            float amount=Weight;
            float length=Step==3?2.93f:2.26f;
            var grip=tip-dir*WizardArt.Core;
            if(oldU<0){lastDir=dir;lastGrip=grip;}
            Trace(grip,dir,u,length+WizardArt.Core);
            if(amount>.005f)
            {
                var end=tip+dir*(length*amount);
                Edge(tip,end,dir,amount);
                if(u>.15f && u<.83f)Fan(tip,end);
            }
            if(u>=1)
            {
                Busy=false;
                if(buffer>0){buffer--;Press(stats);joined=true;}
            }
        }
        float age=SpellClock.Now-breakAt;
        Kick=.61f*Exp(-age*17);
        if(age<.5f)
        {
            Color c=blood?new(1,.052f,.011f):new(1.4f,.61f,.16f);
            var center=point+spray*.08f;
            sparks.Glow(center,.45f,c*(Kick*3));
            var flare=new Color(2.7f,1.46f,.68f)*Exp(-age*21);
            sparks.Line(center-streak*.56f,center+streak*.88f,.091f,flare,.03f);
            sparks.Glow(center,.094f,flare*2.7f,5);
            for(int j=0;j<14;j++)
            {
                var spot=point+streak*(j/14f-.42f)*1.38f+new Vector3(Sin(j*31),Cos(j),Sin(j))*(age+.11f);
                sparks.Glow(spot,.21f+age*.51f,c*(Exp(-age*13)*.41f),1.7f,true);
            }
            for(int j=0;j<53;j++)
            {
                float a=j*2.4f;
                var v=new Vector3(Sin(a),.39f+Cos(a),Sin(j*7.1f))*2.8f+streak*(j%9)-spray*1.3f;
                var p=point+v*age+streak*(Sin(j)*.39f)-Vector3.up*(age*age*5);
                sparks.Line(p,p-v*.026f,.034f,c*(Exp(-age*6)*2),0);
            }
        }
        silk.Flush();sparks.Flush();
    }
}

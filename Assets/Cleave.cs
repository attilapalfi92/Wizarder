using System.Collections.Generic;
using UnityEngine;

// One unscaled clock drives the wave front, contact, and release of suspended pieces.
internal sealed class Cleave
{
    readonly Breakables props;
    readonly Paving paving;
    readonly List<Stone> stones;
    readonly List<Stone> pending=new();
    readonly List<Breakables.Part> targets=new();
    readonly List<Collider> rubble=new();
    readonly List<(Rigidbody body,Vector3 velocity,Vector3 spin,float until)> held=new();
    internal float Dilation {get;private set;}=1;
    readonly Veil veil;
    readonly Transform eye;
    float rate,power,began, fired=-10, impact=-10;
    bool active,ground;
    Vector3 origin,forward,right,point,impulse,normal;
    readonly HashSet<Collider> walls=new();
    float previous;
    int stroke;
    public Vector3 Direction=>forward;
    public bool Charging {get;private set;}
    const float Windup=.65f, Recovery=1.05f;
    public float Charge=>Charging?Mathf.Clamp01((SpellClock.Now-began)*rate/Windup):0;
    public float Age=>SpellClock.Now-fired;
    public bool Ready=>!Charging && Age>=Recovery;
    public float Kick=>(2.6f*Mathf.Exp(-7*Age)*Mathf.Sin(16*Age)
        +.64f*Mathf.Exp(-9*(SpellClock.Now-impact))*Mathf.Sin((SpellClock.Now-impact)*75));

    internal Cleave(Breakables props,Paving paving,List<Stone> stones,Veil veil,Transform eye)
    {
        this.props=props; this.paving=paving; this.stones=stones;
        this.veil=veil; this.eye=eye;
    }

    internal void Begin(float strength=1,float speed=1)
    {
        // A second hold can overlap the tail of this slot's previous wave.
        // Even the earliest valid release is past recovery and suspension.
        if(Charging || Age+Windup/speed<Recovery) return;
        power=strength;rate=speed;
        Charging=true;
        began=SpellClock.Now;
        veil.Prime();
    }

    internal void CancelHold()
    {
        Charging=false;
        veil.CancelCharge();
    }

    internal void Release(Ray? aim=null)
    {
        if(!Charging) return;
        if(Charge<1)
        {
            CancelHold();
            return;
        }
        Charging=false;
        fired=SpellClock.Now;
        impact=-10;
        var ray=aim??new Ray(eye.position,eye.forward);
        origin=ray.origin;
        forward=ray.direction;
        right=Vector3.ProjectOnPlane(eye.right,forward).normalized;
        normal=Vector3.Cross(forward,right).normalized;
        walls.Clear();
        previous=0;
        stroke=props.reactions.Stroke();
        ground=Physics.Raycast(ray,out var hit,Breakables.Reach) && forward.y<0 &&
            (hit.collider.name=="Paving" || Mathf.Abs(hit.point.y-Marches.Height(hit.point.x,hit.point.z))<.13f);
        point=ground?hit.point:ray.GetPoint(Breakables.Reach);
        impulse=right*6.8f+Vector3.up*.82f+forward*1.2f;
        props.Gather(targets,origin,ray.GetPoint(Breakables.Reach),Breakables.HalfWidth+.47f,rubble);
        pending.Clear();
        pending.AddRange(stones);
        active=true;
        veil.Sweep(origin,forward,right);
    }

    void Suspend(Rigidbody body)
    {
        if(body.isKinematic) return;
        held.Add((body,body.linearVelocity,body.angularVelocity,SpellClock.Now+.2f));
        body.isKinematic=true;
        body.position+=Vector3.up*.048f;
    }

    void Advance(float distance)
    {
        var load=new SpellLoad(Grimoire.Fracture,SpellDamage.Fracture,power);
        props.CutGrowth(origin+forward*previous,origin+forward*distance,Breakables.HalfWidth,load,thickness:.09f);
        int hits;
        props.onLaunch=Suspend;
        try{hits=props.Strike(origin,forward,right,point.y,impulse,targets,distance,sliceNormal:normal,load:load);}
        finally{props.onLaunch=null;}
        var at=hits>0?props.FirstContact:point;
        for(int i=rubble.Count-1;i>=0;i--)
        {
            var col=rubble[i];
            if(!col || !col.gameObject.activeInHierarchy){rubble.RemoveAt(i);continue;}
            var b=col.bounds;
            float Along(Vector3 axis)=>Mathf.Abs(b.extents.x*axis.x)+Mathf.Abs(b.extents.y*axis.y)+Mathf.Abs(b.extents.z*axis.z);
            var delta=b.center-origin;
            float depth=Vector3.Dot(delta,forward);
            if(depth-Along(forward)>distance)continue;
            rubble.RemoveAt(i);
            if(depth+Along(forward)<0 || Mathf.Abs(Vector3.Dot(delta,right))>Breakables.HalfWidth+Along(right) ||
                Mathf.Abs(Vector3.Dot(delta,normal))>Along(normal))continue;
            var touch=new Plane(normal,origin).ClosestPointOnPlane(b.center);
            if(!props.Focus(col,touch,forward,load,right))continue;
            if(hits==0)at=touch;
            hits++;
        }
        if(props.buildings.Sweep(origin,forward,right,previous,distance,walls,out var wall,load))
        {
            if(hits==0) at=wall;
            hits++;
        }
        if(props.hunt.Sweep(origin,forward,right,previous,distance,walls,out var creature,power))
        {
            props.reactions.Touch(Grimoire.Fracture,creature,power,area:2.23f,cast:stroke);
            if(hits==0) at=creature;
            hits++;
        }
        previous=distance;
        if(ground && Vector3.Dot(point-origin,forward)<=distance)
        {
            ground=false;
            hits+=paving.Break(point,forward,load,1.65f);
            if(props.GroundImpact(point,1.92f,load))hits++;
        }
        for(int i=pending.Count-1;i>=0 && stones.Count<32;i--)
        {
            var part=pending[i];
            if(!part.body || !stones.Contains(part)) {pending.RemoveAt(i); continue;}
            var center=part.body.worldCenterOfMass;
            if(Vector3.Dot(center-origin,forward)>distance) continue;
            pending.RemoveAt(i);
            if(!Breakables.InPath(center,origin,forward,right)) continue;
            if(!part.Split(new Plane(normal,origin),impulse,stones)) continue;
            stones.Remove(part);
            Suspend(stones[^1].body);
            Suspend(stones[^2].body);
            if(hits==0 || Vector3.Dot(center-at,forward)<0) at=center;
            hits++;
        }
        if(hits>0 && impact<0)
        {
            impact=SpellClock.Now;
            at=new Plane(normal,origin).ClosestPointOnPlane(at);
            props.reactions.Touch(Grimoire.Fracture,at-forward*.11f,power,area:2.23f,cast:stroke);
            veil.Contact(at);
        }
        active=distance<Breakables.Reach;
    }

    internal void Tick()
    {
        float u=Mathf.Clamp01(Age/.83f);
        float distance=Breakables.Reach*u*(.52f+.48f*u);
        if(active) Advance(distance);
        for(int i=held.Count-1;i>=0;i--)
        {
            var h=held[i];
            if(SpellClock.Now<h.until) continue;
            if(h.body)
            {
                h.body.isKinematic=false;
                h.body.linearVelocity=h.velocity;
                h.body.angularVelocity=h.spin;
            }
            held.RemoveAt(i);
        }
        float recovery=Mathf.SmoothStep(0,1,(SpellClock.Now-impact-.14f)/.23f);
        Dilation=1-.76f*(1-recovery);
        veil.Draw(Charge,Age,distance,SpellClock.Now-impact);
    }

    internal void Clear(bool discarding=false)
    {
        // Reset removes the suspended shards immediately. Do not wake them
        // or let a delayed release touch colliders from the previous world.
        if(!discarding)foreach(var h in held) if(h.body) h.body.isKinematic=false;
        pending.Clear();
        targets.Clear();
        rubble.Clear();
        walls.Clear();
        held.Clear();
        active=Charging=false;
        fired=impact=-10;
        Dilation=1;
        veil.Clear();
    }
}

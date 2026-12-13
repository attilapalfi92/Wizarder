using System.Collections.Generic;
using UnityEngine;

// One unscaled clock drives the wave front, contact, and release of suspended pieces.
internal sealed class Cleave
{
    readonly Breakables props;
    readonly Paving paving;
    readonly List<Stone> stones;
    readonly List<Stone> pending=new();
    List<Breakables.Part> targets;
    readonly List<(Rigidbody body,Vector3 velocity,Vector3 spin,float until)> held=new();
    readonly float fixedStep=Time.fixedDeltaTime;
    readonly Veil veil;
    readonly Transform eye;
    float began, fired=-10, impact=-10;
    bool active,ground;
    Vector3 origin,forward,right,point,impulse;
    public bool Charging {get;private set;}
    public float Charge=>Charging?Mathf.Clamp01((Time.unscaledTime-began)/.65f):0;
    public float Age=>Time.unscaledTime-fired;
    public bool Ready=>!Charging && Age>=1.05f;
    public float Kick=>(2.6f*Mathf.Exp(-7*Age)*Mathf.Sin(16*Age)
        +.64f*Mathf.Exp(-9*(Time.unscaledTime-impact))*Mathf.Sin((Time.unscaledTime-impact)*75));

    internal Cleave(Breakables props,Paving paving,List<Stone> stones,Veil veil,Transform eye)
    {
        this.props=props; this.paving=paving; this.stones=stones;
        this.veil=veil; this.eye=eye;
    }

    internal void Begin()
    {
        if(!Ready) return;
        Charging=true;
        began=Time.unscaledTime;
        veil.Prime();
    }

    internal void Release()
    {
        if(!Charging) return;
        if(Charge<1)
        {
            Charging=false;
            veil.CancelCharge();
            return;
        }
        Charging=false;
        fired=Time.unscaledTime;
        impact=-10;
        origin=eye.position;
        right=eye.right;
        forward=Vector3.Cross(right,Vector3.up);
        point=Physics.Raycast(origin,eye.forward,out var hit,Breakables.Reach)?hit.point:origin+eye.forward*8;
        ground=point.y<=.025f && eye.forward.y<0;
        impulse=(right*3.5f+Vector3.up*2.15f+forward*1.1f)*1.23f;
        targets=props.Targets();
        pending.Clear();
        pending.AddRange(stones);
        active=true;
        veil.Sweep(point);
    }

    void Suspend(Rigidbody body)
    {
        if(body.isKinematic) return;
        held.Add((body,body.linearVelocity,body.angularVelocity,Time.unscaledTime+.2f));
        body.isKinematic=true;
        body.position+=Vector3.up*.048f;
    }

    void Advance(float distance)
    {
        props.onLaunch=Suspend;
        int hits=props.Strike(origin,forward,right,point.y,impulse,targets,distance);
        props.onLaunch=null;
        var at=hits>0?props.FirstContact:point;
        if(ground && Vector3.Dot(point-origin,forward)<=distance)
        {
            ground=false;
            hits+=paving.Break(point,forward);
        }
        for(int i=pending.Count-1;i>=0 && stones.Count<32;i--)
        {
            var part=pending[i];
            var center=part.body.worldCenterOfMass;
            if(Vector3.Dot(center-origin,forward)>distance) continue;
            pending.RemoveAt(i);
            if(!Breakables.InPath(center,origin,forward,right)) continue;
            if(!part.Split(new Plane(Vector3.up,point),impulse,stones)) continue;
            stones.Remove(part);
            Suspend(stones[^1].body);
            Suspend(stones[^2].body);
            if(hits==0 || Vector3.Dot(center-at,forward)<0) at=center;
            hits++;
        }
        if(hits>0 && impact<0)
        {
            impact=Time.unscaledTime;
            at.y=point.y;
            veil.Contact(at);
            foreach(var collider in Physics.OverlapSphere(at,3.8f))
            {
                var body=collider.attachedRigidbody;
                if(body && !body.isKinematic)
                    body.AddExplosionForce(3,at,3.8f,.55f,ForceMode.VelocityChange);
            }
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
            if(Time.unscaledTime<h.until) continue;
            if(h.body)
            {
                h.body.isKinematic=false;
                h.body.linearVelocity=h.velocity;
                h.body.angularVelocity=h.spin;
            }
            held.RemoveAt(i);
        }
        float recovery=Mathf.SmoothStep(0,1,(Time.unscaledTime-impact-.14f)/.23f);
        Time.timeScale=1-.76f*(1-recovery);
        Time.fixedDeltaTime=fixedStep*Time.timeScale;
        veil.Draw(Charge,Age,distance,Time.unscaledTime-impact);
    }

    internal void Clear()
    {
        foreach(var h in held) if(h.body) h.body.isKinematic=false;
        held.Clear();
        active=Charging=false;
        fired=impact=-10;
        Time.timeScale=1;
        Time.fixedDeltaTime=fixedStep;
        veil.Clear();
    }
}

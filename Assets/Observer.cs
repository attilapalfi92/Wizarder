using UnityEngine;
using static UnityEngine.Mathf;

// The field and the turntable share the eye mesh. Only the field observer
// accumulates exposure. The sight ray follows its animated head.
internal sealed class Observer
{
    internal readonly Renderer lids;
    readonly MaterialPropertyBlock state=new();
    readonly Transform crown;
    readonly Hunt.Mob host;
    float closed,lastAperture=-1,lastExposure=-1;
    internal Vector3 Focus=>crown.TransformPoint(0,.018f,.794f);
    internal float Exposure {get;private set;}
    internal bool Seen {get;private set;}
    internal Hunt.Mob Host=>host;

    internal Observer(Hunt.Mob m)
    {
        host=m;
        crown=host.mouth.transform;
        lids=crown.Find("Corneas").GetComponent<Renderer>();
        Reset();
    }

    internal void Reset()
    {
        Exposure=closed=0;Seen=false;
        lastAperture=-1;
        SetEyes(.52f);
    }

    void SetEyes(float aperture)
    {
        if(lastAperture==aperture && lastExposure==Exposure)return;
        lastAperture=aperture;lastExposure=Exposure;
        state.SetFloat("_Open",aperture);
        state.SetFloat("_Watch",Exposure);
        lids.SetPropertyBlock(state);
    }
    internal void Preview(float amount)=>SetEyes(.68f+.32f*amount);

    internal void Tick(Vector3 player,Combat combat,float dt)
    {
        if(!host.Alive || combat.Sandbox || combat.Dead || !host.root.gameObject.activeSelf ||
           host.Reviewing && !host.hunt.ReviewAttacks)
        {
            if(Exposure>0 || closed>0 || Seen || lastAperture!=.52f)Reset();
            return;
        }
        closed=Max(0,closed-dt);
        var target=player+Vector3.up*1.48f;
        var d=target-Focus;
        const int walls=Physics.DefaultRaycastLayers & ~(1<<12);
        bool sees=closed<=0 && host.stun<=0 && combat.Vulnerable && d.sqrMagnitude<16*16 &&
            Vector3.Dot(host.root.forward,d.normalized)>.41f &&
            !Physics.Linecast(Focus,target,walls,QueryTriggerInteraction.Ignore);
        if(sees && !Seen && Exposure<.08f)combat.audio.Play(WorldAudio.Cue.Lament,Focus,.72f,.63f);
        Seen=sees;
        Exposure=MoveTowards(Exposure,sees?1:0,dt*(sees?.24f:.51f));
        if(Exposure>=1)
        {
            combat.Overwhelm(player);
            Exposure=0;closed=3.2f;Seen=false;
        }
        SetEyes(host.stun>0 || closed>0?0:sees?1:.42f);
    }
}

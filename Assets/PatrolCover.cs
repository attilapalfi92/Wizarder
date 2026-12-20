using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt.Species;

internal sealed partial class Hunt
{
    // A strike can wake several separate groups, but only one guard
    // takes the initiative at any one local point of impact.
    readonly (Vector3 at,float radius)[] sounds=new (Vector3,float)[8];
    readonly Collider[] listeners=new Collider[32];
    int soundCount;
    const int PatrolMask=Physics.DefaultRaycastLayers & ~(1<<12);
    const QueryTriggerInteraction PatrolIgnore=QueryTriggerInteraction.Ignore;
    const float LeadIn=.21f;

    internal struct PatrolStep
    {
        internal bool hurt,active,screened;
        internal Vector3 goal,bearing;
        internal float cooldown,brace,move,hold,speed,side;
        internal float Lean=>!active?0:side*SmoothStep(0,1,(LeadIn-brace)*7f)*
            SmoothStep(0,1,(hold+move)*4f);
    }

    internal void HearImpact(Vector3 point,float radius)
    {
        if(!campaign || Reviewing)return;
        // Damage callbacks run before props are cut. Store just the
        // position, then test cover after the spell has changed the world.
        for(int i=0;i<soundCount;i++)
        {
            if((point-sounds[i].at).sqrMagnitude>16)continue;
            if(radius>sounds[i].radius)sounds[i]=(point,radius);
            return;
        }
        if(soundCount<sounds.Length)sounds[soundCount++]=(point,radius);
    }

    static bool CanSidestep(Mob m)=>m.Level>=3 && !m.Elite &&
        m.species is Pilgrim or Husk or Forester or Mire or Jackal or Weaver &&
        m.footwork.cooldown<=0 && m.stun<=0 && m.ice<=0 && !m.Airborne &&
        m.windup<=0 && m.attack<=0 && !m.retreat && m.call<=0 && m.assist<=0 && m.distress==null;

    static bool PatrolSight(Vector3 from,Vector3 to)
    {
        var delta=to-from;
        float distance=delta.magnitude;
        return distance<.12f || !Physics.Raycast(from,delta/distance,distance-.08f,PatrolMask,PatrolIgnore);
    }

    void HearNearby(Vector3 player,Combat combat)
    {
        int count=soundCount;
        soundCount=0;
        if(!campaign || Reviewing || combat==null || combat.Sandbox || combat.Dead || player.z>=-11)return;
        for(int i=0;i<count;i++)
        {
            var sound=sounds[i];
            int found=Physics.OverlapSphereNonAlloc(sound.at,sound.radius,listeners,1<<12,QueryTriggerInteraction.Collide);
            Mob closest=null;
            float best=sound.radius*sound.radius;
            for(int j=0;j<found;j++)
            {
                var collider=listeners[j];
                listeners[j]=null;
                var m=Owner(collider);
                if(m==null || !m.Alive || m.hitbox!=collider || !CanSidestep(m))continue;
                var p=m.root.position;
                float distance=(p-player).sqrMagnitude;
                if(distance<5*5 || distance>34*34 || Abs(p.y-player.y)>Max(2.5f,.46f*Sqrt(distance)))continue;
                float range=(m.Center-sound.at).sqrMagnitude;
                if(range>best || Abs(m.Center.y-sound.at.y)>3.16f || !PatrolSight(m.Center,sound.at+Vector3.up*.043f))continue;
                if(range==best && closest!=null && closest.Id<m.Id)continue;
                best=range;
                closest=m;
            }
            if(closest!=null)PlanStep(closest,player,sound.at,false);
        }
    }

    // A path must fit the actor at shoulder height and provide support
    // under all four strides. Never dodge from a deck into the ravine.
    static bool Shoulder(Mob m,Vector3 travel,out Vector3 landing)
    {
        var root=m.root.position;
        landing=root+travel;
        if(landing.z>=-12 || landing.x<Marches.West+4 || landing.x>Marches.East-4 ||
            landing.z<Marches.South+4)return false;
        float floor=m.footing;
        for(int k=1;k<=4;k++)
        {
            var sample=root+travel*(k*.25f);
            float y=m.layered?Support(sample,floor):Marches.Height(sample.x,sample.z);
            if(Abs(y-floor)>.393f)return false;
            floor=y;
        }
        landing.y=floor;
        float radius=m.hitbox.radius*m.data.Size+.04f;
        var low=root+Vector3.up*(radius+.33f);
        var high=root+Vector3.up*Max(radius+.33f,m.hitbox.height*m.data.Size-radius);
        var path=landing-root;
        return !Physics.CapsuleCast(low,high,radius,path.normalized,path.magnitude+.12f,PatrolMask,PatrolIgnore);
    }

    static void PlanStep(Mob m,Vector3 player,Vector3 impact,bool wounded)
    {
        var root=m.root.position;
        var chest=player+Vector3.up;
        bool seen=PatrolSight(m.Center,chest);
        if(!seen && wounded)return;
        // Hearing the impact is not knowledge of the caster. When an
        // obstacle still hides them, face the disturbance and stay hidden.
        var forward=(seen?player:impact)-root;
        forward.y=0;
        if(forward.sqrMagnitude<.081f)return;
        forward.Normalize();
        var side=Vector3.Cross(Vector3.up,forward);
        float away=Vector3.Dot(impact-root,side);
        int prefer=Abs(away)>.25f?(away>0?-1:1):(m.Id&1)==0?1:-1;
        float best=0;
        var candidate=default(PatrolStep);
        for(int option=0;option<2;option++)
        {
            int sign=option==0?prefer:-prefer;
            var travel=side*(sign*2.37f)+forward*.53f;
            if(!Shoulder(m,travel,out var goal))continue;
            bool screen=!PatrolSight(chest,goal+(m.Center-root));
            if(!seen && !screen)continue;
            float score=(screen?3:1)+(option==0?.5f:0);
            if(score<=best)continue;
            best=score;
            candidate=new PatrolStep
            {
                active=true,goal=goal,bearing=forward,screened=screen,
                cooldown=8.6f,brace=LeadIn,move=.94f,hold=screen?.52f:.29f,side=sign
            };
        }
        if(best<=0)return;
        m.footwork=candidate;
        // A visible strike can draw its witness out of a patrol, but an
        // unseen caster receives no pursuit and no blind counterattack.
        if(seen)m.pursuit=Max(m.pursuit,6.4f);
    }

    static bool StepAside(Mob m,Vector3 player,Vector3 delta,Combat combat,float dt)
    {
        ref var step=ref m.footwork;
        bool injured=step.hurt;
        step.hurt=false;
        if(dt<=0 || combat==null || combat.Sandbox || combat.Dead || player.z>=-11 || m.retreat ||
            m.stun>0 || m.ice>0 || m.Airborne || m.windup>0 || m.attack>0 || m.assist>0 ||
            m.call>0 || m.distress!=null || delta.sqrMagnitude<3*3 || delta.sqrMagnitude>34*34)
        {
            step.active=false;
            return false;
        }
        if(injured && !step.active && delta.sqrMagnitude>=5*5 && CanSidestep(m))PlanStep(m,player,m.root.position,true);
        if(!step.active)return false;
        // A brief visible plant precedes the step. The following pause
        // gives a tapped second bolt time to land, even on a failed dodge.
        step.speed=0;
        if(step.brace>0)step.brace=Max(0,step.brace-dt);
        else if(step.move>0)
        {
            var left=step.goal-m.root.position;
            left.y=0;
            float distance=left.magnitude;
            if(distance<.061f)step.move=0;
            else
            {
                step.speed=Min(3.24f,distance/dt);
                step.move=Max(0,step.move-dt);
            }
        }
        else if(step.hold>0)
        {
            // A second spell can remove the very screen they ran behind.
            // Let them see the breach before stepping back out.
            if(step.screened && PatrolSight(m.Center,player+Vector3.up))step.hold=Min(.14f,step.hold);
            step.hold=Max(0,step.hold-dt);
        }
        else step.active=false;
        return step.active;
    }
}

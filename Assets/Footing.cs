using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    internal static float Hover(Mob m)=>m.species switch {
        CreatureArt.Species.Mourner=>.34f, CreatureArt.Species.Augur=>.94f,
        CreatureArt.Species.Warden=>.39f, CreatureArt.Species.Drake=>1.96f, _=>0
    };

    internal static bool InYard(Vector3 p)=>p.z>3400;
    internal const float YardBed=-.14f;

    // Cast only as high as a single step. A bridge over a crypt must not
    // snap the guard underneath it onto the gallery, even while lifted.
    internal static float Surface(Vector3 p,float height)
    {
        // A missing inlaid tile exposes the shallow bed in the yard.
        float ground=InYard(p)?YardBed:Marches.Height(p.x,p.z);
        float top=height+.48f;
        if(ground+.001f>=top)return ground;
        p.y=top;
        if(Physics.Raycast(p,Vector3.down,out var floor,top-ground+.01f,1<<11,
            QueryTriggerInteraction.Ignore) && floor.normal.y>.49f)
            return Max(floor.point.y,ground);
        return ground;
    }

    // A hero-sized foot straddles the joint between two boards. A single
    // vertical line at that joint can hit a steep end face, hiding the
    // walkable underside. On a potential drop test the actual footprint.
    internal static float Support(Vector3 p,float height)
    {
        float y=Surface(p,height);
        if(y>=height-.116f)return y;
        const float r=.133f;
        p.y=height+.49f;
        if(Physics.SphereCast(p,r,Vector3.down,out var hit,p.y-y+.01f,1<<11,
            QueryTriggerInteraction.Ignore) && hit.normal.y>.46f)y=Max(y,hit.point.y);
        return y;
    }

    // Restoring an encounter re-evaluates its original support. A destroyed
    // gallery respawns its guards on the nearest remaining floor beneath it.
    static Vector3 Floor(Mob m,Vector3 p)
    {
        m.earthRevision=Marches.EarthRevision;
        m.lostSoil=false;
        m.footing=m.layered?Support(p,p.y):Marches.Height(p.x,p.z);
        p.y=m.footing+Hover(m);
        return p;
    }
    static Vector3 Settle(Mob m,Vector3 p,float dt,int mask,bool voluntary)
    {
        float next=m.layered?Support(p,m.footing):Marches.Height(p.x,p.z);
        float delta=m.footing-next;
        float? oldSupport=null;
        if(voluntary && m.layered && delta>1.16f && !m.Airborne)
        {
            // Stay off a ledge when pacing. A broken floor, a committed
            // charge or a spell impulse can still send a guard over it.
            Vector3 old=m.root.position;
            float previous=Support(old,m.footing);
            oldSupport=previous;
            if(m.footing-previous<.49f)
            {
                p=old;
                next=previous;
                delta=m.footing-next;
                m.angle+=dt*3;
            }
        }
        // A walker on earth only needs a second sample after excavation.
        // A spirit on a bridge can also lose a floor without a terrain
        // edit. Check the old position to distinguish that from stepping
        // off a high ledge during a lunge or while being pushed.
        float hover=Hover(m),glide=0;
        bool dug=m.earthRevision!=Marches.EarthRevision;
        if(dug)m.earthRevision=Marches.EarthRevision;
        if(!m.lostSoil && delta>.098f && (dug || m.layered && delta>.49f) &&
            (!m.layered || hover>0) && m.flight==null && !InYard(p))
        {
            var old=m.root.position;
            float prior=m.layered?oldSupport??Support(old,m.footing):Marches.Height(old.x,old.z);
            if(m.footing-prior>.098f)m.lostSoil=true;
        }
        if(m.lostSoil && hover>0)
        {
            // Transfer all remaining height into free fall if the enemy
            // is hit mid-glide. An upward impulse or a downward slam then
            // starts from the visible body, never from the empty floor.
            float gap=Max(0,m.root.position.y-hover-next);
            if(m.HoverInterrupted)m.altitude=gap;
            else glide=Max(0,gap-4.8f*dt);
            m.lostSoil=glide>0;
        }
        else if(m.lostSoil || m.layered && (delta>.49f || m.Airborne))
            m.altitude=Max(0,m.altitude+delta);
        m.footing=next;
        m.Fall(dt,mask);
        if(m.lostSoil && hover==0 && !m.Airborne)m.lostSoil=false;
        p.y=next+hover+m.altitude+glide;
        return p;
    }

    // Feet at the edge of a deck stay within reach of the hip. The body
    // begins its free fall once the centre has left the landing.
    internal static float Sole(Mob m,Vector3 p)=>m.layered?
        Clamp(Support(p,m.footing),m.footing-.39f,m.footing+.38f):
        Marches.Height(p.x,p.z);
    internal static bool LayeredRegion(Vector3 p)=>
        Rookery.Contains(p) ||
        KiteStair.Inside(p.x,p.z) || HighPass.ConvoyReserve(p.x,p.z,4) ||
        (p.x>=-779 && p.x<=-664 && p.z>=-524 && p.z<=-394) ||
        (p.x>=682 && p.x<=792 && p.z>=-518 && p.z<=-421) ||
        (p.x>=856 && p.x<=895 && p.z>=-338 && p.z<=-292) ||
        (p.x>=-295 && p.x<=-200 && p.z>=-92 && p.z<=-31) ||
        (p.z<=-1080 && p.z>=-1315 && (Abs(p.x+778)<115 || Abs(p.x-728)<115)) ||
        (p.z< -1860 && Abs(p.x-14)<88) ||
        (p.z< -699 && p.z> -826 && Abs(p.x-768)<64) ||
        (p.z< -837 && p.z> -986 && Abs(p.x+834)<68);
}

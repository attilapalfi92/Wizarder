using UnityEngine;
using static UnityEngine.Mathf;

// The water surface is drawn, never a collider. Use the live bed and
// the uppermost piece of the structure under a foot or spell. This also
// handles a sunken plank with only a film of water across its top.
internal readonly struct WaterContact
{
    internal readonly Vector3 point;
    internal readonly float depth;
    WaterContact(Vector3 surface,float depth){point=surface;this.depth=depth;}

    internal static bool Probe(Vector3 at,float minimum,float lift,out WaterContact hit)
    {
        hit=default;
        if(at.x<Marches.West || at.x>Marches.East || at.z<Marches.South || at.z>Marches.North)return false;
        float depth,bed,level;
        if(at.y>31 && NoriaDrive.Channel(at.x,at.z,out level))
        {
            depth=NoriaDrive.TrayDepth;
            bed=level-depth;
        }
        else
        {
            depth=Marches.WaterDepth(at.x,at.z);
            if(depth<=minimum)return false;
            bed=Marches.Height(at.x,at.z);
            level=bed+depth;
        }
        if(depth<=minimum)return false;
        if(at.y<bed-.085f || at.y>level+lift)return false;
        var origin=new Vector3(at.x,Max(at.y+.101f,level+.198f),at.z);
        if(Physics.Raycast(origin,Vector3.down,out var support,origin.y-bed+.012f,1<<11,
            QueryTriggerInteraction.Ignore))
        {
            depth=Min(depth,level-support.point.y);
            if(depth<=minimum || at.y<support.point.y-.085f)return false;
        }
        hit=new(new(at.x,level,at.z),depth);
        return true;
    }

    internal static bool Soaked(Vector3 contact,Hunt.Mob mob,float range)
    {
        // A tall creature's feet can be submerged while its head is dry.
        // A flying creature or a raised platform still needs a water mark.
        return mob!=null?Probe(mob.root.position,.13f,.044f,out _):
            Probe(contact,.13f,Clamp(.14f+.25f*range,.14f,.811f),out _);
    }
}

internal sealed partial class Breakables
{
    partial void WaterImpact(Vector3 impact,float radius,SpellLoad load)
    {
        if(load.energy>0 && reactions!=null &&
            WaterContact.Probe(impact,.023f,radius+.24f,out var hit))
            reactions.audio.StrikeWater(hit,load,radius);
    }

    partial void WaterSweep(Vector3 from,Vector3 to,float radius,SpellLoad load)
    {
        if(load.energy<=0 || reactions==null || Min(from.z,to.z)>-28)return;
        var d=to-from;
        int count=Clamp(CeilToInt(Max(Abs(d.x),Abs(d.z))*.83f),1,32);
        float lift=Min(.19f,radius*.73f);
        // Only the travelled span counts. Long or fast shots intersect the
        // free surface at its true height, even in a single physics frame.
        for(int i=0;i<=count;i++)
        {
            var at=from+d*((float)i/count);
            float height;
            if(Max(from.y,to.y)<31 || !NoriaDrive.Channel(at.x,at.z,out height) ||
                Max(from.y,to.y)<height-radius)
            {
                float depth=Marches.WaterDepth(at.x,at.z);
                if(depth<=.026f)continue;
                height=Marches.Height(at.x,at.z)+depth;
            }
            if(Min(from.y,to.y)>height+lift || Max(from.y,to.y)<height-radius)continue;
            if(Abs(d.y)>.001f)
                at=from+d*Clamp01((height-from.y)/d.y);
            if(!WaterContact.Probe(at,.026f,lift,out var hit))continue;
            reactions.audio.StrikeWater(hit,load,radius);
            return;
        }
    }

    partial void ClearWater()=>reactions?.audio.water.Clear();
}

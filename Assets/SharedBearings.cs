using System.Collections.Generic;
using UnityEngine;

internal sealed partial class Structures
{
    // Ordinarily every parent is essential. A trough, however, can bridge
    // one fallen pier. Remember severed legs even if their stump survives
    // and receives further blows. The independent tower joint remains vital.
    sealed class Bearings
    {
        internal readonly Section[] legs;
        internal readonly int minimum;
        readonly bool[] severed;
        internal Bearings(Section[] supports,int needed)
        {
            legs=supports;
            minimum=needed;
            severed=new bool[legs.Length];
        }
        internal bool StandingAfter(Section lost)
        {
            int id=System.Array.IndexOf(legs,lost);
            if(id<0)return false;
            severed[id]=true;
            int standing=0;
            for(int i=0;i<legs.Length;i++)
                if(!severed[i] && !legs[i].Broken)standing++;
            return standing>=minimum;
        }
        internal void Reset()=>System.Array.Clear(severed,0,severed.Length);
    }
    readonly Dictionary<Section,Bearings> sharedLoads=new();
    internal void CarryBetween(Section deck,int minimum,params Section[] legs)
    {
        sharedLoads.Add(deck,new Bearings(legs,minimum));
        foreach(var leg in legs)if(!leg.above.Contains(deck))leg.above.Add(deck);
    }
    internal void CopyBearings(Dictionary<Section,Section> models)
    {
        foreach(var item in models)
        {
            if(!sharedLoads.TryGetValue(item.Key,out var source))continue;
            var legs=new Section[source.legs.Length];
            int found=0;
            for(int i=0;i<legs.Length;i++)
                if(models.TryGetValue(source.legs[i],out legs[i]))found++;
            if(found==legs.Length)CarryBetween(item.Value,source.minimum,legs);
        }
    }
    void DropLoads(Section lost,Vector3 point)
    {
        foreach(var next in lost.above)
            if(!sharedLoads.TryGetValue(next,out var group) || !group.StandingAfter(lost))
                Collapse(next,point,Vector3.zero);
    }
}

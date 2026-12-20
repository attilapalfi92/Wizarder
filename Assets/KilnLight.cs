using UnityEngine;

// The furnace glow spills across nearby bricks and wet pavers. Keep the
// twelve local sources on the foundry material, independent of the road
// lighting budget. Update only when a lamp is broken, restored or streamed.
internal sealed class KilnLight:MonoBehaviour
{
    internal sealed class Set
    {
        readonly Vector4[] lamps=new Vector4[12];
        readonly Vector4[] kilns=new Vector4[13];
        readonly Vector4[] shutters=new Vector4[13];
        readonly Material stone;
        int count,grates;
        internal Set(Material surface)=>stone=surface;
        internal void Add(Structures.Section frame,Vector3 local,float heat)
        {
            if(count>=lamps.Length)return;
            var source=frame.obj.AddComponent<KilnLight>();
            source.sources=this;
            source.slot=count++;
            source.local=local;
            source.heat=heat;
            if(frame.obj.activeInHierarchy)source.OnEnable();
        }
        internal void Grille(Structures.Section grate,float size)
        {
            if(grates>=kilns.Length)return;
            var source=grate.obj.AddComponent<KilnLight>();
            source.sources=this;
            source.slot=grates++;
            source.furnace=true;
            source.heat=size;
            if(grate.obj.activeInHierarchy)source.OnEnable();
        }
        internal void SetAt(int i,Vector4 v,bool furnace,Vector4 dark=default)
        {
            var slots=furnace?kilns:lamps;
            slots[i]=v;
            if(!stone)return;
            stone.SetVectorArray(furnace?"_KilnPots":"_KilnLights",slots);
            if(furnace && shutters[i]!=dark)
            {
                shutters[i]=dark;
                stone.SetVectorArray("_KilnDark",shutters);
            }
        }
    }
    Set sources;
    int slot;
    Vector3 local;
    float heat;
    bool furnace;
    Vector4 dark;
    Vector3 shift;
    float intensity=1;

    // Furnace mouths share one radial projection. Extinguish only the
    // matching direction. Paired pendants instead share a soft light,
    // so place its remaining half below the surviving lamp.
    internal void Damaged(Vector3[] roots,bool[] gone)
    {
        int lit=0;
        Vector3 sum=default;
        for(int i=0;i<roots.Length;i++)
        {
            if(!gone[i]){sum+=roots[i];lit++;continue;}
            if(!furnace)continue;
            var d=transform.TransformVector(roots[i]);
            int face=Mathf.Abs(d.z)>Mathf.Abs(d.x)?(d.z>0?0:2):(d.x<0?1:3);
            dark[face]=1;
        }
        if(lit>0 && !furnace)shift=sum/lit-local;
        intensity=furnace && lit>0?1:(float)lit/roots.Length;
        if(isActiveAndEnabled)OnEnable();
    }
    internal void Rebuild()
    {
        dark=default;
        shift=default;
        intensity=1;
        if(isActiveAndEnabled)OnEnable();
    }

    void OnEnable()
    {
        if(sources==null)return;
        var p=transform.TransformPoint(local+shift);
        sources.SetAt(slot,new(p.x,p.y,p.z,heat*intensity),furnace,dark);
    }
    void OnDisable()=>sources?.SetAt(slot,default,furnace);
}

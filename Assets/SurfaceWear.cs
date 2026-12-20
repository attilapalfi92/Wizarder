using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Breakables
{
    // Local positions follow a rolling cask. Radii stay in metres, even
    // on the reduced exhibits. A signed radius remembers hot impacts.
    sealed class Marks
    {
        internal readonly Vector4[] local=new Vector4[4];
        internal readonly bool hadBlock;
        internal Marks(Renderer r){hadBlock=r.HasPropertyBlock();}
        internal void Strike(Transform t,Vector3 point,float radius,bool fire)
        {
            var p=t.InverseTransformPoint(point);
            int kept=0;
            for(int i=0;i<local.Length;i++)
            {
                var old=local[i];
                if(old.w==0)break;
                float reach=Max(radius,Abs(old.w))*.53f;
                if(t.TransformVector((Vector3)old-p).sqrMagnitude>reach*reach)
                {
                    local[kept++]=old;
                    continue;
                }
                // Returning to a chip extends its cracks, leaving the
                // other marks intact. A cold hit cannot unburn timber.
                fire|=old.w<0;
                radius=Min(1.08f,Sqrt(radius*radius+.94f*old.w*old.w));
            }
            for(int i=local.Length-1;i>0;i--)local[i]=i<=kept?local[i-1]:Vector4.zero;
            local[0]=new(p.x,p.y,p.z,fire?-radius:radius);
        }
    }

    readonly Dictionary<Renderer,Marks> marked=new();
    readonly MaterialPropertyBlock tint=new();
    readonly int[] marks={Shader.PropertyToID("_WearMark"),Shader.PropertyToID("_WearSecond"),
        Shader.PropertyToID("_WearThird"),Shader.PropertyToID("_WearFourth")};
    readonly int heat=Shader.PropertyToID("_WearBurn");
    void Paint(Renderer r,Marks history)
    {
        r.GetPropertyBlock(tint);
        var first=history==null?Vector4.zero:history.local[0];
        tint.SetFloat(heat,first.w<0?1:0);
        first.w=Abs(first.w);
        tint.SetVector(marks[0],first);
        for(int i=1;i<marks.Length;i++)tint.SetVector(marks[i],history==null?Vector4.zero:history.local[i]);
        r.SetPropertyBlock(tint);
    }
    internal void Score(GameObject obj,Vector3 point,SpellLoad load,bool burn)
    {
        if(!obj || !obj.TryGetComponent<MeshRenderer>(out var r) || !r.sharedMaterial.HasProperty(marks[0]))return;
        if(!marked.TryGetValue(r,out var history))marked.Add(r,history=new Marks(r));
        history.Strike(obj.transform,point,Clamp(.179f+.031f*Sqrt(load.energy),.21f,.82f),burn);
        Paint(r,history);
    }
    // A cut section, toppled floor or recut boulder keeps the old local
    // mesh coordinates. Whole rock banks use world-space vertices, so
    // their first detached shard also needs a change of origin.
    internal void CarryWear(Renderer origin,Renderer shard,Bounds hull,bool rebased=false)
    {
        if(marked.Count==0 || !marked.TryGetValue(origin,out var history))return;
        var frame=shard.transform;
        Marks next=null;
        int count=0;
        foreach(var v in history.local)
        {
            if(v.w==0)break;
            var p=(Vector3)v;
            if(rebased)p=frame.InverseTransformPoint(origin.transform.TransformPoint(p));
            // A scar spanning the cut appears on both exposed edges.
            // A distant shard needs neither a history nor a shader block.
            if(frame.TransformVector(p-hull.ClosestPoint(p)).sqrMagnitude>v.w*v.w)continue;
            next??=new Marks(shard);
            next.local[count++]=new(p.x,p.y,p.z,v.w);
        }
        if(next==null)return;
        marked.Add(shard,next);
        Paint(shard,next);
    }
    void ClearWear(Renderer r,Marks history)
    {
        if(!history.hadBlock)r.SetPropertyBlock(null);
        else Paint(r,null);
    }
    internal void RetireWear(GameObject obj)
    {
        if(marked.Count!=0 && obj.TryGetComponent<MeshRenderer>(out var r) &&
            marked.Remove(r,out var history))ClearWear(r,history);
    }
    void RestoreWear()
    {
        foreach(var (r,history) in marked)
        {
            if(!r)continue;
            ClearWear(r,history);
        }
        marked.Clear();
    }
}

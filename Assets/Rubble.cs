using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Surface=SpellLoad.Material;

internal sealed partial class Structures
{
    // Pooled tower blocks and newly cut sections share this small index.
    // The second split preserves linear and angular momentum. Chips too
    // small for another reliable convex hull break down into grit instead.
    readonly Dictionary<Collider,(Section owner,int generation,float wear)> rubble=new();
    internal Collider LastLoose {get;private set;}
    int splitFrame,recuts;
    float lastBreak=-1;

    void BurstDust(Vector3 point,Vector3 wave,float kg)
    {
        if(kg<190 || Time.time-lastBreak<.19f)return;
        effects?.Burst(point,wave,kg);
        lastBreak=Time.time;
    }

    void Track(Collider col,Section source,int generation)
    {
        rubble[col]=(source,generation,0);
        LastLoose=col;
    }
    internal bool IsLoose(Collider col)=>rubble.ContainsKey(col) || tipping.Count>0 && tipping.ContainsKey(col);

    internal bool Grind(Collider col,Vector3 at,Vector3 dir,Vector3 edge,SpellLoad packet,out Surface material)
    {
        if(!rubble.TryGetValue(col,out var shard))return StrikeFloor(col,at,dir,packet,out material);
        material=shard.owner.material;
        var body=col.attachedRigidbody;
        if(!body || body.isKinematic)return true;
        float cost=Clamp(19+9.7f*Log10(1+body.mass),20,76);
        shard.wear+=packet.Against(material);
        if(shard.wear<cost)
        {
            rubble[col]=shard;
            Debris.Strike(body,at,dir*packet.Push*2.4f);
            return true;
        }
        rubble.Remove(col);
        // Reserve space before either half is released. Recycling the parent
        // midway through would lose its velocity on the second half.
        if(splitFrame!=Time.frameCount){splitFrame=Time.frameCount;recuts=0;}
        if(fallen.Count>36 && recuts<3)
        {
            int left=fallen.Count;
            while(left-->0)
            {
                if(!fallen.Peek().activeSelf)Recycle();
                else fallen.Enqueue(fallen.Dequeue());
            }
        }
        if(shard.generation<1 && fallen.Count<=36 && col.bounds.size.sqrMagnitude>.87f && recuts<3)
        {
            recuts++;
            var src=col.GetComponent<MeshFilter>().sharedMesh;
            var axis=edge.sqrMagnitude>.1f?Vector3.Cross(dir,edge).normalized:
                (Vector3.up+Vector3.right*.41f+dir*.39f).normalized;
            var local=body.transform.InverseTransformDirection(axis);
            var centre=src.bounds.center;
            var contact=body.transform.InverseTransformPoint(at);
            var plane=new Plane(local,Vector3.Lerp(centre,contact,.18f));
            var (a,b)=MeshCut.Divide(src,plane);
            if(a && b)
            {
                float va=Debris.Volume(a.bounds.size,body.transform);
                float vb=Debris.Volume(b.bounds.size,body.transform);
                if(Min(va,vb)>.001f)
                {
                    float low=body.mass*va/(va+vb);
                    Loose(shard.owner,a,at,(dir-axis*.72f)*packet.Push*4,false,body,low);
                    Loose(shard.owner,b,at,(dir+axis*.72f)*packet.Push*4,false,body,body.mass-low);
                }
                else {Object.Destroy(a);Object.Destroy(b);}
            }
            else
            {
                if(a)Object.Destroy(a);
                if(b)Object.Destroy(b);
            }
        }
        // Shared cell meshes remain owned by their original tower. Other
        // inactive meshes are released by the bounded fallen-piece queue.
        BurstDust(at,dir,body.mass);
        col.gameObject.SetActive(false);
        return true;
    }
}

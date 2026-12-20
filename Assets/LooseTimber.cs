using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Breakables
{
    internal void Shed(Vector3 at,Vector3 velocity,float size,bool burning=false)=>
        (spall??=new Spall()).Shed(at,velocity,size,burning);
}

internal sealed partial class Structures
{
    readonly List<TimberFall> groves=new();
    internal void AddGrove(TimberFall tree)=>groves.Add(tree);
    readonly Dictionary<GameObject,Collider> timberBodies=new();
    // The first downward limb can hit the walk almost a second before
    // the others. Keep all thirteen timbers through that masonry cascade
    // without evicting them to make room for a shower of smaller shards.
    readonly Queue<GameObject> felledTimber=new();
    internal void CrushRoot(Section part,Vector3 point,Vector3 wave)=>
        Collapse(part,point,wave,rootReleased:true);

    bool Fell(Section s,Vector3 point,Vector3 wave)
    {
        var tree=s.timber;
        if(!tree)return false;
        return tree.Struck(this,s,point,wave);
    }
    void RewindTrees()
    {
        foreach(var tree in groves)if(tree)tree.Rewind();
    }
    internal void TimberSound(Vector3 point,WorldAudio.Cue cue,float gain,float pitch)=>
        owner.reactions?.audio?.Play(cue,point,gain,pitch);

    // Keep the barrow's original surface and the actor's capsule separate.
    // The entire translucent canopy is weightless, while a tapered branch
    // still strikes the world and accepts another spell after detaching.
    internal Rigidbody DropTimber(Section s,Vector3 a,Vector3 b,float radius,
        Vector3 hinge,Vector3 angular,Vector3 wave,Vector3 contact)
    {
        while(felledTimber.Count>=13)ReleaseDebris(felledTimber.Dequeue());
        var source=s.obj;
        var start=source.transform;
        var piece=new GameObject("Fallen "+source.name);
        var t=piece.transform;
        t.SetParent(start.parent,false);
        t.SetPositionAndRotation(start.position,start.rotation);
        t.localScale=start.localScale;
        piece.AddComponent<MeshFilter>().sharedMesh=s.filter.sharedMesh;
        var renderer=piece.AddComponent<MeshRenderer>();
        var wood=source.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=wood.sharedMaterial;
        owner.CarryWear(wood,renderer,s.filter.sharedMesh.bounds);
        foreach(Transform child in start)
            if(child.TryGetComponent<MeshRenderer>(out _))Object.Instantiate(child.gameObject,t,false);

        var mask=new GameObject("Wood of "+source.name);
        mask.transform.SetParent(t,false);
        mask.transform.localPosition=(a+b)*.5f;
        mask.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        var shape=mask.AddComponent<CapsuleCollider>();
        shape.sharedMaterial=Debris.Wood;
        float length=(b-a).magnitude;
        shape.radius=radius;
        shape.height=Max(length,radius*2);
        float scale=t.lossyScale.x;
        float kg=525*PI*Pow(radius*scale,2)*length*scale*.81f;
        var body=Debris.Body(shape,kg,piece);
        body.maxDepenetrationVelocity=1.17f;
        body.angularDamping=.43f;
        // A branch starts inside the trunk's socket. Keep its contact
        // with that socket from striking the whole crown a second time.
        if(s.obj.name==HeartwoodBarrow.Bough && s.timber)
        {
            var trunk=s.timber.GetComponent<MeshCollider>();
            if(trunk && trunk.gameObject.activeInHierarchy)Physics.IgnoreCollision(shape,trunk);
            var leaves=t.TransformPoint(b);
            owner.Shed(leaves,Vector3.Cross(angular,leaves-hinge),scale);
        }
        body.angularVelocity=angular;
        body.linearVelocity=Vector3.Cross(angular,body.worldCenterOfMass-hinge);
        if(wave.sqrMagnitude>.001f)Debris.Strike(body,contact,wave);
        s.damage=s.capacity;
        source.SetActive(false);
        Revision++;
        Track(shape,s,0);
        timberBodies.Add(piece,shape);
        felledTimber.Enqueue(piece);
        return body;
    }
}

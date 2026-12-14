using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

internal sealed class Breakables
{
    public readonly Hunt hunt=new();
    public readonly Structures buildings=new();
    public const float Reach=30, HalfWidth=1.9f;
    internal sealed class Part
    {
        public GameObject obj;
        public Mesh mesh;
        public BoxCollider box;
        public Rigidbody body;
        public Part support;
        public int light;
        public int cuts;
        public bool original;
        public bool tree;
        public bool hasCanopy;
        public float ashSize;
        public GameObject leaves;
        public SphereCollider crown;
    }
    readonly List<Part> parts=new();
    readonly List<Part> originals=new();
    readonly Vector4[] gas=(Vector4[])Masonry.Lamps.Clone();
    readonly Vector4[] lanterns=new Vector4[3];
    readonly Vector4[] initialLanterns=new Vector4[3];
    Mesh trunk,canopy;
    const float CrownHeight=5.7f;
    public Part Find(string name)=>parts.Find(p=>p.obj.name==name);

    public Part Add(GameObject go,Part support=null,int light=-1,bool original=true,int cuts=0,float ashSize=0)
    {
        var mesh=go.GetComponent<MeshFilter>().sharedMesh;
        var b=mesh.bounds;
        var box=go.AddComponent<BoxCollider>();
        var part=new Part{obj=go,mesh=mesh,box=box,support=support,light=light,original=original,
            tree=go.name=="Tree" || ashSize>0,cuts=cuts,ashSize=ashSize};
        if(ashSize>0)
        {
            // A narrow trunk blocks walking. The high crown catches aimed spells
            // and cushions the fall without using the full foliage bounds.
            float low=original?0:Mathf.Max(0,b.min.y);
            float high=Mathf.Min(4.1f*ashSize,b.max.y);
            if(high>low)
                b=new Bounds(Vector3.up*((high+low)*.5f),
                    new Vector3(.81f*ashSize,high-low,.81f*ashSize));
            if(original)
            {
                part.crown=go.AddComponent<SphereCollider>();
                part.crown.center=Vector3.up*(6.42f*ashSize);
                part.crown.radius=2.37f*ashSize;
            }
        }
        else if(part.tree)
        {
            if(original && !trunk) (trunk,canopy)=MeshCut.PartitionTree(mesh,CrownHeight);
            // Only the trunk blocks walking. A canopy-sized collider would
            // throw the player across the court on the first falling branch.
            b.center=new Vector3(0,b.center.y,0);
            b.size=new Vector3(1.12f,b.size.y,1.12f);
        }
        box.center=b.center;
        box.size=Vector3.Max(b.size,Vector3.one*.025f);
        if(original) originals.Add(part);
        parts.Add(part);
        return part;
    }

    public void SetLights(Vector4[] lights)
    {
        lights.CopyTo(initialLanterns,0);
        Reset();
    }
    public void Reset()
    {
        hunt.Reset();
        buildings.Reset();
        foreach(var p in parts) if(!p.original) Delete(p);
        parts.Clear();
        foreach(var p in originals) {p.obj.SetActive(true); parts.Add(p);}
        Masonry.Lamps.CopyTo(gas,0);
        initialLanterns.CopyTo(lanterns,0);
        UpdateLights();
    }
    void UpdateLights()
    {
        Shader.SetGlobalVectorArray("_Gas",gas);
        Shader.SetGlobalVectorArray("_Lanterns",lanterns);
    }
    public Vector4[] Gas=>gas;
    void Extinguish(int id)
    {
        if(id<0) return;
        if(id<4) gas[id].w=0;
        else lanterns[id-4]=new Vector4(0,-100,0,0);
        UpdateLights();
    }
    static void Delete(Part p)
    {
        p.obj.SetActive(false);
        if(p.original) return;
        Object.Destroy(p.mesh);
        Object.Destroy(p.obj);
    }
    internal System.Action<Rigidbody> onLaunch;
    void Launch(Part piece,Vector3 velocity,Vector3 spin)
    {
        var body=piece.obj.AddComponent<Rigidbody>();
        body.mass=Mathf.Clamp(piece.box.bounds.size.y*6,.28f,32);
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        body.linearVelocity=velocity;
        body.angularVelocity=spin;
        piece.body=body;
        onLaunch?.Invoke(body);
    }
    Part Fragment(Part source,Mesh mesh)
    {
        var original=source.obj.transform;
        var go=new GameObject(source.obj.name){layer=source.obj.layer};
        go.transform.SetPositionAndRotation(original.position,original.rotation);
        go.transform.localScale=original.lossyScale;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=source.obj.GetComponent<MeshRenderer>().sharedMaterial;
        return Add(go,null,-1,false,source.cuts+1,source.ashSize);
    }
    void AttachCrown(Part piece)
    {
        var go=new GameObject("Crown");
        go.transform.SetParent(piece.obj.transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=canopy;
        go.AddComponent<MeshRenderer>().sharedMaterial=piece.obj.GetComponent<MeshRenderer>().sharedMaterial;
        piece.hasCanopy=true;
        var bounds=piece.mesh.bounds;
        bounds.Encapsulate(canopy.bounds);
        piece.box.center=new Vector3(0,bounds.center.y,0);
        piece.box.size=new Vector3(1.12f,bounds.size.y,1.12f);
    }

    (Mesh lower,Mesh upper) Cut(Part part,Plane plane,out bool carryCrown)
    {
        carryCrown=part.tree && part.ashSize==0 && part.original && plane.normal.y>.65f && plane.GetDistanceToPoint(Vector3.up*CrownHeight)>0;
        if(carryCrown) return MeshCut.Divide(trunk,plane);
        if(!part.hasCanopy) return MeshCut.Divide(part.mesh,plane);
        var whole=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        whole.CombineMeshes(new[]{new CombineInstance{mesh=part.mesh},new CombineInstance{mesh=canopy}},true,false);
        var result=MeshCut.Divide(whole,plane);
        Object.Destroy(whole);
        return result;
    }
    public static bool InPath(Vector3 center,Vector3 origin,Vector3 forward,Vector3 right,float radius=0)
    {
        var v=center-origin;
        float depth=Vector3.Dot(v,forward);
        return depth>=0 && depth<=Reach && Mathf.Abs(Vector3.Dot(v,right))<=HalfWidth+radius;
    }

    internal Vector3 FirstContact {get;private set;}
    internal List<Part> Targets()=>new(parts);

    // A focused impact should fell only the tree that was struck.
    public void HitTree(Collider target,Vector3 point,Vector3 direction)
    {
        foreach(var tree in parts)
        {
            if(!tree.tree || !tree.original || (target!=tree.box && target!=tree.crown))continue;
            Strike(point,direction,Vector3.right,point.y,direction*4+Vector3.up*2,
                new List<Part>{tree},blast:true,direct:true);
            return;
        }
    }

    public void Blast(Vector3 center)
    {
        // Use the same fragment and support handling as a cut, with radial impulses.
        Strike(center,Vector3.forward,Vector3.right,center.y,Vector3.up*3,blast:true);
    }

    public int Strike(Vector3 origin,Vector3 forward,Vector3 right,float height,Vector3 impulse,List<Part> pending=null,float distance=Reach,bool blast=false,Vector3? sliceNormal=null,bool direct=false)
    {
        int hits=0;
        var snapshot=pending ?? Targets();
        HashSet<Part> removed=null;
        for(int index=snapshot.Count-1;index>=0;index--)
        {
            var part=snapshot[index];
            if(!part.obj || !part.obj.activeSelf) {snapshot.RemoveAt(index); continue;}
            var b=part.box.bounds;
            float depth=Vector3.Dot(b.center-origin,forward);
            float Support(Vector3 axis)=>Mathf.Abs(axis.x)*b.extents.x+Mathf.Abs(axis.y)*b.extents.y+Mathf.Abs(axis.z)*b.extents.z;
            if(!blast && depth-Support(forward)>distance) continue;
            snapshot.RemoveAt(index);
            var normal=Vector3.up;
            var point=Vector3.up*height;
            if(blast)
            {
                if(!direct && b.SqrDistance(origin)>7.84f && (!part.crown || part.crown.bounds.SqrDistance(origin)>7.84f))continue;
                var away=(b.center-origin).normalized;
                if(!direct)impulse=away*3+Vector3.up*3.2f;
                point=b.center;
                if(part.tree)
                {
                    float top=b.max.y-.1f;
                    if(part.original)
                    {
                        float limit=part.ashSize>0?2.42f*part.ashSize:(CrownHeight-.1f)*part.obj.transform.lossyScale.y;
                        top=part.obj.transform.position.y+limit;
                    }
                    point.y=Mathf.Clamp(origin.y,b.min.y+.46f,top);
                }
                else normal=(Vector3.up+Vector3.Cross(away,Vector3.up)*.8f).normalized;
            }
            else if(sliceNormal.HasValue)
            {
                normal=sliceNormal.Value;
                point=origin;
                var delta=b.center-origin;
                if(depth+Support(forward)<0 || Mathf.Abs(Vector3.Dot(delta,right))>HalfWidth+Support(right)
                    || Mathf.Abs(Vector3.Dot(delta,normal))>=Support(normal)-.015f) continue;
            }
            else if(!InPath(b.center,origin,forward,right,Mathf.Min(.42f,b.extents.x)) ||
               height<=b.min.y+.018f || height>=b.max.y-.018f) continue;
            var t=part.obj.transform;
            var plane=new Plane(t.InverseTransformDirection(normal),t.InverseTransformPoint(point));
            // A falling trunk tips about its base more slowly than loose rubble.
            var spin=Vector3.Cross(Vector3.up,impulse)*(part.tree?.34f:.88f);
            var velocity=part.body?part.body.linearVelocity:Vector3.zero;
            if(part.cuts<5 && parts.Count-originals.Count<100)
            {
                var (lo,hi)=Cut(part,plane,out bool carryCrown);
                if(!lo || !hi)
                {
                    if(lo) Object.Destroy(lo);
                    if(hi) Object.Destroy(hi);
                    continue;
                }
                var lower=Fragment(part,lo);
                var upper=Fragment(part,hi);
                if(carryCrown) AttachCrown(upper);
                if(part.leaves)
                {
                    var child=plane.GetDistanceToPoint(Vector3.up*(6.42f*part.ashSize))>=0?upper:lower;
                    child.leaves=Object.Instantiate(part.leaves,child.obj.transform,false);
                    child.crown=child.obj.AddComponent<SphereCollider>();
                    child.crown.center=part.crown.center;
                    child.crown.radius=part.crown.radius*.68f;
                }
                if(part.body) Launch(lower,velocity-impulse*.25f,part.body.angularVelocity);
                else lower.support=part.support;
                Launch(upper,velocity+impulse,spin);
            }
            if(hits==0 || Vector3.Dot(b.center-FirstContact,forward)<0)
                FirstContact=b.center;
            Extinguish(part.light);
            Delete(part); parts.Remove(part); (removed??=new()).Add(part); hits++;
        }
        // Release attached carvings, statues and lanterns when their base goes.
        if(hits==0) return 0;
        foreach(var p in parts.ToArray())
        {
            if(p.support==null || !removed.Contains(p.support)) continue;
            if(p.original)
            {
                var loose=Fragment(p,Object.Instantiate(p.mesh));
                Launch(loose,impulse*.55f,Vector3.Cross(Vector3.up,impulse));
                Extinguish(p.light);
                Delete(p); parts.Remove(p);
            }
            else { p.support=null; Launch(p,impulse*.55f,Vector3.zero); }
        }
        return hits;
    }
}

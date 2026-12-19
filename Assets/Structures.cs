using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Each storey, arcade bay or facade is a separate load-bearing section.
// Intact meshes stay shared. A hit excises a local volume from only the struck section.
internal sealed partial class Structures
{
    const int Layer=11;
    internal sealed class Section
    {
        internal GameObject obj;
        internal MeshFilter filter;
        internal Mesh original;
        internal MeshCollider collider;
        internal int capacity,damage;
        internal Mesh[] cells;
        internal float[] mass;
        internal ulong missing;
        internal bool struckByTower;
        internal int queuedDamage,cooldown;
        internal Vector3 point,push;
        internal readonly List<Section> above=new();
    }
    readonly Dictionary<Collider,Section> sections=new();
    readonly Queue<GameObject> fallen=new();
    internal IEnumerable<Section> Originals=>sections.Values;
    internal int Count=>sections.Count;
    internal Section Register(GameObject obj,int strength,Section support=null)
    {
        var filter=obj.GetComponent<MeshFilter>();
        var collider=obj.GetComponent<MeshCollider>()??obj.AddComponent<MeshCollider>();
        collider.sharedMesh=filter.sharedMesh;
        collider.sharedMaterial=Debris.Stone;
        obj.layer=Layer;
        var part=new Section{obj=obj,filter=filter,original=filter.sharedMesh,collider=collider,capacity=strength};
        sections.Add(collider,part);
        obj.AddComponent<StructureContact>().Bind(this,part);
        if(obj.name is "Tower" or "Belfry" or "Spire" or "Watchtower")
        {
            part.cells=Prepare(part.original);
            Weigh(part);
            BearingCore(part);
        }
        support?.above.Add(part);
        return part;
    }

    internal Section Find(string name,Vector3? near=null)
    {
        foreach(var part in sections.Values)
            if(part.obj.name==name && (!near.HasValue || (part.obj.transform.position-near.Value).sqrMagnitude<4))
                return part;
        return null;
    }

    internal void ClearDebris()
    {
        ClearFalls();
        while(fallen.Count>0) Recycle();
    }

    internal void Restore()
    {
        foreach(var s in sections.Values)
        {
            s.struckByTower=false;
            s.missing=0;
            s.queuedDamage=s.cooldown=0;
            if(s.damage==0) continue;
            if(s.filter.sharedMesh!=s.original) Object.Destroy(s.filter.sharedMesh);
            s.filter.sharedMesh=s.original;
            s.collider.sharedMesh=s.original;
            s.obj.SetActive(true);
            s.damage=0;
        }
    }
    void Recycle()
    {
        var obj=fallen.Dequeue();
        if(!obj) return;
        obj.SetActive(false);
        Debris.ReleaseMesh(obj,obj.GetComponent<MeshFilter>().sharedMesh);
        Object.Destroy(obj);
    }

    internal bool Score(RaycastHit hit,Vector3 dir,Vector3 edge)
    {
        if(!sections.TryGetValue(hit.collider,out var s))return false;
        Damage(s,hit.point,dir,edge);
        return true;
    }
    internal bool Sweep(Vector3 origin,Vector3 forward,Vector3 right,float near,float far,
                        HashSet<Collider> touched,out Vector3 contact)
    {
        contact=default;
        bool any=false;
        if(far<=near) return false;
        for(int j=0;j<9;j++)
        {
            float lateral=(j%2==0?1:-1)*((j+1)/2)*.46f;
            var ray=new Ray(origin+forward*near+right*lateral,forward);
            if(!Physics.Raycast(ray,out var hit,far-near+.002f,1<<Layer)) continue;
            if(!sections.TryGetValue(hit.collider,out var section) || !touched.Add(hit.collider)) continue;
            if(!any) contact=hit.point;
            any=true;
            Damage(section,hit.point,forward,right);
        }
        return any;
    }
    internal void Blast(Vector3 center,Vector3 direction)
    {
        foreach(var col in Physics.OverlapSphere(center,2.7f,1<<Layer))
        {
            if(!col.enabled || !col.gameObject.activeSelf || !sections.TryGetValue(col,out var s)) continue;
            var point=col.bounds.ClosestPoint(center);
            var inward=(direction+.62f*(col.bounds.center-center).normalized).normalized;
            Damage(s,point,inward,Vector3.zero);
        }
    }

    void Loose(Section s,Mesh mesh,Vector3 point,Vector3 wave,bool large)
    {
        if(!mesh) return;
        while(fallen.Count>=38) Recycle();
        var obj=new GameObject("Fallen "+s.obj.name);
        var t=s.obj.transform;
        obj.transform.SetPositionAndRotation(t.position,t.rotation);
        obj.transform.localScale=t.lossyScale;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=s.obj.GetComponent<MeshRenderer>().sharedMaterial;
        Collider hull;
        if(s.obj.name=="Buttress")
        {
            // Rectangular buttress fragments slide alongside the full-height
            // relief on neighbouring supports. Keep these contacts primitive.
            var box=obj.AddComponent<BoxCollider>();
            box.center=mesh.bounds.center;
            box.size=Vector3.Max(Vector3.one*.05f,mesh.bounds.size*.86f);
            obj.layer=MasonryLayer;
            hull=box;
        }
        else hull=Debris.Hull(obj,mesh,large);
        hull.sharedMaterial=Debris.Stone;
        // A whole storey encloses empty rooms. A local breakout is
        // mostly solid. Only the struck section receives a direct impulse.
        float fill=large?.21f:.62f;
        var body=Debris.Body(hull,Debris.Volume(mesh.bounds.size,obj.transform)*Debris.StoneDensity*fill);
        if(hull is BoxCollider)body.collisionDetectionMode=CollisionDetectionMode.Discrete;
        Debris.Strike(body,hull.ClosestPoint(point),wave);
        fallen.Enqueue(obj);
    }
    void Collapse(Section s,Vector3 point,Vector3 wave)
    {
        if(!s.obj.activeSelf) return;
        s.damage=s.capacity;
        s.obj.SetActive(false);
        var mesh=s.filter.sharedMesh;
        if(mesh)
        {
            // A failed bearing course crushes into rubble, leaving a real
            // gap. Unsupported sections above it shear and fall under gravity.
            var b=mesh.bounds;
            if(wave.sqrMagnitude>0 && b.size.y>1.2f)
            {
                var level=b.min.y+Mathf.Min(b.size.y*.57f,3.2f);
                var cut=new Plane(new Vector3(.14f,1,.08f).normalized,new Vector3(b.center.x,level,b.center.z));
                var (baseMesh,top)=MeshCut.Divide(mesh,cut);
                if(baseMesh)
                {
                    var rubble=new Masonry();
                    for(int x=-1;x<=1;x++)
                    for(int z=-1;z<=1;z++)
                    {
                        var at=new Vector3(b.center.x+x*b.size.x*.29f,b.min.y+.21f,b.center.z+z*b.size.z*.29f);
                        rubble.Block(at,new Vector3(b.size.x*.29f,.42f+.09f*(x-z),b.size.z*.29f),new Color(.28f,.26f,.24f),.59f,5,x*21+z*47);
                    }
                    Object.Destroy(baseMesh);
                    Loose(s,rubble.Geometry("Crushed course"),point,Vector3.zero,true);
                }
                Loose(s,top,point,wave,true);
            }
            else
            {
                var cut=new Plane(new Vector3(1,.55f,.16f).normalized,b.center);
                var (bottom,top)=MeshCut.Divide(mesh,cut);
                Loose(s,bottom,point,wave,true);
                Loose(s,top,point,wave,true);
            }
        }
        foreach(var next in s.above) Collapse(next,point,Vector3.zero);
    }

    internal void Damage(Section s,Vector3 point,Vector3 direction,Vector3 edge,int amount=1)
    {
        if(!s.obj.activeSelf) return;
        var wave=direction*5.2f;
        s.damage+=amount;
        if(s.cells!=null){DamageTower(s,point,wave,amount);return;}
        if(s.damage>=s.capacity) {Collapse(s,point,wave);return;}
        var t=s.obj.transform;
        bool slash=edge.sqrMagnitude>.1f;
        if(!slash) edge=Vector3.right;
        var normal=slash?Vector3.Cross(direction,edge).normalized:Vector3.up;
        var depth=slash?direction:Vector3.forward;
        float grow=1+.16f*s.damage;
        Mesh source=s.filter.sharedMesh;
        Mesh core=source;
        var remain=new List<CombineInstance>();
        void Clip(Vector3 axis,float radius)
        {
            if(!core) return;
            var plane=new Plane(t.InverseTransformDirection(axis),t.InverseTransformPoint(point+axis*radius*grow));
            var (inside,outside)=MeshCut.Divide(core,plane);
            if(core!=source) Object.Destroy(core);
            if(outside) remain.Add(new CombineInstance{mesh=outside});
            core=inside;
        }
        Clip(normal,slash?.24f:1.04f); Clip(-normal,slash?.2f:.89f);
        Clip(edge,slash?1.84f:1.12f); Clip(-edge,slash?1.84f:1.04f);
        Clip(depth,1.48f); Clip(-depth,1.19f);
        if(core && remain.Count>0)
        {
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(remain.ToArray(),true,false);
            s.filter.sharedMesh=mesh;
            s.collider.sharedMesh=mesh;
            if(source!=s.original) Object.Destroy(source);
            Loose(s,core,point,wave,false);
        }
        else if(core)
        {
            Object.Destroy(core);
            Collapse(s,point,wave);
        }
        else
        {
            // An impact inside a previous cavity must still dislodge visible material.
            var (lo,hi)=MeshCut.Divide(source,new Plane(Vector3.up,source.bounds.center+Vector3.up*source.bounds.extents.y*.65f));
            if(lo && hi)
            {
                s.filter.sharedMesh=lo;
                s.collider.sharedMesh=lo;
                if(source!=s.original) Object.Destroy(source);
                Loose(s,hi,point,wave,false);
            }
            else
            {
                if(lo) Object.Destroy(lo);
                if(hi) Object.Destroy(hi);
                Collapse(s,point,wave);
            }
        }
        foreach(var item in remain) Object.Destroy(item.mesh);
    }
}

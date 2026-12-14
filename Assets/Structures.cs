using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Each storey, arcade bay or facade is a separate load-bearing section.
// Intact meshes stay shared. A hit excises a local volume from only the struck section.
internal sealed class Structures
{
    const int Layer=11;
    internal sealed class Section
    {
        internal GameObject obj;
        internal MeshFilter filter;
        internal Mesh original;
        internal MeshCollider collider;
        internal int capacity,damage;
        internal readonly List<Section> above=new();
    }
    readonly Dictionary<Collider,Section> sections=new();
    readonly Queue<GameObject> fallen=new();
    internal int Count=>sections.Count;
    internal Section Register(GameObject obj,int strength,Section support=null)
    {
        var filter=obj.GetComponent<MeshFilter>();
        var collider=obj.GetComponent<MeshCollider>()??obj.AddComponent<MeshCollider>();
        collider.sharedMesh=filter.sharedMesh;
        obj.layer=Layer;
        var part=new Section{obj=obj,filter=filter,original=filter.sharedMesh,collider=collider,capacity=strength};
        sections.Add(collider,part);
        support?.above.Add(part);
        return part;
    }

    internal Section Find(string name)
    {
        foreach(var part in sections.Values) if(part.obj.name==name) return part;
        return null;
    }

    internal void Reset()
    {
        foreach(var s in sections.Values)
        {
            if(s.damage==0) continue;
            if(s.filter.sharedMesh!=s.original) Object.Destroy(s.filter.sharedMesh);
            s.filter.sharedMesh=s.original;
            s.collider.sharedMesh=s.original;
            s.obj.SetActive(true);
            s.damage=0;
        }
        while(fallen.Count>0) Recycle();
    }
    void Recycle()
    {
        var obj=fallen.Dequeue();
        if(!obj) return;
        obj.SetActive(false);
        Object.Destroy(obj.GetComponent<MeshFilter>().sharedMesh);
        Object.Destroy(obj);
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

    void Loose(Section s,Mesh mesh,Vector3 impulse,bool large)
    {
        if(!mesh) return;
        while(fallen.Count>=38) Recycle();
        var obj=new GameObject("Fallen "+s.obj.name);
        var t=s.obj.transform;
        obj.transform.SetPositionAndRotation(t.position,t.rotation);
        obj.transform.localScale=t.lossyScale;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=s.obj.GetComponent<MeshRenderer>().sharedMaterial;
        var box=obj.AddComponent<BoxCollider>();
        box.center=mesh.bounds.center;
        box.size=Vector3.Max(Vector3.one*.07f,mesh.bounds.size*(large?.66f:.8f));
        var body=obj.AddComponent<Rigidbody>();
        body.mass=large?75:8;
        body.linearVelocity=impulse;
        body.angularVelocity=Random.insideUnitSphere*(large?1.1f:3.5f);
        fallen.Enqueue(obj);
    }
    void Collapse(Section s,Vector3 impulse)
    {
        if(!s.obj.activeSelf) return;
        s.damage=s.capacity;
        s.obj.SetActive(false);
        var mesh=s.filter.sharedMesh;
        if(mesh)
        {
            var cut=new Plane(new Vector3(.38f,1,.22f).normalized,mesh.bounds.center);
            var (bottom,top)=MeshCut.Divide(mesh,cut);
            Loose(s,bottom,impulse+Vector3.down*1.3f,true);
            Loose(s,top,impulse+Vector3.right*1.3f,true);
        }
        foreach(var next in s.above) Collapse(next,impulse*.74f);
    }

    internal void Damage(Section s,Vector3 point,Vector3 direction,Vector3 edge)
    {
        if(!s.obj.activeSelf) return;
        var impulse=direction*2.8f+Vector3.up*1.6f;
        if(++s.damage>=s.capacity) {Collapse(s,impulse);return;}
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
            Loose(s,core,impulse,false);
        }
        else if(core)
        {
            Object.Destroy(core);
            Collapse(s,impulse);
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
                Loose(s,hi,impulse,false);
            }
            else
            {
                if(lo) Object.Destroy(lo);
                if(hi) Object.Destroy(hi);
                Collapse(s,impulse);
            }
        }
        foreach(var item in remain) Object.Destroy(item.mesh);
    }
}

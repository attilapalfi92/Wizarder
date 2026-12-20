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
        internal bool Broken=>damage>=capacity;
        internal List<Seam> rocks;
        internal float wear;
        internal float kgPerMetre;
        internal SpellLoad.Material material;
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
    internal int Revision {get;private set;}
    internal int Count=>sections.Count;
    internal Section Register(GameObject obj,int strength,Section support=null,SpellLoad.Material? material=null)
    {
        var filter=obj.GetComponent<MeshFilter>();
        var collider=obj.GetComponent<MeshCollider>()??obj.AddComponent<MeshCollider>();
        collider.sharedMesh=filter.sharedMesh;
        var surface=material??SpellLoad.Surface(obj.name);
        collider.sharedMaterial=surface switch {
            SpellLoad.Material.Wood=>Debris.Wood,SpellLoad.Material.Iron=>Debris.Iron,_=>Debris.Stone};
        obj.layer=Layer;
        var part=new Section{obj=obj,filter=filter,original=filter.sharedMesh,collider=collider,capacity=strength,material=surface};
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
        rubble.Clear();
        LastLoose=null;
        lastBreak=-1;
        recuts=0;
        ClearFalls();
        while(fallen.Count>0) Recycle();
    }

    internal void Restore()
    {
        Revision++;
        RestoreBeds();
        foreach(var s in sections.Values)
        {
            if(s.rocks!=null)
                foreach(var rock in s.rocks){rock.loose=false;rock.wear=0;}
            s.struckByTower=false;
            s.wear=0;
            s.missing=0;
            s.queuedDamage=s.cooldown=0;
            if(s.damage==0) continue;
            if(s.filter.sharedMesh!=s.original) Object.Destroy(s.filter.sharedMesh);
            s.filter.sharedMesh=s.original;
            s.collider.sharedMesh=s.original;
            s.obj.SetActive(true);
            if(s.obj.TryGetComponent<LODGroup>(out var lod))lod.ForceLOD(-1);
            s.damage=0;
        }
    }
    void Recycle()
    {
        var obj=fallen.Dequeue();
        if(!obj) return;
        rubble.Remove(obj.GetComponent<Collider>());
        obj.SetActive(false);
        Debris.ReleaseMesh(obj,obj.GetComponent<MeshFilter>().sharedMesh);
        Object.Destroy(obj);
    }

    internal bool Resolve(Collider col,out Section section)=>sections.TryGetValue(col,out section);

    internal void Wear(Section s,Vector3 point,Vector3 direction,Vector3 edge,SpellLoad load)
    {
        if(!s.obj.activeInHierarchy)return;
        if(s.rocks!=null){SplitBed(s,point,direction,edge,load.Against(s.material),load.Push);return;}
        float resistance=s.material switch {
            SpellLoad.Material.Wood=>49,SpellLoad.Material.Iron=>106,
            SpellLoad.Material.Rock=>152,SpellLoad.Material.Glass=>24,
            SpellLoad.Material.Leaves=>8,_=>96};
        s.wear+=load.Against(s.material);
        int units=Mathf.FloorToInt(s.wear/resistance);
        if(units==0)return;
        s.wear-=units*resistance;
        Damage(s,point,direction,edge,units,load.Push);
    }

    internal bool Score(RaycastHit hit,Vector3 dir,Vector3 edge,SpellLoad? load=null)
    {
        if(!sections.TryGetValue(hit.collider,out var s))return false;
        if(load is SpellLoad packet)Wear(s,hit.point,dir,edge,packet);
        else Damage(s,hit.point,dir,edge);
        return true;
    }
    internal bool Sweep(Vector3 origin,Vector3 forward,Vector3 right,float near,float far,
                        HashSet<Collider> touched,out Vector3 contact,SpellLoad? load=null)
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
            if(load is SpellLoad packet)Wear(section,hit.point,forward,right,packet);
            else Damage(section,hit.point,forward,right);
        }
        return any;
    }

    void Loose(Section s,Mesh mesh,Vector3 point,Vector3 wave,bool large,Rigidbody parent=null,float mass=0)
    {
        if(!mesh) return;
        while(fallen.Count>=38) Recycle();
        var obj=new GameObject("Fallen "+s.obj.name);
        var t=parent?parent.transform:s.obj.transform;
        obj.transform.SetPositionAndRotation(t.position,t.rotation);
        obj.transform.localScale=t.lossyScale;
        // A cup or clapper can be nested beneath the failed stand itself.
        // Keep its shards outside any disabled bearing, inside the region.
        var branch=t.parent;
        for(var ancestor=branch;ancestor;ancestor=ancestor.parent)
            if(ancestor.TryGetComponent<StructureContact>(out _))branch=ancestor.parent;
        obj.transform.SetParent(branch,true);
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
        hull.sharedMaterial=s.collider.sharedMaterial;
        // A whole storey encloses empty rooms. A local breakout is
        // mostly solid. Only the struck section receives a direct impulse.
        float fill=large?.21f:.62f;
        float density=s.material switch {SpellLoad.Material.Wood=>540,SpellLoad.Material.Iron=>780,_=>Debris.StoneDensity};
        if(mass<=0)mass=s.kgPerMetre>0
            ?s.kgPerMetre*Vector3.Scale(mesh.bounds.size,obj.transform.lossyScale).magnitude
            :Debris.Volume(mesh.bounds.size,obj.transform)*density*fill;
        var body=Debris.Body(hull,mass);
        Debris.Inherit(body,parent);
        if(hull is BoxCollider)body.collisionDetectionMode=CollisionDetectionMode.Discrete;
        Debris.Strike(body,hull.ClosestPoint(point),wave);
        Track(hull,s,parent?1:0);
        fallen.Enqueue(obj);
    }
    void Collapse(Section s,Vector3 point,Vector3 wave)
    {
        if(!s.obj.activeSelf) return;
        Revision++;
        s.damage=s.capacity;
        s.obj.SetActive(false);
        var mesh=s.filter.sharedMesh;
        if(mesh)
        {
            // A failed bearing course crushes into rubble, leaving a real
            // gap. Unsupported sections above it shear and fall under gravity.
            var b=mesh.bounds;
            if(s.kgPerMetre<=0)BurstDust(point,wave,Debris.Volume(b.size,s.obj.transform)*410);
            if(s.kgPerMetre>0)
            {
                // A hanging standard or sagging line encloses mostly air.
                // Cut across the fibres and preserve their full lengths.
                var axis=b.size.y>b.size.x && b.size.y>b.size.z?Vector3.up:
                    b.size.z>b.size.x?Vector3.forward:Vector3.right;
                var p=b.ClosestPoint(s.obj.transform.InverseTransformPoint(point));
                var plane=new Plane(axis,Vector3.Lerp(b.center,p,.58f));
                var (first,second)=MeshCut.Divide(mesh,plane);
                Loose(s,first,point,wave,true);
                Loose(s,second,point,wave,true);
            }
            else if(wave.sqrMagnitude>0 && b.size.y>1.2f)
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

    internal void Damage(Section s,Vector3 point,Vector3 direction,Vector3 edge,int amount=1,float force=1)
    {
        if(!s.obj.activeSelf) return;
        Revision++;
        if(s.rocks!=null){SplitBed(s,point,direction,edge,amount*161,force);return;}
        if(s.obj.TryGetComponent<LODGroup>(out var lod))lod.ForceLOD(0);
        var wave=direction*(5.2f*force);
        s.damage+=amount;
        if(s.cells!=null){DamageTower(s,point,wave,amount);return;}
        if(s.damage>=s.capacity) {Collapse(s,point,wave);return;}
        var t=s.obj.transform;
        bool slash=edge.sqrMagnitude>.1f;
        if(!slash) edge=Vector3.right;
        var normal=slash?Vector3.Cross(direction,edge).normalized:Vector3.up;
        var depth=slash?direction:Vector3.forward;
        float grow=(1+.16f*s.damage)*Mathf.Clamp(.74f+.26f*force,.8f,1.35f);
        float width=Vector3.Scale(s.original.bounds.size,t.lossyScale).magnitude;
        grow=Mathf.Min(grow,Mathf.Max(.17f,width*.192f));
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

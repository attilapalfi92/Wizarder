using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Each storey, arcade bay or facade is a separate load-bearing section.
// Intact meshes stay shared. A hit excises a local volume from only the struck section.
internal sealed partial class Structures
{
    readonly Breakables owner;
    internal SnowbellChime refugeBell,studyBell;
    internal Structures(Breakables owner){this.owner=owner;}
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
        internal TimberFall timber;
        internal bool heartwood,singleRock;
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
        // These are independent targets, but their living wood overlaps
        // where the roots, stem and crown join.
        part.heartwood=surface==SpellLoad.Material.Wood && obj.name is
            HeartwoodBarrow.Root or HeartwoodBarrow.Stump or HeartwoodBarrow.Stem or HeartwoodBarrow.Bough;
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
        UpdateClearance(reset:true);
        ClearContacts();
        RestoreLamps();
        RewindTrees();
        rubble.Clear();
        awaiting.Clear();
        LastLoose=null;
        lastBreak=-1;
        recuts=0;
        ClearFalls();
        while(felledTimber.Count>0)ReleaseDebris(felledTimber.Dequeue());
        while(fallen.Count>0) Recycle();
    }

    internal void Restore()
    {
        Revision++;
        legCuts.Clear();
        splitBases.Clear();
        foreach(var load in sharedLoads.Values)load.Reset();
        RestoreBeds();
        if(refugeBell)refugeBell.Still();
        if(studyBell)studyBell.Still();
        foreach(var s in sections.Values)
        {
            if(s.rocks!=null)
                foreach(var rock in s.rocks){rock.loose=false;rock.wear=0;rock.replacement=null;}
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
    void Recycle()=>ReleaseDebris(fallen.Dequeue());
    void ReleaseDebris(GameObject obj)
    {
        if(!obj) return;
        bool timber=timberBodies.Remove(obj,out var branch);
        rubble.Remove(timber?branch:obj.GetComponent<Collider>());
        owner.RetireWear(obj);
        obj.SetActive(false);
        // A felled timber borrows the exact standing mesh until reset.
        if(!timber)Debris.ReleaseMesh(obj,obj.GetComponent<MeshFilter>().sharedMesh);
        Object.Destroy(obj);
    }

    internal bool Resolve(Collider col,out Section section)=>sections.TryGetValue(col,out section);

    internal void Wear(Section s,Vector3 point,Vector3 direction,Vector3 edge,SpellLoad load,Seam struck=null)
    {
        if(!s.obj.activeInHierarchy)return;
        // Direct casts, travelling waves and the blade all leave the
        // same local mark and chips, even when the course stays intact.
        owner.Stress(point,direction,s.material,load,s.obj);
        if(s.material==SpellLoad.Material.Iron)
        {
            var bell=owner.hunt.Reviewing?studyBell:refugeBell;
            if(bell)bell.Hit(s,owner.reactions?.audio,load);
        }
        if(s.rocks!=null)
        {
            SplitBed(s,point,direction,edge,load.Against(s.material),load.Push,struck);
            return;
        }
        float resistance=s.material switch {
            SpellLoad.Material.Wood=>49,SpellLoad.Material.Iron=>106,
            SpellLoad.Material.Rock=>s.singleRock && s.damage==0?SeamCost(s.original.bounds.size.y):152,
            SpellLoad.Material.Glass=>24,
            SpellLoad.Material.Leaves=>8,SpellLoad.Material.Ice=>78,_=>96};
        s.wear+=load.Against(s.material);
        int units=Mathf.FloorToInt(s.wear/resistance);
        if(units==0)return;
        s.wear-=units*resistance;
        Damage(s,point,direction,edge,units,load.Push,thaw:s.material==SpellLoad.Material.Ice && load.Thaws);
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

    void Loose(Section s,Mesh mesh,Vector3 point,Vector3 wave,bool large,Rigidbody parent=null,float mass=0,
        bool punched=false,float inheritedClearance=0)
    {
        if(!mesh) return;
        using var fragmentSample=FieldAllocations.In(FieldAllocations.Area.Fragment);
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
        var source=t.GetComponent<MeshRenderer>();
        var surface=obj.AddComponent<MeshRenderer>();
        surface.sharedMaterial=source.sharedMaterial;
        owner.CarryWear(source,surface,mesh.bounds);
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
        else hull=Debris.Hull(obj,mesh,large,clearance:punched?.167f:0);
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
        if(punched && wave.sqrMagnitude>.01f)
        {
            // On breakthrough the accumulated pressure must carry a thin
            // panel past its sill, even if the final spell was a weak bolt.
            // A deep excavation or an oblique cut can still trap rubble.
            var n=wave.normalized;
            var d=Quaternion.Inverse(body.rotation)*n;
            var size=Vector3.Scale(mesh.bounds.size,t.lossyScale);
            float depth=Mathf.Abs(d.x*size.x)+Mathf.Abs(d.y*size.y)+Mathf.Abs(d.z*size.z);
            if(depth<=1.22f)
            {
                float slide=Mathf.Sqrt(2*Physics.gravity.magnitude*.64f*(depth+.08f));
                float needed=slide+1.15f-Vector3.Dot(body.linearVelocity,n);
                if(needed>0)body.linearVelocity+=n*needed;
                if(s.obj.activeInHierarchy)ClearSill(s.collider,hull,n,depth);
            }
        }
        CoolGlass(s,mesh);
        Track(hull,s,parent?1:0,punched,large,inheritedClearance);
        fallen.Enqueue(obj);
    }
    void Collapse(Section s,Vector3 point,Vector3 wave,bool rootReleased=false,bool thaw=false)
    {
        if(!s.obj.activeSelf) return;
        if(!rootReleased && s.timber && Fell(s,point,wave))return;
        if(splitBases.Count!=0)splitBases.Remove(s);
        if(s.obj.name=="Planting bed")owner.ScatterPlants(s);
        Revision++;
        s.damage=s.capacity;
        s.obj.SetActive(false);
        var mesh=s.filter.sharedMesh;
        if(mesh && !(thaw && Thaw(s,mesh,point,wave)))
        {
            // A failed bearing course crushes into rubble, leaving a real
            // gap. Unsupported sections above it shear and fall under gravity.
            var b=mesh.bounds;
            var raw=fracture.Core(mesh,s.obj.transform.InverseTransformPoint(point),s);
            if(s.kgPerMetre<=0)BurstDust(point,wave,Debris.Volume(b.size,s.obj.transform)*410);
            if(s.kgPerMetre>0)
            {
                // A hanging standard or sagging line encloses mostly air.
                // Cut across the fibres and preserve their full lengths.
                var axis=b.size.y>b.size.x && b.size.y>b.size.z?Vector3.up:
                    b.size.z>b.size.x?Vector3.forward:Vector3.right;
                var p=b.ClosestPoint(s.obj.transform.InverseTransformPoint(point));
                var plane=new Plane(axis,Vector3.Lerp(b.center,p,.58f));
                var (first,second)=MeshCut.Divide(mesh,plane,cutColor:raw);
                Loose(s,first,point,wave,true);
                Loose(s,second,point,wave,true);
            }
            else if(wave.sqrMagnitude>0 && b.size.y>1.2f &&
                s.material is SpellLoad.Material.Stone or SpellLoad.Material.Rock)
            {
                CrushCourse(s,mesh,point,wave,raw);
            }
            else
            {
                // Keep both real halves of timber, ice, iron and glass.
                // A pitched roof or a sloping rafter has no stone footing.
                var cut=new Plane(new Vector3(1,.55f,.16f).normalized,b.center);
                var (bottom,top)=MeshCut.Divide(mesh,cut,cutColor:raw);
                Loose(s,bottom,point,wave,true);
                Loose(s,top,point,wave,true);
            }
        }
        DropLoads(s,point);
    }

    internal void Damage(Section s,Vector3 point,Vector3 direction,Vector3 edge,int amount=1,float force=1,bool thaw=false)
    {
        if(!s.obj.activeSelf) return;
        Revision++;
        if(s.rocks!=null){SplitBed(s,point,direction,edge,amount*161,force);return;}
        if(s.obj.TryGetComponent<LODGroup>(out var lod))lod.ForceLOD(0);
        var wave=direction*(5.2f*force);
        s.damage+=amount;
        if(s.cells!=null){DamageTower(s,point,wave,amount);return;}
        if(s.damage>=s.capacity) {Collapse(s,point,wave,thaw:thaw);return;}
        var t=s.obj.transform;
        bool slash=edge.sqrMagnitude>.1f;
        var depth=direction.sqrMagnitude>.01f?direction.normalized:Vector3.forward;
        float grow=(1+.16f*s.damage)*Mathf.Clamp(.74f+.26f*force,.8f,1.35f);
        float width=Vector3.Scale(s.original.bounds.size,t.lossyScale).magnitude;
        grow=Mathf.Min(grow,Mathf.Max(.17f,width*.192f));
        Mesh source=s.filter.sharedMesh;
        var timing=TraceTimber && s.heartwood?System.Diagnostics.Stopwatch.StartNew():null;
        float stamp=Mathf.Max(.001f,Time.time);
        var raw=fracture.Core(source,t.InverseTransformPoint(point),s);
        int faces=0;
        void Clip(Plane plane)=>lampPlanes[faces++]=plane;
        void Face(Vector3 axis,float radius)=>Clip(new Plane(t.localToWorldMatrix.transpose.MultiplyVector(axis),
            t.InverseTransformPoint(point+axis*(radius*grow))));
        if(slash)
        {
            var normal=Vector3.Cross(depth,edge).normalized;
            Face(normal,.24f); Face(-normal,.2f);
            Face(edge,1.84f); Face(-edge,1.84f);
        }
        else
        {
            fracture.Trace(point,depth,grow);
            for(int i=0;i<8;i++)Clip(fracture.LocalPlane(i,t));
        }
        Face(depth,1.48f); Face(-depth,1.19f);
        double preparation=timing?.Elapsed.TotalMilliseconds??0;
        var (core,mesh)=MeshCut.Excise(source,lampPlanes,faces,stamp,raw);
        double clipped=timing?.Elapsed.TotalMilliseconds??0;
        if(core && mesh)
        {
            CutLamps(s,faces);
            if(!slash && s.material is SpellLoad.Material.Stone or SpellLoad.Material.Rock or SpellLoad.Material.Ice)
            {
                var lip=fracture.Chips(core,t,grow,stamp,raw);
                if(lip)
                {
                    using var rimSample=FieldAllocations.In(FieldAllocations.Area.RimCombine);
                    var body=mesh;
                    mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                    mesh.CombineMeshes(new[]{new CombineInstance{mesh=body},new CombineInstance{mesh=lip}},true,false);
                    Object.Destroy(lip);
                    Object.Destroy(body);
                }
            }
            if(DropBearing(s,source,mesh,core,point,wave,raw))return;
            s.filter.sharedMesh=mesh;
            double bound=timing?.Elapsed.TotalMilliseconds??0;
            using(FieldAllocations.In(FieldAllocations.Area.StoneCollider))s.collider.sharedMesh=mesh;
            if(timing!=null)
                Debug.Log($"Wood cut {s.obj.name} {s.damage}/{s.capacity}, vertices {source.vertexCount} to "+
                    $"{mesh.vertexCount}, plug {core.vertexCount}, cut and collision {timing.Elapsed.TotalMilliseconds:F2} ms, "+
                    $"prep {preparation:F2}, geometry {clipped-preparation:F2}, bind {bound-clipped:F2}, "+
                    $"collider {timing.Elapsed.TotalMilliseconds-bound:F2}");
            if(source!=s.original) Object.Destroy(source);
            if(thaw && Thaw(s,core,point,wave))Object.Destroy(core);
            else if(!Splinter(s,core,point,wave,raw,stamp))
            {
                Loose(s,core,point,wave,false,punched:true);
                if(legCuts.ContainsKey(s))FreePlug(s,core,point,wave,grow*1.48f,out _);
            }
        }
        else if(core)
        {
            Object.Destroy(core);
            Collapse(s,point,wave,thaw:thaw);
        }
        else
        {
            // An impact inside a previous cavity must still dislodge visible material.
            var divide=new Plane(Vector3.up,source.bounds.center+Vector3.up*source.bounds.extents.y*.65f);
            var (lo,hi)=MeshCut.Divide(source,divide,cutColor:raw);
            if(lo && hi)
            {
                lampPlanes[0]=divide.flipped;
                CutLamps(s,1);
                s.filter.sharedMesh=lo;
                s.collider.sharedMesh=lo;
                if(source!=s.original) Object.Destroy(source);
                if(thaw && Thaw(s,hi,point,wave))Object.Destroy(hi);
                else Loose(s,hi,point,wave,false);
            }
            else
            {
                if(lo) Object.Destroy(lo);
                if(hi) Object.Destroy(hi);
                Collapse(s,point,wave,thaw:thaw);
            }
        }
    }
}

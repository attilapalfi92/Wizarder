using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

internal sealed partial class Breakables
{
    public readonly Hunt hunt=new();
    internal Reactions reactions;
    internal Paving paving;
    internal List<Stone> monuments;
    internal System.Func<Vector3,float,float,Marches.SoilCut> onEarthImpact;
    internal event System.Action BeforeReset;
    // Contact location and audible radius, in metres.
    internal event System.Action<Vector3,float> Disturbed;
    public readonly Structures buildings;
    public Breakables()
    {
        buildings=new Structures(this);
        Disturbed+=hunt.HearImpact;
    }
    public const float Reach=30, HalfWidth=1.9f;
    internal sealed class Part
    {
        public GameObject obj;
        public Mesh mesh;
        public Collider shape;
        public float mass;
        internal float wear;
        internal SpellLoad.Material material;
        public Rigidbody body;
        public Part support;
        public int light;
        public int cuts;
        public bool original;
        // Original scenery, gallery copies and the Archive share immutable
        // geometry. Only a piece produced by a mesh cut owns its vertices.
        internal bool ownsMesh;
        public bool tree;
        public bool hasCanopy;
        public float ashSize;
        public GameObject leaves;
        public Collider crown;
    }
    readonly List<Part> parts=new();
    readonly List<Part> originals=new();
    // Constructed once, between clearing a field and restoring it. Keep
    // these originals out of campaign spell queries and debris accounting.
    readonly List<Part> exhibits=new();
    int exhibitCount;
    StudyLamp yardLantern;
    // Only the glass of each sample receives this override. A lamp on a
    // turntable or in the yard never consumes a campaign lighting channel.
    internal sealed class StudyLamp
    {
        readonly Renderer glass;
        readonly MaterialPropertyBlock block=new();
        readonly Vector4[] lights;
        readonly bool gas;
        internal StudyLamp(Renderer glass)
        {
            this.glass=glass;
            gas=glass.name=="Gaslight";
            lights=new Vector4[gas?4:3];
            Track();
        }
        internal void Track()
        {
            if(!glass || !glass.gameObject.activeInHierarchy)return;
            Vector3 p=glass.transform.TransformPoint(Vector3.up*(gas?3f:.18f));
            if(((Vector3)lights[0]-p).sqrMagnitude<.000001f)return;
            lights[0]=new(p.x,p.y,p.z,.92f);
            block.SetVectorArray(gas?"_Gas":"_Lanterns",lights);
            glass.SetPropertyBlock(block);
        }
    }
    internal IReadOnlyList<Part> Originals=>originals;
    readonly Dictionary<Mesh,Mesh> reusableHulls=new();
    readonly List<(Part part,Vector3 position,Quaternion rotation)> looseProps=new();
    readonly (Transform lamp,Vector3 offset)[] movingLights=new (Transform,Vector3)[3];
    readonly Vector4[] gas=(Vector4[])Masonry.Lamps.Clone();
    readonly Vector4[] lanterns=new Vector4[3];
    readonly Vector4[] initialLanterns=new Vector4[3];
    Mesh trunk,canopy;
    MeshCut.TreeSlices treeSlices;
    internal Transform observer;
    const float CrownHeight=5.7f;
    public Part Find(string name)=>parts.Find(p=>p.obj.name==name);

    public Part Add(GameObject go,Part support=null,int light=-1,bool original=true,int cuts=0,float ashSize=0,bool exhibit=false,
                    SpellLoad.Material? material=null)
    {
        var mesh=go.GetComponent<MeshFilter>().sharedMesh;
        var b=mesh.bounds;
        var part=new Part{obj=go,mesh=mesh,support=support,light=light,original=original,ownsMesh=!original,
            material=material??SpellLoad.Surface(go.name),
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
                var crown=go.AddComponent<SphereCollider>();
                crown.center=Vector3.up*(6.42f*ashSize);
                crown.radius=2.37f*ashSize;
                part.crown=crown;
            }
        }
        else if(part.tree)
        {
            if(original && !trunk)
            {
                (trunk,canopy)=MeshCut.PartitionTree(mesh,CrownHeight);
                treeSlices=new MeshCut.TreeSlices(trunk,mesh,CrownHeight);
            }
            if(original)
            {
                // A separate child avoids cooking the full portrait mesh.
                // Keep combatants free to walk under low twigs on slopes.
                var forks=new GameObject("High boughs"){layer=go.layer};
                forks.transform.SetParent(go.transform,false);
                var crown=forks.AddComponent<MeshCollider>();
                crown.sharedMesh=treeSlices.crown;
                crown.excludeLayers=(1<<2)|(1<<12);
                part.crown=crown;
            }
            if(original && go.layer==8)
            {
                var silhouette=new GameObject("Winter branches"){layer=8};
                silhouette.transform.SetParent(go.transform,false);
                silhouette.AddComponent<MeshFilter>().sharedMesh=treeSlices.distant;
                var near=go.GetComponent<MeshRenderer>();
                var far=silhouette.AddComponent<MeshRenderer>();
                far.sharedMaterial=near.sharedMaterial;
                far.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var lod=go.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.23f,new Renderer[]{near}),new LOD(.004f,new Renderer[]{far})});
                lod.RecalculateBounds();
            }
            // Only the trunk blocks walking. A canopy-sized collider would
            // throw the player across the court on the first falling branch.
            if(!original && b.min.y>CrownHeight)
            {
                // A shattered crown no longer has a central trunk. Keep
                // contact near the forks, inside the outermost twigs.
                b.size=Vector3.Scale(b.size,new Vector3(.42f,.81f,.42f));
            }
            else
            {
                b.center=new Vector3(0,b.center.y,0);
                b.size=new Vector3(1.12f,b.size.y,1.12f);
            }
        }
        var (surface,density)=Debris.Profile(go.name);
        if(material.HasValue && material!=SpellLoad.Surface(go.name))
            (surface,density)=material switch {
                SpellLoad.Material.Wood=>(Debris.Wood,330f),
                SpellLoad.Material.Iron=>(Debris.Iron,470f),
                SpellLoad.Material.Glass=>(Debris.Iron,110f),
                SpellLoad.Material.Leaves=>(Debris.Wood,5f),
                _=>(Debris.Stone,1550f)};
        part.mass=Mathf.Max(.04f,Debris.Volume(b.size,go.transform)*density);
        if(part.crown) part.crown.sharedMaterial=surface;
        bool movable=original && go.name is ("Barrel" or "Cask" or "Pail" or "Coffer" or "Ladder" or "Log" or "Lantern");
        if((!original || movable) && !part.tree && Mathf.Min(b.size.x,b.size.y,b.size.z)>.015f)
        {
            // A tilted cut leaves two intersecting boxes. Let the actual
            // cut faces support each other without an artificial separation kick.
            part.shape=Debris.Hull(go,mesh,cache:movable?reusableHulls:null);
        }
        else
        {
            var box=go.AddComponent<BoxCollider>();
            box.center=b.center;
            box.size=Vector3.Max(b.size,Vector3.one*.025f);
            part.shape=box;
        }
        part.shape.sharedMaterial=surface;
        byShape.Add(part.shape,part);
        if(part.crown)byShape.Add(part.crown,part);
        if(movable)
        {
            // Rest on the actual surface. A lantern can slide off a
            // barrel before either object has been cut.
            part.support=null;
            part.body=Debris.Body(part.shape,part.mass);
        }
        if(exhibit)
        {
            exhibits.Add(part);
            if(go.name=="Lantern")yardLantern=new StudyLamp(go.GetComponent<MeshRenderer>());
            if(go.name=="Gaslight")new StudyLamp(go.GetComponent<MeshRenderer>());
            if(part.body)looseProps.Add((part,go.transform.position,go.transform.rotation));
            return part;
        }
        if(original) originals.Add(part);
        parts.Add(part);
        return part;
    }

    // Capture the final pose after level placement, including leaning ladders.
    internal void RememberLayout()
    {
        boughs.Index(originals);
        foreach(var p in originals)
        {
            if(!p.body)continue;
            var t=p.obj.transform;
            looseProps.Add((p,t.position,t.rotation));
            if(p.light>=4)movingLights[p.light-4]=(t,t.InverseTransformPoint(initialLanterns[p.light-4]));
        }
    }

    internal void TrackLanterns()
    {
        if(exhibitCount>0)yardLantern?.Track();
        bool changed=false;
        for(int i=0;i<movingLights.Length;i++)
        {
            var (lamp,offset)=movingLights[i];
            if(!lamp || !lamp.gameObject.activeSelf)continue;
            Vector3 current=lamp.TransformPoint(offset);
            if((current-(Vector3)lanterns[i]).sqrMagnitude<.000001f)continue;
            lanterns[i]=current;
            changed=true;
        }
        if(changed)Shader.SetGlobalVectorArray("_Lanterns",lanterns);
    }

    public void SetLights(Vector4[] lights)
    {
        lights.CopyTo(initialLanterns,0);
        ClearDebris();
        Restore();
    }
    internal void ClearDebris()
    {
        // New exhibits can borrow their source pose during this frame,
        // before the original bodies and colliders are reactivated.
        BeforeReset?.Invoke();
        ResetImpacts();
        buildings.ClearDebris();
        foreach(var p in parts) if(!p.original) Delete(p);
        parts.Clear();
    }
    internal void Restore()
    {
        buildings.Restore();
        Marches.daylight?.Restore();
        // Survey patrol floors after the original decks are back. Clearing
        // rubble is a separate frame and still has gaps in the galleries.
        Physics.SyncTransforms();
        hunt.Reset();
        foreach(var p in originals)
        {
            p.wear=0;
            if(!p.obj.activeSelf)p.obj.SetActive(true);
            parts.Add(p);
        }
        exhibitCount=0;
        boughs.IndexYard(exhibits);
        foreach(var p in exhibits)
        {
            p.wear=0;
            if(!p.obj.transform.parent.gameObject.activeInHierarchy)continue;
            p.obj.SetActive(true);
            parts.Add(p);
            exhibitCount++;
        }
        foreach(var (part,position,rotation) in looseProps)
        {
            if(!part.obj.activeInHierarchy)continue;
            var body=part.body;
            body.transform.SetPositionAndRotation(position,rotation);
            body.position=position;
            body.rotation=rotation;
            body.linearVelocity=Vector3.zero;
            body.angularVelocity=Vector3.zero;
            body.Sleep();
        }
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
    readonly Dictionary<Collider,Part> byShape=new();
    void Delete(Part p)
    {
        if(p.original && p.tree)Marches.daylight?.Fell(p);
        p.obj.SetActive(false);
        if(p.original) return;
        RetireWear(p.obj);
        byShape.Remove(p.shape);
        if(p.crown)byShape.Remove(p.crown);
        Debris.ReleaseMesh(p.obj,p.mesh,p.ownsMesh);
        Object.Destroy(p.obj);
    }
    internal System.Action<Rigidbody> onLaunch;
    void Launch(Part piece,Rigidbody parent,Vector3 point,Vector3 wave,bool tip=false)
    {
        var body=piece.body=Debris.Body(piece.shape,piece.mass);
        if(piece.crown is BoxCollider crown)
        {
            // The canopy catches the ground but is mostly air. Keep the
            // centre and inertia closer to those of the tapering trunk.
            var box=(BoxCollider)piece.shape;
            float bottom=box.center.y-box.size.y*.5f;
            float length=crown.center.y+crown.size.y*.5f-bottom;
            float h=length*body.transform.lossyScale.y;
            float r=crown.size.x*.5f*body.transform.lossyScale.x;
            body.centerOfMass=Vector3.up*((bottom+length*.42f)*body.transform.lossyScale.y);
            body.angularDamping=.54f;
            body.inertiaTensorRotation=Quaternion.identity;
            body.inertiaTensor=piece.mass*new Vector3(h*h/12,r*r*.12f,h*h/12);
        }
        Debris.Inherit(body,parent);
        if(tip)
        {
            // Start rotating around the cut edge, then let the stump, gravity
            // and neighbouring trees determine where the trunk comes to rest.
            var along=Vector3.ProjectOnPlane(wave,Vector3.up);
            if(along.sqrMagnitude<.01f)along=Vector3.ProjectOnPlane(body.worldCenterOfMass-point,Vector3.up);
            var box=(BoxCollider)piece.shape;
            float radius=box.size.x*.5f*body.transform.lossyScale.x;
            var pivot=body.transform.TransformPoint(box.center-Vector3.up*(box.size.y*.5f))+along.normalized*radius;
            var lever=body.worldCenterOfMass-pivot;
            float speed=Mathf.Min(Debris.Transfer(body,along).magnitude*.44f,2.1f);
            var spin=Vector3.Cross(Vector3.up,along.normalized)*Mathf.Min(1.65f,speed/Mathf.Max(.2f,lever.y));
            body.angularVelocity=spin;
            body.linearVelocity=Vector3.Cross(spin,lever);
        }
        else Debris.Strike(body,point,wave);
        onLaunch?.Invoke(body);
    }
    Part Fragment(Part source,Mesh mesh)
    {
        var original=source.obj.transform;
        var go=new GameObject(source.obj.name){layer=source.obj.layer};
        go.transform.SetPositionAndRotation(original.position,original.rotation);
        go.transform.localScale=original.lossyScale;
        go.transform.SetParent(original.parent,true);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var parent=source.obj.GetComponent<MeshRenderer>();
        var face=go.AddComponent<MeshRenderer>();
        face.sharedMaterial=parent.sharedMaterial;
        CarryWear(parent,face,mesh.bounds);
        return Add(go,null,-1,false,source.cuts+1,source.ashSize,material:source.material);
    }
    // Replace a rooted object without duplicating its unmodified mesh.
    // A previously severed stump transfers its own generated mesh. Its old
    // collider proxy is still disposed when the previous object is retired.
    Part LiftWhole(Part source)
    {
        var piece=Fragment(source,source.mesh);
        piece.ownsMesh=source.ownsMesh;
        source.ownsMesh=false;
        return piece;
    }

    // The standing canopy is a broad spell target. After the cut only
    // the branch forks bear weight. Flat contact patches arrest rolling.
    void Branches(Part piece,Vector3 center,float radius)
    {
        var crown=piece.obj.AddComponent<BoxCollider>();
        crown.center=center;
        crown.size=new Vector3(1.74f,1.36f,1.62f)*radius;
        crown.sharedMaterial=Debris.Wood;
        piece.crown=crown;
        byShape.Add(crown,piece);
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
        var box=(BoxCollider)piece.shape;
        box.center=new Vector3(0,bounds.center.y,0);
        box.size=new Vector3(1.12f,bounds.size.y,1.12f);
        Branches(piece,canopy.bounds.center,Mathf.Min(canopy.bounds.extents.x,canopy.bounds.extents.z)*.34f);
        piece.mass=Debris.Volume(box.size,go.transform)*330;
    }

    (Mesh lower,Mesh upper) Cut(Part part,Plane plane,out bool carryCrown)
    {
        bool level=plane.normal.y>.999999f && Mathf.Abs(plane.normal.x)+Mathf.Abs(plane.normal.z)<.00001f;
        carryCrown=part.tree && part.ashSize==0 && (!part.ownsMesh || part.hasCanopy && level) &&
            plane.normal.y>.65f && plane.GetDistanceToPoint(Vector3.up*CrownHeight)>0;
        if(carryCrown)
        {
            // An uprooted tree still has the exact standing tree geometry.
            // Crosscutting a fallen log transforms the axis back to local Y.
            if(part.hasCanopy)return MeshCut.Divide(part.mesh,plane);
            return level?treeSlices.Cut(new Plane(Vector3.up,plane.distance)):MeshCut.Divide(trunk,plane);
        }
        if(!part.hasCanopy) return MeshCut.Divide(part.mesh,plane);
        // The first blow broke the last fork. On a second high blow the
        // smaller limbs splinter away and the large branches split at the
        // actual contact. The same welded forks already catch aimed spells.
        if(level && part.mesh.bounds.min.y>CrownHeight-.2f)
            return MeshCut.Divide(treeSlices.crown,plane);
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
            if(!tree.tree || !tree.original || (target!=tree.shape && target!=tree.crown))continue;
            Strike(point,direction,Vector3.right,point.y,direction*5,
                new List<Part>{tree},blast:true,direct:true);
            return;
        }
    }

    public void Blast(Vector3 center,Vector3 direction=default)
    {
        Strike(center,direction,Vector3.right,center.y,Vector3.up*3,blast:true);
    }

    // Discard the farthest settled loose piece, keeping fixed stumps and supports.
    // A pending wave may still have the retired item in its snapshot.
    bool MakeRoom(Part target,Vector3 origin)
    {
        if(parts.Count-originals.Count-exhibitCount<100)return true;
        var eye=observer?observer.position:origin;
        float best=0;
        Part old=null;
        foreach(var p in parts)
        {
            if(p==target || p.original || !p.body || p.body.isKinematic)continue;
            float distance=(p.body.worldCenterOfMass-eye).sqrMagnitude;
            if(distance<12*12 || !p.body.IsSleeping() && distance<55*55)continue;
            float score=distance*(p.body.IsSleeping()?4:1);
            if(score>best){old=p;best=score;}
        }
        if(old==null)return false;
        Delete(old);parts.Remove(old);
        return true;
    }

    public int Strike(Vector3 origin,Vector3 forward,Vector3 right,float height,Vector3 impulse,List<Part> pending=null,float distance=Reach,bool blast=false,Vector3? sliceNormal=null,bool direct=false,SpellLoad? load=null)
    {
        int hits=0;
        var snapshot=pending ?? Targets();
        HashSet<Part> removed=null;
        for(int index=snapshot.Count-1;index>=0;index--)
        {
            var part=snapshot[index];
            if(!part.obj || !part.obj.activeInHierarchy) {snapshot.RemoveAt(index); continue;}
            var b=part.shape.bounds;
            float depth=Vector3.Dot(b.center-origin,forward);
            float Support(Vector3 axis)=>Mathf.Abs(axis.x)*b.extents.x+Mathf.Abs(axis.y)*b.extents.y+Mathf.Abs(axis.z)*b.extents.z;
            if(!blast && depth-Support(forward)>distance) continue;
            snapshot.RemoveAt(index);
            var wave=impulse;
            var normal=Vector3.up;
            var point=Vector3.up*height;
            if(blast)
            {
                if(!direct && b.SqrDistance(origin)>7.84f && (!part.crown || part.crown.bounds.SqrDistance(origin)>7.84f))continue;
                var away=(b.center-origin).normalized;
                if(!direct)
                {
                    float range=b.SqrDistance(origin);
                    if(part.crown)range=Mathf.Min(range,part.crown.bounds.SqrDistance(origin));
                    wave=(away*3.2f+forward*4.6f)*(1-Mathf.Sqrt(range)*.25f);
                }
                point=b.center;
                if(part.tree)
                {
                    if(part.original)
                    {
                        float limit=(part.ashSize>0?2.42f*part.ashSize:CrownHeight-.1f)*part.obj.transform.lossyScale.y;
                        point.y=Mathf.Clamp(origin.y,b.min.y+.46f,part.obj.transform.position.y+limit);
                    }
                    else
                    {
                        // Crosscut a fallen trunk perpendicular to its axis.
                        // Picking a world Y here would split a horizontal
                        // log lengthwise and leave overlapping trunk boxes.
                        var axis=part.obj.transform;
                        normal=axis.up;
                        var stem=part.mesh.bounds;
                        float margin=Mathf.Min(.173f,stem.extents.y*.37f);
                        float top=stem.max.y-margin;
                        if(part.ashSize==0 && (!part.ownsMesh || part.hasCanopy))
                        {
                            // An intact tree struck in the branches breaks
                            // at the same fork whether rooted or tumbling.
                            top=part.hasCanopy && stem.min.y>CrownHeight-.2f?
                                canopy.bounds.max.y-.2f:Mathf.Min(top,CrownHeight-.1f);
                        }
                        float along=Mathf.Clamp(axis.InverseTransformPoint(origin).y,stem.min.y+margin,top);
                        point=axis.TransformPoint(Vector3.up*along);
                    }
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
            if(part.body && part.body.isKinematic)continue;
            if(load is SpellLoad packet)
            {
                if(!Wear(part,b.ClosestPoint(origin),forward,packet))continue;
                wave*=packet.Push;
            }
            void Remove()
            {
                if(hits==0 || Vector3.Dot(b.center-FirstContact,forward)<0)
                    FirstContact=b.center;
                Extinguish(part.light);
                Delete(part); parts.Remove(part); (removed??=new()).Add(part); hits++;
            }
            // Retire chips too small to divide or too numerous to simulate.
            // Hitting the debris limit must never create an immortal barrier.
            if(part.cuts>=5 || !MakeRoom(part,origin))
            {
                if(direct || load.HasValue)Remove();
                continue;
            }
            var (lo,hi)=Cut(part,plane,out bool carryCrown);
            if(!lo || !hi)
            {
                if(lo) Object.Destroy(lo);
                if(hi) Object.Destroy(hi);
                if(direct)Remove();
                continue;
            }
            var lower=Fragment(part,lo);
            var upper=Fragment(part,hi);
            if(carryCrown) AttachCrown(upper);
            if(part.leaves)
            {
                var child=plane.GetDistanceToPoint(Vector3.up*(6.42f*part.ashSize))>=0?upper:lower;
                child.leaves=Object.Instantiate(part.leaves,child.obj.transform,false);
                Branches(child,Vector3.up*(6.42f*part.ashSize),1.61f*part.ashSize);
            }
            // Conserve the original mass even for hollow and open meshes.
            float fraction=Mathf.Clamp(upper.mass/(upper.mass+lower.mass),.001f,.999f);
            upper.mass=part.mass*fraction;
            lower.mass=part.mass-upper.mass;
            // Apply a branch hit at the point of impact so the detached
            // crown spins away from the strike, even off the trunk axis.
            var contact=blast?(direct && part.tree?origin:part.shape.ClosestPoint(origin)):
                new Plane(normal,point).ClosestPointOnPlane(b.center);
            if(part.body) Launch(lower,part.body,contact,Vector3.zero);
            else lower.support=part.support;
            Launch(upper,part.body,contact,wave,part.tree && !part.body);
            Remove();
        }
        if(hits>0)ReleaseSupports(removed);
        return hits;
    }

    // Release attached carvings, statues and lanterns when their base goes.
    void ReleaseSupports(HashSet<Part> removed)
    {
        for(int i=parts.Count-1;i>=0;i--)
        {
            var p=parts[i];
            if(p.support==null || !removed.Contains(p.support)) continue;
            if(p.original)
            {
                var loose=LiftWhole(p);
                Launch(loose,null,default,Vector3.zero);
                Extinguish(p.light);
                Delete(p); parts.Remove(p);
            }
            else { p.support=null; Launch(p,null,default,Vector3.zero); }
        }
    }
}

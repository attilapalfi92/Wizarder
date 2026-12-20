using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// One fracture pattern per source mesh. Architectural modules share the
// surfaces and UVs of the original model, including windows and roof tiles.
internal sealed partial class Structures
{
    readonly Dictionary<Mesh,Mesh[]> patterns=new();
    readonly Queue<Section> impacts=new();
    int frame;
    internal int SecondaryHits {get;private set;}
    internal int ReleasedBlocks {get;private set;}

    Mesh[] Prepare(Mesh source,bool transient=false)
    {
        if(!transient && patterns.TryGetValue(source,out var shared))return shared;
        var pieces=new List<Mesh>();
        // Longitudinal joints alternate between courses. Split the long,
        // tapered roof horizontally before cutting the wider lower courses.
        void Split(Mesh mesh,int courses,int across,int deep)
        {
            var b=mesh.bounds;
            int count=courses>1?courses:across>1?across:deep;
            if(count<=1)
            {
                pieces.Add(mesh);
                return;
            }
            var axis=courses>1?Vector3.up:across>1?Vector3.right:Vector3.forward;
            float stagger=pieces.Count%2==0?.06f:-.06f;
            var normal=axis+new Vector3(stagger,.073f,-.045f);
            var center=b.min+Vector3.Scale(b.size,Vector3.one*.5f+axis*((count/2)/(float)count-.5f));
            var (low,high)=MeshCut.Divide(mesh,new Plane(normal.normalized,center),-2);
            if(mesh!=source)Object.Destroy(mesh);
            void Continue(Mesh piece,int left)
            {
                if(!piece)return;
                if(courses>1)
                {
                    var size=piece.bounds.size;
                    Split(piece,left,size.x<1.8f?1:across,size.z<1.8f?1:deep);
                }
                else if(across>1)Split(piece,1,left,deep);
                else Split(piece,1,1,left);
            }
            Continue(low,count/2);
            Continue(high,count-count/2);
        }
        int rows=transient?Mathf.Clamp(Mathf.CeilToInt(source.bounds.size.y/4.5f),2,4):
            Mathf.Clamp(Mathf.CeilToInt(source.bounds.size.y/2.55f),2,12);
        Split(source,rows,!transient && rows<=2?3:2,2);
        var result=pieces.ToArray();
        if(!transient)patterns[source]=result;
        return result;
    }

    // Keep the cut, windowed facade for character and spell queries. Heavy
    // rubble bears on the inner masonry instead of solving against every
    // cornice, window bar and triangle along the entire fall.
    const int MasonryLayer=13;
    static float CoreWidth(string name)=>name switch {
        "Tower"=>.53f,"Spire" or Rookery.SpireName=>.45f,
        Rookery.Drum=>.55f,Rookery.LoftName=>.57f,_=>.84f};
    void BearingCore(Section s)
    {
        s.collider.excludeLayers=1<<MasonryLayer;
        var core=new GameObject("Bearing wall"){layer=2}; // Ignore Raycast
        core.transform.SetParent(s.obj.transform,false);
        var bounds=s.original.bounds;
        var box=core.AddComponent<BoxCollider>();
        float width=CoreWidth(s.obj.name);
        box.center=bounds.center;
        box.size=Vector3.Scale(bounds.size,new Vector3(width,.99f,width));
        box.excludeLayers=~(1<<MasonryLayer);
        box.sharedMaterial=Debris.Stone;
        core.AddComponent<StructureContact>().Bind(this,s);
    }

    // Pool both the rendering and physics components. A block references
    // an immutable shared mesh and has no runtime mesh cooking cost.
    sealed class Block
    {
        internal readonly GameObject obj=new("Fallen masonry"){layer=MasonryLayer};
        internal readonly MeshFilter filter;
        internal readonly MeshRenderer renderer;
        internal readonly BoxCollider box;
        internal readonly Rigidbody body;
        internal Block()
        {
            obj.SetActive(false);
            box=obj.AddComponent<BoxCollider>();
            box.sharedMaterial=Debris.Stone;
            filter=obj.AddComponent<MeshFilter>();
            renderer=obj.AddComponent<MeshRenderer>();
            body=obj.AddComponent<Rigidbody>();
            body.angularDamping=.57f;
            body.maxAngularVelocity=5;
            body.maxDepenetrationVelocity=1.35f;
            body.solverIterations=4;
            body.solverVelocityIterations=1;
            body.sleepThreshold=.019f;
        }
    }
    readonly Block[] blocks=new Block[144];
    int cursor;
    float lastRelease=-10;
    internal bool CollapseActive=>falls.Count>0 || Time.time-lastRelease<4;
    MasonryImpact effects;
    internal float ResidualKg {get;private set;}
    internal bool EffectsReady=>effects.Ready;
    internal void SimulateDust(float elapsed)=>effects.Simulate(elapsed);

    internal void Warmup()
    {
        effects=new MasonryImpact();
        for(int i=0;i<blocks.Length;i++)blocks[i]=new Block();
        foreach(var s in sections.Values)
            if(s.original.vertexCount is >=24 and <=320 && s.original.isReadable &&
                s.original.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))
            {
                MeshCut.Prime(s.original);
                break;
            }
    }

    float Release(Section s,int index,Transform pose,Rigidbody parent,Vector3 point,Vector3 wave)
    {
        var cell=s.cells[index];
        s.missing|=1UL<<index;
        var block=blocks[cursor];
        cursor=(cursor+1)%blocks.Length;
        block.obj.SetActive(false);
        owner.RetireWear(block.obj);
        var t=block.obj.transform;
        t.SetPositionAndRotation(pose.position,pose.rotation);
        t.localScale=pose.lossyScale;
        block.filter.sharedMesh=cell;
        var bounds=cell.bounds;
        var shell=pose.GetComponent<MeshRenderer>();
        block.renderer.sharedMaterial=shell.sharedMaterial;
        owner.CarryWear(shell,block.renderer,bounds);
        block.box.center=bounds.center;
        block.box.size=Vector3.Max(Vector3.one*.055f,bounds.size*.86f);
        var body=block.body;
        body.mass=s.mass[index];
        // Only larger stones need to enter the shadow cascades.
        block.renderer.shadowCastingMode=body.mass<2300?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On;
        block.obj.SetActive(true);
        body.position=t.position;
        body.rotation=t.rotation;
        body.linearVelocity=Vector3.zero;
        body.angularVelocity=Vector3.zero;
        Debris.Inherit(body,parent);
        Debris.Strike(body,block.box.ClosestPoint(point),wave);
        Track(block.box,s,0);
        body.WakeUp();
        lastRelease=Time.time;
        ReleasedBlocks++;
        return body.mass;
    }

    static float Density(Section s)=>s.obj.name switch
    {
        "Spire" or Rookery.SpireName=>195, "Belfry"=>380, "Watchtower"=>520,
        Rookery.LoftName=>283, Rookery.Drum=>604, _=>710
    };

    static void Weigh(Section s)
    {
        // The collision core is narrower than the facade. Weigh the
        // actual storey once and distribute that load over its cells.
        var t=s.obj.transform;
        float total=Debris.Volume(s.original.bounds.size,t)*Density(s);
        s.mass=new float[s.cells.Length];
        float sum=0;
        for(int k=0;k<s.cells.Length;k++)
        {
            s.mass[k]=Mathf.Max(.01f,Debris.Volume(s.cells[k].bounds.size,t));
            sum+=s.mass[k];
        }
        for(int k=0;k<s.mass.Length;k++)s.mass[k]*=total/sum;
    }

    internal void Impact(Section s,Vector3 point,Vector3 direction,int damage)
    {
        if(!s.obj.activeSelf || frame<s.cooldown || damage<=s.queuedDamage)return;
        if(s.queuedDamage==0)impacts.Enqueue(s);
        s.queuedDamage=damage;
        s.point=point;
        s.push=direction;
    }

    void DamageTower(Section s,Vector3 point,Vector3 wave,int amount)
    {
        var t=s.obj.transform;
        if(s.damage>=s.capacity)
        {
            Topple(s,point,wave);
            return;
        }
        var local=t.InverseTransformPoint(point);
        for(int j=0;j<amount;j++)
        {
            int nearest=-1;
            float best=float.MaxValue;
            for(int k=0;k<s.cells.Length;k++)
            {
                if((s.missing&(1UL<<k))!=0)continue;
                var b=s.cells[k].bounds;
                float d=b.SqrDistance(local)+.04f*(b.center-local).sqrMagnitude;
                if(d<best){nearest=k;best=d;}
            }
            if(nearest<0)break;
            Release(s,nearest,t,null,point,wave);
        }
        var remain=new List<CombineInstance>(s.cells.Length);
        for(int k=0;k<s.cells.Length;k++)
            if((s.missing&(1UL<<k))==0)remain.Add(new CombineInstance{mesh=s.cells[k]});
        if(remain.Count==0){Topple(s,point,wave);return;}
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.CombineMeshes(remain.ToArray(),true,false);
        if(s.filter.sharedMesh!=s.original)Object.Destroy(s.filter.sharedMesh);
        s.filter.sharedMesh=mesh;
        s.collider.sharedMesh=mesh;
    }

    sealed class Fall
    {
        internal readonly List<(Section section,Transform pose)> floors=new();
        internal Rigidbody body;
        internal StructureContact contact;
        internal HingeJoint hinge;
        internal Vector3 direction;
        internal float slowTime;
        internal Collider struck;
        internal float pressure;
        internal bool sounded;
    }
    readonly List<Fall> falls=new();
    readonly Dictionary<Collider,(Fall fall,Section floor,float wear)> tipping=new();

    // While courses pivot as one body, keep each storey targetable. A
    // second blast can start its breakup in mid-air. Use the ordinary
    // release budget so each course inherits the current pivot velocity.
    bool StrikeFloor(Collider col,Vector3 at,Vector3 dir,SpellLoad load,out SpellLoad.Material material)
    {
        material=SpellLoad.Material.Stone;
        if(tipping.Count==0 || !tipping.TryGetValue(col,out var part))return false;
        material=part.floor.material;
        owner.Score(col.gameObject,at,load,load.Burning && material!=SpellLoad.Material.Glass);
        part.wear+=load.Against(material);
        tipping[col]=part;
        var fall=part.fall;
        Debris.Strike(fall.body,at,dir*load.Push*2.4f);
        if(part.wear>=96 && part.wear>fall.pressure)
        {
            fall.pressure=part.wear;
            fall.struck=col;
            fall.contact.cracked=true;
            fall.contact.point=at;
        }
        return true;
    }
    internal int FallingCount=>falls.Count;
    internal int AwakeBlocks()
    {
        int count=0;
        foreach(var b in blocks)if(b.obj.activeSelf && !b.body.IsSleeping())count++;
        return count;
    }
    internal float Tip=>falls.Count==0?0:Vector3.Angle(Vector3.up,falls[0].body.rotation*Vector3.up);

    void Topple(Section foot,Vector3 point,Vector3 wave)
    {
        var along=Vector3.ProjectOnPlane(wave,Vector3.up);
        if(along.sqrMagnitude<.01f)along=Vector3.ProjectOnPlane(foot.collider.bounds.center-point,Vector3.up);
        if(along.sqrMagnitude<.01f)along=foot.obj.transform.forward;
        along.Normalize();
        var root=new GameObject("Failing tower");
        root.transform.position=foot.obj.transform.TransformPoint(foot.original.bounds.center-
            Vector3.up*foot.original.bounds.extents.y);
        var fall=new Fall{direction=along};
        float mass=0;
        void Add(Section s)
        {
            if(!s.obj.activeSelf)return;
            s.damage=s.capacity;
            s.obj.SetActive(false);
            var go=new GameObject("Falling "+s.obj.name){layer=MasonryLayer};
            var pose=go.transform;
            pose.SetParent(root.transform,false);
            var original=s.obj.transform;
            pose.SetPositionAndRotation(original.position,original.rotation);
            pose.localScale=original.lossyScale;
            var mesh=s.filter.sharedMesh;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var front=original.GetComponent<MeshRenderer>();
            var face=go.AddComponent<MeshRenderer>();
            face.sharedMaterial=front.sharedMaterial;
            owner.CarryWear(front,face,mesh.bounds);
            var b=mesh.bounds;
            var box=go.AddComponent<BoxCollider>();
            box.sharedMaterial=Debris.Stone;
            box.center=b.center;
            // The structural core is inset from projecting cornices. The
            // base trim intersects the flanking buttresses in the level kit.
            float width=CoreWidth(s.obj.name);
            box.size=Vector3.Scale(b.size,new Vector3(width,.97f,width));
            if(s.cells==null)mass+=Debris.Volume(s.original.bounds.size,original)*Density(s);
            else for(int k=0;k<s.mass.Length;k++)
                if((s.missing&(1UL<<k))==0)mass+=s.mass[k];
            if(s==foot)
            {
                // The embedded foundation is the fulcrum, not a moving
                // collider that has to be pushed back out of the terrain.
                float gap=Mathf.Min(1.15f,box.size.y*.4f);
                box.size-=Vector3.up*gap;
                box.center+=Vector3.up*(gap*.5f);
            }
            fall.floors.Add((s,pose));
            tipping.Add(box,(fall,s,0));
            foreach(var next in s.above)
            {
                if(sharedLoads.TryGetValue(next,out var shared) && shared.StandingAfter(s))continue;
                if(next.cells!=null || next.obj.name is Rookery.LoftName or Rookery.SpireName)Add(next);
                else Collapse(next,point,Vector3.zero);
            }
        }
        Add(foot);
        var body=fall.body=root.AddComponent<Rigidbody>();
        body.mass=Mathf.Max(1,mass);
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.maxDepenetrationVelocity=1.4f;
        body.angularDamping=.055f;
        body.solverIterations=10;
        body.solverVelocityIterations=3;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        fall.contact=root.AddComponent<StructureContact>();
        falls.Add(fall);

        // A short unsupported course crumbles immediately. Taller stacks
        // rotate around the last bearing edge. Gravity accelerates the tip.
        var center=body.worldCenterOfMass-root.transform.position;
        if(center.y<3 || fall.floors.Count==1 && foot.obj.name!="Watchtower")
        {
            fall.contact.cracked=true;
            fall.contact.point=point;
            body.linearVelocity=along*.85f;
            return;
        }
        var axis=Vector3.Cross(Vector3.up,along);
        float radius=foot.original.bounds.extents.x*foot.obj.transform.lossyScale.x*.57f;
        var anchor=along*radius+Vector3.up*.65f;
        var hinge=fall.hinge=root.AddComponent<HingeJoint>();
        hinge.axis=axis;
        hinge.autoConfigureConnectedAnchor=false;
        hinge.anchor=anchor;
        hinge.connectedAnchor=root.transform.position+anchor;
        // Supply enough momentum to lift the centre past the support edge.
        float rise=(center-anchor).magnitude-(center-anchor).y;
        var principal=Quaternion.Inverse(body.inertiaTensorRotation)*axis;
        float inertia=Vector3.Dot(Vector3.Scale(principal,principal),body.inertiaTensor)/mass+(center-anchor).sqrMagnitude;
        var spin=axis*Mathf.Sqrt(2*9.81f*(rise+.64f)/inertia);
        body.angularVelocity=spin;
        body.linearVelocity=Vector3.Cross(spin,center-anchor);
    }

    internal void Tick()
    {
        frame++;
        ExpireContacts();
        if(clearing.Count!=0)UpdateClearance();
        // Coalesce simultaneous contacts on the same wall. Secondary
        // impacts cannot recursively fracture a whole street in one frame.
        bool processed=false;
        if(impacts.Count>0)
        {
            var wall=impacts.Dequeue();
            int amount=wall.queuedDamage;
            wall.queuedDamage=0;
            wall.cooldown=frame+5;
            if(wall.obj.activeSelf)
            {
                processed=true;
                SecondaryHits++;
                Damage(wall,wall.point,wall.push,Vector3.zero,amount);
            }
        }
        // Do not pay for a mesh change and a whole course of new bodies
        // in one frame. Still drain the falls if impacts keep coming.
        if(processed && frame%2==0)return;
        for(int i=falls.Count-1;i>=0;i--)
        {
            var fall=falls[i];
            var body=fall.body;
            if(!fall.contact.cracked)
            {
                float tilt=Vector3.Dot(body.rotation*Vector3.up,Vector3.up);
                fall.slowTime=body.angularVelocity.sqrMagnitude<.0025f?fall.slowTime+Time.deltaTime:0;
                if(tilt>.22f && !body.IsSleeping() && fall.slowTime<.66f)continue;
                fall.contact.cracked=true;
                fall.contact.point=body.worldCenterOfMass;
            }
            if(fall.hinge)Object.Destroy(fall.hinge);
            // Start with the floor nearest the collision. Keep the other
            // courses moving until their blocks enter the simulation.
            int closest=0;
            float best=float.MaxValue;
            var point=fall.contact.point;
            if(!fall.sounded)
            {
                effects.Burst(point,body.GetPointVelocity(point),body.mass);
                fall.sounded=true;
            }
            for(int k=0;k<fall.floors.Count;k++)
            {
                var box=fall.floors[k].pose.GetComponent<BoxCollider>();
                if(box==fall.struck){closest=k;break;}
                float d=box.bounds.SqrDistance(point);
                if(d<best){closest=k;best=d;}
            }
            var (section,pose)=fall.floors[closest];
            if(section.cells==null)SplitFallenFloor(section);
            var previousCenter=body.worldCenterOfMass;
            float remaining=body.mass;
            for(int k=0;k<section.cells.Length;k++)
            {
                if((section.missing&(1UL<<k))!=0)continue;
                var offset=pose.TransformPoint(section.cells[k].bounds.center)-point;
                var scatter=offset.normalized*(1.6f/(1+.28f*offset.magnitude));
                remaining-=Release(section,k,pose,body,point,fall.direction*.68f+scatter);
            }
            tipping.Remove(pose.GetComponent<BoxCollider>());
            fall.struck=null;fall.pressure=0;
            owner.RetireWear(pose.gameObject);
            pose.gameObject.SetActive(false);
            fall.floors.RemoveAt(closest);
            if(fall.floors.Count==0)
            {
                ResidualKg=Mathf.Max(ResidualKg,Mathf.Abs(remaining));
                body.gameObject.SetActive(false);
                Object.Destroy(body.gameObject);
                falls.RemoveAt(i);
            }
            else
            {
                body.mass=Mathf.Max(1,remaining);
                body.linearVelocity+=Vector3.Cross(body.angularVelocity,body.worldCenterOfMass-previousCenter);
            }
            break;
        }
    }

    void ClearFalls()
    {
        foreach(var f in falls)
        {
            f.body.gameObject.SetActive(false);
            Object.Destroy(f.body.gameObject);
        }
        falls.Clear();tipping.Clear();
        effects?.Reset();
        lastRelease=-10;
        ResidualKg=0;
        impacts.Clear();
        foreach(var block in blocks)block?.obj.SetActive(false);
        ClearFallenFloors();
        cursor=ReleasedBlocks=SecondaryHits=0;
    }
}

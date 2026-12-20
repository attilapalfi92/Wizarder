using UnityEngine;
using static UnityEngine.Random;
using static CreatureArt.Species;

// A bounded pool of physical limbs and fragments. The special fragments
// reuse the same joint materials as the host. No fracture-time mesh baking.
internal sealed class Remains
{
    sealed class Piece
    {
        internal Rigidbody body;
        internal MeshFilter filter;
        internal MeshRenderer render;
        internal BoxCollider box;
        internal float until;
        internal Mesh owned;
        internal void Free()
        {
            if(!owned)return;
            filter.sharedMesh=null;
            Object.Destroy(owned);
            owned=null;
        }
    }
    readonly Piece[] pool=new Piece[88];
    readonly Material blood=new Material(Resources.Load<Shader>("Bestiary"));
    readonly Mesh[] tissue=new Mesh[5];
    readonly Mesh[][] fragments=new Mesh[CreatureArt.Catalog.Length][];
    readonly Transform[] stains=new Transform[24];
    int oldest,nextStain;
    internal int Active=>System.Array.FindAll(pool,p=>p.body.gameObject.activeSelf).Length;
    public Remains()
    {
        // Prime components once. Fragments hit the landscape but ignore the player,
        // other fragments and creatures, even when multiple kills share one origin.
        for(int i=0;i<pool.Length;i++)
        {
            var go=new GameObject("Remains"){layer=2};
            go.SetActive(false);
            var p=pool[i]=new Piece{filter=go.AddComponent<MeshFilter>(),render=go.AddComponent<MeshRenderer>(),
                box=go.AddComponent<BoxCollider>(),body=go.AddComponent<Rigidbody>()};
            p.body.excludeLayers=(1<<2)|(1<<12);
            p.box.sharedMaterial=Debris.Soft;
            p.body.maxDepenetrationVelocity=1.1f;
            p.body.maxAngularVelocity=12;
            p.body.angularDamping=1.15f;
            p.body.solverIterations=2;
            p.render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            p.render.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
            p.render.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            p.render.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        }
        blood.SetTexture("_Detail",Resources.Load<Texture2D>("Library/Husk"));
        blood.SetTexture("_Skin",Resources.Load<Texture2D>("Library/brown_leather"));
        foreach(var species in new[]{Pilgrim,Forester,Warden,Jackal,Ram})
            fragments[(int)species]=CreatureArt.Fragments(species);
        var flesh=new Color(.31f,.011f,.014f,.87f);
        var red=new Color(.115f,.0012f,.003f,.63f);
        for(int j=0;j<tissue.Length;j++)
        {
            var geom=new Shape();
            if(j<3)
            {
                var last=Vector3.zero;
                for(int i=0;i<16;i++)
                {
                    var a=i*.68f;
                    var p=new Vector3(.105f*Mathf.Sin(a),.04f*Mathf.Cos(a*2),.13f*Mathf.Cos(a)+i*.026f);
                    geom.Spindle(last,p,.027f,.032f,j==1?red:flesh);
                    geom.Ball(p,.032f*Vector3.one,flesh,7);
                    last=p;
                }
            }
            else
            {
                geom.Ball(Vector3.zero,new(.111f,.07f,.145f),red,10);
                for(int k=0;k<8;k++)geom.Ball(insideUnitSphere*.079f,new(.057f,.063f,.094f),flesh,9);
            }
            var obj=geom.Mount(null,Vector3.zero,blood,"Tissue");
            tissue[j]=obj.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(obj.gameObject);
        }
        var poolShape=new Shape();
        poolShape.Ball(Vector3.zero,new(.59f,.009f,.43f),red,23);
        for(int i=0;i<40;i++)
        {
            var d=insideUnitCircle*1.52f;
            poolShape.Ball(new(d.x,0,d.y),new(value*.13f,.012f,value*.1f),red,7);
        }
        stains[0]=poolShape.Mount(null,Vector3.zero,blood,"Bloodstain");
        stains[0].gameObject.SetActive(false);
        for(int i=1;i<stains.Length;i++)stains[i]=Object.Instantiate(stains[0]);
    }
    void Toss(Mesh mesh,Material mat,Vector3 at,Quaternion rotation,float scale,Vector3 velocity,Vector3 wave,bool own=false)
    {
        var p=pool[oldest];
        oldest=(oldest+1)%pool.Length;
        p.Free();
        if(own)p.owned=mesh;
        p.filter.sharedMesh=mesh;p.render.sharedMaterial=mat;
        p.box.center=mesh.bounds.center;
        p.box.size=Vector3.Max(Vector3.one*.04f,mesh.bounds.size*.59f);
        p.body.transform.localScale=Vector3.one*scale;
        p.body.transform.SetPositionAndRotation(at,rotation);
        if(!p.body.gameObject.activeSelf)p.body.gameObject.SetActive(true);
        else {p.body.position=at;p.body.rotation=rotation;}
        // Reuse the pool, never the previous occupant's mass or spin.
        p.body.mass=Mathf.Max(.025f,Debris.Volume(p.box.size,p.body.transform)*520);
        p.body.linearVelocity=velocity;
        p.body.angularVelocity=Vector3.zero;
        var arm=Vector3.Scale(p.box.size,insideUnitSphere)*(.5f*scale);
        Debris.Strike(p.body,p.body.worldCenterOfMass+rotation*arm,wave,100);
        p.until=Time.time+7;
    }
    // Scatter already supplies the separate joints. A lethal blade cut also
    // returns the two pieces of the torso along the actual crossing plane.
    internal void Sever(Hunt.Mob m,Plane slash,Vector3 push)
    {
        var torso=m.root.Find("Body");
        var source=torso.GetComponent<MeshFilter>().sharedMesh;
        var normal=torso.InverseTransformDirection(slash.normal);
        var plane=new Plane(normal,torso.InverseTransformPoint(-slash.distance*slash.normal));
        var b=source.bounds;
        float span=Vector3.Dot(b.extents,new Vector3(Mathf.Abs(normal.x),Mathf.Abs(normal.y),Mathf.Abs(normal.z)));
        if(Mathf.Abs(plane.GetDistanceToPoint(b.center))>=span)return;
        Color core=m.species switch
        {
            Pilgrim=>new(.43f,.31f,.19f,.27f),
            Forester=>new(.252f,.146f,.071f,.31f),
            Warden=>new(.61f,.33f,.087f,.85f),
            _=>new(.38f,.013f,.017f,.89f)
        };
        var (lo,hi)=MeshCut.Divide(source,plane,0,core);
        if(!lo || !hi){if(lo)Object.Destroy(lo);if(hi)Object.Destroy(hi);return;}
        var mat=torso.GetComponent<Renderer>().sharedMaterial;
        void Half(Mesh part,float side)
        {
            var apart=slash.normal*side;
            Toss(part,mat,torso.position+apart*.045f,torso.rotation,m.data.Size,
                m.drift+apart*1.55f+Vector3.up*1.28f,push*2.1f+apart*1.6f,true);
        }
        Half(lo,-1);Half(hi,1);
    }

    internal void Drop(Hunt.Mob mob,Vector3 dir,Renderer crest=null)
    {
        if(!crest)crest=mob.regalia;
        Toss(crest.GetComponent<MeshFilter>().sharedMesh,crest.sharedMaterial,crest.transform.position,
            crest.transform.rotation,mob.data.Size,mob.drift,dir*1.43f+Vector3.up*3.2f);
    }
    public void Scatter(Hunt.Mob mob,Vector3 dir)
    {
        var center=mob.Center;
        if(mob.regalia && mob.regalia.enabled)Drop(mob,dir);
        if(mob.quill && mob.quill.enabled)Drop(mob,dir,mob.quill);
        foreach(var r in mob.render)
        {
            if(r.gameObject.name is "Body" or "Corneas" or "Brine" or "Tongue")continue;
            var mesh=r is SkinnedMeshRenderer skinned?skinned.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;
            Toss(mesh,r.sharedMaterial,r.transform.position,r.transform.rotation,mob.data.Size,
                mob.drift,dir*1.6f+insideUnitSphere*3.2f+Vector3.up*1.6f);
        }
        var bits=fragments[(int)mob.species];
        bool dry=mob.species is Pilgrim or Warden or Forester;
        var hide=mob.render[0].sharedMaterial;
        for(int k=0;k<19;k++)
        {
            var speed=insideUnitSphere;
            if(dry || bits!=null && k%2==0)
            {
                Toss(bits[k%bits.Length],hide,center+speed*.34f,rotation,mob.data.Size*Range(.64f,1.29f),
                    mob.drift,dir*1.4f+speed*4.2f+Vector3.up*2.3f);
                continue;
            }
            Toss(tissue[k<3?k:Range(3,5)],blood,center+speed*.34f,rotation,k<6?Range(.79f,1.3f):Range(.18f,.49f),
                mob.drift,dir*1.4f+speed*4.2f+Vector3.up*2.3f);
        }
        if(dry)return;
        var stain=stains[nextStain++%stains.Length];
        if(Physics.Raycast(center,Vector3.down,out var hit,12,1))
        {
            stain.SetPositionAndRotation(hit.point+hit.normal*.019f,Quaternion.FromToRotation(Vector3.up,hit.normal));
            stain.gameObject.SetActive(true);
        }
    }
    public void Tick()
    {
        foreach(var p in pool)if(p.until<Time.time && p.body.gameObject.activeSelf){p.body.gameObject.SetActive(false);p.Free();}
    }
    public void Reset()
    {
        oldest=nextStain=0;
        foreach(var p in pool)if(p.body.gameObject.activeSelf){p.body.gameObject.SetActive(false);p.Free();}
        foreach(var t in stains)t.gameObject.SetActive(false);
    }
}

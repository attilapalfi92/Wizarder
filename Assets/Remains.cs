using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Random;

// A bounded pool of physical limbs, flesh and coiled entrails. No fracture-time mesh baking.
internal sealed class Remains
{
    sealed class Piece
    {
        internal Rigidbody body;
        internal MeshFilter filter;
        internal MeshRenderer render;
        internal BoxCollider box;
        internal float until;
    }
    readonly List<Piece> pool=new();
    readonly Material blood=new Material(Resources.Load<Shader>("Bestiary"));
    readonly Mesh[] tissue=new Mesh[5];
    readonly Transform[] stains=new Transform[24];
    int oldest,nextStain;
    internal int Active=>pool.FindAll(p=>p.body.gameObject.activeSelf).Count;
    public Remains()
    {
        blood.SetTexture("_Detail",Resources.Load<Texture2D>("Stonework/dark_rock_diff_2k"));
        blood.SetTexture("_Skin",Resources.Load<Texture2D>("Library/brown_leather"));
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
    void Toss(Mesh mesh,Material mat,Vector3 at,Quaternion rotation,float scale,Vector3 force)
    {
        Piece p=null;
        foreach(var item in pool) if(!item.body.gameObject.activeSelf){p=item;break;}
        if(p==null && pool.Count<88)
        {
            var go=new GameObject("Remains"){layer=2};
            p=new Piece{filter=go.AddComponent<MeshFilter>(),render=go.AddComponent<MeshRenderer>(),box=go.AddComponent<BoxCollider>(),body=go.AddComponent<Rigidbody>()};
            pool.Add(p);
        }
        p??=pool[oldest++%pool.Count];
        p.filter.sharedMesh=mesh;p.render.sharedMaterial=mat;
        p.box.center=mesh.bounds.center;
        p.box.size=Vector3.Max(Vector3.one*.04f,mesh.bounds.size*.59f);
        p.body.transform.localScale=Vector3.one*scale;
        p.body.gameObject.SetActive(true);
        p.body.position=at;p.body.rotation=rotation;
        p.body.ResetCenterOfMass();p.body.ResetInertiaTensor();
        p.body.linearVelocity=force;p.body.angularVelocity=insideUnitSphere*13;
        p.until=Time.time+7;
    }
    public void Scatter(Hunt.Mob mob,Vector3 dir)
    {
        var center=mob.Center;
        foreach(var r in mob.render)
        {
            if(r.gameObject.name=="Body")continue;
            Toss(r.GetComponent<MeshFilter>().sharedMesh,r.sharedMaterial,r.transform.position,r.transform.rotation,mob.data.Size,
                dir*2.6f+insideUnitSphere*3.45f+Vector3.up*3);
        }
        for(int k=0;k<19;k++)
        {
            var speed=insideUnitSphere;
            Toss(tissue[k<3?k:Range(3,5)],blood,center+speed*.34f,rotation,k<6?Range(.79f,1.3f):Range(.18f,.49f),
                dir*2+speed*5.4f+Vector3.up*3.9f);
        }
        var stain=stains[nextStain++%stains.Length];
        if(Physics.Raycast(center,Vector3.down,out var hit,12,1))
        {
            stain.SetPositionAndRotation(hit.point+hit.normal*.019f,Quaternion.FromToRotation(Vector3.up,hit.normal));
            stain.gameObject.SetActive(true);
        }
    }
    public void Tick()
    {
        foreach(var p in pool)if(p.until<Time.time && p.body.gameObject.activeSelf)p.body.gameObject.SetActive(false);
    }
    public void Reset()
    {
        foreach(var p in pool)p.body.gameObject.SetActive(false);
        foreach(var t in stains)t.gameObject.SetActive(false);
    }
}

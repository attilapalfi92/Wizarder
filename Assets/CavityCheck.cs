using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Report=System.Action<bool,string>;

public sealed partial class Courtyard
{
    // Compare each cut from the same starting mesh with the former
    // two-way split implementation. Its hidden faces can obstruct the
    // old passage, so analytical volume and ray tests are the oracle.
    static Mesh ReferenceBore(Mesh source,Plane[] faces,Color tint)
    {
        var pieces=new List<CombineInstance>();
        var core=source;
        foreach(var plane in faces)
        {
            var (inside,outside)=MeshCut.Divide(core,plane,.95f,tint);
            if(core!=source)Destroy(core);
            if(outside)pieces.Add(new CombineInstance{mesh=outside});
            core=inside;
            if(!core)break;
        }
        if(core)Destroy(core);
        var combined=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        combined.CombineMeshes(pieces.ToArray(),true,false);
        foreach(var part in pieces)Destroy(part.mesh);
        return combined;
    }

    static float SolidVolume(Mesh mesh,out float closure)
    {
        var v=mesh.vertices;
        var ids=mesh.triangles;
        double total=0;
        Vector3 net=default;
        for(int i=0;i<ids.Length;i+=3)
        {
            var p=v[ids[i]];
            var n=Vector3.Cross(v[ids[i+1]]-p,v[ids[i+2]]-p);
            net+=n;
            total+=Vector3.Dot(n,p);
        }
        closure=net.magnitude*.5f;
        return (float)(total/6);
    }

    static void CheckTunnels(Vector3 site,Report check)
    {
        var stone=new Masonry();
        stone.Block(Vector3.zero,new(8,6,8),Color.gray);
        var source=stone.Geometry("Crossing passages");
        var owner=new GameObject("Bore clearance sample"){layer=11};
        owner.transform.position=site;
        var collider=owner.AddComponent<MeshCollider>();
        var routes=new (Vector3 middle,Vector3 size,int along,int u,int v)[]{
            (new(-.73f,.17f,0),new(.81f,1.07f,5),2,0,1),
            (new(0,.13f,.46f),new(5,.88f,.94f),0,2,1),
            (new(.02f,0,-1.3f),new(.65f,5,.74f),1,2,0)
        };
        float initial=384;
        var expected=new float[3];
        expected[0]=initial-1.62f*2.14f*8;
        expected[1]=expected[0]-(8-1.62f)*1.76f*1.88f;
        expected[2]=expected[1]-1.3f*6*1.48f+.71f*2.14f*1.48f;
        int Blocked(Mesh mesh,int last)
        {
            collider.sharedMesh=mesh;
            Physics.SyncTransforms();
            int blocked=0;
            for(int j=0;j<=last;j++)
            {
                var path=routes[j];
                for(int x=-5;x<=5;x++)
                for(int y=0;y<10;y++)
                {
                    var at=path.middle;
                    at[path.u]+=path.size[path.u]*x*.18f;
                    at[path.v]+=path.size[path.v]*(y-4.5f)*.19f;
                    var direction=Vector3.zero;
                    direction[path.along]=1;
                    if(collider.Raycast(new Ray(site+at-direction*6,direction),out _,12) ||
                       collider.Raycast(new Ray(site+at+direction*6,-direction),out _,12))blocked++;
                }
            }
            return blocked;
        }
        bool OuterCorners()
        {
            for(int j=0;j<3;j++)
            {
                var at=new Vector3(2.62f,2.27f,2.89f);
                at[j]=-6;
                var direction=Vector3.zero;
                direction[j]=1;
                if(!collider.Raycast(new Ray(site+at,direction),out var hit,12) ||
                    Abs(hit.distance-(j==1?3:2))>.001f)return false;
            }
            return true;
        }
        int oldFaces=0,newFaces=0;
        for(int i=0;i<routes.Length;i++)
        {
            var path=routes[i];
            var planes=new Plane[6];
            int k=0;
            foreach(int axis in new[]{path.u,path.v,path.along})
            for(int side=1;side>=-1;side-=2)
            {
                var dir=Vector3.zero;
                dir[axis]=side;
                planes[k++]=new Plane(dir,path.middle+dir*path.size[axis]);
            }
            var baseline=ReferenceBore(source,planes,Color.gray);
            int prior=Blocked(baseline,i);
            float old=SolidVolume(baseline,out _);
            var (plug,standing)=MeshCut.Excise(source,planes,k,1+i,Color.gray);
            if(!plug || !standing)
            {
                check(false,$"missing cut surface after passage {i+1}");
                if(plug)Destroy(plug);
                if(standing)Destroy(standing);
                Destroy(baseline);
                break;
            }
            int blocked=Blocked(standing,i);
            float volume=SolidVolume(standing,out float closure);
            float cut=SolidVolume(plug,out float chip);
            oldFaces+=(int)baseline.GetIndexCount(0)/3;
            newFaces+=(int)standing.GetIndexCount(0)/3;
            check(blocked==0 && OuterCorners() && closure<.01f && chip<.01f &&
                Abs(volume-expected[i])<.02f && Abs(volume+cut-initial)<.02f,
                $"passage {i+1}, blocked {blocked}/{110*(i+1)} vs old {prior}, "+
                $"remaining {volume:F3}/{expected[i]:F3} m³ vs old {old:F3}, closure {closure:F5}/{chip:F5}");
            initial=volume;
            Destroy(plug);Destroy(baseline);Destroy(source);
            source=standing;
        }
        check(newFaces>0 && newFaces<oldFaces,$"retained {newFaces} vs {oldFaces} triangles across the same cuts");
        owner.SetActive(false);
        Destroy(owner);Destroy(source);
    }
}

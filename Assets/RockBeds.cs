using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

// Keep one render mesh and one cooked triangle collider per intact bed.
// A hit promotes only its individual boulder to a destructible section.
// Neighbouring stones keep their original shape and collision triangles.
internal sealed partial class Structures
{
    internal sealed class Seam
    {
        internal int vertex,count,first,length;
        internal float wear;
        internal Bounds bounds;
        internal bool loose;
        internal Seam(List<Vector3> points,int start,int index,int end)
        {
            vertex=start;count=points.Count-start;
            first=index;length=end-index;
            bounds=new Bounds(points[start],Vector3.zero);
            for(int j=start+1;j<points.Count;j++)bounds.Encapsulate(points[j]);
        }
    }
    readonly List<Section> detached=new();

    internal void RegisterBed(GameObject go,List<Seam> rocks)
    {
        var bed=Register(go,rocks.Count,material:SpellLoad.Material.Rock);
        bed.rocks=rocks;
    }

    // A ray may contact a high overhang inside another boulder's AABB.
    // Use triangle identity when available, then compare exposed bounds.
    static Seam NearestRock(Section bed,Vector3 at,Vector3 direction)
    {
        int index=-1;
        if(direction.sqrMagnitude>.01f &&
           bed.collider.Raycast(new Ray(at-direction*.29f,direction),out var hit,.59f))
            index=hit.triangleIndex*3;
        float best=float.MaxValue;
        Seam nearest=null;
        var local=bed.obj.transform.InverseTransformPoint(at);
        foreach(var rock in bed.rocks)
        {
            if(rock.loose)continue;
            if(index>=0 && index<rock.length)return rock;
            index-=rock.length;
            float dist=rock.bounds.SqrDistance(local)+.001f*(local-rock.bounds.center).sqrMagnitude;
            if(dist>=best)continue;
            nearest=rock;
            best=dist;
        }
        return nearest;
    }

    internal void Dislodge(Section bed,Seam rock,Vector3 at)
    {
        // Drop the exact seam whose footing went away. A face above it
        // may belong to a neighbouring rock in the same triangle batch.
        SplitBed(bed,at,Vector3.zero,Vector3.zero,0,1,rock);
    }

    void SplitBed(Section bed,Vector3 at,Vector3 direction,Vector3 edge,float energy,float force,Seam fallen=null)
    {
        var rock=fallen??NearestRock(bed,at,direction);
        if(rock==null || rock.loose)return;
        float cost=Clamp(55+rock.bounds.size.y*13,59,161);
        rock.wear+=energy;
        int units=FloorToInt(rock.wear/cost);
        if(units<1 && fallen==null)return;
        rock.loose=true;
        bed.damage++;
        var src=bed.original;
        int[] triangles=src.triangles;
        var v=src.vertices;
        var n=src.normals;
        var c=src.colors;
        var center=rock.bounds.center;
        var points=new Vector3[rock.count];
        var normals=new Vector3[rock.count];
        var colors=new Color[rock.count];
        var tris=new int[rock.length];
        for(int i=0;i<points.Length;i++)
        {
            points[i]=v[i+rock.vertex]-center;
            normals[i]=n[i+rock.vertex];
            colors[i]=c[i+rock.vertex];
        }
        for(int i=0;i<tris.Length;i++)tris[i]=triangles[i+rock.first]-rock.vertex;
        var shard=new Mesh{name="Exposed stone",vertices=points,normals=normals,colors=colors,triangles=tris};

        var keep=new List<int>(triangles.Length);
        foreach(var other in bed.rocks)
        {
            if(other.loose)continue;
            for(int k=0;k<other.length;k++)keep.Add(triangles[other.first+k]);
        }
        if(keep.Count==0)bed.obj.SetActive(false);
        else
        {
            var mesh=bed.filter.sharedMesh;
            if(mesh==src)mesh=Object.Instantiate(src);
            mesh.SetTriangles(keep,0);
            bed.filter.sharedMesh=mesh;
            bed.collider.sharedMesh=mesh;
        }

        var obj=new GameObject("Exposed stone");
        var basePose=bed.obj.transform;
        obj.transform.SetParent(basePose.parent,false);
        obj.transform.SetPositionAndRotation(basePose.TransformPoint(center),basePose.rotation);
        obj.transform.localScale=basePose.localScale;
        obj.AddComponent<MeshFilter>().sharedMesh=shard;
        obj.AddComponent<MeshRenderer>().sharedMaterial=bed.obj.GetComponent<MeshRenderer>().sharedMaterial;
        int capacity=Clamp(CeilToInt(rock.bounds.size.y/2.7f),1,8);
        var block=Register(obj,capacity,material:SpellLoad.Material.Rock);
        block.wear=rock.wear-cost*units;
        detached.Add(block);
        Damage(block,at,direction,edge,fallen!=null?capacity:units,force);
    }

    void RestoreBeds()
    {
        foreach(var block in detached)
        {
            sections.Remove(block.collider);
            block.obj.SetActive(false);
            if(block.filter.sharedMesh!=block.original)Object.Destroy(block.filter.sharedMesh);
            Object.Destroy(block.original);
            Object.Destroy(block.obj);
        }
        detached.Clear();
    }
}

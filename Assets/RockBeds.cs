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
        // A promoted boulder can remain standing after its first cut.
        // Keep ground shade tied to that object until it actually falls.
        internal Section replacement;
        internal Seam(List<Vector3> points,int start,int index,int end)
        {
            vertex=start;count=points.Count-start;
            first=index;length=end-index;
            bounds=new Bounds(points[start],Vector3.zero);
            for(int j=start+1;j<points.Count;j++)bounds.Encapsulate(points[j]);
        }
    }
    readonly List<Section> detached=new();
    readonly HashSet<Section> changedBeds=new();
    // The original batch is immutable. Reuse the buffers for the most
    // recently touched bank instead of copying a hillside for each stone.
    readonly List<int> bedFaces=new(),standingFaces=new();
    readonly List<Vector3> bedPoints=new(),bedNormals=new();
    readonly List<Color> bedColours=new();
    Mesh bedSource;
    internal int BedUpdates{get;private set;}
    void ReadBed(Section bed,bool surface)
    {
        if(bedSource!=bed.original)
        {
            bedSource=bed.original;
            bedSource.GetTriangles(bedFaces,0);
            bedSource.GetVertices(bedPoints);
            bedNormals.Clear();bedColours.Clear();
        }
        if(!surface || bedNormals.Count!=0)return;
        bedSource.GetNormals(bedNormals);
        bedSource.GetColors(bedColours);
    }

    internal void RegisterBed(GameObject go,List<Seam> rocks)
    {
        var bed=Register(go,rocks.Count,material:SpellLoad.Material.Rock);
        bed.rocks=rocks;
    }

    static float SeamCost(float height)=>Clamp(55+height*13,59,161);
    static int BlockStrength(float height)=>Clamp(CeilToInt(height/2.7f),1,8);

    // The yard samples a single deposited rock. There is no neighbouring
    // batch to separate from it, so keep its plate, name and collider
    // linked while applying the same first fracture as a field seam.
    internal Section RegisterBoulder(GameObject go)
    {
        float height=go.GetComponent<MeshFilter>().sharedMesh.bounds.size.y;
        var block=Register(go,BlockStrength(height),material:SpellLoad.Material.Rock);
        block.singleRock=true;
        return block;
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
        SplitBed(bed,at,Vector3.zero,Vector3.zero,0,1,rock,fallen:true);
    }

    void SplitBed(Section bed,Vector3 at,Vector3 direction,Vector3 edge,float energy,float force,
                  Seam struck=null,bool fallen=false)
    {
        var rock=struck??NearestRock(bed,at,direction);
        if(rock==null || rock.loose)return;
        float cost=SeamCost(rock.bounds.size.y);
        rock.wear+=energy;
        int units=FloorToInt(rock.wear/cost);
        if(units<1 && !fallen)return;
        rock.loose=true;
        bed.damage++;
        ReadBed(bed,true);
        var center=rock.bounds.center;
        var points=new Vector3[rock.count];
        var normals=new Vector3[rock.count];
        var colors=new Color[rock.count];
        var tris=new int[rock.length];
        for(int i=0;i<points.Length;i++)
        {
            points[i]=bedPoints[i+rock.vertex]-center;
            normals[i]=bedNormals[i+rock.vertex];
            colors[i]=bedColours[i+rock.vertex];
        }
        for(int i=0;i<tris.Length;i++)tris[i]=bedFaces[i+rock.first]-rock.vertex;
        var shard=new Mesh{name="Exposed stone",vertices=points,normals=normals,colors=colors,triangles=tris};

        // Area hits and undermining already know the exact seams. They
        // finish all affected stones before recooking the bank once.
        if(struck!=null)changedBeds.Add(bed);
        else RebuildBed(bed);

        var obj=new GameObject("Exposed stone");
        var basePose=bed.obj.transform;
        obj.transform.SetParent(basePose.parent,false);
        obj.transform.SetPositionAndRotation(basePose.TransformPoint(center),basePose.rotation);
        obj.transform.localScale=basePose.localScale;
        obj.AddComponent<MeshFilter>().sharedMesh=shard;
        var source=bed.obj.GetComponent<MeshRenderer>();
        var surface=obj.AddComponent<MeshRenderer>();
        surface.sharedMaterial=source.sharedMaterial;
        owner.CarryWear(source,surface,shard.bounds,true);
        int capacity=BlockStrength(rock.bounds.size.y);
        var block=Register(obj,capacity,material:SpellLoad.Material.Rock);
        rock.replacement=block;
        block.wear=rock.wear-cost*units;
        detached.Add(block);
        Damage(block,at,direction,edge,fallen?capacity:units,force);
    }

    void RebuildBed(Section bed)
    {
        BedUpdates++;
        if(bed.Broken){bed.obj.SetActive(false);return;}
        ReadBed(bed,false);
        standingFaces.Clear();
        foreach(var rock in bed.rocks)
            if(!rock.loose)for(int k=0;k<rock.length;k++)standingFaces.Add(bedFaces[rock.first+k]);
        var mesh=bed.filter.sharedMesh;
        if(mesh==bed.original)mesh=Object.Instantiate(bed.original);
        mesh.SetTriangles(standingFaces,0,false);
        bed.filter.sharedMesh=mesh;
        bed.collider.sharedMesh=mesh;
    }
    internal void FlushBeds()
    {
        if(changedBeds.Count==0)return;
        foreach(var bed in changedBeds)RebuildBed(bed);
        changedBeds.Clear();
    }

    void RestoreBeds()
    {
        BedUpdates=0;changedBeds.Clear();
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

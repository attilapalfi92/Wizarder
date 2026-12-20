using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The planter is solid but the painted leaves above it never stop a
// projectile or catch a character. Only a real card contact parts them.
internal sealed partial class Breakables
{
    sealed class Planting
    {
        internal readonly MeshFilter display;
        internal readonly Structures.Section pot;
        internal readonly AshSpray.Layout source;
        internal readonly AshSpray foliage;
        internal readonly Bounds bounds;
        internal readonly int[] tips;
        internal Planting(GameObject leaves,Structures.Section baseStone,int[] ends)
        {
            pot=baseStone;
            leaves.transform.SetParent(pot.obj.transform,true);
            display=leaves.GetComponent<MeshFilter>();
            source=new(display.sharedMesh);
            foliage=new(display,source,ends);
            tips=ends;
            bounds=leaves.GetComponent<MeshRenderer>().bounds;
        }
    }
    readonly List<Planting> garden=new();
    readonly List<int> livePlants=new();
    float firstBed=float.PositiveInfinity;
    internal void Plant(GameObject leaves,GameObject pot,int[] tips)
    {
        // A solid box around the raised rim would hide the low water
        // lilies. Use the actual soil and stone triangles as the support.
        var bed=new Planting(leaves,buildings.Register(pot,1,material:SpellLoad.Material.Stone),tips);
        garden.Add(bed);
        firstBed=Min(firstBed,bed.bounds.min.z);
    }

    void CutStudies(Vector3 from,Vector3 to,float radius,SpellLoad load,float thickness=-1,
        bool area=false,float inner=-1,Vector3 direction=default,float cone=-1)
    {
        if(Max(from.z,to.z)+radius<firstBed || load.Against(SpellLoad.Material.Leaves)<13)return;
        var span=to-from;
        var box=new Bounds((from+to)*.5f,new Vector3(Abs(span.x),Abs(span.y),Abs(span.z))+Vector3.one*(radius*2));
        var wind=span.sqrMagnitude>.001f?span.normalized:direction;
        foreach(var bed in garden)
        {
            if(!bed.bounds.Intersects(box))continue;
            var leaves=bed.foliage;
            if(!leaves.Clip(from,to,radius,thickness,load,area,inner,direction,cone,livePlants,out var hit))continue;
            if(leaves.Lost==leaves.Count)bed.display.gameObject.SetActive(false);
            Stress(hit,wind,SpellLoad.Material.Leaves,load);
            spall.Shed(hit,wind*load.Push*3,.31f,load.Burning);
        }
    }

    internal void ScatterPlants(Structures.Section broken)
    {
        foreach(var bed in garden)
            if(broken==bed.pot && bed.display.gameObject.activeSelf)
                (spall??=new Spall()).Shed(bed.bounds.center,Vector3.up*2.4f,.87f,false);
    }

    // Preserve the reticle label over shoots and small gravel. Only
    // inspect the visible segment before the first solid collision.
    internal Transform SoftExhibit(Ray ray,float distance,Collider solid)
    {
        Transform near=null;
        foreach(var bed in garden)
        {
            if(bed.pot.collider==solid && !near)near=bed.display.transform;
            if(!bed.bounds.IntersectRay(ray,out float entry) || entry>distance ||
               !bed.foliage.Sight(ray,ref distance))continue;
            near=bed.display.transform;
        }
        var gravel=studyGravel;
        if(gravel==null || !gravel.study.gameObject.activeInHierarchy ||
            !StudyNear(ray.origin,ray.GetPoint(distance),.12f))return near;
        for(int i=0;i<gravel.stones.Count;i++)
        {
            if(gravel.removed[i])continue;
            var stone=gravel.stones[i];
            float half=stone.height*.5f;
            var centre=stone.at+Vector3.up*half;
            float along=Clamp(Vector3.Dot(centre-ray.origin,ray.direction),0,distance);
            var gap=centre-ray.GetPoint(along);
            if(Abs(gap.y)>half+.031f || gap.x*gap.x+gap.z*gap.z>stone.width*stone.width)continue;
            distance=along;
            near=gravel.study.transform;
        }
        return near;
    }
}

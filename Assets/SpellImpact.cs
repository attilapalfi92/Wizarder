using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Surface=SpellLoad.Material;

internal sealed partial class Breakables
{
    const int Solids=Physics.DefaultRaycastLayers & ~(1<<12);
    const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
    readonly Collider[] vicinity=new Collider[1024];
    readonly HashSet<Part> affected=new();
    readonly List<(Collider col,Vector3 spot,Vector3 direction,SpellLoad load)> pulse=new(48);
    readonly List<Part> single=new(1);
    readonly Dictionary<Stone,float> stoneWear=new();
    readonly Dictionary<Vector2Int,List<GameObject>> cover=new();
    readonly List<GameObject> removedCover=new();
    readonly Dictionary<Renderer,bool> marked=new();
    readonly MaterialPropertyBlock tint=new();
    Spall spall;
    GroundScars scars;
    internal int DamagedPatches=>scars?.Count??0;
    internal int SurfaceHits {get;private set;}
    static Vector2Int Patch(Vector3 p)=>new(FloorToInt(p.x/12),FloorToInt(p.z/12));
    internal void Cover(GameObject bush)
    {
        var key=Patch(bush.transform.position);
        if(!cover.TryGetValue(key,out var patch))cover.Add(key,patch=new());
        patch.Add(bush);
    }
    void Strip(Vector3 point,float reach)
    {
        var min=Patch(point-Vector3.one*reach);
        var max=Patch(point+Vector3.one*reach);
        for(int i=min.x;i<=max.x;i++)
        for(int j=min.y;j<=max.y;j++)
        {
            if(!cover.TryGetValue(new(i,j),out var patch))continue;
            foreach(var bush in patch)
            {
                if(!bush || !bush.activeInHierarchy || (bush.transform.position-point).sqrMagnitude>reach*reach)continue;
                bush.SetActive(false);
                removedCover.Add(bush);
            }
        }
    }

    // Sweeping arts only need colliders that touch their travelling front.
    // The full level can have thousands of sleeping or streamed-out props.
    internal void Gather(List<Part> results,Vector3 from,Vector3 to,float radius,List<Collider> rubble=null)
    {
        results.Clear();
        rubble?.Clear();
        affected.Clear();
        int n=from==to?Physics.OverlapSphereNonAlloc(from,radius,vicinity,Solids,Ignore)
            :Physics.OverlapCapsuleNonAlloc(from,to,radius,vicinity,Solids,Ignore);
        for(int j=0;j<n;j++)
        {
            var col=vicinity[j];
            if(byShape.TryGetValue(col,out var part) && affected.Add(part))results.Add(part);
            else if(rubble!=null && (buildings.IsLoose(col) || paving?.Loose(col)==true))rubble.Add(col);
        }
    }

    void Stress(Vector3 point,Vector3 dir,Surface material,SpellLoad load,GameObject obj=null)
    {
        SurfaceHits++;
        (spall??=new Spall()).Emit(point,dir,material,load.energy,reactions?.audio);
        if(!obj || !obj.TryGetComponent<MeshRenderer>(out var renderer) ||
            !renderer.sharedMaterial.HasProperty("_WearMark") || material==Surface.Glass)return;
        var p=obj.transform.InverseTransformPoint(point);
        if(!marked.ContainsKey(renderer))marked.Add(renderer,renderer.HasPropertyBlock());
        renderer.GetPropertyBlock(tint);
        float radius=Clamp(.143f+.026f*Sqrt(load.energy),.21f,.74f);
        tint.SetVector("_WearMark",new(p.x,p.y,p.z,radius));
        tint.SetFloat("_WearBurn",load.Burning?1:0);
        renderer.SetPropertyBlock(tint);
    }

    bool Wear(Part part,Vector3 point,Vector3 dir,SpellLoad load)
    {
        Stress(point,dir,part.material,load,part.original?part.obj:null);
        float resistance=part.material switch {
            Surface.Leaves=>6,Surface.Glass=>16,Surface.Iron=>75,Surface.Wood=>part.tree?68:35,
            Surface.Rock=>121,_=>82
        };
        float thickness=Clamp(Pow(Max(part.mass,.1f)/125,.108f),.7f,1.55f);
        part.wear+=load.Against(part.material);
        return part.wear>=resistance*thickness;
    }

    bool Monument(Collider target,Vector3 point,Vector3 dir,SpellLoad load)
    {
        if(monuments==null || !target.attachedRigidbody)return false;
        foreach(var piece in monuments)
        {
            if(piece.body!=target.attachedRigidbody)continue;
            Stress(point,dir,Surface.Stone,load);
            stoneWear.TryGetValue(piece,out float wear);
            wear+=load.Against(Surface.Stone);
            if(wear<96){stoneWear[piece]=wear;return true;}
            var axis=(Vector3.up+dir*.42f+Vector3.right*.23f).normalized;
            if(piece.Shatter(axis,dir*(6*load.Push),monuments,point))
                monuments.Remove(piece);
            stoneWear.Remove(piece);
            return true;
        }
        return false;
    }

    // Resolve only actual hit volumes. A fast bolt cannot consume an
    // adjacent pillar. Compound colliders count once in an area pulse.
    internal bool Focus(Collider target,Vector3 point,Vector3 dir,SpellLoad load,
                        Vector3 edge=default,bool area=false)
    {
        if(!target || !target.gameObject.activeInHierarchy || load.energy<=0)return false;
        if(byShape.TryGetValue(target,out var part))
        {
            if(area && !affected.Add(part))return false;
            if(!Wear(part,point,dir,load))return true;
            single.Clear();single.Add(part);
            Strike(point,dir,Vector3.right,point.y,dir*(5*load.Push),single,blast:true,direct:true);
            return true;
        }
        if(buildings.Resolve(target,out var wall))
        {
            Stress(point,dir,wall.material,load,wall.obj);
            buildings.Wear(wall,point,dir,edge,load);
            return true;
        }
        if(buildings.Grind(target,point,dir,edge,load,out var material) || paving?.Grind(target,load)==true)
        {
            Stress(point,dir,material,load);
            return true;
        }
        if(Monument(target,point,dir,load))return true;
        if(area)return false;
        if(target.name=="Paving")
        {
            Stress(point,dir,Surface.Stone,load);
            paving?.Break(point,dir,load,.83f);
            return true;
        }
        if(target.attachedRigidbody || target.gameObject.layer==12)return false;
        return GroundImpact(point,.87f*load.Push,load);
    }

    internal bool GroundImpact(Vector3 center,float radius,SpellLoad load)
    {
        if(center.z>Marches.North || center.z<Marches.South || center.x<Marches.West || center.x>Marches.East)return false;
        float height=Marches.Height(center.x,center.z);
        float clearance=Abs(center.y-height);
        if(clearance>radius+.24f)return false;
        center.y=height;
        var atGround=load.At(clearance/(radius+.24f));
        float force=atGround.Against(Surface.Stone);
        if(force>=102 && load.spell!=Grimoire.Crown && onEarthImpact!=null)
            radius=Max(radius,Undermine(center,Clamp(radius,1.27f,4.7f),force));
        (scars??=new GroundScars()).Mark(center,radius,atGround);
        if(atGround.energy>=13)Strip(center,Max(.82f,radius));
        return true;
    }

    // Static concave meshes do not implement Collider.ClosestPoint.
    // Probe a real face first, then fall back to the overlapping bounds.
    static Vector3 Nearest(Collider col,Vector3 origin,float radius)
    {
        if(col is not MeshCollider {convex:false})return col.ClosestPoint(origin);
        var b=col.bounds;
        var near=b.ClosestPoint(origin);
        var inward=(near-origin).normalized;
        if(inward.sqrMagnitude<.5f)inward=(b.center-origin).normalized;
        if(col.Raycast(new Ray(origin-inward*.1f,inward),out var hit,radius+.13f))return hit.point;
        return near;
    }

    // A blast snapshots nearby colliders before cutting. It cannot hit its
    // own loose pieces, and a solid wall shields the props behind it.
    internal void Burst(Vector3 point,Vector3 dir,float radius,SpellLoad load,
                        float height=0,float cone=-1,bool ground=true,bool splitStones=true,float inner=-1,bool inward=false)
    {
        if(radius<=0 || load.energy<=0)return;
        var top=point+Vector3.up*height;
        int count=height<=0?Physics.OverlapSphereNonAlloc(point,radius,vicinity,Solids,Ignore)
            :Physics.OverlapCapsuleNonAlloc(point,top,radius,vicinity,Solids,Ignore);
        affected.Clear();
        pulse.Clear();
        for(int i=0;i<count;i++)
        {
            var col=vicinity[i];
            if(!col || !col.enabled || !col.gameObject.activeInHierarchy)continue;
            if(!byShape.ContainsKey(col) && !buildings.Resolve(col,out _) && !buildings.IsLoose(col) &&
                paving?.Loose(col)!=true && (!splitStones || !col.attachedRigidbody))continue;
            var origin=point;
            if(height>0)origin.y=Clamp(col.bounds.center.y,point.y,top.y);
            var at=Nearest(col,origin,radius);
            var delta=at-origin;
            float distance=delta.magnitude;
            if(distance>radius || distance<=inner)continue;
            if(cone>0 && Vector3.Dot(delta.normalized,dir)<cone)continue;
            if(distance>.19f && Physics.Raycast(origin,delta.normalized,out var block,distance-.05f,Solids,Ignore)
                && block.collider!=col && (!byShape.TryGetValue(col,out var part) || block.collider!=part.shape && block.collider!=part.crown))continue;
            bool pull=inward || load.spell is Grimoire.Orbit or Grimoire.Hole;
            var force=pull?(-delta.normalized+dir*.14f).normalized:(dir+delta.normalized*.68f).normalized;
            if(force.sqrMagnitude<.1f)force=Vector3.up;
            pulse.Add((col,at,force,load.spell==Grimoire.Crown?load:load.At(distance/radius)));
        }
        // Decide visibility before the first hole opens. PhysX does not
        // guarantee query order, so a wall must shield the same targets
        // even when the blast itself destroys that wall.
        foreach(var hit in pulse)Focus(hit.col,hit.spot,hit.direction,hit.load,area:true);
        pulse.Clear();
        if(!ground)return;
        float reach=Clamp(radius*.61f,.81f,3.71f);
        paving?.Break(point,dir,load,reach);
        GroundImpact(point,reach,load);
    }

    void ResetImpacts()
    {
        affected.Clear();single.Clear();stoneWear.Clear();spall?.Clear();SurfaceHits=0;
        if(scars?.Count>0)scars.Clear();
        foreach(var brush in removedCover)if(brush)brush.SetActive(true);
        removedCover.Clear();
        foreach(var (renderer,hadBlock) in marked)
        {
            if(!renderer)continue;
            if(!hadBlock){renderer.SetPropertyBlock(null);continue;}
            renderer.GetPropertyBlock(tint);
            tint.SetVector("_WearMark",Vector4.zero);
            tint.SetFloat("_WearBurn",0);
            renderer.SetPropertyBlock(tint);
        }
        marked.Clear();
    }
}

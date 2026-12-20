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
    readonly List<(Collider col,Vector3 spot,Vector3 direction,SpellLoad load,float distance,Structures.Seam seam)> pulse=new(48);
    readonly List<(Structures.Seam seam,Vector3 origin,Vector3 touch)> rocks=new(12);
    readonly Dictionary<Part,int> treeContacts=new();
    readonly List<Part> single=new(1);
    readonly Dictionary<Stone,float> stoneWear=new();
    readonly List<GameObject> removedCover=new();
    Spall spall;
    GroundScars scars;
    internal int DamagedPatches=>scars?.Count??0;
    internal int SurfaceHits {get;private set;}
    // A burst can touch a wall, splinters and the soil under the same
    // stone in a single frame. Emit one disturbance at that position.
    readonly (Vector3 at,float radius)[] noises=new (Vector3,float)[12];
    int noiseFrame,noiseCount;
    void Disturb(Vector3 point,SpellLoad load)
    {
        if(load.energy<=0)return;
        if(noiseFrame!=Time.frameCount){noiseFrame=Time.frameCount;noiseCount=0;}
        float radius=Clamp(4.6f+.54f*Sqrt(load.energy),5,14);
        for(int i=0;i<noiseCount;i++)
        {
            if((noises[i].at-point).sqrMagnitude>1.56f*1.56f)continue;
            if(noises[i].radius>=.9f*radius)return;
            noises[i]=(point,radius);
            Disturbed?.Invoke(point,radius);
            return;
        }
        if(noiseCount<noises.Length)noises[noiseCount++]=(point,radius);
        Disturbed?.Invoke(point,radius);
    }
    static Vector2Int Patch(Vector3 p)=>new(FloorToInt(p.x/12),FloorToInt(p.z/12));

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

    internal void Stress(Vector3 point,Vector3 dir,Surface material,SpellLoad load,GameObject obj=null)
    {
        SurfaceHits++;
        if(material!=Surface.Leaves)Disturb(point,load);
        (spall??=new Spall()).Emit(point,dir,material,load.energy,reactions?.audio);
        Score(obj,point,load,load.Burning && material!=Surface.Glass);
    }

    bool Wear(Part part,Vector3 point,Vector3 dir,SpellLoad load)
    {
        Stress(point,dir,part.material,load,part.obj);
        if(part.tree && part.crown && part.obj.transform.InverseTransformPoint(point).y>
            (part.ashSize>0?4.05f*part.ashSize:CrownHeight))
        {
            var spray=boughs.Clip(part,point,load);
            spall.Twigs(spray,dir,part.leaves,load.energy);
            if(part.leaves && load.Burning)spall.Shed(spray,dir*load.Push*4,part.obj.transform.lossyScale.x,true);
        }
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

    // A real blade contact has priority over the neighbouring slice.
    // Contact at a crown or along a tangent can miss the narrow trunk
    // entirely. In that case release the joint under the point struck.
    internal bool SlicePart(Collider target,Vector3 point,Vector3 dir,Vector3 edge,
                            Vector3 normal,Vector3 impulse,SpellLoad load)
    {
        if(!target || !byShape.TryGetValue(target,out var part) ||
            !part.obj.activeInHierarchy || load.energy<=0)return false;
        if(target==part.crown)return Focus(target,point,dir,load);
        if(part.tree && part.ashSize==0 && (!part.ownsMesh || part.hasCanopy))
        {
            var t=part.obj.transform;
            if(Vector3.Dot(normal,t.up)<0)normal=-normal;
            if(!part.original || Vector3.Dot(normal,t.up)<=.65f ||
               Vector3.Dot(t.TransformPoint(Vector3.up*CrownHeight)-point,normal)<=0)
                return Focus(target,point,dir,load);
        }
        if(!Wear(part,point,dir,load))return true;
        single.Clear();single.Add(part);
        if(Strike(point-dir*.11f,dir,edge,point.y,impulse*load.Push,single,.72f,sliceNormal:normal)==0)
        {
            single.Clear();single.Add(part);
            Strike(point,dir,edge,point.y,impulse*load.Push,single,blast:true,direct:true);
        }
        return true;
    }

    // Resolve only actual hit volumes. A fast bolt cannot consume an
    // adjacent pillar. Compound colliders count once in an area pulse.
    internal bool Focus(Collider target,Vector3 point,Vector3 dir,SpellLoad load,
                        Vector3 edge=default,bool area=false)
    {
        if(!target || !target.gameObject.activeInHierarchy || load.energy<=0)return false;
        using var strike=FieldAllocations.Focus(target,point,area);
        if(byShape.TryGetValue(target,out var part))
        {
            using var prop=FieldAllocations.In(FieldAllocations.Area.Prop);
            if(!Wear(part,point,dir,load))return true;
            single.Clear();single.Add(part);
            Strike(point,dir,Vector3.right,point.y,dir*(5*load.Push),single,blast:true,direct:true);
            return true;
        }
        if(buildings.Resolve(target,out var wall))
        {
            using var stone=FieldAllocations.In(FieldAllocations.Area.Stone);
            buildings.Wear(wall,point,dir,edge,load);
            return true;
        }
        using(FieldAllocations.In(FieldAllocations.Area.Loose))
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

    // An intact bridge, deck or upper gallery shields the soil below.
    internal static bool AboveDeck(Vector3 p,float terrain)=>p.y-terrain>.08f &&
        Physics.Raycast(p+Vector3.up*.036f,Vector3.down,p.y-terrain+.016f,1<<11,Ignore);

    partial void WaterSweep(Vector3 from,Vector3 to,float radius,SpellLoad load);
    partial void WaterImpact(Vector3 impact,float radius,SpellLoad load);
    partial void ClearWater();

    internal bool GroundImpact(Vector3 center,float radius,SpellLoad load)
    {
        using var ground=FieldAllocations.In(FieldAllocations.Area.Ground);
        if(center.z>Marches.North)return StudyImpact(center,radius,load);
        if(center.z<Marches.South || center.x<Marches.West || center.x>Marches.East)return false;
        float height=Marches.Height(center.x,center.z);
        float clearance=Abs(center.y-height);
        if(clearance>radius+.24f || AboveDeck(center,height))return false;
        var impact=center;
        center.y=height;
        var atGround=load.At(clearance/(radius+.24f));
        Disturb(center,atGround);
        float force=atGround.Against(Surface.Stone);
        float looseSoil=0;
        if(force>=102 && load.spell!=Grimoire.Crown && onEarthImpact!=null)
            radius=Max(radius,Undermine(center,Clamp(radius,1.27f,4.7f),force,out looseSoil));
        WaterImpact(impact,radius,atGround);
        using(FieldAllocations.In(FieldAllocations.Area.Scars))
            (scars??=new GroundScars()).Mark(center,radius,atGround);
        CutGrowth(center,center,Max(.82f,radius),atGround,soil:true,looseSoil:looseSoil);
        return true;
    }

    // A blast snapshots nearby colliders before cutting. It cannot hit its
    // own loose pieces, and a solid wall shields the props behind it.
    internal void Burst(Vector3 point,Vector3 dir,float radius,SpellLoad load,
                        float height=0,float cone=-1,bool ground=true,bool splitStones=true,float inner=-1,bool inward=false)
    {
        if(radius<=0 || load.energy<=0)return;
        var top=point+Vector3.up*height;
        buildings.Trim(point,top,radius,load,area:true,inner:inner,direction:dir,cone:cone);
        int count=height<=0?Physics.OverlapSphereNonAlloc(point,radius,vicinity,Solids,Ignore)
            :Physics.OverlapCapsuleNonAlloc(point,top,radius,vicinity,Solids,Ignore);
        treeContacts.Clear();
        pulse.Clear();
        void Contact(Collider col,Part part,Vector3 origin,Vector3 at,Structures.Seam seam=null)
        {
            var delta=at-origin;
            float distance=delta.magnitude;
            if(distance>radius || distance<=inner)return;
            if(cone>0 && Vector3.Dot(delta.normalized,dir)<cone)return;
            // The foremost rock can shield another stone in the same
            // MeshCollider. A trunk and its own crown are one target.
            if(distance>.19f && Physics.Raycast(origin,delta.normalized,out var block,distance-.05f,Solids,Ignore) &&
                (seam!=null || block.collider!=col) &&
                (part==null || block.collider!=part.shape && block.collider!=part.crown))return;
            bool pull=inward || load.spell is Grimoire.Orbit or Grimoire.Hole;
            var force=pull?(-delta.normalized+dir*.14f).normalized:(dir+delta.normalized*.68f).normalized;
            if(force.sqrMagnitude<.1f)force=Vector3.up;
            var hit=(col,at,force,load.spell==Grimoire.Crown?load:load.At(distance/radius),distance,seam);
            // A compound tree has a trunk and a crown. Use its closest
            // exposed surface once, independent of PhysX overlap order.
            if(part!=null && part.crown)
            {
                if(treeContacts.TryGetValue(part,out int index))
                {
                    float previous=pulse[index].distance;
                    if(distance<previous || distance==previous && col==part.shape)pulse[index]=hit;
                    return;
                }
                treeContacts.Add(part,pulse.Count);
            }
            pulse.Add(hit);
        }
        for(int i=0;i<count;i++)
        {
            var col=vicinity[i];
            if(!col || !col.enabled || !col.gameObject.activeInHierarchy)continue;
            if(!byShape.TryGetValue(col,out var part))
            {
                if(buildings.Resolve(col,out var bed))
                {
                    if(bed.rocks!=null)
                    {
                        buildings.RockContacts(bed,point,height,radius,rocks);
                        foreach(var rock in rocks)Contact(col,null,rock.origin,rock.touch,rock.seam);
                        rocks.Clear();
                        continue;
                    }
                    if(buildings.Contact(bed,point,height,radius,out var axis,out var face))
                        Contact(col,null,axis,face);
                    continue;
                }
                else if(!buildings.IsLoose(col) && paving?.Loose(col)!=true &&
                    (!splitStones || !col.attachedRigidbody))continue;
            }
            if(col is MeshCollider {convex:false} forks)
            {
                if(buildings.BranchContact(forks,point,height,radius,out var foot,out var limb))
                    Contact(col,part,foot,limb);
                continue;
            }
            var origin=point;
            if(height>0)origin.y=Clamp(col.bounds.center.y,point.y,top.y);
            Contact(col,part,origin,col.ClosestPoint(origin));
        }
        // Decide visibility before the first hole opens. PhysX does not
        // guarantee query order, so a wall must shield the same targets
        // even when the blast itself destroys that wall.
        boughs.Graze(this,point,top,radius,load,area:true,inner:inner,direction:dir,cone:cone);
        CutStudies(point,top,radius,load,area:true,inner:inner,direction:dir,cone:cone);
        if(ground && point.z<=Marches.North && point.z>=Marches.South &&
            point.x>=Marches.West && point.x<=Marches.East && AboveDeck(point,Marches.Height(point.x,point.z)))
            ground=false;
        foreach(var hit in pulse)
        {
            if(hit.seam==null)Focus(hit.col,hit.spot,hit.direction,hit.load,area:true);
            else if(buildings.Resolve(hit.col,out var bed))
                buildings.Wear(bed,hit.spot,hit.direction,default,hit.load,hit.seam);
        }
        buildings.FlushBeds();
        treeContacts.Clear();
        pulse.Clear();
        if(!ground)return;
        float reach=Clamp(radius*.61f,.81f,3.71f);
        paving?.Break(point,dir,load,reach);
        GroundImpact(point,reach,load);
    }

    void ResetImpacts()
    {
        noiseCount=0;
        ClearWater();
        affected.Clear();treeContacts.Clear();pulse.Clear();single.Clear();stoneWear.Clear();spall?.Clear();SurfaceHits=0;
        if(scars?.Count>0)scars.Clear();
        foreach(var brush in removedCover)if(brush)brush.SetActive(true);
        removedCover.Clear();
        RestoreGrowth();
        boughs.Restore();
        RestoreWear();
    }
}

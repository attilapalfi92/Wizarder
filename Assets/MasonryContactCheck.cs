using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;
using Section=Structures.Section;
using Matter=SpellLoad.Material;
using Report=System.Action<bool,string>;

internal sealed partial class Masonry
{
    // The upper lip projects toward the column while the lower half
    // remains outside. The rock's centre is not a contact point.
    internal Structures.Seam AssayOverhang()
    {
        int start=vertices.Count,first=indices.Count;
        Block(new(1.9f,0,0),new(1,3,.96f),new(.6f,.49f,.31f),2.6f);
        return new Structures.Seam(vertices,start,first,indices.Count);
    }
}

public sealed partial class Courtyard
{
    void CheckRockColumn(Vector3 site,Report check)
    {
        var m=new Masonry();
        var ledge=m.AssayOverhang();
        var other=m.PlaceAssayStone(4,0);
        var bank=m.Build("Overhanging seam",stone);
        var t=bank.transform;
        t.SetPositionAndRotation(site,Quaternion.Euler(0,24,0));
        t.localScale=new(.82f,1.23f,1.1f);
        var world=props.buildings;
        world.RegisterBed(bank,new List<Structures.Seam>{ledge,other});
        Physics.SyncTransforms();
        var start=t.TransformPoint(0,-1.44f,0);
        var high=t.TransformPoint(0,1.8f,0);
        var lip=t.TransformPoint(.6f,1.5f,0);
        var axis=t.TransformPoint(0,1.5f,0);
        float radius=.81f*t.lossyScale.x;
        var packet=new SpellLoad(Spring,SpellDamage.Spring);
        float expected=packet.At((lip-axis).magnitude/radius).Against(Matter.Rock);
        props.Burst(start,Vector3.up,radius,packet,height:high.y-start.y,ground:false);
        var section=world.Find("Overhanging seam");
        var hits=new List<(Structures.Seam seam,Vector3 origin,Vector3 touch)>();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<96;i++)world.RockContacts(section,start,high.y-start.y,radius,hits);
        timer.Stop();
        check(Abs(ledge.wear-expected)<.018f && other.wear==0 && hits.Count==1 &&
            (hits[0].origin-axis).sqrMagnitude<.00001f && (hits[0].touch-lip).sqrMagnitude<.00001f,
            $"column catches just the tilted rock lip {ledge.wear:F3}/{expected:F3}, 96 queries {timer.Elapsed.TotalMilliseconds:F3} ms");
        // Once a large rock leaves the batch it may still carry its own
        // footprint. Keep it addressable until its final support gives way.
        int revision=world.Revision;
        var inward=(t.TransformPoint(1.9f,.88f,0)-lip).normalized;
        world.Wear(section,lip,inward,Vector3.zero,new(Spring,SpellDamage.Spring,3.2f),ledge);
        world.FlushBeds();
        var block=ledge.replacement;
        check(ledge.loose && block!=null && !block.Broken && block.damage==1 && block.obj.activeSelf &&
            block.collider.sharedMesh!=block.original && !other.loose && world.Revision>revision,
            "the chipped ledge becomes a standing block with a trackable footprint");
        if(block!=null)
        {
            var chip=world.LastLoose;
            check(chip && chip.name=="Fallen Exposed stone" &&
                Painted(block.obj,out var stain,out _) && Painted(chip.gameObject,out var carried,out _) &&
                (stain-carried).sqrMagnitude<.0001f &&
                (chip.transform.TransformPoint(carried)-lip).sqrMagnitude<.0001f &&
                (block.obj.transform.TransformPoint(stain)-lip).sqrMagnitude<.0001f,
                "the rotated, scaled block and its plug retain the lip mark after changing origin");
            revision=world.Revision;
            world.Damage(block,lip,inward,Vector3.zero,block.capacity);
            check(block.Broken && !block.obj.activeSelf && !other.loose && world.Revision>revision,
                "losing the promoted block clears only its own footprint");
        }
        ResetCourt();
        check(ledge.wear==0 && !ledge.loose && ledge.replacement==null && section.collider.sharedMesh==section.original,
            "reset restores both seams and clears the overhang pressure");
        bank.SetActive(false);
    }

    // Compare the two copies in local space, then bracket the contact
    // independently against PhysX. The old bounds fallback measured zero
    // metres at this point between forks, overcharging the tree.
    float CheckWinterPressure(Breakables.Part tree,string name,Report check)
    {
        if(tree?.crown is not MeshCollider forks || !forks.gameObject.activeInHierarchy)
        {
            check(false,name+" has no bare winter tree");
            return -1;
        }
        var t=forks.transform;
        // The crown borrows all of the distant tree's vertices, including
        // those of the lower trunk. Only its referenced triangles matter.
        var vertices=forks.sharedMesh.vertices;
        var ids=forks.sharedMesh.triangles;
        var box=new Bounds(vertices[ids[0]],Vector3.zero);
        foreach(int i in ids)box.Encapsulate(vertices[i]);
        var p=t.TransformPoint(box.min+Vector3.Scale(box.size,new(.3f,.14f,.89f)));
        float size=t.lossyScale.y;
        var world=props.buildings;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        bool hit=world.BranchContact(forks,p,0,size*5,out var origin,out var face);
        double first=timer.Elapsed.TotalMilliseconds;
        float depth=(face-p).magnitude;
        if(!hit || depth<size || depth>size*4.3f)
        {
            check(false,$"{name} bare crown gap {depth:F3} m, scale {size:F2}, local {t.InverseTransformPoint(p):F3}");
            return -1;
        }
        bool Touch(float r)=>System.Array.IndexOf(Physics.OverlapSphere(p,r,1<<forks.gameObject.layer,
            QueryTriggerInteraction.Ignore),forks)>=0;
        bool physical=!Touch(depth-size*.124f) && Touch(depth+size*.124f);
        float radius=depth+size*.32f;
        var load=new SpellLoad(Spring,SpellDamage.Spring,.51f);
        float expected=load.At(depth/radius).Against(tree.material);
        float before=tree.wear;
        props.Burst(p,Vector3.up,radius,load,ground:false);
        timer.Restart();
        for(int i=0;i<64;i++)
            hit&=world.BranchContact(forks,p+Vector3.right*(size*.056f*Sin(i)),0,radius,out _,out _);
        timer.Stop();
        check(physical && hit && (origin-p).sqrMagnitude<.00001f &&
            Abs(tree.wear-before-expected)<.016f && tree.obj.activeInHierarchy,
            $"{name} fork gap {depth:F3} m, physical={physical}, wear={tree.wear-before:F3}/{expected:F3}, "+
            $"first {first:F2} ms, repeated {timer.Elapsed.TotalMilliseconds/64:F3} ms");
        return depth/size;
    }

    // Probe again after a real breach. The nearest point now belongs to
    // its jagged lip. A second impact should widen that edge, never peel
    // an unrelated course off the top of the building.
    void CheckCavity(Section wall,Vector3 centre,Report check)
    {
        var world=props.buildings;
        const float radius=2.26f;
        bool found=world.Contact(wall,centre,0,radius,out _,out var rim);
        var outward=rim-centre;
        float gap=outward.magnitude;
        check(found && gap>.16f && gap<1.82f &&
            !world.Contact(wall,centre,0,.14f,out _,out _),
            $"{wall.obj.name} has a clear centre, nearest lip {gap:F3} m away");
        if(!found || gap<.16f || gap>1.82f)return;
        float needed=(wall.material==Matter.Rock?152:96)-wall.wear+1;
        var pulse=new SpellLoad(Fracture,SpellDamage.Fracture);
        float scale=needed/pulse.At(gap/radius).Against(wall.material);
        int before=wall.damage;
        var previous=wall.collider.sharedMesh;
        props.Burst(centre,outward.normalized,radius,new(Fracture,SpellDamage.Fracture,scale),ground:false);
        Physics.SyncTransforms();
        check(wall.damage==before+1 && !wall.Broken && wall.collider.sharedMesh!=previous &&
            Abs(wall.wear-1)<.02f && !world.Contact(wall,rim,0,.087f,out _,out _),
            $"{wall.obj.name} loses only the struck rim, pressure left {wall.wear:F3}");
    }

    void CheckArchPressure(Vector3 site,Material finish,Report check)
    {
        var shape=new Masonry();
        var stone=new Color(.48f,.29f,.13f);
        shape.Block(new(-2.3f,0,0),new(1,6,.86f),stone);
        shape.Block(new(2.3f,0,0),new(1,6,.86f),stone);
        shape.Block(new(0,2.6f,0),new(3.6f,.8f,.86f),stone);
        var arch=shape.Build("Open pressure arch",finish);
        var t=arch.transform;
        t.SetPositionAndRotation(site,Quaternion.Euler(0,38,0));
        t.localScale=new(1.23f,.91f,.79f);
        var world=props.buildings;
        var lintel=world.Register(arch,5,material:Matter.Stone);
        var start=t.TransformPoint(.42f,-.26f,0);
        var face=t.TransformPoint(1.8f,-.26f,0);
        const float radius=2.54f;
        var pulse=new SpellLoad(Spring,SpellDamage.Spring);
        var screen=new GameObject("Splash shield"){layer=11};
        screen.transform.SetPositionAndRotation(t.TransformPoint(1.16f,-.26f,0),t.rotation);
        screen.AddComponent<BoxCollider>().size=new(.17f,1.48f,1.37f);
        Physics.SyncTransforms();
        props.Burst(start,t.right,radius,pulse,ground:false);
        check(lintel.wear==0 && lintel.damage==0,"a solid screen inside the arch intercepts splash");
        screen.SetActive(false);Destroy(screen);
        Physics.SyncTransforms();
        float expected=pulse.At((face-start).magnitude/radius).energy;
        props.Burst(start,t.right,radius,pulse,ground:false);
        var block=new MaterialPropertyBlock();
        arch.GetComponent<MeshRenderer>().GetPropertyBlock(block);
        var mark=block.GetVector("_WearMark");
        check(Abs(lintel.wear-expected)<.012f && mark.w>.01f &&
            (t.TransformPoint(mark)-face).sqrMagnitude<.00001f,
            $"splash reaches the rotated jamb, wear {lintel.wear:F3}/{expected:F3}, local mark {mark:F3}");

        // The column's top is just short of the lintel. Its midpoint
        // and both piers are farther from the roof than the spell radius.
        var low=t.TransformPoint(0,-1.46f,0);
        var high=t.TransformPoint(0,1.9f,0);
        var roof=t.TransformPoint(0,2.2f,0);
        expected+=pulse.At((roof-high).magnitude/1.05f).energy;
        props.Burst(low,Vector3.up,1.05f,pulse,height:high.y-low.y,ground:false);
        arch.GetComponent<MeshRenderer>().GetPropertyBlock(block);
        var next=block.GetVector("_WearMark");
        check(Abs(lintel.wear-expected)<.02f && (t.TransformPoint(next)-roof).sqrMagnitude<.00001f,
            $"a rising column reaches the underside at its top, wear {lintel.wear:F3}/{expected:F3}");
        t.SetPositionAndRotation(site+Vector3.right*.81f,Quaternion.Euler(12,-17,3));
        Physics.SyncTransforms();
        check(world.Contact(lintel,t.TransformPoint(.42f,-.26f,0),0,radius,out _,out var moved) &&
            (moved-t.TransformPoint(1.8f,-.26f,0)).sqrMagnitude<.00001f,
            "moving the arch invalidates old contact coordinates");
        ResetCourt();
        check(lintel.wear==0 && lintel.damage==0 && !arch.GetComponent<Renderer>().HasPropertyBlock(),
            "reset clears the arch and both contact marks");
        arch.SetActive(false);
    }

    void ProfileSplash(Report check)
    {
        var world=props.buildings;
        Section largest=null;
        foreach(var part in world.Originals)
            if(part.rocks==null && part.obj.activeInHierarchy && part.original.isReadable &&
                (largest==null || part.original.vertexCount>largest.original.vertexCount))largest=part;
        if(largest==null){check(false,"no ordinary building for pressure profiling");return;}
        var box=largest.collider.bounds;
        float radius=box.extents.magnitude+.12f;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        bool valid=world.Contact(largest,box.center,0,radius,out _,out var point);
        double first=timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        for(int i=0;i<32;i++)
            valid&=world.Contact(largest,box.center+Vector3.right*(Sin(i)*.07f),0,radius,out _,out _);
        timer.Stop();
        check(valid && box.SqrDistance(point)<.0001f,
            $"largest building {largest.obj.name}, {largest.original.vertexCount} vertices, "+
            $"first {first:F2} ms, 32 repeats {timer.Elapsed.TotalMilliseconds/32:F3} ms per hit");
        var gate=SunkenCrown.P(0,2,3);
        Travel(gate.x,gate.z+17,180);
        Marches.GroundView(gate);Physics.SyncTransforms();
        int before=props.SurfaceHits;
        var pressure=new SpellLoad(Orbit,SpellDamage.Orbit,.089f);
        timer.Restart();
        props.Burst(gate,Vector3.forward,14,pressure,height:8,ground:false);
        timer.Stop();
        int reached=props.SurfaceHits-before;
        first=timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        props.Burst(gate,Vector3.forward,14,pressure,height:8,ground:false);
        timer.Stop();
        check(reached>3 && props.SurfaceHits-before==reached*2,
            $"14 m column at Crown gate, {reached} contacts twice, {first:F2} / "+
            $"{timer.Elapsed.TotalMilliseconds:F2} ms, face cache {world.ContactBytes/1024} KiB");
        ResetCourt();
    }
}

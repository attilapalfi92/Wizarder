using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;
using Section=Structures.Section;
using Seam=Structures.Seam;
using Surface=SpellLoad.Material;

internal sealed partial class Structures
{
    internal bool BareSandstone(out int faces)
    {
        faces=0;
        foreach(var obj in fallen)
        {
            if(!obj || obj.name!="Fallen Exposed stone" ||
                obj.GetComponent<MeshRenderer>().sharedMaterial.shader.name!="Wizarder/Outcrop")continue;
            var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
            var tags=mesh.uv;
            var pigment=mesh.colors;
            for(int j=0;j<tags.Length;j++)
            {
                if(tags[j].x<=0)continue;
                if(pigment[j].a>.005f || pigment[j].g<.995f)return false;
                faces++;
            }
        }
        return faces>0;
    }
}

internal sealed partial class Masonry
{
    // A four-metre radius, continuous curved panel with a hollow back.
    // No vertical partitions or inner faces between its nineteen bays.
    internal void CurvedAssay()
    {
        Color ochre=new(.624f,.311f,.148f);
        Vector3 P(int i,float h,float r)
        {
            float angle=(i-9.5f)*.117f;
            return new(Sin(angle)*r,h,4-Cos(angle)*r);
        }
        for(int i=0;i<19;i++)
        {
            var centre=(P(i,0,4)+P(i+1,0,4))*.5f;
            foreach(float r in new[]{3.66f,4.34f})
                Polygon(new[]{P(i,-2,r),P(i,2,r),P(i+1,2,r),P(i+1,-2,r)},centre,ochre,-2);
            foreach(float h in new[]{-2f,2f})
                Polygon(new[]{P(i,h,3.66f),P(i,h,4.34f),P(i+1,h,4.34f),P(i+1,h,3.66f)},centre,ochre,-2);
            if(i==0 || i==18)
            {
                int e=i==0?0:19;
                Polygon(new[]{P(e,-2,3.66f),P(e,-2,4.34f),P(e,2,4.34f),P(e,2,3.66f)},centre,ochre,-2);
            }
        }
    }

    internal Seam PlaceAssayStone(float x,float z)
    {
        int start=vertices.Count,first=indices.Count;
        Block(new(x,0,z),new(1.26f,1.6f,1.26f),new(.6f,.49f,.31f));
        return new Seam(vertices,start,first,indices.Count);
    }
}

internal sealed partial class Vesper
{
    // Fix the edge pointing down for one frame of the actual contact sweep.
    internal void TestDownstroke(Vector3 grip,Spellcraft stats)
    {
        Clear();
        Press(stats);
        Cross(grip,Vector3.down,Vector3.right,Vector3.forward,2.3f);
        Clear();
    }
}

public sealed partial class Courtyard
{
    // Select the densest genuinely exposed cluster, using each bank's
    // cooked collision mesh and overlooking covered rocks under the cliff.
    Section SurveyTalus(out Ray selected)
    {
        var contacts=new List<(Seam seam,Vector3 origin,Vector3 touch)>();
        const int mask=Physics.DefaultRaycastLayers & ~(1<<12);
        selected=default;
        int best=1;
        Section choice=null;
        foreach(var bed in props.buildings.Originals)
        {
            if(bed.rocks==null || bed.original.name!="Jade talus")continue;
            foreach(var marker in bed.rocks)
            {
                var p=marker.bounds.center;
                p.y=bed.collider.bounds.max.y+9;
                var ray=new Ray(p,Vector3.down);
                if(!Physics.Raycast(ray,out var hit,60,mask,QueryTriggerInteraction.Ignore) ||
                    hit.collider!=bed.collider || hit.normal.y<.58f)continue;
                var origin=hit.point+hit.normal*.11f;
                props.buildings.RockContacts(bed,origin,0,5.34f,contacts);
                int visible=0;
                foreach(var (_,_,touch) in contacts)
                {
                    var to=touch-origin;
                    if(to.magnitude<.17f || !Physics.Raycast(origin,to.normalized,to.magnitude-.05f,mask,
                        QueryTriggerInteraction.Ignore))visible++;
                }
                if(visible<=best)continue;
                choice=bed;selected=ray;best=visible;
            }
        }
        return choice;
    }

    static bool Painted(GameObject obj,out Vector4 first,out bool burn)
    {
        var block=new MaterialPropertyBlock();
        obj.GetComponent<MeshRenderer>().GetPropertyBlock(block);
        first=block.GetVector("_WearMark");
        burn=block.GetFloat("_WearBurn")>.5f;
        return first.w>0;
    }
    static bool DistantScore(GameObject obj,float x)
    {
        var block=new MaterialPropertyBlock();
        obj.GetComponent<MeshRenderer>().GetPropertyBlock(block);
        foreach(var name in new[]{"_WearMark","_WearSecond","_WearThird","_WearFourth"})
        {
            var v=block.GetVector(name);
            if(v.w!=0 && Abs(v.x-x)<.11f)return true;
        }
        return false;
    }

    internal IEnumerator WeatheringCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool value,string description)
        {
            ok&=value;
            Debug.Log($"Weathering {value} {description}");
        }
        void Photo(string key,Vector3 eye,Vector3 look)
        {
            transform.position=eye;transform.LookAt(look);
            Capture("Weathering"+key,tick:false);
        }
        void Arrive(float x,float z)
        {
            Travel(x,z,180);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            props.reactions.Enabled=false;
            Physics.SyncTransforms();
        }
        ResetCourt();
        var world=props.buildings;
        props.reactions.Enabled=false;
        // Known spacing. Three exposed, one behind the middle boulder,
        // and one outside the radius, all in one triangle collider.
        Vector3 site=new(728,230,-1143);
        var model=new Masonry();
        var samples=new List<Seam>{model.PlaceAssayStone(0,0),model.PlaceAssayStone(-2.4f,0),
            model.PlaceAssayStone(2.4f,0),model.PlaceAssayStone(0,2.26f),model.PlaceAssayStone(8.3f,0)};
        var stack=model.Build("Strike samples",stone);
        stack.transform.position=site;
        world.RegisterBed(stack,samples);
        var bank=world.Find("Strike samples");
        Physics.SyncTransforms();
        var origin=site-Vector3.forward*2.75f;
        const float radius=5.6f;
        var weak=new SpellLoad(Spring,SpellDamage.Spring);
        int hits=props.SurfaceHits;
        props.Burst(origin,Vector3.forward,radius,weak,ground:false);
        float centre=weak.At(2.12f/radius).Against(Surface.Rock);
        float sides=weak.At(new Vector2(1.77f,2.12f).magnitude/radius).Against(Surface.Rock);
        Check(props.SurfaceHits-hits==3 && Abs(samples[0].wear-centre)<.01f &&
            Abs(samples[1].wear-sides)<.01f && Abs(samples[2].wear-sides)<.01f &&
            samples[3].wear==0 && samples[4].wear==0 && bank.damage==0 && world.BedUpdates==0,
            $"one pulse per visible face, same-bank cover and falloff {samples[0].wear:F3}/{centre:F3}, "+
            $"{samples[1].wear:F3}/{sides:F3}, behind={samples[3].wear:F3}, far={samples[4].wear:F3}");
        props.Burst(origin,Vector3.forward,radius,new(Meteor,SpellDamage.Meteor),ground:false);
        Physics.SyncTransforms();
        var ray=new Ray(origin,Vector3.forward);
        Check(bank.damage==3 && samples[0].loose && samples[1].loose && samples[2].loose &&
            !samples[3].loose && !samples[4].loose && world.BedUpdates==1 &&
            bank.collider.Raycast(ray,out var rear,6) && Abs(rear.distance-4.38f)<.02f &&
            !bank.collider.Raycast(new Ray(origin+Vector3.right*2.4f,Vector3.forward),out _,4),
            $"three independent rocks separated in {world.BedUpdates} bank rebuild, rear collision present");
        ResetCourt();
        props.reactions.Enabled=false;
        Physics.SyncTransforms();
        Check(bank.damage==0 && bank.collider.sharedMesh==bank.original && world.BedUpdates==0 &&
            samples.TrueForAll(s=>!s.loose && s.wear==0) && bank.collider.Raycast(ray,out var front,4) &&
            Abs(front.distance-2.12f)<.02f,"original bank and collision restored");
        stack.SetActive(false);
        CheckRockColumn(site,Check);
        CheckWinterPressure(props.Find("Tree"),"field",Check);
        ResetCourt();
        props.reactions.Enabled=false;

        // A player-sized wall with spaced chips. Set up the first marks
        // through the sword and advancing fracture paths, then fire real
        // travelling bolts at two different points and return to one.
        var panel=new Masonry();
        panel.Block(Vector3.zero,new(8,4,.81f),new(.49f,.36f,.25f));
        var source=world.Find("West clock pier");
        void CheckRim(Section s,string name)
        {
            var mesh=s.filter.sharedMesh;
            var tags=mesh.uv;
            var colours=mesh.colors;
            var normals=mesh.normals;
            int raw=0,edges=0;
            for(int i=0;i<tags.Length;i++)
            {
                if(tags[i].x<=0)continue;
                var c=colours[i];
                if(c.r>1.22f*c.b)raw++;
                if(normals[i].z<-.23f && normals[i].z>-.9999f)edges++;
            }
            var chip=world.LastLoose;
            Check(raw>60 && edges>12 && chip && chip.attachedRigidbody && world.IsLoose(chip),
                $"{name} has tinted cut faces, an irregular outside lip and loose collision, raw={raw}, edge={edges}");
        }
        var wall=panel.Build("Weathered panel",source.obj.GetComponent<MeshRenderer>().sharedMaterial);
        wall.transform.position=site;
        var plate=world.Register(wall,4,material:Surface.Rock);
        Physics.SyncTransforms();
        Vector3 eye=site-Vector3.forward*4.45f;
        Ray At(float x)=>new(eye+Vector3.right*x,Vector3.forward);
        Photo("Pristine",eye,site);
        var lane=At(-2.54f);
        var seen=new HashSet<Collider>();
        int start=props.SurfaceHits;
        Check(plate.collider.Raycast(lane,out var hit,5) &&
            world.Score(hit,lane.direction,Vector3.right,new(Lance,SpellDamage.Lance)) &&
            world.Sweep(At(-.84f).origin,lane.direction,Vector3.right,0,5,seen,out _,new SpellLoad(Rime,SpellDamage.Rime)) &&
            props.SurfaceHits-start==2,"stationary and sweeping impacts both leave chips");
        foreach(float x in new[]{.84f,2.54f})
        {
            var shot=At(x);
            battle.Cast(Spring,shot,shot.origin,1);
            yield return new WaitForSeconds(.32f);
        }
        yield return new WaitForSeconds(.53f);
        var block=new MaterialPropertyBlock();
        var renderer=wall.GetComponent<MeshRenderer>();
        renderer.GetPropertyBlock(block);
        float newest=block.GetVector("_WearMark").w;
        Check(plate.damage==0 && newest>.2f && block.GetVector("_WearSecond").w>.2f &&
            block.GetVector("_WearThird").w>.2f && block.GetVector("_WearFourth").w<-.2f &&
            Abs(block.GetVector("_WearFourth").x+2.54f)<.05f,
            $"four distinct strikes stored, oldest still a burn, wear={plate.wear:F2}");
        Photo("Scored",eye,site);
        ray=At(2.54f);
        battle.Cast(Spring,ray,ray.origin,1);
        yield return new WaitForSeconds(.39f);
        renderer.GetPropertyBlock(block);
        Check(!plate.Broken && plate.damage==0 && block.GetVector("_WearMark").w>newest+.05f &&
            block.GetVector("_WearFourth").w<0,"repeat hit extends one chip and preserves older marks");
        battle.Cast(Spring,ray,ray.origin,1);
        yield return new WaitForSeconds(.94f);
        Physics.SyncTransforms();
        bool open=!plate.collider.Raycast(ray,out _,5),other=plate.collider.Raycast(At(-2.54f),out _,5);
        Check(plate.damage==1 && open && other,
            $"accumulated pressure opens only the last impact site, damage={plate.damage}, " +
            $"open={open}, far solid={other}, secondary hits={world.SecondaryHits}");
        bool clear=!Physics.SphereCast(ray,.16f,out var obstruction,6,Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        Check(clear,$"a bolt clears the detached plug and both sides of the wall, " +
            $"blocker={obstruction.collider?.name}, fragment={world.LastLoose?.bounds.center:F2}");
        CheckRim(plate,"flat wall");
        renderer.GetPropertyBlock(block);
        var fresh=block.GetVector("_WearMark");
        var free=world.LastLoose;
        Check(free && Painted(free.gameObject,out var burn,out bool hot) && !hot &&
            (fresh-burn).sqrMagnitude<.0001f && !DistantScore(free.gameObject,-2.54f),
            "a punched plug carries the local chip without copying a distant burn");
        Photo("Breach",eye,site);
        CheckCavity(plate,site+Vector3.right*2.54f,Check);
        ResetCourt();
        renderer.GetPropertyBlock(block);
        Check(!renderer.HasPropertyBlock() && plate.damage==0 && plate.collider.sharedMesh==plate.original,
            "reset clears every score without replacing the original material");
        CheckRollingScar(wall,Check);
        wall.SetActive(false);

        var curve=new Masonry();
        curve.CurvedAssay();
        var arc=curve.Build("Rounded outer wall",source.obj.GetComponent<MeshRenderer>().sharedMaterial);
        arc.transform.position=site;
        var bend=world.Register(arc,5,material:Surface.Stone);
        Physics.SyncTransforms();
        Photo("Round",eye,site);
        var axis=At(.16f);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        bool struck=Physics.Raycast(axis,out var face,6) && face.collider==bend.collider &&
            props.Focus(face.collider,face.point,axis.direction,new(Spring,SpellDamage.Spring,3.1f));
        watch.Stop();
        Physics.SyncTransforms();
        var loose=world.LastLoose;
        var before=loose?loose.bounds.center:site;
        Check(struck && bend.damage==1 && !bend.collider.Raycast(axis,out _,6) &&
            bend.collider.Raycast(At(-2.56f),out _,8) && bend.collider.Raycast(At(2.56f),out _,8),
            $"rounded wall opens locally in {watch.Elapsed.TotalMilliseconds:F2}ms");
        CheckRim(bend,"rounded wall");
        yield return new WaitForSeconds(.91f);
        Physics.SyncTransforms();
        Check(loose && loose.bounds.center.y<before.y-.69f &&
            !Physics.SphereCast(axis,.24f,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),
            $"loose core cleared the rounded breach, before={before:F2}, now={loose?.bounds.center:F2}");
        Photo("RoundBreach",eye,site);
        Photo("RoundRim",site+new Vector3(-1.072f,.34f,-1.86f),site+new Vector3(.76f,.21f,0));
        bool retained=loose && Painted(loose.gameObject,out var patch,out _) &&
            ((Vector3)patch-arc.transform.InverseTransformPoint(face.point)).sqrMagnitude<.001f;
        Check(retained,"curved stone retains the mark in its own frame while falling");
        if(retained)
        {
            var chip=loose.transform;
            var scar=chip.TransformPoint(arc.transform.InverseTransformPoint(face.point));
            Photo("Shard",scar+chip.TransformDirection(new(.48f,.51f,-2.52f)),scar);
        }
        CheckCavity(bend,site+Vector3.right*.16f,Check);
        ResetCourt();
        Check(!bend.Broken && bend.filter.sharedMesh==bend.original && bend.collider.Raycast(axis,out _,6),
            "reset repairs rounded collision");
        arc.SetActive(false);
        CheckArchPressure(site,source.obj.GetComponent<MeshRenderer>().sharedMaterial,Check);
        CheckTunnels(site,Check);
        ProfileSplash(Check);

        // The outer 2 m grid has a different object name from the close.
        Arrive(792,-336);
        Vector3 ground=new(792,Marches.Height(792,-342),-342);
        Vector3 grip=ground+Vector3.up*1.47f;
        Check(Physics.SphereCast(grip,.105f,Vector3.down,out var floor,2.3f,Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore) && floor.collider.name=="Mountain ways" &&
            Marches.WaterDepth(792,-342)==0,"dry blade target on a distant terrain tile");
        blade.TestDownstroke(grip,craft);
        Marches.ApplyCraters();
        float depth=ground.y-Marches.Height(ground.x,ground.z);
        Check(depth>.09f && props.Scar(ground)>.48f &&
            Physics.Raycast(grip,Vector3.down,out var cut,3) && Abs(cut.point.y-ground.y+depth)<.04f,
            $"blade edge reached outer terrain and its collider, depth {depth:F3} m");
        ResetCourt();
        Check(Abs(Marches.Height(ground.x,ground.z)-ground.y)<.002f,"outer ground reset");

        // A swept wind edge can hit a real leaf crown without crossing
        // the trunk's slicing plane. It must apply contact exactly once.
        Breakables.Part tree=null;
        Ray branch=default;
        foreach(var p in props.Originals)
        {
            if(!p.leaves || p.obj.transform.position.x> -407 ||
                p.crown is not SphereCollider crown || !p.obj.activeInHierarchy)continue;
            float width=crown.bounds.extents.x;
            var q=crown.bounds.center+Vector3.right*(width*.68f)+Vector3.up*(width*.41f);
            var aim=new Ray(q+Vector3.forward*(width+2.4f),Vector3.back);
            if(Physics.SphereCast(aim,.32f,out var tuft,width+4,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && tuft.collider==crown && p.shape.bounds.SqrDistance(tuft.point)>3)
            {tree=p;branch=aim;break;}
        }
        if(tree!=null)
        {
            Arrive(branch.origin.x,branch.origin.z+5);
            tempest.Cast(Wind(Shear),branch,Player,branch.origin,.2f);
            yield return new WaitForSeconds(.49f);
            float expected=new SpellLoad(Shear,SpellDamage.Shear,.2f).Against(tree.material);
            Check(tree.obj.activeInHierarchy && Abs(tree.wear-expected)<.02f,
                $"wind vane catches a western branch once, wear={tree.wear:F3}/{expected:F3}");
            tempest.Cast(Wind(Shear),branch,Player,branch.origin,2);
            yield return new WaitForSeconds(.55f);
            Check(!tree.obj.activeSelf && props.Targets().Exists(p=>p.body && p.leaves && p.crown &&
                (p.obj.transform.position-tree.obj.transform.position).sqrMagnitude<36),
                "stronger wind through the same leaves releases trunk and crown");
            ResetCourt();
            Check(tree.obj.activeSelf && tree.wear==0,"western tree reset");
        }
        else Check(false,"western crown specimen");

        var talus=SurveyTalus(out var drop);
        if(talus!=null)
        {
            Arrive(drop.origin.x,drop.origin.z+13);
            Physics.Raycast(drop,out var top,60);
            var target=top.point;
            var camera=target+new Vector3(-12,14,7);
            Photo("Talus",camera,target);
            battle.Cast(Meteor,drop,drop.origin,1.84f);
            yield return new WaitForSeconds(2.51f);
            Check(talus.damage>=2 && talus.damage<talus.rocks.Count &&
                talus.rocks.TrueForAll(s=>!s.loose || s.bounds.SqrDistance(battle.Contact)<12*12) &&
                talus.collider.sharedMesh!=talus.original,
                $"real meteor at {battle.Contact:F1} released {talus.damage}/{talus.rocks.Count} eastern boulders");
            Check(world.BareSandstone(out int sample),
                $"fresh fracture vertices retain sandstone and shed the snow mask, tested {sample}");
            Photo("TalusCut",camera,target);
            ResetCourt();
            Check(talus.collider.sharedMesh==talus.original && talus.rocks.TrueForAll(s=>!s.loose && s.wear==0),
                "eastern talus rebuilt");
        }
        else Check(false,"exposed eastern boulders");
        Debug.Log($"Weathering check passed={ok}");
        Application.Quit(ok?0:1);
    }
}

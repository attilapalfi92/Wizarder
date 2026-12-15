using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Exercise the real scene, independently of frame rate and render load.
public sealed partial class Courtyard
{
    IEnumerator PhysicsCheck()
    {
        yield return null;
        try { Application.Quit(CheckPhysicsScene()?0:1); }
        catch(System.Exception error)
        {
            Debug.LogException(error);
            Application.Quit(1);
        }
    }
    bool CheckPhysicsScene()
    {
        Physics.simulationMode=SimulationMode.Script;
        const float dt=.02f;
        double peakWork=0;
        var work=new System.Diagnostics.Stopwatch();
        var timings=new List<double>(1024);
        var total=new System.Diagnostics.Stopwatch();
        bool profiling=false;
        void Step(int count)
        {
            Physics.SyncTransforms();
            for(int i=0;i<count;i++)
            {
                total.Restart();
                Physics.Simulate(dt);
                work.Restart();
                props.buildings.Tick();
                work.Stop();
                total.Stop();
                timings.Add(total.Elapsed.TotalMilliseconds);
                if(profiling && timings.Count%25==0)
                {
                    double ms=0;
                    for(int n=timings.Count-25;n<timings.Count;n++)ms+=timings[n];
                    Debug.Log($"Collapse frame {timings.Count} avg={ms/25:F3} awake={props.buildings.AwakeBlocks()} released={props.buildings.ReleasedBlocks}");
                }
                peakWork=System.Math.Max(peakWork,work.Elapsed.TotalMilliseconds);
            }
        }
        bool ok=true;
        void Verify(bool passed,string note)
        {
            ok &= passed;
            Debug.Log($"Physics {passed} {note}");
        }

        // Same shape, same pulse, different mass. Check free fall and
        // settling on actual courtyard paving, with no artificial floor.
        Rigidbody Sample(float x,float mass,PhysicsMaterial surface)
        {
            var go=new GameObject("Drop");
            go.transform.position=new Vector3(x,2.25f,-3);
            var box=go.AddComponent<BoxCollider>();
            box.size=Vector3.one*.5f;
            box.sharedMaterial=surface;
            return Debris.Body(box,mass);
        }
        var light=Sample(-2,12,Debris.Wood);
        var heavy=Sample(2,294,Debris.Stone);
        foreach(var body in new[]{light,heavy})
            Debris.Strike(body,body.worldCenterOfMass,Vector3.forward*4);
        float wood=light.linearVelocity.z,rock=heavy.linearVelocity.z;
        Step(20);
        Verify(wood>rock*1.5f && rock>0 && Mathf.Abs(heavy.position.y-1.426f)<.02f &&
            Mathf.Abs(light.position.y-heavy.position.y)<.01f,$"equal pulse wood={wood:F2} stone={rock:F2} drop y={heavy.position.y:F3}");
        Step(180);
        Verify(heavy.IsSleeping() && light.IsSleeping() && Mathf.Abs(heavy.position.y-.25f)<.025f &&
            light.position.z>heavy.position.z,$"settled wood={light.position} stone={heavy.position}");
        foreach(var body in new[]{light,heavy}){body.gameObject.SetActive(false);Destroy(body.gameObject);}

        ResetCourt();
        var original=pieces[0];
        float mass=original.body.mass;
        var contact=new Vector3(0,1.62f,0);
        original.Split(new Plane(Vector3.up,contact),Vector3.right*6.8f+Vector3.up*.82f,pieces);
        pieces.Remove(original);
        var top=pieces[1].body;
        Verify(Mathf.Abs(top.mass+pieces[0].body.mass-mass)<.02f && mass>10000 &&
            top.linearVelocity.y<.7f,$"monument kg={mass:F1} top kg={top.mass:F1} velocity={top.linearVelocity}");
        Step(35);
        Capture("StoneSlide");
        Step(315);
        Verify(top.worldCenterOfMass.x>1 && top.worldCenterOfMass.y<1.4f && top.linearVelocity.magnitude<.15f,
            $"monument rest={top.worldCenterOfMass} speed={top.linearVelocity.magnitude:F3}");
        Capture("StoneRest");
        var old=pieces[1];
        top.angularVelocity=Vector3.up*2;
        top.linearVelocity=Vector3.right;
        var previousCenter=top.worldCenterOfMass;
        float previousMass=top.mass;
        var plane=new Plane(Vector3.forward,previousCenter);
        bool recut=old.Split(plane,Vector3.zero,pieces);
        Verify(recut && Mathf.Abs(pieces[2].body.mass+pieces[3].body.mass-previousMass)<.03f &&
            Vector3.Distance(pieces[2].body.linearVelocity,Vector3.right+Vector3.Cross(Vector3.up*2,
                pieces[2].body.worldCenterOfMass-previousCenter))<.01f,$"rotating recut={recut} kg={previousMass:F1} left={pieces[^1].body.mass:F1} right={pieces[^2].body.mass:F1} velocity={pieces[^2].body.linearVelocity}");

        ResetCourt();
        foreach(string name in new[]{"Gaslight","Lantern","Barrel","Sentinel","Plinth","Lion","Moss","Coffer","Log","Ladder"})
        {
            var part=props.Find(name);
            var sentinel=props.Find("Sentinel");
            var center=part.shape.bounds.center;
            props.Strike(center-Vector3.forward*2,Vector3.forward,Vector3.right,center.y,Vector3.right*5,
                new List<Breakables.Part>{part});
            var loose=props.Targets().Find(p=>!p.original && p.body && p.obj.name==name);
            Verify(!part.obj.activeSelf && loose!=null && loose.shape.bounds.size.sqrMagnitude>0 &&
                (name!="Plinth" || !sentinel.obj.activeSelf),
                $"{name} kg={part.mass:F1} loose kg={loose?.mass:F1} velocity={loose?.body.linearVelocity}");
            Step(20);
            ResetCourt();
        }

        // Use a clear fall line. The two courtyard trees are beside
        // railings, and close neighbours can legitimately catch a crown.
        var targets=props.Targets();
        var isolated=targets.Find(p=>p.tree && p.obj.layer==8 && !targets.Exists(q=>q!=p && q.tree &&
            Vector3.Distance(p.obj.transform.position,q.obj.transform.position)<13));
        foreach(var tree in new[]{isolated,props.Find("Amber ash")})
        {
            var at=tree.obj.transform.position+Vector3.up*1.2f;
            var ray=new Ray(at+Vector3.right*2,Vector3.left);
            tree.shape.Raycast(ray,out var hit,4);
            var trunkWatch=System.Diagnostics.Stopwatch.StartNew();
            props.HitTree(hit.collider,hit.point,ray.direction);
            trunkWatch.Stop();
            Debug.Log($"Trunk cut {tree.obj.name} {trunkWatch.Elapsed.TotalMilliseconds:F2} ms");
            var woodPart=props.Targets().Find(p=>p.tree && p.body);
            var trunk=woodPart.body;
            float lift=trunk.linearVelocity.y;
            transform.position=at+new Vector3(-2,5,-9);
            transform.LookAt(at+new Vector3(-2,1.3f,0));
            Step(32);
            float tilt=Vector3.Angle(trunk.rotation*Vector3.up,Vector3.up);
            Capture("Tip"+tree.obj.name);
            Step(568);
            float final=Vector3.Angle(trunk.rotation*Vector3.up,Vector3.up);
            Capture("Rest"+tree.obj.name);
            Verify(!tree.obj.activeSelf && lift<.9f && tilt>3 && final>45 && trunk.linearVelocity.magnitude<.2f,
                $"{tree.obj.name} kg={trunk.mass:F0} lift={lift:F2} tilt={tilt:F1} final={final:F1} speed={trunk.linearVelocity.magnitude:F2}");
            ResetCourt();
            Verify(tree.shape.Raycast(ray,out _,4) && !woodPart.obj.activeSelf,"restored standing tree");
        }

        int tiles=paving.Break(new Vector3(0,0,-3),Vector3.forward);
        Step(12);
        transform.LookAt(new Vector3(0,0,-3));
        Capture("PavingLift");
        Step(190);
        var chips=GameObject.Find("Broken cobbles").GetComponent<Rigidbody>();
        Verify(tiles>0 && chips.mass>20 && chips.linearVelocity.magnitude<.1f,$"pavers={tiles} chip kg={chips.mass:F1} speed={chips.linearVelocity.magnitude:F2}");
        ResetCourt();
        var tower=props.buildings.Find("Tower");
        var buildings=props.buildings;
        void BringDown(Structures.Section foot,Vector3 direction)
        {
            var b=foot.collider.bounds;
            var face=b.center-Vector3.Scale(direction,b.extents);
            var damageTimer=new System.Diagnostics.Stopwatch();
            for(int j=0;j<foot.capacity;j++)
            {
                damageTimer.Restart();
                buildings.Damage(foot,face+Vector3.up*(j%2),direction,Vector3.zero);
                damageTimer.Stop();
                Debug.Log($"Tower hit {j+1} took {damageTimer.Elapsed.TotalMilliseconds:F2} ms");
            }
        }
        BringDown(tower,Vector3.forward);
        Verify(!tower.obj.activeSelf && !tower.above[0].obj.activeSelf && buildings.FallingCount>0,"failed support");
        ResetCourt();
        Verify(tower.obj.activeSelf && tower.collider.sharedMesh==tower.original && buildings.FallingCount==0 &&
            Physics.Raycast(transform.position,transform.forward,out var target,9) && target.rigidbody==pieces[0].body,
            "restored tower and monument colliders");

        // Two actual landmark towers. Only the western one receives a cast.
        Vector3 Base(float x)=>new(x,Marches.Height(x,-72)-.55f,-72);
        var west=buildings.Find("Tower",Base(-67));
        var east=buildings.Find("Tower",Base(-53));
        int DamageAbove(Structures.Section floor)
        {
            int count=floor.damage;
            foreach(var next in floor.above)count+=DamageAbove(next);
            return count;
        }
        bool DirectHit(Structures.Section floor)=>floor.struckByTower || floor.above.Exists(DirectHit);
        mage.Pose(walker.transform.position,yaw,0,10,false,0,0);
        transform.position=Base(-60)+new Vector3(1,16,-34);
        transform.LookAt(Base(-60)+Vector3.up*16);
        Capture("TowerPair");
        BringDown(west,Vector3.right);
        Verify(DamageAbove(east)==0,"neighbour intact before contact");
        peakWork=0;
        timings.Clear();
        profiling=true;
        for(int j=0;j<6;j++)
        {
            Step(11);
            Debug.Log($"Tower tilt={buildings.Tip:F1} eastern damage={DamageAbove(east)} blocks={buildings.ReleasedBlocks}");
        }
        Capture("TowerFall");
        for(int i=0;i<60;i++)
        {
            Step(5);
            if(i%10==0)Debug.Log($"Fall {i} moving={buildings.FallingCount} secondary={buildings.SecondaryHits} blocks={buildings.ReleasedBlocks} east={DamageAbove(east)}");
            if(DamageAbove(east)>0)break;
        }
        Capture("TowerContact");
        Step(72);
        buildings.SimulateDust(72*dt);
        Capture("TowerBreak");
        Step(528);
        profiling=false;
        timings.Sort();
        Debug.Log($"Tower pair physics + destruction {timings.Count} steps p50={timings[timings.Count/2]:F3} p95={timings[timings.Count*95/100]:F3} p99={timings[timings.Count*99/100]:F3} max={timings[^1]:F3} ms");
        buildings.SimulateDust(3);
        Capture("TowerRest");
        Verify(DirectHit(east) && buildings.SecondaryHits>0 && DamageAbove(east)>0 && buildings.FallingCount==0 && buildings.ReleasedBlocks>30,
            $"impact chain direct={DirectHit(east)} east={DamageAbove(east)} secondary={buildings.SecondaryHits} blocks={buildings.ReleasedBlocks} moving={buildings.FallingCount} peak work={peakWork:F2} ms");
        Verify(buildings.ResidualKg<.5f && buildings.EffectsReady,$"mass balance error={buildings.ResidualKg:F3} kg and impact effects loaded");
        ResetCourt();
        Verify(DamageAbove(east)+DamageAbove(west)==0 && buildings.ReleasedBlocks==0 && buildings.SecondaryHits==0,"restored tower pair");
        var testBody=Sample(0,60,Debris.Wood);
        var here=testBody.worldCenterOfMass;
        Debris.Strike(testBody,here+Vector3.up*.25f,Vector3.right*3);
        float edgeSpin=testBody.angularVelocity.z;
        testBody.angularVelocity=Vector3.zero;
        testBody.linearVelocity=Vector3.zero;
        Debris.Strike(testBody,here-Vector3.up*.25f,Vector3.right*3);
        Verify(edgeSpin<0 && testBody.angularVelocity.z>0,"opposite torque from opposite contact points");
        testBody.gameObject.SetActive(false);
        Destroy(testBody.gameObject);

        // Walk the same distance into a light crate and a stone block.
        float Nudge(float kg,PhysicsMaterial surface)
        {
            var obstacle=Sample(0,kg,surface);
            obstacle.position=walker.transform.position+new Vector3(0,.24f,.68f);
            Step(2);
            float z=obstacle.position.z;
            walker.Move(Vector3.forward*.32f);
            Step(8);
            float travel=obstacle.position.z-z;
            obstacle.gameObject.SetActive(false);
            Destroy(obstacle.gameObject);
            ResetCourt();
            return travel;
        }
        float crate=Nudge(12,Debris.Wood),slab=Nudge(294,Debris.Stone);
        Verify(crate>.005f && slab<.005f,$"walking contact wood={crate:F3} stone={slab:F3}");

        var barrel=props.Find("Barrel");
        var lantern=props.Targets().Find(p=>p.light==6);
        var start=barrel.body.position;
        var lightStart=lantern.body.position;
        Debris.Strike(barrel.body,barrel.body.worldCenterOfMass,Vector3.right*3.8f);
        Step(160);
        props.TrackLanterns();
        float shift=Vector3.Distance(start,barrel.body.position);
        Vector3 glow=Shader.GetGlobalVectorArray("_Lanterns")[2];
        Verify(shift>.1f && barrel.obj.activeSelf && lantern.body.position.y<lightStart.y-.4f &&
            Vector3.Distance(glow,lantern.body.worldCenterOfMass)<.4f,
            $"intact barrel movement={shift:F2} lantern height={lantern.body.position.y:F2} glow={glow}");
        ResetCourt();
        Verify(Vector3.Distance(barrel.body.position,start)<.001f && barrel.body.IsSleeping() &&
            Vector3.Distance(lantern.body.position,lightStart)<.001f,"restored barrel, lantern and sleep");

        var hunt=props.hunt;
        var small=hunt.At(1);
        var large=hunt.At(3);
        Travel(0,-22,180);
        hunt.Hit(small.hitbox,30,Vector3.back);
        hunt.Hit(large.hitbox,30,Vector3.back);
        Verify(small.drift.z<large.drift.z && large.drift.z<0,$"recoil light={small.drift.z:F2} heavy={large.drift.z:F2}");
        for(int index=0;index<CreatureArt.Catalog.Length;index++)
        {
            var mob=hunt.At(index);
            hunt.Hit(mob.hitbox,mob.hp,Vector3.back);
        }
        Step(100);
        Verify(hunt.Kills==CreatureArt.Catalog.Length && hunt.ActiveRemains==88,"bounded debris after simultaneous kills across the bestiary");
        ResetCourt();
        Verify(small.drift==Vector3.zero && large.drift==Vector3.zero && hunt.ActiveRemains==0,"actor reset");
        Debug.Log($"Physics check passed={ok}");
        return ok;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Masonry
{
    internal Structures.Seam FootingStone(Vector3 ground,float flare)
    {
        int start=vertices.Count,first=indices.Count;
        Block(ground+Vector3.up*1.4f,new(1,3,1),Color.gray,flare);
        return new Structures.Seam(vertices,start,first,indices.Count);
    }
}

internal sealed partial class Structures
{
    internal int ScoredBlocks()
    {
        int count=0;
        var paint=new MaterialPropertyBlock();
        foreach(var block in blocks)
        {
            if(block==null || !block.renderer.HasPropertyBlock())continue;
            block.renderer.GetPropertyBlock(paint);
            if(paint.GetVector("_WearMark").w>0)count++;
        }
        return count;
    }
}

// Isolate excavation from direct spell damage. The same force and scar
// path as a Meteor impact is used, but no radial attack strikes the props.
public sealed partial class Courtyard
{
    internal IEnumerator SupportCheck()
    {
        yield return null;
        bool passed=false;
        var generated=new List<Mesh>();
        var restored=new List<Breakables.Part>();
        var saved=Physics.simulationMode;
        try
        {
            Physics.simulationMode=SimulationMode.Script;
            passed=CheckSupport();
            passed&=CheckUproots(generated,restored);
            passed&=CheckCanopies(generated);
        }
        finally{Physics.simulationMode=saved;}
        // Deferred Unity destruction runs at the end of the frame.
        yield return null;
        bool clean=generated.Count>0 && generated.TrueForAll(mesh=>!mesh) &&
            restored.TrueForAll(p=>p.obj.activeSelf && p.mesh && p.mesh.vertexCount>0 && p.crown &&
                p.obj.GetComponent<MeshFilter>().sharedMesh==p.mesh);
        passed&=clean;
        Debug.Log($"Timber {clean} reset preserved original trees and released all tracked cuts");
        Debug.Log($"Support check passed={passed}");
        Application.Quit(passed?0:1);
    }

    bool CheckSupport()
    {
        ResetCourt();
        var buildings=props.buildings;
        bool ok=true;
        void Verify(bool pass,string what)
        {
            Debug.Log($"Support {pass} {what}");
            ok&=pass;
        }
        // A natural deposit may have been completely buried at build
        // time. Every directed edge must have a mate once it is exposed.
        int sealedRocks=0,defects=0;
        var open=new HashSet<ulong>();
        var triangles=new List<int>();
        void Edge(int a,int b)
        {
            if(!open.Remove((ulong)b<<32 | (uint)a) && !open.Add((ulong)a<<32 | (uint)b))defects++;
        }
        foreach(var bed in buildings.Originals)
        {
            if(bed.rocks==null || bed.original.name!="Bedrock")continue;
            bed.original.GetTriangles(triangles,0);
            foreach(var root in bed.rocks)
            {
                open.Clear();
                for(int i=root.first,end=i+root.length;i<end;i+=3)
                {
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    Edge(a,b);Edge(b,c);Edge(c,a);
                }
                if(open.Count==0)sealedRocks++;
                defects+=open.Count;
            }
        }
        Verify(sealedRocks>100 && defects==0,$"{sealedRocks} sealed natural deposits, {defects} unmatched edges");
        static Vector3 Floor(Vector3 p)=>new(p.x,Marches.Height(p.x,p.z),p.z);
        void Approach(Vector3 p)
        {
            Travel(p.x+3,p.z+13,180);
            Physics.SyncTransforms();
        }
        bool Dig(Vector3 p,float radius=4.7f,float power=2)
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();
            var hit=props.GroundImpact(Floor(p),radius,new(Grimoire.Meteor,SpellDamage.Meteor,power));
            double work=timer.Elapsed.TotalMilliseconds;
            Marches.ApplyCraters();
            Debug.Log($"Excavation {p:F1} supports and scars={work:F2} ms terrain={timer.Elapsed.TotalMilliseconds-work:F2} ms");
            return hit;
        }
        void Steps(int count)
        {
            Physics.SyncTransforms();
            for(int i=0;i<count;i++)
            {
                Physics.Simulate(.02f);
                buildings.Tick();
            }
        }
        var samples=props.CoverSamples();
        var heights=new List<Vector3>();
        var barrel=props.Find("Barrel");
        foreach(var item in samples)
        {
            if(item==null){Verify(false,"missing field sample");continue;}
            if(item.name is not ("Flowers" or "Forest" or "Gravel" or "Marigold"))continue;
            var p=Floor(item.at);
            Approach(p);
            heights.Clear();
            for(int i=-28;i<=28;i++)
            for(int j=-28;j<=28;j++)
                heights.Add(Floor(p+new Vector3(i*.391f,0,j*.391f)));
            bool loose=item.name=="Flowers" && barrel?.body;
            float initial=0;
            if(loose)
            {
                var body=barrel.body;
                body.position=p+Vector3.up*.12f;
                body.rotation=Quaternion.identity;
                body.linearVelocity=body.angularVelocity=Vector3.zero;
                Physics.SyncTransforms();
                body.Sleep();
                initial=body.position.y;
            }
            bool reached=Dig(p);
            int lowered=0,hanging=0;
            foreach(var q in heights)
            {
                if(q.y-Floor(q).y<.074f)continue;
                lowered++;
                if(props.Scar(q)<.53f)hanging++;
            }
            Verify(reached && item.gone() && lowered>240 && hanging==0 &&
                props.Scar(p+Vector3.right*13)<.02f && DrawnScar(p)>.53f,
                $"{item.name} cleared by soil loss at {p:F2} lowered={lowered} hanging={hanging}");
            if(item.name=="Flowers")
            {
                bool woke=loose && !barrel.body.IsSleeping();
                Steps(52);
                Verify(woke && barrel.body.position.y<initial-.55f,
                    "a sleeping barrel wakes and falls into the new hollow");
            }
            if(item.name is "Forest" or "Flowers")
            {
                if(item.name=="Forest")Steps(148);
                // The wildflowers sit below a steep bank. Keep the view
                // over the crater instead of pushing into the hillside.
                var eye=p+(item.name=="Forest"?new Vector3(-3.2f,7.1f,10.3f):new Vector3(-1.1f,14.7f,2.7f));
                eye.y=Max(eye.y,Marches.Height(eye.x,eye.z)+3);
                transform.position=eye;
                transform.LookAt(p-Vector3.up*.53f);
                Capture("Support"+item.name,tick:false);
            }
        }

        // A small, shallow outcrop shares a mesh with untouched stones.
        Structures.Section bank=null;
        Structures.Seam pebble=null,neighbour=null;
        float best=float.MaxValue;
        foreach(var section in buildings.Originals)
        {
            if(section.rocks==null || section.rocks.Count<2)continue;
            foreach(var seam in section.rocks)
            {
                var b=seam.bounds;
                if(seam.loose || b.size.sqrMagnitude>=best || !section.obj.activeInHierarchy ||
                    props.Scar(b.center)>.01f || Marches.WaterDepth(b.center.x,b.center.z)>.02f)continue;
                var other=section.rocks.Find(s=>!s.loose && (s.bounds.center-b.center).sqrMagnitude>21*21);
                if(other==null)continue;
                best=b.size.sqrMagnitude;
                bank=section;pebble=seam;neighbour=other;
            }
        }
        if(bank==null)Verify(false,"could not locate a paired natural outcrop");
        else
        {
            var p=Floor(pebble.bounds.center);
            Approach(p);
            Verify(Dig(p) && pebble.loose && !neighbour.loose && bank.collider.sharedMesh!=bank.original,
                $"the unsupported stone at {p:F2} detaches without removing the bank");
        }

        var ash=props.Find("Amber ash");
        if(ash==null)Verify(false,"could not locate a standing ash");
        else
        {
            var p=ash.obj.transform.position;
            Approach(p);
            Verify(Dig(p) && !ash.obj.activeSelf && props.Targets().Exists(
                t=>t.body && t.leaves && (t.obj.transform.position-p).sqrMagnitude<1),
                "the ash carries its branches when roots let go");
        }

        // This beam is wider than a single crater. A crater at either
        // end must leave the supported end intact until a second hit.
        bool Bridge()
        {
            for(int z=-95;z>=-220;z-=5)
            for(int x=-145;x<145;x+=6)
            {
                var p=Floor(new(x,0,z));
                float low=p.y,high=p.y;
                for(int i=-4;i<=4;i++)
                for(int j=-1;j<=1;j++)
                {
                    float h=Marches.Height(x+i,z+j*.5f);
                    low=Min(h,low);high=Max(h,high);
                }
                if(high-low>.23f || Marches.WaterDepth(x,z)>.01f ||
                    Physics.CheckBox(p+Vector3.up*1.8f,new(4.4f,1.49f,.85f),Quaternion.identity))continue;
                var beam=new Masonry();
                beam.Block(new(x,low+.46f,z),new(8,1,1),Color.gray);
                var support=buildings.Register(beam.Build("Long footing",stone),4);
                var cap=new Masonry();
                cap.Block(new(x,low+1.16f,z),new(8,.4f,1.2f),Color.gray);
                var ledge=buildings.Register(cap.Build("Overhanging trim",stone),2,support);
                Approach(p);
                var offset=Vector3.right*2.11f;
                if(!Dig(p-offset,1.91f,1) || support.Broken || ledge.Broken)return false;
                return Dig(p+offset,1.91f,1) && support.Broken && ledge.Broken;
            }
            return false;
        }
        Verify(Bridge(),"a broad beam and its trim fall only after losing both ends");

        var west=Floor(new(-67,0,-72));
        var east=Floor(new(-53,0,-72));
        Approach(west);
        var tower=buildings.Find("Tower",west-Vector3.up*.55f);
        var twin=buildings.Find("Tower",east-Vector3.up*.55f);
        Verify(tower!=null && twin!=null && Dig(west,4.7f,3) && tower.Broken && !twin.Broken &&
            buildings.FallingCount>0,"loss of the tower foot tips its stack and leaves its neighbour intact");

        Physics.SyncTransforms();
        bool StrikeStack()
        {
            var moving=GameObject.Find("Falling Belfry")?.GetComponent<BoxCollider>();
            if(!moving || !buildings.IsLoose(moving))return false;
            var body=moving.attachedRigidbody;
            if(!body || body.angularVelocity.sqrMagnitude<.001f)return false;
            float mass=body.mass;
            var start=moving.bounds.center+Vector3.forward*(moving.bounds.extents.z+.17f);
            if(!Physics.Raycast(start,Vector3.back,out var hit,.45f,1<<13) || hit.collider!=moving)return false;
            if(!props.Focus(moving,hit.point,Vector3.back,new(Grimoire.Spring,SpellDamage.Spring)))return false;
            buildings.Tick();
            Verify(Painted(moving.gameObject,out var chip,out _) &&
                ((Vector3)chip-moving.transform.InverseTransformPoint(hit.point)).sqrMagnitude<.001f,
                "a tipping belfry records damage at the moving point of contact");
            if(!moving.gameObject.activeInHierarchy || !buildings.IsLoose(moving))return false;
            int initial=buildings.ReleasedBlocks;
            props.Burst(start,Vector3.back,.73f,new(Grimoire.Crush,SpellDamage.Crush),
                ground:false,splitStones:false);
            for(int j=0;j<4 && moving.gameObject.activeSelf;j++)buildings.Tick();
            return !moving.gameObject.activeSelf && !buildings.IsLoose(moving) &&
                buildings.ReleasedBlocks>initial && body.mass<mass && body.gameObject.activeSelf;
        }
        Verify(StrikeStack(),"a moving belfry resists a bolt then fractures first under a strong blast");
        int chipped=buildings.ScoredBlocks();
        Verify(chipped>0 && chipped<buildings.ReleasedBlocks,
            $"only nearby falling masonry is scored, {chipped}/{buildings.ReleasedBlocks} blocks");

        ResetCourt();
        Verify(buildings.ScoredBlocks()==0,"reset clears pooled masonry scoring");
        Physics.SyncTransforms();
        bool restored=props.DamagedPatches==0 && buildings.FallingCount==0 &&
            tower!=null && !tower.Broken && ash!=null && ash.obj.activeInHierarchy &&
            bank!=null && !pebble.loose && bank.collider.sharedMesh==bank.original &&
            Abs(west.y-Floor(west).y)<.005f;
        foreach(var item in samples)restored&=item!=null && !item.gone();
        Verify(restored,"reset restores rooted plants, rock seams, tower bearings and soil");

        // A road must not hold up an arch. Leave its centre intact while
        // excavating the two actual piers in separate strikes.
        var gate=buildings.Find("Gate of twelve drops",SunkenCrown.P(0,0,6));
        var first=buildings.Find("Caravan arch",SunkenCrown.P(27,0,36));
        var side=buildings.Find("Caravan arch",SunkenCrown.P(39,0,137));
        bool Undercut(Structures.Section arch,Structures.Section neighbour,string label)
        {
            if(arch==null || neighbour==null || arch.Broken || neighbour.Broken)return false;
            var p=arch.obj.transform.position;
            var offset=arch.obj.transform.right*5.65f;
            Approach(p);
            bool seated=Dig(p-offset,2.58f,1.82f) && !arch.Broken && !neighbour.Broken;
            bool dropped=Dig(p+offset,2.58f,1.82f) && arch.Broken && !arch.obj.activeSelf && !neighbour.Broken;
            float road=p.y-Floor(p).y,left=p.y-Floor(p-offset).y,right=p.y-Floor(p+offset).y;
            Debug.Log($"Foundations {label} one pier={seated} released={dropped} remaining road delta={road:F3} m, cuts={left:F2}, {right:F2} m");
            return seated && dropped && Abs(road)<.12f && left>.52f && right>.52f;
        }
        var trial=SunkenCrown.P(-8,0,18);
        var frame=new Masonry();
        for(int end=-1;end<=1;end+=2)
            frame.Block(new(5.65f*end,1.49f,0),new(1.31f,3.12f,1.22f),Color.gray);
        frame.Block(new(0,3.38f,0),new(12.6f,1,1.24f),Color.gray);
        var pair=frame.Build("Split footing",stone);
        pair.transform.SetPositionAndRotation(trial,Quaternion.Euler(0,31,0));
        var test=buildings.Register(pair,4);
        var ceiling=new Masonry();
        ceiling.Block(new(0,5.06f,0),new(13,.65f,1.38f),Color.gray);
        var deck=ceiling.Build("Independent ceiling",stone);
        deck.transform.SetPositionAndRotation(trial,pair.transform.rotation);
        var high=buildings.Register(deck,3);
        Verify(Undercut(test,high,"diagonal lintel"),"a diagonal two-foot lintel falls without taking an independent ceiling");
        Verify(Undercut(first,side,"Crown outer court"),"the full-size Crown arch loses its actual piers separately");
        Verify(Undercut(side,gate,"Crown side court"),"the turned Crown arch falls without disturbing the raised entrance");
        var road=SunkenCrown.P(0,0,6);
        Approach(road);
        Verify(gate!=null && Dig(road,2.58f,1.82f) && !gate.Broken && road.y-Floor(road).y>.52f,
            "digging the road beneath the raised entrance does not disturb the arch");
        ResetCourt();
        bool Full(Structures.Section s)=>s!=null && s.obj.activeSelf && !s.Broken && s.collider.sharedMesh==s.original;
        Verify(Full(test) && Full(first) && Full(side) && Full(gate) && Full(high) && Abs(road.y-Floor(road).y)<.005f,
            "reset restores both full-size arches, the test lintel and road");

        // Both stones share one collider. The narrow base disappears
        // while untouched soil remains directly below its wide shoulder.
        var shelf=new Masonry();
        var lip=shelf.FootingStone(trial,8.4f);
        var far=shelf.FootingStone(trial+Vector3.right*9,1);
        var outcrop=shelf.Build("Footing samples",stone);
        buildings.RegisterBed(outcrop,new(){lip,far});
        var batch=buildings.Find("Footing samples");
        Approach(trial);
        var corner=trial+new Vector3(4,0,4);
        float previous=Floor(corner).y;
        Verify(Dig(trial,1.91f,1) && lip.loose && !far.loose && !batch.Broken &&
            Abs(Floor(corner).y-previous)<.001f && trial.y-Floor(trial).y>.55f,
            "off-centre soil cannot suspend a flared rock, the neighbouring seam stays seated");
        ResetCourt();
        Verify(!lip.loose && !far.loose && Full(batch),"reset restores the two rock footings and shared hull");
        outcrop.SetActive(false);
        return ok;
    }
}

using System.Collections;
using UnityEngine;
using static Grimoire;
using Surface=SpellLoad.Material;

// Isolate impact timing and material response from combat rewards and saves.
public sealed partial class Courtyard
{
    IEnumerator RuinCheck()
    {
        yield return null;
        ResetCourt();
        bool ok=true;
        void Verify(bool result,string label)
        {
            Debug.Log($"Ruin {result} {label}");
            ok&=result;
        }
        var walls=props.buildings;
        var root=new GameObject("Assay of materials");
        Vector3 site=new(0,220,17);
        Structures.Section Plate(string id,int x,Surface material,Structures.Section below=null)
        {
            var model=new Masonry();
            model.Block(Vector3.zero,new(7,4,.92f),new Color(.43f,.32f,.21f));
            var go=model.Build(id,stone);
            go.transform.SetParent(root.transform,false);
            go.transform.position=site+Vector3.right*x+Vector3.up*(below==null?0:4);
            return walls.Register(go,4,below,material);
        }
        var stoneWall=Plate("East plate",0,Surface.Stone);
        var lintel=Plate("Lintel",0,Surface.Stone,stoneWall);
        var wood=Plate("Pine doors",12,Surface.Wood);
        var ore=Plate("Iron gate",24,Surface.Iron);
        var rock=Plate("Basalt",36,Surface.Rock);
        var pair=Plate("Marked plate",-12,Surface.Stone);
        var screen=Plate("Shelter",-24,Surface.Stone);
        var covered=Plate("Behind shelter",-24,Surface.Wood);
        covered.obj.transform.position+=Vector3.forward*2;
        Physics.SyncTransforms();
        Vector3 Face(Structures.Section section)=>section.obj.transform.position-Vector3.forward*.46f;
        void Hit(Structures.Section section,int art,float amount,float strength=1)=>
            props.Focus(section.collider,Face(section),Vector3.forward,new(art,amount,strength));
        var ray=new Ray(site-Vector3.forward*6,Vector3.forward);
        bool Closed()=>stoneWall.collider.Raycast(ray,out _,8);
        Verify(Closed(),"an intact wall blocks the shot");
        props.reactions.Enabled=false;
        battle.Cast(Spring,ray,ray.origin,1);
        yield return new WaitForSeconds(.31f);
        Verify(stoneWall.damage==0 && Mathf.Abs(stoneWall.wear-SpellDamage.Spring)<.01f &&
            Closed(),"one weak Springbolt leaves wear and intact collision");
        battle.Cast(Spring,ray,ray.origin,2);
        yield return new WaitForSeconds(.31f);
        Physics.SyncTransforms();
        Verify(stoneWall.damage==1 && stoneWall.collider.sharedMesh!=stoneWall.original && !Closed() &&
            lintel.obj.activeSelf,"one stronger follow-up opens only the impact site");
        root.SetActive(false);root.SetActive(true);Physics.SyncTransforms();
        Verify(stoneWall.damage==1 && !Closed(),"disabling and revisiting a chunk preserves the opening");
        var slab=walls.LastLoose;
        Verify(slab && slab.gameObject.activeSelf,"a real collision body leaves the wall");
        if(slab)
        {
            var centre=slab.bounds.center;
            var local=slab.transform.InverseTransformPoint(centre);
            Verify(Painted(slab.gameObject,out var score,out bool firstHot) && !firstHot &&
                ((Vector3)score-Vector3.back*.46f).sqrMagnitude<.024f,
                "the detached block carries the impact on its local front face");
            props.Focus(slab,slab.bounds.center,Vector3.right,new(Fracture,SpellDamage.Fracture));
            Verify(!slab.gameObject.activeSelf && walls.LastLoose!=slab && walls.LastLoose.attachedRigidbody,
                "a second hit recuts the detached block");
            Verify(!Painted(slab.gameObject,out _,out _) && walls.LastLoose &&
                Painted(walls.LastLoose.gameObject,out var copied,out _) &&
                ((Vector3)copied-local).sqrMagnitude<.003f,
                "recut rubble inherits its own new mark and releases the previous body");
        }

        Hit(wood,Lance,SpellDamage.Lance);Hit(ore,Lance,SpellDamage.Lance);Hit(rock,Lance,SpellDamage.Lance);
        Verify(wood.damage==1 && ore.damage==0 && rock.damage==0 && ore.wear>rock.wear,
            "timber chars before iron and basalt");
        Hit(rock,Meteor,SpellDamage.Meteor);
        Verify(rock.damage==2 && !rock.Broken,"a normal meteor breaks two courses of basalt");
        Hit(rock,Meteor,SpellDamage.Meteor,2);
        Verify(rock.Broken && !rock.obj.activeSelf,"a double-strength meteor finishes the wall");
        props.Burst(Face(screen)-Vector3.forward*.17f,Vector3.forward,4,new(Halo,SpellDamage.Halo));
        Verify(screen.damage>0 && covered.damage==0 && covered.wear==0,"a solid wall protects timber behind it");

        Hit(pair,Spring,SpellDamage.Spring,2);
        var mark=Face(pair)-Vector3.forward*.09f;
        props.reactions.Enabled=true;
        props.reactions.Touch(Spring,mark,1);
        props.reactions.Touch(Lance,mark,1);
        Verify(props.reactions.Events==1 && pair.damage==1,"Scald completes a breach on an already damaged surface");
        Hit(stoneWall,Crush,SpellDamage.Crush,2);
        Verify(stoneWall.Broken && lintel.Broken && !lintel.obj.activeSelf,"the unsupported lintel falls");

        var oak=props.Find("Amber ash");
        Verify(oak!=null,"original field ash available");
        if(oak!=null)
        {
            var trunk=oak.obj.transform.position+Vector3.up;
            props.Focus(oak.shape,trunk,Vector3.back,new(Spring,SpellDamage.Spring));
            Verify(oak.obj.activeSelf && oak.wear>0,"the first water bolt chips the trunk");
            props.Focus(oak.shape,trunk,Vector3.back,new(Lance,SpellDamage.Lance,2));
            var fallen=props.Targets().Find(p=>p.body && p.leaves && p.obj.name=="Amber ash");
            Verify(!oak.obj.activeSelf && fallen!=null,
                "a hot follow-up fells the ash and carries its crown");
            if(fallen!=null)
            {
                // Place the freshly created body in an empty test volume.
                // Synchronize its visual and simulation poses before the
                // overlap queries, including the compound broadphase.
                var spot=site+Vector3.right*74;
                var rotation=Quaternion.Euler(0,0,-90);
                var body=fallen.body;
                body.interpolation=RigidbodyInterpolation.None;
                body.transform.SetPositionAndRotation(spot,rotation);
                body.position=spot;body.rotation=rotation;
                body.linearVelocity=body.angularVelocity=Vector3.zero;
                body.Sleep();
                Physics.SyncTransforms();
                Verify(Painted(fallen.obj,out var scorch,out bool burned) && burned &&
                    ((Vector3)scorch-oak.obj.transform.InverseTransformPoint(trunk)).sqrMagnitude<.002f &&
                    (fallen.obj.transform.TransformPoint(scorch)-trunk).sqrMagnitude>1,
                    "the char follows a trunk rotating onto its side");
                yield return new WaitForFixedUpdate();
                Physics.SyncTransforms();
                void Pulse(string name,Collider close,Collider far,bool outside=false)
                {
                    // First repeat a blast inside either shape. Then check
                    // the distance to each outer face with a ray. Keep both
                    // candidates in range and total wear below a real cut.
                    var pulse=new SpellLoad(Spring,SpellDamage.Spring,outside?.125f:.5f);
                    var b=close.bounds;
                    var origin=outside?b.center-Vector3.forward*(b.extents.z+.17f):b.center;
                    float radius=Vector3.Distance(origin,far.bounds.center)+.1f;
                    var contacts=Physics.OverlapSphere(origin,radius,Physics.DefaultRaycastLayers & ~(1<<12),
                        QueryTriggerInteraction.Ignore);
                    int a=System.Array.IndexOf(contacts,close),z=System.Array.IndexOf(contacts,far);
                    float distance=0;
                    bool aimed=true;
                    if(outside)
                    {
                        aimed=close.Raycast(new Ray(origin,Vector3.forward),out var contact,.3f);
                        distance=contact.distance;
                    }
                    float remote=Vector3.Distance(origin,far.ClosestPoint(origin));
                    float expected=pulse.At(distance/radius).Against(fallen.material);
                    int startHits=props.SurfaceHits;
                    float startWear=fallen.wear;
                    props.Burst(origin,Vector3.forward,radius,pulse,ground:false);
                    int hits=props.SurfaceHits-startHits;
                    float wear=fallen.wear-startWear;
                    Verify(aimed && a>=0 && z>=0 && remote>distance+.43f && hits==1 &&
                        Mathf.Abs(wear-expected)<.01f,$"compound tree {name} hits={hits}, "+
                        $"wear={wear:F3}/{expected:F3}, contact={distance:F3} m, "+
                        $"remote={remote:F3} m, overlaps={a},{z}/{contacts.Length}");
                }
                Pulse("stem",fallen.shape,fallen.crown);
                Pulse("crown",fallen.crown,fallen.shape);
                Pulse("stem surface",fallen.shape,fallen.crown,true);
                Pulse("crown surface",fallen.crown,fallen.shape,true);
                props.Focus(fallen.shape,fallen.shape.bounds.center,Vector3.down,new(Crush,SpellDamage.Crush));
                var logs=props.Targets().FindAll(p=>p.body && p.obj.name=="Amber ash" && p.cuts==2);
                Verify(logs.Count==2 && logs.Exists(p=>p.leaves && p.crown) &&
                    Mathf.Abs(logs[0].mass+logs[1].mass-fallen.mass)<.05f &&
                    Mathf.Abs(logs[0].shape.bounds.center.x-logs[1].shape.bounds.center.x)>.1f,
                    "fallen timber divides across the trunk and keeps the mass and foliage");
            }
        }
        var vigil=monument.obj.GetComponent<Collider>();
        props.Focus(vigil,monument.body.worldCenterOfMass,Vector3.down,new(Spring,SpellDamage.Spring));
        Verify(pieces.Count==1 && vigil.gameObject.activeSelf,"the Vigil stone resists a single starting spell");
        props.Focus(vigil,monument.body.worldCenterOfMass,Vector3.down,new(Crush,SpellDamage.Crush));
        Verify(pieces.Count==2 && !vigil.gameObject.activeSelf,"the Vigil stone splits under gravity");
        for(int i=0;i<128 && pieces.Count>0;i++)
        {
            var piece=pieces[^1];
            props.Focus(piece.obj.GetComponent<Collider>(),piece.body.worldCenterOfMass,
                Vector3.down,new(Crush,SpellDamage.Crush));
        }
        Verify(pieces.Count==0,"the anchored foot and final loose fragments can be pulverized");
        var guard=walls.Find("Court railing");
        var grille=walls.Find("Choir grille");
        var first=guard.collider.bounds.center;first.y=.31f;
        props.Focus(guard.collider,first,Vector3.forward,new(Crush,SpellDamage.Crush,2));
        props.Focus(grille.collider,graves.Door+Vector3.up,Vector3.back,new(Crush,SpellDamage.Crush,2));
        Verify(guard.Broken && grille.Broken && graves.Open,"railings and portcullis have physical breaches");

        var bed=walls.Find("Bedrock");
        Verify(bed?.rocks?.Count>0,"an exposed bank is registered");
        if(bed?.rocks?.Count>0)
        {
            var b=bed.rocks[0].bounds;
            var at=b.center+Vector3.up*b.extents.y;
            props.Focus(bed.collider,at,Vector3.down,new(Meteor,SpellDamage.Meteor,2));
            Verify(bed.damage==1 && bed.rocks.FindAll(r=>r.loose).Count==1,"one rock leaves the shared collision batch");
        }
        var down=new Ray(new Vector3(2.5f,.32f,-3.5f),Vector3.down);
        bool floor=Physics.Raycast(down,out var tile,.4f) && tile.collider.name=="Paving";
        Verify(floor,"court paving in place");
        if(floor)
        {
            for(int k=0;k<3;k++)props.Focus(tile.collider,tile.point,Vector3.down,new(Spring,SpellDamage.Spring));
            Verify(!tile.collider.enabled,"repeated water pressure lifts the actual floor collider");
        }
        Vector3 Meadow()
        {
            for(int x=147;x<216;x+=7)
            for(int z=-309;z< -258;z+=7)
            {
                if(Marches.RoadDistance(x,z)<6)continue;
                var at=new Vector3(x,Marches.Height(x,z),z);
                if(!Physics.CheckSphere(at+new Vector3(1,5,3),4.35f))return at;
            }
            return new Vector3(194,Marches.Height(194,-359),-359);
        }
        var clearing=Meadow();
        Marches.GroundView(clearing);
        transform.position=clearing+new Vector3(1.5f,5.2f,7.6f);
        transform.LookAt(clearing);
        Capture("RuinClearing",tick:false);
        props.GroundImpact(clearing,3.62f,new(Crown,SpellDamage.Crown));
        yield return null;
        Capture("RuinScorch",tick:false);
        Verify(props.DamagedPatches>0,"the blast strips vegetation and marks the ground");
        var sapling=new GameObject("Assay sapling");
        sapling.transform.position=clearing-Vector3.up*.08f;
        sapling.AddComponent<MeshFilter>().sharedMesh=oak?.mesh??wood.original;
        sapling.AddComponent<MeshRenderer>().sharedMaterial=stone;
        props.Add(sapling,ashSize:1,material:Surface.Wood);
        Physics.SyncTransforms();
        props.GroundImpact(clearing,3.38f,new(Meteor,SpellDamage.Meteor,2));
        Marches.ApplyCraters();
        Verify(!sapling.activeSelf && props.Targets().Exists(p=>p.obj.name=="Assay sapling" && p.body),
            "a crater unseats a grounded trunk outside the direct damage path");
        float hole=Marches.Height(clearing.x,clearing.z);
        bool collision=false;
        foreach(var hit in Physics.RaycastAll(clearing+Vector3.up*4,Vector3.down,10))
            if(hit.collider.name=="Downland" && Mathf.Abs(hit.point.y-hole)<.05f)collision=true;
        Verify(hole<clearing.y-.22f && collision,"terrain and collision agree after excavation");
        ResetCourt();
        Physics.SyncTransforms();
        Verify(pieces.Count==1 && vigil.gameObject.activeSelf && sapling.activeSelf &&
            Mathf.Abs(Marches.Height(clearing.x,clearing.z)-clearing.y)<.01f,
            "reset restores the Vigil stone, excavated earth and uprooted tree");
        Verify(props.SurfaceHits==0 && props.DamagedPatches==0 && stoneWall.wear==0 && stoneWall.damage==0 &&
            Closed() && lintel.obj.activeSelf && guard.obj.activeSelf && !graves.Open && (oak==null || oak.obj.activeSelf)
            && (bed==null || bed.damage==0 && bed.collider.sharedMesh==bed.original) &&
            (!floor || tile.collider.enabled),"full reset restores materials, supports, plants and colliders");
        yield return CheckCourses(site+Vector3.up*16,Verify);
        CheckTransfers(site+Vector3.up*28,Verify);
        Debug.Log($"Ruin check passed={ok}");
        Application.Quit(ok?0:1);
    }
}
